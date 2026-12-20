using System.Runtime.InteropServices;

namespace ETS2Dashboard.Input;

/// <summary>
/// Listens for the next key pressed on the PC keyboard (Ctrl/Shift/Alt/Win included) and returns it as a combo such as "Ctrl+Shift+F9".
/// Used to map a tablet button to a key without typing it on the tablet, whose on-screen keyboard lacks many PC keys.
/// The key still reaches the game or window in front; nothing is blocked.
/// </summary>
public static class KeyCapture
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100, WM_KEYUP = 0x0101, WM_SYSKEYDOWN = 0x0104, WM_SYSKEYUP = 0x0105, WM_QUIT = 0x0012;
    private const uint LLKHF_EXTENDED = 0x01, LLKHF_INJECTED = 0x10;

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT { public uint vkCode; public uint scanCode; public uint flags; public uint time; public IntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)]
    private struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam; public IntPtr lParam; public uint time; public int x; public int y; }

    private delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetWindowsHookEx(int idHook, HookProc fn, IntPtr hMod, uint threadId);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr hhk);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] private static extern int GetMessage(out MSG msg, IntPtr hWnd, uint min, uint max);
    [DllImport("user32.dll")] private static extern bool PostThreadMessage(uint threadId, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandle(string? name);

    private static readonly SemaphoreSlim Busy = new(1, 1);
    private static readonly string[] ModOrder = { "Ctrl", "Shift", "Alt", "Win" };

    private static string? ModifierOf(string name) => name switch
    {
        "Ctrl" or "Control" or "LCtrl" or "RCtrl" => "Ctrl",
        "Shift" or "LShift" or "RShift" => "Shift",
        "Alt" or "LAlt" or "RAlt" or "AltGr" => "Alt",
        "Win" or "LWin" => "Win",
        _ => null,
    };

    /// <summary>Waits up to <paramref name="timeout"/> for a key. Returns null on timeout, or if another capture is running.</summary>
    public static async Task<string?> CaptureAsync(TimeSpan timeout)
    {
        if (!OperatingSystem.IsWindows()) return null;
        if (!await Busy.WaitAsync(0)) return null;
        try
        {
            var tcs = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
            var thread = new Thread(() => Run(tcs, timeout)) { IsBackground = true, Name = "KeyCapture" };
            thread.Start();
            return await tcs.Task;
        }
        finally { Busy.Release(); }
    }

    private static void Run(TaskCompletionSource<string?> tcs, TimeSpan timeout)
    {
        uint tid = GetCurrentThreadId();
        var held = new HashSet<string>();
        string? result = null;
        string? loneModifier = null;
        bool done = false;

        void Finish(string combo)
        {
            if (done) return;
            done = true;
            result = combo;
            PostThreadMessage(tid, WM_QUIT, IntPtr.Zero, IntPtr.Zero);
        }

        HookProc proc = (nCode, wParam, lParam) =>
        {
            try
            {
                if (nCode >= 0 && !done)
                {
                    var k = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
                    int msg = wParam.ToInt32();
                    bool down = msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN;
                    bool up = msg == WM_KEYUP || msg == WM_SYSKEYUP;
                    if ((k.flags & LLKHF_INJECTED) == 0)
                    {
                        var name = KeySender.NameFor((ushort)k.scanCode, (k.flags & LLKHF_EXTENDED) != 0, IsMediaVk(k.vkCode) ? k.vkCode : 0);
                        if (name != null)
                        {
                            var mod = ModifierOf(name);
                            if (mod != null)
                            {
                                if (down) { held.Add(mod); loneModifier = held.Count == 1 ? mod : null; }
                                else if (up)
                                {
                                    // A modifier pressed and released on its own is a key in itself (e.g. Shift).
                                    if (loneModifier == mod && held.Count == 1) Finish(mod);
                                    held.Remove(mod);
                                }
                            }
                            else if (down)
                            {
                                var parts = ModOrder.Where(held.Contains).Append(name);
                                Finish(string.Join("+", parts));
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { Log.Error("Key capture hook", ex); }
            return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
        };

        IntPtr hook = IntPtr.Zero;
        try
        {
            hook = SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle(null), 0);
            if (hook == IntPtr.Zero) { Log.Warn($"Key capture: hook failed ({Marshal.GetLastWin32Error()})"); tcs.TrySetResult(null); return; }
            using var timer = new Timer(_ => PostThreadMessage(tid, WM_QUIT, IntPtr.Zero, IntPtr.Zero), null, timeout, Timeout.InfiniteTimeSpan);
            while (GetMessage(out _, IntPtr.Zero, 0, 0) > 0) { }
        }
        catch (Exception ex) { Log.Error("Key capture", ex); }
        finally
        {
            if (hook != IntPtr.Zero) UnhookWindowsHookEx(hook);
            GC.KeepAlive(proc);
            tcs.TrySetResult(result);
        }
    }

    private static bool IsMediaVk(uint vk) => vk is >= 0xAD and <= 0xB3;
}
