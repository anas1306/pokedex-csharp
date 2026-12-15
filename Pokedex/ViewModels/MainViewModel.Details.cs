using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pokedex.Models;
using Pokedex.Services;

namespace Pokedex.ViewModels;

// Alternate forms (mega, gigantamax, regional...), evolution chains and type weaknesses
public partial class MainViewModel
{
    [ObservableProperty]
    public partial List<FormChip> Forms { get; set; } = [];
    [ObservableProperty]
    public partial List<EvoStage> EvolutionStages { get; set; } = [];
    [ObservableProperty]
    public partial bool HasEvolutions { get; set; }
    [ObservableProperty]
    public partial List<WeaknessGroup> WeaknessGroups { get; set; } = [];
    public bool HasForms => Forms.Count > 1;
    partial void OnFormsChanged(List<FormChip> value) => OnPropertyChanged(nameof(HasForms));

    private void BuildForms(PokemonSpecies? species, Pokemon pokemon)
    {
        string baseName = pokemon.Species?.Name ?? "";
        Forms = species?.Varieties?.Where(v => v.Pokemon?.Name != null).Select(v => new FormChip
        {
            PokemonName = v.Pokemon!.Name!,
            IsCurrent = v.Pokemon.Name == pokemon.Name,
            Label = FormLabel(v.Pokemon.Name!, baseName, v.IsDefault),
        }).ToList() ?? [];
    }

    private static string FormLabel(string name, string species, bool isDefault)
    {
        if (isDefault && !name.StartsWith(species + "-")) return "BASE";
        string rest = name.StartsWith(species + "-") ? name[(species.Length + 1)..] : name;
        var words = rest.Split('-').Select(w => w switch
        {
            "gmax" => "GIGANTAMAX",
            "alola" => "ALOLAN",
            "galar" => "GALARIAN",
            "hisui" => "HISUIAN",
            "paldea" => "PALDEAN",
            "totem" => "TOTEM",
            _ => w.ToUpper(),
        });
        return string.Join(' ', words);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task SelectForm(FormChip chip) => LoadPokemonData(chip.PokemonName);

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task ShowPokemon(int id)
    {
        Section = AppSection.Entry;
        return LoadPokemonData(id.ToString());
    }

    private async void BuildWeaknesses(Pokemon pokemon)
    {
        await _indexTask;
        if (SelectedPokemon != pokemon) return;
        var types = pokemon.Types?.Select(t => t.Type?.Name ?? "").Where(t => t != "").ToList() ?? [];
        var byMultiplier = PokedexIndex.TypeNames.Select(a => (type: a, mult: _index.Multiplier(a, types))).ToList();
        List<string> Pick(double m) => byMultiplier.Where(x => x.mult == m).Select(x => x.type).ToList();
        var groups = new (string, double)[] { ("4X DAMAGE", 4), ("2X DAMAGE", 2), ("1/2 DAMAGE", 0.5), ("1/4 DAMAGE", 0.25), ("IMMUNE", 0) };
        WeaknessGroups = groups.Select(g => new WeaknessGroup { Label = g.Item1, Types = Pick(g.Item2) })
            .Where(g => g.Types.Count > 0).ToList();
    }

    private async Task LoadEvolution(PokemonSpecies? species, Pokemon pokemon, int version)
    {
        if (species?.EvolutionChain?.Url is not string url) {
            EvolutionStages = []; HasEvolutions = false;
            return;
        }
        var chain = (await _api.GetEvolutionChain(url))?.Chain;
        if (version != _loadVersion || chain == null) return;

        var stages = new List<EvoStage>();
        var level = new List<ChainLink> { chain };
        while (level.Count > 0) {
            stages.Add(new EvoStage
            {
                Index = stages.Count,
                Nodes = level.Select(l =>
                {
                    int id = l.Species?.Id ?? 0;
                    var conditions = (l.EvolutionDetails ?? []).Select(d => d.Describe()).Where(c => c.Length > 0).Distinct().Take(2);
                    return new EvoNode(id, l.Species?.Name?.Replace('-', ' ').ToUpper() ?? "", string.Join(" / ", conditions), () => LoadMiniSprite(id))
                    { IsCurrent = id == pokemon.DexNumber };
                }).ToList(),
            });
            level = level.SelectMany(l => l.EvolvesTo ?? []).ToList();
        }
        EvolutionStages = stages;
        HasEvolutions = stages.Count > 1;
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task OpenPokemon(int id) => LoadPokemonData(id.ToString());
}
