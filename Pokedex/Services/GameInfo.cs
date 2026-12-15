using System.Collections.Generic;
using System.Linq;

namespace Pokedex.Services;

// One mainline game the player can be "playing". Drives sprite locking, regional numbering,
// the Pokédex text shown and the colours of the whole device.
public class GameInfo
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public int Gen { get; init; }
    // PokéAPI version name, used to pick that game's own Pokédex description
    public string Version { get; init; } = "";
    // Path under "sprites/pokemon/" that holds this game's sprites, and their file extension. Gen 8-9 games only ship
    // animated 512px WebPs, which the decoder can't use, so those lock to the static Pokémon HOME renders instead.
    public string SpriteKey { get; init; } = "";
    public string SpriteExt { get; init; } = "png";
    // Regional Pokédexes used by the game, in order
    public string[] Dexes { get; init; } = [];
    public string Shell { get; init; } = "#B71C1C";
    public string Dark { get; init; } = "#5C0E0E";
    public string Nav { get; init; } = "#8E1414";
    public string Screen { get; init; } = "#B4DCB5";
    // Games up to Gen V use pixel sprites; later ones are rendered models that look better smoothed
    public bool PixelArt => Gen <= 5;
    public string Normalized => Normalize(Name);

    public string MiniSpriteUrl(int id) => $"{PokeApiService.SpriteRoot}pokemon/{SpriteKey}/{id}.{SpriteExt}";

    public static string Normalize(string s) => new string(s.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
    public override string ToString() => Name;

    private static GameInfo G(string id, string name, int gen, string version, string spriteKey, string ext, string[] dexes,
        string shell, string dark, string nav, string screen) =>
        new() { Id = id, Name = name, Gen = gen, Version = version, SpriteKey = spriteKey, SpriteExt = ext, Dexes = dexes,
                Shell = shell, Dark = dark, Nav = nav, Screen = screen };

    private const string V = "versions/";
    public static readonly IReadOnlyList<GameInfo> All =
    [
        G("red", "Red", 1, "red", V + "generation-i/red-blue", "png", ["kanto"], "#D32F2F", "#6B0F0F", "#A21E1E", "#C4CFA1"),
        G("blue", "Blue", 1, "blue", V + "generation-i/red-blue", "png", ["kanto"], "#1E63C4", "#0B2C5E", "#1A4B93", "#C4CFA1"),
        G("yellow", "Yellow", 1, "yellow", V + "generation-i/yellow", "png", ["kanto"], "#E8B80C", "#6B5200", "#B48F08", "#C4CFA1"),
        G("gold", "Gold", 2, "gold", V + "generation-ii/gold", "png", ["original-johto"], "#C9A227", "#5E4A0A", "#9C7E1A", "#D5E0A8"),
        G("silver", "Silver", 2, "silver", V + "generation-ii/silver", "png", ["original-johto"], "#9AA3AD", "#3F464E", "#707983", "#D5E0A8"),
        G("crystal", "Crystal", 2, "crystal", V + "generation-ii/crystal", "png", ["original-johto"], "#3FA7D6", "#144560", "#2D7FA6", "#D5E0A8"),
        G("ruby", "Ruby", 3, "ruby", V + "generation-iii/ruby-sapphire", "png", ["hoenn"], "#B3262B", "#52090C", "#8A1C20", "#B7D6B0"),
        G("sapphire", "Sapphire", 3, "sapphire", V + "generation-iii/ruby-sapphire", "png", ["hoenn"], "#1F4FA8", "#0A2354", "#173F85", "#B7D6B0"),
        G("emerald", "Emerald", 3, "emerald", V + "generation-iii/emerald", "png", ["hoenn"], "#2E8B57", "#0E3F26", "#226B43", "#B7D6B0"),
        G("firered", "FireRed", 3, "firered", V + "generation-iii/firered-leafgreen", "png", ["kanto"], "#E8541C", "#6B230A", "#B54213", "#B7D6B0"),
        G("leafgreen", "LeafGreen", 3, "leafgreen", V + "generation-iii/firered-leafgreen", "png", ["kanto"], "#4FA83A", "#1D4C12", "#3C852C", "#B7D6B0"),
        G("diamond", "Diamond", 4, "diamond", V + "generation-iv/diamond-pearl", "png", ["original-sinnoh"], "#6F9AD0", "#1F3F6B", "#4F77AB", "#C3D4C4"),
        G("pearl", "Pearl", 4, "pearl", V + "generation-iv/diamond-pearl", "png", ["original-sinnoh"], "#D79AB6", "#6B2A47", "#B07692", "#C3D4C4"),
        G("platinum", "Platinum", 4, "platinum", V + "generation-iv/platinum", "png", ["extended-sinnoh"], "#6B7885", "#262E36", "#4B5663", "#C3D4C4"),
        G("heartgold", "HeartGold", 4, "heartgold", V + "generation-iv/heartgold-soulsilver", "png", ["updated-johto"], "#D9A520", "#6B4C05", "#A98016", "#C3D4C4"),
        G("soulsilver", "SoulSilver", 4, "soulsilver", V + "generation-iv/heartgold-soulsilver", "png", ["updated-johto"], "#A7B1BD", "#3F4752", "#7C8691", "#C3D4C4"),
        G("black", "Black", 5, "black", V + "generation-v/black-white", "png", ["original-unova"], "#2E2E2E", "#0A0A0A", "#1A1A1A", "#BFD0BF"),
        G("white", "White", 5, "white", V + "generation-v/black-white", "png", ["original-unova"], "#9A9FA6", "#3B3F45", "#6E737A", "#BFD0BF"),
        G("black-2", "Black 2", 5, "black-2", V + "generation-v/black-white", "png", ["updated-unova"], "#3A3A55", "#0C0C1F", "#242438", "#BFD0BF"),
        G("white-2", "White 2", 5, "white-2", V + "generation-v/black-white", "png", ["updated-unova"], "#A59AA8", "#3B3340", "#7C727F", "#BFD0BF"),
        G("x", "X", 6, "x", V + "generation-vi/x-y", "png", ["kalos-central", "kalos-coastal", "kalos-mountain"], "#2A6EBB", "#0E2F57", "#1F548F", "#B4DCB5"),
        G("y", "Y", 6, "y", V + "generation-vi/x-y", "png", ["kalos-central", "kalos-coastal", "kalos-mountain"], "#C62D52", "#5E0F24", "#9A2140", "#B4DCB5"),
        G("omega-ruby", "Omega Ruby", 6, "omega-ruby", V + "generation-vi/omega-ruby-alpha-sapphire", "png", ["updated-hoenn"], "#A81C1C", "#450808", "#821515", "#B4DCB5"),
        G("alpha-sapphire", "Alpha Sapphire", 6, "alpha-sapphire", V + "generation-vi/omega-ruby-alpha-sapphire", "png", ["updated-hoenn"], "#1A44A0", "#08204E", "#143580", "#B4DCB5"),
        G("sun", "Sun", 7, "sun", V + "generation-vii/ultra-sun-ultra-moon", "gif", ["original-alola"], "#F08A1C", "#6B3705", "#BF6D15", "#B4DCB5"),
        G("moon", "Moon", 7, "moon", V + "generation-vii/ultra-sun-ultra-moon", "gif", ["original-alola"], "#5B4FB8", "#221C5B", "#463D91", "#B4DCB5"),
        G("ultra-sun", "Ultra Sun", 7, "ultra-sun", V + "generation-vii/ultra-sun-ultra-moon", "gif", ["updated-alola"], "#E56A12", "#612A02", "#B5520E", "#B4DCB5"),
        G("ultra-moon", "Ultra Moon", 7, "ultra-moon", V + "generation-vii/ultra-sun-ultra-moon", "gif", ["updated-alola"], "#3C3C9E", "#15154F", "#2E2E7B", "#B4DCB5"),
        G("lets-go-pikachu", "Let's Go Pikachu", 7, "lets-go-pikachu", V + "generation-vii/lets-go-pikachu-lets-go-eevee", "gif", ["letsgo-kanto"], "#E5B50F", "#5E4A00", "#B38F0C", "#B4DCB5"),
        G("lets-go-eevee", "Let's Go Eevee", 7, "lets-go-eevee", V + "generation-vii/lets-go-pikachu-lets-go-eevee", "gif", ["letsgo-kanto"], "#A8723A", "#4A2F12", "#82592D", "#B4DCB5"),
        G("sword", "Sword", 8, "sword", "other/home", "png", ["galar", "isle-of-armor", "crown-tundra"], "#2E9FD6", "#0F4663", "#2380AD", "#B4DCB5"),
        G("shield", "Shield", 8, "shield", "other/home", "png", ["galar", "isle-of-armor", "crown-tundra"], "#D6345C", "#5E0F24", "#A8284A", "#B4DCB5"),
        G("brilliant-diamond", "Brilliant Diamond", 8, "brilliant-diamond", "other/home", "png", ["original-sinnoh"], "#5C8FD6", "#1B3A6B", "#4272B0", "#B4DCB5"),
        G("shining-pearl", "Shining Pearl", 8, "shining-pearl", "other/home", "png", ["original-sinnoh"], "#D68FB5", "#6B2A47", "#AD6F90", "#B4DCB5"),
        G("legends-arceus", "Legends: Arceus", 8, "legends-arceus", "other/home", "png", ["hisui"], "#7A6A4F", "#2E2619", "#5C503B", "#C9D2B8"),
        G("scarlet", "Scarlet", 9, "scarlet", "other/home", "png", ["paldea", "kitakami", "blueberry"], "#E0452B", "#611709", "#B33620", "#B4DCB5"),
        G("violet", "Violet", 9, "violet", "other/home", "png", ["paldea", "kitakami", "blueberry"], "#7A3FC4", "#2F1559", "#5F2F9A", "#B4DCB5"),
        G("legends-za", "Legends: Z-A", 9, "legends-za", "other/home", "png", ["lumiose-city", "hyperspace"], "#2B7FB8", "#0C3350", "#1F6490", "#B4DCB5"),
    ];

    public static GameInfo? ById(string? id) => All.FirstOrDefault(g => g.Id == id);
    // Matches Bulbapedia's spelling ("Let's Go Pikachu", "Legends: Arceus") to a game of ours
    public static GameInfo? ByName(string name) { var n = Normalize(name); return All.FirstOrDefault(g => g.Normalized == n); }
}
