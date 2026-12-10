namespace Pokedex.Models;
using System.Collections.Generic;
using System.Linq;

public class Pokemon
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public List<PokemonType>? Types { get; set; }
    public int Height { get; set; }
    public int Weight { get; set; }
    public Sprites? Sprites { get; set; }
    public List<PokemonStat>? Stats { get; set; }
    public List<PokemonAbility>? Abilities { get; set; }
    public NamedApiResource? Species { get; set; }
    public int? BaseExperience { get; set; }
    public double HeightInMeters => Height / 10.0;
    public double WeightInKg => Weight / 10.0;
    public int BaseStatTotal => Stats?.Sum(s => s.BaseStat) ?? 0;
    // Alternate forms (e.g. megas) have ids above 10000, so use the species id for dex numbering
    public int DexNumber => Species?.Id ?? Id;
}

public class Sprites
{
    public string? front_default { get; set; }
}

public class TypeInfo
{
    public string? Name { get; set; }
    public string? Url { get; set; }
}

public class PokemonType
{
    public int Slot { get; set; }
    public TypeInfo? Type { get; set; }
}

public class NamedApiResource
{
    public string? Name { get; set; }
    public string? Url { get; set; }
    public int Id => int.TryParse(Url?.TrimEnd('/').Split('/').Last(), out int id) ? id : 0;
}

public class NamedApiResourceList
{
    public int Count { get; set; }
    public List<NamedApiResource>? Results { get; set; }
}

public class PokemonStat
{
    public int BaseStat { get; set; }
    public NamedApiResource? Stat { get; set; }
    public string Label => Stat?.Name switch
    {
        "hp" => "HP",
        "attack" => "ATK",
        "defense" => "DEF",
        "special-attack" => "SP.ATK",
        "special-defense" => "SP.DEF",
        "speed" => "SPEED",
        _ => Stat?.Name?.ToUpper() ?? "",
    };
}

public class PokemonAbility
{
    public bool IsHidden { get; set; }
    public NamedApiResource? Ability { get; set; }
    public string DisplayName => Ability?.Name?.Replace('-', ' ') ?? "";
}

public class PokemonSpecies
{
    public List<SpeciesGenus>? Genera { get; set; }
    public List<FlavorTextEntry>? FlavorTextEntries { get; set; }
    public int CaptureRate { get; set; }
    // Chance of being female in eighths; -1 means genderless
    public int GenderRate { get; set; }
    public NamedApiResource? GrowthRate { get; set; }
    public List<NamedApiResource>? EggGroups { get; set; }
    public NamedApiResource? Generation { get; set; }
    public NamedApiResource? Habitat { get; set; }
    public string GrowthRateLabel => GrowthRate?.Name?.Replace('-', ' ') ?? "";
    public string EggGroupsLabel => string.Join(", ", EggGroups?.Select(g => g.Name) ?? []);
    public string GenderLabel => GenderRate < 0 ? "Genderless" : $"M {(8 - GenderRate) * 12.5}%  F {GenderRate * 12.5}%";
    // "generation-iii" -> "GEN III"
    public string GenerationLabel => "Gen " + Generation?.Name?.Split('-').Last().ToUpper();
    public string? HabitatLabel => Habitat?.Name?.Replace('-', ' ');
    public string? EnglishGenus => Genera?.FirstOrDefault(g => g.Language?.Name == "en")?.Genus;
    // Entries come oldest game first; take the newest English one and strip the game's hard line breaks
    public string? EnglishFlavorText => FlavorTextEntries?.LastOrDefault(f => f.Language?.Name == "en")?.FlavorText?
        .Replace('\n', ' ').Replace('\f', ' ').Replace("\u00AD ", "").Replace("  ", " ");
}

public class SpeciesGenus
{
    public string? Genus { get; set; }
    public NamedApiResource? Language { get; set; }
}

public class FlavorTextEntry
{
    public string? FlavorText { get; set; }
    public NamedApiResource? Language { get; set; }
}
