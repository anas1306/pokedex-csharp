# Pokédex (C# / Avalonia)

A desktop Pokédex application built with C# and Avalonia UI, fetching live data from [PokéAPI](https://pokeapi.co/).

![Pokedex screenshot](screenshot.png)

## Features

- Search any Pokémon by name and view its live data
- Displays sprite, name, ID, type(s), height, and weight
- Handles invalid searches gracefully (keeps last valid result, shows a "Not Found" message)
- Custom retro pixel-font styling (Press Start 2P)

## Tech Stack

- **C# / .NET** — core language and runtime
- **Avalonia UI** — cross-platform desktop UI framework, using the MVVM pattern
- **CommunityToolkit.Mvvm** — for observable properties and commands
- **System.Text.Json** — JSON deserialization
- **PokéAPI** — external REST API for Pokémon data

## Architecture

The project follows the MVVM (Model-View-ViewModel) pattern:

- **Models/** — `Pokemon`, `Sprites`, `TypeInfo`, and `PokemonType` classes mirroring the PokéAPI JSON structure
- **Services/** — `PokeApiService`, which handles all HTTP requests and JSON parsing
- **ViewModels/** — `MainViewModel`, which holds application state and exposes commands to the View
- **Views/** — `MainWindow.axaml`, the UI layout, bound to the ViewModel
- **Converters/** — a custom `UppercaseConverter` for display formatting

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

- Browsable list of all Pokémon
- Pokémon descriptions and category (via the PokéAPI species endpoint)
- Predictive/autocomplete search

