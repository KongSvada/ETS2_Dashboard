using System.Text.RegularExpressions;
using Microsoft.Win32;
using ETS2Dashboard.Settings;

namespace ETS2Dashboard.Plugin;

/// <summary>Finds ETS2/ATS (Steam libraries + extra folders) and copies the telemetry plugin into bin\win_x64\plugins.</summary>
public static class PluginInstaller
{
    public const string PluginFile = "scs-telemetry.dll";
    private static readonly string[] GameFolders = { "Euro Truck Simulator 2", "American Truck Simulator" };

    public sealed record GameInstall(string Game, string Folder, bool PluginInstalled, bool PluginCurrent);

    public static string SourcePlugin => Path.Combine(AppInfo.AppDir, "plugin", PluginFile);

    public static List<string> SteamLibraries()
    {
        var libs = new List<string>();
        if (!OperatingSystem.IsWindows()) return libs;
        try
        {
            var steam = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string
                     ?? Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", null) as string;
            if (string.IsNullOrEmpty(steam)) return libs;
            steam = steam.Replace('/', '\\');
            libs.Add(steam);
            var vdf = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
            if (File.Exists(vdf))
                foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\""))
                    libs.Add(m.Groups[1].Value.Replace("\\\\", "\\"));
        }
        catch (Exception ex) { Log.Warn($"Steam lookup failed: {ex.Message}"); }
        return libs.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static List<GameInstall> FindGames(AppSettings? settings = null)
    {
        var found = new List<GameInstall>();
        var roots = SteamLibraries().SelectMany(l => GameFolders.Select(g => Path.Combine(l, "steamapps", "common", g))).ToList();
        if (settings != null) roots.AddRange(settings.ExtraGameFolders);
        var srcHash = File.Exists(SourcePlugin) ? new FileInfo(SourcePlugin).Length : -1;
        foreach (var root in roots.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!File.Exists(Path.Combine(root, "bin", "win_x64", "eurotrucks2.exe")) && !File.Exists(Path.Combine(root, "bin", "win_x64", "amtrucks.exe"))) continue;
            var target = Path.Combine(root, "bin", "win_x64", "plugins", PluginFile);
            var installed = File.Exists(target);
            var current = installed && new FileInfo(target).Length == srcHash;
            var game = File.Exists(Path.Combine(root, "bin", "win_x64", "amtrucks.exe")) ? "American Truck Simulator" : "Euro Truck Simulator 2";
            found.Add(new GameInstall(game, root, installed, current));
        }
        return found;
    }

    /// <summary>Copies the plugin into every game found. Returns a short report.</summary>
    public static string InstallAll(AppSettings? settings = null)
    {
        if (!File.Exists(SourcePlugin)) return "Fant ikke plugin-filen ved programmet.";
        var games = FindGames(settings);
        if (games.Count == 0) return "Fant ikke ETS2 eller ATS. Legg til spillmappen i kontrollpanelet.";
        var report = new List<string>();
        foreach (var g in games)
        {
            try
            {
                var dir = Path.Combine(g.Folder, "bin", "win_x64", "plugins");
                Directory.CreateDirectory(dir);
                File.Copy(SourcePlugin, Path.Combine(dir, PluginFile), true);
                report.Add($"{g.Game}: installert");
            }
            catch (IOException) { report.Add($"{g.Game}: lukk spillet og prøv igjen"); }
            catch (Exception ex) { report.Add($"{g.Game}: feil ({ex.Message})"); }
        }
        Log.Info("Plugin install: " + string.Join("; ", report));
        return string.Join("\n", report);
    }

    public static void UninstallAll(AppSettings? settings = null)
    {
        foreach (var g in FindGames(settings))
            try { File.Delete(Path.Combine(g.Folder, "bin", "win_x64", "plugins", PluginFile)); } catch { }
    }
}
