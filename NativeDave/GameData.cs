using System.Buffers.Binary;
using System.Security.Cryptography;

namespace NativeDave;

public sealed record Level(byte[] Tiles, int StartX, int StartY, byte MotionFlags);

public static class GameData
{
    public const int Width = 100;
    public const int Height = 10;
    public const int TileCount = 53;
    private const int LevelOffset = 0x26E0A;
    private const int LevelSize = 0x500;
    private const int StartOffset = 0x257E8;
    private const string SupportedExeSha256 = "DF0D54326A117C71B29E59DAD1B98C0BE6B3D099B35AC8D09220C0154A4BFC34";

    public static Level[] ReadLevels(byte[] executable)
    {
        if (executable.Length < LevelOffset + 10 * LevelSize)
            throw new InvalidDataException("DAVE.EXE is too short to contain the ten level records.");
        if (!Convert.ToHexString(SHA256.HashData(executable)).Equals(SupportedExeSha256, StringComparison.Ordinal))
            throw new InvalidDataException("Unsupported or modified DAVE.EXE. Use the unpacked executable documented in plan.md.");

        var levels = new Level[10];
        for (int i = 0; i < levels.Length; i++)
        {
            byte[] tiles = executable.AsSpan(LevelOffset + i * LevelSize + 256, Width * Height).ToArray();
            if (tiles.Any(tile => tile >= TileCount))
                throw new InvalidDataException($"Level {i + 1} contains a tile outside the supported EGA tileset.");

            int x = BinaryPrimitives.ReadUInt16LittleEndian(executable.AsSpan(StartOffset + 10 + i * 2, 2));
            int y = BinaryPrimitives.ReadUInt16LittleEndian(executable.AsSpan(StartOffset + 30 + i * 2, 2));
            levels[i] = new Level(tiles, x, y, executable[StartOffset + i]);
        }

        return levels;
    }

    public static Color[][] ReadEgaTiles(byte[] data)
    {
        const int offsetCount = TileCount + 1;
        if (data.Length < 4 + offsetCount * 4)
            throw new InvalidDataException("EGADAVE.DAV is too short to contain the tile table.");

        uint count = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0, 4));
        if (count < offsetCount || count > (data.Length - 4) / 4)
            throw new InvalidDataException("EGADAVE.DAV has an invalid image table.");

        Color[] palette =
        [
            Color.FromArgb(0, 0, 0), Color.FromArgb(0, 0, 170), Color.FromArgb(0, 170, 0), Color.FromArgb(0, 170, 170),
            Color.FromArgb(170, 0, 0), Color.FromArgb(170, 0, 170), Color.FromArgb(170, 85, 0), Color.FromArgb(170, 170, 170),
            Color.FromArgb(85, 85, 85), Color.FromArgb(85, 85, 255), Color.FromArgb(85, 255, 85), Color.FromArgb(85, 255, 255),
            Color.FromArgb(255, 85, 85), Color.FromArgb(255, 85, 255), Color.FromArgb(255, 255, 85), Color.FromArgb(255, 255, 255)
        ];
        var tiles = new Color[TileCount][];
        for (int tile = 0; tile < TileCount; tile++)
        {
            uint offset = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(4 + tile * 4, 4));
            uint next = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(8 + tile * 4, 4));
            if (offset < 4 + count * 4 || next > data.Length || next < offset || next - offset != 128)
                throw new InvalidDataException($"EGADAVE.DAV has invalid data for tile {tile}.");

            var pixels = new Color[16 * 16];
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                int color = 0;
                for (int plane = 0; plane < 4; plane++)
                {
                    int index = (int)offset + y * 8 + plane * 2 + x / 8;
                    color |= ((data[index] >> (7 - x % 8)) & 1) << (3 - plane);
                }
                pixels[y * 16 + x] = palette[color];
            }
            tiles[tile] = pixels;
        }
        return tiles;
    }
}
