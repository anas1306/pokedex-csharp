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

## Possible Future Additions

- Predictive/autocomplete search
- Evolution chains
- Shiny and alternate-form sprite toggles

