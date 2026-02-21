using System.Diagnostics;
using System.Net.NetworkInformation;
using JSopX.Vpn.Core.Configuration;
using Microsoft.Extensions.Logging;

namespace JSopX.Vpn.Core.WireGuard;

/// <summary>
/// Manages WireGuard tunnel lifecycle on Windows.
/// Requires WireGuard to be installed: https://www.wireguard.com/install/
/// </summary>
public class WireGuardTunnelManager
{
    private readonly ILogger<WireGuardTunnelManager> _logger;
    private readonly string _configDirectory;
    private readonly string _wireguardPath;
    private readonly string _wgPath;

    private const string TunnelName = "jsopx-vpn";

    public WireGuardTunnelManager(ILogger<WireGuardTunnelManager> logger)
    {
        _logger = logger;

        _configDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "JSopX.Vpn", "tunnels");
        Directory.CreateDirectory(_configDirectory);

        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        _wireguardPath = Path.Combine(programFiles, "WireGuard", "wireguard.exe");
        _wgPath = Path.Combine(programFiles, "WireGuard", "wg.exe");
    }

    /// <summary>Checks if WireGuard is installed on this system.</summary>
    public async Task<WireGuardStatus> CheckInstallationAsync()
    {
        var status = new WireGuardStatus();

        status.IsInstalled = File.Exists(_wireguardPath) && File.Exists(_wgPath);

        if (!status.IsInstalled)
        {
            try
            {
                var result = await RunCommandAsync("wg", "--version");
                status.IsInstalled = result.ExitCode == 0;
                if (status.IsInstalled)
                    status.Version = result.Output.Trim();
            }
            catch
            {
                status.IsInstalled = false;
            }
        }
        else
        {
            try
            {
                var result = await RunCommandAsync(_wgPath, "--version");
                status.Version = result.Output.Trim();
            }
            catch
            {
                status.Version = "Unknown";
            }
        }

        status.IsConnected = await IsTunnelActiveAsync();
        return status;
    }

    /// <summary>Starts a WireGuard tunnel with the given configuration.</summary>
    public async Task<TunnelResult> ConnectAsync(WireGuardConfig config)
    {
        try
        {
            _logger.LogInformation("Starting WireGuard tunnel '{TunnelName}'...", TunnelName);

            var configPath = Path.Combine(_configDirectory, $"{TunnelName}.conf");
            await File.WriteAllTextAsync(configPath, config.ToConfigString());

            var result = await RunCommandAsync(_wireguardPath, $"/installtunnelservice \"{configPath}\"");

            if (result.ExitCode != 0)
            {
                _logger.LogError("Failed to start tunnel: {Error}", result.Error);
                return TunnelResult.Failure($"Failed to start tunnel: {result.Error}");
            }

            await Task.Delay(2000);
            var isActive = await IsTunnelActiveAsync();

            if (isActive)
            {
                _logger.LogInformation("Tunnel '{TunnelName}' is now active.", TunnelName);
                return TunnelResult.Success();
            }

            return TunnelResult.Failure("Tunnel service started but interface is not active.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error starting WireGuard tunnel.");
            return TunnelResult.Failure($"Exception: {ex.Message}");
        }
    }

    /// <summary>Stops the active WireGuard tunnel.</summary>
    public async Task<TunnelResult> DisconnectAsync()
    {
        try
        {
            _logger.LogInformation("Stopping WireGuard tunnel '{TunnelName}'...", TunnelName);

            var result = await RunCommandAsync(_wireguardPath, $"/uninstalltunnelservice {TunnelName}");

            var configPath = Path.Combine(_configDirectory, $"{TunnelName}.conf");
            if (File.Exists(configPath))
                File.Delete(configPath);

            await Task.Delay(1000);
            var stillActive = await IsTunnelActiveAsync();

            if (!stillActive)
            {
                _logger.LogInformation("Tunnel '{TunnelName}' successfully stopped.", TunnelName);
                return TunnelResult.Success();
            }

            return TunnelResult.Failure("Tunnel service stopped but interface is still present.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error stopping WireGuard tunnel.");
            return TunnelResult.Failure($"Exception: {ex.Message}");
        }
    }

    /// <summary>Gets current tunnel statistics (transfer, handshake, etc.)</summary>
    public async Task<TunnelStatistics?> GetStatisticsAsync()
    {
        try
        {
            var result = await RunCommandAsync(_wgPath, $"show {TunnelName} dump");
            if (result.ExitCode != 0) return null;
            return ParseStatistics(result.Output);
        }
        catch
        {
            return null;
        }
    }

    private async Task<bool> IsTunnelActiveAsync()
    {
        return await Task.Run(() =>
        {
            try
            {
                return NetworkInterface.GetAllNetworkInterfaces()
                    .Any(ni => ni.Name.Equals(TunnelName, StringComparison.OrdinalIgnoreCase)
                            && ni.OperationalStatus == OperationalStatus.Up);
            }
            catch { return false; }
        });
    }

    private TunnelStatistics? ParseStatistics(string output)
    {
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length < 2) return null;

        var peerLine = lines[1].Split('\t');
        if (peerLine.Length < 8) return null;

        return new TunnelStatistics
        {
            PeerPublicKey = peerLine[0],
            Endpoint = peerLine[2],
            LatestHandshakeEpoch = long.TryParse(peerLine[4], out var hs) ? hs : 0,
            BytesReceived = long.TryParse(peerLine[5], out var rx) ? rx : 0,
            BytesSent = long.TryParse(peerLine[6], out var tx) ? tx : 0,
        };
    }

    private static async Task<ProcessResult> RunCommandAsync(string fileName, string arguments)
    {
        using var process = new Process();
        process.StartInfo = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        process.Start();
        var output = await process.StandardOutput.ReadToEndAsync();
        var error = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        return new ProcessResult(process.ExitCode, output, error);
    }

    private record ProcessResult(int ExitCode, string Output, string Error);
}

public class WireGuardStatus
{
    public bool IsInstalled { get; set; }
    public string? Version { get; set; }
    public bool IsConnected { get; set; }
}

public class TunnelResult
{
    public bool IsSuccess { get; private init; }
    public string? ErrorMessage { get; private init; }

    public static TunnelResult Success() => new() { IsSuccess = true };
    public static TunnelResult Failure(string error) => new() { IsSuccess = false, ErrorMessage = error };
}

public class TunnelStatistics
{
    public string PeerPublicKey { get; set; } = "";
    public string Endpoint { get; set; } = "";
    public long LatestHandshakeEpoch { get; set; }
    public long BytesReceived { get; set; }
    public long BytesSent { get; set; }

    public DateTime? LatestHandshake => LatestHandshakeEpoch > 0
        ? DateTimeOffset.FromUnixTimeSeconds(LatestHandshakeEpoch).LocalDateTime
        : null;

    public string BytesReceivedFormatted => FormatBytes(BytesReceived);
    public string BytesSentFormatted => FormatBytes(BytesSent);

    private static string FormatBytes(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1048576 => $"{bytes / 1024.0:F1} KB",
        < 1073741824 => $"{bytes / 1048576.0:F1} MB",
        _ => $"{bytes / 1073741824.0:F2} GB"
    };
}
