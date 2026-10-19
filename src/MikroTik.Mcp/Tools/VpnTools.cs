using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class VpnTools
{
    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List WireGuard peers")]
    public static async Task<string> ListWireguardPeers(
        IRouterManager routerManager,
        [Description("Filter by WireGuard interface")] string? @interface = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/interface/wireguard/peers/print");

            if (@interface is not null) command.Where("interface", @interface);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "WireGuard Peers",
                ["interface", "public-key", "endpoint-address", "endpoint-port",
                 "allowed-address", "last-handshake", "tx", "rx", "disabled"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List IPsec peers")]
    public static async Task<string> ListIpsecPeers(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/ipsec/peer/print");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "IPsec Peers");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List active PPP/L2TP/SSTP/PPTP VPN sessions")]
    public static async Task<string> ListActiveVpnSessions(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ppp/active/print")
                .PropList("name", "service", "caller-id", "address", "uptime", "encoding");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "Active VPN Sessions",
                ["name", "service", "caller-id", "address", "uptime", "encoding"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
