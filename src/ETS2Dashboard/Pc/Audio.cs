using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ETS2Dashboard.Pc;

/// <summary>Windows Core Audio: master volume, mute, microphone mute, per-app mute and switching output device.</summary>
public static class Audio
{
    #region COM interop
    private enum EDataFlow { eRender = 0, eCapture = 1, eAll = 2 }
    private enum ERole { eConsole = 0, eMultimedia = 1, eCommunications = 2 }
    private const int DEVICE_STATE_ACTIVE = 1;
    private const int CLSCTX_ALL = 23;

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] private class MMDeviceEnumeratorCom { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(EDataFlow dataFlow, int stateMask, out IMMDeviceCollection devices);
        [PreserveSig] int GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice endpoint);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
        [PreserveSig] int RegisterEndpointNotificationCallback(IntPtr client);
        [PreserveSig] int UnregisterEndpointNotificationCallback(IntPtr client);
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceCollection
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int Item(int index, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        [PreserveSig] int OpenPropertyStore(int access, out IPropertyStore properties);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetState(out int state);
    }

    [StructLayout(LayoutKind.Sequential)] private struct PROPERTYKEY { public Guid fmtid; public int pid; }
    [StructLayout(LayoutKind.Explicit)] private struct PROPVARIANT { [FieldOffset(0)] public ushort vt; [FieldOffset(8)] public IntPtr pointerValue; }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetAt(int index, out PROPERTYKEY key);
        [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT value);
        [PreserveSig] int SetValue(ref PROPERTYKEY key, ref PROPVARIANT value);
        [PreserveSig] int Commit();
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int UnregisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int GetChannelCount(out int count);
        [PreserveSig] int SetMasterVolumeLevel(float levelDb, ref Guid ctx);
        [PreserveSig] int SetMasterVolumeLevelScalar(float level, ref Guid ctx);
        [PreserveSig] int GetMasterVolumeLevel(out float levelDb);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
        [PreserveSig] int SetChannelVolumeLevel(int channel, float levelDb, ref Guid ctx);
        [PreserveSig] int SetChannelVolumeLevelScalar(int channel, float level, ref Guid ctx);
        [PreserveSig] int GetChannelVolumeLevel(int channel, out float levelDb);
        [PreserveSig] int GetChannelVolumeLevelScalar(int channel, out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid ctx);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
        [PreserveSig] int GetVolumeStepInfo(out int step, out int stepCount);
        [PreserveSig] int VolumeStepUp(ref Guid ctx);
        [PreserveSig] int VolumeStepDown(ref Guid ctx);
        [PreserveSig] int QueryHardwareSupport(out int mask);
        [PreserveSig] int GetVolumeRange(out float min, out float max, out float inc);
    }

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionManager2
    {
        [PreserveSig] int GetAudioSessionControl(IntPtr sessionGuid, int flags, out IntPtr control);
        [PreserveSig] int GetSimpleAudioVolume(IntPtr sessionGuid, int flags, out IntPtr volume);
        [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator sessions);
        [PreserveSig] int RegisterSessionNotification(IntPtr n);
        [PreserveSig] int UnregisterSessionNotification(IntPtr n);
        [PreserveSig] int RegisterDuckNotification([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr n);
        [PreserveSig] int UnregisterDuckNotification(IntPtr n);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionEnumerator
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetSession(int index, out IAudioSessionControl2 session);
    }

    [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionControl2
    {
        [PreserveSig] int GetState(out int state);
        [PreserveSig] int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string name);
        [PreserveSig] int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string name, ref Guid ctx);
        [PreserveSig] int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string path);
        [PreserveSig] int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string path, ref Guid ctx);
        [PreserveSig] int GetGroupingParam(out Guid param);
        [PreserveSig] int SetGroupingParam(ref Guid param, ref Guid ctx);
        [PreserveSig] int RegisterAudioSessionNotification(IntPtr n);
        [PreserveSig] int UnregisterAudioSessionNotification(IntPtr n);
        [PreserveSig] int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetProcessId(out uint pid);
        [PreserveSig] int IsSystemSoundsSession();
        [PreserveSig] int SetDuckingPreference([MarshalAs(UnmanagedType.Bool)] bool optOut);
    }

    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISimpleAudioVolume
    {
        [PreserveSig] int SetMasterVolume(float level, ref Guid ctx);
        [PreserveSig] int GetMasterVolume(out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid ctx);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }

    // Undocumented but stable since Windows 7: sets the default playback device.
    [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")] private class PolicyConfigClient { }

    [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPolicyConfig
    {
        [PreserveSig] int GetMixFormat(IntPtr a, IntPtr b);
        [PreserveSig] int GetDeviceFormat(IntPtr a, int b, IntPtr c);
        [PreserveSig] int ResetDeviceFormat(IntPtr a);
        [PreserveSig] int SetDeviceFormat(IntPtr a, IntPtr b, IntPtr c);
        [PreserveSig] int GetProcessingPeriod(IntPtr a, int b, IntPtr c, IntPtr d);
        [PreserveSig] int SetProcessingPeriod(IntPtr a, IntPtr b);
        [PreserveSig] int GetShareMode(IntPtr a, IntPtr b);
        [PreserveSig] int SetShareMode(IntPtr a, IntPtr b);
        [PreserveSig] int GetPropertyValue(IntPtr a, int b, IntPtr c, IntPtr d);
        [PreserveSig] int SetPropertyValue(IntPtr a, int b, IntPtr c, IntPtr d);
        [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string deviceId, ERole role);
        [PreserveSig] int SetEndpointVisibility([MarshalAs(UnmanagedType.LPWStr)] string deviceId, int visible);
    }

    [DllImport("ole32.dll")] private static extern int PropVariantClear(ref PROPVARIANT pvar);
    #endregion

    private static Guid _ctx = Guid.Empty;
    private static readonly object Gate = new();

    private static IMMDeviceEnumerator Enumerator() => (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();

    private static T? Activate<T>(IMMDevice dev) where T : class
    {
        var iid = typeof(T).GUID;
        return dev.Activate(ref iid, CLSCTX_ALL, IntPtr.Zero, out var o) == 0 ? o as T : null;
    }

    private static IAudioEndpointVolume? DefaultVolume(EDataFlow flow)
    {
        var en = Enumerator();
        if (en.GetDefaultAudioEndpoint(flow, ERole.eMultimedia, out var dev) != 0 || dev == null) return null;
        return Activate<IAudioEndpointVolume>(dev);
    }

    public static float GetVolume()
    {
        if (!OperatingSystem.IsWindows()) return 0;
        lock (Gate) try { var v = DefaultVolume(EDataFlow.eRender); if (v == null) return 0; v.GetMasterVolumeLevelScalar(out var l); return l; } catch { return 0; }
    }

    public static void StepVolume(float delta)
    {
        if (!OperatingSystem.IsWindows()) return;
        lock (Gate) try
        {
            var v = DefaultVolume(EDataFlow.eRender); if (v == null) return;
            v.GetMasterVolumeLevelScalar(out var l);
            v.SetMasterVolumeLevelScalar(Math.Clamp(l + delta, 0f, 1f), ref _ctx);
            if (delta > 0) v.SetMute(false, ref _ctx);
        }
        catch (Exception ex) { Log.Error("Volume change failed", ex); }
    }

    public static bool ToggleMute(bool microphone)
    {
        if (!OperatingSystem.IsWindows()) return false;
        lock (Gate) try
        {
            var v = DefaultVolume(microphone ? EDataFlow.eCapture : EDataFlow.eRender); if (v == null) return false;
            v.GetMute(out var m);
            v.SetMute(!m, ref _ctx);
            return !m;
        }
        catch (Exception ex) { Log.Error("Mute failed", ex); return false; }
    }

    public static bool IsMuted(bool microphone)
    {
        if (!OperatingSystem.IsWindows()) return false;
        lock (Gate) try { var v = DefaultVolume(microphone ? EDataFlow.eCapture : EDataFlow.eRender); if (v == null) return false; v.GetMute(out var m); return m; } catch { return false; }
    }

    private static string FriendlyName(IMMDevice dev)
    {
        try
        {
            if (dev.OpenPropertyStore(0, out var store) != 0) return "";
            var key = new PROPERTYKEY { fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), pid = 14 };
            if (store.GetValue(ref key, out var pv) != 0) return "";
            var name = pv.vt == 31 ? Marshal.PtrToStringUni(pv.pointerValue) ?? "" : "";
            PropVariantClear(ref pv);
            return name;
        }
        catch { return ""; }
    }

    public static string DefaultOutputName()
    {
        if (!OperatingSystem.IsWindows()) return "";
        lock (Gate) try
        {
            var en = Enumerator();
            return en.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eMultimedia, out var dev) == 0 ? FriendlyName(dev) : "";
        }
        catch { return ""; }
    }

    public sealed record OutputDevice(string Id, string Name, bool IsDefault, bool IsVirtual);

    // Virtual playback devices from voice changers, mixers and streaming tools. Sound sent there is not heard
    // unless another program passes it on, so "Bytt lydkilde" skips them unless they are chosen in the control panel.
    private static readonly string[] VirtualMarks =
        { "voicemod", "virtual", "vb-audio", "voicemeeter", "cable input", "steam streaming", "nvidia broadcast", "sonar", "wave link", "elgato" };

    public static bool LooksVirtual(string name) => VirtualMarks.Any(m => name.Contains(m, StringComparison.OrdinalIgnoreCase));

    /// <summary>All active playback devices, in Windows' order.</summary>
    public static List<OutputDevice> ListOutputs()
    {
        var list = new List<OutputDevice>();
        if (!OperatingSystem.IsWindows()) return list;
        lock (Gate) try
        {
            var en = Enumerator();
            string curId = "";
            if (en.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eMultimedia, out var cur) == 0 && cur != null) cur.GetId(out curId);
            en.EnumAudioEndpoints(EDataFlow.eRender, DEVICE_STATE_ACTIVE, out var col);
            col.GetCount(out var n);
            for (int i = 0; i < n; i++)
            {
                if (col.Item(i, out var d) != 0 || d == null) continue;
                d.GetId(out var id);
                var name = FriendlyName(d);
                list.Add(new OutputDevice(id, name, id == curId, LooksVirtual(name)));
            }
        }
        catch (Exception ex) { Log.Error("Listing audio devices failed", ex); }
        return list;
    }

    /// <summary>
    /// Switches the default playback device to the next one (e.g. headphones ↔ speakers). Only the devices chosen in the
    /// control panel take part; with none chosen, every active device that is not virtual. Returns the new name.
    /// </summary>
    public static string NextOutputDevice(IReadOnlyCollection<string> chosen)
    {
        if (!OperatingSystem.IsWindows()) return "";
        var all = ListOutputs();
        var ring = chosen.Count > 0 ? all.Where(d => chosen.Contains(d.Id)).ToList() : all.Where(d => !d.IsVirtual).ToList();
        Log.Info("Lydutganger: " + string.Join(" | ", all.Select(d => $"{d.Name}{(d.IsDefault ? " [standard]" : "")}{(d.IsVirtual ? " [virtuell]" : "")}{(ring.Contains(d) ? " [med]" : "")}")));
        if (ring.Count == 0) return AppText.L("Ingen lydutganger å bytte mellom", "No audio outputs to switch between");
        var idx = ring.FindIndex(d => d.IsDefault);
        if (ring.Count == 1 && idx == 0) return ring[0].Name;
        var next = ring[(idx + 1) % ring.Count];   // idx −1 (default not in the ring) gives the first one
        lock (Gate) try
        {
            var policy = (IPolicyConfig)new PolicyConfigClient();
            policy.SetDefaultEndpoint(next.Id, ERole.eConsole);
            policy.SetDefaultEndpoint(next.Id, ERole.eMultimedia);
            policy.SetDefaultEndpoint(next.Id, ERole.eCommunications);
            Log.Info("Lydutgang byttet til " + next.Name);
            return next.Name;
        }
        catch (Exception ex) { Log.Error("Switching audio device failed", ex); return ""; }
    }

    /// <summary>Mutes/unmutes every audio session that belongs to the given process (e.g. "eurotrucks2.exe").</summary>
    public static bool ToggleAppMute(string exeName)
    {
        if (!OperatingSystem.IsWindows()) return false;
        var target = Path.GetFileNameWithoutExtension(exeName);
        lock (Gate) try
        {
            var en = Enumerator();
            if (en.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eMultimedia, out var dev) != 0) return false;
            var mgr = Activate<IAudioSessionManager2>(dev); if (mgr == null) return false;
            mgr.GetSessionEnumerator(out var sessions);
            sessions.GetCount(out var count);
            bool? newState = null;
            for (int i = 0; i < count; i++)
            {
                sessions.GetSession(i, out var s);
                s.GetProcessId(out var pid);
                string name;
                try { name = Process.GetProcessById((int)pid).ProcessName; } catch { continue; }
                if (!name.Equals(target, StringComparison.OrdinalIgnoreCase)) continue;
                if (s is ISimpleAudioVolume vol)
                {
                    vol.GetMute(out var m);
                    newState ??= !m;
                    vol.SetMute(newState.Value, ref _ctx);
                }
            }
            return newState ?? false;
        }
        catch (Exception ex) { Log.Error("App mute failed", ex); return false; }
    }
}
