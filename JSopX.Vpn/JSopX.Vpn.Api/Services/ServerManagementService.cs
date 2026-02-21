using JSopX.Vpn.Api.Data;
using JSopX.Vpn.Core.Configuration;
using JSopX.Vpn.Core.WireGuard;
using Microsoft.EntityFrameworkCore;

namespace JSopX.Vpn.Api.Services;

/// <summary>
/// Manages VPN server lifecycle — registration, peer assignment, IP allocation.
/// </summary>
public class ServerManagementService
{
    private readonly VpnDbContext _db;
    private readonly ILogger<ServerManagementService> _logger;

    private const string SubnetPrefix = "10.0.0.";
    private const int FirstClientOctet = 2;
    private const int LastClientOctet = 254;

    public ServerManagementService(VpnDbContext db, ILogger<ServerManagementService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<List<VpnServerConfig>> GetPublicServerListAsync()
    {
        var servers = await _db.Servers.Include(s => s.Peers).AsNoTracking().ToListAsync();

        return servers.Select(s => new VpnServerConfig
        {
            Id = s.Id,
            Name = s.Name,
            Country = s.Country,
            City = s.City,
            CountryCode = s.CountryCode,
            Host = s.Host,
            Port = s.Port,
            PublicKey = s.PublicKey,
            IsOnline = s.IsOnline,
            CurrentLoad = s.Peers.Count(p => p.IsActive),
            MaxConnections = s.MaxConnections
        }).ToList();
    }

    public async Task<VpnServerConfig?> GetServerConfigAsync(string serverId)
    {
        var server = await _db.Servers.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == serverId);

        if (server == null) return null;

        return new VpnServerConfig
        {
            Id = server.Id,
            Name = server.Name,
            Country = server.Country,
            City = server.City,
            CountryCode = server.CountryCode,
            Host = server.Host,
            Port = server.Port,
            PublicKey = server.PublicKey,
            IsOnline = server.IsOnline,
            MaxConnections = server.MaxConnections
        };
    }

    public async Task<PeerRegistrationResult> RegisterPeerAsync(string serverId, string clientPublicKey)
    {
        var server = await _db.Servers.Include(s => s.Peers)
            .FirstOrDefaultAsync(s => s.Id == serverId);

        if (server == null)
            return PeerRegistrationResult.Fail("Server not found.");

        if (!server.IsOnline)
            return PeerRegistrationResult.Fail("Server is offline.");

        var existingPeer = server.Peers.FirstOrDefault(p => p.PublicKey == clientPublicKey);
        if (existingPeer != null)
        {
            existingPeer.IsActive = true;
            existingPeer.LastConnected = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return PeerRegistrationResult.Ok(existingPeer.AssignedIp, server.PublicKey);
        }

        var usedOctets = server.Peers.Select(p =>
        {
            var parts = p.AssignedIp.Split('.');
            return parts.Length == 4 && int.TryParse(parts[3].Split('/')[0], out var o) ? o : 0;
        }).ToHashSet();

        int? freeOctet = null;
        for (int i = FirstClientOctet; i <= LastClientOctet; i++)
        {
            if (!usedOctets.Contains(i)) { freeOctet = i; break; }
        }

        if (freeOctet == null)
            return PeerRegistrationResult.Fail("No available IP addresses on this server.");

        var assignedIp = $"{SubnetPrefix}{freeOctet}/32";

        _db.Peers.Add(new VpnPeerEntity
        {
            PublicKey = clientPublicKey,
            AssignedIp = assignedIp,
            ServerId = serverId,
            IsActive = true,
            LastConnected = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        _logger.LogInformation("Registered peer on {Server} with IP {Ip}", serverId, assignedIp);
        return PeerRegistrationResult.Ok(assignedIp, server.PublicKey);
    }

    public async Task EnsureServerKeysAsync()
    {
        var servers = await _db.Servers.Where(s => string.IsNullOrEmpty(s.PublicKey)).ToListAsync();
        foreach (var server in servers)
        {
            var keys = WireGuardKeyGenerator.GenerateKeyPair();
            server.PrivateKey = keys.PrivateKey;
            server.PublicKey = keys.PublicKey;
            _logger.LogInformation("Generated keys for server {Name}", server.Name);
        }
        if (servers.Count > 0) await _db.SaveChangesAsync();
    }
}

public class PeerRegistrationResult
{
    public bool Success { get; private init; }
    public string? AssignedIp { get; private init; }
    public string? ServerPublicKey { get; private init; }
    public string? ErrorMessage { get; private init; }

    public static PeerRegistrationResult Ok(string ip, string serverKey)
        => new() { Success = true, AssignedIp = ip, ServerPublicKey = serverKey };
    public static PeerRegistrationResult Fail(string error)
        => new() { Success = false, ErrorMessage = error };
}
