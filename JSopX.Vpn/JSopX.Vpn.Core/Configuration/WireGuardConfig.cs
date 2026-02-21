namespace JSopX.Vpn.Core.Configuration;

/// <summary>
/// Represents a complete WireGuard tunnel configuration.
/// Maps to a standard WireGuard .conf file structure.
/// </summary>
public class WireGuardConfig
{
    /// <summary>The [Interface] section — local client configuration.</summary>
    public WireGuardInterface Interface { get; set; } = new();

    /// <summary>The [Peer] section — remote server/peer configuration.</summary>
    public WireGuardPeer Peer { get; set; } = new();

    /// <summary>Generates a WireGuard-compatible .conf file content string.</summary>
    public string ToConfigString()
    {
        var lines = new List<string>
        {
            "[Interface]",
            $"PrivateKey = {Interface.PrivateKey}",
            $"Address = {Interface.Address}",
            $"DNS = {string.Join(", ", Interface.DnsServers)}"
        };

        if (Interface.ListenPort.HasValue)
            lines.Add($"ListenPort = {Interface.ListenPort}");

        lines.Add("");
        lines.Add("[Peer]");
        lines.Add($"PublicKey = {Peer.PublicKey}");
        lines.Add($"Endpoint = {Peer.Endpoint}");
        lines.Add($"AllowedIPs = {string.Join(", ", Peer.AllowedIPs)}");

        if (Peer.PersistentKeepalive.HasValue)
            lines.Add($"PersistentKeepalive = {Peer.PersistentKeepalive}");

        if (!string.IsNullOrEmpty(Peer.PresharedKey))
            lines.Add($"PresharedKey = {Peer.PresharedKey}");

        return string.Join(Environment.NewLine, lines);
    }
}

/// <summary>WireGuard [Interface] section — the local/client side.</summary>
public class WireGuardInterface
{
    public string PrivateKey { get; set; } = string.Empty;
    public string Address { get; set; } = "10.0.0.2/32";
    public List<string> DnsServers { get; set; } = ["1.1.1.1", "8.8.8.8"];
    public int? ListenPort { get; set; }
}

/// <summary>WireGuard [Peer] section — the remote server/peer side.</summary>
public class WireGuardPeer
{
    public string PublicKey { get; set; } = string.Empty;
    public string? PresharedKey { get; set; }
    public string Endpoint { get; set; } = string.Empty;
    public List<string> AllowedIPs { get; set; } = ["0.0.0.0/0", "::/0"];
    public int? PersistentKeepalive { get; set; } = 25;
}
