using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using Pokedex.Models;
using Pokedex.Services;

namespace Pokedex.ViewModels;

// Item browser: every item with its sprite, searchable and filterable by bag pocket
public partial class MainViewModel
{
    private List<ItemEntry> _allItems = [];
    private readonly Dictionary<string, HashSet<string>> _pockets = new();
    private static readonly string[] PocketSlugs = ["", "misc", "medicine", "pokeballs", "machines", "berries", "mail", "battle", "key"];
    public List<string> PocketOptions { get; } = ["ALL ITEMS", "MISC", "MEDICINE", "POKE BALLS", "TMS & HMS", "BERRIES", "MAIL", "BATTLE", "KEY ITEMS"];

    [ObservableProperty]
    public partial List<ItemEntry> FilteredItems { get; set; } = [];
    [ObservableProperty]
    public partial string ItemFilterText { get; set; } = "";
    [ObservableProperty]
    public partial int SelectedPocketIndex { get; set; }
    [ObservableProperty]
    public partial string ItemStatus { get; set; } = "LOADING...";
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ItemName))]
    public partial ItemEntry? SelectedItem { get; set; }
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ItemEffect), nameof(ItemCategory), nameof(ItemFling), nameof(ItemAttributes), nameof(ItemHeldBy))]
    public partial ItemData? ItemDetail { get; set; }
    [ObservableProperty]
    public partial Bitmap? ItemImage { get; set; }

    public string ItemName => SelectedItem?.Name.ToUpper() ?? "SELECT AN ITEM";
    public string ItemEffect => ItemDetail?.EnglishEffect?.Replace("\n", " ") ?? "";
    public string ItemCategory => SpriteCatalog.Pretty(ItemDetail?.Category?.Name ?? "").ToUpper();
    // PokéAPI no longer publishes shop prices, so show what it does have
    public string ItemFling => ItemDetail?.FlingPower is int f ? f.ToString() : "NONE";
    public string ItemAttributes => ItemDetail?.Attributes is { Count: > 0 } a
        ? string.Join(", ", a.Select(x => (x.Name ?? "").Replace('-', ' ').ToUpper()))
        : "NONE";
    public string ItemHeldBy => ItemDetail?.HeldByPokemon is { Count: > 0 } held
        ? string.Join(", ", held.Select(h => (h.Pokemon?.Name ?? "").Replace('-', ' ').ToUpper()).Take(8))
        : "NONE IN THE WILD";

    private async Task EnsureItems()
    {
        if (_allItems.Count > 0) return;
        var list = await _api.GetItemList();
        if (list?.Results == null) { ItemStatus = "COULD NOT LOAD ITEMS"; return; }
        _allItems = list.Results.Where(r => r.Name != null).Select(r =>
        {
            string slug = r.Name!;
            return new ItemEntry(slug, () => _api.GetImage(PokeApiService.ItemSpriteUrl(slug)));
        }).ToList();
        await ApplyItemFilter();
    }

    partial void OnItemFilterTextChanged(string value) => _ = ApplyItemFilter();
    partial void OnSelectedPocketIndexChanged(int value) => _ = ApplyItemFilter();

    private async Task ApplyItemFilter()
    {
        if (_allItems.Count == 0) return;
        int pocket = SelectedPocketIndex;
        HashSet<string>? members = null;
        if (pocket > 0) members = await LoadPocket(PocketSlugs[pocket]);
        if (pocket != SelectedPocketIndex) return;
        string text = NameSlug.Slug(ItemFilterText);
        var list = _allItems.Where(i => (members == null || members.Contains(i.Slug)) && (text.Length == 0 || i.Slug.Contains(text))).ToList();
        FilteredItems = list;
        ItemStatus = $"{list.Count} ITEMS";
    }

    private async Task<HashSet<string>> LoadPocket(string slug)
    {
        if (_pockets.TryGetValue(slug, out var cached)) return cached;
        ItemStatus = "LOADING...";
        var pocket = await _api.GetItemPocket(slug);
        var cats = await Task.WhenAll((pocket?.Categories ?? []).Where(c => c.Url != null).Select(c => _api.GetItemCategory(c.Url!)));
        var set = cats.SelectMany(c => c?.Items ?? []).Select(i => i.Name ?? "").ToHashSet();
        if (pocket != null) _pockets[slug] = set;
        return set;
    }

    partial void OnSelectedItemChanged(ItemEntry? value)
    {
        if (value != null) _ = LoadItem(value);
    }

    private async Task LoadItem(ItemEntry entry)
    {
        var detailTask = _api.GetItem(entry.Slug);
        var imageTask = _api.GetImage(PokeApiService.ItemSpriteUrl(entry.Slug));
        await Task.WhenAll(detailTask, imageTask);
        if (SelectedItem != entry) return;
        ItemDetail = detailTask.Result;
        ItemImage = imageTask.Result;
    }
}
