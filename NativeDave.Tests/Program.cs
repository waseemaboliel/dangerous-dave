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
foreach (bool left in new[] { false, true })
{
    Color[] sprite = GameData.ReadPlayerSprite(ega, left);
    Check(sprite.Length == 23 * 16 && sprite.Any(pixel => pixel.A == 0)
        && sprite.Any(pixel => pixel.A == 255 && pixel.ToArgb() == Color.Black.ToArgb())
        && sprite.Any(pixel => pixel.A == 255 && pixel.ToArgb() != Color.Black.ToArgb()),
        $"Player sprite and mask load ({(left ? "left" : "right")})");
}
ExpectInvalid(() => GameData.ReadLevels(exe[..100]), "Truncated executable");
byte[] modifiedExe = (byte[])exe.Clone();
modifiedExe[0] ^= 1;
ExpectInvalid(() => GameData.ReadLevels(modifiedExe), "Unsupported executable");
ExpectInvalid(() => GameData.ReadEgaTiles(ega[..100]), "Truncated EGA data");
byte[] modifiedEga = (byte[])ega.Clone();
Array.Fill(modifiedEga, (byte)0xff, 4, 4);
ExpectInvalid(() => GameData.ReadEgaTiles(modifiedEga), "Invalid EGA tile offset");
ExpectInvalid(() => GameData.ReadPlayerSprite(ega[..100], false), "Truncated player sprite table");

byte[] map = new byte[GameData.Width * GameData.Height];
for (int x = 0; x < GameData.Width; x++) map[9 * GameData.Width + x] = 17;
map[8 * GameData.Width + 6] = 17;
map[5 * GameData.Width + 2] = 17;
map[8 * GameData.Width + 4] = 10;
var movement = new PlayerMovement(new Level(map, 32, 144, 0x24));
Check(movement.OnGround && movement.Y == 128, "Player spawns with feet at the documented position");
for (int i = 0; i < 60; i++) movement.Update(false, true, false);
Check(Math.Abs(movement.X - 84) < 0.01 && movement.Y == 128, "Walking passes a trophy and stops at a wall");
movement.Reset();
movement.Update(false, false, true);
Check(movement.Y < 128 && !movement.OnGround, "Jump leaves the floor");
float minimumY = movement.Y;
for (int i = 0; i < 120; i++)
{
    movement.Update(false, false, true);
    minimumY = Math.Min(minimumY, movement.Y);
}
Check(movement.OnGround && movement.Y == 128 && minimumY >= 96, "Ceiling blocks jump and holding jump does not repeat it");
movement.Reset();
for (int i = 0; i < 120; i++) movement.Update(true, false, false);
Check(movement.X == 0, "Player cannot leave the left edge");
var openMap = new byte[GameData.Width * GameData.Height];
for (int x = 0; x < GameData.Width; x++) openMap[9 * GameData.Width + x] = 17;
var openMovement = new PlayerMovement(new Level(openMap, 32, 144, 0x24));
for (int i = 0; i < 300; i++) openMovement.Update(false, true, false);
Check(openMovement.CameraX > 0 && openMovement.CameraX <= 1280, "Camera follows movement and stays in bounds");
var firstLevel = new PlayerMovement(levels[0]);
for (int i = 0; i < 40; i++) firstLevel.Update(false, true, i == 0);
Check(firstLevel.OnGround && firstLevel.Y == 96 && firstLevel.X > 64, "Player can jump onto the first level platform");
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
