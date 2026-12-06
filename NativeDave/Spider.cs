namespace NativeDave;

public sealed class Spider
{
    public const int Width = 27;
    public const int Height = 15;
    private const int OrbitTicks = 180;
    private readonly float startX;
    private readonly float startY;
    private int orbitTick;
    public float X { get; private set; }
    public float Y { get; private set; }
    public int Calmness { get; }

    public Spider(MonsterSpawn spawn)
    {
        startX = X = spawn.X;
        startY = Y = spawn.Y;
        Calmness = spawn.Calmness;
    }

    public void Update()
    {
        orbitTick = (orbitTick + 1) % OrbitTicks;
        float angle = orbitTick * (2 * MathF.PI / OrbitTicks);
        X = startX + 20 * MathF.Sin(angle);
        Y = startY + 12 * (1 - MathF.Cos(angle));
    }
}

public sealed class Projectile(float x, float y, int direction)
{
    public const int Width = 6;
    public const int Height = 3;
    public float X { get; private set; } = x;
    public float Y { get; } = y;
    public int Direction { get; } = direction;
    public void Update() => X += Direction * 2;
}
