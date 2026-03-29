namespace MC2RobotIntegration31.Models;

public sealed class AppPaths
{
    public string BaseDirectory { get; } = AppDomain.CurrentDomain.BaseDirectory;
    public string StatusPath => Path.Combine(BaseDirectory, "mc1_status.txt");
    public string UdpSettingsPath => Path.Combine(BaseDirectory, "udp_settings.ini");
    public string TcpSettingsPath => Path.Combine(BaseDirectory, "tcp_settings.ini");
}
