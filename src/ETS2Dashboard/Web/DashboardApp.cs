using System.Diagnostics;
using System.Text.Json;
using ETS2Dashboard.Career;
using ETS2Dashboard.Discovery;
using ETS2Dashboard.Events;
using ETS2Dashboard.Hub;
using ETS2Dashboard.Input;
using ETS2Dashboard.Navigation;
using ETS2Dashboard.Pairing;
using ETS2Dashboard.Pc;
using ETS2Dashboard.Playtime;
using ETS2Dashboard.Plugin;
using ETS2Dashboard.Profiles;
using ETS2Dashboard.Settings;
using ETS2Dashboard.Telemetry;
using ETS2Dashboard.Updates;

namespace ETS2Dashboard.Web;

/// <summary>Wires all services together: telemetry → tablets, tablet messages → keys/PC actions/settings.</summary>
public sealed class DashboardApp : IDisposable
{
    public SettingsStore Settings { get; } = new();
    public TelemetryService Telemetry { get; } = new();
    public ClientHub Hub { get; } = new();
    public PairingService Pairing { get; }
    public PcActions Pc { get; }
    public SystemStats Stats { get; }
    public ToastDetector Toasts { get; } = new();
    public CareerService Career { get; } = new();
    public PlaytimeService Playtime { get; }
    public UpdateService Updates { get; } = new();
    public MapService Map { get; }
    public DiscoveryService Discovery { get; }
    public string PluginReport { get; private set; } = "";
    public string Fs25Report { get; private set; } = "";
    public event Action<string, string>? Notify; // tray balloon
    public void RaiseNotify(string title, string text) => Notify?.Invoke(title, text);

    private readonly List<Timer> _timers = new();
    private DateTime _lastTel = DateTime.MinValue;
    private string _ctxJson = "";

    public DashboardApp()
    {
        Pairing = new PairingService(Settings);
        Pc = new PcActions(Settings);
        Stats = new SystemStats(() => Settings.Current.PingTarget);
        Playtime = new PlaytimeService(Settings);
        Map = new MapService(Settings);
        Discovery = new DiscoveryService(Settings.Current.Port);
    }

    public void Start()
    {
        Telemetry.Frame += OnFrame;
        Telemetry.GameEvent += e => { Toasts.OnEvent(e); Career.OnEvent(e); if (e.Kind == GameEventKind.JobDelivered) BroadcastCareer(); };
        Toasts.Toast += t => Hub.Broadcast("toast", t, true);
        Career.Badge += title => Hub.Broadcast("toast", new Toast { Kind = "good", Icon = "medal", Title = "Nytt merke!", Text = title }, true);
        Playtime.Reminder += (title, text) =>
        {
            Hub.Broadcast("toast", new Toast { Kind = "warn", Icon = "clock", Title = title, Text = text, Vibrate = true }, true);
            Notify?.Invoke(title, text);
        };
        Settings.Changed += () => _ = BroadcastStateAsync();
        Updates.StateChanged += () => _ = BroadcastStateAsync();
        Hub.Message += OnMessageAsync;
        Hub.Connected += c => _ = SendStateAsync(c);

        Telemetry.Start();
        Stats.Start();
        Discovery.Start();

        _timers.Add(new Timer(_ => SafeTick(PcTick), null, 1000, 1000));
        _timers.Add(new Timer(_ => SafeTick(NavTick), null, 1500, 500));
        _timers.Add(new Timer(async _ => { if (Settings.Current.AutoUpdate) { await Updates.CheckAsync(); } }, null, TimeSpan.FromSeconds(20), TimeSpan.FromHours(6)));

        // Make sure the plugin is in place (also done by the installer).
        Task.Run(() =>
        {
            var games = PluginInstaller.FindGames(Settings.Current);
            if (games.Any(g => !g.PluginCurrent)) PluginReport = PluginInstaller.InstallAll(Settings.Current);
            else PluginReport = games.Count == 0 ? "Fant ikke ETS2/ATS" : "Plugin er installert";

            // Farming Simulator 25: keep the mod current and, the first time, take the keys from the game.
            if (Fs25ModInstaller.GameFound)
            {
                Fs25Report = Fs25ModInstaller.Install();
                var farm = Settings.Current.Profiles.FirstOrDefault(p => p.Game == "fs25" && p.Buttons.Any(b => b.Key == ""));
                if (farm != null) Settings.Update(_ => GameBindings.Import(farm));
            }
            else Fs25Report = "Fant ikke Farming Simulator 25";
        });
    }

    private static void SafeTick(Action a) { try { a(); } catch (Exception ex) { Log.Error("Timer failed", ex); } }

    private void OnFrame(TelemetryFrame f)
    {
        if (f.Game != "fs25")
        {
            Toasts.OnFrame(f);
            Career.OnFrame(f);
        }
        if ((DateTime.UtcNow - _lastTel).TotalMilliseconds < 90) return;
        _lastTel = DateTime.UtcNow;
        Hub.Broadcast("tel", f);
    }

    private void PcTick()
    {
        var f = Telemetry.Latest;
        Playtime.Tick(f);
        if (Hub.Clients.Count == 0) return;
        Hub.Broadcast("pc", Stats.Sample());
        var ctx = Context(f);
        var json = Json.Serialize(ctx);
        if (json != _ctxJson) { _ctxJson = json; Hub.Broadcast("ctx", ctx, true); }
    }

    private void NavTick()
    {
        if (Hub.Clients.Count == 0) return;
        Hub.Broadcast("nav", Map.Update(Telemetry.Latest));
    }

    /// <summary>Which profile and instrument style apply right now.</summary>
    public sealed record Ctx(string? ProfileId, string Style, string AutoStyle, string Game, string TruckId, string Truck, bool Demo, bool Connected);

    public Ctx Context(TelemetryFrame f)
    {
        var s = Settings.Current;
        Profile? p = null;
        if (s.AutoProfile)
            p = s.Profiles.FirstOrDefault(x => x.Trucks.Contains(f.TruckId)) ?? s.Profiles.FirstOrDefault(x => x.Game == f.Game && x.Trucks.Count == 0);
        p ??= s.Profiles.FirstOrDefault(x => x.Id == s.ActiveProfileId) ?? s.Profiles.FirstOrDefault();
        var style = p?.Style ?? "auto";
        var autoStyle = s.TruckStyles.TryGetValue(f.TruckId, out var ts) ? ts : Defaults.StyleForTruck(f.TruckBrandId, f.TruckId);
        if (style == "auto") style = autoStyle;
        return new Ctx(p?.Id, style, autoStyle, f.Game, f.TruckId, $"{f.TruckBrand} {f.TruckName}".Trim(), f.Demo, f.Connected && !f.Demo);
    }

    private Profile? ActiveProfile()
    {
        var id = Context(Telemetry.Latest).ProfileId;
        return Settings.Current.Profiles.FirstOrDefault(p => p.Id == id);
    }

    public object State(Client? c)
    {
        var s = Settings.Current;
        return new
        {
            version = AppInfo.Version,
            machine = Environment.MachineName,
            device = c == null ? null : new { c.Device.Id, c.Device.Name, c.Device.StartPage, c.Device.Model, c.Device.Lang },
            language = s.Language,
            fs25 = new { found = Fs25ModInstaller.GameFound, modInstalled = Fs25ModInstaller.Installed, report = Fs25Report, connected = Telemetry.Fs25.Active },
            devices = s.Devices.Select(d => new { d.Id, d.Name, d.StartPage, d.Model, lastSeen = d.LastSeen.ToString("dd.MM HH:mm"), online = Hub.Clients.Any(x => x.Device.Id == d.Id) }),
            profiles = s.Profiles,
            activeProfileId = s.ActiveProfileId,
            autoProfile = s.AutoProfile,
            truckStyles = s.TruckStyles,
            styles = Defaults.Styles,
            pcPages = s.PcPages,
            catalog = PcActions.Catalog,
            pinSet = s.PinHash != null,
            unlocked = c == null || s.PinHash == null || c.IsAdmin,
            update = new { current = Updates.Current, latest = Updates.Latest, available = Updates.Available, installing = Updates.Installing, notes = Updates.Notes },
            changelog = UpdateService.Changelog(),
            mapStatus = Map.Status,
            plugin = PluginReport,
            lanAddress = PairingService.LanAddress(),
            port = s.Port,
            playtimeToday = Math.Round(Playtime.TodayMinutes),
            ctx = Context(Telemetry.Latest),
        };
    }

    private async Task SendStateAsync(Client c)
    {
        c.Device.LastSeen = DateTime.Now;
        await Hub.SendAsync(c, "state", State(c));
        await Hub.SendAsync(c, "career", Career.Summary());
    }

    public async Task BroadcastStateAsync()
    {
        foreach (var c in Hub.Clients) await Hub.SendAsync(c, "state", State(c));
    }

    private void BroadcastCareer() => Hub.Broadcast("career", Career.Summary(), true);

    private static string Str(JsonElement m, string name) => m.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
    private static int Int(JsonElement m, string name) => m.TryGetProperty(name, out var v) && v.TryGetInt32(out var i) ? i : 0;
    private static bool Bool(JsonElement m, string name) => m.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;

    private async Task OnMessageAsync(Client c, JsonElement m)
    {
        var t = Str(m, "t");
        bool admin = Settings.Current.PinHash == null || c.IsAdmin;
        async Task Reply(string type, object payload) => await Hub.SendAsync(c, type, payload);
        async Task Denied() => await Reply("toast", new Toast { Kind = "warn", Icon = "lock", Title = "Låst", Text = "Skriv inn PIN-koden først" });

        switch (t)
        {
            case "key":
            {
                var id = Str(m, "id"); var phase = Str(m, "phase");
                var b = ActiveProfile()?.Buttons.FirstOrDefault(x => x.Id == id);
                var key = b?.Key ?? Str(m, "key");
                if (string.IsNullOrEmpty(key)) return;
                if (phase == "down") KeySender.Down(key);
                else if (phase == "up") KeySender.Up(key);
                else await KeySender.TapAsync(key);
                break;
            }
            case "pc":
            {
                var msg = await Pc.RunAsync(Str(m, "action"), Str(m, "phase") is { Length: > 0 } ph ? ph : "tap");
                if (!string.IsNullOrEmpty(msg)) await Reply("toast", new Toast { Kind = "info", Icon = "pc", Title = msg, Sound = false });
                Hub.Broadcast("pc", Stats.Sample());
                break;
            }
            case "page": c.Page = Str(m, "page"); break;
            case "unlock":
                if (Settings.CheckPin(Str(m, "pin"))) { c.AdminUntil = DateTime.UtcNow.AddMinutes(10); await Reply("state", State(c)); await Reply("unlocked", new { ok = true }); }
                else await Reply("unlocked", new { ok = false });
                break;
            case "lock": c.AdminUntil = DateTime.MinValue; await Reply("state", State(c)); break;
            case "career": await Reply("career", Career.Summary()); break;
            case "identify":
            {
                var id = Str(m, "id");
                foreach (var x in Hub.Clients.Where(x => x.Device.Id == id)) await Hub.SendAsync(x, "identify", new { name = x.Device.Name });
                break;
            }
            case "setTruckStyle":
            {
                var truck = Str(m, "truckId"); var style = Str(m, "style");
                if (truck.Length > 0) Settings.Update(s => { if (style == "auto") s.TruckStyles.Remove(truck); else s.TruckStyles[truck] = style; });
                break;
            }
            case "setStartPage":
            {
                var id = Str(m, "id"); var page = Str(m, "page");
                Settings.Update(s => { var d = s.Devices.FirstOrDefault(x => x.Id == id); if (d != null) d.StartPage = page; });
                break;
            }
            case "checkUpdate": await Updates.CheckAsync(); break;
            case "setLang":
            {
                var lang = Str(m, "lang");
                if (lang is "" or "no" or "en") Settings.Update(s => { var d = s.Devices.FirstOrDefault(x => x.Id == c.Device.Id); if (d != null) d.Lang = lang; });
                break;
            }
            case "captureKey":
            {
                // The tablet waits while the player presses the key on the PC keyboard.
                await Reply("keyCapture", new { state = "listening", seconds = 10 });
                var key = await KeyCapture.CaptureAsync(TimeSpan.FromSeconds(10));
                await Reply("keyCapture", new { state = key != null ? "done" : "timeout", key });
                break;
            }
            default:
                if (!admin) { await Denied(); return; }
                await AdminMessageAsync(c, t, m);
                break;
        }
    }

    private async Task AdminMessageAsync(Client c, string t, JsonElement m)
    {
        async Task Reply(string type, object payload) => await Hub.SendAsync(c, type, payload);
        switch (t)
        {
            case "saveProfile":
            {
                var p = m.GetProperty("profile").Deserialize<Profile>(Json.Options);
                if (p == null) return;
                Settings.Update(s => { var i = s.Profiles.FindIndex(x => x.Id == p.Id); if (i >= 0) s.Profiles[i] = p; else s.Profiles.Add(p); });
                break;
            }
            case "deleteProfile":
            {
                var id = Str(m, "id");
                Settings.Update(s => { if (s.Profiles.Count > 1) s.Profiles.RemoveAll(x => x.Id == id); });
                break;
            }
            case "newProfile":
            {
                var p = new Profile { Name = Str(m, "name") is { Length: > 0 } n ? n : "Ny profil", Game = Str(m, "game") is { Length: > 0 } g ? g : "ets2", Buttons = Defaults.TruckButtons() };
                var truck = Str(m, "truckId"); if (truck.Length > 0) p.Trucks.Add(truck);
                Settings.Update(s => s.Profiles.Add(p));
                break;
            }
            case "setActiveProfile": Settings.Update(s => s.ActiveProfileId = Str(m, "id")); break;
            case "setAutoProfile": Settings.Update(s => s.AutoProfile = Bool(m, "on")); break;
            case "savePcKey":
            {
                var page = Int(m, "page"); var index = Int(m, "index");
                var k = m.GetProperty("key").Deserialize<PcKey>(Json.Options) ?? new PcKey();
                Settings.Update(s =>
                {
                    while (s.PcPages.Count <= page) s.PcPages.Add(Enumerable.Range(0, 15).Select(_ => new PcKey()).ToList());
                    while (s.PcPages[page].Count <= index) s.PcPages[page].Add(new PcKey());
                    s.PcPages[page][index] = k;
                });
                break;
            }
            case "renameDevice":
            {
                var id = Str(m, "id"); var name = Str(m, "name").Trim();
                if (name.Length is > 0 and <= 30) Settings.Update(s => { var d = s.Devices.FirstOrDefault(x => x.Id == id); if (d != null) d.Name = name; });
                break;
            }
            case "removeDevice":
            {
                var id = Str(m, "id");
                Settings.Update(s => s.Devices.RemoveAll(x => x.Id == id));
                foreach (var x in Hub.Clients.Where(x => x.Device.Id == id)) await Hub.SendAsync(x, "unpaired", new { });
                break;
            }
            case "installUpdate": _ = Updates.InstallAsync(); break;
            case "importKeys":
            {
                var id = Str(m, "id");
                GameBindings.ImportResult? r = null;
                Settings.Update(s => { var p = s.Profiles.FirstOrDefault(x => x.Id == id); if (p != null) r = GameBindings.Import(p); });
                await Reply("keysImported", r ?? new GameBindings.ImportResult(false, "", new(), new(), "Fant ikke profilen"));
                break;
            }
            case "installFsMod":
                Fs25Report = Fs25ModInstaller.Install();
                await Reply("toast", new Toast { Kind = "info", Icon = "info", Title = "Farming Simulator 25", Text = Fs25Report });
                await BroadcastStateAsync();
                break;
            case "setPin":
            {
                var pin = Str(m, "pin");
                Settings.Update(s => s.PinHash = pin.Length >= 4 ? SettingsStore.HashPin(pin) : null);
                break;
            }
        }
    }

    public void Dispose()
    {
        foreach (var t in _timers) t.Dispose();
        Telemetry.Dispose(); Stats.Dispose(); Discovery.Dispose();
    }
}
