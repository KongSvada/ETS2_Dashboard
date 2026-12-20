using System.IO.Pipes;
using System.Text.Json;
using System.Xml.Linq;
using ETS2Dashboard.Input;

namespace ETS2Dashboard.Telemetry;

/// <summary>Farming Simulator 25 only: what the tractor and its implements are doing.</summary>
public sealed class FsInfo
{
    public bool InVehicle { get; set; }
    public string Vehicle { get; set; } = "";
    public string GearGroup { get; set; } = "";
    public int Direction { get; set; } = 1;
    public bool WorkFront { get; set; }
    public bool WorkBack { get; set; }
    public bool Ai { get; set; }
    public bool ImplLowered { get; set; }
    public bool ImplOn { get; set; }
    public string FuelType { get; set; } = "diesel";
    public double Money { get; set; }
    public int Day { get; set; }
    public float Wear { get; set; }
    public List<FsImplement> Implements { get; set; } = new();
}

public sealed class FsImplement
{
    public string Name { get; set; } = "";
    public bool Lowered { get; set; }
    public bool On { get; set; }
    public bool Folded { get; set; }
    public float Fill { get; set; } = -1;
}

/// <summary>
/// Receives data from the FS25_ETS2Dashboard mod. The mod writes one JSON line ~10 times a second to a named pipe,
/// or, if the game blocks that, to modSettings\FS25_ETS2Dashboard\telemetry.xml, which is polled here.
/// </summary>
public sealed class Fs25Service : IDisposable
{
    public const string PipeName = "ets2dash_fs25";
    private readonly CancellationTokenSource _cts = new();
    private Timer? _poll;
    private DateTime _last = DateTime.MinValue;
    private DateTime _fileStamp = DateTime.MinValue;
    private TelemetryFrame? _frame;

    public bool Active => (DateTime.UtcNow - _last).TotalSeconds < 3 && _frame != null;
    public TelemetryFrame? Latest => Active ? _frame : null;
    public static string TelemetryFile => Path.Combine(GameBindings.Fs25UserDir, "modSettings", "FS25_ETS2Dashboard", "telemetry.xml");

    public void Start()
    {
        if (!OperatingSystem.IsWindows()) return;
        Task.Run(() => PipeLoopAsync(_cts.Token));
        _poll = new Timer(_ => PollFile(), null, 2000, 250);
    }

    private async Task PipeLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var server = new NamedPipeServerStream(PipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                await server.WaitForConnectionAsync(ct);
                Log.Info("FS25 mod connected");
                using var reader = new StreamReader(server);
                string? line;
                while ((line = await reader.ReadLineAsync(ct)) != null) Parse(line);
                Log.Info("FS25 mod disconnected");
            }
            catch (OperationCanceledException) { return; }
            catch (Exception ex) { Log.Warn("FS25 pipe: " + ex.Message); await Task.Delay(2000, ct).ContinueWith(_ => { }); }
        }
    }

    private void PollFile()
    {
        try
        {
            if ((DateTime.UtcNow - _last).TotalSeconds < 1) return; // the pipe is working
            var fi = new FileInfo(TelemetryFile);
            if (!fi.Exists || fi.LastWriteTimeUtc == _fileStamp) return;
            _fileStamp = fi.LastWriteTimeUtc;
            if ((DateTime.UtcNow - fi.LastWriteTimeUtc).TotalSeconds > 5) return;
            using var fs = new FileStream(fi.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var doc = XDocument.Load(fs);
            var json = doc.Root?.Element("data")?.Value ?? doc.Root?.Value;
            if (!string.IsNullOrWhiteSpace(json)) Parse(json);
        }
        catch { /* the game may be writing the file right now */ }
    }

    private void Parse(string line)
    {
        try
        {
            using var doc = JsonDocument.Parse(line);
            var r = doc.RootElement;
            float F(string n) => r.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.Number ? (float)v.GetDouble() : 0f;
            bool B(string n) => r.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.True;
            string S(string n) => r.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

            var fs = new FsInfo
            {
                InVehicle = B("in"), Vehicle = S("name"), GearGroup = S("grp"), Direction = (int)F("dir"),
                WorkFront = B("wf"), WorkBack = B("wb"), Ai = B("ai"), FuelType = S("fuelType"),
                Money = F("money"), Day = (int)F("day"), Wear = F("wear"),
            };
            if (r.TryGetProperty("impl", out var impl) && impl.ValueKind == JsonValueKind.Array)
                foreach (var i in impl.EnumerateArray().Take(6))
                    fs.Implements.Add(new FsImplement
                    {
                        Name = i.TryGetProperty("n", out var n) ? n.GetString() ?? "" : "",
                        Lowered = i.TryGetProperty("low", out var l) && l.ValueKind == JsonValueKind.True,
                        On = i.TryGetProperty("on", out var o) && o.ValueKind == JsonValueKind.True,
                        Folded = i.TryGetProperty("fold", out var fo) && fo.ValueKind == JsonValueKind.True,
                        Fill = i.TryGetProperty("fill", out var fl) && fl.ValueKind == JsonValueKind.Number ? (float)fl.GetDouble() : -1,
                    });
            fs.ImplLowered = fs.Implements.Any(i => i.Lowered);
            fs.ImplOn = fs.Implements.Any(i => i.On);

            int turn = (int)F("turn");
            var time = S("time");
            int minutes = 0;
            if (time.Length >= 4 && TimeSpan.TryParse(time, out var ts)) minutes = (int)ts.TotalMinutes;

            _frame = new TelemetryFrame
            {
                Connected = true, Demo = false, Game = "fs25", Paused = B("paused"),
                Speed = F("spd"), Rpm = F("rpm"), RpmMax = Math.Max(1000, F("rpmMax")),
                GearText = S("gear") is { Length: > 0 } g ? g : "N", Automatic = B("auto"),
                CruiseOn = B("cc"), Cruise = F("ccSpd"),
                Fuel = F("fuel"), FuelCap = 1, AdBlue = F("def"), AdBlueCap = 1,
                LowBeam = B("lights"), HighBeam = B("hi"), Beacon = B("beacon"),
                BlinkL = turn == 1, BlinkR = turn == 2, Hazard = turn == 3,
                BlinkLActive = turn == 1 || turn == 3, BlinkRActive = turn == 2 || turn == 3,
                EngineOn = B("eng"), ElectricOn = B("eng"), ParkingBrake = B("hb"),
                TruckName = fs.Vehicle, GameMinutes = minutes,
                Fs = fs,
            };
            _last = DateTime.UtcNow;
        }
        catch (Exception ex) { Log.Warn("FS25 data: " + ex.Message); }
    }

    public void Dispose() { _cts.Cancel(); _poll?.Dispose(); }
}
