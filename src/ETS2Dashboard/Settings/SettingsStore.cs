using System.Security.Cryptography;
using System.Text;
using ETS2Dashboard.Profiles;

namespace ETS2Dashboard.Settings;

/// <summary>Loads/saves settings and raises <see cref="Changed"/> so tablets get the update.</summary>
public sealed class SettingsStore
{
    private readonly string _path = Path.Combine(AppInfo.DataDir, "settings.json");
    private readonly object _gate = new();
    public AppSettings Current { get; private set; }
    public event Action? Changed;

    public SettingsStore()
    {
        Current = Json.LoadFile(_path, () => new AppSettings());
        var dirty = false;
        if (Current.Profiles.Count == 0) { Current.Profiles.AddRange(Defaults.Profiles()); dirty = true; }
        if (Current.PcPages.Count == 0) { Current.PcPages.AddRange(Defaults.PcPages()); dirty = true; }
        // 1.1: Farming Simulator 25 profile for those who installed 1.0.
        if (!Current.Profiles.Any(p => p.Game == "fs25")) { Current.Profiles.Add(Defaults.FarmProfile()); dirty = true; }
        if (dirty || !File.Exists(_path)) Save();
    }

    public void Update(Action<AppSettings> change)
    {
        lock (_gate)
        {
            change(Current);
            Save();
        }
        try { Changed?.Invoke(); } catch (Exception ex) { Log.Error("Settings listener failed", ex); }
    }

    private void Save()
    {
        try { Json.SaveFile(_path, Current); } catch (Exception ex) { Log.Error("Could not save settings", ex); }
    }

    public static string HashPin(string pin) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("ets2dash:" + pin.Trim())));

    public bool CheckPin(string? pin) =>
        Current.PinHash == null || (pin != null && HashPin(pin) == Current.PinHash);
}
