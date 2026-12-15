using ETS2Dashboard.Telemetry;

namespace ETS2Dashboard.Events;

public sealed class Toast
{
    public string Kind { get; set; } = "info";   // info, warn, danger, good
    public string Icon { get; set; } = "info";
    public string Title { get; set; } = "";
    public string Text { get; set; } = "";
    public bool Sound { get; set; } = true;
    public bool Vibrate { get; set; }
}

/// <summary>Turns game events and value changes into short on-screen messages ("varsler").</summary>
public sealed class ToastDetector
{
    private TelemetryFrame? _prev;
    private bool _fuelWarned, _restWarned60, _restWarned15, _airWarned;
    private DateTime _speedingSince = DateTime.MaxValue;
    private DateTime _lastSpeedToast = DateTime.MinValue;
    private float _lastCargoDamage;
    public event Action<Toast>? Toast;

    private void Emit(string kind, string icon, string title, string text, bool vibrate = false) =>
        Toast?.Invoke(new Toast { Kind = kind, Icon = icon, Title = title, Text = text, Vibrate = vibrate });

    public static string OffenceText(string offence) => offence switch
    {
        "Speeding_camera" => "Fartskamera",
        "Speeding" => "For høy fart",
        "Red_signal" => "Kjørte på rødt",
        "No_lights" => "Kjørte uten lys",
        "Wrong_way" => "Kjørte i feil retning",
        "Crash" => "Kollisjon",
        "Avoid_sleeping" => "Kjørte uten hvile",
        "Avoid_weighting" => "Kjørte forbi veiestasjon",
        "Illegal_trailer" => "Ulovlig henger",
        "Avoid_Inspection" => "Unngikk kontroll",
        "Illegal_Border_Crossing" => "Ulovlig grensepassering",
        "Hard_Shoulder_Violation" => "Kjørte i veiskulderen",
        "Damaged_Vehicle_Usage" => "Kjørte skadet kjøretøy",
        _ => "Bot",
    };

    public void OnEvent(GameEvent e)
    {
        switch (e.Kind)
        {
            case GameEventKind.Fined: Emit("danger", "fine", $"Bot: {e.Amount:N0} €".Replace(',', ' '), OffenceText(e.Text), true); break;
            case GameEventKind.Tollgate: Emit("info", "toll", "Bomstasjon", $"Betalt {e.Amount:N0} €".Replace(',', ' ')); break;
            case GameEventKind.Ferry: Emit("info", "ferry", "Ferge", e.Text); break;
            case GameEventKind.Train: Emit("info", "train", "Tog", e.Text); break;
            case GameEventKind.JobDelivered: Emit("good", "flag", "Levert!", $"{e.Text} · +{e.Amount:N0} €".Replace(',', ' ')); break;
            case GameEventKind.JobCancelled: Emit("warn", "x", "Oppdrag avbrutt", e.Amount > 0 ? $"Gebyr {e.Amount:N0} €".Replace(',', ' ') : ""); break;
            case GameEventKind.JobStarted: Emit("info", "box", "Nytt oppdrag", ""); break;
            case GameEventKind.Refuel: Emit("good", "fuel", "Fylt drivstoff", e.Amount > 0 ? $"{e.Amount} €" : ""); break;
        }
    }

    public void OnFrame(TelemetryFrame f)
    {
        if (!f.Connected || f.Paused) { _prev = f; return; }
        var fuelPct = f.FuelCap > 0 ? f.Fuel / f.FuelCap : 1;
        if (fuelPct < 0.15f && !_fuelWarned) { _fuelWarned = true; Emit("warn", "fuel", "Lite drivstoff", $"{fuelPct:P0} igjen · ca. {f.FuelRange:0} km"); }
        if (fuelPct > 0.25f) _fuelWarned = false;

        if (f.RestMin > 0 && f.RestMin <= 60 && !_restWarned60) { _restWarned60 = true; Emit("warn", "bed", "Snart hvile", $"Du må hvile om {f.RestMin} min"); }
        if (f.RestMin > 0 && f.RestMin <= 15 && !_restWarned15) { _restWarned15 = true; Emit("danger", "bed", "Hvil nå!", $"{f.RestMin} min til du må sove", true); }
        if (f.RestMin > 90) { _restWarned60 = false; _restWarned15 = false; }

        if (f.WAir && !_airWarned) { _airWarned = true; Emit("danger", "air", "Lavt lufttrykk", "Vent til trykket bygger seg opp", true); }
        if (!f.WAir) _airWarned = false;

        if (f.CargoDamage - _lastCargoDamage > 0.01f && _prev != null)
            Emit("warn", "box", "Skade på lasten", $"Lasten er nå {f.CargoDamage:P0} skadet");
        _lastCargoDamage = f.CargoDamage;

        // Speeding: more than 5 km/h over the limit for 3 seconds
        if (f.SpeedLimit > 1 && f.Speed > f.SpeedLimit + 5)
        {
            if (_speedingSince == DateTime.MaxValue) _speedingSince = DateTime.UtcNow;
            if ((DateTime.UtcNow - _speedingSince).TotalSeconds > 3 && (DateTime.UtcNow - _lastSpeedToast).TotalSeconds > 60)
            {
                _lastSpeedToast = DateTime.UtcNow;
                Emit("warn", "speed", "For fort", $"{f.Speed:0} km/t i {f.SpeedLimit:0}-sone");
            }
        }
        else _speedingSince = DateTime.MaxValue;
        _prev = f;
    }
}
