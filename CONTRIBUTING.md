# Contributing

## Development setup

1. Install the .NET 6 SDK.
2. Fork and clone the repository.
3. Run `dotnet restore Grimoire.csproj`.
4. Run `dotnet build Grimoire.csproj -c Release --no-restore`.

## Pull requests

- Keep client behavior read-only except for explicit `.relic` command actions.
- Preserve compatibility with the Reliquary protocol declared in `CommandService.Refresh` and `RelicStateService`.
- Update the project version and `BepInPlugin` version together.
- Do not commit `bin`, `obj`, game files, private server data, or generated archives.
- Describe the Reliquary version and protocol used for testing.

Changes to protocol parsing should be tested against complete and interrupted snapshots. UI changes should be checked at common resolutions and with the accessibility options enabled.

