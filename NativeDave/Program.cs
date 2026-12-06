namespace NativeDave;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        if (args.Length > 1)
        {
            MessageBox.Show("Provide at most one argument: the folder containing DAVE.EXE and EGADAVE.DAV.",
                "Dangerous Dave level viewer", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }

        try
        {
            string gameDirectory = args.Length == 1 ? Path.GetFullPath(args[0]) : FindGameDirectory();
            var levels = GameData.ReadLevels(File.ReadAllBytes(Path.Combine(gameDirectory, "DAVE.EXE")));
            byte[] ega = File.ReadAllBytes(Path.Combine(gameDirectory, "EGADAVE.DAV"));
            var tiles = GameData.ReadEgaTiles(ega);
            var playerRight = GameData.ReadPlayerSprite(ega, false);
            var playerLeft = GameData.ReadPlayerSprite(ega, true);
            var spiders = GameData.ReadSpiderSprites(ega);
            Application.Run(new LevelViewer(levels, tiles, playerRight, playerLeft, spiders));
            return 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            MessageBox.Show(ex.Message, "Cannot open game data", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    private static string FindGameDirectory()
    {
        foreach (string start in new[] { Environment.CurrentDirectory, AppContext.BaseDirectory })
        {
            for (DirectoryInfo? directory = new(start); directory is not null; directory = directory.Parent)
            {
                string candidate = Path.Combine(directory.FullName, "dave");
                if (File.Exists(Path.Combine(candidate, "DAVE.EXE")))
                    return candidate;
            }
        }

        throw new FileNotFoundException("Could not find dave\\DAVE.EXE. Run from the project folder or pass the game directory as an argument.");
    }
}