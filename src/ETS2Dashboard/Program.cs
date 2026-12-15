using System.Diagnostics;
using ETS2Dashboard.Plugin;
using ETS2Dashboard.Tray;
using ETS2Dashboard.Web;

namespace ETS2Dashboard;

public static class Program
{
    public static int Main(string[] args)
    {
        // Helper modes used by the installer.
        if (args.Contains("--install-plugin")) { Console.WriteLine(PluginInstaller.InstallAll()); return 0; }
        if (args.Contains("--uninstall-cleanup")) { PluginInstaller.UninstallAll(); return 0; }
        if (args.Contains("--version")) { Console.WriteLine(AppInfo.Version); return 0; }

        using var mutex = new Mutex(true, @"Local\ETS2_Dashboard_SingleInstance", out var first);
        var settingsPeek = new Settings.SettingsStore();
        var adminUrl = $"http://localhost:{settingsPeek.Current.Port}/admin/";
        if (!first) { OpenBrowser(adminUrl); return 0; }

        Log.Info($"ETS2_Dashboard {AppInfo.Version} starting");
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Error("Unhandled", e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) => { Log.Error("Unobserved task", e.Exception); e.SetObserved(); };

        var dash = new DashboardApp();
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ContentRootPath = AppInfo.AppDir, WebRootPath = AppInfo.WebRoot });
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls($"http://0.0.0.0:{dash.Settings.Current.Port}");
        var app = builder.Build();
        Endpoints.Map(app, dash);

        var quit = new ManualResetEventSlim();
        var tray = new TrayIcon($"ETS2_Dashboard {AppInfo.Version}", () => OpenBrowser(adminUrl), new()
        {
            ("Åpne kontrollpanel", () => OpenBrowser(adminUrl)),
            ("Par nytt nettbrett", () => { dash.Pairing.NewCode(); OpenBrowser(adminUrl + "#par"); }),
            ("Installer telemetri-plugin på nytt", () => dash.RaiseNotify("Plugin", PluginInstaller.InstallAll(dash.Settings.Current))),
            ("Se etter oppdatering", () => { dash.Updates.CheckAsync().Wait(); dash.RaiseNotify("Oppdatering", dash.Updates.Available ? $"Versjon {dash.Updates.Latest} er klar" : "Du har nyeste versjon"); }),
            ("-", () => { }),
            ("Avslutt", () => quit.Set()),
        });
        dash.Notify += (t, x) => tray.ShowBalloon(t, x);

        try
        {
            app.Start();
        }
        catch (Exception ex)
        {
            Log.Error($"Could not start web server on port {dash.Settings.Current.Port}", ex);
            tray.Start();
            Thread.Sleep(500);
            tray.ShowBalloon("ETS2_Dashboard", $"Port {dash.Settings.Current.Port} er opptatt. Lukk andre programmer eller bytt port.");
            Thread.Sleep(8000);
            return 1;
        }
        dash.Start();
        tray.Start();
        Log.Info($"Listening on port {dash.Settings.Current.Port}");
        if (dash.Settings.Current.Devices.Count == 0) OpenBrowser(adminUrl + "#par");

        quit.Wait();
        Log.Info("Exiting");
        tray.Dispose();
        app.StopAsync().Wait(3000);
        dash.Dispose();
        return 0;
    }

    public static void OpenBrowser(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch (Exception ex) { Log.Error("Could not open browser", ex); }
    }
}
