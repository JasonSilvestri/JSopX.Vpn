using JSopX.Vpn.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace JSopX.Vpn.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ServersController : ControllerBase
{
    private readonly ServerManagementService _serverService;

    public ServersController(ServerManagementService serverService)
    {
        _serverService = serverService;
    }

    /// <summary>GET /api/servers — Returns all available VPN servers.</summary>
    [HttpGet]
    public async Task<IActionResult> GetServers()
    {
        var servers = await _serverService.GetPublicServerListAsync();
        return Ok(servers);
    }

    /// <summary>GET /api/servers/{id} — Returns a specific server's configuration.</summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetServer(string id)
    {
        var server = await _serverService.GetServerConfigAsync(id);
        return server != null ? Ok(server) : NotFound();
    }

    /// <summary>POST /api/servers/{id}/peers — Register a client peer on a server.</summary>
    [HttpPost("{id}/peers")]
    public async Task<IActionResult> RegisterPeer(string id, [FromBody] RegisterPeerRequest request)
    {
        if (string.IsNullOrEmpty(request.PublicKey))
            return BadRequest("PublicKey is required.");

        var result = await _serverService.RegisterPeerAsync(id, request.PublicKey);

        if (!result.Success)
            return BadRequest(result.ErrorMessage);

        return Ok(new { result.AssignedIp, result.ServerPublicKey });
    }
}

public record RegisterPeerRequest(string PublicKey);
