using Pokedex.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Pokedex.Models;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.Input;

namespace Pokedex.ViewModels;

public enum AppSection { Menu, Entry, Stats, Evolution, Where, Browse, Items, World, Games, Dex }

public partial class MainViewModel : ViewModelBase
{
    private readonly PokeApiService _api = new();
    private readonly BulbapediaService _bulba;
    private readonly PokedexIndex _index = new();
    private readonly AppSettings _settings = SettingsService.Load();
    private readonly Task _indexTask;
    // Bumped on every request so a slow response can't overwrite a newer one
    private int _loadVersion;
    private int _spriteVersion;
    private bool _applying;
    private string _lastSetKey = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsMenuActive), nameof(IsPokemonSection), nameof(SectionTitle), nameof(IsEntryActive), nameof(IsStatsActive), nameof(IsEvolutionActive), nameof(IsWhereActive),
        nameof(IsBrowseActive), nameof(IsItemsActive), nameof(IsWorldActive), nameof(IsGamesActive), nameof(IsDexActive))]
    public partial AppSection Section { get; set; }
    public bool IsMenuActive => Section == AppSection.Menu;
    // The four screens about one Pokémon share a row of tabs; everything else is reached from the menu
    public bool IsPokemonSection => Section is AppSection.Entry or AppSection.Stats or AppSection.Evolution or AppSection.Where;
    public string SectionTitle => Section switch {
        AppSection.Browse => "BROWSE",
        AppSection.Items => "ITEMS",
        AppSection.World => "WORLD",
        AppSection.Games => "GAME",
        AppSection.Dex => "POKEDEX",
        _ => "",
    };
    public bool IsEntryActive => Section == AppSection.Entry;
    public bool IsStatsActive => Section == AppSection.Stats;
    public bool IsEvolutionActive => Section == AppSection.Evolution;
    public bool IsWhereActive => Section == AppSection.Where;
    public bool IsBrowseActive => Section == AppSection.Browse;
    public bool IsItemsActive => Section == AppSection.Items;
    public bool IsWorldActive => Section == AppSection.World;
    public bool IsGamesActive => Section == AppSection.Games;
    public bool IsDexActive => Section == AppSection.Dex;

    [ObservableProperty]
    public partial Pokemon? SelectedPokemon { get; set; }
    [ObservableProperty]
    public partial Bitmap? SpriteImage { get; set; }
    [ObservableProperty]
    public partial string SearchText { get; set; } = "";
    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FlavorText), nameof(DexLabel), nameof(DexSubLabel), nameof(NotInGame), nameof(EnglishName), nameof(CanMarkCaught))]
    public partial PokemonSpecies? Species { get; set; }
    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    public string EnglishName => Species?.EnglishName is { Length: > 0 } n ? n : SelectedPokemon?.Name ?? "";
    public string? FlavorText => Species?.FlavorTextFor(Game?.Version);

    // ---- Dex numbering: regional while playing a game, national otherwise ----
    private int? RegionalNumber => Game == null ? null : Species?.RegionalNumber(Game.Dexes);
    public bool NotInGame => Game != null && Species != null && RegionalNumber == null;
    public string DexLabel => RegionalNumber is int r ? $"No. {r:000}" : $"No. {SelectedPokemon?.DexNumber ?? 0:000}";
    public string DexSubLabel => Game == null ? "" : RegionalNumber == null
        ? $"NOT IN {Game.Name.ToUpper()}"
        : $"NATIONAL {SelectedPokemon?.DexNumber ?? 0:000}";

    public MainViewModel()
    {
        _bulba = new BulbapediaService(_api);
        _game = GameInfo.ById(_settings.GameId);
        _caughtByGame = _settings.Caught.ToDictionary(k => k.Key, v => v.Value.ToHashSet());
        LoadCaught();
        ThemeService.Apply(_game);
        BuildTypeChips();
        BuildGameGroups();
        // The first Pokémon is requested before the (much larger) index so it isn't stuck queueing behind ~30 requests
        _firstLoad = LoadPokemonData("384");
        _indexTask = StartIndex();
    }

    private readonly Task _firstLoad = Task.CompletedTask;

    private async Task StartIndex()
    {
        await Task.WhenAny(_firstLoad, Task.Delay(6000));
        _ = Task.Run(() => DiskCache.Prune());
        // Offline or flaky at launch: keep trying (with growing pauses) instead of leaving search and Browse dead
        int pause = 3;
        while (!await Task.Run(() => _index.Load(_api))) {
            ResultLabel = "NO CONNECTION, RETRYING...";
            await Task.Delay(TimeSpan.FromSeconds(pause));
            pause = Math.Min(pause * 2, 30);
        }
        await RebuildBrowse(_gameVersion);
        // The very first Pokémon may have failed to load while offline. Only retry it if nothing else has been
        // asked for since (version 1 is the startup load), or this would cancel the user's own search.
        if (SelectedPokemon == null && _loadVersion == 1) await LoadPokemonData("384");
    }

    private async Task<string> ResolveQuery(string query)
    {
        if (int.TryParse(query, out _)) return query;
        // Text with no letters ("25.5", "-1") is a bad number, not a name to be tidied into a different one
        if (!query.Any(char.IsLetter)) return query;
        string slug = NameSlug.Slug(query);
        if (slug.Length == 0) return query;
        // Until the index has loaded, ask PokéAPI for the name directly rather than waiting (exact names work fine)
        if (!_indexTask.IsCompleted) return slug;
        if (_index.FindSpecies(slug) is int id) return id.ToString();
        // Names of alternate forms (charizard-mega-x) aren't species, so only guess when the text is a partial name
        if (_index.Suggest(slug, 1).FirstOrDefault() is { } guess && (!slug.Contains('-') || guess.Name.StartsWith(slug)))
            return guess.Id.ToString();
        return slug;
    }

    // The number the user has stepped to but whose load hasn't finished, so rapid arrow presses keep counting
    private int? _pendingDex;

    private async Task LoadPokemonData(string query, int? pending = null)
    {
        int version = ++_loadVersion;
        _pendingDex = pending;
        IsLoading = true;
        query = await ResolveQuery(query);
        if (version != _loadVersion) return;
        // For a number we already know the species URL, so fetch both at once instead of one after the other
        if (int.TryParse(query, out int number)) {
            _ = _api.GetSpecies(number);
        }
        Pokemon? pokemon = await _api.GetPokemon(query);
        if (version != _loadVersion) {
            return;
        }
        if (pokemon == null) {
            _pendingDex = null;
            ErrorMessage = PokeApiService.Offline ? "No Connection" : "Not Found";
            IsLoading = false;
            return;
        }

        // The species details and the sprite don't depend on each other, so they download together
        var speciesTask = pokemon.Species?.Url is string speciesUrl ? _api.GetSpecies(speciesUrl) : Task.FromResult<PokemonSpecies?>(null);
        var sets = SpriteCatalog.Build(pokemon.Sprites);
        var set = ChooseSet(sets);
        var spriteTask = set?.UrlFor(Shiny, Back, Female) is string url ? _api.GetImage(url) : Task.FromResult<Bitmap?>(null);
        await Task.WhenAll(speciesTask, spriteTask);
        PokemonSpecies? species = speciesTask.Result;
        Bitmap? sprite = spriteTask.Result;
        if (version != _loadVersion) {
            return;
        }

        _pendingDex = null;
        _applying = true;
        SelectedPokemon = pokemon;
        Species = species;
        SpriteSets = sets;
        SelectedSpriteSet = set;
        // A toggle the new Pokémon can't honour would sit "on" but disabled and surprise you on the next one
        Shiny = Shiny && set?.HasShiny == true;
        Back = Back && set?.HasBack == true;
        Female = Female && set?.HasFemale == true;
        SpriteImage = sprite;
        _applying = false;
        OnPropertyChanged(nameof(CanShiny));
        OnPropertyChanged(nameof(CanBack));
        OnPropertyChanged(nameof(CanFemale));
        OnPropertyChanged(nameof(SpriteNote));
        OnPropertyChanged(nameof(SpriteSetLabel));
        OnPropertyChanged(nameof(SpriteSetPosition));
        OnPropertyChanged(nameof(CanCycleSprites));
        ErrorMessage = null;
        IsLoading = false;

        BuildForms(species, pokemon);
        BuildWeaknesses(pokemon);
        _ = LoadEvolution(species, pokemon, version);
        _ = EnsureWhere();
        UpdateSelection();

        Prefetch(pokemon.DexNumber - 1);
        Prefetch(pokemon.DexNumber + 1);
    }

    // Warm the cache for neighbours so stepping with the arrows is instant
    private async void Prefetch(int number)
    {
        if (number < 1 || number > TotalCount) {
            return;
        }
        _ = _api.GetSpecies(number);
        Pokemon? pokemon = await _api.GetPokemon(number.ToString());
        if (pokemon?.Sprites?.front_default is string spriteUrl) {
            _ = _api.GetImage(spriteUrl);
        }
    }

    private int TotalCount => _index.Species.Count == 0 ? 1025 : _index.Species.Count;

    [RelayCommand]
    private void Navigate(AppSection section)
    {
        Section = section;
        if (section == AppSection.Where) _ = EnsureWhere();
        if (section == AppSection.Items) _ = EnsureItems();
        if (section == AppSection.World) _ = EnsureWorld();
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task Search()
    {
        if (string.IsNullOrWhiteSpace(SearchText)) {
            return;
        }
        if (Section is AppSection.Menu or AppSection.Browse or AppSection.Items or AppSection.World or AppSection.Games or AppSection.Dex) {
            Section = AppSection.Entry;
        }
        await LoadPokemonData(SearchText.Trim().ToLower());
    }

    // Suggestions for the autocomplete box; the view calls this as the user types
    public List<SearchSuggestion> Suggest(string text) =>
        _index.Suggest(text).Select(s => new SearchSuggestion(s.Id, s.Name)).ToList();

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task SelectEntry(PokedexEntry entry)
    {
        Section = AppSection.Entry;
        return LoadPokemonData(entry.Id.ToString());
    }

    // Concurrent so fast clicks aren't dropped while a load is running
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task NextPokemon() => StepPokemon(1);

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task PreviousPokemon() => StepPokemon(-1);

    private Task StepPokemon(int delta)
    {
        int current = _pendingDex ?? SelectedPokemon?.DexNumber ?? 0;
        int next = (current - 1 + delta + TotalCount) % TotalCount + 1;
        return LoadPokemonData(next.ToString(), next);
    }
}

public record SearchSuggestion(int Id, string Name)
{
    public override string ToString() => Name;
    public string Display => $"{Id:000}  {Name.ToUpper()}";
}
