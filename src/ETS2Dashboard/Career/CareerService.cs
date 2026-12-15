using ETS2Dashboard.Telemetry;

namespace ETS2Dashboard.Career;

public sealed class Delivery
{
    public DateTime Date { get; set; } = DateTime.Now;
    public string Route { get; set; } = "";
    public string Cargo { get; set; } = "";
    public long Revenue { get; set; }
    public float DistanceKm { get; set; }
    public float Damage { get; set; }
    public int Xp { get; set; }
}

public sealed class CareerData
{
    public double TotalKm { get; set; }
    public long TotalIncome { get; set; }
    public int Fines { get; set; }
    public long FinesAmount { get; set; }
    public int Tolls { get; set; }
    public int Ferries { get; set; }
    public double DrivingMinutes { get; set; }
    public List<Delivery> Deliveries { get; set; } = new();
}

/// <summary>Keeps statistics across sessions: km, deliveries, income, fines, best delivery, favourite routes and badges.</summary>
public sealed class CareerService
{
    private readonly string _path = Path.Combine(AppInfo.DataDir, "career.json");
    private readonly object _gate = new();
    private float _lastOdo = -1;
    private DateTime _lastSave = DateTime.UtcNow;
    public CareerData Data { get; }
    public event Action<string>? Badge;

    public CareerService() { Data = Json.LoadFile(_path, () => new CareerData()); }

    public void OnFrame(TelemetryFrame f)
    {
        if (!f.Connected || f.Demo || f.Paused) { _lastOdo = -1; return; }
        lock (_gate)
        {
            if (_lastOdo >= 0)
            {
                var delta = f.Odometer - _lastOdo;
                if (delta > 0 && delta < 2) // ignore teleports/ferries/loading a save
                {
                    var before = Data.TotalKm;
                    Data.TotalKm += delta;
                    Data.DrivingMinutes += 0.1 / 60.0;
                    foreach (var km in new[] { 100, 1000, 10000, 50000, 100000 })
                        if (before < km && Data.TotalKm >= km) Badge?.Invoke($"{km:N0} km".Replace(',', ' '));
                }
            }
            _lastOdo = f.Odometer;
            if ((DateTime.UtcNow - _lastSave).TotalSeconds > 60) Save();
        }
    }

    public void OnEvent(GameEvent e)
    {
        lock (_gate)
        {
            switch (e.Kind)
            {
                case GameEventKind.Fined: Data.Fines++; Data.FinesAmount += e.Amount; break;
                case GameEventKind.Tollgate: Data.Tolls++; break;
                case GameEventKind.Ferry: Data.Ferries++; break;
                case GameEventKind.JobDelivered:
                    Data.Deliveries.Add(new Delivery { Route = e.Text, Cargo = e.Cargo, Revenue = e.Amount, DistanceKm = e.Distance, Damage = e.Damage, Xp = e.Xp });
                    Data.TotalIncome += e.Amount;
                    if (Data.Deliveries.Count == 1) Badge?.Invoke("Første levering");
                    if (e.Damage < 0.001f && Data.Deliveries.Count(d => d.Damage < 0.001f) == 1) Badge?.Invoke("Levering uten skade");
                    break;
            }
            Save();
        }
    }

    private void Save()
    {
        _lastSave = DateTime.UtcNow;
        try { Json.SaveFile(_path, Data); } catch (Exception ex) { Log.Error("Career save failed", ex); }
    }

    /// <summary>Summary for the Karriere page.</summary>
    public object Summary()
    {
        lock (_gate)
        {
            var d = Data;
            var best = d.Deliveries.OrderByDescending(x => x.Revenue).FirstOrDefault();
            var routes = d.Deliveries.GroupBy(x => x.Route).OrderByDescending(g => g.Count()).Take(3)
                .Select(g => new { route = g.Key, count = g.Count() }).ToList();
            var noDamage = d.Deliveries.Count(x => x.Damage < 0.001f);
            var badges = new List<object>
            {
                new { id = "first", title = "Første levering", got = d.Deliveries.Count >= 1 },
                new { id = "ten", title = "10 leveranser", got = d.Deliveries.Count >= 10 },
                new { id = "fifty", title = "50 leveranser", got = d.Deliveries.Count >= 50 },
                new { id = "km1k", title = "1 000 km", got = d.TotalKm >= 1000 },
                new { id = "km10k", title = "10 000 km", got = d.TotalKm >= 10000 },
                new { id = "km100k", title = "100 000 km", got = d.TotalKm >= 100000 },
                new { id = "clean", title = "Levering uten skade", got = noDamage >= 1 },
                new { id = "clean10", title = "10 uten skade", got = noDamage >= 10 },
                new { id = "nofine", title = "100 mil uten bot", got = d.TotalKm >= 1000 && d.Fines == 0 },
                new { id = "rich", title = "1 million €", got = d.TotalIncome >= 1_000_000 },
            };
            return new
            {
                totalKm = Math.Round(d.TotalKm),
                deliveries = d.Deliveries.Count,
                income = d.TotalIncome,
                fines = d.Fines,
                finesAmount = d.FinesAmount,
                tolls = d.Tolls,
                ferries = d.Ferries,
                hours = Math.Round(d.DrivingMinutes / 60, 1),
                best = best == null ? null : new { best.Route, best.Cargo, best.Revenue, date = best.Date.ToString("dd.MM.yyyy") },
                routes,
                recent = d.Deliveries.AsEnumerable().Reverse().Take(8).Select(x => new { x.Route, x.Cargo, x.Revenue, damage = Math.Round(x.Damage * 100), date = x.Date.ToString("dd.MM") }),
                badges,
            };
        }
    }
}
