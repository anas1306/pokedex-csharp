# Pokédex (C# / Avalonia)

A desktop Pokédex application built with C# and Avalonia UI, fetching live data from [PokéAPI](https://pokeapi.co/).

![Main menu](screenshots/menu.png)

| Entry | Stats |
|---|---|
| ![Entry screen](screenshots/entry.png) | ![Stats screen](screenshots/stats.png) |

| Evolve | Browse |
|---|---|
| ![Evolve screen](screenshots/evolve.png) | ![Browse screen](screenshots/browse.png) |

With a game selected the Dex screen switches to that game's era. This is the FireRed layout:

![Game-specific Dex](screenshots/dex.png)

## Features

- Retro Pokédex-device look with a pixel font (Press Start 2P) and crisp, unsmoothed sprites
- **Custom window**: no system title bar. The app draws its own header with the logo (click it for the menu), large tabs, search and minimize / maximize / close buttons; drag the header to move and the edges to resize
- **Main menu**: the app opens on a menu with an icon tile for every screen, grouped into This Pokémon, Explore and Your Game, next to a card for the Pokémon you are viewing. The header keeps a MENU tab, search, and — on the four screens about one Pokémon — the ENTRY / STATS / EVOLVE / WHERE tabs
- Screens:
  - **Entry** — sprite, number, name, category, types, height, weight, abilities, generation, habitat, Pokédex text and alternate **forms** (mega, Gigantamax/V-Max, regional, costumes)
  - **Stats** — base stat bars, training and breeding info, and a **type matchup** chart (4x/2x/resist/immune)
  - **Evolve** — the full evolution chain (including branches like Eevee) with the condition for each step; click any stage to open it
  - **Where** — where to find the Pokémon in every mainline game, from Bulbapedia (PokéAPI's encounter data stops at Sword/Shield); your current game's row is pinned to the top
  - **Browse** — one fast, virtualised grid of every Pokémon with filters for name, generation, type, "weak to" and, while a game is selected, that game's own Pokédex
  - **Items** — every item with its sprite, searchable and filterable by bag pocket, with its effect, fling power and attributes (PokéAPI no longer publishes shop prices)
  - **World** — regions, locations, maps (Bulbapedia, scroll to zoom, drag to pan, double-click to reset) and the Pokémon found at each location
  - **Dex** (appears once you pick a game) — the game's own Pokédex in a layout matching its era: a monochrome LCD list for Gen 1–3, a type-coloured panel beside a ball-marked list for Gen 4–7, and a card grid for Gen 8–9
  - **Game** — the game tracker (see below)
- **Autocomplete search** by name or number, with suggestions ranked prefix-first
- **Alternative sprites for everything**: arrows that step through every sprite set the API has (default, official artwork, HOME, every game's own art, animated sets) plus shiny, back and female toggles
- **Game tracker**: pick the game you're playing and the app locks sprites to that game's art, uses its regional Pokédex numbers and its own Pokédex text, can list only what is in that game, and recolours the whole device. The choice is remembered between runs
- **Caught tracking**: mark Pokémon caught per game (Entry and Dex screens); caught ones get a ball icon, a running count shows on the Dex, and Browse can filter caught/missing. Gen 8–9 games lock to Pokémon HOME art because their own sprites are animated WebPs the app can't decode
- Fast: one species index powers search and filters locally, JSON and images are cached on disk (`~/.local/share/PokedexApp/cache` on Linux), downloads are capped and use HTTP/2 with compression, the first Pokémon is requested before the search index, and Browse tiles only load their sprite when they scroll into view
- Robust to bad networks: a damaged cache file is discarded and re-fetched, rate limits and the wiki's transient 403s are retried with a pause, the index keeps retrying when offline, failed lookups are never cached as "none", and the cache is pruned to about 400 MB
- Search ignores accents, punctuation and spacing ("mr mime", "flabebe", "farfetch'd", "nidoran♀" all work)

## Tech Stack

- **C# / .NET** — core language and runtime
- **Avalonia UI** — cross-platform desktop UI framework, using the MVVM pattern
- **CommunityToolkit.Mvvm** — for observable properties and commands
- **System.Text.Json** — JSON deserialization
- **PokéAPI** — external REST API for Pokémon data
- **Bulbapedia (MediaWiki API)** — per-game availability and region/location maps

## Architecture

The project follows the MVVM (Model-View-ViewModel) pattern:

- **Models/** — `Pokemon`, `PokemonSpecies` and related classes mirroring the PokéAPI `pokemon` and `pokemon-species` JSON
- **Services/** — `PokeApiService` (HTTP, JSON and image loading on background threads, in-memory plus on-disk cache), `PokedexIndex` (local search, filters and type chart), `NameSlug` (search-text normalisation), `DiskCache`, `BulbapediaService` (where-to-find and maps), `SpriteCatalog` (flattens the API's nested sprites into selectable sets), `GameInfo` (the supported games and their colours, sprites and Pokédexes) and `SettingsService`
- **ViewModels/** — `MainViewModel`, split across partial files by feature (`.Browse`, `.Details`, `.Dex`, `.Games`, `.Items`, `.Sprites`, `.Where`, `.World`), and `PokedexEntry` (one tile on the Browse screen, plus the other small row/tile types)
- **Views/** — `MainWindow` (frameless window and header) hosting `MenuView` and one view per screen (`EntryView`, `StatsView`, `EvolutionView`, `WhereView`, `BrowseView`, `ItemsView`, `WorldView`, `GamesView`, `DexView`); `ScreenView` is the sprite screen shared by the Pokémon screens
- **Styles/** — `Retro.axaml`, the shared look for buttons, panels, tiles and stat bars
- **Converters/** — `UppercaseConverter`, `TypeColorConverter` (type badge colours), `StatColorConverter` (stat bar colours) and `SelectedBorderConverter` (highlights the selected tile)

## Download (Windows)

Grab `Pokedex.exe` from the [latest release](https://github.com/anas1306/pokedex-csharp/releases/latest) and double-click it. It is a single self-contained file, so nothing else needs installing. It needs an internet connection the first time it runs.

The exe isn't code-signed, so Windows may show a "Windows protected your PC" warning the first time. Click **More info**, then **Run anyway**.

## Running from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download) and an internet connection (the first run downloads data; later runs are mostly served from the disk cache).

```bash
git clone https://github.com/anas1306/pokedex-csharp.git
cd pokedex-csharp/Pokedex
dotnet run
```

Settings (selected game and caught Pokémon) are saved to `settings.json` in your user config folder (`~/.config/PokedexApp` on Linux), and the cache lives in the user data folder (`~/.local/share/PokedexApp/cache`). Deleting either is safe.

## What I Learned

This was my first project working with a real UI framework and external API in C#, after learning the language fundamentals through a console-based Rock-Paper-Scissors game. Building this taught me:

- Async/await and HTTP requests in C#
- Parsing nested JSON into typed C# models
- The MVVM pattern and data binding
- Working with byte streams to load images from a network response
- Writing a custom value converter for XAML bindings
- Basic error handling for failed network requests

## Design and Architecture I Applied

Before bringing in AI, I built the first version step by step: I tested the API, then wrote the model, the parsing and the bindings, then added the sprite, types, search and error handling. These are the design decisions I made along the way, and the later features were built on the same structure:

- **MVVM with clear layers:** the View only binds to the ViewModel, the ViewModel holds state and commands, and the Models are plain data. No UI code reaches into the API directly.
- **A separate service layer:** `PokeApiService` owns all HTTP requests and JSON parsing, so the ViewModel asks for "a Pokémon" without knowing about URLs or JSON.
- **Typed models that mirror the API:** nested classes (`Pokemon` → `PokemonType` → `TypeInfo`, `Sprites`) match the shape of the PokéAPI JSON, so `System.Text.Json` can deserialize it directly.
- **Display logic kept out of raw data:** computed properties like `HeightInMeters` and `WeightInKg` convert the API's units in the model, and the `UppercaseConverter` handles formatting in the view, so the raw values stay untouched.
- **Source-generated MVVM boilerplate:** `[ObservableProperty]` and `[RelayCommand]` from CommunityToolkit.Mvvm generate the change notifications and the async search command.
- **Compiled bindings:** `x:DataType` on the window and data templates means binding mistakes show up at build time instead of failing silently at runtime.
- **Lists through data templates:** a Pokémon's types are rendered with an `ItemsControl` and a `DataTemplate`, so one or two types display without special cases.
- **Failure as a normal state:** the service returns `null` on a failed request instead of crashing, and the ViewModel shows "Not Found" while keeping the last valid Pokémon on screen.
- **Nullable reference types:** enabled for the whole project, so missing API fields have to be handled explicitly.
- **Embedded assets:** the Press Start 2P font is bundled as an `AvaloniaResource` and shared through an app-wide `StaticResource`.

## AI Notes

The original app, everything up to the `Added readme` commit, was written by me: the Avalonia project setup, `PokeApiService`, the `Pokemon` model and JSON parsing, the sprite loading, type display, search bar, "Not Found" handling, the pixel font and the `UppercaseConverter`.

The `Redesigned UI with Entry, Stats and Browse screens` commit was made with [Claude Code](https://claude.com/claude-code), Anthropic's AI coding assistant (model: Claude Opus 5.5), working from my requests. That covered:

- **Visual redesign:** the red Pokédex-device look, colour-coded type badges, stat bars, larger text and the shared `Styles/Retro.axaml`
- **More API data:** the `pokemon-species` endpoint (category, Pokédex entry, generation, habitat, catch rate, growth rate, egg groups, gender) plus abilities, base stats and base experience
- **Navigation:** splitting the single window into Entry, Stats and Browse screens, the paged mini-sprite Browse grid, and previous/next number buttons
- **Performance:** moving downloads, JSON parsing and image decoding off the UI thread, caching responses and prefetching neighbouring Pokémon
- **Fixes:** the window's pixel font wasn't actually being applied (missing `{}` around `StaticResource`), searches are now case-insensitive, and empty searches are ignored
- **Testing and docs:** checking each screen by rendering the app headlessly and reviewing screenshots, plus updating this README and the screenshots

I reviewed and tested all of these changes myself before committing them.

The later feature work (autocomplete, evolution chains, forms, the game tracker and era-styled Dex, Where, Items, World, sprite sets, the main menu and the performance and robustness changes) was also done with Claude Code, in a session that used Claude Sonnet 5.5, working from my feature list. Beyond the features, that work included:

- **Stress testing:** a scripted headless run that searched, stepped, filtered and switched games like a user would, plus offline and corrupt-cache scenarios. It found real bugs (a game-switch race, dropped rapid clicks, a permanently cached failed lookup, missing accent handling, a clipped header) that were then fixed and re-checked
- **Data-source changes:** PokéAPI stops at Sword/Shield for encounters and no longer publishes item prices, so availability and maps come from Bulbapedia and Items shows fling power and attributes instead
- **Not covered by that testing:** the autocomplete dropdown with a real keyboard, mouse pan/zoom on maps, high-DPI scaling, and Windows or macOS

## Possible Future Additions

- A "seen" state next to "caught" in the per-game tracker
- Moves, abilities and TM data
- Animated sprites (the sprite sets include GIFs and WebPs, but only still frames are shown)
- Clickable map hotspots (needs hand-placed coordinates, since neither data source provides them)
- Shop prices from another source (PokéAPI no longer has them)
- Encounter lists on the World screen only cover games up to Sword/Shield, because they come from PokéAPI
- Testing on Windows and macOS

## Data Sources and Credits

- [PokéAPI](https://pokeapi.co/) for Pokémon, items, types, locations and sprites
- [Bulbapedia](https://bulbapedia.bulbagarden.net/) for per-game availability and maps, used under CC BY-NC-SA and cached for 14 days

