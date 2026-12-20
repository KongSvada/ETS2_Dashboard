using System.Text.RegularExpressions;
using System.Xml.Linq;
using ETS2Dashboard.Settings;

namespace ETS2Dashboard.Input;

/// <summary>
/// Reads the player's own key bindings from the game, so the tablet buttons press the keys the player actually uses.
/// ETS2/ATS: Documents\&lt;game&gt;\profiles|steam_profiles\&lt;id&gt;\controls.sii (the most recently changed profile).
/// FS25: Documents\My Games\FarmingSimulator2025\inputBinding.xml.
/// </summary>
public static class GameBindings
{
    public sealed record ImportResult(bool Ok, string Source, List<object> Updated, List<string> Missing, string Message);

    // Our button ids → the game's action names (several names cover older and newer game versions).
    private static readonly Dictionary<string, string[]> ScsMix = new()
    {
        ["naerlys"] = new[] { "light" },
        ["fjernlys"] = new[] { "hblight" },
        ["lysblink"] = new[] { "lighthorn" },
        ["varsellys"] = new[] { "beacon" },
        ["visker"] = new[] { "wipers", "wippers" },
        ["horn"] = new[] { "horn" },
        ["blinkv"] = new[] { "lblinker" },
        ["blinkh"] = new[] { "rblinker" },
        ["nodblink"] = new[] { "flasher4way", "4wayflasher", "hazard" },
        ["motorbrems"] = new[] { "motorbrake" },
        ["retarder"] = new[] { "retarderup" },
        ["pbrems"] = new[] { "parkingbrake", "parkbrake" },
        ["cruise"] = new[] { "cruiectrl", "cruisectrl" },
        ["diff"] = new[] { "diflock", "difflock" },
        ["henger"] = new[] { "attach", "trailer" },
        ["kamera"] = new[] { "camera1" },
        ["kart"] = new[] { "map", "worldmap" },
        ["motor"] = new[] { "engine" },
        ["lufthorn"] = new[] { "airhorn" },
        ["speilhud"] = new[] { "showmirrors" },
    };

    private static readonly Dictionary<string, string[]> FsAction = new()
    {
        ["fs-lys"] = new[] { "TOGGLE_LIGHTS" },
        ["fs-fjernlys"] = new[] { "TOGGLE_HIGH_BEAM_LIGHT" },
        ["fs-arbeidslys"] = new[] { "TOGGLE_WORK_LIGHT_FRONT" },
        ["fs-arbeidslysbak"] = new[] { "TOGGLE_WORK_LIGHT_BACK" },
        ["fs-varsellys"] = new[] { "TOGGLE_BEACON_LIGHTS" },
        ["fs-blinkv"] = new[] { "TOGGLE_TURNLIGHT_LEFT" },
        ["fs-nodblink"] = new[] { "TOGGLE_TURNLIGHT_HAZARD" },
        ["fs-blinkh"] = new[] { "TOGGLE_TURNLIGHT_RIGHT" },
        ["fs-motor"] = new[] { "TOGGLE_MOTOR_STATE" },
        ["fs-cruise"] = new[] { "TOGGLE_CRUISE_CONTROL" },
        ["fs-senk"] = new[] { "LOWER_IMPLEMENT" },
        ["fs-start"] = new[] { "IMPLEMENT_EXTRA" },
        ["fs-brett"] = new[] { "IMPLEMENT_EXTRA2" },
        ["fs-fest"] = new[] { "ATTACH" },
        ["fs-velg"] = new[] { "SWITCH_IMPLEMENT" },
        ["fs-hjelper"] = new[] { "TOGGLE_AI" },
        ["fs-bytt"] = new[] { "SWITCH_VEHICLE" },
        ["fs-kamera"] = new[] { "CAMERA_SWITCH" },
        ["fs-horn"] = new[] { "HONK" },
        ["fs-pipe"] = new[] { "TOGGLE_PIPE" },
    };

    public static string Documents => Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    public static string Fs25UserDir => Path.Combine(Documents, "My Games", "FarmingSimulator2025");

    public static ImportResult Import(Profile p)
    {
        try
        {
            return p.Game == "fs25" ? ImportFs25(p) : ImportScs(p);
        }
        catch (Exception ex)
        {
            Log.Error("Import of game keys failed", ex);
            return new ImportResult(false, "", new(), new(), "Kunne ikke lese tastene: " + ex.Message);
        }
    }

    // ---------------- ETS2 / ATS ----------------

    public static string? FindControlsSii(string game)
    {
        var folder = Path.Combine(Documents, game == "ats" ? "American Truck Simulator" : "Euro Truck Simulator 2");
        var files = new List<FileInfo>();
        foreach (var sub in new[] { "profiles", "steam_profiles" })
        {
            var dir = Path.Combine(folder, sub);
            if (!Directory.Exists(dir)) continue;
            foreach (var d in Directory.GetDirectories(dir))
            {
                var f = new FileInfo(Path.Combine(d, "controls.sii"));
                if (f.Exists) files.Add(f);
            }
        }
        return files.OrderByDescending(f => f.LastWriteTimeUtc).FirstOrDefault()?.FullName;
    }

    private static readonly Regex MixLine = new(@"mix\s+(\S+)\s+`([^`]*)`", RegexOptions.Compiled);

    /// <summary>Action name → keyboard combo, from a controls.sii text. Actions bound only to a wheel or pad are left out.</summary>
    public static Dictionary<string, string> ParseSii(string text)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match m in MixLine.Matches(text))
        {
            var combo = KeyFromScsExpression(m.Groups[2].Value);
            if (combo != null && !map.ContainsKey(m.Groups[1].Value)) map[m.Groups[1].Value] = combo;
        }
        return map;
    }

    private static readonly Regex KbToken = new(@"(!\s*)?keyboard\.([a-z0-9_]+)\?\d", RegexOptions.Compiled);

    /// <summary>First keyboard alternative of an input expression, e.g. "modifier(ctrl_only, keyboard.h?0) | joy.b3?0" → "Ctrl+H".</summary>
    public static string? KeyFromScsExpression(string expr)
    {
        foreach (var alt in SplitTopLevel(expr, '|'))
        {
            var keys = new List<string>();
            var mods = new List<string>();
            foreach (Match t in KbToken.Matches(alt))
            {
                if (t.Groups[1].Success) continue; // "!keyboard.x" means "not pressed"
                var name = ScsKeyName(t.Groups[2].Value);
                if (name == null) { keys.Clear(); break; }
                var mod = name switch { "Ctrl" or "RCtrl" => "Ctrl", "Shift" or "RShift" => "Shift", "Alt" or "RAlt" => "Alt", _ => null };
                if (mod != null) mods.Add(mod); else keys.Add(name);
            }
            // "!any_shift" means "Shift NOT held", so only count modifiers that are not negated.
            if (Regex.IsMatch(alt, @"(?<!!\s*)\b(?:ctrl_only|any_ctrl)\b")) mods.Add("Ctrl");
            if (Regex.IsMatch(alt, @"(?<!!\s*)\b(?:shift_only|any_shift)\b")) mods.Add("Shift");
            if (Regex.IsMatch(alt, @"(?<!!\s*)\b(?:alt_only|any_alt)\b")) mods.Add("Alt");
            if (keys.Count == 1)
                return string.Join("+", new[] { "Ctrl", "Shift", "Alt" }.Where(mods.Contains).Append(keys[0]));
            if (keys.Count == 0 && mods.Count == 1 && !alt.Contains("modifier(")) return mods[0];
        }
        return null;
    }

    private static IEnumerable<string> SplitTopLevel(string s, char sep)
    {
        int depth = 0, start = 0;
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] == '(') depth++;
            else if (s[i] == ')') depth--;
            else if (s[i] == sep && depth == 0) { yield return s[start..i]; start = i + 1; }
        }
        yield return s[start..];
    }

    public static string? ScsKeyName(string k)
    {
        if (k.Length == 1 && char.IsLetter(k[0])) return k.ToUpperInvariant();
        if (k.Length == 1 && char.IsDigit(k[0])) return k;
        if (Regex.IsMatch(k, @"^f([1-9]|1[0-2])$")) return k.ToUpperInvariant();
        if (Regex.IsMatch(k, @"^num[0-9]$")) return "Num" + k[3];
        return k switch
        {
            "lbracket" => "[", "rbracket" => "]", "semicolon" => ";", "apostrophe" or "quote" => "'", "grave" or "tilde" => "`",
            "minus" => "-", "equals" or "equal" => "=", "comma" => ",", "period" or "dot" => ".", "slash" => "/", "backslash" => "\\",
            "oem_102" or "less" => "OemLess",
            "space" => "Space", "enter" or "return" => "Enter", "tab" => "Tab", "esc" or "escape" => "Esc", "back" or "backspace" => "Backspace",
            "lshift" => "Shift", "rshift" => "RShift", "lctrl" => "Ctrl", "rctrl" => "RCtrl", "lalt" => "Alt", "ralt" => "RAlt",
            "uarrow" or "up" => "Up", "darrow" or "down" => "Down", "larrow" or "left" => "Left", "rarrow" or "right" => "Right",
            "home" => "Home", "end" => "End", "pgup" or "prior" => "PageUp", "pgdn" or "next" => "PageDown", "ins" or "insert" => "Insert", "del" or "delete" => "Delete",
            "numplus" or "add" => "NumPlus", "numminus" or "subtract" => "NumMinus", "nummul" or "multiply" or "numstar" => "NumMultiply",
            "numdiv" or "divide" or "numslash" => "NumDivide", "numenter" => "NumEnter",
            _ => null,
        };
    }

    private static ImportResult ImportScs(Profile p)
    {
        var file = FindControlsSii(p.Game);
        if (file == null)
            return new ImportResult(false, "", new(), new(), "Fant ikke controls.sii. Start spillet og lagre innstillingene én gang først.");
        var map = ParseSii(File.ReadAllText(file));
        return Apply(p, file, id => ScsMix.TryGetValue(id, out var names) ? names.Select(n => map.GetValueOrDefault(n)).FirstOrDefault(v => v != null) : null,
            id => ScsMix.ContainsKey(id));
    }

    // ---------------- Farming Simulator 25 ----------------

    private static ImportResult ImportFs25(Profile p)
    {
        var file = Path.Combine(Fs25UserDir, "inputBinding.xml");
        if (!File.Exists(file))
            return new ImportResult(false, "", new(), new(), "Fant ikke inputBinding.xml for Farming Simulator 25. Start spillet og lagre tastene én gang først.");
        var map = ParseFsBindings(XDocument.Load(file));
        return Apply(p, file, id => FsAction.TryGetValue(id, out var names) ? names.Select(n => map.GetValueOrDefault(n)).FirstOrDefault(v => v != null) : null,
            id => FsAction.ContainsKey(id));
    }

    public static Dictionary<string, string> ParseFsBindings(XDocument doc)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in doc.Descendants("actionBinding"))
        {
            var action = (string?)a.Attribute("action");
            if (action == null || map.ContainsKey(action)) continue;
            foreach (var b in a.Elements("binding"))
            {
                if (((string?)b.Attribute("device") ?? "") != "KB_MOUSE_DEFAULT") continue;
                var combo = FsCombo((string?)b.Attribute("input") ?? "");
                if (combo != null) { map[action] = combo; break; }
            }
        }
        return map;
    }

    public static string? FsCombo(string input)
    {
        var mods = new List<string>();
        string? key = null;
        foreach (var raw in input.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (!raw.StartsWith("KEY_", StringComparison.Ordinal)) return null; // mouse buttons etc.
            var name = FsKeyName(raw[4..]);
            if (name == null) return null;
            if (name is "Ctrl" or "Shift" or "Alt" or "RCtrl" or "RShift" or "RAlt") mods.Add(name.TrimStart('R'));
            else if (key == null) key = name; else return null;
        }
        if (key == null) return mods.Count == 1 ? mods[0] : null;
        return string.Join("+", new[] { "Ctrl", "Shift", "Alt" }.Where(mods.Contains).Append(key));
    }

    private static string? FsKeyName(string k)
    {
        if (k.Length == 1 && char.IsLetterOrDigit(k[0])) return k.ToUpperInvariant();
        if (Regex.IsMatch(k, @"^f([1-9]|1[0-2])$", RegexOptions.IgnoreCase)) return k.ToUpperInvariant();
        if (Regex.IsMatch(k, @"^KP_[0-9]$")) return "Num" + k[3];
        return k.ToLowerInvariant() switch
        {
            "space" => "Space", "return" or "enter" => "Enter", "tab" => "Tab", "escape" => "Esc", "backspace" => "Backspace",
            "lshift" => "Shift", "rshift" => "RShift", "lctrl" => "Ctrl", "rctrl" => "RCtrl", "lalt" => "Alt", "ralt" => "RAlt",
            "up" => "Up", "down" => "Down", "left" => "Left", "right" => "Right",
            "home" => "Home", "end" => "End", "pageup" => "PageUp", "pagedown" => "PageDown", "insert" => "Insert", "delete" => "Delete",
            "kp_plus" => "NumPlus", "kp_minus" => "NumMinus", "kp_multiply" => "NumMultiply", "kp_divide" => "NumDivide", "kp_enter" => "NumEnter",
            "minus" => "-", "equals" => "=", "comma" => ",", "period" => ".", "slash" => "/", "backslash" => "\\", "semicolon" => ";",
            "quote" or "apostrophe" => "'", "backquote" or "grave" => "`", "leftbracket" => "[", "rightbracket" => "]", "less" => "OemLess",
            _ => null,
        };
    }

    // ---------------- Shared ----------------

    private static ImportResult Apply(Profile p, string file, Func<string, string?> lookup, Func<string, bool> known)
    {
        var updated = new List<object>();
        var missing = new List<string>();
        foreach (var b in p.Buttons)
        {
            if (!known(b.Id)) continue;
            var combo = lookup(b.Id);
            if (combo == null) { missing.Add(b.Label); continue; }
            if (!KeySender.IsKnown(combo)) { missing.Add(b.Label); continue; }
            if (!string.Equals(b.Key, combo, StringComparison.OrdinalIgnoreCase))
            {
                updated.Add(new { label = b.Label, from = b.Key, to = combo });
                b.Key = combo;
            }
        }
        Log.Info($"Imported keys from {file}: {updated.Count} changed, {missing.Count} without a keyboard key");
        return new ImportResult(true, file, updated, missing, "");
    }
}
