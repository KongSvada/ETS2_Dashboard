using System.Runtime.InteropServices;

namespace ETS2Dashboard.Input;

/// <summary>
/// Presses keys in the game with SendInput. Uses hardware scan codes, which is what ETS2/ATS (DirectInput) listens to.
/// Keys go to the window in front – the game while playing.
/// </summary>
public static class KeySender
{
    private const uint INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const uint KEYEVENTF_SCANCODE = 0x0008;

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT { public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT { public int dx; public int dy; public uint mouseData; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT { public uint type; public InputUnion U; }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    /// <summary>scan code, extended flag, or virtual-key for keys that only work as VK (media/volume).</summary>
    private readonly record struct KeyDef(ushort Scan, bool Extended, ushort Vk = 0);

    private static readonly Dictionary<string, KeyDef> Keys = BuildTable();

    private static Dictionary<string, KeyDef> BuildTable()
    {
        var t = new Dictionary<string, KeyDef>(StringComparer.OrdinalIgnoreCase);
        void S(ushort sc, params string[] names) { foreach (var n in names) t[n] = new KeyDef(sc, false); }
        void E(ushort sc, params string[] names) { foreach (var n in names) t[n] = new KeyDef(sc, true); }
        void V(ushort vk, params string[] names) { foreach (var n in names) t[n] = new KeyDef(0, false, vk); }

        S(0x01, "Esc", "Escape"); S(0x0E, "Backspace", "Back"); S(0x0F, "Tab"); S(0x1C, "Enter", "Return"); S(0x39, "Space");
        string row1 = "QWERTYUIOP"; for (int i = 0; i < row1.Length; i++) S((ushort)(0x10 + i), row1[i].ToString());
        string row2 = "ASDFGHJKL"; for (int i = 0; i < row2.Length; i++) S((ushort)(0x1E + i), row2[i].ToString());
        string row3 = "ZXCVBNM"; for (int i = 0; i < row3.Length; i++) S((ushort)(0x2C + i), row3[i].ToString());
        for (int i = 1; i <= 9; i++) S((ushort)(0x01 + i), i.ToString(), "D" + i);
        S(0x0B, "0", "D0");
        S(0x0C, "-", "OemMinus"); S(0x0D, "=", "OemPlus"); S(0x1A, "[", "OemOpenBrackets"); S(0x1B, "]", "OemCloseBrackets");
        S(0x27, ";", "OemSemicolon"); S(0x28, "'", "OemQuotes"); S(0x29, "`", "Oemtilde"); S(0x2B, "\\", "OemBackslash", "OemPipe");
        S(0x33, ",", "OemComma"); S(0x34, ".", "OemPeriod"); S(0x35, "/", "OemQuestion"); S(0x56, "OemLess", "<");
        ushort[] f = { 0x3B, 0x3C, 0x3D, 0x3E, 0x3F, 0x40, 0x41, 0x42, 0x43, 0x44, 0x57, 0x58 };
        for (int i = 0; i < f.Length; i++) S(f[i], "F" + (i + 1));
        S(0x1D, "Ctrl", "Control", "LCtrl"); S(0x2A, "Shift", "LShift"); S(0x38, "Alt", "LAlt"); S(0x36, "RShift");
        E(0x1D, "RCtrl"); E(0x38, "RAlt", "AltGr"); E(0x5B, "Win", "LWin");
        E(0x48, "Up"); E(0x50, "Down"); E(0x4B, "Left"); E(0x4D, "Right");
        E(0x47, "Home"); E(0x4F, "End"); E(0x49, "PageUp"); E(0x51, "PageDown"); E(0x52, "Insert"); E(0x53, "Delete");
        E(0x37, "PrintScreen", "PrtSc");
        S(0x52, "Num0"); S(0x4F, "Num1"); S(0x50, "Num2"); S(0x51, "Num3"); S(0x4B, "Num4"); S(0x4C, "Num5");
        S(0x4D, "Num6"); S(0x47, "Num7"); S(0x48, "Num8"); S(0x49, "Num9"); S(0x37, "NumMultiply"); S(0x4A, "NumMinus"); S(0x4E, "NumPlus");
        E(0x1C, "NumEnter"); E(0x35, "NumDivide");
        V(0xB3, "MediaPlayPause"); V(0xB0, "MediaNext"); V(0xB1, "MediaPrev"); V(0xB2, "MediaStop");
        V(0xAF, "VolumeUp"); V(0xAE, "VolumeDown"); V(0xAD, "VolumeMute");
        return t;
    }

    public static bool IsKnown(string key) => Parse(key).Count > 0;

    private static readonly Dictionary<(ushort, bool), string> ByScan = Keys
        .Where(kv => kv.Value.Vk == 0).GroupBy(kv => (kv.Value.Scan, kv.Value.Extended)).ToDictionary(g => g.Key, g => g.First().Key);
    private static readonly Dictionary<ushort, string> ByVk = Keys
        .Where(kv => kv.Value.Vk != 0).GroupBy(kv => kv.Value.Vk).ToDictionary(g => g.Key, g => g.First().Key);

    /// <summary>Our name for a physical key (scan code + extended flag), or for a media key by virtual-key code. Null if unknown.</summary>
    public static string? NameFor(ushort scan, bool extended, uint vk = 0)
    {
        if (vk != 0 && ByVk.TryGetValue((ushort)vk, out var m)) return m;
        if (scan != 0 && ByScan.TryGetValue((scan, extended), out var n)) return n;
        if (scan != 0 && extended && ByScan.TryGetValue((scan, false), out var n2)) return n2;
        return null;
    }

    private static List<KeyDef> Parse(string combo)
    {
        var list = new List<KeyDef>();
        if (string.IsNullOrWhiteSpace(combo)) return list;
        // "+" alone is a key name only if it's the whole string.
        var parts = combo == "+" ? new[] { "OemPlus" } : combo.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        foreach (var p in parts)
            if (Keys.TryGetValue(p, out var k)) list.Add(k);
            else Log.Warn($"Unknown key '{p}' in '{combo}'");
        return list;
    }

    private static INPUT Make(KeyDef k, bool up)
    {
        var i = new INPUT { type = INPUT_KEYBOARD };
        if (k.Vk != 0)
        {
            i.U.ki = new KEYBDINPUT { wVk = k.Vk, dwFlags = up ? KEYEVENTF_KEYUP : 0 };
        }
        else
        {
            uint flags = KEYEVENTF_SCANCODE | (k.Extended ? KEYEVENTF_EXTENDEDKEY : 0) | (up ? KEYEVENTF_KEYUP : 0);
            i.U.ki = new KEYBDINPUT { wScan = k.Scan, dwFlags = flags };
        }
        return i;
    }

    private static void Send(IEnumerable<INPUT> inputs)
    {
        if (!OperatingSystem.IsWindows()) return;
        var arr = inputs.ToArray();
        if (arr.Length == 0) return;
        var sent = SendInput((uint)arr.Length, arr, Marshal.SizeOf<INPUT>());
        if (sent != arr.Length) Log.Warn($"SendInput sent {sent}/{arr.Length} (error {Marshal.GetLastWin32Error()})");
    }

    /// <summary>Holds the keys down (modifiers first).</summary>
    public static void Down(string combo) => Send(Parse(combo).Select(k => Make(k, false)));

    /// <summary>Releases the keys (reverse order).</summary>
    public static void Up(string combo) => Send(Parse(combo).AsEnumerable().Reverse().Select(k => Make(k, true)));

    /// <summary>Short press: down, ~60 ms, up. Games miss presses that are too short.</summary>
    public static async Task TapAsync(string combo, int holdMs = 60)
    {
        Down(combo);
        await Task.Delay(holdMs);
        Up(combo);
    }
}
