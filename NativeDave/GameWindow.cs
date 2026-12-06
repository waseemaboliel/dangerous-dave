using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace NativeDave;

internal sealed class GameWindow : Form
{
    private readonly GameCanvas canvas;
    private readonly Label status;
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 16 };
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private double lastTime;
    private double accumulated;
    private bool left;
    private bool right;
    private bool jumpUp;
    private bool jumpSpace;
    private bool down;
    private bool fire;
    private bool toggleJetpack;

    public GameWindow(Level[] levels, int startingLevel, Bitmap[] tiles, Color[] rightSprite, Color[] leftSprite, Color[][] spiders)
    {
        Text = "Dangerous Dave - game prototype";
        ClientSize = new Size(960, 550);
        MinimumSize = new Size(400, 270);
        StartPosition = FormStartPosition.CenterParent;
        KeyPreview = true;
        var instructions = new Label
        {
            Text = "Arrows: move/fly   |   Space: jump   |   Ctrl: fire   |   J: jetpack   |   R: restart   |   Esc: close",
            Dock = DockStyle.Top,
            Height = 36,
            TextAlign = ContentAlignment.MiddleCenter
        };
        status = new Label { Dock = DockStyle.Top, Height = 30, TextAlign = ContentAlignment.MiddleCenter };
        canvas = new GameCanvas(levels, startingLevel, tiles, rightSprite, leftSprite, spiders) { Dock = DockStyle.Fill };
        Controls.Add(canvas);
        Controls.Add(status);
        Controls.Add(instructions);
        KeyDown += OnKeyDown;
        KeyUp += OnKeyUp;
        Deactivate += (_, _) => { left = right = jumpUp = jumpSpace = down = fire = toggleJetpack = false; };
        timer.Tick += (_, _) =>
        {
            double now = clock.Elapsed.TotalSeconds;
            accumulated += Math.Min(now - lastTime, 0.1);
            lastTime = now;
            while (accumulated >= 1.0 / 60.0)
            {
                canvas.Session.Update(left, right, jumpUp || jumpSpace, fire, toggleJetpack, down);
                accumulated -= 1.0 / 60.0;
            }
            UpdateStatus();
            canvas.Invalidate();
        };
        UpdateStatus();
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
            case Keys.Down: down = true; break;
            case Keys.ControlKey: fire = true; break;
            case Keys.J: toggleJetpack = true; break;
            case Keys.R: canvas.Session.Restart(); UpdateStatus(); canvas.Invalidate(); break;
            case Keys.Escape: Close(); break;
            default: return;
        }

        e.Handled = true;
        e.SuppressKeyPress = true;
    }

    private void UpdateStatus()
    {
        LevelSession game = canvas.Session;
        status.Text = game.GameOver
            ? $"Game over  |  Score: {game.Score}  |  R: play again"
            : game.Completed
                ? $"Level {game.LevelNumber} complete!  |  Score: {game.Score}  |  R: play again"
                : $"Level: {game.LevelNumber}  |  Lives: {game.Lives}  |  Score: {game.Score}  |  Trophy: {(game.HasTrophy ? "YES" : "NO")}  |  Gun: {(game.HasGun ? "YES" : "NO")}  |  Jetpack: {game.JetpackFuel * 100 / 510}% {(game.JetpackActive ? "ON" : "OFF")}";
    }

    private void OnKeyUp(object? sender, KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Left: left = false; break;
            case Keys.Right: right = false; break;
            case Keys.Up: jumpUp = false; break;
            case Keys.Space: jumpSpace = false; break;
            case Keys.Down: down = false; break;
            case Keys.ControlKey: fire = false; break;
            case Keys.J: toggleJetpack = false; break;
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if ((keyData & Keys.KeyCode) is Keys.Left or Keys.Right or Keys.Up or Keys.Down)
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
        private readonly Bitmap[] tiles;
        private readonly Bitmap rightSprite;
        private readonly Bitmap leftSprite;
        private readonly Bitmap[] spiders;
        public LevelSession Session { get; }

        public GameCanvas(Level[] levels, int startingLevel, Bitmap[] tiles, Color[] rightPixels, Color[] leftPixels, Color[][] spiderPixels)
        {
            this.tiles = tiles;
            rightSprite = MakeSprite(rightPixels, 23, 16);
            leftSprite = MakeSprite(leftPixels, 23, 16);
            spiders = spiderPixels.Select(pixels => MakeSprite(pixels, Spider.Width, Spider.Height)).ToArray();
            Session = new LevelSession(levels, startingLevel);
            DoubleBuffered = true;
            BackColor = Color.Black;
        }

        private static Bitmap MakeSprite(Color[] pixels, int width, int height)
        {
            var result = new Bitmap(width, height);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                result.SetPixel(x, y, pixels[y * width + x]);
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
            int camera = (int)Session.Player.CameraX;
            for (int y = 0; y < GameData.Height; y++)
            for (int x = 0; x < GameData.Width; x++)
            {
                int screenX = x * 16 - camera;
                if (screenX < -16 || screenX >= 320) continue;
                e.Graphics.DrawImage(tiles[Session.Level.Tiles[y * GameData.Width + x]], screenX, y * 16, 16, 16);
            }
            int frame = (int)(Environment.TickCount64 / 170 % spiders.Length);
            foreach (Spider spider in Session.Spiders)
                e.Graphics.DrawImage(spiders[frame], (int)spider.X - camera, (int)spider.Y, Spider.Width, Spider.Height);
            if (Session.PlayerShot is { } playerShot)
                e.Graphics.FillRectangle(Brushes.Yellow, (int)playerShot.X - camera, (int)playerShot.Y, Projectile.Width, Projectile.Height);
            if (Session.EnemyShot is { } enemyShot)
                e.Graphics.FillRectangle(Brushes.Red, (int)enemyShot.X - camera, (int)enemyShot.Y, Projectile.Width, Projectile.Height);
            Bitmap sprite = Session.Player.FacingLeft ? leftSprite : rightSprite;
            e.Graphics.DrawImage(sprite, (int)Session.Player.X - camera, (int)Session.Player.Y, 23, 16);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                rightSprite.Dispose();
                leftSprite.Dispose();
                foreach (Bitmap spider in spiders) spider.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
