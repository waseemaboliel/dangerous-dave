namespace NativeDave;

public sealed class PlayerMovement
{
    public const int Width = 12;
    public const int Height = 16;
    public const int ViewWidth = 320;
    private const float Speed = 100f;
    private const float Gravity = 500f;
    private const float JumpSpeed = 230f;
    private const float Step = 1f / 60f;
    private const int GroundGraceTicks = 5;
    private readonly Level level;
    private float verticalSpeed;
    private bool jumpHeld;
    private int groundGrace;

    public float X { get; private set; }
    public float Y { get; private set; }
    public bool OnGround { get; private set; }
    public bool FacingLeft { get; private set; }
    public bool IsMoving { get; private set; }
    public float CameraX => Math.Clamp(X + Width / 2f - ViewWidth / 2f, 0, GameData.Width * 16 - ViewWidth);

    public PlayerMovement(Level level)
    {
        this.level = level;
        Reset();
    }

    public void Reset()
    {
        X = level.StartX;
        Y = level.StartY - Height;
        verticalSpeed = 0;
        OnGround = Collides(X, Y + 0.01f);
        groundGrace = OnGround ? GroundGraceTicks : 0;
        FacingLeft = false;
        IsMoving = false;
        jumpHeld = false;
    }

    public void Update(bool left, bool right, bool jump, bool flying = false, bool down = false)
    {
        float previousX = X;
        int direction = (right ? 1 : 0) - (left ? 1 : 0);
        if (direction != 0)
        {
            FacingLeft = direction < 0;
            MoveHorizontal(direction * Speed * Step);
        }
        IsMoving = X != previousX;
        if (flying)
        {
            verticalSpeed = 0;
            groundGrace = 0;
            jumpHeld = jump;
            int verticalDirection = (down ? 1 : 0) - (jump ? 1 : 0);
            if (verticalDirection != 0) MoveVertical(verticalDirection * 80f * Step);
            return;
        }
        if (OnGround) groundGrace = GroundGraceTicks;
        else if (groundGrace > 0) groundGrace--;
        if (jump && !jumpHeld && groundGrace > 0)
        {
            verticalSpeed = -JumpSpeed;
            OnGround = false;
            groundGrace = 0;
        }
        jumpHeld = jump;
        verticalSpeed = Math.Min(verticalSpeed + Gravity * Step, 300f);
        MoveVertical(verticalSpeed * Step);
    }

    private void MoveHorizontal(float distance)
    {
        float target = X + distance;
        if (!Collides(target, Y))
        {
            X = target;
            return;
        }
        int column = distance > 0
            ? (int)MathF.Floor((target + Width - 0.001f) / 16)
            : (int)MathF.Floor(target / 16);
        X = distance > 0 ? column * 16 - Width : (column + 1) * 16;
    }

    private void MoveVertical(float distance)
    {
        float target = Y + distance;
        if (!Collides(X, target))
        {
            Y = target;
            OnGround = false;
            return;
        }
        int row = distance > 0
            ? (int)MathF.Floor((target + Height - 0.001f) / 16)
            : (int)MathF.Floor(target / 16);
        Y = distance > 0 ? row * 16 - Height : (row + 1) * 16;
        OnGround = distance > 0;
        // Keep the remaining upward momentum while a ceiling blocks the jump.
        if (OnGround) verticalSpeed = 0;
    }

    private bool Collides(float x, float y)
    {
        int left = (int)MathF.Floor(x / 16);
        int right = (int)MathF.Floor((x + Width - 0.001f) / 16);
        int top = (int)MathF.Floor(y / 16);
        int bottom = (int)MathF.Floor((y + Height - 0.001f) / 16);
        for (int row = top; row <= bottom; row++)
        for (int column = left; column <= right; column++)
        {
            if (column < 0 || column >= GameData.Width || row < 0 || row >= GameData.Height)
                return true;
            byte tile = level.Tiles[row * GameData.Width + column];
            if (IsSolidTile(tile))
                return true;
        }
        return false;
    }

    public static bool IsSolidTile(byte tile) =>
        tile is 1 or 3 or 5 or >= 15 and <= 19 or >= 21 and <= 24 or >= 29 and <= 32;
}
