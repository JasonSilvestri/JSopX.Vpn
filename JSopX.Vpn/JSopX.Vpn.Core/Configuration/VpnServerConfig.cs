namespace JSopX.Vpn.Core.Configuration;

/// <summary>
/// Represents a VPN server that clients can connect to.
/// </summary>
public class VpnServerConfig
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string CountryCode { get; set; } = string.Empty;
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 51820;
    public string PublicKey { get; set; } = string.Empty;
    public string? PresharedKey { get; set; }
    public bool IsOnline { get; set; } = true;
    public int CurrentLoad { get; set; }
    public int MaxConnections { get; set; } = 100;
    public double LatencyMs { get; set; }

    /// <summary>Formatted endpoint string for WireGuard config.</summary>
    public string Endpoint => $"{Host}:{Port}";

    /// <summary>Load percentage (0-100).</summary>
    public int LoadPercentage => MaxConnections > 0
        ? (int)((double)CurrentLoad / MaxConnections * 100)
        : 0;
}
