using ETS2Dashboard.Settings;

namespace ETS2Dashboard.Profiles;

/// <summary>Factory defaults: ETS2/ATS button sets, PC buttons and the truck → instrument style rules.</summary>
public static class Defaults
{
    public static class Icons
    {
        public const string LowBeam = "M14 6c4 0 7 2.7 7 6s-3 6-7 6c-1.5 0-2-2.7-2-6s.5-6 2-6z M9 9 3 11 M9 12 3 14 M9 15 3 17";
        public const string HighBeam = "M14 6c4 0 7 2.7 7 6s-3 6-7 6c-1.5 0-2-2.7-2-6s.5-6 2-6z M9 8H3 M9 12H3 M9 16H3";
        public const string Flash = "M13 2 4 14h7l-1 8 9-12h-7z";
        public const string Beacon = "M7 19h10 M8 19v-6a4 4 0 0 1 8 0v6 M12 3v2 M4.5 6.5 6 8 M19.5 6.5 18 8";
        public const string Wipers = "M3 18a10 10 0 0 1 18 0 M12 18 8 8";
        public const string Horn = "M3 10v4h4l6 5V5l-6 5z M16 8.5a5 5 0 0 1 0 7 M19 5.5a9 9 0 0 1 0 13";
        public const string Left = "M11 5 4 12l7 7 M4 12h16";
        public const string Hazard = "M12 3 2 20h20z M12 9v5 M12 17h.01";
        public const string Right = "M13 5l7 7-7 7 M20 12H4";
        public const string EngineBrake = "M4 16a8 8 0 1 1 16 0 M12 16l4-5 M9 20h6";
        public const string Retarder = "M4 12h16 M8 8l-4 4 4 4 M16 8l4 4-4 4";
        public const string Parking = "M12 3a9 9 0 1 0 0 18 9 9 0 1 0 0-18 M10 16V8h3a2.5 2.5 0 0 1 0 5h-3";
        public const string Cruise = "M5 17a8 8 0 1 1 14 0 M12 13l4-4 M12 13h.01";
        public const string Diff = "M7 4v16 M17 4v16 M7 12h10";
        public const string Trailer = "M3 17h8 M11 17a2 2 0 1 0 4 0 2 2 0 1 0-4 0 M15 17h6 M13 15V7 M10 7h6";
        public const string Camera = "M3 8h4l2-3h6l2 3h4v11H3z M12 10a3 3 0 1 0 0 6 3 3 0 1 0 0-6";
        public const string Map = "M9 4 3 6v14l6-2 6 2 6-2V4l-6 2z M9 4v14 M15 6v14";
        public const string Power = "M12 3v8 M6.5 6.5a8 8 0 1 0 11 0";
        public const string Mic = "M12 3a3 3 0 0 0-3 3v6a3 3 0 0 0 6 0V6a3 3 0 0 0-3-3z M5 11a7 7 0 0 0 14 0 M12 18v3";
        public const string Headset = "M4 15v-3a8 8 0 0 1 16 0v3 M4 15h3v5H4z M17 15h3v5h-3z";
        public const string Screen = "M3 6h18v12H3z M10 9.5v5l4.5-2.5z";
        public const string VolDown = "M4 9v6h4l5 4V5L8 9z M16 12h5";
        public const string VolUp = "M4 9v6h4l5 4V5L8 9z M16 12h5 M18.5 9.5v5";
        public const string Play = "M7 5h3.5v14H7z M13.5 5H17v14h-3.5z";
        public const string Next = "M5 5v14l10-7z M17 5v14";
        public const string Shot = "M3 8h4l2-3h6l2 3h4v11H3z M12 10a3 3 0 1 0 0 6 3 3 0 1 0 0-6";
        public const string Clip = "M4 6h16v12H4z M4 10h16 M8 6l2 4 M13 6l2 4";
        public const string Ptt = "M12 3a3 3 0 0 0-3 3v6a3 3 0 0 0 6 0V6a3 3 0 0 0-3-3z M8 21h8";
        public const string MuteApp = "M4 9v6h4l5 4V5L8 9z M16 9l5 6 M21 9l-5 6";
        public const string Truck = "M2 6h11v10H2z M13 9h4l4 4v3h-8z M6 18a2 2 0 1 0 0 .1 M17 18a2 2 0 1 0 0 .1";
    }

    private static GameButton B(string id, string label, string key, string icon, string state = "", string color = "#f5a524", bool hold = false) =>
        new() { Id = id, Label = label, Key = key, Icon = icon, State = state, Color = color, Hold = hold };

    public static List<GameButton> TruckButtons() => new()
    {
        B("naerlys", "Nærlys", "L", Icons.LowBeam, "lowBeam", "#3ccf6e"),
        B("fjernlys", "Fjernlys", "K", Icons.HighBeam, "highBeam", "#3b82f6"),
        B("lysblink", "Lysblink", "J", Icons.Flash),
        B("varsellys", "Varsellys", "O", Icons.Beacon, "beacon"),
        B("visker", "Vindusvisker", "P", Icons.Wipers, "wipers", "#3ccf6e"),
        B("horn", "Horn", "H", Icons.Horn, hold: true),
        B("blinkv", "Blinklys V", "OemOpenBrackets", Icons.Left, "blinkLActive", "#3ccf6e"),
        B("nodblink", "Nødblink", "F", Icons.Hazard, "hazard", "#ef4444"),
        B("blinkh", "Blinklys H", "OemCloseBrackets", Icons.Right, "blinkRActive", "#3ccf6e"),
        B("motorbrems", "Motorbrems", "B", Icons.EngineBrake, "motorBrake"),
        B("retarder", "Retarder +", "OemQuotes", Icons.Retarder, "retarderOn"),
        B("pbrems", "Parkeringsbrems", "Space", Icons.Parking, "parkingBrake", "#ef4444"),
        B("cruise", "Cruise control", "C", Icons.Cruise, "cruiseOn", "#3ccf6e"),
        B("diff", "Difflås", "V", Icons.Diff, "diffLock"),
        B("henger", "Hengerkobling", "T", Icons.Trailer, "trailerAttached"),
        B("kamera", "Kamera", "D1", Icons.Camera),
        B("kart", "Kart", "M", Icons.Map),
        B("motor", "Motor start/stopp", "E", Icons.Power, "engineOn", "#3ccf6e"),
    };

    /// <summary>Farming Simulator 25. Keys left empty are filled in from the game's own inputBinding.xml.</summary>
    public static List<GameButton> FarmButtons() => new()
    {
        B("fs-lys", "Lys", "F", Icons.LowBeam, "lowBeam", "#3ccf6e"),
        B("fs-arbeidslys", "Arbeidslys foran", "", Icons.HighBeam, "workFront", "#3b82f6"),
        B("fs-arbeidslysbak", "Arbeidslys bak", "", Icons.HighBeam, "workBack", "#3b82f6"),
        B("fs-varsellys", "Varsellys", "Home", Icons.Beacon, "beacon"),
        B("fs-hjelper", "Hjelper", "H", Icons.Cruise, "ai", "#a855f7"),
        B("fs-motor", "Motor start/stopp", "", Icons.Power, "engineOn", "#3ccf6e"),
        B("fs-blinkv", "Blinklys V", "", Icons.Left, "blinkLActive", "#3ccf6e"),
        B("fs-nodblink", "Nødblink", "", Icons.Hazard, "hazard", "#ef4444"),
        B("fs-blinkh", "Blinklys H", "", Icons.Right, "blinkRActive", "#3ccf6e"),
        B("fs-senk", "Senk / hev redskap", "V", Icons.EngineBrake, "implLowered"),
        B("fs-start", "Start / stopp redskap", "B", Icons.Power, "implOn", "#3ccf6e"),
        B("fs-brett", "Brett ut / inn", "X", Icons.Retarder),
        B("fs-fest", "Fest / løsne", "Q", Icons.Trailer),
        B("fs-velg", "Velg redskap", "G", Icons.Diff),
        B("fs-cruise", "Cruise control", "", Icons.Cruise, "cruiseOn", "#3ccf6e"),
        B("fs-bytt", "Bytt kjøretøy", "Tab", Icons.Truck),
        B("fs-kamera", "Kamera", "C", Icons.Camera),
        B("fs-horn", "Horn", "", Icons.Horn, hold: true),
    };

    public static Profile FarmProfile() => new() { Id = "gaarden", Name = "Gården", Game = "fs25", Style = "traktor", Buttons = FarmButtons() };

    public static List<Profile> Profiles() => new()
    {
        new Profile { Id = "langtransport", Name = "Langtransport", Game = "ets2", Style = "auto", Buttons = TruckButtons() },
        new Profile { Id = "amerikaner", Name = "Amerikaner", Game = "ats", Style = "auto", Buttons = TruckButtons() },
        FarmProfile(),
    };

    private static PcKey K(string action, string label, string sub, string icon, string color = "#3b82f6") =>
        new() { Action = action, Label = label, Sub = sub, Icon = icon, Color = color };

    public static List<List<PcKey>> PcPages() => new()
    {
        new()
        {
            K("mic-toggle", "Mikrofon", "Windows", Icons.Mic, "#ef4444"),
            K("discord-deafen", "Discord: demp lyd", "Hurtigtast", Icons.Headset, "#ef4444"),
            K("discord-stream", "Discord-stream", "Eksperimentell", Icons.Screen, "#a855f7"),
            K("vol-down", "Volum ned", "", Icons.VolDown),
            K("vol-up", "Volum opp", "", Icons.VolUp),
            K("audio-next-device", "Bytt lydkilde", "", Icons.Headset),
            K("media-playpause", "Spill/pause", "Spotify", Icons.Play, "#22c55e"),
            K("media-next", "Neste låt", "Spotify", Icons.Next),
            K("screenshot", "Skjermbilde", "Game Bar", Icons.Shot),
            K("clip", "Lagre klipp", "Siste 30 sek", Icons.Clip),
            K("discord-ptt", "Push-to-talk", "Hold inne", Icons.Ptt),
            K("mute-app:eurotrucks2.exe", "Demp spill", "Kun ETS2", Icons.MuteApp),
            K("launch:steam://rungameid/227300", "Start ETS2", "Steam", Icons.Truck),
            new PcKey(), new PcKey(),
        },
        Enumerable.Range(0, 15).Select(_ => new PcKey()).ToList(),
    };

    /// <summary>
    /// Picks an instrument style from the truck model id when the profile says "auto".
    /// The player can override per truck (stored in settings.TruckStyles).
    /// </summary>
    public static string StyleForTruck(string brandId, string truckId)
    {
        var id = (truckId ?? "").ToLowerInvariant();
        var brand = (brandId ?? "").ToLowerInvariant();
        bool Has(params string[] keys) => keys.Any(k => id.Contains(k));

        if (Has("143", "113", "3_series", "3series", "series3", "4_series", "4series", "112", "142", "t_cab", "torpedo")) return "retroA";
        if (brand.Contains("volvo") && Has("fh12", "f12", "f16", "fh_1993", "fh1", "classic_9")) return "retroB";
        if (brand.Contains("scania") && Has("s_2024", "r_2024", "2024", "smart")) return "modernA";
        if (brand.Contains("scania") && Has("2016", "s_", "r_2016", "ng")) return "standard";
        if (brand.Contains("volvo") && Has("2021", "fh5", "aero", "2024")) return "modernB";
        if (brand.Contains("volvo") && Has("2012", "fh4", "fh16_2012")) return "modernC";
        if (Has("2020", "2021", "2022", "2023", "2024", "2025", "euro6", "sway", "tgx_2020", "actros2014", "daf.2021")) return "digital";
        return "standard";
    }

    public static readonly string[] Styles = { "standard", "retroA", "retroB", "digital", "modernA", "modernB", "modernC", "traktor" };
}
