using System.Net;
using System.Net.Sockets;
using System.Text;
namespace MC2RobotIntegration31.Services;
public sealed class UdpService
{
    private UdpClient? _server;
    private CancellationTokenSource? _cts;
    public bool IsRunning { get; private set; }
    public event Action<string>? Log;
    public event Action<string>? StatusChanged;
    public Func<string, string>? CommandHandler { get; set; }

    public void Start(string ip, int port)
    {
        if (IsRunning) { Log?.Invoke("[INFO] UDP already running"); return; }
        _cts = new CancellationTokenSource();
        IsRunning = true;
        StatusChanged?.Invoke("🟡 Starting UDP...");
        Task.Run(() => Run(ip, port, _cts.Token));
    }

    public void Stop()
    {
        IsRunning = false;
        try { _cts?.Cancel(); _server?.Close(); } catch { }
        StatusChanged?.Invoke("🔴 UDP STOPPED");
    }

    private async Task Run(string ip, int port, CancellationToken token)
    {
        try
        {
            _server = new UdpClient(new IPEndPoint(IPAddress.Parse(ip), port));
            StatusChanged?.Invoke($"🟢 UDP RUNNING on {ip}:{port}");
            Log?.Invoke($"[START] UDP listening on {ip}:{port}");
            while (!token.IsCancellationRequested)
            {
                var recv = _server.ReceiveAsync();
                var done = await Task.WhenAny(recv, Task.Delay(500, token));
                if (done != recv) continue;
                var r = recv.Result;
                var msg = Encoding.UTF8.GetString(r.Buffer).Trim();
                Log?.Invoke($"[RX] {r.RemoteEndPoint.Address}:{r.RemoteEndPoint.Port} -> {msg}");
                var reply = CommandHandler?.Invoke(msg) ?? "ERR Unknown command";
                if (!string.IsNullOrWhiteSpace(reply))
                {
                    var data = Encoding.UTF8.GetBytes(reply);
                    await _server.SendAsync(data, data.Length, r.RemoteEndPoint);
                    Log?.Invoke($"[TX] {r.RemoteEndPoint.Address}:{r.RemoteEndPoint.Port} <- {reply}");
                }
            }
        }
        catch (Exception ex)
        {
            Log?.Invoke($"[ERROR] UDP server failed: {ex.Message}");
        }
        finally
        {
            try { _server?.Close(); } catch { }
            _server = null;
            IsRunning = false;
            StatusChanged?.Invoke("🔴 UDP STOPPED");
        }
    }

    public async Task SendManualAsync(string ip, int port, string message, Action<string> log)
    {
        using var client = new UdpClient();
        client.Client.ReceiveTimeout = 1000;
        var data = Encoding.UTF8.GetBytes(message);
        await client.SendAsync(data, data.Length, ip, port);
        log($"[MANUAL TX] {ip}:{port} <- {message}");
        try
        {
            var r = await client.ReceiveAsync();
            log($"[MANUAL RX] {r.RemoteEndPoint.Address}:{r.RemoteEndPoint.Port} -> {Encoding.UTF8.GetString(r.Buffer)}");
        }
        catch
        {
            log("[MANUAL RX] No reply");
        }
    }
}
