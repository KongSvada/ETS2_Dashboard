using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using ETS2Dashboard.Settings;

namespace ETS2Dashboard.Hub;

/// <summary>One connected tablet.</summary>
public sealed class Client
{
    public required WebSocket Socket { get; init; }
    public required PairedDevice Device { get; init; }
    public string Page { get; set; } = "";
    /// <summary>Unlocked with PIN until this time (UTC).</summary>
    public DateTime AdminUntil { get; set; }
    public bool IsAdmin => DateTime.UtcNow < AdminUntil;
    private readonly SemaphoreSlim _send = new(1, 1);

    public async Task SendAsync(string json)
    {
        if (Socket.State != WebSocketState.Open) return;
        if (!await _send.WaitAsync(0)) return; // drop frame if the tablet is slow; next frame comes soon
        try
        {
            using var cts = new CancellationTokenSource(2000);
            await Socket.SendAsync(Encoding.UTF8.GetBytes(json), WebSocketMessageType.Text, true, cts.Token);
        }
        catch { }
        finally { _send.Release(); }
    }

    /// <summary>Like SendAsync but waits for its turn (for messages that must arrive: state, toasts).</summary>
    public async Task SendReliableAsync(string json)
    {
        if (Socket.State != WebSocketState.Open) return;
        await _send.WaitAsync();
        try
        {
            using var cts = new CancellationTokenSource(5000);
            await Socket.SendAsync(Encoding.UTF8.GetBytes(json), WebSocketMessageType.Text, true, cts.Token);
        }
        catch { }
        finally { _send.Release(); }
    }
}

/// <summary>All connected tablets. Broadcasts telemetry and routes incoming messages.</summary>
public sealed class ClientHub
{
    private readonly ConcurrentDictionary<Client, byte> _clients = new();
    public IReadOnlyCollection<Client> Clients => _clients.Keys.ToList();
    public event Func<Client, JsonElement, Task>? Message;
    public event Action<Client>? Connected;

    public void Broadcast(string type, object payload, bool reliable = false)
    {
        var json = Json.Serialize(new { t = type, d = payload });
        foreach (var c in _clients.Keys) _ = reliable ? c.SendReliableAsync(json) : c.SendAsync(json);
    }

    public Task SendAsync(Client c, string type, object payload) => c.SendReliableAsync(Json.Serialize(new { t = type, d = payload }));

    public async Task RunAsync(WebSocket socket, PairedDevice device, CancellationToken ct)
    {
        var client = new Client { Socket = socket, Device = device };
        _clients[client] = 0;
        Log.Info($"Tablet connected: {device.Name} ({device.Id})");
        try { Connected?.Invoke(client); } catch (Exception ex) { Log.Error("Connect handler failed", ex); }
        var buf = new byte[64 * 1024];
        try
        {
            while (socket.State == WebSocketState.Open && !ct.IsCancellationRequested)
            {
                using var ms = new MemoryStream();
                WebSocketReceiveResult r;
                do
                {
                    r = await socket.ReceiveAsync(buf, ct);
                    if (r.MessageType == WebSocketMessageType.Close) return;
                    ms.Write(buf, 0, r.Count);
                } while (!r.EndOfMessage && ms.Length < 1_000_000);
                try
                {
                    using var doc = JsonDocument.Parse(ms.ToArray());
                    if (Message != null) await Message(client, doc.RootElement.Clone());
                }
                catch (Exception ex) { Log.Error("Bad message from tablet", ex); }
            }
        }
        catch (OperationCanceledException) { }
        catch (WebSocketException) { }
        finally
        {
            _clients.TryRemove(client, out _);
            Log.Info($"Tablet disconnected: {device.Name}");
            try { if (socket.State == WebSocketState.Open) await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None); } catch { }
        }
    }
}
