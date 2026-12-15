using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pokedex.Models;
using Pokedex.Services;

namespace Pokedex.ViewModels;

// Sprite sets (default, official artwork, every game's own art), shiny/back/female toggles and the game lock
public partial class MainViewModel
{
    [ObservableProperty]
    public partial List<SpriteSet> SpriteSets { get; set; } = [];
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SpriteSetLabel), nameof(SpriteSetPosition))]
    public partial SpriteSet? SelectedSpriteSet { get; set; }
    public string SpriteSetLabel => SelectedSpriteSet?.Label.ToUpper().Replace("É", "E") ?? "";
    public string SpriteSetPosition => SelectedSpriteSet == null ? "" : $"{SpriteSets.IndexOf(SelectedSpriteSet) + 1}/{SpriteSets.Count}";
    public bool CanCycleSprites => SpriteUnlocked && SpriteSets.Count > 1;
    [ObservableProperty]
    public partial bool Shiny { get; set; }
    [ObservableProperty]
    public partial bool Back { get; set; }
    [ObservableProperty]
    public partial bool Female { get; set; }

    public bool CanShiny => SelectedSpriteSet?.HasShiny == true;
    public bool CanBack => SelectedSpriteSet?.HasBack == true;
    public bool CanFemale => SelectedSpriteSet?.HasFemale == true;
    // While a game is selected the sprite set is locked to that game's own art
    public bool SpriteUnlocked => Game == null;
    // Pixel sprites stay crisp; the rendered models of newer games look better smoothed
    public bool SmoothSprite => Game != null && !Game.PixelArt;
    public string SpriteNote => Game == null ? ""
        : SelectedSpriteSet?.Key == Game.SpriteKey
            ? (Game.SpriteKey == "other/home" ? $"{Game.Name.ToUpper()}: HOME ART LOCKED" : $"{Game.Name.ToUpper()} SPRITE LOCKED") : $"NO {Game.Name.ToUpper()} SPRITE, SHOWING DEFAULT";

    private SpriteSet? ChooseSet(List<SpriteSet> sets)
    {
        if (Game != null) {
            return sets.FirstOrDefault(s => s.Key == Game.SpriteKey) ?? sets.FirstOrDefault(s => s.Key == "") ?? sets.FirstOrDefault();
        }
        return sets.FirstOrDefault(s => s.Key == _lastSetKey) ?? sets.FirstOrDefault(s => s.Key == "") ?? sets.FirstOrDefault();
    }

    partial void OnSelectedSpriteSetChanged(SpriteSet? value)
    {
        if (_applying || value == null) return;
        _lastSetKey = value.Key;
        if (!value.HasShiny) Shiny = false;
        if (!value.HasBack) Back = false;
        if (!value.HasFemale) Female = false;
        OnPropertyChanged(nameof(CanShiny));
        OnPropertyChanged(nameof(CanBack));
        OnPropertyChanged(nameof(CanFemale));
        _ = RefreshSprite();
    }
    partial void OnShinyChanged(bool value) => _ = RefreshSprite();
    partial void OnBackChanged(bool value) => _ = RefreshSprite();
    partial void OnFemaleChanged(bool value) => _ = RefreshSprite();

    private async Task RefreshSprite()
    {
        if (_applying) return;
        int version = ++_spriteVersion;
        string? url = SelectedSpriteSet?.UrlFor(Shiny, Back, Female);
        Bitmap? image = url == null ? null : await _api.GetImage(url);
        if (version == _spriteVersion && image != null) SpriteImage = image;
    }

    // Steps through every sprite set the Pokémon has, wrapping around at either end
    private void CycleSprites(int delta)
    {
        if (!CanCycleSprites || SelectedSpriteSet == null) return;
        int i = SpriteSets.IndexOf(SelectedSpriteSet);
        SelectedSpriteSet = SpriteSets[(i + delta + SpriteSets.Count) % SpriteSets.Count];
    }
    [RelayCommand] private void NextSprite() => CycleSprites(1);
    [RelayCommand] private void PreviousSprite() => CycleSprites(-1);

    [RelayCommand] private void ToggleShiny() => Shiny = !Shiny;
    [RelayCommand] private void ToggleBack() => Back = !Back;
    [RelayCommand] private void ToggleFemale() => Female = !Female;

    // Mini sprites (Browse tiles, evolution chains) use the locked game's art when it has one
    private async Task<Bitmap?> LoadMiniSprite(int id)
    {
        var game = Game;
        if (game != null) {
            // Rendered models are 512px; decode them small, since tiles show them at ~90px
            var own = await _api.GetImage(game.MiniSpriteUrl(id), game.PixelArt ? 0 : 160);
            if (own != null) return own;
        }
        return await _api.GetImage(PokeApiService.MiniSpriteUrl(id));
    }
}
