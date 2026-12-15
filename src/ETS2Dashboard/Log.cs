namespace ETS2Dashboard;

/// <summary>Tiny file logger: %APPDATA%\ETS2_Dashboard\logs\log-YYYY-MM-DD.txt (7 days kept).</summary>
public static class Log
{
    private static readonly object Gate = new();
    private static string? _dir;

    private static string Dir
    {
        get
        {
            if (_dir != null) return _dir;
            _dir = Path.Combine(AppInfo.DataDir, "logs");
            Directory.CreateDirectory(_dir);
            try
            {
                foreach (var f in Directory.GetFiles(_dir, "log-*.txt"))
                    if (File.GetLastWriteTime(f) < DateTime.Now.AddDays(-7)) File.Delete(f);
            }
            catch { }
            return _dir;
        }
    }

    public static void Info(string msg) => Write("INFO", msg);
    public static void Warn(string msg) => Write("WARN", msg);
    public static void Error(string msg, Exception? ex = null) => Write("ERROR", ex == null ? msg : $"{msg}: {ex}");

    private static void Write(string level, string msg)
    {
        var line = $"{DateTime.Now:HH:mm:ss} [{level}] {msg}";
        lock (Gate)
        {
            try { File.AppendAllText(Path.Combine(Dir, $"log-{DateTime.Now:yyyy-MM-dd}.txt"), line + Environment.NewLine); } catch { }
        }
        System.Diagnostics.Debug.WriteLine(line);
    }

    public static string LatestLogText()
    {
        try
        {
            var f = Directory.GetFiles(Dir, "log-*.txt").OrderByDescending(x => x).FirstOrDefault();
            if (f == null) return "";
            var lines = File.ReadAllLines(f);
            return string.Join("\n", lines.Skip(Math.Max(0, lines.Length - 200)));
        }
        catch { return ""; }
    }
}
