using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json;
using Avalonia.Media.Imaging;
using Pokedex.Models;

namespace Pokedex.Services;

public class PokeApiService
{
    public const string BaseUrl = "https://pokeapi.co/api/v2/";
    public const string SpriteRoot = "https://raw.githubusercontent.com/PokeAPI/sprites/master/sprites/";
    private const string SpriteUrl = SpriteRoot + "pokemon/";
    private static readonly HttpClient _client = CreateClient();
    internal static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };
    // Caps simultaneous downloads so a screen of 1000 tiles can't flood the connection (or the API)
    private static readonly SemaphoreSlim _network = new(10);
    // The wiki is a community site, so it gets a much smaller share of connections
    private static readonly SemaphoreSlim _wiki = new(3);
    private static volatile bool _offline;
    // True when the last request couldn't reach any server at all (as opposed to the server saying "not found")
    public static bool Offline => _offline;

    // Caching the task (not the result) also lets a second caller share a request that's still in flight
    private readonly ConcurrentDictionary<string, Task> _cache = new();

    private static HttpClient CreateClient()
    {
        // HTTP/2 lets all the small requests share a few connections (falls back to HTTP/1.1 where unsupported),
        // and compression makes the JSON several times smaller on the wire
        var handler = new SocketsHttpHandler {
            AutomaticDecompression = System.Net.DecompressionMethods.All,
            EnableMultipleHttp2Connections = true,
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            MaxConnectionsPerServer = 20,
        };
        var client = new HttpClient(handler) {
            Timeout = TimeSpan.FromSeconds(90),   // wiki map images can be several MB
            DefaultRequestVersion = System.Net.HttpVersion.Version20,
            DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrLower,
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("PokedexDesktop/1.0");
        return client;
    }

    public Task<Pokemon?> GetPokemon(string name) => Get<Pokemon>(BaseUrl + "pokemon/" + name);
    public Task<PokemonSpecies?> GetSpecies(string url) => Get<PokemonSpecies>(url);
    public Task<PokemonSpecies?> GetSpecies(int id) => Get<PokemonSpecies>(SpeciesUrl(id));
    public static string SpeciesUrl(int id) => $"{BaseUrl}pokemon-species/{id}/";

    public Task<NamedApiResourceList?> GetSpeciesList() =>
        Get<NamedApiResourceList>($"{BaseUrl}pokemon-species?offset=0&limit=2000");
    public Task<TypeData?> GetType(string name) => Get<TypeData>($"{BaseUrl}type/{name}");
    public Task<GenerationData?> GetGeneration(int n) => Get<GenerationData>($"{BaseUrl}generation/{n}");
    public Task<PokedexData?> GetPokedex(string name) => Get<PokedexData>($"{BaseUrl}pokedex/{name}");
    public Task<EvolutionChainData?> GetEvolutionChain(string url) => Get<EvolutionChainData>(url);
    public Task<NamedApiResourceList?> GetItemList() => Get<NamedApiResourceList>($"{BaseUrl}item?offset=0&limit=3000");
    public Task<ItemData?> GetItem(string name) => Get<ItemData>($"{BaseUrl}item/{name}");
    public Task<ItemPocketData?> GetItemPocket(string name) => Get<ItemPocketData>($"{BaseUrl}item-pocket/{name}");
    public Task<ItemCategoryData?> GetItemCategory(string url) => Get<ItemCategoryData>(url);
    public Task<NamedApiResourceList?> GetRegionList() => Get<NamedApiResourceList>($"{BaseUrl}region?limit=50");
    public Task<RegionData?> GetRegion(string name) => Get<RegionData>($"{BaseUrl}region/{name}");
    public Task<LocationData?> GetLocation(string url) => Get<LocationData>(url);
    public Task<LocationAreaData?> GetLocationArea(string url) => Get<LocationAreaData>(url);
    public Task<System.Collections.Generic.List<PokemonEncounter>?> GetEncounters(int id) =>
        Get<System.Collections.Generic.List<PokemonEncounter>>($"{BaseUrl}pokemon/{id}/encounters");

    public static string MiniSpriteUrl(int id) => $"{SpriteUrl}{id}.png";
    public static string ItemSpriteUrl(string name) => $"{SpriteRoot}items/{name}.png";

    public Task<Bitmap?> GetImage(string url, int decodeWidth = 0) =>
        (Task<Bitmap?>)_cache.GetOrAdd(url + "#" + decodeWidth, _ => Task.Run(() => FetchImage(url, decodeWidth)));

    private Task<T?> Get<T>(string url) where T : class =>
        (Task<T?>)_cache.GetOrAdd(url, u => Task.Run(() => Fetch<T>(u)));

    // JSON from PokéAPI never changes in practice, so cached copies are kept for a month
    private async Task<T?> Fetch<T>(string url) where T : class {
        for (int attempt = 0; attempt < 2; attempt++) {
            byte[]? cached = attempt == 0 ? DiskCache.Read(url, TimeSpan.FromDays(30)) : null;
            byte[]? bytes = cached ?? await Download(url, false).ConfigureAwait(false);
            if (bytes == null) break;
            try {
                var result = JsonSerializer.Deserialize<T>(bytes, Options);
                // Only a response that parsed is worth keeping, so error pages never poison the cache
                if (cached == null) DiskCache.Write(url, bytes);
                return result;
            } catch (JsonException) {
                // A damaged cached copy is dropped and fetched again instead of failing forever
                if (cached == null) break;
                DiskCache.Delete(url);
            }
        }
        _cache.TryRemove(url, out _);
        return null;
    }

    private async Task<Bitmap?> FetchImage(string url, int decodeWidth) {
        string key = url + "#" + decodeWidth;
        for (int attempt = 0; attempt < 2; attempt++) {
            byte[]? cached = attempt == 0 ? DiskCache.Read(url) : null;
            byte[]? bytes = cached ?? await Download(url, false).ConfigureAwait(false);
            if (bytes == null) break;
            var bitmap = await Task.Run(() => Decode(bytes, decodeWidth)).ConfigureAwait(false);
            if (bitmap != null) {
                if (cached == null) DiskCache.Write(url, bytes);
                return bitmap;
            }
            if (cached == null) break;
            DiskCache.Delete(url);
        }
        _cache.TryRemove(key, out _);
        return null;
    }

    private static Bitmap? Decode(byte[] bytes, int decodeWidth) {
        try {
            using var stream = new MemoryStream(bytes);
            var full = new Bitmap(stream);
            if (decodeWidth <= 0 || full.PixelSize.Width <= decodeWidth) return full;
            // Shrink big renders so hundreds of cached tiles don't hold 1 MB each. (Bitmap.DecodeToWidth was
            // tried first, but it produced blank images for sprites with transparency.)
            var size = new Avalonia.PixelSize(decodeWidth, Math.Max(1, full.PixelSize.Height * decodeWidth / full.PixelSize.Width));
            var small = full.CreateScaledBitmap(size, BitmapInterpolationMode.HighQuality);
            full.Dispose();
            return small;
        } catch (Exception e) when (e is ArgumentException or InvalidOperationException or NotSupportedException) {
            return null;
        }
    }

    // Returns null on any failure; callers treat that as "not available". Rate limits and server errors are
    // retried a couple of times (honouring Retry-After), and a failed connection once.
    internal static async Task<byte[]?> Download(string url, bool save) {
        var gate = url.Contains("bulbagarden.net") ? _wiki : _network;
        await gate.WaitAsync().ConfigureAwait(false);
        try {
            for (int attempt = 0; ; attempt++) {
                try {
                    using var response = await _client.GetAsync(url).ConfigureAwait(false);
                    _offline = false;
                    if (response.IsSuccessStatusCode) {
                        byte[] bytes = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                        if (save) DiskCache.Write(url, bytes);
                        return bytes;
                    }
                    int code = (int)response.StatusCode;
                    // The wiki answers a burst of requests with a transient 403, so there it is retried like a rate limit
                    bool retryable = code == 429 || code >= 500 || (code == 403 && ReferenceEquals(gate, _wiki));
                    if (!retryable || attempt >= 3) return null;
                    var wait = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(2 * (attempt + 1));
                    await Task.Delay(wait > TimeSpan.FromSeconds(8) ? TimeSpan.FromSeconds(8) : wait).ConfigureAwait(false);
                } catch (Exception e) when (e is HttpRequestException or TaskCanceledException) {
                    _offline = true;
                    if (attempt >= 1) return null;
                    await Task.Delay(1000).ConfigureAwait(false);
                }
            }
        } finally {
            gate.Release();
        }
    }
}
