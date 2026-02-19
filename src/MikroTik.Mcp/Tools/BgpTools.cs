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

    [McpServerTool, Description("Enable a BGP instance")]
    public static async Task<string> EnableBgpInstance(
        IRouterManager routerManager,
        [Description("Instance ID")] string id,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/bgp/instance/enable").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"BGP instance enabled (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool, Description("Disable a BGP instance")]
    public static async Task<string> DisableBgpInstance(
        IRouterManager routerManager,
        [Description("Instance ID")] string id,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/bgp/instance/disable").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"BGP instance disabled (ID: {id})");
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

    // --- BGP Connections ---

    [McpServerTool, Description("List BGP connections (outgoing and incoming connection templates)")]
    public static async Task<string> ListBgpConnections(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/bgp/connection/print")
                .PropList(".id", "name", "remote.address", "remote.as", "remote.port",
                    "local.address", "local.port", "local.role", "connect", "listen",
                    "multihop", "templates", "instance", "disabled");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "BGP Connections",
                ["name", "remote.address", "remote.as", "local.role", "connect", "listen",
                 "multihop", "templates", "instance", "disabled"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool, Description("Add a BGP connection")]
    public static async Task<string> AddBgpConnection(
        IRouterManager routerManager,
        [Description("Connection name")] string name,
        [Description("Remote peer IP address")] string remoteAddress,
        [Description("Remote AS number")] string? remoteAs = null,
        [Description("Remote port (default: 179)")] int? remotePort = null,
        [Description("Local address")] string? localAddress = null,
        [Description("Local port (default: 179)")] int? localPort = null,
        [Description("Local role (ebgp, ibgp, ebgp-customer, ebgp-peer, ebgp-provider, ebgp-rs, ebgp-rs-client, ibgp-rr)")] string? localRole = null,
        [Description("Allow initiating connections (default: true)")] bool? connect = null,
        [Description("Listen for incoming connections (default: true)")] bool? listen = null,
        [Description("Remote peer is more than one hop away")] bool? multihop = null,
        [Description("Comma-separated template names to inherit from")] string? templates = null,
        [Description("BGP instance name")] string? instance = null,
        [Description("TCP MD5 authentication key")] string? tcpMd5Key = null,
        [Description("Create disabled (default: false)")] bool disabled = false,
        [Description("Comment")] string? comment = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/bgp/connection/add")
                .Attribute("name", name)
                .Attribute("remote.address", remoteAddress);

            if (remoteAs is not null) command.Attribute("remote.as", remoteAs);
            if (remotePort.HasValue) command.Attribute("remote.port", remotePort.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (localAddress is not null) command.Attribute("local.address", localAddress);
            if (localPort.HasValue) command.Attribute("local.port", localPort.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (localRole is not null) command.Attribute("local.role", localRole);
            if (connect.HasValue) command.Attribute("connect", connect.Value ? "yes" : "no");
            if (listen.HasValue) command.Attribute("listen", listen.Value ? "yes" : "no");
            if (multihop.HasValue) command.Attribute("multihop", multihop.Value ? "yes" : "no");
            if (templates is not null) command.Attribute("templates", templates);
            if (instance is not null) command.Attribute("instance", instance);
            if (tcpMd5Key is not null) command.Attribute("tcp-md5-key", tcpMd5Key);
            if (disabled) command.Attribute("disabled", "yes");
            if (comment is not null) command.Attribute("comment", comment);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                $"BGP connection added: {name} -> {remoteAddress}", result.ReturnValue);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool, Description("Remove a BGP connection")]
    public static async Task<string> RemoveBgpConnection(
        IRouterManager routerManager,
        [Description("Connection ID (e.g., '*1')")] string id,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/bgp/connection/remove").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"BGP connection removed (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool, Description("Modify an existing BGP connection")]
    public static async Task<string> SetBgpConnection(
        IRouterManager routerManager,
        [Description("Connection ID or name")] string id,
        [Description("Remote peer IP address")] string? remoteAddress = null,
        [Description("Remote AS number")] string? remoteAs = null,
        [Description("Local address")] string? localAddress = null,
        [Description("Local role (ebgp, ibgp, ebgp-customer, ebgp-peer, ebgp-provider, ebgp-rs, ebgp-rs-client, ibgp-rr)")] string? localRole = null,
        [Description("Allow initiating connections")] bool? connect = null,
        [Description("Listen for incoming connections")] bool? listen = null,
        [Description("Remote peer is more than one hop away")] bool? multihop = null,
        [Description("Comma-separated template names")] string? templates = null,
        [Description("BGP instance name")] string? instance = null,
        [Description("Enable/disable")] bool? disabled = null,
        [Description("Comment")] string? comment = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/bgp/connection/set").Id(id);

            if (remoteAddress is not null) command.Attribute("remote.address", remoteAddress);
            if (remoteAs is not null) command.Attribute("remote.as", remoteAs);
            if (localAddress is not null) command.Attribute("local.address", localAddress);
            if (localRole is not null) command.Attribute("local.role", localRole);
            if (connect.HasValue) command.Attribute("connect", connect.Value ? "yes" : "no");
            if (listen.HasValue) command.Attribute("listen", listen.Value ? "yes" : "no");
            if (multihop.HasValue) command.Attribute("multihop", multihop.Value ? "yes" : "no");
            if (templates is not null) command.Attribute("templates", templates);
            if (instance is not null) command.Attribute("instance", instance);
            if (disabled.HasValue) command.Attribute("disabled", disabled.Value ? "yes" : "no");
            if (comment is not null) command.Attribute("comment", comment);

            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"BGP connection updated (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool, Description("Enable a BGP connection")]
    public static async Task<string> EnableBgpConnection(
        IRouterManager routerManager,
        [Description("Connection ID")] string id,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/bgp/connection/enable").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"BGP connection enabled (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool, Description("Disable a BGP connection")]
    public static async Task<string> DisableBgpConnection(
        IRouterManager routerManager,
        [Description("Connection ID")] string id,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/bgp/connection/disable").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"BGP connection disabled (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
