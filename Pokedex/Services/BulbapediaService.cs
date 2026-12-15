using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;

namespace Pokedex.Services;

public record AvailabilityRow(string Game, string Area, bool Obtainable);
// Url is null when no page has an image; Failed means the wiki couldn't be reached at all
public record MapLookup(string? Url, bool Failed);

// PokéAPI's encounter data stops at Sword/Shield, so "where to find" and maps come from Bulbapedia
// (community wiki, CC BY-NC-SA). Responses are cached on disk to keep traffic to a minimum.
public class BulbapediaService
{
    private const string Api = "https://bulbapedia.bulbagarden.net/w/api.php";
    private static readonly TimeSpan MaxAge = TimeSpan.FromDays(14);
    // A null result means the wiki couldn't be reached; those are never kept, so the next visit tries again
    private readonly Dictionary<string, Task<List<AvailabilityRow>?>> _availability = new();
    private readonly Dictionary<string, Task<MapLookup>> _images = new();
    private readonly PokeApiService _api;

    public BulbapediaService(PokeApiService api) => _api = api;

    // ---------- Where to find a Pokémon ----------

    // Null when the wiki couldn't be reached; an empty list means it was reached and has nothing
    public async Task<List<AvailabilityRow>?> GetAvailability(string englishName)
    {
        Task<List<AvailabilityRow>?> task;
        lock (_availability) {
            if (!_availability.TryGetValue(englishName, out task!))
                _availability[englishName] = task = Task.Run(() => FetchAvailability(englishName));
        }
        var result = await task;
        if (result == null) lock (_availability) _availability.Remove(englishName);
        return result;
    }

    private async Task<List<AvailabilityRow>?> FetchAvailability(string name)
    {
        string title = Uri.EscapeDataString(name.Replace(' ', '_').Replace('’', '\'') + "_(Pokémon)");
        var sections = await GetJson($"{Api}?action=parse&page={title}&prop=sections&redirects=1&format=json");
        if (sections == null) return null;
        if (!sections.Value.TryGetProperty("parse", out var parse)) return [];
        string? index = null;
        foreach (var section in parse.GetProperty("sections").EnumerateArray())
            if (section.GetProperty("line").GetString() == "Game locations") { index = section.GetProperty("index").GetString(); break; }
        if (index == null) return [];
        var text = await GetJson($"{Api}?action=parse&page={title}&prop=wikitext&section={index}&redirects=1&format=json");
        if (text == null) return null;
        string? wikitext = text.Value.TryGetProperty("parse", out var p) ? p.GetProperty("wikitext").GetProperty("*").GetString() : null;
        return wikitext == null ? [] : ParseAvailability(wikitext);
    }

    // Lines look like {{Availability/Entry2|v=Red|v2=Blue|area=[[Viridian Forest]]<br>...}}; the "/None" variants mean not catchable
    public static List<AvailabilityRow> ParseAvailability(string wikitext)
    {
        var rows = new List<AvailabilityRow>();
        foreach (string line in wikitext.Split('\n')) {
            if (!line.StartsWith("{{Availability/Entry")) continue;
            string head = line[2..line.IndexOf('|')];
            string trimmed = line.TrimEnd();
            // Drop exactly the two closing braces of the entry itself; the area may end in its own template
            if (trimmed.EndsWith("}}")) trimmed = trimmed[..^2];
            var args = SplitArgs(trimmed[(line.IndexOf('|') + 1)..]);
            string? area = args.GetValueOrDefault("area");
            string cleaned = area == null ? "" : CleanMarkup(area);
            bool obtainable = !head.EndsWith("/None");
            foreach (var key in new[] { "v", "v2" }) {
                if (args.TryGetValue(key, out var game) && game.Length > 0)
                    rows.Add(new AvailabilityRow(CleanMarkup(game), cleaned, obtainable));
            }
        }
        return rows;
    }

    // Splits "a=1|b=[[x|y]]|{{t|1|2}}" on top-level pipes only
    private static Dictionary<string, string> SplitArgs(string s)
    {
        var result = new Dictionary<string, string>();
        var sb = new StringBuilder();
        int depth = 0;
        void Flush()
        {
            string part = sb.ToString(); sb.Clear();
            int eq = part.IndexOf('=');
            if (eq > 0 && !part[..eq].Contains("[[") && !part[..eq].Contains("{{")) result[part[..eq].Trim()] = part[(eq + 1)..].Trim();
        }
        for (int i = 0; i < s.Length; i++) {
            if (i + 1 < s.Length && (s.AsSpan(i, 2) is "[[" or "{{")) { depth++; sb.Append(s, i, 2); i++; }
            else if (i + 1 < s.Length && (s.AsSpan(i, 2) is "]]" or "}}")) { depth--; sb.Append(s, i, 2); i++; }
            else if (s[i] == '|' && depth == 0) Flush();
            else sb.Append(s[i]);
        }
        Flush();
        return result;
    }

    private static readonly Regex Template = new(@"\{\{([^{}]*)\}\}", RegexOptions.Compiled);
    private static readonly Regex Link = new(@"\[\[(?:[^\]|]*\|)?([^\]]*)\]\]", RegexOptions.Compiled);

    public static string CleanMarkup(string text)
    {
        text = text.Replace("&nbsp;", " ");
        // Innermost templates first; each becomes plain text (or nothing for decorative ones)
        for (int guard = 0; guard < 6 && text.Contains("{{"); guard++) text = Template.Replace(text, m => Expand(m.Groups[1].Value));
        text = Regex.Replace(text, @"\[\[(File|Image):[^\]]*\]\]", "");
        text = Link.Replace(text, "$1");
        text = Regex.Replace(text, @"<br\s*/?>", "\n");
        text = Regex.Replace(text, @"<[^>]+>", "");
        text = text.Replace("'''", "").Replace("''", "");
        return Regex.Replace(text, @"[ \t]+", " ").Replace(" \n", "\n").Trim();
    }

    private static string Expand(string body)
    {
        var parts = body.Split('|');
        string name = parts[0].Trim().ToLowerInvariant();
        string Arg(int i) => i < parts.Length && !parts[i].Contains('=') ? parts[i].Trim() : "";
        return name switch
        {
            "rt" => $"Route {Arg(1)}",
            "safari" => "Safari Zone",
            "fb" => Arg(2),
            "dl" => Arg(2).Length > 0 ? Arg(2) : Arg(1),
            "pw" => Arg(1),
            "tt" or "sup/t" or "obp" or "gameabbrev9" => "",
            _ => "",
        };
    }

    // ---------- Map images ----------

    // First Bulbapedia page among the candidate titles that has a main image, e.g. a region map or a location map
    public async Task<MapLookup> FindImageUrl(params string[] titles)
    {
        string key = string.Join("|", titles);
        Task<MapLookup> task;
        lock (_images) {
            if (!_images.TryGetValue(key, out task!))
                _images[key] = task = Task.Run(() => FetchImageUrl(titles));
        }
        var result = await task;
        if (result.Failed) lock (_images) _images.Remove(key);
        return result;
    }

    private async Task<MapLookup> FetchImageUrl(string[] titles)
    {
        string joined = Uri.EscapeDataString(string.Join("|", titles));
        var json = await GetJson($"{Api}?action=query&titles={joined}&prop=pageimages&piprop=thumbnail&pithumbsize=1100&redirects=1&format=json");
        if (json == null) return new MapLookup(null, true);
        if (!json.Value.TryGetProperty("query", out var q) || !q.TryGetProperty("pages", out var pages)) return new MapLookup(null, false);
        var found = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var page in pages.EnumerateObject())
            if (page.Value.TryGetProperty("thumbnail", out var o) && page.Value.TryGetProperty("title", out var t))
                found[t.GetString()!] = o.GetProperty("source").GetString()!;
        // Titles may be normalised or redirected, so match case-insensitively and fall back to any result in request order
        foreach (var title in titles)
            if (found.TryGetValue(title.Replace('_', ' '), out var url)) return new MapLookup(url, false);
        return new MapLookup(found.Values.FirstOrDefault(), false);
    }

    public Task<Bitmap?> GetMap(string url) => _api.GetImage(url, 1100);

    private static async Task<JsonElement?> GetJson(string url)
    {
        byte[]? bytes = DiskCache.Read(url, MaxAge) ?? await PokeApiService.Download(url, true).ConfigureAwait(false);
        if (bytes == null) return null;
        try { return JsonDocument.Parse(bytes).RootElement.Clone(); }
        catch (JsonException) { DiskCache.Delete(url); return null; }
    }
}
