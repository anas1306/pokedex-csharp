using Avalonia;
using Avalonia.Media;

namespace Pokedex.Services;

// Recolours the whole device to match the game being played by swapping the app-wide brushes
public static class ThemeService
{
    public static void Apply(GameInfo? game)
    {
        var res = Application.Current?.Resources;
        if (res == null) return;
        res["ShellBrush"] = new SolidColorBrush(Color.Parse(game?.Shell ?? "#B71C1C"));
        res["ShellDarkBrush"] = new SolidColorBrush(Color.Parse(game?.Dark ?? "#5C0E0E"));
        res["NavBrush"] = new SolidColorBrush(Color.Parse(game?.Nav ?? "#8E1414"));
        res["ScreenBrush"] = new SolidColorBrush(Color.Parse(game?.Screen ?? "#B4DCB5"));
    }
}
