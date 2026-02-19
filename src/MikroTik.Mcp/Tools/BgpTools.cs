using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class BgpTools
{
    // --- BGP Instances ---

    [McpServerTool, Description("List BGP instances")]
    public static async Task<string> ListBgpInstances(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/bgp/instance/print")
                .PropList(".id", "name", "as", "router-id", "routing-table", "vrf",
                    "cluster-id", "ignore-as-path-len", "disabled");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "BGP Instances",
                ["name", "as", "router-id", "routing-table", "vrf", "cluster-id",
                 "ignore-as-path-len", "disabled"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool, Description("Add a BGP instance")]
    public static async Task<string> AddBgpInstance(
        IRouterManager routerManager,
        [Description("Instance name")] string name,
        [Description("BGP autonomous system number (0-4294967295)")] string asNumber,
        [Description("Router ID (IP address or router-id instance name)")] string? routerId = null,
        [Description("Routing table name (default: main)")] string? routingTable = null,
        [Description("VRF name (default: main)")] string? vrf = null,
        [Description("Route reflector cluster ID")] string? clusterId = null,
        [Description("Ignore AS_PATH length in route selection")] bool? ignoreAsPathLen = null,
        [Description("Comment")] string? comment = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/bgp/instance/add")
                .Attribute("name", name)
                .Attribute("as", asNumber);

            if (routerId is not null) command.Attribute("router-id", routerId);
            if (routingTable is not null) command.Attribute("routing-table", routingTable);
            if (vrf is not null) command.Attribute("vrf", vrf);
            if (clusterId is not null) command.Attribute("cluster-id", clusterId);
            if (ignoreAsPathLen.HasValue) command.Attribute("ignore-as-path-len", ignoreAsPathLen.Value ? "yes" : "no");
            if (comment is not null) command.Attribute("comment", comment);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                $"BGP instance added: {name} (AS {asNumber})", result.ReturnValue);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool, Description("Remove a BGP instance")]
    public static async Task<string> RemoveBgpInstance(
        IRouterManager routerManager,
        [Description("Instance ID (e.g., '*1')")] string id,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/bgp/instance/remove").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"BGP instance removed (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool, Description("Modify an existing BGP instance")]
    public static async Task<string> SetBgpInstance(
        IRouterManager routerManager,
        [Description("Instance ID or name")] string id,
        [Description("BGP autonomous system number")] string? asNumber = null,
        [Description("Router ID (IP address or router-id instance name)")] string? routerId = null,
        [Description("Routing table name")] string? routingTable = null,
        [Description("VRF name")] string? vrf = null,
        [Description("Route reflector cluster ID")] string? clusterId = null,
        [Description("Ignore AS_PATH length in route selection")] bool? ignoreAsPathLen = null,
        [Description("Comment")] string? comment = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/bgp/instance/set").Id(id);

            if (asNumber is not null) command.Attribute("as", asNumber);
            if (routerId is not null) command.Attribute("router-id", routerId);
            if (routingTable is not null) command.Attribute("routing-table", routingTable);
            if (vrf is not null) command.Attribute("vrf", vrf);
            if (clusterId is not null) command.Attribute("cluster-id", clusterId);
            if (ignoreAsPathLen.HasValue) command.Attribute("ignore-as-path-len", ignoreAsPathLen.Value ? "yes" : "no");
            if (comment is not null) command.Attribute("comment", comment);

            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"BGP instance updated (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
