using JSopX.Vpn.Core.Configuration;
using JSopX.Vpn.Core.WireGuard;

namespace JSopX.Vpn.Core.Tunnel;

/// <summary>
/// Platform-agnostic VPN tunnel interface.
/// Abstracts the underlying protocol so the UI layer doesn't need implementation details.
/// </summary>
public interface IVpnTunnel
{
    VpnConnectionState State { get; }
    event EventHandler<VpnConnectionState> StateChanged;
    Task<bool> IsAvailableAsync();
    Task<TunnelResult> ConnectAsync(VpnServerConfig server, WireGuardKeyPair clientKeys);
    Task<TunnelResult> DisconnectAsync();
    Task<TunnelStatistics?> GetStatisticsAsync();
}

public enum VpnConnectionState
{
    Disconnected,
    Connecting,
    Connected,
    Disconnecting,
    Error
}
