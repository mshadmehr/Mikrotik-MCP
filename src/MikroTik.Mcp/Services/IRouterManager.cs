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

    /// <summary>Get the connection credentials (host, username, password) for a router.</summary>
    RouterCredentials GetCredentials(string routerIdentifier);

    /// <summary>Get the connection credentials for the default router.</summary>
    RouterCredentials GetDefaultCredentials();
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

/// <summary>
/// Credentials and host information for connecting to a router via non-API protocols (e.g., FTP).
/// </summary>
public sealed record RouterCredentials(
    string Host,
    string Username,
    string Password);
