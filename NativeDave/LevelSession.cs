namespace NativeDave;

public sealed class LevelSession
{
    private readonly Level original;
    public Level Level { get; }
    public PlayerMovement Player { get; }
    public int Score { get; private set; }
    public int Deaths { get; private set; }
    public bool HasTrophy { get; private set; }
    public bool Completed { get; private set; }

    public LevelSession(Level level)
    {
        original = level with { Tiles = (byte[])level.Tiles.Clone() };
        Level = level with { Tiles = (byte[])level.Tiles.Clone() };
        Player = new PlayerMovement(Level);
    }

    public void Restart()
    {
        Array.Copy(original.Tiles, Level.Tiles, original.Tiles.Length);
        Score = 0;
        Deaths = 0;
        HasTrophy = false;
        Completed = false;
        Player.Reset();
    }

    public void Update(bool left, bool right, bool jump)
    {
        if (Completed) return;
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
                Player.Reset();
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

    private void AddScore(int points) => Score = Math.Min(99999, Score + points);
}
