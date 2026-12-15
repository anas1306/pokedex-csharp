using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pokedex.Services;

namespace Pokedex.ViewModels;

// The game-styled Pokédex and per-game caught tracking
public partial class MainViewModel
{
    private readonly Dictionary<string, HashSet<int>> _caughtByGame;
    private HashSet<int> _caught = [];
    private List<PokedexEntry> _dexEntries = [];

    [ObservableProperty]
    public partial List<PokedexEntry> DexEntries { get; set; } = [];
    [ObservableProperty]
    public partial List<List<PokedexEntry>> DexRows { get; set; } = [];
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CaughtLabel), nameof(DexTileLabel))]
    public partial int CaughtCount { get; set; }
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CaughtLabel), nameof(DexTileLabel))]
    public partial int DexTotal { get; set; }

    public string DexTileLabel => HasGame ? CaughtLabel : "PICK A GAME FIRST";
    public string CaughtLabel => $"CAUGHT {CaughtCount}/{DexTotal}";
    public bool CanMarkCaught => _game != null && SelectedPokemon != null && !NotInGame;
    public bool IsCurrentCaught => _game != null && SelectedPokemon != null && _caught.Contains(SelectedPokemon.DexNumber);
    public string CaughtButtonLabel => IsCurrentCaught ? "CAUGHT" : "MARK CAUGHT";

    // Three layouts: handheld LCD list (Gen 1-3), dual-panel handhelds (Gen 4-7), card grid (Gen 8-9)
    public bool IsClassicSkin => _game == null || _game.Gen <= 3;
    public bool IsHandheldSkin => _game is { Gen: >= 4 and <= 7 };
    public bool IsModernSkin => _game is { Gen: >= 8 };

    private void LoadCaught()
    {
        _caught = _game != null && _caughtByGame.TryGetValue(_game.Id, out var set) ? set : [];
    }

    // The entries of the active game's own Pokédex, numbered the way that game numbers them
    private void BuildDex()
    {
        if (_game == null || _gameDex == null) {
            _dexEntries = []; DexEntries = []; DexRows = []; CaughtCount = 0; DexTotal = 0;
            return;
        }
        _dexEntries = _index.Species.Where(s => _gameDex.ContainsKey(s.Id))
            .OrderBy(s => _gameDex[s.Id].Dex).ThenBy(s => _gameDex[s.Id].Number)
            .Select(s => new PokedexEntry(s.Id, s.Name, () => LoadMiniSprite(s.Id))
            { Number = _gameDex[s.Id].Number, IsCaught = _caught.Contains(s.Id), IsSelected = s.Id == SelectedPokemon?.DexNumber })
            .ToList();
        DexEntries = _dexEntries;
        DexRows = _dexEntries.Chunk(6).Select(c => c.ToList()).ToList();
        RefreshCaughtCount();
    }

    private void RefreshCaughtCount()
    {
        CaughtCount = _dexEntries.Count(e => e.IsCaught);
        DexTotal = _dexEntries.Count;
    }

    [RelayCommand]
    private void ToggleCaught()
    {
        if (!CanMarkCaught) return;
        int id = SelectedPokemon.DexNumber;
        if (!_caught.Remove(id)) _caught.Add(id);
        _caughtByGame[_game.Id] = _caught;
        _settings.Caught = _caughtByGame.ToDictionary(k => k.Key, v => v.Value.Order().ToList());
        SettingsService.Save(_settings);
        foreach (var e in _allEntries.Concat(_dexEntries).Where(e => e.Id == id)) e.IsCaught = _caught.Contains(id);
        RefreshCaughtCount();
        OnPropertyChanged(nameof(IsCurrentCaught));
        OnPropertyChanged(nameof(CaughtButtonLabel));
    }

    // Selects a Pokémon from the game dex without leaving it
    [RelayCommand(AllowConcurrentExecutions = true)]
    private System.Threading.Tasks.Task PickEntry(PokedexEntry entry) => LoadPokemonData(entry.Id.ToString());
}
