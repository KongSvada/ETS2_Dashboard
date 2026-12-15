using System.Reflection;

namespace ETS2Dashboard;

/// <summary>Version, paths and constants shared by the whole program.</summary>
public static class AppInfo
{
    public const string Name = "ETS2_Dashboard";
    public const string GitHubRepo = "kongsvada/ETS2_Dashboard";
    public const int DefaultPort = 8787;
    public const int DiscoveryPort = 47811;

    public static string Version
    {
        get
        {
            var v = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";
            var plus = v.IndexOf('+');
            return plus > 0 ? v[..plus] : v;
        }
    }

    /// <summary>Folder with the program's own files (exe, wwwroot, plugin).</summary>
    public static string AppDir => AppContext.BaseDirectory;

    /// <summary>%APPDATA%\ETS2_Dashboard – settings, career, map cache, logs.</summary>
    public static string DataDir
    {
        get
        {
            var d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Name);
            Directory.CreateDirectory(d);
            return d;
        }
    }

    public static string WebRoot => Path.Combine(AppDir, "wwwroot");
}
