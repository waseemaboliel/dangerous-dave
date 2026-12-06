using System.Buffers.Binary;
using System.Security.Cryptography;

namespace NativeDave;

public sealed record PathStep(sbyte X, sbyte Y);
public sealed record MonsterSpawn(int X, int Y, int PathOffset, int Calmness);
public sealed record Level(byte[] Tiles, int StartX, int StartY, byte MotionFlags)
{
    public PathStep[] Path { get; init; } = [];
    public MonsterSpawn[] Monsters { get; init; } = [];
}

public static class GameData
{
    public const int Width = 100;
    public const int Height = 10;
    public const int TileCount = 53;
    private const int LevelOffset = 0x26E0A;
    private const int LevelSize = 0x500;
    private const int StartOffset = 0x257E8;
    private const int MonsterOffset = 0x25B66;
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
            int monsterBase = MonsterOffset + i * 80;
            var monsters = new List<MonsterSpawn>();
            for (int j = 0; j < 4; j++)
            {
                if (BinaryPrimitives.ReadUInt16LittleEndian(executable.AsSpan(monsterBase + j * 2, 2)) == 0) continue;
                int monsterX = BinaryPrimitives.ReadUInt16LittleEndian(executable.AsSpan(monsterBase + 8 + j * 2, 2));
                int monsterY = BinaryPrimitives.ReadUInt16LittleEndian(executable.AsSpan(monsterBase + 16 + j * 2, 2));
                int pathOffset = BinaryPrimitives.ReadUInt16LittleEndian(executable.AsSpan(monsterBase + 24 + j * 2, 2));
                int calmness = BinaryPrimitives.ReadInt16LittleEndian(executable.AsSpan(monsterBase + 32 + j * 2, 2));
                monsters.Add(new MonsterSpawn(monsterX, monsterY, pathOffset, calmness));
            }

            var path = new List<PathStep>();
            if (monsters.Count > 0)
            {
                int pathStart = LevelOffset + i * LevelSize;
                bool terminated = false;
                for (int j = 0; j < 256; j += 2)
                {
                    byte dx = executable[pathStart + j];
                    byte dy = executable[pathStart + j + 1];
                    if (dx == 0xea && dy == 0xea) { terminated = true; break; }
                    path.Add(new PathStep(unchecked((sbyte)dx), unchecked((sbyte)dy)));
                }
                if (!terminated || path.Count == 0 || monsters.Any(monster => monster.PathOffset >= path.Count))
                    throw new InvalidDataException($"Level {i + 1} has invalid monster path data.");
            }
            levels[i] = new Level(tiles, x, y, executable[StartOffset + i])
            {
                Path = path.ToArray(),
                Monsters = monsters.ToArray()
            };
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

    public static Color[][] ReadSpiderSprites(byte[] data)
    {
        var frames = new Color[4][];
        for (int i = 0; i < frames.Length; i++)
        {
            var (pixels, width, height) = ReadEgaImage(data, 197 + i * 4);
            if (width != 27 || height != 15)
                throw new InvalidDataException("EGADAVE.DAV has unexpected spider sprite dimensions.");
            for (int pixel = 0; pixel < pixels.Length; pixel++)
                if (pixels[pixel].ToArgb() == Color.Black.ToArgb()) pixels[pixel] = Color.Transparent;
            frames[i] = pixels;
        }
        return frames;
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
        if (width == 0 || height == 0 || width > 256 || height > 256)
            throw new InvalidDataException($"EGADAVE.DAV has invalid dimensions for image {index}.");
        int dataLength = ((width + 7) / 8) * 4 * height;
        if (next - offset < 4 + dataLength)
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
