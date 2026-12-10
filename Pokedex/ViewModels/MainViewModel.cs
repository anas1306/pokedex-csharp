using Pokedex.Services;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Pokedex.Models;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.Input;

namespace Pokedex.ViewModels;

public enum AppSection { Entry, Stats, Browse }

public partial class MainViewModel : ViewModelBase
{
    private const int PageSize = 24;
    private readonly PokeApiService _api = new();
    // Bumped on every request so a slow response can't overwrite a newer one
    private int _loadVersion;
    private int _pageVersion;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEntryActive), nameof(IsStatsActive), nameof(IsBrowseActive))]
    public partial AppSection Section { get; set; }
    public bool IsEntryActive => Section == AppSection.Entry;
    public bool IsStatsActive => Section == AppSection.Stats;
    public bool IsBrowseActive => Section == AppSection.Browse;

    [ObservableProperty]
    public partial Pokemon? SelectedPokemon { get; set; }
    [ObservableProperty]
    public partial Bitmap? SpriteImage { get; set; }
    [ObservableProperty]
    public partial string SearchText { get; set; } = "";
    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }
    [ObservableProperty]
    public partial PokemonSpecies? Species { get; set; }
    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageLabel), nameof(PageNumberLabel))]
    public partial int CurrentPage { get; set; }
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalPages), nameof(PageLabel), nameof(PageNumberLabel))]
    public partial int TotalCount { get; set; } = 1025;

    public ObservableCollection<PokedexEntry> PageEntries { get; } = new();
    public int TotalPages => (TotalCount + PageSize - 1) / PageSize;
    public string PageLabel => $"{CurrentPage * PageSize + 1:000}-{Math.Min((CurrentPage + 1) * PageSize, TotalCount):000}";
    public string PageNumberLabel => $"{CurrentPage + 1}/{TotalPages}";

    public MainViewModel()
    {
        _ = LoadPokemonData("384");
    }

    private async Task LoadPokemonData(string query)
    {
        int version = ++_loadVersion;
        IsLoading = true;
        // For a number we already know the species URL, so fetch both at once instead of one after the other
        if (int.TryParse(query, out int number)) {
            _ = _api.GetSpecies(PokeApiService.SpeciesUrl(number));
        }
        Pokemon? pokemon = await _api.GetPokemon(query);
        if (version != _loadVersion) {
            return;
        }
        if (pokemon == null) {
            ErrorMessage = "Not Found";
            IsLoading = false;
            return;
        }

        var spriteTask = pokemon.Sprites?.front_default is string spriteUrl
            ? _api.GetImage(spriteUrl) : Task.FromResult<Bitmap?>(null);
        var speciesTask = pokemon.Species?.Url is string speciesUrl
            ? _api.GetSpecies(speciesUrl) : Task.FromResult<PokemonSpecies?>(null);
        await Task.WhenAll(spriteTask, speciesTask);
        if (version != _loadVersion) {
            return;
        }

        SelectedPokemon = pokemon;
        SpriteImage = spriteTask.Result;
        Species = speciesTask.Result;
        ErrorMessage = null;
        IsLoading = false;

        Prefetch(pokemon.DexNumber - 1);
        Prefetch(pokemon.DexNumber + 1);

        int page = (pokemon.DexNumber - 1) / PageSize;
        if (page != CurrentPage || PageEntries.Count == 0) {
            await ShowPage(page);
        } else {
            UpdateSelection();
        }
    }

    // Warm the cache for neighbours so stepping with the arrows is instant
    private async void Prefetch(int number)
    {
        if (number < 1 || number > TotalCount) {
            return;
        }
        _ = _api.GetSpecies(PokeApiService.SpeciesUrl(number));
        Pokemon? pokemon = await _api.GetPokemon(number.ToString());
        if (pokemon?.Sprites?.front_default is string spriteUrl) {
            _ = _api.GetImage(spriteUrl);
        }
    }

    private async Task ShowPage(int page)
    {
        int version = ++_pageVersion;
        CurrentPage = page;
        NamedApiResourceList? list = await _api.GetSpeciesList(page * PageSize, PageSize);
        if (version != _pageVersion || list?.Results == null) {
            return;
        }
        TotalCount = list.Count;

        PageEntries.Clear();
        foreach (var result in list.Results) {
            PageEntries.Add(new PokedexEntry(result.Id, result.Name ?? ""));
        }
        UpdateSelection();
        await Task.WhenAll(PageEntries.ToList().Select(async entry =>
            entry.Sprite = await _api.GetImage(PokeApiService.MiniSpriteUrl(entry.Id))));
    }

    private void UpdateSelection()
    {
        foreach (var entry in PageEntries) {
            entry.IsSelected = entry.Id == SelectedPokemon?.DexNumber;
        }
    }

    [RelayCommand]
    private void Navigate(AppSection section) => Section = section;

    [RelayCommand]
    private async Task Search()
    {
        if (string.IsNullOrWhiteSpace(SearchText)) {
            return;
        }
        if (Section == AppSection.Browse) {
            Section = AppSection.Entry;
        }
        await LoadPokemonData(SearchText.Trim().ToLower());
    }

    [RelayCommand]
    private Task SelectEntry(PokedexEntry entry)
    {
        Section = AppSection.Entry;
        return LoadPokemonData(entry.Id.ToString());
    }

    [RelayCommand]
    private Task NextPokemon() => StepPokemon(1);

    [RelayCommand]
    private Task PreviousPokemon() => StepPokemon(-1);

    private Task StepPokemon(int delta)
    {
        int current = SelectedPokemon?.DexNumber ?? 0;
        int next = (current - 1 + delta + TotalCount) % TotalCount + 1;
        return LoadPokemonData(next.ToString());
    }

    [RelayCommand]
    private Task NextPage() => ShowPage((CurrentPage + 1) % TotalPages);

    [RelayCommand]
    private Task PreviousPage() => ShowPage((CurrentPage - 1 + TotalPages) % TotalPages);
}
