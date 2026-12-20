namespace ETS2Dashboard.Telemetry;

/// <summary>One snapshot of the game, as sent to the tablets (~10 times per second).</summary>
public sealed class TelemetryFrame
{
    public bool Connected { get; set; }
    public bool Demo { get; set; }
    public bool Paused { get; set; }
    public string Game { get; set; } = "";

    // Driving
    public float Speed { get; set; }
    public float SpeedLimit { get; set; }
    public bool CruiseOn { get; set; }
    public float Cruise { get; set; }
    public float Rpm { get; set; }
    public float RpmMax { get; set; } = 2500;
    public int Gear { get; set; }
    public string GearText { get; set; } = "N";
    public bool Automatic { get; set; } = true;

    // Fluids and gauges
    public float Fuel { get; set; }
    public float FuelCap { get; set; } = 1;
    public float FuelRange { get; set; }
    public float FuelAvg { get; set; }
    public float AdBlue { get; set; }
    public float AdBlueCap { get; set; } = 1;
    public float Air { get; set; }
    public float OilPressure { get; set; }
    public float OilTemp { get; set; }
    public float WaterTemp { get; set; }
    public float Battery { get; set; }
    public float Odometer { get; set; }

    // Lights and switches
    public bool BlinkL { get; set; }
    public bool BlinkR { get; set; }
    public bool BlinkLActive { get; set; }
    public bool BlinkRActive { get; set; }
    public bool Hazard { get; set; }
    public bool LowBeam { get; set; }
    public bool HighBeam { get; set; }
    public bool Beacon { get; set; }
    public bool ParkingLights { get; set; }
    public bool ParkingBrake { get; set; }
    public bool MotorBrake { get; set; }
    public int Retarder { get; set; }
    public int RetarderMax { get; set; }
    public bool RetarderOn => Retarder > 0;
    public bool DiffLock { get; set; }
    public bool Wipers { get; set; }
    public bool EngineOn { get; set; }
    public bool ElectricOn { get; set; }
    public bool LiftAxle { get; set; }

    // Warnings
    public bool WAir { get; set; }
    public bool WFuel { get; set; }
    public bool WAdBlue { get; set; }
    public bool WOil { get; set; }
    public bool WWater { get; set; }
    public bool WBattery { get; set; }

    // Navigation (from the game's own GPS)
    public float NavDistance { get; set; }
    public float NavTime { get; set; }

    // Job
    public bool OnJob { get; set; }
    public string JobFrom { get; set; } = "";
    public string JobFromCompany { get; set; } = "";
    public string JobTo { get; set; } = "";
    public string JobToId { get; set; } = "";
    public string JobToCompany { get; set; } = "";
    public string JobToCompanyId { get; set; } = "";
    public string Cargo { get; set; } = "";
    public float CargoMass { get; set; }
    public float CargoDamage { get; set; }
    public long Income { get; set; }
    public int JobRemainingMin { get; set; }

    // Trailers
    public List<TrailerInfo> Trailers { get; set; } = new();
    public bool TrailerAttached => Trailers.Any(t => t.Attached);

    // Truck
    public string TruckBrandId { get; set; } = "";
    public string TruckBrand { get; set; } = "";
    public string TruckId { get; set; } = "";
    public string TruckName { get; set; } = "";
    public float DamageEngine { get; set; }
    public float DamageCabin { get; set; }
    public float DamageChassis { get; set; }
    public float DamageTransmission { get; set; }
    public float DamageWheels { get; set; }

    // Time
    public int GameMinutes { get; set; }
    public string GameClock => $"{GameMinutes / 60 % 24:00}:{GameMinutes % 60:00}";
    public int RestMin { get; set; }

    // Position (world coordinates, metres)
    public double X { get; set; }
    public double Z { get; set; }
    public float Heading { get; set; }

    /// <summary>Farming Simulator 25 details; null in the truck games.</summary>
    public FsInfo? Fs { get; set; }
}

public sealed class TrailerInfo
{
    public string Name { get; set; } = "";
    public bool Attached { get; set; }
    public float DamageBody { get; set; }
    public float DamageCargo { get; set; }
    public float DamageChassis { get; set; }
    public float DamageWheels { get; set; }
}
