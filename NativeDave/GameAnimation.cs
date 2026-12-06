namespace NativeDave;

public enum PlayerFrame
{
    StandRight, WalkRight1, WalkRight2, JumpRight, JetRight1, JetRight2, JetRight3,
    StandLeft, WalkLeft1, WalkLeft2, JumpLeft, JetLeft1, JetLeft2, JetLeft3
}

public static class GameAnimation
{
    public static PlayerFrame Player(PlayerMovement player, bool jetpackActive, long tick)
    {
        if (jetpackActive)
        {
            int frame = (int)(tick / 8 % 3);
            return (PlayerFrame)((int)(player.FacingLeft ? PlayerFrame.JetLeft1 : PlayerFrame.JetRight1) + frame);
        }
        if (!player.OnGround)
            return player.FacingLeft ? PlayerFrame.JumpLeft : PlayerFrame.JumpRight;
        if (!player.IsMoving)
            return player.FacingLeft ? PlayerFrame.StandLeft : PlayerFrame.StandRight;
        int walkFrame = (int)(tick / 8 % 3);
        return (player.FacingLeft, walkFrame) switch
        {
            (false, 0) => PlayerFrame.WalkRight1,
            (false, 2) => PlayerFrame.WalkRight2,
            (true, 0) => PlayerFrame.WalkLeft1,
            (true, 2) => PlayerFrame.WalkLeft2,
            (false, _) => PlayerFrame.StandRight,
            _ => PlayerFrame.StandLeft
        };
    }

    public static byte Tile(byte tile, int column, long tick)
    {
        (int first, int count) = tile switch
        {
            >= 6 and <= 9 => (6, 4),
            >= 10 and <= 14 => (10, 5),
            >= 25 and <= 28 => (25, 4),
            >= 36 and <= 40 => (36, 5),
            _ => (0, 0)
        };
        return count == 0 ? tile : (byte)(first + (column + tick / 10) % count);
    }
}
