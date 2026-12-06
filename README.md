# Dangerous Dave native remake

A C# project exploring a native Windows remake of the original DOS game.
It currently includes a viewer for all ten maps and an early movement prototype
for level 1. See [plan.md](plan.md) for the next steps.

## Requirements

- Windows and the [.NET 10 SDK](https://dotnet.microsoft.com/download).
- Your own game data: an unpacked `DAVE.EXE` matching SHA-1
  `9e572f0320ca759bea8f24a0ebcfcb1b68474e13`, and `EGADAVE.DAV`.
  The viewer rejects other versions of the executable because their data
  offsets may differ.

The original game files and DOSBox are not included in this repository. Place
the game files in a `dave` folder at the project root, or pass their folder
path to the viewer. The files are read without being modified.

## Run

From the project root in PowerShell:

```powershell
dotnet run --project .\NativeDave\NativeDave.csproj
```

To use game files from another folder:

```powershell
dotnet run --project .\NativeDave\NativeDave.csproj -- "C:\path\to\game"
```

Select a level and use the horizontal scrollbar to explore it. Click **Play
level 1** to try the prototype:

- Left/Right arrows: move
- Space or Up: jump
- R: restart; Escape: return to the viewer

Movement and collisions are approximate and have not yet been matched to the
original game. Collectibles, hazards, enemies, scoring, and level completion
are not implemented.

## Verify

With the required game files in the root `dave` folder, run:

```powershell
dotnet run --project .\NativeDave.Tests\NativeDave.Tests.csproj
```

## References

- [Dangerous Dave reverse engineering and level editor](https://github.com/yo-yo-yo-jbo/dangerous_dave)
- [ModdingWiki: Dangerous Dave level format](https://moddingwiki.shikadi.net/wiki/Dangerous_Dave_Level_format)
- [ModdingWiki: Dangerous Dave tileset format](https://moddingwiki.shikadi.net/wiki/Dangerous_Dave_Tileset_Format)
