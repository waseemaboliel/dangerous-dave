namespace NativeDave;

public sealed class LevelSession
{
    private readonly Level[] originals;
    private readonly int startingLevel;
    private readonly List<Spider> spiders = [];
    private bool toggleHeld;
    private int shotTimer;
    public Level Level { get; private set; }
    public PlayerMovement Player { get; private set; }
    public IReadOnlyList<Spider> Spiders => spiders;
    public Projectile? PlayerShot { get; private set; }
    public Projectile? EnemyShot { get; private set; }
    public int Score { get; private set; }
    public int Deaths { get; private set; }
    public int Lives { get; private set; } = 3;
    public int LevelNumber { get; private set; } = 1;
    public bool HasTrophy { get; private set; }
    public bool HasGun { get; private set; }
    public int JetpackFuel { get; private set; }
    public bool JetpackActive { get; private set; }
    public bool Completed { get; private set; }
    public bool GameOver => Lives == 0;

    public LevelSession(Level level) : this([level])
    {
    }

    public LevelSession(IReadOnlyList<Level> levels, int startingLevel = 1)
    {
        if (levels.Count == 0)
            throw new ArgumentException("At least one level is required.", nameof(levels));
        if (startingLevel < 1 || startingLevel > levels.Count)
            throw new ArgumentOutOfRangeException(nameof(startingLevel));
        this.startingLevel = startingLevel;
        originals = levels.Select(level => level with { Tiles = (byte[])level.Tiles.Clone() }).ToArray();
        LevelNumber = startingLevel;
        Level = originals[startingLevel - 1] with { Tiles = (byte[])originals[startingLevel - 1].Tiles.Clone() };
        Player = new PlayerMovement(Level);
        ResetSpiders();
    }

    public void Restart()
    {
        Score = 0;
        Deaths = 0;
        Lives = 3;
        Completed = false;
        LoadLevel(startingLevel);
    }

    public void Update(bool left, bool right, bool jump, bool fire = false, bool toggleJetpack = false, bool down = false)
    {
        if (Completed || GameOver) return;
        if (toggleJetpack && !toggleHeld && JetpackFuel > 0) JetpackActive = !JetpackActive;
        toggleHeld = toggleJetpack;
        Player.Update(left, right, jump, JetpackActive, down);
        if (JetpackActive && --JetpackFuel == 0) JetpackActive = false;

        int leftTile = (int)MathF.Floor(Player.X / 16);
        int rightTile = (int)MathF.Floor((Player.X + PlayerMovement.Width - 0.001f) / 16);
        int topTile = (int)MathF.Floor(Player.Y / 16);
        int bottomTile = (int)MathF.Floor((Player.Y + PlayerMovement.Height - 0.001f) / 16);

        for (int y = topTile; y <= bottomTile; y++)
        for (int x = leftTile; x <= rightTile; x++)
        {
            byte tile = Level.Tiles[y * GameData.Width + x];
            bool isFire = tile is >= 6 and <= 9 or >= 25 and <= 28;
            if ((isFire && Overlaps(Player.X, Player.Y, PlayerMovement.Width, PlayerMovement.Height,
                    x * 16 + 4, y * 16, 8, 16))
                || tile is >= 36 and <= 40)
            {
                Die();
                return;
            }
        }

        int pickupLeft = Math.Max(0, (int)MathF.Floor((Player.X - 4) / 16));
        int pickupRight = Math.Min(GameData.Width - 1, (int)MathF.Floor((Player.X + PlayerMovement.Width + 4 - 0.001f) / 16));
        for (int y = topTile; y <= bottomTile; y++)
        for (int x = pickupLeft; x <= pickupRight; x++)
        {
            int index = y * GameData.Width + x;
            byte tile = Level.Tiles[index];
            if ((x < leftTile || x > rightTile) && tile is not 4 and not (>= 10 and <= 14))
                continue;
            if (tile == 2 && HasTrophy)
            {
                AddScore(2000);
                if (LevelNumber < originals.Length)
                    LoadLevel(LevelNumber + 1);
                else
                    Completed = true;
                return;
            }
            if (tile is >= 10 and <= 14)
            {
                if (!HasTrophy) AddScore(1000);
                HasTrophy = true;
                Level.Tiles[index] = 0;
                continue;
            }
            if (tile == 20)
            {
                HasGun = true;
                Level.Tiles[index] = 0;
                continue;
            }
            if (tile == 4)
            {
                JetpackFuel = 510;
                Level.Tiles[index] = 0;
                continue;
            }

            int points = tile switch
            {
                47 => 100,
                48 => 50,
                49 => 150,
                50 => 300,
                51 => 200,
                52 => 500,
                _ => 0
            };
            if (points != 0)
            {
                AddScore(points);
                Level.Tiles[index] = 0;
            }
        }

        for (int i = 0; i < spiders.Count; i++)
        {
            Spider spider = spiders[i];
            spider.Update();
            if (Overlaps(Player.X, Player.Y, PlayerMovement.Width, PlayerMovement.Height,
                spider.X, spider.Y, Spider.Width, Spider.Height))
            {
                spiders.RemoveAt(i);
                Die();
                return;
            }
        }

        if (fire && HasGun && PlayerShot is null)
        {
            int direction = Player.FacingLeft ? -1 : 1;
            float x = direction < 0 ? Player.X - Projectile.Width : Player.X + PlayerMovement.Width;
            PlayerShot = new Projectile(x, Player.Y + 7, direction);
        }
        if (PlayerShot is not null)
        {
            PlayerShot.Update();
            if (ProjectileBlocked(PlayerShot) || PlayerShot.X + Projectile.Width <= Player.CameraX
                || PlayerShot.X >= Player.CameraX + PlayerMovement.ViewWidth)
                PlayerShot = null;
            else
            {
                for (int i = spiders.Count - 1; i >= 0; i--)
                {
                    Spider spider = spiders[i];
                    if (!Overlaps(PlayerShot.X, PlayerShot.Y, Projectile.Width, Projectile.Height,
                        spider.X, spider.Y, Spider.Width, Spider.Height)) continue;
                    spiders.RemoveAt(i);
                    PlayerShot = null;
                    AddScore(300);
                    break;
                }
            }
        }

        if (EnemyShot is not null)
        {
            EnemyShot.Update();
            if (ProjectileBlocked(EnemyShot) || EnemyShot.X < Player.CameraX - Projectile.Width
                || EnemyShot.X > Player.CameraX + PlayerMovement.ViewWidth)
                EnemyShot = null;
            else if (Overlaps(Player.X, Player.Y, PlayerMovement.Width, PlayerMovement.Height,
                EnemyShot.X, EnemyShot.Y, Projectile.Width, Projectile.Height))
            {
                Die();
                return;
            }
        }
        else
        {
            Spider? visible = spiders.FirstOrDefault(spider => spider.X + Spider.Width > Player.CameraX
                && spider.X < Player.CameraX + PlayerMovement.ViewWidth);
            if (visible is null)
                shotTimer = 0;
            else if (++shotTimer >= Math.Clamp(visible.Calmness * 3, 45, 300))
            {
                int direction = Player.X < visible.X ? -1 : 1;
                float x = direction < 0 ? visible.X - Projectile.Width : visible.X + Spider.Width;
                EnemyShot = new Projectile(x, visible.Y + 6, direction);
                shotTimer = 0;
            }
        }
    }

    private void LoadLevel(int number)
    {
        LevelNumber = number;
        Level original = originals[number - 1];
        Level = original with { Tiles = (byte[])original.Tiles.Clone() };
        Player = new PlayerMovement(Level);
        HasTrophy = false;
        HasGun = false;
        JetpackFuel = 0;
        JetpackActive = false;
        toggleHeld = false;
        ResetSpiders();
    }

    private void Die()
    {
        Deaths++;
        Lives--;
        JetpackActive = false;
        ClearProjectiles();
        if (!GameOver) Player.Reset();
    }

    private void ResetSpiders()
    {
        spiders.Clear();
        foreach (MonsterSpawn spawn in Level.Monsters)
            spiders.Add(new Spider(spawn));
        ClearProjectiles();
    }

    private void ClearProjectiles()
    {
        PlayerShot = null;
        EnemyShot = null;
        shotTimer = 0;
    }

    private bool ProjectileBlocked(Projectile shot)
    {
        int left = (int)MathF.Floor(shot.X / 16);
        int right = (int)MathF.Floor((shot.X + Projectile.Width - 0.001f) / 16);
        int top = (int)MathF.Floor(shot.Y / 16);
        int bottom = (int)MathF.Floor((shot.Y + Projectile.Height - 0.001f) / 16);
        for (int y = top; y <= bottom; y++)
        for (int x = left; x <= right; x++)
            if (x < 0 || x >= GameData.Width || y < 0 || y >= GameData.Height
                || PlayerMovement.IsSolidTile(Level.Tiles[y * GameData.Width + x]))
                return true;
        return false;
    }

    private static bool Overlaps(float ax, float ay, int aw, int ah, float bx, float by, int bw, int bh) =>
        ax < bx + bw && ax + aw > bx && ay < by + bh && ay + ah > by;

    private void AddScore(int points) => Score = Math.Min(99999, Score + points);
}
