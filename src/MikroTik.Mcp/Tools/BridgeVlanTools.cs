using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class BridgeVlanTools
{
    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List bridge interfaces")]
    public static async Task<string> ListBridges(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/interface/bridge/print")
                .PropList(".id", "name", "mtu", "protocol-mode", "vlan-filtering",
                    "running", "disabled", "comment");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "Bridges",
                ["name", "mtu", "protocol-mode", "vlan-filtering", "running", "disabled", "comment"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List ports assigned to bridges")]
    public static async Task<string> ListBridgePorts(
        IRouterManager routerManager,
        [Description("Filter by bridge name")] string? bridge = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/interface/bridge/port/print")
                .PropList(".id", "interface", "bridge", "pvid", "hw", "disabled", "comment");

            if (bridge is not null) command.Where("bridge", bridge);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "Bridge Ports",
                ["interface", "bridge", "pvid", "hw", "disabled", "comment"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List VLAN interfaces")]
    public static async Task<string> ListVlans(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/interface/vlan/print")
                .PropList(".id", "name", "vlan-id", "interface", "mtu", "running", "disabled", "comment");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "VLANs",
                ["name", "vlan-id", "interface", "mtu", "running", "disabled", "comment"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
