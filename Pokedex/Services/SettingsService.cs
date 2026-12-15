using System;
using System.IO;
using System.Text.Json;

namespace Pokedex.Services;

public class AppSettings
{
    public string? GameId { get; set; }
    // Species numbers marked as caught, per game id
    public System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<int>> Caught { get; set; } = new();
}

public static class SettingsService
{
    private static readonly string PathName = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PokedexApp", "settings.json");

    public static AppSettings Load()
    {
        try { return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(PathName)) ?? new(); }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { return new(); }
    }

    public static void Save(AppSettings settings)
    {
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);
            File.WriteAllText(PathName, JsonSerializer.Serialize(settings));
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
