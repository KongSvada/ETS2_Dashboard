using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace ETS2Dashboard.Pc;

/// <summary>
/// What Spotify is playing, read from the Spotify window title ("Artist - Song").
/// When Spotify is paused the title is just "Spotify ...". Play/pause/next use Windows media keys.
/// </summary>
public static class MediaInfo
{
    public sealed class NowPlaying
    {
        public bool Running { get; set; }
        public bool Playing { get; set; }
        public string Title { get; set; } = "";
        public string Artist { get; set; } = "";
        public string Source { get; set; } = "Spotify";
    }

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int max);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);

    private static NowPlaying _last = new();
    private static string _lastTrack = "";

    public static NowPlaying Read()
    {
        if (!OperatingSystem.IsWindows()) return new NowPlaying();
        try
        {
            var pids = Process.GetProcessesByName("Spotify").Select(p => (uint)p.Id).ToHashSet();
            if (pids.Count == 0) return _last = new NowPlaying();
            string? title = null;
            EnumWindows((h, _) =>
            {
                GetWindowThreadProcessId(h, out var pid);
                if (!pids.Contains(pid)) return true;
                var sb = new StringBuilder(512);
                GetWindowText(h, sb, sb.Capacity);
                var t = sb.ToString();
                if (string.IsNullOrWhiteSpace(t) || t is "Default IME" or "MSCTFIME UI" or "GDI+ Window") return true;
                if (t.Contains(" - ") || t.StartsWith("Spotify")) { title = t; if (t.Contains(" - ")) return false; }
                return true;
            }, IntPtr.Zero);
            var np = new NowPlaying { Running = true };
            if (title != null && title.Contains(" - "))
            {
                var i = title.IndexOf(" - ", StringComparison.Ordinal);
                np.Artist = title[..i]; np.Title = title[(i + 3)..]; np.Playing = true;
                _lastTrack = title;
            }
            else if (_lastTrack.Contains(" - "))
            {
                var i = _lastTrack.IndexOf(" - ", StringComparison.Ordinal);
                np.Artist = _lastTrack[..i]; np.Title = _lastTrack[(i + 3)..]; np.Playing = false;
            }
            return _last = np;
        }
        catch { return _last; }
    }
}
