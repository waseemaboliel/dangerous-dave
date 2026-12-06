using NativeDave;

string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
string game = Path.Combine(root, "dave");
byte[] exe = File.ReadAllBytes(Path.Combine(game, "DAVE.EXE"));
byte[] ega = File.ReadAllBytes(Path.Combine(game, "EGADAVE.DAV"));

Level[] levels = GameData.ReadLevels(exe);
Check(levels.Length == 10 && levels.All(level => level.Tiles.Length == 1000), "All ten 100x10 levels load");
Check(levels[0].Tiles.Take(10).All(tile => tile == 17), "Level 1 begins with the expected tiles");
Check(levels[0].StartX == 32 && levels[0].StartY == 144 && levels[0].MotionFlags == 0x24, "Level 1 initial state");
Check(levels[8].StartX == 96 && levels[8].StartY == 32 && levels[8].MotionFlags == 0x28, "Level 9 initial state");
Color[][] tiles = GameData.ReadEgaTiles(ega);
Check(tiles.Length == 53 && tiles.All(tile => tile.Length == 256), "All EGA map tiles load");
Check(tiles[0].All(pixel => pixel.ToArgb() == Color.Black.ToArgb()), "Empty tile is black");
byte[] planarSample = (byte[])ega.Clone();
int firstTile = BitConverter.ToInt32(planarSample, 4);
Array.Clear(planarSample, firstTile, 128);
planarSample[firstTile] = 0x80;
planarSample[firstTile + 2] = 0x40;
planarSample[firstTile + 4] = 0x20;
planarSample[firstTile + 6] = 0x10;
Color[] sample = GameData.ReadEgaTiles(planarSample)[0];
Check(sample[0].ToArgb() == Color.FromArgb(85, 85, 85).ToArgb()
    && sample[1].ToArgb() == Color.FromArgb(170, 0, 0).ToArgb()
    && sample[2].ToArgb() == Color.FromArgb(0, 170, 0).ToArgb()
    && sample[3].ToArgb() == Color.FromArgb(0, 0, 170).ToArgb(), "EGA bit planes decode in the correct order");
ExpectInvalid(() => GameData.ReadLevels(exe[..100]), "Truncated executable");
byte[] modifiedExe = (byte[])exe.Clone();
modifiedExe[0] ^= 1;
ExpectInvalid(() => GameData.ReadLevels(modifiedExe), "Unsupported executable");
ExpectInvalid(() => GameData.ReadEgaTiles(ega[..100]), "Truncated EGA data");
byte[] modifiedEga = (byte[])ega.Clone();
Array.Fill(modifiedEga, (byte)0xff, 4, 4);
ExpectInvalid(() => GameData.ReadEgaTiles(modifiedEga), "Invalid EGA tile offset");
Console.WriteLine("All checks passed.");

static void Check(bool condition, string name)
{
    if (!condition) throw new Exception($"FAILED: {name}");
    Console.WriteLine($"PASS: {name}");
}

static void ExpectInvalid(Action action, string name)
{
    try { action(); }
    catch (InvalidDataException) { Console.WriteLine($"PASS: {name}"); return; }
    throw new Exception($"FAILED: {name}");
}
