using System.ComponentModel;
using System.Globalization;
using System.Text;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class ConnectionTools
{
    [McpServerTool(Destructive = false, Idempotent = true, OpenWorld = false), Description("Connect to a MikroTik router via the RouterOS API. Returns a connection identifier for use with other tools.")]
    public static async Task<string> Connect(
        IRouterManager routerManager,
        [Description("Router IP address or hostname")] string host,
        [Description("Router username")] string username,
        [Description("Router password")] string password,
        [Description("API port (default: 8729 for SSL, 8728 for plain)")] int? port = null,
        [Description("Use API-SSL/TLS (default: true)")] bool useSsl = true,
        [Description("Friendly name for this connection (optional)")] string? name = null,
        CancellationToken ct = default)
    {
        var actualPort = port ?? (useSsl ? 8729 : 8728);

        var validationError = InputValidator.ValidateAll(
            InputValidator.ValidateHost(host, nameof(host)),
            InputValidator.ValidatePortNumber(actualPort, nameof(port)),
            string.IsNullOrWhiteSpace(username) ? "username cannot be empty." : null);
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

        try
        {
            var identifier = await routerManager.ConnectAsync(
                host, actualPort, username, password, useSsl, name, ct).ConfigureAwait(false);

            return $"Connected to {host}:{actualPort} as '{identifier}'";
        }
        catch (Exception ex)
        {
            return $"Error: Failed to connect to {host}:{actualPort}: {ex.Message}";
        }
    }

    [McpServerTool(Destructive = true, Idempotent = false, OpenWorld = false), Description("Disconnect from a MikroTik router")]
    public static async Task<string> Disconnect(
        IRouterManager routerManager,
        [Description("Router identifier (name or host:port)")] string router,
        CancellationToken ct = default)
    {
        try
        {
            await routerManager.DisconnectAsync(router, ct).ConfigureAwait(false);
            return $"Disconnected from '{router}'";
        }
        catch (Exception ex)
        {
            return $"Error: {ex.Message}";
        }
    }

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List all active MikroTik router connections")]
    public static string ListConnections(IRouterManager routerManager)
    {
        var connections = routerManager.ListConnections();
        if (connections.Count == 0)
        {
            return "No active router connections. Use 'connect' to connect to a router.";
        }

        var sb = new StringBuilder();
        sb.AppendLine(CultureInfo.InvariantCulture, $"Active connections ({connections.Count}):");
        sb.AppendLine("  Identifier | Host | Port | SSL | State");
        sb.AppendLine("  -----------+------+------+-----+------");
        foreach (var conn in connections)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"  {conn.Identifier} | {conn.Host} | {conn.Port} | {(conn.UseSsl ? "yes" : "no")} | {conn.State}");
        }
        return sb.ToString().TrimEnd();
    }
}
