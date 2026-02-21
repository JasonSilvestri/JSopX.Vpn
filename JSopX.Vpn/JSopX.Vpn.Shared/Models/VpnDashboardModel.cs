using JSopX.Vpn.Core.Tunnel;

namespace JSopX.Vpn.Shared.Models;

/// <summary>
/// View model for the main VPN dashboard UI.
/// Decouples the UI from core tunnel implementation details.
/// </summary>
public class VpnDashboardModel
{
    public VpnConnectionState ConnectionState { get; set; } = VpnConnectionState.Disconnected;
    public ServerViewModel? SelectedServer { get; set; }
    public List<ServerViewModel> AvailableServers { get; set; } = [];
    public ConnectionStatsModel? Stats { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ClientPublicKey { get; set; }
    public bool IsWireGuardInstalled { get; set; }

    public bool IsConnected => ConnectionState == VpnConnectionState.Connected;
    public bool IsTransitioning => ConnectionState is VpnConnectionState.Connecting
                                                   or VpnConnectionState.Disconnecting;
}

/// <summary>
/// Server display model for the server picker UI.
/// </summary>
public class ServerViewModel
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Country { get; set; } = "";
    public string City { get; set; } = "";
    public string CountryCode { get; set; } = "";
    public string FlagEmoji { get; set; } = "🌐";
    public bool IsOnline { get; set; } = true;
    public int LoadPercentage { get; set; }
    public double LatencyMs { get; set; }

    public string LoadDisplay => LoadPercentage switch
    {
        < 30 => "Low",
        < 70 => "Medium",
        _ => "High"
    };

    public string LoadColor => LoadPercentage switch
    {
        < 30 => "load-low",
        < 70 => "load-medium",
        _ => "load-high"
    };

    public string LatencyDisplay => LatencyMs switch
    {
        < 50 => $"{LatencyMs:F0}ms ●",
        < 150 => $"{LatencyMs:F0}ms ●",
        _ => $"{LatencyMs:F0}ms ●"
    };
}

/// <summary>
/// Connection statistics display model.
/// </summary>
public class ConnectionStatsModel
{
    public string DataSent { get; set; } = "0 B";
    public string DataReceived { get; set; } = "0 B";
    public TimeSpan Duration { get; set; }
    public DateTime? LastHandshake { get; set; }
    public string ServerEndpoint { get; set; } = "";

    public string DurationDisplay
    {
        get
        {
            if (Duration.TotalHours >= 1)
                return Duration.ToString(@"hh\:mm\:ss");
            return Duration.ToString(@"mm\:ss");
        }
    }
}
