using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pokedex.Services;

namespace Pokedex.ViewModels;

// The "game tracker": pick the game you're playing and the whole Pokédex follows it
public partial class MainViewModel
{
    private GameInfo? _game;
    public GameInfo? Game => _game;
    public string GameLabel => _game == null ? "NO GAME" : _game.Name.ToUpper().Replace("É", "E");
    public string GameButtonLabel => _game == null ? "GAME" : GameLabel;

    [ObservableProperty]
    public partial List<GameGroup> GameGroups { get; set; } = [];

    private void BuildGameGroups()
    {
        string[] gens = ["", "GEN I", "GEN II", "GEN III", "GEN IV", "GEN V", "GEN VI", "GEN VII", "GEN VIII", "GEN IX"];
        GameGroups = GameInfo.All.GroupBy(g => g.Gen).OrderBy(g => g.Key).Select(g => new GameGroup
        {
            Title = gens[g.Key],
            Games = g.Select(game => new GameChoice
            {
                Game = game,
                IsCurrent = game == _game,
                Brush = new SolidColorBrush(Color.Parse(game.Shell)),
            }).ToList(),
        }).ToList();
    }

    [RelayCommand]
    private Task SelectGame(GameInfo game) => ChangeGame(game);

    [RelayCommand]
    private Task ClearGame() => ChangeGame(null);

    // Bumped per game choice so a slow load for an earlier game can't overwrite a later one
    private int _gameVersion;

    private async Task ChangeGame(GameInfo? game)
    {
        int version = ++_gameVersion;
        SelectedCaughtIndex = 0;
        _game = game;
        _settings.GameId = game?.Id;
        SettingsService.Save(_settings);
        ThemeService.Apply(game);
        BuildGameGroups();
        LoadCaught();
        if (game == null && Section == AppSection.Dex) Section = AppSection.Entry;
        foreach (var name in new[] { nameof(Game), nameof(GameLabel), nameof(GameButtonLabel), nameof(SpriteUnlocked),
                     nameof(SmoothSprite), nameof(CanCycleSprites), nameof(FlavorText), nameof(DexLabel), nameof(DexSubLabel),
                     nameof(NotInGame), nameof(SpriteNote), nameof(HasGame), nameof(DexTileLabel), nameof(IsCurrentCaught), nameof(CaughtButtonLabel), nameof(CanMarkCaught),
                     nameof(IsClassicSkin), nameof(IsHandheldSkin), nameof(IsModernSkin) })
            OnPropertyChanged(name);
        await RebuildBrowse(version);
        if (version != _gameVersion) return;
        // A Pokémon that isn't in the new game would just show "not in game", so start from the game's first entry
        if (game != null && _gameDex != null && _dexEntries.Count > 0
            && (SelectedPokemon == null || !_gameDex.ContainsKey(SelectedPokemon.DexNumber)))
            await LoadPokemonData(_dexEntries[0].Id.ToString());
        else if (SelectedPokemon != null) await LoadPokemonData(SelectedPokemon.Id.ToString());
        _ = EnsureWhere();
    }

    public bool HasGame => _game != null;
}
