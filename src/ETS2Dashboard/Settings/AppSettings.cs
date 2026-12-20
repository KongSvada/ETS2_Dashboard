namespace ETS2Dashboard.Settings;

/// <summary>Everything the user can change. Stored as JSON in %APPDATA%\ETS2_Dashboard\settings.json.</summary>
public sealed class AppSettings
{
    public int Port { get; set; } = AppInfo.DefaultPort;
    public string PingTarget { get; set; } = "8.8.8.8";
    public bool AutoUpdate { get; set; } = true;
    public bool AutoProfile { get; set; } = true;
    public string? ActiveProfileId { get; set; }

    /// <summary>SHA-256 of the PIN, or null when no PIN is set.</summary>
    public string? PinHash { get; set; }

    public PlaytimeSettings Playtime { get; set; } = new();
    public DiscordHotkeys Discord { get; set; } = new();
    public List<PairedDevice> Devices { get; set; } = new();
    public List<Profile> Profiles { get; set; } = new();
    public List<List<PcKey>> PcPages { get; set; } = new();
    /// <summary>Optional game folders when Steam is not used (or the game is somewhere else).</summary>
    public List<string> ExtraGameFolders { get; set; } = new();
    /// <summary>Truck model id → style id, filled in when the player picks a style for a truck.</summary>
    public Dictionary<string, string> TruckStyles { get; set; } = new();
    /// <summary>Language of the PC control panel and tray menu: "auto", "no" or "en". Each tablet has its own.</summary>
    public string Language { get; set; } = "auto";
    /// <summary>Playback devices (Windows ids) that "Bytt lydkilde" switches between. Empty = every real device; virtual ones (Voicemod and the like) are skipped.</summary>
    public List<string> AudioOutputs { get; set; } = new();
}

public sealed class PlaytimeSettings
{
    public bool Enabled { get; set; }
    /// <summary>Daily limit in minutes of driving (0 = no daily limit).</summary>
    public int DailyMinutes { get; set; }
    /// <summary>"21:00" style bedtime, or empty for none.</summary>
    public string Bedtime { get; set; } = "";
    public int WarnBeforeMinutes { get; set; } = 20;
}

/// <summary>Discord's own keybinds that the PC buttons press. Set the same combos in Discord → Settings → Keybinds.</summary>
public sealed class DiscordHotkeys
{
    public string Mute { get; set; } = "Ctrl+Shift+F9";
    public string Deafen { get; set; } = "Ctrl+Shift+F10";
    public string PushToTalk { get; set; } = "Ctrl+Shift+F11";
    /// <summary>Discord has no built-in hotkey for Go Live; set one here if you use a helper. Experimental.</summary>
    public string Stream { get; set; } = "";
}

public sealed class PairedDevice
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
    public string Name { get; set; } = "Nettbrett";
    public string Token { get; set; } = "";
    public string Model { get; set; } = "";
    public string StartPage { get; set; } = "instrumenter";
    /// <summary>"no", "en", or "" to follow the tablet's own language.</summary>
    public string Lang { get; set; } = "";
    public DateTime Paired { get; set; } = DateTime.Now;
    public DateTime LastSeen { get; set; } = DateTime.Now;
}

public sealed class Profile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = "Standard";
    /// <summary>ets2, ats, fs25, beamng, ac, fh5</summary>
    public string Game { get; set; } = "ets2";
    /// <summary>Truck model ids this profile is used for (from telemetry, e.g. "scania.s_2016"). Empty = any truck.</summary>
    public List<string> Trucks { get; set; } = new();
    /// <summary>Instrument style: auto, standard, retroA, retroB, digital, modernA, modernB, modernC</summary>
    public string Style { get; set; } = "auto";
    public List<GameButton> Buttons { get; set; } = new();
}

public sealed class GameButton
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    /// <summary>Key or combo to press in the game, e.g. "L", "Space", "Ctrl+F1".</summary>
    public string Key { get; set; } = "";
    public string Icon { get; set; } = "";
    /// <summary>Telemetry field that shows the button as active (e.g. "lowBeam"), or empty.</summary>
    public string State { get; set; } = "";
    public string Color { get; set; } = "#3ccf6e";
    /// <summary>Hold the key while the finger is down (horn, push-to-talk).</summary>
    public bool Hold { get; set; }
}

public sealed class PcKey
{
    /// <summary>Action id, e.g. "mic-toggle", "vol-up", "media-playpause", "hotkey:Ctrl+Alt+S", "launch:steam://rungameid/227300", "mute-app:eurotrucks2.exe", or "" for empty.</summary>
    public string Action { get; set; } = "";
    public string Label { get; set; } = "";
    public string Sub { get; set; } = "";
    public string Icon { get; set; } = "";
    public string Color { get; set; } = "#3b82f6";
}
