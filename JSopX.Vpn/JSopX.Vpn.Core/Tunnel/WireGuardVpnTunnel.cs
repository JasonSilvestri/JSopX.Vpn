using JSopX.Vpn.Core.Configuration;
using JSopX.Vpn.Core.WireGuard;
using Microsoft.Extensions.Logging;

namespace JSopX.Vpn.Core.Tunnel;

/// <summary>
/// WireGuard-based implementation of <see cref="IVpnTunnel"/>.
/// </summary>
public class WireGuardVpnTunnel : IVpnTunnel
{
    private readonly WireGuardTunnelManager _tunnelManager;
    private readonly ILogger<WireGuardVpnTunnel> _logger;
    private VpnConnectionState _state = VpnConnectionState.Disconnected;

    public VpnConnectionState State
    {
        get => _state;
        private set
        {
            if (_state != value)
            {
                _state = value;
                StateChanged?.Invoke(this, value);
            }
        }
    }

    public event EventHandler<VpnConnectionState>? StateChanged;

    public WireGuardVpnTunnel(WireGuardTunnelManager tunnelManager, ILogger<WireGuardVpnTunnel> logger)
    {
        _tunnelManager = tunnelManager;
        _logger = logger;
    }

    public async Task<bool> IsAvailableAsync()
    {
        var status = await _tunnelManager.CheckInstallationAsync();
        return status.IsInstalled;
    }

    public async Task<TunnelResult> ConnectAsync(VpnServerConfig server, WireGuardKeyPair clientKeys)
    {
        if (State is VpnConnectionState.Connected or VpnConnectionState.Connecting)
            return TunnelResult.Failure("Already connected or connecting.");

        try
        {
            State = VpnConnectionState.Connecting;

            var config = new WireGuardConfig
            {
                Interface = new WireGuardInterface
                {
                    PrivateKey = clientKeys.PrivateKey,
                    Address = "10.0.0.2/32",
                    DnsServers = ["1.1.1.1", "1.0.0.1"]
                },
                Peer = new WireGuardPeer
                {
                    PublicKey = server.PublicKey,
                    PresharedKey = server.PresharedKey,
                    Endpoint = server.Endpoint,
                    AllowedIPs = ["0.0.0.0/0", "::/0"],
                    PersistentKeepalive = 25
                }
            };

            var result = await _tunnelManager.ConnectAsync(config);
            State = result.IsSuccess ? VpnConnectionState.Connected : VpnConnectionState.Error;
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect to {Server}", server.Name);
            State = VpnConnectionState.Error;
            return TunnelResult.Failure(ex.Message);
        }
    }

    public async Task<TunnelResult> DisconnectAsync()
    {
        if (State == VpnConnectionState.Disconnected)
            return TunnelResult.Success();

        try
        {
            State = VpnConnectionState.Disconnecting;
            var result = await _tunnelManager.DisconnectAsync();
            State = result.IsSuccess ? VpnConnectionState.Disconnected : VpnConnectionState.Error;
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to disconnect.");
            State = VpnConnectionState.Error;
            return TunnelResult.Failure(ex.Message);
        }
    }

    public Task<TunnelStatistics?> GetStatisticsAsync()
        => _tunnelManager.GetStatisticsAsync();
}
