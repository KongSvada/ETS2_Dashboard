using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;
using ETS2Dashboard.Pairing;
using ETS2Dashboard.Plugin;
using ETS2Dashboard.Input;
using ETS2Dashboard.Settings;

namespace ETS2Dashboard.Web;

public static class Endpoints
{
    private static bool IsLocal(HttpContext ctx)
    {
        var ip = ctx.Connection.RemoteIpAddress;
        return ip == null || IPAddress.IsLoopback(ip);
    }

    public static void Map(WebApplication app, DashboardApp dash)
    {
        // Admin pages and API: only from the PC itself.
        app.Use(async (ctx, next) =>
        {
            var path = ctx.Request.Path.Value ?? "";
            if ((path.StartsWith("/admin") || path.StartsWith("/api/admin")) && !IsLocal(ctx))
            {
                ctx.Response.StatusCode = 403;
                await ctx.Response.WriteAsync("Kontrollpanelet kan bare åpnes på PC-en.");
                return;
            }
            ctx.Response.Headers["Cache-Control"] = "no-cache";
            await next();
        });

        app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(15) });
        var types = new FileExtensionContentTypeProvider();
        types.Mappings[".apk"] = "application/vnd.android.package-archive";
        types.Mappings[".webmanifest"] = "application/manifest+json";
        types.Mappings[".md"] = "text/plain; charset=utf-8";
        Directory.CreateDirectory(AppInfo.WebRoot);
        var files = new PhysicalFileProvider(AppInfo.WebRoot);
        app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = files });
        app.UseStaticFiles(new StaticFileOptions { FileProvider = files, ContentTypeProvider = types });

        app.MapGet("/api/info", () => Results.Json(new { name = AppInfo.Name, version = AppInfo.Version, machine = Environment.MachineName }));
        app.MapGet("/api/apk-version", () =>
        {
            var f = Path.Combine(AppInfo.WebRoot, "apk", "version.txt");
            return Results.Text(File.Exists(f) ? File.ReadAllText(f).Trim() : "0");
        });
        app.MapGet("/api/check", (HttpContext ctx) => dash.Pairing.Authenticate(ctx.Request.Query["token"]) == null ? Results.StatusCode(401) : Results.Ok());
        app.MapGet("/onboard", (HttpContext ctx) => Results.Redirect("/onboard.html" + ctx.Request.QueryString));

        app.MapPost("/api/pair", async (HttpContext ctx) =>
        {
            var body = await JsonDocument.ParseAsync(ctx.Request.Body);
            string S(string n) => body.RootElement.TryGetProperty(n, out var v) ? v.GetString() ?? "" : "";
            var d = dash.Pairing.Pair(S("code"), S("name"), S("model"));
            if (d == null) return Results.Json(new { ok = false, error = "Koden er feil eller utløpt. Vis en ny QR-kode på PC-en." }, statusCode: 400);
            dash.RaiseNotify("Nytt nettbrett paret", d.Name);
            return Results.Json(new { ok = true, token = d.Token, deviceId = d.Id, name = d.Name });
        });

        app.Map("/ws", async (HttpContext ctx) =>
        {
            if (!ctx.WebSockets.IsWebSocketRequest) { ctx.Response.StatusCode = 400; return; }
            var device = dash.Pairing.Authenticate(ctx.Request.Query["token"]);
            if (device == null) { ctx.Response.StatusCode = 401; return; }
            using var socket = await ctx.WebSockets.AcceptWebSocketAsync();
            await dash.Hub.RunAsync(socket, device, ctx.RequestAborted);
        });

        // ---- Admin (PC control panel) ----
        app.MapGet("/api/admin/state", () =>
        {
            var (code, expires) = dash.Pairing.CurrentCode();
            var s = dash.Settings.Current;
            var ip = PairingService.LanAddress();
            return Results.Json(new
            {
                version = AppInfo.Version,
                code,
                expiresIn = (int)(expires - DateTime.UtcNow).TotalSeconds,
                onboardUrl = $"http://{ip}:{s.Port}/onboard?c={code}&h={ip}&p={s.Port}",
                lanAddress = ip,
                port = s.Port,
                devices = s.Devices.Select(d => new { d.Id, d.Name, d.Model, d.StartPage, paired = d.Paired.ToString("dd.MM.yyyy"), lastSeen = d.LastSeen.ToString("dd.MM HH:mm"), online = dash.Hub.Clients.Any(c => c.Device.Id == d.Id) }),
                pinSet = s.PinHash != null,
                playtime = s.Playtime,
                playtimeToday = Math.Round(dash.Playtime.TodayMinutes),
                pingTarget = s.PingTarget,
                autoUpdate = s.AutoUpdate,
                discord = s.Discord,
                extraGameFolders = s.ExtraGameFolders,
                games = PluginInstaller.FindGames(s),
                plugin = dash.PluginReport,
                map = dash.Map.Status,
                telemetry = dash.Telemetry.GameConnected ? "Spillet er tilkoblet" : "Venter på spillet (demodata vises)",
                demo = dash.Telemetry.DemoWhenIdle,
                update = new { current = dash.Updates.Current, latest = dash.Updates.Latest, available = dash.Updates.Available, installing = dash.Updates.Installing },
                career = dash.Career.Summary(),
                log = Log.LatestLogText(),
                language = s.Language,
                fs25 = new { found = Fs25ModInstaller.GameFound, modInstalled = Fs25ModInstaller.Installed, modsDir = Fs25ModInstaller.ModsDir(), report = dash.Fs25Report, connected = dash.Telemetry.Fs25.Active },
                profiles = s.Profiles.Select(p => new { p.Id, p.Name, p.Game }),
                audioOutputs = Pc.Audio.ListOutputs().Select(d => new { id = d.Id, name = d.Name, isDefault = d.IsDefault, isVirtual = d.IsVirtual,
                    chosen = s.AudioOutputs.Count > 0 ? s.AudioOutputs.Contains(d.Id) : !d.IsVirtual }),
                audioChosen = s.AudioOutputs.Count > 0,
            }, Json.Options);
        });
        app.MapPost("/api/admin/newcode", () => { dash.Pairing.NewCode(); return Results.Ok(); });
        app.MapPost("/api/admin/settings", async (HttpContext ctx) =>
        {
            using var doc = await JsonDocument.ParseAsync(ctx.Request.Body);
            var r = doc.RootElement;
            dash.Settings.Update(s =>
            {
                if (r.TryGetProperty("pin", out var pin)) { var p = pin.GetString() ?? ""; s.PinHash = p.Length >= 4 ? SettingsStore.HashPin(p) : null; }
                if (r.TryGetProperty("playtime", out var pt)) s.Playtime = pt.Deserialize<PlaytimeSettings>(Json.Options) ?? s.Playtime;
                if (r.TryGetProperty("pingTarget", out var ping) && !string.IsNullOrWhiteSpace(ping.GetString())) s.PingTarget = ping.GetString()!.Trim();
                if (r.TryGetProperty("autoUpdate", out var au)) s.AutoUpdate = au.GetBoolean();
                if (r.TryGetProperty("discord", out var dc)) s.Discord = dc.Deserialize<DiscordHotkeys>(Json.Options) ?? s.Discord;
                if (r.TryGetProperty("extraGameFolders", out var eg)) s.ExtraGameFolders = eg.Deserialize<List<string>>(Json.Options) ?? new();
                if (r.TryGetProperty("port", out var port) && port.TryGetInt32(out var pn) && pn is > 1024 and < 65535) s.Port = pn;
                if (r.TryGetProperty("language", out var lang) && lang.GetString() is "auto" or "no" or "en") s.Language = lang.GetString()!;
                if (r.TryGetProperty("audioOutputs", out var ao)) s.AudioOutputs = ao.Deserialize<List<string>>(Json.Options) ?? new();
            });
            if (r.TryGetProperty("demo", out var demo)) dash.Telemetry.DemoWhenIdle = demo.GetBoolean();
            return Results.Ok();
        });
        app.MapPost("/api/admin/device/remove", async (HttpContext ctx) =>
        {
            using var doc = await JsonDocument.ParseAsync(ctx.Request.Body);
            var id = doc.RootElement.GetProperty("id").GetString();
            dash.Settings.Update(s => s.Devices.RemoveAll(d => d.Id == id));
            foreach (var c in dash.Hub.Clients.Where(c => c.Device.Id == id)) await dash.Hub.SendAsync(c, "unpaired", new { });
            return Results.Ok();
        });
        app.MapPost("/api/admin/device/rename", async (HttpContext ctx) =>
        {
            using var doc = await JsonDocument.ParseAsync(ctx.Request.Body);
            var id = doc.RootElement.GetProperty("id").GetString(); var name = doc.RootElement.GetProperty("name").GetString()?.Trim() ?? "";
            if (name.Length > 0) dash.Settings.Update(s => { var d = s.Devices.FirstOrDefault(x => x.Id == id); if (d != null) d.Name = name; });
            return Results.Ok();
        });
        app.MapPost("/api/admin/device/identify", async (HttpContext ctx) =>
        {
            using var doc = await JsonDocument.ParseAsync(ctx.Request.Body);
            var id = doc.RootElement.GetProperty("id").GetString();
            foreach (var c in dash.Hub.Clients.Where(c => c.Device.Id == id)) await dash.Hub.SendAsync(c, "identify", new { name = c.Device.Name });
            return Results.Ok();
        });
        app.MapPost("/api/admin/fs25/install", async () => { var r = Fs25ModInstaller.Install(); await dash.BroadcastStateAsync(); return Results.Json(new { report = r }); });
        app.MapPost("/api/admin/keys/import", async (HttpContext ctx) =>
        {
            using var doc = await JsonDocument.ParseAsync(ctx.Request.Body);
            var id = doc.RootElement.GetProperty("id").GetString();
            GameBindings.ImportResult? result = null;
            dash.Settings.Update(s => { var p = s.Profiles.FirstOrDefault(x => x.Id == id); if (p != null) result = GameBindings.Import(p); });
            return result == null ? Results.NotFound() : Results.Json(result, Json.Options);
        });
        app.MapPost("/api/admin/plugin/install", () => Results.Json(new { report = PluginInstaller.InstallAll(dash.Settings.Current) }));
        app.MapPost("/api/admin/update/check", async () => { await dash.Updates.CheckAsync(); return Results.Ok(); });
        app.MapPost("/api/admin/update/install", async () => Results.Json(new { ok = await dash.Updates.InstallAsync() }));
        app.MapPost("/api/admin/career/reset", () =>
        {
            dash.Career.Data.Deliveries.Clear(); dash.Career.Data.TotalKm = 0; dash.Career.Data.TotalIncome = 0; dash.Career.Data.Fines = 0; dash.Career.Data.FinesAmount = 0;
            return Results.Ok();
        });
    }
}
