# Dangerous Dave native remake plan

## Goal

Build a Windows version that runs without DOSBox, recreates the original game,
and supports editing levels and adding more than the original ten. Keep the
existing DOS game available as a reference for comparisons.

## Starting point

- `dave/DAVE.EXE` is the unpacked executable from the reference repository.
  Its SHA-1 is `9e572f0320ca759bea8f24a0ebcfcb1b68474e13`.
- `dave/EGADAVE.DAV` contains EGA graphics; `dave/DSCORES.DAV` contains high
  scores. Keep both, along with DOSBox and its launcher.
- The reference describes ten levels of 100 by 10 tiles, each with additional
  monster-path data. The executable also contains VGA graphics and sound data.
- The repository includes an editor and reverse-engineering notes, not a
  complete native game implementation.

## Approach

Use C# and a suitable 2D game framework, subject to checking the installed
Windows development tools. Write the remake separately from the DOS files.
Use the reference material to understand the format and behavior, and use
locally supplied original game data rather than distributing game assets.
The reference repository has no visible license file; check permissions before
copying its code or redistributing its assets.

## Current progress

The C# Windows app reads all ten level grids and original EGA tiles without
changing the game files. The viewer can launch an early levels 1 to 3
prototype with the original masked player sprites, walking, jumping, basic
tile collisions, and a following camera. Treasures increase the score; taking
the trophy and reaching the door advances to the next level. Level 3 adds
spiders circling near their starting positions, a gun, enemy shots, and a jetpack.
Red and green fire, water, and enemies cost one of three lives; a spider also
dies on contact with Dave. Collected items and score remain after respawn, and
defeated spiders stay gone. Losing all lives ends the
game. Completing level 3 ends the prototype. The temporary viewer selector can
start levels 1-3 with three lives and no previous progress; levels 4-10 remain
view-only. R restarts from
the selected starting level and clears progress. Use
Left/Right to move, Space or Up to jump, Ctrl to shoot, J to toggle the
jetpack, Up/Space or Down to fly, and Escape to return to the viewer. Jetpack
fuel cannot currently be refilled; restart if it runs out before reaching the
door.

The game now loads original EGA frames for walking, raised-arm jumping, jetpack
flight, spiders, projectiles, and explosions. Fire, water, and trophies animate,
and an original-style HUD displays score, lives, equipment, and fuel. Death
briefly shows an explosion before respawning. The viewer remains static.

Physics, collisions, and interactions are provisional and have not yet been
compared against DOSBox. Spider movement, shot timing, and jetpack behavior
are approximations. Animation timing, HUD layout, and death timing also need
comparison with the original. The first three levels are not yet verified as
exact reproductions. Extra lives from points, sound, warp zones, other enemy
types, and progression beyond level 3 are not implemented. Monster behavior
and sounds still need investigation.
The original level's spider path is a wide loop; the current local orbit is
an intentional, more contained approximation. Shots now disappear when they
leave the visible screen. The level 3 trophy landing is more forgiving thanks
to a short ledge-jump grace period, narrower fire collision, and slightly
expanded trophy and jetpack pickup reach.
The level 2 opening jump was adjusted with longer airtime and so the low
ceiling no longer cancels upward momentum; automated checks cover multiple
takeoff timings.
Automated checks also complete a route through levels 1 to 3, including
defeating the spiders and using the jetpack, and cover several level 3
trophy landing timings and both screen edges for shots.

From this folder, run:

```powershell
dotnet run --project .\NativeDave\NativeDave.csproj
```

The viewer requires the installed .NET 10 SDK and the exact unpacked
`DAVE.EXE` described above, plus `EGADAVE.DAV`. To use another game directory,
pass its path after `--`. It rejects unsupported or modified executables rather
than assuming the offsets match.

Run the parser checks with:

```powershell
dotnet run --project .\NativeDave.Tests\NativeDave.Tests.csproj
```

## Milestones

1. **Verify and document the data**
   - Confirm the documented level offsets and tile values against this exact
     executable. Identify graphics, level starts, monster data, and sounds.
   - Record observations and compare representative levels with DOSBox.
   - Done when a small inspection tool can read all ten level grids and report
     meaningful errors for an unsupported or damaged executable.
2. **Create a native playable slice**
   - Done: set up the C# project and read the original data without changing it.
   - In progress: level 1 has basic walking, jumping, collisions, and scrolling;
     compare and refine movement and collision behavior against DOSBox.
   - Done when the first level can be navigated reliably in Windows without
     DOSBox and the basic movement has been compared with the original.
3. **Implement game mechanics**
   - In progress: treasures, scoring, trophy, door, hazards, lives, game over,
     spiders, gun, jetpack, and transitions through level 3 work in the
     prototype; compare their behavior with the original. Automated routes
     complete the first three levels.
   - Add other enemies, extra lives, sound, warp zones, and further level
     transitions as their behavior is verified.
   - Compare movement, interactions, and progression against the DOS version.
   - Done when the original ten levels can be played through.
4. **Support custom levels**
   - Define an editable level format and a campaign list independent of the
     original executable's ten-level limit. Preserve original level data.
   - Add an editor appropriate to the discovered format, including validation.
   - Done when a modified level and an additional eleventh level can be saved,
     loaded, and played through.
5. **Polish and package**
   - Add controls and setup documentation, clear errors for missing game data,
     and a straightforward Windows build/run process.
   - Check all levels and key mechanics; document known differences.

## Verification

- Test the data reader with the matching executable and malformed inputs.
- Add focused tests for level parsing, collisions, progression, and custom-level
  loading as those features are implemented.
- Run the native game and compare representative mechanics and levels with
  DOSBox. Verify the extra level works without changing the original files.

## References

- [Dangerous Dave reverse engineering and level editor](https://github.com/yo-yo-yo-jbo/dangerous_dave)
- [ModdingWiki: Dangerous Dave](https://moddingwiki.shikadi.net/wiki/Dangerous_Dave)
- [ModdingWiki: Dangerous Dave level format](https://moddingwiki.shikadi.net/wiki/Dangerous_Dave_Level_format)
- [ModdingWiki: Dangerous Dave tileset format](https://moddingwiki.shikadi.net/wiki/Dangerous_Dave_Tileset_Format)
- [Let's Make Dangerous Dave: game behavior and graphics](https://www.maizure.org/projects/lets-make-dangerous-dave/index.html)
