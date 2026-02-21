using JSopX.Vpn.Core.Configuration;
using JSopX.Vpn.Core.Tunnel;
using JSopX.Vpn.Core.WireGuard;
using JSopX.Vpn.Shared.Models;
using Microsoft.Extensions.Logging;

namespace JSopX.Vpn.Shared.Services;

/// <summary>
/// Default VPN service implementation.
/// Orchestrates the tunnel, key management, server list, and UI state.
/// </summary>
public class VpnService : IVpnService, IDisposable
{
    private readonly IVpnTunnel _tunnel;
    private readonly IVpnApiClient _apiClient;
    private readonly ILogger<VpnService> _logger;

    private WireGuardKeyPair? _clientKeys;
    private VpnServerConfig? _activeServerConfig;
    private Timer? _statsTimer;
    private DateTime? _connectionStartTime;

    public VpnDashboardModel Dashboard { get; } = new();
    public event Action? OnStateChanged;

    public VpnService(
        IVpnTunnel tunnel,
        IVpnApiClient apiClient,
        ILogger<VpnService> logger)
    {
        _tunnel = tunnel;
        _apiClient = apiClient;
        _logger = logger;

        _tunnel.StateChanged += OnTunnelStateChanged;
    }

    public async Task InitializeAsync()
    {
        try
        {
            // Check WireGuard installation
            Dashboard.IsWireGuardInstalled = await _tunnel.IsAvailableAsync();

            // Generate client keys (or load from storage in production)
            _clientKeys = WireGuardKeyGenerator.GenerateKeyPair();
            Dashboard.ClientPublicKey = _clientKeys.PublicKey;

            // Load server list
            await RefreshServersAsync();

            // Auto-select first available server
            var firstOnline = Dashboard.AvailableServers.FirstOrDefault(s => s.IsOnline);
            if (firstOnline != null)
            {
                Dashboard.SelectedServer = firstOnline;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize VPN service.");
            Dashboard.ErrorMessage = $"Initialization error: {ex.Message}";
        }

        NotifyStateChanged();
    }

    public async Task ConnectAsync(string? serverId = null)
    {
        if (serverId != null)
        {
            SelectServer(serverId);
        }

        if (Dashboard.SelectedServer == null)
        {
            Dashboard.ErrorMessage = "No server selected.";
            NotifyStateChanged();
            return;
        }

        if (_clientKeys == null)
        {
            Dashboard.ErrorMessage = "Client keys not initialized.";
            NotifyStateChanged();
            return;
        }

        Dashboard.ErrorMessage = null;

        // Get full server config from API
        _activeServerConfig = await _apiClient.GetServerConfigAsync(Dashboard.SelectedServer.Id);

        if (_activeServerConfig == null)
        {
            Dashboard.ErrorMessage = "Could not retrieve server configuration.";
            NotifyStateChanged();
            return;
        }

        var result = await _tunnel.ConnectAsync(_activeServerConfig, _clientKeys);

        if (result.IsSuccess)
        {
            _connectionStartTime = DateTime.Now;
            StartStatsPolling();
        }
        else
        {
            Dashboard.ErrorMessage = result.ErrorMessage;
        }

        NotifyStateChanged();
    }

    public async Task DisconnectAsync()
    {
        Dashboard.ErrorMessage = null;
        StopStatsPolling();

        var result = await _tunnel.DisconnectAsync();

        if (!result.IsSuccess)
        {
            Dashboard.ErrorMessage = result.ErrorMessage;
        }

        _connectionStartTime = null;
        Dashboard.Stats = null;
        _activeServerConfig = null;

        NotifyStateChanged();
    }

    public async Task RefreshServersAsync()
    {
        try
        {
            var servers = await _apiClient.GetServersAsync();
            Dashboard.AvailableServers = servers.Select(s => new ServerViewModel
            {
                Id = s.Id,
                Name = s.Name,
                Country = s.Country,
                City = s.City,
                CountryCode = s.CountryCode,
                FlagEmoji = CountryCodeToFlag(s.CountryCode),
                IsOnline = s.IsOnline,
                LoadPercentage = s.LoadPercentage,
                LatencyMs = s.LatencyMs
            }).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to refresh servers.");
            Dashboard.ErrorMessage = $"Failed to load servers: {ex.Message}";
        }

        NotifyStateChanged();
    }

    public void SelectServer(string serverId)
    {
        var server = Dashboard.AvailableServers.FirstOrDefault(s => s.Id == serverId);
        if (server != null)
        {
            Dashboard.SelectedServer = server;
            NotifyStateChanged();
        }
    }

    private void OnTunnelStateChanged(object? sender, VpnConnectionState state)
    {
        Dashboard.ConnectionState = state;
        NotifyStateChanged();
    }

    private void StartStatsPolling()
    {
        _statsTimer = new Timer(async _ => await PollStatsAsync(), null,
            TimeSpan.Zero, TimeSpan.FromSeconds(2));
    }

    private void StopStatsPolling()
    {
        _statsTimer?.Dispose();
        _statsTimer = null;
    }

    private async Task PollStatsAsync()
    {
        var stats = await _tunnel.GetStatisticsAsync();
        if (stats != null && _connectionStartTime.HasValue)
        {
            Dashboard.Stats = new ConnectionStatsModel
            {
                DataSent = stats.BytesSentFormatted,
                DataReceived = stats.BytesReceivedFormatted,
                Duration = DateTime.Now - _connectionStartTime.Value,
                LastHandshake = stats.LatestHandshake,
                ServerEndpoint = stats.Endpoint
            };
            NotifyStateChanged();
        }
    }

    private void NotifyStateChanged() => OnStateChanged?.Invoke();

    /// <summary>
    /// Converts a 2-letter country code to a flag emoji.
    /// </summary>
    private static string CountryCodeToFlag(string countryCode)
    {
        if (string.IsNullOrEmpty(countryCode) || countryCode.Length != 2)
            return "🌐";

        // Unicode regional indicator symbols: 🇦 = U+1F1E6, etc.
        var upper = countryCode.ToUpperInvariant();
        return string.Concat(
            char.ConvertFromUtf32(0x1F1E6 + upper[0] - 'A'),
            char.ConvertFromUtf32(0x1F1E6 + upper[1] - 'A'));
    }

    public void Dispose()
    {
        _tunnel.StateChanged -= OnTunnelStateChanged;
        StopStatsPolling();
        GC.SuppressFinalize(this);
    }
}
