using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Pokedex.Models;

namespace Pokedex.Services;

// One selectable set of sprites (e.g. "Red Blue · Gen I"), holding every front/back/shiny/female variant it has
public class SpriteSet
{
    public string Key { get; init; } = "";
    public string Label { get; init; } = "";
    public Dictionary<string, string> Leaves { get; } = new();
    public bool Has(string leaf) => Leaves.ContainsKey(leaf);
    public bool HasShiny => Has("front_shiny");
    public bool HasBack => Has("back_default");
    public bool HasFemale => Has("front_female");

    // Leaf names follow PokéAPI: front_default, front_shiny, front_female, front_shiny_female, back_*, ...
    private static string Leaf(string side, bool shiny, bool female) =>
        side + (shiny ? (female ? "_shiny_female" : "_shiny") : (female ? "_female" : "_default"));

    public string? UrlFor(bool shiny, bool back, bool female)
    {
        string side = back ? "back" : "front";
        // Try the exact combination first, then relax female, then shiny, so a toggle never leaves a blank screen
        foreach (var (sh, fe) in new[] { (shiny, female), (shiny, false), (false, female), (false, false) }) {
            if (Leaves.TryGetValue(Leaf(side, sh, fe), out var url)) return url;
        }
        return Leaves.GetValueOrDefault("front_default");
    }
    public override string ToString() => Label;
}

public static class SpriteCatalog
{
    public static List<SpriteSet> Build(Sprites? sprites)
    {
        var sets = new Dictionary<string, SpriteSet>();
        if (sprites == null) return [];
        if (sprites.front_default != null) Add(sets, "", "front_default", sprites.front_default);
        if (sprites.Extra != null) Walk(sets, "", sprites.Extra);
        return sets.Values.OrderBy(Rank).ThenBy(s => s.Key, StringComparer.Ordinal).ToList();
    }

    private static void Walk(Dictionary<string, SpriteSet> sets, string path, Dictionary<string, JsonElement> props)
    {
        foreach (var (name, value) in props) {
            if (value.ValueKind == JsonValueKind.String) {
                Add(sets, path, name, value.GetString()!);
            } else if (value.ValueKind == JsonValueKind.Object) {
                var child = new Dictionary<string, JsonElement>();
                foreach (var p in value.EnumerateObject()) child[p.Name] = p.Value;
                Walk(sets, path == "" ? name : path + "/" + name, child);
            }
        }
    }

    private static void Add(Dictionary<string, SpriteSet> sets, string path, string leaf, string url)
    {
        // The dream-world art is SVG, which the bitmap decoder can't read
        if (url.EndsWith(".svg", StringComparison.OrdinalIgnoreCase)) return;
        if (!sets.TryGetValue(path, out var set)) {
            set = new SpriteSet { Key = path, Label = LabelFor(path) };
            sets[path] = set;
        }
        set.Leaves[leaf] = url;
    }

    private static int Rank(SpriteSet s) => s.Key switch
    {
        "" => 0,
        "other/official-artwork" => 1,
        "other/home" => 2,
        "other/showdown" => 3,
        _ => 10,
    };

    public static string Pretty(string slug) =>
        string.Join(' ', slug.Split('-', '_', '/').Select(w => w.Length == 0 ? w : char.ToUpper(w[0]) + w[1..]));

    private static string LabelFor(string path)
    {
        switch (path) {
            case "": return "Default";
            case "other/official-artwork": return "Official Artwork";
            case "other/home": return "Pokemon HOME";
            case "other/showdown": return "Showdown (Animated)";
        }
        var segs = path.Split('/');
        if (segs[0] == "versions" && segs.Length >= 3) {
            string gen = "Gen " + segs[1].Split('-').Last().ToUpper();
            return Pretty(string.Join('-', segs.Skip(2))) + " · " + gen;
        }
        return Pretty(path);
    }
}
