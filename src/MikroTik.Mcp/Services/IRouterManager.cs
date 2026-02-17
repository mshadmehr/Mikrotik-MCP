using MikroTik.RouterOs.Api;

namespace MikroTik.Mcp.Services;

/// <summary>
/// Manages connections to multiple MikroTik routers.
/// </summary>
public interface IRouterManager
{
    /// <summary>Connect to a router, returns the connection identifier (name or host:port).</summary>
    Task<string> ConnectAsync(string host, int port, string username, string password,
        bool useSsl, string? name = null, CancellationToken ct = default);

    /// <summary>Disconnect from a router.</summary>
    Task DisconnectAsync(string routerIdentifier, CancellationToken ct = default);

    /// <summary>Get a client for an active router connection.</summary>
    IRouterOsApiClient GetClient(string routerIdentifier);

    /// <summary>List all active connections.</summary>
    IReadOnlyList<RouterConnectionInfo> ListConnections();

    /// <summary>Get the default router client (first connected or pre-configured).</summary>
    IRouterOsApiClient GetDefaultClient();
}

/// <summary>
/// Information about an active router connection.
/// </summary>
public sealed record RouterConnectionInfo(
    string Identifier,
    string? Name,
    string Host,
    int Port,
    bool UseSsl,
    string State);
