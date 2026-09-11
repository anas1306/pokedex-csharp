using Pokedex.Services;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Pokedex.Models;
using Avalonia.Media.Imaging;
using System.Net.Http;
using System.IO;
using CommunityToolkit.Mvvm.Input;

namespace Pokedex.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial Pokemon? SelectedPokemon { get; set; }
    [ObservableProperty]
    public partial Bitmap? SpriteImage { get; set; }
    [ObservableProperty]
    public partial string SearchText { get; set; } = "";
    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    public MainViewModel()
    {
        _ = LoadPokemonData("rayquaza");
    }

    private async Task LoadPokemonData(string name)
    {
        Pokemon? pokemon = await new PokeApiService().GetPokemon(name);
        if (pokemon != null) {
            SelectedPokemon = pokemon;
            ErrorMessage = null;
            if (pokemon?.Sprites?.front_default != null) {
                byte[] imageBytes = await new HttpClient().GetByteArrayAsync(pokemon.Sprites.front_default);
                using var stream = new MemoryStream(imageBytes);
                SpriteImage = new Bitmap(stream);
            }
        } else {
            ErrorMessage = "Not Found";
        }
    }

    [RelayCommand]
    private async Task Search()
    {
        await LoadPokemonData(SearchText);
    }
}
