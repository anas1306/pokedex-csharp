using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Pokedex.ViewModels;

public partial class PokedexEntry : ObservableObject
{
    public int Id { get; }
    public string Name { get; }
    [ObservableProperty]
    public partial Bitmap? Sprite { get; set; }
    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public PokedexEntry(int id, string name)
    {
        Id = id;
        Name = name;
    }
}
