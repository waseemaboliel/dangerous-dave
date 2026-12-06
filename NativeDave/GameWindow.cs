using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace NativeDave;

internal sealed class GameWindow : Form
{
    private readonly GameCanvas canvas;
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 16 };
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private double lastTime;
    private double accumulated;
    private bool left;
    private bool right;
    private bool jumpUp;
    private bool jumpSpace;

    public GameWindow(Level level, Bitmap[] tiles, Color[] rightSprite, Color[] leftSprite)
    {
        Text = "Dangerous Dave - movement prototype";
        ClientSize = new Size(960, 520);
        MinimumSize = new Size(400, 270);
        StartPosition = FormStartPosition.CenterParent;
        KeyPreview = true;
        var instructions = new Label
        {
            Text = "Arrow keys: move   |   Space or Up: jump   |   R: restart   |   Esc: close",
            Dock = DockStyle.Top,
            Height = 36,
            TextAlign = ContentAlignment.MiddleCenter
        };
        canvas = new GameCanvas(level, tiles, rightSprite, leftSprite) { Dock = DockStyle.Fill };
        Controls.Add(canvas);
        Controls.Add(instructions);
        KeyDown += OnKeyDown;
        KeyUp += OnKeyUp;
        Deactivate += (_, _) => { left = right = jumpUp = jumpSpace = false; };
        timer.Tick += (_, _) =>
        {
            double now = clock.Elapsed.TotalSeconds;
            accumulated += Math.Min(now - lastTime, 0.1);
            lastTime = now;
            while (accumulated >= 1.0 / 60.0)
            {
                canvas.Player.Update(left, right, jumpUp || jumpSpace);
                accumulated -= 1.0 / 60.0;
            }
            canvas.Invalidate();
        };
        Shown += (_, _) => { lastTime = clock.Elapsed.TotalSeconds; timer.Start(); };
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Left: left = true; break;
            case Keys.Right: right = true; break;
            case Keys.Up: jumpUp = true; break;
            case Keys.Space: jumpSpace = true; break;
            case Keys.R: canvas.Player.Reset(); break;
            case Keys.Escape: Close(); break;
            default: return;
        }
        e.Handled = true;
        e.SuppressKeyPress = true;
    }

    private void OnKeyUp(object? sender, KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Left: left = false; break;
            case Keys.Right: right = false; break;
            case Keys.Up: jumpUp = false; break;
            case Keys.Space: jumpSpace = false; break;
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData is Keys.Left or Keys.Right or Keys.Up)
        {
            OnKeyDown(this, new KeyEventArgs(keyData));
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) timer.Dispose();
        base.Dispose(disposing);
    }

    private sealed class GameCanvas : Control
    {
        private readonly Level level;
        private readonly Bitmap[] tiles;
        private readonly Bitmap rightSprite;
        private readonly Bitmap leftSprite;
        public PlayerMovement Player { get; }

        public GameCanvas(Level level, Bitmap[] tiles, Color[] rightPixels, Color[] leftPixels)
        {
            this.level = level;
            this.tiles = tiles;
            rightSprite = MakeSprite(rightPixels);
            leftSprite = MakeSprite(leftPixels);
            Player = new PlayerMovement(level);
            DoubleBuffered = true;
            BackColor = Color.Black;
        }

        private static Bitmap MakeSprite(Color[] pixels)
        {
            var result = new Bitmap(23, 16);
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 23; x++)
                result.SetPixel(x, y, pixels[y * 23 + x]);
            return result;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            float scale = Math.Min(ClientSize.Width / 320f, ClientSize.Height / 160f);
            if (scale <= 0) return;
            float left = (ClientSize.Width - 320 * scale) / 2;
            float top = (ClientSize.Height - 160 * scale) / 2;
            e.Graphics.TranslateTransform(left, top);
            e.Graphics.ScaleTransform(scale, scale);
            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
            e.Graphics.SetClip(new RectangleF(0, 0, 320, 160));
            int camera = (int)Player.CameraX;
            for (int y = 0; y < GameData.Height; y++)
            for (int x = 0; x < GameData.Width; x++)
            {
                int screenX = x * 16 - camera;
                if (screenX < -16 || screenX >= 320) continue;
                e.Graphics.DrawImage(tiles[level.Tiles[y * GameData.Width + x]], screenX, y * 16, 16, 16);
            }
            Bitmap sprite = Player.FacingLeft ? leftSprite : rightSprite;
            e.Graphics.DrawImage(sprite, (int)Player.X - camera, (int)Player.Y, 23, 16);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { rightSprite.Dispose(); leftSprite.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
