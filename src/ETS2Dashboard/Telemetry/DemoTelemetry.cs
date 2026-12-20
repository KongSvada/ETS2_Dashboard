namespace ETS2Dashboard.Telemetry;

/// <summary>Plausible moving data for testing without the game ("demomodus").</summary>
public sealed class DemoTelemetry
{
    private int _t;
    private double _odo = 48213.0;
    private double _x = -31000, _z = -5500;
    private float _fuel = 0.64f;

    public TelemetryFrame Next()
    {
        _t++;
        var s = Math.Sin(_t / 25.0);
        var speed = (float)(77 + s * 5);
        _odo += speed / 3.6 / 10 / 1000;
        _fuel = Math.Max(0.05f, _fuel - 0.00002f);
        var heading = (float)((0.12 + Math.Sin(_t / 300.0) * 0.05) % 1.0);
        var rad = heading * Math.PI * 2;
        _x -= Math.Sin(rad) * speed / 36;
        _z -= Math.Cos(rad) * speed / 36;
        var blink = (_t / 5) % 2 == 0;
        var blinkActive = (_t / 120) % 4 == 1;
        return new TelemetryFrame
        {
            Connected = true,
            Demo = true,
            Game = "ets2",
            Speed = speed,
            SpeedLimit = 80,
            CruiseOn = true,
            Cruise = 80,
            Rpm = (float)(1250 + s * 110 + Math.Sin(_t / 3.0) * 8),
            RpmMax = 2500,
            Gear = 10,
            GearText = "A10",
            Fuel = _fuel * 800,
            FuelCap = 800,
            FuelRange = _fuel * 800 / 0.314f,
            FuelAvg = 31.4f,
            AdBlue = 0.81f * 80,
            AdBlueCap = 80,
            Air = 8.6f,
            OilPressure = 4.2f,
            OilTemp = 92,
            WaterTemp = 84,
            Battery = 27.8f,
            Odometer = (float)_odo,
            BlinkL = blinkActive && blink,
            BlinkLActive = blinkActive,
            LowBeam = true,
            MotorBrake = true,
            Retarder = 2,
            RetarderMax = 5,
            EngineOn = true,
            ElectricOn = true,
            NavDistance = 412000 - _t * 2,
            NavTime = 5 * 3600 + 12 * 60 - _t / 5,
            OnJob = true,
            JobFrom = "Oslo",
            JobFromCompany = "Eksempel AS",
            JobTo = "Göteborg",
            JobToId = "goteborg",
            JobToCompany = "Eksempel Logistikk",
            Cargo = "Maskindeler",
            CargoMass = 18400,
            CargoDamage = 0.01f,
            Income = 24850,
            JobRemainingMin = 270,
            Trailers = { new TrailerInfo { Name = "Kapsel-henger", Attached = true, DamageBody = 0.02f, DamageCargo = 0.01f } },
            TruckBrandId = "scania",
            TruckBrand = "Demo",
            TruckId = "scania.s_2016",
            TruckName = "lastebil",
            GameMinutes = 21 * 60 + 12 + _t / 100,
            RestMin = 245 - _t / 600,
            X = _x,
            Z = _z,
            Heading = heading,
        };
    }
}
