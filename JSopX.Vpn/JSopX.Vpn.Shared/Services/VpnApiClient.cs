using JSopX.Vpn.Core.Configuration;
using JSopX.Vpn.Core.WireGuard;
using System.Net.Http.Json;

namespace JSopX.Vpn.Shared.Services;

/// <summary>
/// Client for the JSopX.Vpn.Api server.
/// Retrieves server lists, registers peers, and manages connections.
/// </summary>
public interface IVpnApiClient
{
    Task<List<VpnServerConfig>> GetServersAsync();
    Task<VpnServerConfig?> GetServerConfigAsync(string serverId);
    Task<bool> RegisterPeerAsync(string serverId, string clientPublicKey);
}

/// <summary>
/// Mock API client for local proof-of-concept testing.
/// Returns hardcoded server data so you can test the full UI flow
/// without running the API project.
/// 
/// Replace with HttpVpnApiClient when the API is running.
/// </summary>
public class MockVpnApiClient : IVpnApiClient
{
    private readonly List<VpnServerConfig> _servers;

    public MockVpnApiClient()
    {
        // Generate some server keys for the mock
        var usKeys = WireGuardKeyGenerator.GenerateKeyPair();
        var ukKeys = WireGuardKeyGenerator.GenerateKeyPair();
        var deKeys = WireGuardKeyGenerator.GenerateKeyPair();
        var jpKeys = WireGuardKeyGenerator.GenerateKeyPair();
        var nlKeys = WireGuardKeyGenerator.GenerateKeyPair();

        _servers =
        [
            new VpnServerConfig
            {
                Id = "us-east-01",
                Name = "US East",
                Country = "United States",
                City = "New York",
                CountryCode = "US",
                Host = "127.0.0.1",
                Port = 51820,
                PublicKey = usKeys.PublicKey,
                IsOnline = true,
                CurrentLoad = 23,
                MaxConnections = 100,
                LatencyMs = 12.4
            },
            new VpnServerConfig
            {
                Id = "us-west-01",
                Name = "US West",
                Country = "United States",
                City = "Los Angeles",
                CountryCode = "US",
                Host = "127.0.0.1",
                Port = 51821,
                PublicKey = usKeys.PublicKey,
                IsOnline = true,
                CurrentLoad = 45,
                MaxConnections = 100,
                LatencyMs = 68.2
            },
            new VpnServerConfig
            {
                Id = "uk-lon-01",
                Name = "UK London",
                Country = "United Kingdom",
                City = "London",
                CountryCode = "GB",
                Host = "127.0.0.1",
                Port = 51822,
                PublicKey = ukKeys.PublicKey,
                IsOnline = true,
                CurrentLoad = 67,
                MaxConnections = 100,
                LatencyMs = 89.1
            },
            new VpnServerConfig
            {
                Id = "de-fra-01",
                Name = "Germany Frankfurt",
                Country = "Germany",
                City = "Frankfurt",
                CountryCode = "DE",
                Host = "127.0.0.1",
                Port = 51823,
                PublicKey = deKeys.PublicKey,
                IsOnline = true,
                CurrentLoad = 12,
                MaxConnections = 100,
                LatencyMs = 105.3
            },
            new VpnServerConfig
            {
                Id = "jp-tky-01",
                Name = "Japan Tokyo",
                Country = "Japan",
                City = "Tokyo",
                CountryCode = "JP",
                Host = "127.0.0.1",
                Port = 51824,
                PublicKey = jpKeys.PublicKey,
                IsOnline = true,
                CurrentLoad = 78,
                MaxConnections = 100,
                LatencyMs = 178.5
            },
            new VpnServerConfig
            {
                Id = "nl-ams-01",
                Name = "Netherlands Amsterdam",
                Country = "Netherlands",
                City = "Amsterdam",
                CountryCode = "NL",
                Host = "127.0.0.1",
                Port = 51825,
                PublicKey = nlKeys.PublicKey,
                IsOnline = false,
                CurrentLoad = 0,
                MaxConnections = 100,
                LatencyMs = 0
            }
        ];
    }

    public Task<List<VpnServerConfig>> GetServersAsync()
        => Task.FromResult(_servers);

    public Task<VpnServerConfig?> GetServerConfigAsync(string serverId)
        => Task.FromResult(_servers.FirstOrDefault(s => s.Id == serverId));

    public Task<bool> RegisterPeerAsync(string serverId, string clientPublicKey)
    {
        // Mock: always succeeds
        return Task.FromResult(true);
    }
}

/// <summary>
/// Real HTTP API client — connects to JSopX.Vpn.Api.
/// Use this when running the full solution with the API project.
/// </summary>
public class HttpVpnApiClient : IVpnApiClient
{
    private readonly HttpClient _http;

    public HttpVpnApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<List<VpnServerConfig>> GetServersAsync()
    {
        var response = await _http.GetAsync("api/servers");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<VpnServerConfig>>() ?? [];
    }

    public async Task<VpnServerConfig?> GetServerConfigAsync(string serverId)
    {
        var response = await _http.GetAsync($"api/servers/{serverId}");
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<VpnServerConfig>();
    }

    public async Task<bool> RegisterPeerAsync(string serverId, string clientPublicKey)
    {
        var response = await _http.PostAsJsonAsync($"api/servers/{serverId}/peers", new
        {
            PublicKey = clientPublicKey
        });
        return response.IsSuccessStatusCode;
    }
}
