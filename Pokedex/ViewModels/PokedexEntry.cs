using System;
using System.Threading.Tasks;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using Pokedex.Services;

namespace Pokedex.ViewModels;

// An image that downloads itself the first time something binds to it. With a virtualised list that means
// only the tiles actually on screen ever hit the network.
public abstract class LazyImage : ObservableObject
{
    private readonly Func<Task<Bitmap?>>? _loader;
    private Bitmap? _sprite;
    private bool _loading;
    private int _attempts;

    protected LazyImage(Func<Task<Bitmap?>>? loader) => _loader = loader;

    public Bitmap? Sprite
    {
        get {
            if (_loader != null && _sprite == null && !_loading && _attempts < 3) {
                _loading = true;
                _attempts++;
                _ = Load();
            }
            return _sprite;
        }
    }

    private async Task Load()
    {
        try { _sprite = await _loader!(); }
        catch (Exception) { _sprite = null; }
        _loading = false;
        if (_sprite == null && _attempts < 3) {
            // A failed download (flaky connection, rate limit) is retried a couple of times instead of leaving a blank tile
            await Task.Delay(3000);
        }
        OnPropertyChanged(nameof(Sprite));
    }
}

public partial class PokedexEntry : LazyImage
{
    public int Id { get; }
    public string Name { get; }
    [ObservableProperty]
    public partial bool IsSelected { get; set; }
    // National number, or the active game's regional number while one is selected
    [ObservableProperty]
    public partial int Number { get; set; }
    [ObservableProperty]
    public partial bool IsCaught { get; set; }

    public PokedexEntry(int id, string name, Func<Task<Bitmap?>> loader) : base(loader)
    {
        Id = id;
        Name = name;
        Number = id;
    }
}

public partial class TypeChip : ObservableObject
{
    public string Name { get; }
    private readonly Action _changed;
    [ObservableProperty]
    public partial bool IsOn { get; set; }
    public TypeChip(string name, Action changed) { Name = name; _changed = changed; }
    partial void OnIsOnChanged(bool value) => _changed();
}

public class FormChip
{
    public string Label { get; init; } = "";
    public string PokemonName { get; init; } = "";
    public bool IsCurrent { get; init; }
}

public partial class EvoNode : LazyImage
{
    public int Id { get; }
    public string Name { get; }
    public string Condition { get; }
    public bool HasCondition => Condition.Length > 0;
    [ObservableProperty]
    public partial bool IsCurrent { get; set; }
    public EvoNode(int id, string name, string condition, Func<Task<Bitmap?>> loader) : base(loader)
    {
        Id = id; Name = name; Condition = condition;
    }
}

public class EvoStage
{
    public int Index { get; init; }
    public bool ShowArrow => Index > 0;
    public System.Collections.Generic.List<EvoNode> Nodes { get; init; } = [];
}

public class WeaknessGroup
{
    public string Label { get; init; } = "";
    public System.Collections.Generic.List<string> Types { get; init; } = [];
}

public class WhereRow
{
    public string Game { get; init; } = "";
    public string Area { get; init; } = "";
    public bool Obtainable { get; init; }
    public bool IsCurrent { get; init; }
    public IBrush Chip { get; init; } = Brushes.Gray;
    public double Opacity => Obtainable ? 1 : 0.55;
}

public class ItemEntry : LazyImage
{
    public string Slug { get; }
    public string Name { get; }
    public ItemEntry(string slug, Func<Task<Bitmap?>> loader) : base(loader)
    {
        Slug = slug;
        Name = SpriteCatalog.Pretty(slug);
    }
}

public class LocationEntry
{
    public string Slug { get; init; } = "";
    public string Url { get; init; } = "";
    public string Name => SpriteCatalog.Pretty(Slug);
}

public class EncounterTile : LazyImage
{
    public int Id { get; }
    public string Name { get; }
    public EncounterTile(int id, string name, Func<Task<Bitmap?>> loader) : base(loader)
    {
        Id = id; Name = name;
    }
}

public class GameChoice
{
    public GameInfo Game { get; init; } = null!;
    public bool IsCurrent { get; init; }
    public IBrush Brush { get; init; } = Brushes.Gray;
    public string Label => Game.Name.ToUpper().Replace("É", "E");
}

public class GameGroup
{
    public string Title { get; init; } = "";
    public System.Collections.Generic.List<GameChoice> Games { get; init; } = [];
}
