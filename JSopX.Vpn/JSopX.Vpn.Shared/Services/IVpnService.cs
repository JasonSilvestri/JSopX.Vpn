using JSopX.Vpn.Shared.Models;

namespace JSopX.Vpn.Shared.Services;

/// <summary>
/// VPN service interface consumed by Blazor components.
/// Provides a high-level API for VPN operations that the shared
/// UI components can call without knowing about WireGuard details.
/// </summary>
public interface IVpnService
{
    /// <summary>
    /// Gets the current dashboard state.
    /// </summary>
    VpnDashboardModel Dashboard { get; }

    /// <summary>
    /// Fires when dashboard state changes (connection, stats, errors).
    /// </summary>
    event Action? OnStateChanged;

    /// <summary>
    /// Initialize the service — check WireGuard, generate keys, load servers.
    /// </summary>
    Task InitializeAsync();

    /// <summary>
    /// Connect to the specified server (or the currently selected one).
    /// </summary>
    Task ConnectAsync(string? serverId = null);

    /// <summary>
    /// Disconnect the active VPN tunnel.
    /// </summary>
    Task DisconnectAsync();

    /// <summary>
    /// Refresh the server list from the API.
    /// </summary>
    Task RefreshServersAsync();

    /// <summary>
    /// Select a server (does not connect).
    /// </summary>
    void SelectServer(string serverId);
}
