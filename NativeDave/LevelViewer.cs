using System.Drawing.Drawing2D;
using System.ComponentModel;

namespace NativeDave;

internal sealed class LevelViewer : Form
{
    private const int PlayableLevelCount = 3;
    private readonly Level[] levels;
    private readonly Bitmap[] tiles;
    private readonly MapCanvas map;
    private readonly Label info;

    public LevelViewer(Level[] levels, Color[][] tilePixels, Color[] playerRight, Color[] playerLeft, Color[][] spiders)
    {
        this.levels = levels;
        tiles = tilePixels.Select(pixels =>
        {
            var bitmap = new Bitmap(16, 16);
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                bitmap.SetPixel(x, y, pixels[y * 16 + x]);
            return bitmap;
        }).ToArray();

        Text = "Dangerous Dave - level viewer";
        ClientSize = new Size(1000, 430);
        MinimumSize = new Size(500, 300);
        StartPosition = FormStartPosition.CenterScreen;

        var header = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(6) };
        var selector = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
        for (int i = 1; i <= levels.Length; i++)
            selector.Items.Add($"Level {i}");
        var play = new Button { AutoSize = true };
        play.Click += (_, _) =>
        {
            using var game = new GameWindow(levels[..PlayableLevelCount], selector.SelectedIndex + 1,
                tiles, playerRight, playerLeft, spiders);
            game.ShowDialog(this);
        };
        info = new Label { AutoSize = true, Padding = new Padding(8, 6, 0, 0) };
        header.Controls.Add(selector);
        header.Controls.Add(play);
        header.Controls.Add(info);

        map = new MapCanvas(tiles);
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.Black };
        scroll.Controls.Add(map);
        Controls.Add(scroll);
        Controls.Add(header);
        selector.SelectedIndexChanged += (_, _) =>
        {
            Level level = levels[selector.SelectedIndex];
            map.Level = level;
            map.Invalidate();
            scroll.AutoScrollPosition = Point.Empty;
            int selectedLevel = selector.SelectedIndex + 1;
            play.Text = $"Play level {selectedLevel}";
            play.Enabled = selectedLevel <= PlayableLevelCount;
            info.Text = play.Enabled
                ? $"Start: ({level.StartX}, {level.StartY}) pixels  |  Scroll horizontally to explore"
                : "Levels 4-10 are available to view, but not yet playable.";
        };
        selector.SelectedIndex = 0;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            foreach (Bitmap tile in tiles)
                tile.Dispose();
        base.Dispose(disposing);
    }

    private sealed class MapCanvas : Control
    {
        private readonly Bitmap[] tiles;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Level? Level { get; set; }

        public MapCanvas(Bitmap[] tiles)
        {
            this.tiles = tiles;
            Size = new Size(GameData.Width * 32, GameData.Height * 32);
            DoubleBuffered = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Level is null) return;
            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
            for (int y = 0; y < GameData.Height; y++)
            for (int x = 0; x < GameData.Width; x++)
                e.Graphics.DrawImage(tiles[Level.Tiles[y * GameData.Width + x]], x * 32, y * 32, 32, 32);
        }
    }
}
