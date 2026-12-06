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
    private static readonly Color[] Palette =
    [
        Color.FromArgb(0, 0, 0), Color.FromArgb(0, 0, 170), Color.FromArgb(0, 170, 0), Color.FromArgb(0, 170, 170),
        Color.FromArgb(170, 0, 0), Color.FromArgb(170, 0, 170), Color.FromArgb(170, 85, 0), Color.FromArgb(170, 170, 170),
        Color.FromArgb(85, 85, 85), Color.FromArgb(85, 85, 255), Color.FromArgb(85, 255, 85), Color.FromArgb(85, 255, 255),
        Color.FromArgb(255, 85, 85), Color.FromArgb(255, 85, 255), Color.FromArgb(255, 255, 85), Color.FromArgb(255, 255, 255)
    ];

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

        var tiles = new Color[TileCount][];
        for (int tile = 0; tile < TileCount; tile++)
        {
            uint offset = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(4 + tile * 4, 4));
            uint next = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(8 + tile * 4, 4));
            if (offset < 4 + count * 4 || next > data.Length || next < offset || next - offset != 128)
                throw new InvalidDataException($"EGADAVE.DAV has invalid data for tile {tile}.");

            tiles[tile] = DecodeEga(data.AsSpan((int)offset, 128), 16, 16);
        }
        return tiles;
    }

    public static Color[] ReadPlayerSprite(byte[] data, bool facingLeft)
    {
        int spriteIndex = facingLeft ? 73 : 57;
        var (sprite, width, height) = ReadEgaImage(data, spriteIndex);
        var (mask, maskWidth, maskHeight) = ReadEgaImage(data, spriteIndex + 28);
        if (width != 23 || height != 16 || maskWidth != width || maskHeight != height)
            throw new InvalidDataException("EGADAVE.DAV has unexpected player sprite dimensions.");

        for (int i = 0; i < sprite.Length; i++)
        {
            if (mask[i].ToArgb() == Color.White.ToArgb())
                sprite[i] = Color.Transparent;
            else if (mask[i].ToArgb() != Color.Black.ToArgb())
                throw new InvalidDataException("EGADAVE.DAV contains an invalid player sprite mask.");
        }
        return sprite;
    }

    private static (Color[] Pixels, int Width, int Height) ReadEgaImage(byte[] data, int index)
    {
        if (data.Length < 4)
            throw new InvalidDataException("EGADAVE.DAV is too short to contain the image table.");
        uint count = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0, 4));
        if (count <= index + 1 || count > (data.Length - 4) / 4)
            throw new InvalidDataException("EGADAVE.DAV has an invalid image table.");
        uint offset = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(4 + index * 4, 4));
        uint next = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(8 + index * 4, 4));
        if (offset < 4 + count * 4 || next > data.Length || next < offset || next - offset < 4)
            throw new InvalidDataException($"EGADAVE.DAV has invalid data for image {index}.");
        int width = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan((int)offset, 2));
        int height = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan((int)offset + 2, 2));
        int dataLength = ((width + 7) / 8) * 4 * height;
        if (width != 23 || height != 16 || next - offset < 4 + dataLength)
            throw new InvalidDataException($"EGADAVE.DAV has invalid dimensions for image {index}.");
        return (DecodeEga(data.AsSpan((int)offset + 4, dataLength), width, height), width, height);
    }

    private static Color[] DecodeEga(ReadOnlySpan<byte> data, int width, int height)
    {
        int rowBytes = (width + 7) / 8;
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int color = 0;
            for (int plane = 0; plane < 4; plane++)
            {
                int index = y * rowBytes * 4 + plane * rowBytes + x / 8;
                color |= ((data[index] >> (7 - x % 8)) & 1) << (3 - plane);
            }
            pixels[y * width + x] = Palette[color];
        }
        return pixels;
    }
}
