using System.Diagnostics;
using ETS2Dashboard.Input;
using ETS2Dashboard.Settings;

namespace ETS2Dashboard.Pc;

/// <summary>Runs the actions behind the PC page buttons.</summary>
public sealed class PcActions
{
    private readonly SettingsStore _settings;
    public PcActions(SettingsStore settings) { _settings = settings; }

    /// <summary>All ready-made actions the tablet can pick from ("Legg til handling").</summary>
    public static readonly object[] Catalog =
    {
        new { group = "Status (vises live)", items = new[] { "stat:disk", "stat:gpu", "stat:gputemp", "stat:cpu", "stat:ram", "stat:ping", "stat:net", "stat:clock" } },
        new { group = "Lyd", items = new[] { "mic-toggle", "vol-up", "vol-down", "vol-mute", "audio-next-device", "mute-app:eurotrucks2.exe" } },
        new { group = "Discord", items = new[] { "discord-mute", "discord-deafen", "discord-stream", "discord-ptt" } },
        new { group = "Musikk", items = new[] { "media-playpause", "media-next", "media-prev" } },
        new { group = "Opptak", items = new[] { "screenshot", "clip", "record" } },
        new { group = "Programmer", items = new[] { "launch:steam://rungameid/227300", "launch:steam://rungameid/270880", "hotkey:" } },
    };

    /// <summary>Runs an action. phase = "tap" (normal), "down" or "up" (hold buttons like push-to-talk).</summary>
    public async Task<string> RunAsync(string action, string phase = "tap")
    {
        var d = _settings.Current.Discord;
        try
        {
            switch (action)
            {
                case "mic-toggle": return Audio.ToggleMute(true) ? "Mikrofon av" : "Mikrofon på";
                case "vol-up": Audio.StepVolume(0.05f); return "";
                case "vol-down": Audio.StepVolume(-0.05f); return "";
                case "vol-mute": return Audio.ToggleMute(false) ? "Lyd av" : "Lyd på";
                case "audio-next-device": return Audio.NextOutputDevice(_settings.Current.AudioOutputs);
                case "media-playpause": await KeySender.TapAsync("MediaPlayPause"); return "";
                case "media-next": await KeySender.TapAsync("MediaNext"); return "";
                case "media-prev": await KeySender.TapAsync("MediaPrev"); return "";
                case "screenshot": await KeySender.TapAsync("Win+Alt+PrintScreen"); return "Skjermbilde lagret";
                case "clip": await KeySender.TapAsync("Win+Alt+G"); return "Klipp lagret";
                case "record": await KeySender.TapAsync("Win+Alt+R"); return "";
                case "discord-mute": await KeySender.TapAsync(d.Mute); return "";
                case "discord-deafen": await KeySender.TapAsync(d.Deafen); return "";
                case "discord-stream":
                    if (string.IsNullOrWhiteSpace(d.Stream)) return "Discord-stream: sett en hurtigtast i kontrollpanelet";
                    await KeySender.TapAsync(d.Stream); return "";
                case "discord-ptt":
                    if (phase == "down") KeySender.Down(d.PushToTalk);
                    else if (phase == "up") KeySender.Up(d.PushToTalk);
                    else await KeySender.TapAsync(d.PushToTalk, 300);
                    return "";
            }
            if (action.StartsWith("mute-app:")) return Audio.ToggleAppMute(action[9..]) ? "Spillet er dempet" : "Spillet har lyd";
            if (action.StartsWith("hotkey:") && action.Length > 7)
            {
                var combo = action[7..];
                if (phase == "down") KeySender.Down(combo);
                else if (phase == "up") KeySender.Up(combo);
                else await KeySender.TapAsync(combo);
                return "";
            }
            if (action.StartsWith("launch:"))
            {
                var target = action[7..];
                if (target.StartsWith("steam://") || target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || target.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                    Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
                return "Starter…";
            }
        }
        catch (Exception ex) { Log.Error($"PC action {action} failed", ex); return "Det virket ikke"; }
        return "";
    }
}
