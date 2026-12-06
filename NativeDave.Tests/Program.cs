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
Check(levels[2].Monsters.Length == 2 && levels[2].Monsters[0].X == 951 && levels[2].Monsters[1].X == 711
    && levels[2].Monsters.All(monster => monster.Y == 69) && levels[2].Path.Length == 51
    && levels[2].Path[0] == new PathStep(5, 3), "Original level 3 spider spawns and path load");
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
Color[][] spiders = GameData.ReadSpiderSprites(ega);
Check(spiders.Length == 4 && spiders.All(frame => frame.Length == Spider.Width * Spider.Height
    && frame.Any(pixel => pixel.A == 0) && frame.Any(pixel => pixel.A == 255)), "Spider animation frames load with transparency");
GameSprites sprites = GameData.ReadGameSprites(ega);
Check(sprites.Player.Length == 14 && sprites.Player.All(frame => frame.Length == 23 * 16
    && frame.Any(pixel => pixel.A == 0) && frame.Any(pixel => pixel.A == 255)),
    "All walking, jumping, and jetpack frames load with their masks");
Check(!sprites.Player[(int)PlayerFrame.JumpRight].SequenceEqual(sprites.Player[(int)PlayerFrame.StandRight])
    && !sprites.Player[(int)PlayerFrame.JetRight1].SequenceEqual(sprites.Player[(int)PlayerFrame.JumpRight])
    && !sprites.Player[(int)PlayerFrame.JumpLeft].SequenceEqual(sprites.Player[(int)PlayerFrame.StandLeft]),
    "Jumping and jetpack use distinct original player graphics");
Check(sprites.PlayerShots.Length == 2 && sprites.PlayerShots.All(frame => frame.Length == 15 * 3)
    && sprites.EnemyShots.Length == 6 && sprites.EnemyShots.All(frame => frame.Length == 19 * 3)
    && sprites.Explosions.Length == 4 && sprites.Explosions.All(frame => frame.Length == 15 * 13),
    "Projectile and explosion animation frames load");
Check(sprites.Hud.Length == 8 && sprites.Digits.Length == 10
    && sprites.Digits.All(frame => frame.Length == 7 * 10)
    && !sprites.Digits[9].SequenceEqual(sprites.Digits[0]),
    "Original HUD and all ten digits, including the final image, load");
ExpectInvalid(() => GameData.ReadLevels(exe[..100]), "Truncated executable");
byte[] modifiedExe = (byte[])exe.Clone();
modifiedExe[0] ^= 1;
ExpectInvalid(() => GameData.ReadLevels(modifiedExe), "Unsupported executable");
ExpectInvalid(() => GameData.ReadEgaTiles(ega[..100]), "Truncated EGA data");
byte[] modifiedEga = (byte[])ega.Clone();
Array.Fill(modifiedEga, (byte)0xff, 4, 4);
ExpectInvalid(() => GameData.ReadEgaTiles(modifiedEga), "Invalid EGA tile offset");
ExpectInvalid(() => GameData.ReadPlayerSprite(ega[..100], false), "Truncated player sprite table");
ExpectInvalid(() => GameData.ReadSpiderSprites(ega[..100]), "Truncated spider sprite table");
ExpectInvalid(() => GameData.ReadGameSprites(ega[..100]), "Truncated game animation table");
ExpectInvalid(() => GameData.ReadGameSprites(ega[..^9]), "Truncated final HUD digit");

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
Check(GameAnimation.Player(openMovement, false, 0) == PlayerFrame.StandRight,
    "Standing Dave uses the idle frame");
openMovement.Update(false, true, false);
Check(GameAnimation.Player(openMovement, false, 0) == PlayerFrame.WalkRight1
    && GameAnimation.Player(openMovement, false, 16) == PlayerFrame.WalkRight2,
    "Walking Dave cycles through different frames");
openMovement.Update(false, false, true);
Check(GameAnimation.Player(openMovement, false, 0) == PlayerFrame.JumpRight
    && GameAnimation.Player(openMovement, true, 0) == PlayerFrame.JetRight1
    && GameAnimation.Player(openMovement, true, 16) == PlayerFrame.JetRight3,
    "Airborne and jetpack states select their own animation frames");
openMovement.Update(true, false, false, flying: true);
Check(GameAnimation.Player(openMovement, false, 0) == PlayerFrame.JumpLeft
    && GameAnimation.Player(openMovement, true, 0) == PlayerFrame.JetLeft1,
    "Airborne and jetpack graphics follow Dave's direction");
openMovement.Reset();
foreach ((byte tile, byte next, byte last) in new (byte, byte, byte)[]
    { (6, 7, 9), (10, 11, 14), (25, 26, 28), (36, 37, 40) })
{
    Check(GameAnimation.Tile(tile, 0, 0) == tile && GameAnimation.Tile(tile, 0, 10) == next
        && GameAnimation.Tile(tile, 0, (last - tile + 1) * 10) == tile,
        $"Animated tile {tile} advances and loops");
}
Check(GameAnimation.Tile(17, 0, 30) == 17, "Solid tiles are not animated");
for (int i = 0; i < 300; i++) openMovement.Update(false, true, false);
Check(openMovement.CameraX > 0 && openMovement.CameraX <= 1280, "Camera follows movement and stays in bounds");
var firstLevel = new PlayerMovement(levels[0]);
bool reachedFirstPlatform = false;
for (int i = 0; i < 60; i++)
{
    firstLevel.Update(false, true, i == 0);
    if (firstLevel.OnGround && firstLevel.Y == 96 && firstLevel.X > 64)
    {
        reachedFirstPlatform = true;
        break;
    }
}
Check(reachedFirstPlatform, "Player can jump onto the first level platform");
byte[] ledgeMap = (byte[])openMap.Clone();
for (int x = 4; x < 12; x++) ledgeMap[9 * GameData.Width + x] = 0;
var ledge = new PlayerMovement(new Level(ledgeMap, 48, 144, 0x24));
while (ledge.OnGround) ledge.Update(false, true, false);
float ledgeY = ledge.Y;
ledge.Update(false, true, true);
Check(ledge.Y < ledgeY, "Jump still works immediately after walking off a ledge");
var lateJump = new PlayerMovement(new Level(ledgeMap, 48, 144, 0x24));
while (lateJump.OnGround) lateJump.Update(false, true, false);
for (int tick = 0; tick < 6; tick++) lateJump.Update(false, true, false);
float lateY = lateJump.Y;
lateJump.Update(false, true, true);
Check(lateJump.Y > lateY, "Ledge jump grace expires in midair");
for (int jumpDelay = 0; jumpDelay <= 16; jumpDelay += 2)
foreach (int holdTicks in new[] { 1, 20 })
{
    var opening = new LevelSession(levels[1]);
    bool landed = false;
    for (int tick = 0; tick < 60 && opening.Deaths == 0; tick++)
    {
        opening.Update(false, true, tick >= jumpDelay && tick < jumpDelay + holdTicks);
        if (opening.Player.OnGround && opening.Player.Y == 96 && opening.Player.X >= 52)
        {
            landed = true;
            break;
        }
    }
    Check(landed, $"Level 2 opening jump succeeds after {jumpDelay} running ticks with jump held for {holdTicks} ticks");
}
foreach (int movementDelay in new[] { 2, 4, 6 })
{
    var opening = new LevelSession(levels[1]);
    bool landed = false;
    for (int tick = 0; tick < 60 && opening.Deaths == 0; tick++)
    {
        opening.Update(false, tick >= movementDelay, tick == 0);
        if (opening.Player.OnGround && opening.Player.Y == 96 && opening.Player.X >= 52)
        {
            landed = true;
            break;
        }
    }
    Check(landed, $"Level 2 opening jump succeeds when moving {movementDelay} ticks after jumping");
}
var route = new LevelSession(levels[..2]);
// Each digit is a five-tick action: left, idle, right, then the same three with a jump.
RunRoute(route, "52222111231122221412222201522222");
Check(route.HasTrophy && !route.Completed && route.Score == 1200, "Original level 1 trophy is reachable");
RunRoute(route, "222222222222000000000000");
Check(route.LevelNumber == 2 && !route.Completed && route.Score == 3300 && route.Lives == 3
    && !route.HasTrophy && route.Player.X == levels[1].StartX && route.Player.Y == levels[1].StartY - PlayerMovement.Height
    && route.Level.Tiles.SequenceEqual(levels[1].Tiles),
    "Original level 1 leads to level 2 with score and lives intact");
string level2Route = "522222225222222222222222114100212105021222522222222222252222"
    + "222222222222111000000002100020002111222251222222111222251222"
    + "22211122521112402122230000003212222222222222222222222222222";
var selectedLevel2 = new LevelSession(levels[..3], startingLevel: 2);
Check(selectedLevel2.LevelNumber == 2 && selectedLevel2.Lives == 3 && selectedLevel2.Score == 0
    && selectedLevel2.Player.X == levels[1].StartX && selectedLevel2.Player.Y == levels[1].StartY - PlayerMovement.Height,
    "Selecting level 2 starts at its original spawn with three lives");
RunRoute(selectedLevel2, level2Route, stopOnLevelChange: true);
Check(selectedLevel2.LevelNumber == 3 && selectedLevel2.Lives == 3 && selectedLevel2.Score == 3000,
    "Selecting level 2 still advances to level 3");
selectedLevel2.Restart();
Check(selectedLevel2.LevelNumber == 2 && selectedLevel2.Lives == 3 && selectedLevel2.Score == 0
    && selectedLevel2.Player.X == levels[1].StartX,
    "Restart returns to the selected starting level after progression");
var selectedLevel3 = new LevelSession(levels[..3], startingLevel: 3);
Check(selectedLevel3.LevelNumber == 3 && selectedLevel3.Lives == 3 && selectedLevel3.Score == 0
    && selectedLevel3.Player.X == levels[2].StartX && selectedLevel3.Player.Y == levels[2].StartY - PlayerMovement.Height
    && selectedLevel3.Spiders.Count == 2,
    "Selecting level 3 starts at its original spawn with three lives and both spiders");
RunRoute(selectedLevel3, "52222222225222", fire: true);
for (int tick = 0; tick < 1000 && selectedLevel3.Deaths == 0; tick++)
    selectedLevel3.Update(false, true, false);
Check(selectedLevel3.Deaths == 1 && selectedLevel3.Lives == 2 && selectedLevel3.HasGun,
    "Selected level retains normal death and pickup behavior");
selectedLevel3.Restart();
Check(selectedLevel3.LevelNumber == 3 && selectedLevel3.Lives == 3 && selectedLevel3.Deaths == 0
    && selectedLevel3.Score == 0 && !selectedLevel3.HasGun && selectedLevel3.Spiders.Count == 2
    && selectedLevel3.Level.Tiles.SequenceEqual(levels[2].Tiles),
    "Restart restores the selected level, lives, enemies, and pickups");
foreach (int invalidLevel in new[] { 0, 4 })
{
    try { _ = new LevelSession(levels[..3], invalidLevel); }
    catch (ArgumentOutOfRangeException) { Console.WriteLine($"PASS: Invalid starting level {invalidLevel} is rejected"); continue; }
    throw new Exception($"FAILED: Invalid starting level {invalidLevel} was accepted");
}
RunRoute(route, level2Route);
Check(route.Completed && route.LevelNumber == 2 && route.HasTrophy && route.Lives == 3 && route.Score == 6300,
    "Original level 2 trophy and door are reachable without touching hazards");
var threeLevels = new LevelSession(levels[..3]);
RunRoute(threeLevels, "52222111231122221412222201522222");
RunRoute(threeLevels, "222222222222000000000000");
RunRoute(threeLevels, level2Route, stopOnLevelChange: true);
Check(threeLevels.LevelNumber == 3 && !threeLevels.Completed && threeLevels.Lives == 3
    && threeLevels.Score == 6300 && threeLevels.Spiders.Count == 2 && !threeLevels.HasTrophy,
    "Completing level 2 starts level 3 with both spiders and the score intact");
var level3 = threeLevels;
RunRoute(level3, "52222222225222", fire: true);
Check(level3.HasGun && level3.Lives == 3, "Original level 3 gun is reachable");
for (int tick = 0; tick < 5; tick++) level3.Update(false, false, false, fire: true);
string level3Route = "2222224222222222252222222214222222221422222221142222222214222222"
    + "2225222222211422222220142222222225222222222222222252222222222122";
RunRoute(level3, level3Route[..31], fire: true);
for (int tick = 0; tick < 125; tick++) level3.Update(false, false, false, fire: true);
RunRoute(level3, level3Route[31..], fire: true);
Check(level3.JetpackFuel > 0 && level3.Spiders.Count == 0 && level3.Lives == 3,
    "Original level 3 spiders can be defeated and the jetpack reached");
RunRoute(level3, "2", fire: true);
Check(level3.HasTrophy && !level3.Completed, "Original level 3 trophy is reachable");
bool toggleFlight = true;
foreach (char digit in "544555444444444")
{
    int action = digit - '0';
    for (int tick = 0; tick < 5; tick++)
    {
        level3.Update(action % 3 == 0, action % 3 == 2, action / 3 == 1,
            fire: true, toggleJetpack: toggleFlight, down: action / 3 == 2);
        toggleFlight = false;
    }
}
Check(level3.Completed && level3.Lives == 3 && level3.JetpackFuel > 0,
    "Original level 3 door is reachable using the jetpack");
var level3FireWalk = new LevelSession(levels[2] with { Monsters = [] });
for (int tick = 0; tick < 60 && level3FireWalk.Deaths == 0; tick++)
    level3FireWalk.Update(false, true, false);
Check(level3FireWalk.Deaths == 1 && level3FireWalk.Lives == 2,
    "Walking into the first green fire in level 3 costs a life");
var level3FireJump = new LevelSession(levels[2] with { Monsters = [] });
for (int tick = 0; tick < 90 && level3FireJump.Deaths == 0; tick++)
    level3FireJump.Update(false, level3FireJump.Player.X < 110, tick == 0);
Check(level3FireJump.Deaths == 0 && level3FireJump.Player.X >= 108 && level3FireJump.Player.OnGround,
    "Dave can jump over the first green fire in level 3 and land safely");
foreach ((int start, int moving) in new[] { (960, 67), (960, 80), (968, 61), (968, 74),
    (976, 58), (976, 60), (984, 57), (984, 59) })
{
    var landing = new LevelSession(levels[2] with { StartX = start, StartY = 96, Monsters = [] });
    for (int tick = 0; tick < 140 && landing.Deaths == 0; tick++)
        landing.Update(false, tick < moving, tick == 0);
    Check(landing.Deaths == 0 && landing.JetpackFuel > 0 && landing.HasTrophy,
        $"Level 3 trophy and jetpack landing works from {start} after {moving} moving ticks");
}

byte[] objectiveMap = (byte[])openMap.Clone();
objectiveMap[8 * GameData.Width + 3] = 2;
objectiveMap[8 * GameData.Width + 4] = 47;
objectiveMap[8 * GameData.Width + 5] = 10;
var originalLevel = new Level(objectiveMap, 32, 144, 0x24);
var session = new LevelSession(originalLevel);
for (int i = 0; i < 11; i++) session.Update(false, true, false);
Check(!session.Completed && !session.HasTrophy && session.Score == 0, "Door does not finish the level without a trophy");
for (int i = 0; i < 20; i++) session.Update(false, true, false);
Check(session.HasTrophy && session.Score == 1100 && session.Level.Tiles[8 * GameData.Width + 4] == 0
    && session.Level.Tiles[8 * GameData.Width + 5] == 0, "Items and trophy are collected once and scored");
for (int i = 0; i < 40 && !session.Completed; i++) session.Update(true, false, false);
Check(session.Completed && session.Score == 3100, "Returning to the door with the trophy completes the level");
for (int i = 0; i < 10; i++) session.Update(false, true, false);
Check(session.Score == 3100, "Completed level does not award the door repeatedly");
session.Restart();
Check(!session.Completed && !session.GameOver && !session.HasTrophy && session.Score == 0 && session.Deaths == 0 && session.Lives == 3
    && session.Level.Tiles[8 * GameData.Width + 4] == 47 && session.Level.Tiles[8 * GameData.Width + 5] == 10
    && originalLevel.Tiles[8 * GameData.Width + 4] == 47, "Restart restores items without modifying the original level");

foreach (byte hazard in new byte[] { 6, 9, 25, 26, 27, 28, 36, 40 })
{
    byte[] hazardMap = (byte[])openMap.Clone();
    hazardMap[8 * GameData.Width + 3] = 48;
    hazardMap[8 * GameData.Width + 5] = hazard;
    var hazardSession = new LevelSession(new Level(hazardMap, 32, 144, 0x24));
    for (int i = 0; i < 40 && hazardSession.Deaths == 0; i++) hazardSession.Update(false, true, false);
    Check(hazardSession.Deaths == 1 && hazardSession.Lives == 2 && !hazardSession.GameOver
        && hazardSession.Player.X == 32 && hazardSession.Player.Y == 128
        && hazardSession.Score == 50 && hazardSession.Level.Tiles[8 * GameData.Width + 3] == 0,
        $"Hazard {hazard} respawns player and retains collected items");
}

byte[] lifeMap = (byte[])objectiveMap.Clone();
lifeMap[8 * GameData.Width + 6] = 6;
var campaign = new LevelSession([new Level(lifeMap, 32, 144, 0x24), levels[1]]);
for (int i = 0; i < 50 && campaign.Deaths == 0; i++) campaign.Update(false, true, false);
Check(campaign.Lives == 2 && campaign.HasTrophy && campaign.Score == 1100, "A death costs one life and keeps level progress");
for (int i = 0; i < 20 && campaign.LevelNumber == 1; i++) campaign.Update(false, true, false);
Check(campaign.LevelNumber == 2 && campaign.Lives == 2 && campaign.Score == 3100 && !campaign.HasTrophy,
    "Level transition preserves remaining lives and score but clears trophy");
campaign.Restart();
Check(campaign.LevelNumber == 1 && campaign.Lives == 3 && campaign.Score == 0 && campaign.Deaths == 0
    && !campaign.GameOver && !campaign.HasTrophy && campaign.Level.Tiles[8 * GameData.Width + 4] == 47,
    "Restart from level 2 resets the campaign");

byte[] fatalMap = (byte[])openMap.Clone();
fatalMap[8 * GameData.Width + 3] = 6;
var fatal = new LevelSession([new Level(fatalMap, 32, 144, 0x24), levels[1]]);
for (int i = 0; i < 100 && !fatal.GameOver; i++) fatal.Update(false, true, false);
Check(fatal.GameOver && fatal.Lives == 0 && fatal.Deaths == 3, "Third hazard ends the game");
float finalX = fatal.Player.X;
for (int i = 0; i < 30; i++) fatal.Update(false, true, false);
Check(fatal.GameOver && fatal.Player.X == finalX && fatal.Deaths == 3, "Game over freezes gameplay");
fatal.Restart();
Check(!fatal.GameOver && fatal.Lives == 3 && fatal.Deaths == 0 && fatal.LevelNumber == 1 && fatal.Player.X == 32,
    "Restart after game over restores lives and the starting level");

var movingSpider = new Spider(new MonsterSpawn(100, 50, 0, 20));
float minSpiderX = movingSpider.X, maxSpiderX = movingSpider.X;
float minSpiderY = movingSpider.Y, maxSpiderY = movingSpider.Y;
for (int i = 0; i < 1800; i++)
{
    movingSpider.Update();
    minSpiderX = Math.Min(minSpiderX, movingSpider.X);
    maxSpiderX = Math.Max(maxSpiderX, movingSpider.X);
    minSpiderY = Math.Min(minSpiderY, movingSpider.Y);
    maxSpiderY = Math.Max(maxSpiderY, movingSpider.Y);
}
Check(minSpiderX >= 80 && maxSpiderX <= 120 && minSpiderY >= 50 && maxSpiderY <= 74
    && movingSpider.X == 100 && movingSpider.Y == 50,
    "Spider repeatedly circles near its starting position without drifting");

Level MonsterLevel(byte[] tiles, int playerX, int spiderX) => new(tiles, playerX, 144, 0x24)
{
    Path = [new PathStep(0, 0)],
    Monsters = [new MonsterSpawn(spiderX, 128, 0, 20)]
};
var contact = new LevelSession(MonsterLevel((byte[])openMap.Clone(), 32, 80) with
{
    Monsters = [new MonsterSpawn(80, 128, 0, 20), new MonsterSpawn(240, 128, 0, 20)]
});
Spider untouchedSpider = contact.Spiders[1];
for (int i = 0; i < 35 && contact.Deaths == 0; i++) contact.Update(false, true, false);
Check(contact.Deaths == 1 && contact.Lives == 2 && contact.Player.X == 32,
    "Touching a spider costs a life and respawns Dave");
Check(contact.Spiders.Count == 1 && ReferenceEquals(contact.Spiders[0], untouchedSpider) && contact.Score == 0,
    "Only the spider hit by Dave is defeated, without awarding shot points");
contact.Restart();
Check(contact.Spiders.Count == 2, "Restart restores a spider defeated by contact");
var enemyFire = new LevelSession(MonsterLevel((byte[])openMap.Clone(), 32, 120));
bool sawEnemyShot = false;
for (int i = 0; i < 400 && enemyFire.Deaths == 0; i++)
{
    enemyFire.Update(false, false, false);
    if (enemyFire.EnemyShot is { Direction: -1 }) sawEnemyShot = true;
}
Check(sawEnemyShot && enemyFire.Deaths == 1 && enemyFire.Lives == 2 && enemyFire.EnemyShot is null,
    "Visible spider shoots toward Dave and its projectile costs a life");

byte[] gunMap = (byte[])openMap.Clone();
gunMap[8 * GameData.Width + 2] = 20;
var combat = new LevelSession(MonsterLevel(gunMap, 32, 90));
combat.Update(false, false, false);
Check(combat.HasGun && combat.Level.Tiles[8 * GameData.Width + 2] == 0, "Gun pickup enables firing");
for (int i = 0; i < 60 && combat.Spiders.Count > 0; i++) combat.Update(false, false, false, fire: true);
Check(combat.Spiders.Count == 0 && combat.Score == 300 && combat.Lives == 3,
    "Player shot defeats a spider and awards points");
byte[] persistenceMap = (byte[])gunMap.Clone();
persistenceMap[8 * GameData.Width + 5] = 6;
var persistence = new LevelSession(new Level(persistenceMap, 32, 144, 0x24)
{
    Monsters = [new MonsterSpawn(90, 128, 0, 32767), new MonsterSpawn(160, 128, 0, 32767)]
});
Spider survivor = persistence.Spiders[1];
for (int tick = 0; tick < 300 && persistence.Spiders.Count == 2; tick++)
    persistence.Update(false, false, false, fire: true);
Check(persistence.Spiders.Count == 1 && ReferenceEquals(persistence.Spiders[0], survivor)
    && persistence.Score == 300 && persistence.Lives == 3,
    "One of two spiders can be defeated");
for (int tick = 0; tick < 60 && persistence.Deaths == 0; tick++)
    persistence.Update(false, true, false, fire: true);
Check(persistence.Deaths == 1 && persistence.Lives == 2 && persistence.Spiders.Count == 1
    && ReferenceEquals(persistence.Spiders[0], survivor) && persistence.Score == 300
    && persistence.HasGun && persistence.PlayerShot is null && persistence.EnemyShot is null,
    "Only the surviving spider remains after Dave dies");
for (int tick = 0; tick < 1000 && persistence.Spiders.Count > 0 && persistence.Deaths == 1; tick++)
    persistence.Update(false, false, false, fire: true);
Check(persistence.Spiders.Count == 0 && persistence.Score == 600 && persistence.Lives == 2,
    "The remaining spider can be defeated after respawning");
for (int tick = 0; tick < 60 && persistence.Deaths == 1; tick++)
    persistence.Update(false, true, false);
Check(persistence.Deaths == 2 && persistence.Lives == 1 && persistence.Spiders.Count == 0
    && persistence.Score == 600,
    "Both defeated spiders stay gone after another death");
persistence.Restart();
Check(persistence.Spiders.Count == 2 && persistence.Score == 0 && persistence.Lives == 3,
    "Restart restores both spiders and resets the level");
byte[] blockedMap = (byte[])gunMap.Clone();
blockedMap[8 * GameData.Width + 5] = 17;
var blockedShot = new LevelSession(MonsterLevel(blockedMap, 32, 120));
blockedShot.Update(false, false, false);
blockedShot.Update(false, false, false, fire: true);
for (int i = 0; i < 60 && blockedShot.PlayerShot is not null; i++) blockedShot.Update(false, false, false);
Check(blockedShot.Spiders.Count == 1 && blockedShot.PlayerShot is null, "Walls block player shots");
byte[] scrollingGunMap = (byte[])openMap.Clone();
scrollingGunMap[8 * GameData.Width + 25] = 20;
foreach (bool left in new[] { false, true })
{
    var screenShot = new LevelSession(new Level(scrollingGunMap, 400, 144, 0x24));
    screenShot.Update(left, !left, false);
    screenShot.Update(false, false, false, fire: true);
    Projectile firstShot = screenShot.PlayerShot ?? throw new Exception("Shot was not created");
    float startingCamera = screenShot.Player.CameraX;
    bool stayedVisible = true;
    for (int tick = 0; tick < 1000 && screenShot.PlayerShot is not null; tick++)
    {
        Projectile current = screenShot.PlayerShot;
        stayedVisible &= current.X + Projectile.Width > screenShot.Player.CameraX
            && current.X < screenShot.Player.CameraX + PlayerMovement.ViewWidth;
        screenShot.Update(false, !left, false, fire: true);
        if (screenShot.PlayerShot is not null && !ReferenceEquals(firstShot, screenShot.PlayerShot))
            throw new Exception("A second shot was fired before the first disappeared.");
    }
    Check(stayedVisible && screenShot.PlayerShot is null && (left || screenShot.Player.CameraX > startingCamera),
        $"Shot disappears at the {(left ? "left" : "right")} edge of the current view");
    screenShot.Update(false, false, false, fire: true);
    Check(screenShot.PlayerShot is not null && !ReferenceEquals(firstShot, screenShot.PlayerShot),
        $"Gun can fire again after the {(left ? "left" : "right")} shot leaves the screen");
}

byte[] jetpackMap = (byte[])openMap.Clone();
jetpackMap[8 * GameData.Width + 2] = 4;
var jetpack = new LevelSession(new Level(jetpackMap, 32, 144, 0x24));
jetpack.Update(false, false, false);
Check(jetpack.JetpackFuel == 510 && jetpack.Level.Tiles[8 * GameData.Width + 2] == 0,
    "Jetpack pickup provides fuel");
jetpack.Update(false, false, true, toggleJetpack: true);
float flyingY = jetpack.Player.Y;
for (int i = 0; i < 5; i++) jetpack.Update(false, false, true, toggleJetpack: true);
Check(jetpack.JetpackActive && jetpack.Player.Y < flyingY && jetpack.JetpackFuel == 504,
    "Jetpack flies upward, consumes fuel, and does not retoggle while held");
jetpack.Update(false, false, false);
float beforeDown = jetpack.Player.Y;
jetpack.Update(false, false, false, down: true);
Check(jetpack.Player.Y > beforeDown, "Jetpack can descend");
jetpack.Update(false, false, false, toggleJetpack: true);
Check(!jetpack.JetpackActive, "Jetpack can be turned off");
jetpack.Update(false, false, false);
jetpack.Update(false, false, false, toggleJetpack: true);
for (int i = 0; i < 510; i++) jetpack.Update(false, false, false);
Check(!jetpack.JetpackActive && jetpack.JetpackFuel == 0, "Jetpack turns off when its fuel runs out");

byte[] poweredHazardMap = (byte[])openMap.Clone();
poweredHazardMap[8 * GameData.Width + 2] = 20;
poweredHazardMap[8 * GameData.Width + 3] = 4;
poweredHazardMap[8 * GameData.Width + 4] = 6;
var poweredHazard = new LevelSession(new Level(poweredHazardMap, 32, 144, 0x24));
for (int tick = 0; tick < 10 && poweredHazard.JetpackFuel == 0; tick++)
    poweredHazard.Update(false, true, false);
poweredHazard.Update(false, false, false, fire: true, toggleJetpack: true);
Check(poweredHazard.JetpackActive && poweredHazard.PlayerShot is not null,
    "Jetpack and gun can be used together");
for (int tick = 0; tick < 30 && poweredHazard.Deaths == 0; tick++)
    poweredHazard.Update(false, true, false);
Check(poweredHazard.Deaths == 1 && !poweredHazard.JetpackActive && poweredHazard.JetpackFuel > 0
    && poweredHazard.HasGun && poweredHazard.PlayerShot is null,
    "Death turns off flight and clears shots while retaining equipment");
Console.WriteLine("All checks passed.");

static void Check(bool condition, string name)
{
    if (!condition) throw new Exception($"FAILED: {name}");
    Console.WriteLine($"PASS: {name}");
}

static void RunRoute(LevelSession session, string actions, bool fire = false, bool stopOnLevelChange = false)
{
    int startingLevel = session.LevelNumber;
    foreach (char digit in actions)
    {
        int action = digit - '0';
        for (int tick = 0; tick < 5; tick++)
        {
            session.Update(action % 3 == 0, action % 3 == 2, action >= 3 && tick == 0, fire: fire);
            if (stopOnLevelChange && session.LevelNumber != startingLevel) return;
        }
    }
}

static void ExpectInvalid(Action action, string name)
{
    try { action(); }
    catch (InvalidDataException) { Console.WriteLine($"PASS: {name}"); return; }
    throw new Exception($"FAILED: {name}");
}
