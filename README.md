# Dangerous Dave native remake

A C# project exploring a native Windows remake of the original DOS game.
It currently includes a viewer for all ten maps and an early playable prototype
for levels 1 to 3. See [plan.md](plan.md) for the next steps.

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

Select a level and use the horizontal scrollbar to explore it. To test, choose
level 1, 2, or 3 and click **Play level N**. Each test starts with three lives
and no previous score or equipment; levels 4-10 are view-only for now.

- Left/Right arrows: move
- Space or Up: jump
- Ctrl: fire after picking up the gun
- J: toggle the jetpack after picking it up; Up or Space ascends, Down descends
- R: restart; Escape: return to the viewer

Movement and collisions are approximate and have not yet been matched to the
original game. Collect treasures for points, get the trophy, and reach the
door to advance. Red and green fire, water, spiders, and enemy shots cost one
of three lives. Touching a spider also defeats that spider;
collected items and score are retained on respawn, and defeated spiders stay
gone. After the last life, press R to start again. R restarts from the level you
selected and restores the spiders.
Only one player shot can be active at a time; it disappears on impact or when
it leaves the visible screen.

The game uses the original EGA artwork for walking, jumping, jetpack flight,
spiders, shots, explosions, animated fire, water and trophies, plus an
original-style score and equipment display. After a death, a brief explosion
plays before Dave respawns.

The prototype ends after level 3. The jetpack has limited fuel and cannot be
refilled; if it runs out before you reach the door, restart with R. Spider
movement, shots, and jetpack behavior are provisional rather than exact
recreations. Spiders circle near their starting positions rather than using
the original level's wide path. Fire edges and trophy/jetpack pickups have
slightly forgiving collision boundaries. Extra lives from points, sound, warp
zones, and later levels are not implemented yet. Animation timing, HUD layout,
death timing, and gameplay have not been fully matched against the DOS game;
the first three levels are playable but not yet verified as exact reproductions.

## Verify

With the required game files in the root `dave` folder, run:

```powershell
dotnet run --project .\NativeDave.Tests\NativeDave.Tests.csproj
```

## References

- [Dangerous Dave reverse engineering and level editor](https://github.com/yo-yo-yo-jbo/dangerous_dave)
- [ModdingWiki: Dangerous Dave level format](https://moddingwiki.shikadi.net/wiki/Dangerous_Dave_Level_format)
- [ModdingWiki: Dangerous Dave tileset format](https://moddingwiki.shikadi.net/wiki/Dangerous_Dave_Tileset_Format)
- [Let's Make Dangerous Dave: game behavior and graphics](https://www.maizure.org/projects/lets-make-dangerous-dave/index.html)
