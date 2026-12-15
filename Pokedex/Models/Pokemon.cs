namespace Pokedex.Models;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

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
    // Every other sprite (shiny, back, female, official artwork, per-game sets...) lands here and is flattened by SpriteCatalog
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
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
    public NamedApiResource? EvolutionChain { get; set; }
    public List<SpeciesVariety>? Varieties { get; set; }
    public List<SpeciesName>? Names { get; set; }
    public List<SpeciesDexNumber>? PokedexNumbers { get; set; }
    public bool IsLegendary { get; set; }
    public bool IsMythical { get; set; }
    public bool IsBaby { get; set; }
    public string EnglishName => Names?.FirstOrDefault(n => n.Language?.Name == "en")?.Name ?? "";
    // First matching Pokédex wins, in the order the game uses them
    public int? RegionalNumber(IEnumerable<string> dexNames)
    {
        foreach (var dex in dexNames) {
            var hit = PokedexNumbers?.FirstOrDefault(p => p.Pokedex?.Name == dex);
            if (hit != null) return hit.EntryNumber;
        }
        return null;
    }
    // Text from one specific game's Pokédex, falling back to the newest English entry
    public string? FlavorTextFor(string? version)
    {
        var entry = FlavorTextEntries?.LastOrDefault(f => f.Language?.Name == "en" && version != null && f.Version?.Name == version)
                    ?? FlavorTextEntries?.LastOrDefault(f => f.Language?.Name == "en");
        return Clean(entry?.FlavorText);
    }
    private static string? Clean(string? t) => t?.Replace('\n', ' ').Replace('\f', ' ').Replace("\u00AD ", "").Replace("  ", " ");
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
    public NamedApiResource? Version { get; set; }
}

public class SpeciesVariety
{
    public bool IsDefault { get; set; }
    public NamedApiResource? Pokemon { get; set; }
}

public class SpeciesName
{
    public string? Name { get; set; }
    public NamedApiResource? Language { get; set; }
}

public class SpeciesDexNumber
{
    public int EntryNumber { get; set; }
    public NamedApiResource? Pokedex { get; set; }
}

// ---- Types ----
public class TypeData
{
    public List<TypeSlotPokemon>? Pokemon { get; set; }
    public DamageRelations? DamageRelations { get; set; }
}
public class TypeSlotPokemon { public int Slot { get; set; } public NamedApiResource? Pokemon { get; set; } }
public class DamageRelations
{
    public List<NamedApiResource>? DoubleDamageFrom { get; set; }
    public List<NamedApiResource>? HalfDamageFrom { get; set; }
    public List<NamedApiResource>? NoDamageFrom { get; set; }
}
public class GenerationData { public List<NamedApiResource>? PokemonSpecies { get; set; } }

// ---- Regional Pokédexes ----
public class PokedexData { public List<PokedexEntryRef>? PokemonEntries { get; set; } }
public class PokedexEntryRef { public int EntryNumber { get; set; } public NamedApiResource? PokemonSpecies { get; set; } }

// ---- Evolution chains ----
public class EvolutionChainData { public ChainLink? Chain { get; set; } }
public class ChainLink
{
    public NamedApiResource? Species { get; set; }
    public List<EvolutionDetail>? EvolutionDetails { get; set; }
    public List<ChainLink>? EvolvesTo { get; set; }
}
public class EvolutionDetail
{
    public NamedApiResource? Trigger { get; set; }
    public int? MinLevel { get; set; }
    public NamedApiResource? Item { get; set; }
    public NamedApiResource? HeldItem { get; set; }
    public NamedApiResource? KnownMove { get; set; }
    public NamedApiResource? KnownMoveType { get; set; }
    public NamedApiResource? Location { get; set; }
    public NamedApiResource? PartySpecies { get; set; }
    public NamedApiResource? TradeSpecies { get; set; }
    public int? MinHappiness { get; set; }
    public int? MinAffection { get; set; }
    public int? MinBeauty { get; set; }
    public int? Gender { get; set; }
    public string? TimeOfDay { get; set; }
    public bool NeedsOverworldRain { get; set; }
    public bool TurnUpsideDown { get; set; }

    private static string Nice(string? s) => (s ?? "").Replace('-', ' ').ToUpper();
    public string Describe()
    {
        var parts = new List<string>();
        if (Item != null) parts.Add(Nice(Item.Name));
        else if (Trigger?.Name == "trade") parts.Add("TRADE");
        else if (Trigger?.Name == "level-up" && MinLevel != null) parts.Add($"LV {MinLevel}");
        else if (Trigger?.Name == "level-up") parts.Add("LEVEL UP");
        else if (Trigger?.Name != null) parts.Add(Nice(Trigger.Name));
        if (TradeSpecies != null) parts.Add("FOR " + Nice(TradeSpecies.Name));
        if (HeldItem != null) parts.Add("HOLD " + Nice(HeldItem.Name));
        if (KnownMove != null) parts.Add("KNOWS " + Nice(KnownMove.Name));
        if (KnownMoveType != null) parts.Add("KNOWS " + Nice(KnownMoveType.Name) + " MOVE");
        if (Location != null) parts.Add("AT " + Nice(Location.Name));
        if (PartySpecies != null) parts.Add("WITH " + Nice(PartySpecies.Name));
        if (MinHappiness != null) parts.Add("HAPPY");
        if (MinAffection != null) parts.Add("AFFECTION");
        if (MinBeauty != null) parts.Add("BEAUTY");
        if (!string.IsNullOrEmpty(TimeOfDay)) parts.Add(TimeOfDay!.ToUpper());
        if (NeedsOverworldRain) parts.Add("RAINING");
        if (TurnUpsideDown) parts.Add("UPSIDE DOWN");
        if (Gender == 1) parts.Add("FEMALE");
        if (Gender == 2) parts.Add("MALE");
        return string.Join(" + ", parts);
    }
}

// ---- Items ----
public class ItemData
{
    public string? Name { get; set; }
    public int? FlingPower { get; set; }
    public NamedApiResource? Category { get; set; }
    public List<ItemEffect>? EffectEntries { get; set; }
    public List<ItemFlavor>? FlavorTextEntries { get; set; }
    public List<NamedApiResource>? Attributes { get; set; }
    public List<ItemHolder>? HeldByPokemon { get; set; }
    public string? EnglishEffect => EffectEntries?.FirstOrDefault(e => e.Language?.Name == "en")?.ShortEffect
        ?? FlavorTextEntries?.LastOrDefault(e => e.Language?.Name == "en")?.Text?.Replace('\n', ' ');
}
public class ItemEffect { public string? ShortEffect { get; set; } public NamedApiResource? Language { get; set; } }
public class ItemFlavor { public string? Text { get; set; } public NamedApiResource? Language { get; set; } }
public class ItemHolder { public NamedApiResource? Pokemon { get; set; } }
public class ItemPocketData { public List<NamedApiResource>? Categories { get; set; } }
public class ItemCategoryData { public List<NamedApiResource>? Items { get; set; } }

// ---- Regions and locations ----
public class RegionData { public List<NamedApiResource>? Locations { get; set; } }
public class LocationData
{
    public List<SpeciesName>? Names { get; set; }
    public List<NamedApiResource>? Areas { get; set; }
    public NamedApiResource? Region { get; set; }
    public string EnglishName => Names?.FirstOrDefault(n => n.Language?.Name == "en")?.Name ?? "";
}
public class LocationAreaData { public List<AreaEncounter>? PokemonEncounters { get; set; } }
public class AreaEncounter
{
    public NamedApiResource? Pokemon { get; set; }
    public List<AreaVersionDetail>? VersionDetails { get; set; }
}
public class AreaVersionDetail { public NamedApiResource? Version { get; set; } }

// Pokémon/encounters (PokéAPI's own location data, used as a fallback when Bulbapedia has nothing)
public class PokemonEncounter
{
    public NamedApiResource? LocationArea { get; set; }
    public List<AreaVersionDetail>? VersionDetails { get; set; }
}
