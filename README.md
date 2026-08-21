# Grimoire

Grimoire is an optional client-side interface for the Reliquary V Rising server mod. It presents Reliquary progression, combat state, collection details, titles, shop offers, Trials, Requiem Hunts, Evolutions, and Legendary Resonances without changing server authority.

## Current release

- Grimoire: **2.19.2**
- Reliquary UI protocol: **31**
- Target framework: **.NET 6**
- Game: **V Rising**

Grimoire 2.19.2 should be paired with Reliquary 0.77.1. Older combinations may not display the structured Legendary Resonance catalog correctly.

## Features

- Relic collection and four-page Codex
- Fragmented, Empowered, Ascended, Awakened, and Evolution presentation
- Mastery XP and Awakening requirement guidance
- Trial status, configured rewards, targets, and cooldowns
- Requiem Hunt tiers, Essence rewards, and Requiem Shards
- Power, Dominion, and Corruption Evolution paths
- Legendary Resonance discovery catalog
- Essence Shop availability and purchase-limit feedback
- Loadouts, synergies, archetypes, titles, themes, and nameplate titles
- Compact equipped-relic combat HUD

Reliquary remains authoritative. Grimoire sends validated `.relic` commands and renders the private structured state returned by the server.

## Installation

1. Install BepInEx for V Rising.
2. Install a compatible Reliquary version on the server.
3. Place `Grimoire.dll` in the client profile's `BepInEx/plugins` directory.
4. Start the game and connect to the Reliquary server.
5. Press `F7` to open Grimoire. The default compact-HUD toggle is `F8`.

Do not install Grimoire as a substitute for Reliquary. Grimoire is the client interface; Reliquary owns progression and gameplay state.

## Building

Install the .NET 6 SDK, then run:

```powershell
dotnet restore Grimoire.csproj
dotnet build Grimoire.csproj -c Release --no-restore
```

The compiled DLL will be written to:

```text
bin/Release/net6.0/Grimoire.dll
```

The project resolves its BepInEx and V Rising reference assemblies from NuGet packages declared in `Grimoire.csproj`.

## Configuration

Configuration is created under the BepInEx configuration directory after the first launch. Options include interface keys, refresh intervals, HUD position and scale, accessibility settings, and nameplate-title behavior.

## Repository layout

```text
Models/       Protocol state models
Patches/      Client Harmony patches
Services/     Commands, protocol parsing, and title rendering
UI/           Grimoire interface and combat HUD
Utilities/    Shared entity helpers
Plugin.cs     Plugin bootstrap and configuration
```

## Releases

Create and push a version tag such as `v2.19.2`. The included GitHub Actions workflow builds the Release configuration and uploads `Grimoire.dll` as a workflow artifact. A tagged run also attaches the DLL to a GitHub Release.

## License

No license has been selected yet. Add a `LICENSE` file before accepting outside contributions or distributing the source under explicit reuse terms.

