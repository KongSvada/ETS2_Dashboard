using ETS2Dashboard.Plugin;
using ETS2Dashboard.Settings;
using ETS2Dashboard.Telemetry;
using TsMap;

namespace ETS2Dashboard.Navigation;

/// <summary>
/// Reads the map from the installed game once (a few minutes the first time, then cached),
/// plans the route to the job's destination and produces turn-by-turn guidance and the moving map for the tablets.
/// </summary>
public sealed class MapService
{
    private readonly SettingsStore _settings;
    private MapGraph? _graph;
    private string _graphGame = "";
    private Router.Route? _route;
    private string _routeKey = "";
    private int _lastIndex;
    private int _offRouteCount;
    private DateTime _lastRouteAttempt = DateTime.MinValue;
    private volatile bool _routing;
    private readonly object _gate = new();

    public string Status { get; private set; } = "Venter på spillet";
    public bool Ready => _graph != null;

    public MapService(SettingsStore settings) { _settings = settings; }

    /// <summary>Starts loading the map for the given game in the background (no-op if already loaded/loading).</summary>
    public void EnsureLoaded(string game)
    {
        lock (_gate)
        {
            if (game == _graphGame) return;
            _graphGame = game;
            _graph = null; _route = null; _routeKey = "";
        }
        Task.Run(() => Load(game));
    }

    private void Load(string game)
    {
        try
        {
            var gameName = game == "ats" ? "American Truck Simulator" : "Euro Truck Simulator 2";
            var install = PluginInstaller.FindGames(_settings.Current).FirstOrDefault(g => g.Game == gameName);
            if (install == null) { Status = "Fant ikke spillmappen – navigasjon bruker bare spillets avstand"; return; }
            var dir = Path.Combine(AppInfo.DataDir, "map"); Directory.CreateDirectory(dir);
            var cache = Path.Combine(dir, $"{game}-{Fingerprint(install.Folder)}.bin");
            var g = File.Exists(cache) ? MapGraph.Load(cache) : null;
            if (g == null)
            {
                Status = "Leser kartet fra spillfilene (første gang tar det noen minutter) …";
                Log.Info($"Parsing map from {install.Folder}");
                var mapper = new TsMapper(install.Folder, new List<Mod>()) { IsEts2 = game != "ats" };
                mapper.Parse();
                g = MapGraph.Build(mapper, s => Status = s);
                foreach (var old in Directory.GetFiles(dir, $"{game}-*.bin")) try { File.Delete(old); } catch { }
                g.Save(cache);
                GC.Collect();
                Log.Info($"Map ready: {g.NodeCount} nodes, {g.EdgeCount} edges, {g.Cities.Count} cities, {g.Companies.Count} companies");
            }
            lock (_gate) { if (_graphGame == game) _graph = g; }
            Status = "Kart klart";
        }
        catch (Exception ex)
        {
            Log.Error("Map load failed", ex);
            Status = "Kunne ikke lese kartet – navigasjon bruker bare spillets avstand";
        }
    }

    private static string Fingerprint(string folder)
    {
        long h = 17;
        foreach (var f in Directory.GetFiles(folder, "*.scs").OrderBy(x => x))
        {
            var fi = new FileInfo(f);
            h = h * 31 + fi.Length; h = h * 31 + fi.LastWriteTimeUtc.Ticks;
        }
        return (h & 0x7FFFFFFFFFFF).ToString("x");
    }

    /// <summary>Nav payload for the tablets (called ~2 times per second).</summary>
    public object Update(TelemetryFrame f)
    {
        if (f.Game == "fs25")
            return new { status = "fs25", ready = false, hasRoute = false, next = (object?)null, then = (object?)null, route = (object?)null,
                roads = new List<object>(), labels = new List<object>(), navDistance = 0f, navTime = 0f };
        if (f.Connected && !f.Demo) EnsureLoaded(f.Game);
        var g = _graph;
        var tx = (float)f.X; var tz = (float)f.Z;
        var th = f.Heading * MathF.PI * 2;
        var fx = -MathF.Sin(th); var fz = -MathF.Cos(th);  // forward
        var rx = MathF.Cos(th); var rz = -MathF.Sin(th);   // right

        (float r, float u) Local(float x, float z) { var dx = x - tx; var dz = z - tz; return (dx * rx + dz * rz, dx * fx + dz * fz); }

        object? next = null, then = null;
        List<float[]>? routeLocal = null;
        if (g != null && f.OnJob && !f.Demo)
        {
            var key = $"{f.JobToId}|{f.JobToCompanyId}";
            if ((_route == null || key != _routeKey) && !_routing && (DateTime.UtcNow - _lastRouteAttempt).TotalSeconds > 5)
                Reroute(g, f, key);
            var route = _route;
            if (route != null && route.Polyline.Count > 1)
            {
                var (idx, s, dev) = Project(route, tx, tz);
                if (dev > 45) { if (++_offRouteCount > 6 && !_routing) Reroute(g, f, key); } else _offRouteCount = 0;
                var upcoming = route.Maneuvers.Where(m => m.At > s + 5).Take(2).ToList();
                if (upcoming.Count > 0) next = new { type = upcoming[0].Type, text = upcoming[0].Text, distance = upcoming[0].At - s };
                if (upcoming.Count > 1) then = new { type = upcoming[1].Type, text = upcoming[1].Text, distance = upcoming[1].At - upcoming[0].At };
                routeLocal = new List<float[]>();
                var pts = new List<float>();
                for (int i = Math.Max(0, idx - 3); i < route.Polyline.Count && route.Along[i] < s + 4000; i++)
                {
                    var (lr, lu) = Local(route.Polyline[i].x, route.Polyline[i].z);
                    pts.Add(MathF.Round(lr, 1)); pts.Add(MathF.Round(lu, 1));
                }
                routeLocal.Add(pts.ToArray());
            }
        }
        else if (!f.OnJob) { _route = null; _routeKey = ""; }

        // Roads around the truck
        var roads = new List<object>();
        var labels = new List<object>();
        if (g != null && !f.Demo)
        {
            foreach (var e in g.EdgesNear(tx, tz, 2200))
            {
                var pts = new float[g.PointCount[e] * 2];
                for (int i = 0; i < g.PointCount[e]; i++)
                {
                    var p = g.Point(e, i); var (lr, lu) = Local(p.x, p.z);
                    pts[i * 2] = MathF.Round(lr, 1); pts[i * 2 + 1] = MathF.Round(lu, 1);
                }
                roads.Add(new { k = (int)g.Kind[e], p = pts });
            }
            foreach (var c in g.Cities)
            {
                var (lr, lu) = Local(c.X, c.Z);
                if (lr * lr + lu * lu < 6000 * 6000) labels.Add(new { name = c.Name, r = MathF.Round(lr), u = MathF.Round(lu) });
            }
        }
        else if (f.Demo) roads = DemoRoads();

        return new
        {
            status = f.Demo ? "Demo" : Status,
            ready = g != null,
            hasRoute = _route != null,
            next = next ?? (f.Demo ? new { type = "slight-right", text = "Hold til høyre", distance = 1200f - (f.Odometer * 1000 % 1200) } : null),
            then = then ?? (f.Demo ? new { type = "straight", text = "Fortsett", distance = 38000f } : null),
            route = routeLocal ?? (f.Demo ? new List<float[]> { new float[] { 0, 0, 0, 420, 30, 560, 120, 640, 600, 900 } } : null),
            roads,
            labels = f.Demo ? new List<object> { new { name = "Göteborg", r = 450f, u = 900f }, new { name = "Uddevalla", r = -500f, u = 500f } } : labels,
            navDistance = f.NavDistance,
            navTime = f.NavTime,
        };
    }

    private static List<object> DemoRoads() => new()
    {
        new { k = 1, p = new float[] { 0, -200, 0, 420, 30, 560, 120, 640, 600, 900, 1200, 1100 } },
        new { k = 1, p = new float[] { 0, 420, -60, 560, -260, 680, -900, 820 } },
        new { k = 0, p = new float[] { -700, -150, 700, -150 } },
        new { k = 0, p = new float[] { -400, 200, -400, -400 } },
        new { k = 0, p = new float[] { 250, 1000, 250, -300 } },
        new { k = 0, p = new float[] { 300, 100, 900, 100 } },
    };

    private void Reroute(MapGraph g, TelemetryFrame f, string key)
    {
        _routing = true; _lastRouteAttempt = DateTime.UtcNow;
        var snapshot = f;
        Task.Run(() =>
        {
            try
            {
                var target = FindDestination(g, snapshot);
                var start = SnapTruck(g, (float)snapshot.X, (float)snapshot.Z, snapshot.Heading);
                if (target < 0 || start.edge < 0) { Log.Info($"Route: no start/target (target {target}, start {start.edge})"); _route = null; _routeKey = key; return; }
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var r = Router.Find(g, start.edge, start.forward, start.remaining, target);
                Log.Info($"Route to {snapshot.JobTo}: {(r == null ? "not found" : $"{r.Length / 1000:0.0} km, {r.Maneuvers.Count} instructions")} in {sw.ElapsedMilliseconds} ms");
                _route = r; _routeKey = key; _lastIndex = 0; _offRouteCount = 0;
            }
            catch (Exception ex) { Log.Error("Routing failed", ex); }
            finally { _routing = false; }
        });
    }

    private static int FindDestination(MapGraph g, TelemetryFrame f)
    {
        var cityTok = MapGraph.Token(f.JobToId);
        var city = g.Cities.FirstOrDefault(c => c.Token == cityTok);
        var compTok = MapGraph.Token(f.JobToCompanyId);
        var comps = g.Companies.Where(c => c.Token == compTok).ToList();
        (float x, float z)? dest = null;
        if (comps.Count > 0)
        {
            var c = city.Token != 0 ? comps.OrderBy(c => Sq(c.X - city.X) + Sq(c.Z - city.Z)).First() : comps.First();
            dest = (c.X, c.Z);
        }
        else if (city.Token != 0) dest = (city.X, city.Z);
        if (dest == null) return -1;
        return g.NearestNode(dest.Value.x, dest.Value.z, 1500);
    }

    /// <summary>Finds the road the truck is on, pointing the way it drives.</summary>
    private static (int edge, bool forward, float remaining) SnapTruck(MapGraph g, float x, float z, float heading)
    {
        var th = heading * MathF.PI * 2; var fx = -MathF.Sin(th); var fz = -MathF.Cos(th);
        int best = -1; bool bestFwd = true; float bestScore = float.MaxValue, bestRemain = 0;
        foreach (var e in g.EdgesNear(x, z, 120))
        {
            if (g.Kind[e] == MapGraph.EdgeKind.Ferry) continue;
            int cnt = g.PointCount[e]; float acc = 0;
            for (int i = 0; i < cnt - 1; i++)
            {
                var a = g.Point(e, i); var b = g.Point(e, i + 1);
                var sx = b.x - a.x; var sz = b.z - a.z; var sl = MathF.Sqrt(sx * sx + sz * sz); if (sl < 0.01f) continue;
                var t = Math.Clamp(((x - a.x) * sx + (z - a.z) * sz) / (sl * sl), 0, 1);
                var px = a.x + sx * t; var pz = a.z + sz * t;
                var d = MathF.Sqrt(Sq(px - x) + Sq(pz - z));
                var dot = (sx * fx + sz * fz) / sl;
                bool fwd = dot >= 0;
                if (fwd && (g.Dir[e] & 1) == 0) { acc += sl; continue; }
                if (!fwd && (g.Dir[e] & 2) == 0) { acc += sl; continue; }
                var score = d + (1 - Math.Abs(dot)) * 40;
                if (score < bestScore)
                {
                    bestScore = score; best = e; bestFwd = fwd;
                    var along = acc + sl * t;
                    bestRemain = fwd ? g.EdgeLength[e] - along : along;
                }
                acc += sl;
            }
        }
        return (best, bestFwd, Math.Max(0, bestRemain));
    }

    /// <summary>Closest point on the route (segment projection). Returns the vertex index before it, distance along the route and how far off the truck is.</summary>
    private (int index, float along, float deviation) Project(Router.Route r, float x, float z)
    {
        int bestI = _lastIndex; float bestD = float.MaxValue, bestAlong = r.Along[Math.Min(_lastIndex, r.Along.Count - 1)];
        int from = Math.Max(0, _lastIndex - 20), to = Math.Min(r.Polyline.Count - 2, _lastIndex + 400);
        for (int i = from; i <= to; i++)
        {
            var a = r.Polyline[i]; var b = r.Polyline[i + 1];
            var sx = b.x - a.x; var sz = b.z - a.z; var l2 = sx * sx + sz * sz;
            var t = l2 < 0.0001f ? 0 : Math.Clamp(((x - a.x) * sx + (z - a.z) * sz) / l2, 0, 1);
            var px = a.x + sx * t; var pz = a.z + sz * t;
            var d = Sq(px - x) + Sq(pz - z);
            if (d < bestD) { bestD = d; bestI = i; bestAlong = r.Along[i] + (r.Along[i + 1] - r.Along[i]) * t; }
        }
        _lastIndex = bestI;
        return (bestI, bestAlong, MathF.Sqrt(bestD));
    }

    private static float Sq(float v) => v * v;
}
