using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Text.Json;
using Avalonia.Media.Imaging;
using Pokedex.Models;

namespace Pokedex.Services;

public class PokeApiService
{
    private const string BaseUrl = "https://pokeapi.co/api/v2/";
    private const string SpriteUrl = "https://raw.githubusercontent.com/PokeAPI/sprites/master/sprites/pokemon/";
    private static readonly HttpClient _client = new HttpClient();
    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };
    // Caching the task (not the result) also lets a second caller share a request that's still in flight
    private readonly ConcurrentDictionary<string, Task> _cache = new();

    public Task<Pokemon?> GetPokemon(string name) => Get<Pokemon>(BaseUrl + "pokemon/" + name);

    public Task<PokemonSpecies?> GetSpecies(string url) => Get<PokemonSpecies>(url);

    public static string SpeciesUrl(int id) => $"{BaseUrl}pokemon-species/{id}/";

    public Task<NamedApiResourceList?> GetSpeciesList(int offset, int limit) =>
        Get<NamedApiResourceList>($"{BaseUrl}pokemon-species?offset={offset}&limit={limit}");

    public static string MiniSpriteUrl(int id) => $"{SpriteUrl}{id}.png";

    public Task<Bitmap?> GetImage(string url) =>
        (Task<Bitmap?>)_cache.GetOrAdd(url, u => Task.Run(() => FetchImage(u)));

    private Task<T?> Get<T>(string url) where T : class =>
        (Task<T?>)_cache.GetOrAdd(url, u => Task.Run(() => Fetch<T>(u)));

    // Runs on a background thread so downloading and parsing (~350 KB per Pokémon) never blocks the UI
    private async Task<T?> Fetch<T>(string url) where T : class {
        try {
            using Stream stream = await _client.GetStreamAsync(url).ConfigureAwait(false);
            return await JsonSerializer.DeserializeAsync<T>(stream, _options).ConfigureAwait(false);
        } catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException) {
            _cache.TryRemove(url, out _);
            return null;
        }
    }

    private async Task<Bitmap?> FetchImage(string url) {
        try {
            byte[] imageBytes = await _client.GetByteArrayAsync(url).ConfigureAwait(false);
            using var stream = new MemoryStream(imageBytes);
            return new Bitmap(stream);
        } catch (Exception e) when (e is HttpRequestException or TaskCanceledException or ArgumentException) {
            _cache.TryRemove(url, out _);
            return null;
        }
    }
}
