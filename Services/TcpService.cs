using System.Net;
using System.Net.Sockets;
using System.Text;
namespace MC2RobotIntegration31.Services;
public sealed class TcpService
{
    private TcpListener? _listener;
    private CancellationTokenSource? _cts;
    public bool IsRunning { get; private set; }
    public IPEndPoint? CurrentClient { get; private set; }
    public DateTime LastRobotSeen { get; private set; } = DateTime.MinValue;
    public event Action<string>? Log;
    public event Action<string>? StatusChanged;
    public event Action? ClientChanged;
    public Func<string, string>? CommandHandler { get; set; }

    public void Start(string ip, int port)
    {
        if (IsRunning) { Log?.Invoke("[INFO] TCP already running"); return; }
        _cts = new CancellationTokenSource();
        IsRunning = true;
        StatusChanged?.Invoke("🟡 Starting TCP...");
        Task.Run(() => Run(ip, port, _cts.Token));
    }

    public void Stop()
    {
        IsRunning = false;
        try { _cts?.Cancel(); _listener?.Stop(); } catch { }
        CurrentClient = null;
        ClientChanged?.Invoke();
        StatusChanged?.Invoke("🔴 TCP STOPPED");
    }

    private async Task Run(string ip, int port, CancellationToken token)
    {
        try
        {
            _listener = new TcpListener(IPAddress.Parse(ip), port);
            _listener.Start();
            StatusChanged?.Invoke($"🟢 TCP RUNNING on {ip}:{port}");
            Log?.Invoke($"[TCP SERVER] Listening on {ip}:{port}");
            while (!token.IsCancellationRequested)
            {
                if (!_listener.Pending())
                {
                    await Task.Delay(200, token);
                    continue;
                }
                var client = await _listener.AcceptTcpClientAsync(token);
                _ = Task.Run(() => HandleClient(client, token));
            }
        }
        catch (Exception ex)
        {
            Log?.Invoke($"[TCP SERVER ERROR] {ex.Message}");
        }
        finally
        {
            IsRunning = false;
            try { _listener?.Stop(); } catch { }
            _listener = null;
            CurrentClient = null;
            ClientChanged?.Invoke();
            StatusChanged?.Invoke("🔴 TCP STOPPED");
        }
    }

    private async Task HandleClient(TcpClient client, CancellationToken token)
    {
        var remote = client.Client.RemoteEndPoint as IPEndPoint;
        CurrentClient = remote;
        LastRobotSeen = DateTime.Now;
        ClientChanged?.Invoke();
        Log?.Invoke($"[TCP CONNECT] {remote?.Address}:{remote?.Port}");
        try
        {
            using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.UTF8);
            using var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };
            while (!token.IsCancellationRequested && client.Connected)
            {
                var line = await reader.ReadLineAsync();
                if (line is null) break;
                line = line.Trim();
                if (line.Length == 0) continue;
                LastRobotSeen = DateTime.Now;
                Log?.Invoke($"[TCP RX] {remote?.Address}:{remote?.Port} -> {line}");
                var reply = CommandHandler?.Invoke(line) ?? "ERR -1\n";
                await writer.WriteAsync(reply);
                Log?.Invoke($"[TCP TX] {remote?.Address}:{remote?.Port} <- {reply.Trim()}");
            }
        }
        catch (Exception ex)
        {
            Log?.Invoke($"[TCP ERROR] {ex.Message}");
        }
        finally
        {
            try { client.Close(); } catch { }
            CurrentClient = null;
            ClientChanged?.Invoke();
            Log?.Invoke($"[TCP CLOSE] {remote?.Address}:{remote?.Port}");
        }
    }
}
