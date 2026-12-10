# Pokédex (C# / Avalonia)

A desktop Pokédex application built with C# and Avalonia UI, fetching live data from [PokéAPI](https://pokeapi.co/).

![Entry screen](screenshots/entry.png)

| Stats | Browse |
|---|---|
| ![Stats screen](screenshots/stats.png) | ![Browse screen](screenshots/browse.png) |

## Features

- Retro Pokédex-device look with a pixel font (Press Start 2P) and crisp, unsmoothed sprites
- Three screens, switched from the header:
  - **Entry** — sprite, number, name, category, colour-coded types, height, weight, abilities (hidden ones marked), generation, habitat and the Pokédex description
  - **Stats** — base stat bars coloured by value plus total, catch rate, base experience, growth rate, egg groups and gender ratio
  - **Browse** — every Pokémon in National Dex order, 24 mini sprites per page; click one to open its entry
- Search by name or number (case-insensitive) from any screen; Enter submits
- Step through the Pokédex one number at a time with the arrow buttons
- Alternate forms such as `charizard-mega-x` are numbered and highlighted under their base species
- Invalid searches keep the last valid result and show a "Not Found" message
- Responsive: requests and JSON parsing run off the UI thread, results are cached, and neighbouring Pokémon are prefetched so the arrows feel instant

## Tech Stack

- **C# / .NET** — core language and runtime
- **Avalonia UI** — cross-platform desktop UI framework, using the MVVM pattern
- **CommunityToolkit.Mvvm** — for observable properties and commands
- **System.Text.Json** — JSON deserialization
- **PokéAPI** — external REST API for Pokémon data

## Architecture

The project follows the MVVM (Model-View-ViewModel) pattern:

- **Models/** — `Pokemon`, `PokemonSpecies` and related classes mirroring the PokéAPI `pokemon` and `pokemon-species` JSON
- **Services/** — `PokeApiService`, which handles HTTP requests, JSON parsing and image loading on background threads, with an in-memory cache
- **ViewModels/** — `MainViewModel` (selected Pokémon, navigation, paging and commands) and `PokedexEntry` (one tile on the Browse screen)
- **Views/** — `MainWindow` (header and navigation) hosting `EntryView`, `StatsView` and `BrowseView`; `ScreenView` is the sprite screen shared by Entry and Stats
- **Styles/** — `Retro.axaml`, the shared look for buttons, panels, tiles and stat bars
- **Converters/** — `UppercaseConverter`, `TypeColorConverter` (type badge colours) and `StatColorConverter` (stat bar colours)

## Running the Project

```bash
git clone https://github.com/anas1306/pokedex-csharp.git
cd pokedex-csharp/Pokedex
dotnet run
```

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

## Possible Future Additions

- Predictive/autocomplete search
- Evolution chains
- Shiny and alternate-form sprite toggles

