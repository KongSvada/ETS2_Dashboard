using SCSSdkClient;
using SCSSdkClient.Object;

namespace ETS2Dashboard.Telemetry;

/// <summary>
/// Reads the game through the SCS telemetry plugin (shared memory "Local\SCSTelemetry").
/// When the game is not running, it can produce demo data so the tablets always show something.
/// </summary>
public sealed class TelemetryService : IDisposable
{
    private SCSSdkTelemetry? _sdk;
    private readonly DemoTelemetry _demo = new();
    public Fs25Service Fs25 { get; } = new();
    private DateTime _lastData = DateTime.MinValue;
    private Timer? _demoTimer;

    public TelemetryFrame Latest { get; private set; } = new();
    /// <summary>When true and the game is not running, demo data is shown.</summary>
    public bool DemoWhenIdle { get; set; } = true;
    public bool GameConnected => (DateTime.UtcNow - _lastData).TotalSeconds < 3 && Latest.Connected && !Latest.Demo;

    public event Action<TelemetryFrame>? Frame;
    public event Action<GameEvent>? GameEvent;

    public void Start()
    {
        try
        {
            _sdk = new SCSSdkTelemetry(100);
            _sdk.Data += OnData;
            _sdk.Fined += (_, _) => Raise(GameEventKind.Fined);
            _sdk.Tollgate += (_, _) => Raise(GameEventKind.Tollgate);
            _sdk.Ferry += (_, _) => Raise(GameEventKind.Ferry);
            _sdk.Train += (_, _) => Raise(GameEventKind.Train);
            _sdk.JobDelivered += (_, _) => Raise(GameEventKind.JobDelivered);
            _sdk.JobCancelled += (_, _) => Raise(GameEventKind.JobCancelled);
            _sdk.JobStarted += (_, _) => Raise(GameEventKind.JobStarted);
            _sdk.RefuelPayed += (_, _) => Raise(GameEventKind.Refuel);
        }
        catch (Exception ex) { Log.Error("Telemetry start failed", ex); }

        Fs25.Start();

        // When the truck games send nothing: Farming Simulator 25 if its mod is talking, else the demo.
        _demoTimer = new Timer(_ =>
        {
            if ((DateTime.UtcNow - _lastData).TotalSeconds < 3) return;
            var f = Fs25.Latest ?? (DemoWhenIdle ? _demo.Next() : new TelemetryFrame { Connected = false });
            Latest = f;
            Frame?.Invoke(f);
        }, null, 1000, 100);
    }

    private SCSTelemetry? _raw;

    private void Raise(GameEventKind kind)
    {
        var raw = _raw;
        var ev = new GameEvent { Kind = kind };
        try
        {
            if (raw != null)
            {
                var gp = raw.GamePlay;
                switch (kind)
                {
                    case GameEventKind.Fined: ev.Amount = gp.FinedEvent.Amount; ev.Text = gp.FinedEvent.Offence.ToString(); break;
                    case GameEventKind.Tollgate: ev.Amount = gp.TollgateEvent.PayAmount; break;
                    case GameEventKind.Ferry: ev.Amount = gp.FerryEvent.PayAmount; ev.Text = $"{gp.FerryEvent.SourceName} → {gp.FerryEvent.TargetName}"; break;
                    case GameEventKind.Train: ev.Amount = gp.TrainEvent.PayAmount; ev.Text = $"{gp.TrainEvent.SourceName} → {gp.TrainEvent.TargetName}"; break;
                    case GameEventKind.JobDelivered:
                        var d = gp.JobDelivered;
                        ev.Amount = d.Revenue; ev.Distance = d.DistanceKm; ev.Damage = d.CargoDamage; ev.Xp = d.EarnedXp;
                        ev.Text = $"{raw.JobValues.CitySource} → {raw.JobValues.CityDestination}";
                        ev.Cargo = raw.JobValues.CargoValues.Name;
                        break;
                    case GameEventKind.JobCancelled: ev.Amount = gp.JobCancelled.Penalty; break;
                    case GameEventKind.Refuel: ev.Amount = (long)gp.RefuelEvent.Amount; break;
                }
            }
        }
        catch (Exception ex) { Log.Error("Event read failed", ex); }
        GameEvent?.Invoke(ev);
    }

    private void OnData(SCSTelemetry d, bool newTimestamp)
    {
        try
        {
            _raw = d;
            if (!d.SdkActive) return;
            _lastData = DateTime.UtcNow;
            var f = Map(d);
            Latest = f;
            Frame?.Invoke(f);
        }
        catch (Exception ex) { Log.Error("Telemetry mapping failed", ex); }
    }

    private static TelemetryFrame Map(SCSTelemetry d)
    {
        var c = d.TruckValues.CurrentValues;
        var k = d.TruckValues.ConstantsValues;
        var dash = c.DashboardValues;
        var lights = c.LightsValues;
        var brakes = c.MotorValues.BrakeValues;
        var job = d.JobValues;
        var shifter = k.MotorValues.ShifterTypeValue;
        var automatic = shifter == ShifterType.Automatic || shifter == ShifterType.Arcade;
        var gear = dash.GearDashboards;

        var f = new TelemetryFrame
        {
            Connected = true,
            Paused = d.Paused,
            Game = d.Game == SCSGame.Ats ? "ats" : "ets2",
            Speed = dash.Speed.Kph,
            SpeedLimit = d.NavigationValues.SpeedLimit.Kph,
            CruiseOn = dash.CruiseControl,
            Cruise = dash.CruiseControlSpeed.Kph,
            Rpm = dash.RPM,
            RpmMax = k.MotorValues.EngineRpmMax > 0 ? k.MotorValues.EngineRpmMax : 2500,
            Gear = gear,
            GearText = gear > 0 ? (automatic ? "A" : "") + gear : gear < 0 ? "R" + (-gear) : "N",
            Automatic = automatic,
            Fuel = dash.FuelValue.Amount,
            FuelCap = k.CapacityValues.Fuel > 0 ? k.CapacityValues.Fuel : 1,
            FuelRange = dash.FuelValue.Range,
            FuelAvg = dash.FuelValue.AverageConsumption * 100f,
            AdBlue = dash.AdBlue,
            AdBlueCap = k.CapacityValues.AdBlue > 0 ? k.CapacityValues.AdBlue : 1,
            Air = brakes.AirPressure * 0.0689476f, // psi → bar
            OilPressure = dash.OilPressure * 0.0689476f,
            OilTemp = dash.OilTemperature,
            WaterTemp = dash.WaterTemperature,
            Battery = dash.BatteryVoltage,
            Odometer = dash.Odometer,
            BlinkL = lights.BlinkerLeftOn,
            BlinkR = lights.BlinkerRightOn,
            BlinkLActive = lights.BlinkerLeftActive,
            BlinkRActive = lights.BlinkerRightActive,
            Hazard = lights.HazardWarningLights,
            LowBeam = lights.BeamLow,
            HighBeam = lights.BeamHigh,
            Beacon = lights.Beacon,
            ParkingLights = lights.Parking,
            ParkingBrake = brakes.ParkingBrake,
            MotorBrake = brakes.MotorBrake,
            Retarder = (int)brakes.RetarderLevel,
            RetarderMax = (int)k.MotorValues.RetarderStepCount,
            DiffLock = c.DifferentialLock,
            Wipers = dash.Wipers,
            EngineOn = c.EngineEnabled,
            ElectricOn = c.ElectricEnabled,
            LiftAxle = c.LiftAxle,
            WAir = dash.WarningValues.AirPressure || dash.WarningValues.AirPressureEmergency,
            WFuel = dash.WarningValues.FuelW,
            WAdBlue = dash.WarningValues.AdBlue,
            WOil = dash.WarningValues.OilPressure,
            WWater = dash.WarningValues.WaterTemperature,
            WBattery = dash.WarningValues.BatteryVoltage,
            NavDistance = d.NavigationValues.NavigationDistance,
            NavTime = d.NavigationValues.NavigationTime,
            OnJob = d.SpecialEventsValues.OnJob,
            JobFrom = job.CitySource ?? "",
            JobFromCompany = job.CompanySource ?? "",
            JobTo = job.CityDestination ?? "",
            JobToId = job.CityDestinationId ?? "",
            JobToCompany = job.CompanyDestination ?? "",
            JobToCompanyId = job.CompanyDestinationId ?? "",
            Cargo = job.CargoValues.Name ?? "",
            CargoMass = job.CargoValues.Mass,
            CargoDamage = job.CargoValues.CargoDamage,
            Income = (long)job.Income,
            JobRemainingMin = job.RemainingDeliveryTime.Value,
            TruckBrandId = k.BrandId ?? "",
            TruckBrand = k.Brand ?? "",
            TruckId = k.Id ?? "",
            TruckName = k.Name ?? "",
            DamageEngine = c.DamageValues.Engine,
            DamageCabin = c.DamageValues.Cabin,
            DamageChassis = c.DamageValues.Chassis,
            DamageTransmission = c.DamageValues.Transmission,
            DamageWheels = c.DamageValues.WheelsAvg,
            GameMinutes = (int)d.CommonValues.GameTime.Value,
            RestMin = d.CommonValues.NextRestStop.Value,
            X = c.PositionValue.Position.X,
            Z = c.PositionValue.Position.Z,
            Heading = c.PositionValue.Orientation.Heading,
        };
        if (d.TrailerValues != null)
            foreach (var t in d.TrailerValues)
            {
                if (t == null || string.IsNullOrEmpty(t.Id)) continue;
                f.Trailers.Add(new TrailerInfo
                {
                    Name = string.IsNullOrEmpty(t.Name) ? t.Id : t.Name,
                    Attached = t.Attached,
                    DamageBody = t.DamageValues.Body,
                    DamageCargo = t.DamageValues.Cargo,
                    DamageChassis = t.DamageValues.Chassis,
                    DamageWheels = t.DamageValues.Wheels,
                });
            }
        return f;
    }

    public void Dispose()
    {
        _demoTimer?.Dispose();
        _sdk?.Dispose();
    }
}

public enum GameEventKind { Fined, Tollgate, Ferry, Train, JobStarted, JobDelivered, JobCancelled, Refuel }

public sealed class GameEvent
{
    public GameEventKind Kind { get; set; }
    public long Amount { get; set; }
    public string Text { get; set; } = "";
    public string Cargo { get; set; } = "";
    public float Distance { get; set; }
    public float Damage { get; set; }
    public int Xp { get; set; }
}
