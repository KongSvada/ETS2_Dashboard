using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.Json;

namespace ETS2Dashboard.Updates;

/// <summary>Checks GitHub Releases for a newer version and installs it silently (download installer → run → exit).</summary>
public sealed class UpdateService
{
    private static readonly HttpClient Http = CreateClient();
    public string Current => AppInfo.Version;
    public string? Latest { get; private set; }
    public string? DownloadUrl { get; private set; }
    public string? Notes { get; private set; }
    public DateTime? Checked { get; private set; }
    public bool Available => Latest != null && IsNewer(Latest, Current);
    public bool Installing { get; private set; }
    public event Action? StateChanged;

    private static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        c.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("ETS2_Dashboard", "1.0"));
        c.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return c;
    }

    public static bool IsNewer(string a, string b)
    {
        static Version P(string s)
        {
            s = s.TrimStart('v', 'V');
            var dash = s.IndexOf('-'); if (dash > 0) s = s[..dash];
            return Version.TryParse(s, out var v) ? v : new Version(0, 0);
        }
        return P(a) > P(b);
    }

    public async Task CheckAsync()
    {
        try
        {
            var json = await Http.GetStringAsync($"https://api.github.com/repos/{AppInfo.GitHubRepo}/releases/latest");
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            Latest = root.GetProperty("tag_name").GetString()?.TrimStart('v');
            Notes = root.TryGetProperty("body", out var b) ? b.GetString() : "";
            DownloadUrl = null;
            foreach (var a in root.GetProperty("assets").EnumerateArray())
            {
                var name = a.GetProperty("name").GetString() ?? "";
                if (name.EndsWith("_Setup.exe", StringComparison.OrdinalIgnoreCase)) DownloadUrl = a.GetProperty("browser_download_url").GetString();
            }
            Checked = DateTime.Now;
            Log.Info($"Update check: current {Current}, latest {Latest}");
        }
        catch (Exception ex) { Log.Warn($"Update check failed: {ex.Message}"); }
        StateChanged?.Invoke();
    }

    public async Task<bool> InstallAsync()
    {
        if (!Available || DownloadUrl == null || Installing) return false;
        Installing = true; StateChanged?.Invoke();
        try
        {
            var file = Path.Combine(Path.GetTempPath(), $"ETS2_Dashboard_{Latest}_Setup.exe");
            await using (var s = await Http.GetStreamAsync(DownloadUrl))
            await using (var fs = File.Create(file)) await s.CopyToAsync(fs);
            Log.Info($"Starting installer {file}");
            Process.Start(new ProcessStartInfo(file, "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS /FORCECLOSEAPPLICATIONS") { UseShellExecute = true });
            await Task.Delay(1500);
            Environment.Exit(0);
            return true;
        }
        catch (Exception ex)
        {
            Log.Error("Update install failed", ex);
            Installing = false; StateChanged?.Invoke();
            return false;
        }
    }

    /// <summary>The CHANGELOG.md shipped with this version, used for "Hva er nytt" on the tablets.</summary>
    public static string Changelog()
    {
        try { return File.ReadAllText(Path.Combine(AppInfo.AppDir, "CHANGELOG.md")); } catch { return ""; }
    }
}
