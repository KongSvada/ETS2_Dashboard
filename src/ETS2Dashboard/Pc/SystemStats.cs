using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

namespace ETS2Dashboard.Pc;

/// <summary>Live PC status for the PC page: disk, CPU, RAM, Nvidia GPU, ping and network speed.</summary>
public sealed class SystemStats : IDisposable
{
    public sealed class Snapshot
    {
        public string DiskName { get; set; } = "C:";
        public double DiskFreeGb { get; set; }
        public double DiskTotalGb { get; set; }
        public int CpuPercent { get; set; }
        public double RamUsedGb { get; set; }
        public double RamTotalGb { get; set; }
        public bool GpuAvailable { get; set; }
        public string GpuName { get; set; } = "";
        public int GpuPercent { get; set; }
        public int GpuTemp { get; set; }
        public double GpuMemUsedGb { get; set; }
        public double GpuMemTotalGb { get; set; }
        public string PingTarget { get; set; } = "";
        public int PingMs { get; set; } = -1;
        public double NetDownMbit { get; set; }
        public double NetUpMbit { get; set; }
        public int VolumePercent { get; set; }
        public bool Muted { get; set; }
        public bool MicMuted { get; set; }
        public string OutputDevice { get; set; } = "";
        public string Clock { get; set; } = "";
        public MediaInfo.NowPlaying Media { get; set; } = new();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FILETIME { public uint Low; public uint High; public ulong Value => ((ulong)High << 32) | Low; }
    [DllImport("kernel32.dll")] private static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength; public uint dwMemoryLoad; public ulong ullTotalPhys; public ulong ullAvailPhys;
        public ulong ullTotalPageFile; public ulong ullAvailPageFile; public ulong ullTotalVirtual; public ulong ullAvailVirtual; public ulong ullAvailExtendedVirtual;
    }
    [DllImport("kernel32.dll")] private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX m);

    private ulong _pIdle, _pKernel, _pUser;
    private long _pRx, _pTx; private DateTime _pNet = DateTime.MinValue;
    private readonly Func<string> _pingTarget;
    private int _lastPing = -1;
    private Timer? _pingTimer;
    public Snapshot Latest { get; private set; } = new();

    public SystemStats(Func<string> pingTarget) { _pingTarget = pingTarget; }

    public void Start()
    {
        Nvml.TryInit();
        _pingTimer = new Timer(async _ =>
        {
            try
            {
                using var p = new Ping();
                var r = await p.SendPingAsync(_pingTarget(), 1500);
                _lastPing = r.Status == IPStatus.Success ? (int)r.RoundtripTime : -1;
            }
            catch { _lastPing = -1; }
        }, null, 0, 2000);
    }

    public Snapshot Sample()
    {
        var s = new Snapshot { PingTarget = _pingTarget(), PingMs = _lastPing, Clock = DateTime.Now.ToString("HH:mm") };
        if (!OperatingSystem.IsWindows()) { Latest = s; return s; }
        try
        {
            var sys = Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\";
            var d = new DriveInfo(sys);
            s.DiskName = sys.TrimEnd('\\'); s.DiskFreeGb = d.AvailableFreeSpace / 1e9; s.DiskTotalGb = d.TotalSize / 1e9;
        }
        catch { }
        try
        {
            if (GetSystemTimes(out var idle, out var kernel, out var user))
            {
                ulong di = idle.Value - _pIdle, dk = kernel.Value - _pKernel, du = user.Value - _pUser;
                if (_pKernel != 0 && dk + du > 0) s.CpuPercent = (int)Math.Round(100.0 * (dk + du - di) / (dk + du));
                _pIdle = idle.Value; _pKernel = kernel.Value; _pUser = user.Value;
            }
        }
        catch { }
        try
        {
            var m = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
            if (GlobalMemoryStatusEx(ref m)) { s.RamTotalGb = m.ullTotalPhys / 1073741824.0; s.RamUsedGb = (m.ullTotalPhys - m.ullAvailPhys) / 1073741824.0; }
        }
        catch { }
        var g = Nvml.Read();
        if (g != null) { s.GpuAvailable = true; s.GpuName = g.Name; s.GpuPercent = g.Utilization; s.GpuTemp = g.Temperature; s.GpuMemUsedGb = g.MemUsed / 1073741824.0; s.GpuMemTotalGb = g.MemTotal / 1073741824.0; }
        try
        {
            long rx = 0, tx = 0;
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                var st = ni.GetIPv4Statistics(); rx += st.BytesReceived; tx += st.BytesSent;
            }
            var now = DateTime.UtcNow;
            if (_pNet != DateTime.MinValue)
            {
                var sec = (now - _pNet).TotalSeconds;
                if (sec > 0) { s.NetDownMbit = (rx - _pRx) * 8 / 1e6 / sec; s.NetUpMbit = (tx - _pTx) * 8 / 1e6 / sec; }
            }
            _pRx = rx; _pTx = tx; _pNet = now;
        }
        catch { }
        s.VolumePercent = (int)Math.Round(Audio.GetVolume() * 100);
        s.Muted = Audio.IsMuted(false);
        s.MicMuted = Audio.IsMuted(true);
        s.OutputDevice = Audio.DefaultOutputName();
        s.Media = MediaInfo.Read();
        Latest = s;
        return s;
    }

    public void Dispose() => _pingTimer?.Dispose();
}

/// <summary>Nvidia GPU via nvml.dll, which comes with the Nvidia driver (works for GTX/RTX).</summary>
public static class Nvml
{
    [DllImport("nvml.dll", EntryPoint = "nvmlInit_v2")] private static extern int Init();
    [DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetHandleByIndex_v2")] private static extern int GetHandle(uint index, out IntPtr device);
    [DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetName")] private static extern int GetName(IntPtr device, byte[] name, uint length);
    [DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetUtilizationRates")] private static extern int GetUtilization(IntPtr device, out Utilization u);
    [DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetTemperature")] private static extern int GetTemperature(IntPtr device, int sensor, out uint temp);
    [DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetMemoryInfo")] private static extern int GetMemory(IntPtr device, out Memory m);
    [StructLayout(LayoutKind.Sequential)] private struct Utilization { public uint Gpu; public uint Memory; }
    [StructLayout(LayoutKind.Sequential)] private struct Memory { public ulong Total; public ulong Free; public ulong Used; }

    public sealed record Reading(string Name, int Utilization, int Temperature, ulong MemUsed, ulong MemTotal);

    private static bool _ok;
    private static IntPtr _dev;
    private static string _name = "";

    public static void TryInit()
    {
        if (!OperatingSystem.IsWindows()) return;
        try
        {
            NativeLibrary.TryLoad(Path.Combine(Environment.SystemDirectory, "nvml.dll"), out _);
            if (Init() != 0 || GetHandle(0, out _dev) != 0) return;
            var buf = new byte[96];
            if (GetName(_dev, buf, (uint)buf.Length) == 0) _name = System.Text.Encoding.ASCII.GetString(buf).TrimEnd('\0');
            _ok = true;
            Log.Info($"GPU found: {_name}");
        }
        catch (Exception ex) { Log.Info($"No Nvidia GPU/NVML: {ex.GetType().Name}"); }
    }

    public static Reading? Read()
    {
        if (!_ok) return null;
        try
        {
            GetUtilization(_dev, out var u);
            GetTemperature(_dev, 0, out var t);
            GetMemory(_dev, out var m);
            return new Reading(_name, (int)u.Gpu, (int)t, m.Used, m.Total);
        }
        catch { return null; }
    }
}
