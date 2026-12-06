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

The first C# tool is a Windows level viewer. It reads all ten level grids and
the original EGA tiles without changing the game files. Select a level and use
the horizontal scrollbar to explore it. This is an inspection tool, not yet
the playable remake. Monster paths, sounds, and gameplay remain to be examined.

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
   - Set up the C# project and read the user's original data without changing it.
   - Render a level and implement scrolling, movement, jumping, and collisions.
   - Done when the first level can be navigated in Windows without DOSBox.
3. **Implement game mechanics**
   - Add collectibles, trophy and door progression, hazards, enemies, weapons,
     jetpack, scoring, lives, sound, and warp zones as their behavior is verified.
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
