using System.IO.Compression;
using System.Xml.Linq;
using ETS2Dashboard.Input;

namespace ETS2Dashboard.Plugin;

/// <summary>Puts the FS25_ETS2Dashboard mod (shipped as a folder next to the program) as a zip in Farming Simulator 25's mods folder.</summary>
public static class Fs25ModInstaller
{
    public const string ModName = "FS25_ETS2Dashboard";
    private static string SourceDir => Path.Combine(AppContext.BaseDirectory, "fs25mod", ModName);

    public static bool GameFound => Directory.Exists(GameBindings.Fs25UserDir);

    public static string ModsDir()
    {
        try
        {
            var settings = Path.Combine(GameBindings.Fs25UserDir, "gameSettings.xml");
            if (File.Exists(settings))
            {
                var o = XDocument.Load(settings).Root?.Element("modsDirectoryOverride");
                if (o != null && ((string?)o.Attribute("active"))?.ToLowerInvariant() == "true")
                {
                    var dir = (string?)o.Attribute("directory");
                    if (!string.IsNullOrWhiteSpace(dir)) return dir;
                }
            }
        }
        catch (Exception ex) { Log.Warn("FS25 gameSettings.xml: " + ex.Message); }
        return Path.Combine(GameBindings.Fs25UserDir, "mods");
    }

    public static string ModFile => Path.Combine(ModsDir(), ModName + ".zip");
    public static bool Installed => File.Exists(ModFile);

    public static string Install()
    {
        try
        {
            if (!GameFound) return "Fant ikke Farming Simulator 25";
            if (!Directory.Exists(SourceDir)) return "Moden mangler i programmappen. Installer programmet på nytt.";
            Directory.CreateDirectory(ModsDir());
            var tmp = Path.Combine(Path.GetTempPath(), ModName + "-" + Guid.NewGuid().ToString("N")[..6] + ".zip");
            ZipFile.CreateFromDirectory(SourceDir, tmp, CompressionLevel.Optimal, includeBaseDirectory: false);
            var target = ModFile;
            if (File.Exists(target) && FilesEqual(target, tmp)) { File.Delete(tmp); return "FS25-moden er installert"; }
            File.Copy(tmp, target, overwrite: true);
            File.Delete(tmp);
            Log.Info("FS25 mod installed to " + target);
            return "FS25-moden er installert";
        }
        catch (Exception ex)
        {
            Log.Error("FS25 mod install failed", ex);
            return "Kunne ikke installere FS25-moden: " + ex.Message;
        }
    }

    private static bool FilesEqual(string a, string b)
    {
        // Zips made at different times differ in their timestamps, so compare the entries' contents.
        using var za = ZipFile.OpenRead(a);
        using var zb = ZipFile.OpenRead(b);
        if (za.Entries.Count != zb.Entries.Count) return false;
        foreach (var e in zb.Entries)
        {
            var o = za.GetEntry(e.FullName);
            if (o == null || o.Length != e.Length || o.Crc32 != e.Crc32) return false;
        }
        return true;
    }

    public static void Uninstall()
    {
        try { if (Installed) File.Delete(ModFile); } catch (Exception ex) { Log.Warn("FS25 mod removal: " + ex.Message); }
    }
}
