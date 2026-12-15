using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pokedex.Services;

namespace Pokedex.ViewModels;

// One scrolling, virtualised grid of every Pokémon, narrowed by name, generation, type, weakness and game
public partial class MainViewModel
{
    private List<PokedexEntry> _allEntries = [];
    private Dictionary<int, (int Dex, int Number)>? _gameDex;

    public List<TypeChip> TypeChips { get; private set; } = [];
    public List<TypeChip> WeakChips { get; private set; } = [];
    public List<string> GenerationOptions { get; } = ["ALL GENS", .. PokedexIndex.GenerationNames.Select(g => "GEN " + g)];

    private const int Columns = 8;
    // Rows of tiles rather than single tiles: a virtualising stack of rows is how a long grid stays fast
    [ObservableProperty]
    public partial List<List<PokedexEntry>> FilteredRows { get; set; } = [];
    [ObservableProperty]
    public partial string FilterText { get; set; } = "";
    [ObservableProperty]
    public partial int SelectedGenIndex { get; set; }
    [ObservableProperty]
    public partial bool InGameOnly { get; set; } = true;
    public List<string> CaughtFilterOptions { get; } = ["ALL", "CAUGHT", "MISSING"];
    [ObservableProperty]
    public partial int SelectedCaughtIndex { get; set; }
    partial void OnSelectedCaughtIndexChanged(int value) => ApplyFilters();
    [ObservableProperty]
    public partial string ResultLabel { get; set; } = "LOADING...";

    partial void OnFilterTextChanged(string value) => ApplyFilters();
    partial void OnSelectedGenIndexChanged(int value) => ApplyFilters();
    partial void OnInGameOnlyChanged(bool value) => ApplyFilters();

    private void BuildTypeChips()
    {
        TypeChips = PokedexIndex.TypeNames.Select(t => new TypeChip(t, ApplyFilters)).ToList();
        WeakChips = PokedexIndex.TypeNames.Select(t => new TypeChip(t, ApplyFilters)).ToList();
    }

    private async Task RebuildBrowse(int version)
    {
        if (_index.Species.Count == 0) return;
        var dex = await LoadGameDex(_game);
        // A newer game choice is already being applied; its result is the one to keep
        if (version != _gameVersion) return;
        _gameDex = dex;
        // New entries (rather than reused ones) so tiles reload their sprite from the newly selected game
        _allEntries = _index.Species.Select(s => new PokedexEntry(s.Id, s.Name, () => LoadMiniSprite(s.Id))).ToList();
        foreach (var e in _allEntries) e.IsCaught = _caught.Contains(e.Id);
        BuildDex();
        ApplyFilters();
    }

    private async Task<Dictionary<int, (int Dex, int Number)>?> LoadGameDex(GameInfo? game)
    {
        if (game == null) return null;
        var dexes = await Task.WhenAll(game.Dexes.Select(_api.GetPokedex));
        var map = new Dictionary<int, (int, int)>();
        for (int i = 0; i < dexes.Length; i++)
            foreach (var entry in dexes[i]?.PokemonEntries ?? [])
                if (entry.PokemonSpecies != null) map.TryAdd(entry.PokemonSpecies.Id, (i, entry.EntryNumber));
        return map;
    }

    private readonly Dictionary<int, HashSet<string>> _weakCache = new();

    private void ApplyFilters()
    {
        if (_allEntries.Count == 0) return;
        var types = TypeChips.Where(c => c.IsOn).Select(c => c.Name).ToList();
        var weak = WeakChips.Where(c => c.IsOn).Select(c => c.Name).ToList();
        string raw = FilterText.Trim();
        string text = NameSlug.Slug(raw);
        bool gameOnly = _game != null && InGameOnly && _gameDex != null;

        IEnumerable<PokedexEntry> q = _allEntries;
        if (gameOnly)
            q = q.Where(e => _gameDex!.ContainsKey(e.Id)).OrderBy(e => _gameDex![e.Id].Dex).ThenBy(e => _gameDex![e.Id].Number);
        if (text.Length > 0)
            q = q.Where(e => e.Name.Contains(text) || e.Name.Replace("-", "").Contains(text.Replace("-", "")) || e.Id.ToString().StartsWith(raw));
        if (_game != null && SelectedCaughtIndex > 0)
            q = q.Where(e => e.IsCaught == (SelectedCaughtIndex == 1));
        if (SelectedGenIndex > 0)
            q = q.Where(e => _index.GenerationById.GetValueOrDefault(e.Id) == SelectedGenIndex);
        if (types.Count > 0)
            q = q.Where(e => _index.TypesById.TryGetValue(e.Id, out var t) && types.All(t.Contains));
        if (weak.Count > 0)
            q = q.Where(e => WeakTo(e.Id, weak));

        var list = q.ToList();
        foreach (var e in list) e.Number = gameOnly ? _gameDex![e.Id].Number : e.Id;
        FilteredRows = list.Chunk(Columns).Select(c => c.ToList()).ToList();
        ResultLabel = $"{list.Count} FOUND";
        UpdateSelection();
    }

    // True when every listed type is super effective against the Pokémon
    private bool WeakTo(int id, List<string> attackers)
    {
        if (!_weakCache.TryGetValue(id, out var weakSet)) {
            weakSet = [];
            if (_index.TypesById.TryGetValue(id, out var t))
                foreach (var a in PokedexIndex.TypeNames) if (_index.Multiplier(a, t) > 1) weakSet.Add(a);
            _weakCache[id] = weakSet;
        }
        return attackers.All(weakSet.Contains);
    }

    private void UpdateSelection()
    {
        foreach (var entry in _allEntries.Concat(_dexEntries)) {
            entry.IsSelected = entry.Id == SelectedPokemon?.DexNumber;
        }
        OnPropertyChanged(nameof(IsCurrentCaught));
        OnPropertyChanged(nameof(CaughtButtonLabel));
    }

    [RelayCommand]
    private void ClearFilters()
    {
        foreach (var c in TypeChips.Concat(WeakChips)) c.IsOn = false;
        FilterText = "";
        SelectedGenIndex = 0;
        SelectedCaughtIndex = 0;
    }
}
