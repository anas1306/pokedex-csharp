using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using Pokedex.Models;
using Pokedex.Services;

namespace Pokedex.ViewModels;

// Regions, their locations, maps (from Bulbapedia) and which Pokémon appear there (from PokéAPI)
public partial class MainViewModel
{
    private List<LocationEntry> _locations = [];
    private int _regionVersion;
    private int _locationVersion;
    private bool _worldReady;

    [ObservableProperty]
    public partial List<string> RegionNames { get; set; } = [];
    [ObservableProperty]
    public partial string? SelectedRegion { get; set; }
    [ObservableProperty]
    public partial List<LocationEntry> FilteredLocations { get; set; } = [];
    [ObservableProperty]
    public partial string LocationFilterText { get; set; } = "";
    [ObservableProperty]
    public partial LocationEntry? SelectedLocation { get; set; }
    [ObservableProperty]
    public partial Bitmap? MapImage { get; set; }
    [ObservableProperty]
    public partial string MapTitle { get; set; } = "";
    [ObservableProperty]
    public partial string MapStatus { get; set; } = "LOADING...";
    [ObservableProperty]
    public partial List<EncounterTile> LocationPokemon { get; set; } = [];
    [ObservableProperty]
    public partial string LocationPokemonStatus { get; set; } = "";

    private string CurrentRegion => SelectedRegion ?? "";

    private async Task EnsureWorld()
    {
        if (_worldReady) return;
        var regions = await _api.GetRegionList();
        if (regions?.Results == null) { MapStatus = "COULD NOT LOAD REGIONS"; return; }
        // Orre (the Colosseum/XD region) has no maps or encounters worth showing
        RegionNames = regions.Results.Select(r => r.Name ?? "").Where(n => n != "" && n != "orre").ToList();
        _worldReady = true;
        SelectedRegion = RegionNames.FirstOrDefault();
        await LoadRegion();
    }

    partial void OnSelectedRegionChanged(string? value)
    {
        if (_worldReady && value != null) _ = LoadRegion();
    }
    partial void OnLocationFilterTextChanged(string value) => FilterLocations();
    partial void OnSelectedLocationChanged(LocationEntry? value)
    {
        if (value != null) _ = LoadLocation(value);
    }

    private void FilterLocations()
    {
        string text = NameSlug.Slug(LocationFilterText);
        FilteredLocations = _locations.Where(l => text.Length == 0 || l.Slug.Contains(text)).ToList();
    }

    private async Task LoadRegion()
    {
        int version = ++_regionVersion;
        string region = CurrentRegion;
        if (region == "") return;
        SelectedLocation = null;
        LocationPokemon = [];
        LocationPokemonStatus = "";
        MapTitle = SpriteCatalog.Pretty(region).ToUpper() + " REGION";
        MapStatus = "LOADING MAP...";
        MapImage = null;
        var data = await _api.GetRegion(region);
        if (version != _regionVersion) return;
        _locations = (data?.Locations ?? []).Where(l => l.Name != null && l.Url != null)
            .Select(l => new LocationEntry { Slug = l.Name!, Url = l.Url! }).ToList();
        FilterLocations();

        await ShowMap(version, () => _regionVersion, SpriteCatalog.Pretty(region));
    }

    private async Task ShowMap(int version, System.Func<int> current, params string[] candidates)
    {
        var lookup = await _bulba.FindImageUrl(candidates);
        Bitmap? map = lookup.Url == null ? null : await _bulba.GetMap(lookup.Url);
        if (version != current()) return;
        MapImage = map;
        MapStatus = map != null ? "MAP: BULBAPEDIA (CC BY-NC-SA)"
            : lookup.Failed ? "COULD NOT REACH BULBAPEDIA. PICK ANOTHER LOCATION OR REGION TO RETRY"
            : lookup.Url != null ? "THE MAP IMAGE COULD NOT BE LOADED"
            : "NO MAP AVAILABLE";
    }

    private async Task LoadLocation(LocationEntry entry)
    {
        int version = ++_locationVersion;
        string region = SpriteCatalog.Pretty(CurrentRegion);
        MapTitle = entry.Name.ToUpper();
        MapStatus = "LOADING MAP...";
        MapImage = null;
        LocationPokemon = [];
        LocationPokemonStatus = "LOADING...";

        var location = await _api.GetLocation(entry.Url);
        if (version != _locationVersion) return;
        string english = location?.EnglishName is { Length: > 0 } e ? e : entry.Name;
        if (english != entry.Name) MapTitle = english.ToUpper();

        _ = ShowMap(version, () => _locationVersion, $"{region} {english}", english, $"{english} ({region})", entry.Name);
        await LoadEncounters(location, version);
    }

    private async Task LoadEncounters(LocationData? location, int version)
    {
        var areas = await Task.WhenAll((location?.Areas ?? []).Where(a => a.Url != null).Select(a => _api.GetLocationArea(a.Url!)));
        if (version != _locationVersion) return;
        var found = new Dictionary<string, (int id, HashSet<string> versions)>();
        foreach (var area in areas)
            foreach (var enc in area?.PokemonEncounters ?? []) {
                if (enc.Pokemon?.Name is not string name) continue;
                if (!found.TryGetValue(name, out var entry)) found[name] = entry = (enc.Pokemon.Id, []);
                foreach (var v in enc.VersionDetails ?? []) if (v.Version?.Name != null) entry.versions.Add(v.Version.Name);
            }

        var shown = found.AsEnumerable();
        string status = $"{found.Count} POKEMON";
        if (_game != null) {
            var inGame = found.Where(f => f.Value.versions.Contains(_game.Version)).ToList();
            if (inGame.Count > 0) { shown = inGame; status = $"{inGame.Count} IN {_game.Name.ToUpper()}"; }
            else if (found.Count > 0) status = $"NO DATA FOR {_game.Name.ToUpper()}, SHOWING ALL GAMES";
        }
        if (found.Count == 0) status = "NO ENCOUNTER DATA (POKEAPI COVERS UP TO SWORD/SHIELD)";
        LocationPokemon = shown.OrderBy(f => f.Value.id)
            .Select(f => { int id = f.Value.id; return new EncounterTile(id, f.Key.Replace('-', ' ').ToUpper(), () => LoadMiniSprite(id)); })
            .ToList();
        LocationPokemonStatus = status;
    }
}
