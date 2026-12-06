namespace NativeDave;

public sealed class LevelSession
{
    private readonly Level[] originals;
    public Level Level { get; private set; }
    public PlayerMovement Player { get; private set; }
    public int Score { get; private set; }
    public int Deaths { get; private set; }
    public int Lives { get; private set; } = 3;
    public int LevelNumber { get; private set; } = 1;
    public bool HasTrophy { get; private set; }
    public bool Completed { get; private set; }
    public bool GameOver => Lives == 0;

    public LevelSession(Level level) : this([level])
    {
    }

    public LevelSession(IReadOnlyList<Level> levels)
    {
        if (levels.Count == 0)
            throw new ArgumentException("At least one level is required.", nameof(levels));
        originals = levels.Select(level => level with { Tiles = (byte[])level.Tiles.Clone() }).ToArray();
        Level = originals[0] with { Tiles = (byte[])originals[0].Tiles.Clone() };
        Player = new PlayerMovement(Level);
    }

    public void Restart()
    {
        Score = 0;
        Deaths = 0;
        Lives = 3;
        Completed = false;
        LoadLevel(1);
    }

    public void Update(bool left, bool right, bool jump)
    {
        if (Completed || GameOver) return;
        Player.Update(left, right, jump);

        int leftTile = (int)MathF.Floor(Player.X / 16);
        int rightTile = (int)MathF.Floor((Player.X + PlayerMovement.Width - 0.001f) / 16);
        int topTile = (int)MathF.Floor(Player.Y / 16);
        int bottomTile = (int)MathF.Floor((Player.Y + PlayerMovement.Height - 0.001f) / 16);

        for (int y = topTile; y <= bottomTile; y++)
        for (int x = leftTile; x <= rightTile; x++)
        {
            byte tile = Level.Tiles[y * GameData.Width + x];
            if (tile is >= 6 and <= 9 or >= 36 and <= 40)
            {
                Deaths++;
                Lives--;
                if (!GameOver) Player.Reset();
                return;
            }
        }

        for (int y = topTile; y <= bottomTile; y++)
        for (int x = leftTile; x <= rightTile; x++)
        {
            int index = y * GameData.Width + x;
            byte tile = Level.Tiles[index];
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
    }

    private void LoadLevel(int number)
    {
        LevelNumber = number;
        Level original = originals[number - 1];
        Level = original with { Tiles = (byte[])original.Tiles.Clone() };
        Player = new PlayerMovement(Level);
        HasTrophy = false;
    }

    private void AddScore(int points) => Score = Math.Min(99999, Score + points);
}
