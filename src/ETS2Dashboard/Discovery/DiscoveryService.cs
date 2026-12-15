using System.Net;
using System.Net.Sockets;
using System.Text;

namespace ETS2Dashboard.Discovery;

/// <summary>Answers "where are you?" broadcasts from the tablet app, so it finds the PC even if its IP address changed.</summary>
public sealed class DiscoveryService : IDisposable
{
    private UdpClient? _udp;
    private readonly int _httpPort;
    public DiscoveryService(int httpPort) { _httpPort = httpPort; }

    public void Start()
    {
        try
        {
            _udp = new UdpClient(new IPEndPoint(IPAddress.Any, AppInfo.DiscoveryPort)) { EnableBroadcast = true };
            _ = Task.Run(async () =>
            {
                while (_udp != null)
                {
                    try
                    {
                        var r = await _udp.ReceiveAsync();
                        if (Encoding.ASCII.GetString(r.Buffer).StartsWith("ETS2DASH?"))
                        {
                            var reply = Encoding.UTF8.GetBytes($"ETS2DASH!{_httpPort}!{Environment.MachineName}");
                            await _udp.SendAsync(reply, reply.Length, r.RemoteEndPoint);
                        }
                    }
                    catch (ObjectDisposedException) { break; }
                    catch { await Task.Delay(500); }
                }
            });
        }
        catch (Exception ex) { Log.Warn($"Discovery not available: {ex.Message}"); }
    }

    public void Dispose() { var u = _udp; _udp = null; u?.Dispose(); }
}
