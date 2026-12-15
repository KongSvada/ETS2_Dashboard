using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using ETS2Dashboard.Settings;

namespace ETS2Dashboard.Pairing;

/// <summary>QR pairing: a short one-time code is shown on the PC; the tablet trades it for a long secret token.</summary>
public sealed class PairingService
{
    private readonly SettingsStore _settings;
    private string _code = "";
    private DateTime _codeExpires = DateTime.MinValue;

    public PairingService(SettingsStore settings) { _settings = settings; }

    public (string code, DateTime expires) CurrentCode()
    {
        if (DateTime.UtcNow > _codeExpires) NewCode();
        return (_code, _codeExpires);
    }

    public string NewCode()
    {
        _code = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
        _codeExpires = DateTime.UtcNow.AddMinutes(15);
        return _code;
    }

    public PairedDevice? Pair(string code, string name, string model)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Trim() != _code || DateTime.UtcNow > _codeExpires) return null;
        var device = new PairedDevice
        {
            Name = UniqueName(string.IsNullOrWhiteSpace(name) ? "Nettbrett" : name.Trim()),
            Model = model ?? "",
            Token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).Replace('+', '-').Replace('/', '_').TrimEnd('='),
            StartPage = _settings.Current.Devices.Count == 0 ? "instrumenter" : "media",
        };
        _settings.Update(s => s.Devices.Add(device));
        NewCode(); // one code = one tablet
        Log.Info($"Paired new tablet '{device.Name}' ({device.Id})");
        return device;
    }

    private string UniqueName(string name)
    {
        var existing = _settings.Current.Devices.Select(d => d.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!existing.Contains(name)) return name;
        for (int i = 2; ; i++) if (!existing.Contains($"{name} {i}")) return $"{name} {i}";
    }

    public PairedDevice? Authenticate(string? token)
    {
        if (string.IsNullOrEmpty(token)) return null;
        var d = _settings.Current.Devices.FirstOrDefault(x => CryptographicOperations.FixedTimeEquals(
            System.Text.Encoding.UTF8.GetBytes(x.Token), System.Text.Encoding.UTF8.GetBytes(token)));
        return d;
    }

    /// <summary>The PC's address on the home network (first private IPv4 on an active, non-virtual adapter).</summary>
    public static string LanAddress()
    {
        try
        {
            var candidates = new List<(int score, string ip)>();
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                var desc = (ni.Description + ni.Name).ToLowerInvariant();
                var virt = desc.Contains("virtual") || desc.Contains("vmware") || desc.Contains("hyper-v") || desc.Contains("vbox") || desc.Contains("tap") || desc.Contains("wsl") || desc.Contains("tailscale") || desc.Contains("zerotier");
                var props = ni.GetIPProperties();
                var hasGateway = props.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any));
                foreach (var ua in props.UnicastAddresses)
                {
                    if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                    var b = ua.Address.GetAddressBytes();
                    var priv = b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168);
                    if (!priv) continue;
                    candidates.Add(((hasGateway ? 2 : 0) + (virt ? -3 : 0) + (ni.NetworkInterfaceType == NetworkInterfaceType.Ethernet ? 1 : 0), ua.Address.ToString()));
                }
            }
            return candidates.OrderByDescending(c => c.score).Select(c => c.ip).FirstOrDefault() ?? "127.0.0.1";
        }
        catch { return "127.0.0.1"; }
    }
}
