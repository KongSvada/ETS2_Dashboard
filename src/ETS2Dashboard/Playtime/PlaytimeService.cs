using ETS2Dashboard.Settings;
using ETS2Dashboard.Telemetry;

namespace ETS2Dashboard.Playtime;

/// <summary>Friendly reminders before bedtime and when the daily driving time runs out. Set up in the PC control panel.</summary>
public sealed class PlaytimeService
{
    private readonly SettingsStore _settings;
    private readonly string _path = Path.Combine(AppInfo.DataDir, "playtime.json");
    private sealed class State { public string Day { get; set; } = ""; public double Minutes { get; set; } public List<string> Sent { get; set; } = new(); }
    private readonly State _state;
    public event Action<string, string>? Reminder; // title, text

    public PlaytimeService(SettingsStore settings)
    {
        _settings = settings;
        _state = Json.LoadFile(_path, () => new State());
    }

    public double TodayMinutes => _state.Day == DateTime.Now.ToString("yyyy-MM-dd") ? _state.Minutes : 0;

    /// <summary>Call once per second.</summary>
    public void Tick(TelemetryFrame f)
    {
        var today = DateTime.Now.ToString("yyyy-MM-dd");
        if (_state.Day != today) { _state.Day = today; _state.Minutes = 0; _state.Sent.Clear(); }
        if (f.Connected && !f.Demo && !f.Paused) _state.Minutes += 1 / 60.0;

        var p = _settings.Current.Playtime;
        if (!p.Enabled) return;
        var warn = Math.Max(1, p.WarnBeforeMinutes);

        if (TimeSpan.TryParse(p.Bedtime, out var bed))
        {
            var left = (DateTime.Today + bed - DateTime.Now).TotalMinutes;
            if (left <= warn && left > warn - 1) Once("bed-warn", "Snart leggetid", $"{Math.Ceiling(left)} min til leggetid");
            if (left <= 0 && left > -1) Once("bed", "Leggetid", "Nå er det leggetid. Parker bilen og lagre spillet.");
        }
        if (p.DailyMinutes > 0)
        {
            var left = p.DailyMinutes - _state.Minutes;
            if (left <= warn && left > 0) Once("daily-warn", "Snart ferdig for i dag", $"{Math.Ceiling(left)} min igjen av dagens kjøretid");
            if (left <= 0) Once("daily", "Dagens kjøretid er brukt", "Finn en rasteplass og lagre spillet.");
        }
        if ((int)(_state.Minutes * 60) % 60 == 0) Save();
    }

    private void Once(string key, string title, string text)
    {
        if (_state.Sent.Contains(key)) return;
        _state.Sent.Add(key);
        Save();
        Reminder?.Invoke(title, text);
    }

    private void Save() { try { Json.SaveFile(_path, _state); } catch { } }
}
