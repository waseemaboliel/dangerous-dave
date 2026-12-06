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

    public GameWindow(Level[] levels, int startingLevel, Bitmap[] tiles, GameSprites sprites)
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
        canvas = new GameCanvas(levels, startingLevel, tiles, sprites) { Dock = DockStyle.Fill };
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
                canvas.Advance(left, right, jumpUp || jumpSpace, fire, toggleJetpack, down);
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
            case Keys.R: canvas.Restart(); UpdateStatus(); canvas.Invalidate(); break;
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
        private readonly Bitmap[] players;
        private readonly Bitmap[] spiders;
        private readonly Bitmap[] playerShots;
        private readonly Bitmap[] enemyShots;
        private readonly Bitmap[] explosions;
        private readonly Bitmap[] hud;
        private readonly Bitmap[] digits;
        private readonly List<VisualEffect> effects = [];
        private long animationTick;
        private long deathPauseUntil;
        private int deathCamera;
        public LevelSession Session { get; }
        private readonly record struct VisualEffect(float X, float Y, long StartTick);

        public GameCanvas(Level[] levels, int startingLevel, Bitmap[] tiles, GameSprites sprites)
        {
            this.tiles = tiles;
            players = sprites.Player.Select(pixels => MakeSprite(pixels, 23, 16)).ToArray();
            spiders = sprites.Spiders.Select(pixels => MakeSprite(pixels, Spider.Width, Spider.Height)).ToArray();
            playerShots = sprites.PlayerShots.Select(pixels => MakeSprite(pixels, 15, 3)).ToArray();
            enemyShots = sprites.EnemyShots.Select(pixels => MakeSprite(pixels, 19, 3)).ToArray();
            explosions = sprites.Explosions.Select(pixels => MakeSprite(pixels, 15, 13)).ToArray();
            int[] hudWidths = [61, 61, 61, 61, 61, 175, 129, 15];
            int[] hudHeights = [11, 11, 11, 11, 11, 14, 12, 11];
            hud = sprites.Hud.Select((pixels, index) => MakeSprite(pixels, hudWidths[index], hudHeights[index])).ToArray();
            digits = sprites.Digits.Select(pixels => MakeSprite(pixels, 7, 10)).ToArray();
            Session = new LevelSession(levels, startingLevel);
            DoubleBuffered = true;
            BackColor = Color.Black;
        }

        public void Advance(bool left, bool right, bool jump, bool fire, bool toggleJetpack, bool down)
        {
            animationTick++;
            effects.RemoveAll(effect => animationTick - effect.StartTick >= 20);
            if (animationTick < deathPauseUntil) return;
            if (Session.Completed || Session.GameOver) return;
            int level = Session.LevelNumber;
            int deaths = Session.Deaths;
            float playerX = Session.Player.X;
            float playerY = Session.Player.Y;
            int previousCamera = (int)Session.Player.CameraX;
            Spider[] previousSpiders = Session.Spiders.ToArray();
            Session.Update(left, right, jump, fire, toggleJetpack, down);
            if (Session.LevelNumber != level)
            {
                effects.Clear();
                return;
            }
            if (Session.Deaths != deaths)
            {
                effects.Add(new VisualEffect(playerX, playerY, animationTick));
                deathPauseUntil = animationTick + 20;
                deathCamera = previousCamera;
            }
            foreach (Spider spider in previousSpiders)
                if (!Session.Spiders.Contains(spider))
                    effects.Add(new VisualEffect(spider.X, spider.Y, animationTick));
        }

        public void Restart()
        {
            Session.Restart();
            effects.Clear();
            animationTick = 0;
            deathPauseUntil = 0;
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
            float scale = Math.Min(ClientSize.Width / 320f, ClientSize.Height / 200f);
            if (scale <= 0) return;
            float left = (ClientSize.Width - 320 * scale) / 2;
            float top = (ClientSize.Height - 200 * scale) / 2;
            e.Graphics.TranslateTransform(left, top);
            e.Graphics.ScaleTransform(scale, scale);
            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
            DrawHud(e.Graphics);
            GraphicsState state = e.Graphics.Save();
            e.Graphics.TranslateTransform(0, 16);
            e.Graphics.SetClip(new RectangleF(0, 0, 320, 160));
            int camera = animationTick < deathPauseUntil ? deathCamera : (int)Session.Player.CameraX;
            for (int y = 0; y < GameData.Height; y++)
            for (int x = 0; x < GameData.Width; x++)
            {
                int screenX = x * 16 - camera;
                if (screenX < -16 || screenX >= 320) continue;
                byte tile = Session.Level.Tiles[y * GameData.Width + x];
                e.Graphics.DrawImage(tiles[GameAnimation.Tile(tile, x, animationTick)], screenX, y * 16, 16, 16);
            }
            int frame = (int)(animationTick / 10 % spiders.Length);
            foreach (Spider spider in Session.Spiders)
                e.Graphics.DrawImage(spiders[frame], (int)spider.X - camera, (int)spider.Y, Spider.Width, Spider.Height);
            if (Session.PlayerShot is { } playerShot)
                e.Graphics.DrawImage(playerShots[playerShot.Direction < 0 ? 1 : 0],
                    (int)playerShot.X - camera, (int)playerShot.Y, 15, 3);
            if (Session.EnemyShot is { } enemyShot)
            {
                int shotFrame = (enemyShot.Direction < 0 ? 3 : 0) + (int)(animationTick / 6 % 3);
                e.Graphics.DrawImage(enemyShots[shotFrame], (int)enemyShot.X - camera, (int)enemyShot.Y, 19, 3);
            }
            if (!Session.GameOver && animationTick >= deathPauseUntil)
            {
                PlayerFrame pose = GameAnimation.Player(Session.Player, Session.JetpackActive, animationTick);
                e.Graphics.DrawImage(players[(int)pose], (int)Session.Player.X - camera, (int)Session.Player.Y, 23, 16);
            }
            foreach (VisualEffect effect in effects)
            {
                int effectFrame = (int)((animationTick - effect.StartTick) / 5);
                e.Graphics.DrawImage(explosions[effectFrame], (int)effect.X - camera, (int)effect.Y, 15, 13);
            }
            e.Graphics.Restore(state);
        }

        private void DrawHud(Graphics graphics)
        {
            graphics.DrawImage(hud[4], 0, 2, 61, 11);
            DrawNumber(graphics, Session.Score, 5, 62, 2);
            graphics.DrawImage(hud[3], 120, 2, 61, 11);
            DrawNumber(graphics, Session.LevelNumber, 1, 182, 2);
            graphics.DrawImage(hud[2], 200, 2, 61, 11);
            for (int i = 0; i < Session.Lives && i < 3; i++)
                graphics.DrawImage(hud[7], 265 + i * 17, 2, 15, 11);
            if (Session.JetpackFuel > 0)
            {
                graphics.DrawImage(hud[0], 0, 176, 61, 11);
                graphics.DrawImage(hud[6], 0, 188, 129, 12);
                int fuelWidth = 121 * Session.JetpackFuel / 510;
                graphics.FillRectangle(Brushes.Red, 4, 192, fuelWidth, 4);
            }
            if (Session.HasTrophy)
                graphics.DrawImage(hud[5], 136, 176, 175, 12);
            if (Session.HasGun)
                graphics.DrawImage(hud[1], 258, 189, 61, 11);
        }

        private void DrawNumber(Graphics graphics, int value, int minimumDigits, int x, int y)
        {
            foreach (char digit in value.ToString().PadLeft(minimumDigits, '0'))
            {
                graphics.DrawImage(digits[digit - '0'], x, y, 7, 10);
                x += 7;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                foreach (Bitmap player in players) player.Dispose();
                foreach (Bitmap spider in spiders) spider.Dispose();
                foreach (Bitmap shot in playerShots) shot.Dispose();
                foreach (Bitmap shot in enemyShots) shot.Dispose();
                foreach (Bitmap explosion in explosions) explosion.Dispose();
                foreach (Bitmap image in hud) image.Dispose();
                foreach (Bitmap digit in digits) digit.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
