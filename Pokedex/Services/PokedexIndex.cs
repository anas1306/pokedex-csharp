using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Pokedex.Models;

namespace Pokedex.Services;

public record SpeciesRef(int Id, string Name);

// Everything needed to search and filter all Pokémon locally: the species list, each one's types and generation,
// and the type effectiveness chart. Built from ~28 small requests that are cached on disk after the first run.
public class PokedexIndex
{
    public static readonly string[] TypeNames =
        ["normal", "fire", "water", "electric", "grass", "ice", "fighting", "poison", "ground",
         "flying", "psychic", "bug", "rock", "ghost", "dragon", "dark", "steel", "fairy"];
    public static readonly string[] GenerationNames = ["I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX"];

    public List<SpeciesRef> Species { get; private set; } = [];
    public Dictionary<int, List<string>> TypesById { get; } = new();
    public Dictionary<int, int> GenerationById { get; } = new();
    private readonly Dictionary<string, TypeData> _typeData = new();
    private readonly Dictionary<string, int> _idByName = new();

    // False if anything failed to load, so the caller can retry rather than live with half an index
    public async Task<bool> Load(PokeApiService api)
    {
        var list = await api.GetSpeciesList();
        if (list?.Results == null) return false;
        TypesById.Clear(); GenerationById.Clear(); _typeData.Clear(); _idByName.Clear();
        bool complete = true;
        Species = list.Results.Select(r => new SpeciesRef(r.Id, r.Name ?? "")).OrderBy(s => s.Id).ToList();
        foreach (var s in Species) _idByName[s.Name] = s.Id;

        var typeTasks = TypeNames.Select(async t => (t, data: await api.GetType(t))).ToList();
        var genTasks = Enumerable.Range(1, 9).Select(async g => (g, data: await api.GetGeneration(g))).ToList();
        foreach (var (type, data) in await Task.WhenAll(typeTasks)) {
            if (data == null) { complete = false; continue; }
            _typeData[type] = data;
            foreach (var slot in data.Pokemon ?? []) {
                // Alternate forms have ids above the species range and would otherwise show up as extra entries
                int id = slot.Pokemon?.Id ?? 0;
                if (id < 1 || id > Species.Count + 10) continue;
                if (!TypesById.TryGetValue(id, out var types)) TypesById[id] = types = [];
                if (!types.Contains(type)) types.Add(type);
            }
        }
        foreach (var (gen, data) in await Task.WhenAll(genTasks)) {
            if (data == null) complete = false;
            foreach (var s in data?.PokemonSpecies ?? []) GenerationById[s.Id] = gen;
        }
        return complete;
    }

    public int? FindSpecies(string name) =>
        _idByName.TryGetValue(NameSlug.Slug(name), out int id) ? id : null;

    // Prefix matches first, then anything containing the text; numbers match by leading digits
    public List<SpeciesRef> Suggest(string text, int max = 8)
    {
        text = text.Trim();
        if (text.Length == 0) return [];
        if (int.TryParse(text, out _))
            return Species.Where(s => s.Id.ToString().StartsWith(text) || s.Id.ToString("000").StartsWith(text)).Take(max).ToList();
        string slug = NameSlug.Slug(text);
        if (slug.Length == 0) return [];
        // "mr m" should find mr-mime and "mrm" too, so names are also compared with their hyphens removed
        string flat = slug.Replace("-", "");
        bool Prefix(SpeciesRef s) => s.Name.StartsWith(slug) || s.Name.Replace("-", "").StartsWith(flat);
        bool Contains(SpeciesRef s) => s.Name.Contains(slug) || s.Name.Replace("-", "").Contains(flat);
        return Species.Where(Prefix).Concat(Species.Where(s => !Prefix(s) && Contains(s))).Take(max).ToList();
    }

    // Damage multiplier a move of type `attacker` deals to a Pokémon with the given types
    public double Multiplier(string attacker, IEnumerable<string> defenderTypes)
    {
        double m = 1;
        foreach (var def in defenderTypes) {
            var rel = _typeData.GetValueOrDefault(def)?.DamageRelations;
            if (rel == null) continue;
            if (rel.DoubleDamageFrom?.Any(t => t.Name == attacker) == true) m *= 2;
            if (rel.HalfDamageFrom?.Any(t => t.Name == attacker) == true) m *= 0.5;
            if (rel.NoDamageFrom?.Any(t => t.Name == attacker) == true) m *= 0;
        }
        return m;
    }
}
