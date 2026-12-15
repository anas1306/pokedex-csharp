using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Pokedex.Services;

namespace Pokedex.ViewModels;

// "Where to find": per-game locations from Bulbapedia (all games), falling back to PokéAPI encounters
public partial class MainViewModel
{
    private int _whereFor;
    private int _whereToken;
    private List<AvailabilityRow> _whereRaw = [];
    private bool _whereFailed;

    [ObservableProperty]
    public partial List<WhereRow> WhereRows { get; set; } = [];
    [ObservableProperty]
    public partial string WhereStatus { get; set; } = "";

    private async Task EnsureWhere()
    {
        if (Section != AppSection.Where || Species == null || SelectedPokemon == null) return;
        int id = SelectedPokemon.DexNumber;
        if (_whereFor == id) { ShowWhere(); return; }

        int token = ++_whereToken;
        _whereFor = id;
        WhereRows = [];
        WhereStatus = "LOADING...";
        string name = Species.EnglishName is { Length: > 0 } n ? n : SpriteCatalog.Pretty(SelectedPokemon.Species?.Name ?? "");
        var fetched = await _bulba.GetAvailability(name);
        var rows = fetched ?? [];
        if (rows.Count == 0) rows = await FallbackEncounters(id);
        if (token != _whereToken) return;
        _whereRaw = rows;
        // Couldn't reach the wiki and PokéAPI had nothing either: forget this lookup so reopening the tab retries it
        _whereFailed = fetched == null && rows.Count == 0;
        if (_whereFailed) _whereFor = 0;
        ShowWhere();
    }

    // PokéAPI only knows encounters up to Sword/Shield, but it's better than showing nothing if the wiki is unreachable
    private async Task<List<AvailabilityRow>> FallbackEncounters(int id)
    {
        var encounters = await _api.GetEncounters(id) ?? [];
        return encounters
            .SelectMany(e => (e.VersionDetails ?? []).Select(v => (game: v.Version?.Name ?? "", area: e.LocationArea?.Name ?? "")))
            .GroupBy(x => x.game)
            .Select(g => new AvailabilityRow(SpriteCatalog.Pretty(g.Key),
                string.Join("\n", g.Select(x => SpriteCatalog.Pretty(x.area.Replace("-area", ""))).Distinct()), true))
            .ToList();
    }

    private void ShowWhere()
    {
        // Pairs such as Red/Blue come back as two identical rows; fold neighbours with the same text into one
        var merged = new List<(List<string> games, string area, bool ok)>();
        foreach (var row in _whereRaw) {
            if (merged.Count > 0 && merged[^1].area == row.Area && merged[^1].ok == row.Obtainable) merged[^1].games.Add(row.Game);
            else merged.Add(([row.Game], row.Area, row.Obtainable));
        }
        var rows = merged.Select(m =>
        {
            var infos = m.games.Select(GameInfo.ByName).ToList();
            bool current = _game != null && infos.Any(i => i?.Id == _game.Id);
            string color = infos.FirstOrDefault(i => i != null)?.Shell ?? "#555555";
            return new WhereRow
            {
                Game = string.Join(" / ", m.games.Distinct()).ToUpper().Replace("É", "E"),
                Area = m.area.Length > 0 ? m.area : (m.ok ? "Location not listed" : "Not available"),
                Obtainable = m.ok,
                IsCurrent = current,
                Chip = new SolidColorBrush(Color.Parse(color)),
            };
        }).ToList();
        WhereRows = rows.Where(r => r.IsCurrent).Concat(rows.Where(r => !r.IsCurrent)).ToList();
        WhereStatus = rows.Count == 0 ? (_whereFailed ? "COULD NOT REACH BULBAPEDIA. OPEN THIS TAB AGAIN TO RETRY" : "NO LOCATION DATA FOUND")
            : _game != null && !rows.Any(r => r.IsCurrent) ? $"NOT LISTED FOR {_game.Name.ToUpper()}"
            : "DATA: BULBAPEDIA (CC BY-NC-SA)";
    }
}
