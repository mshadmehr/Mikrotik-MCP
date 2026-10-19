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

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List BGP instances")]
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

    [McpServerTool(Destructive = false, Idempotent = false, OpenWorld = false), Description("Add a BGP instance")]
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
        var asError = InputValidator.ValidateAsNumber(asNumber, nameof(asNumber));
        if (asError is not null)
        {
            return ResponseFormatter.FormatError(asError);
        }

        var validationError = InputValidator.ValidateTextLength(comment, nameof(comment));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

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

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Remove a BGP instance")]
    public static async Task<string> RemoveBgpInstance(
        IRouterManager routerManager,
        [Description("Instance ID (e.g., '*1')")] string id,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var validationError = InputValidator.ValidateId(id, nameof(id));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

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

    [McpServerTool(Destructive = false, Idempotent = true, OpenWorld = false), Description("Enable a BGP instance")]
    public static async Task<string> EnableBgpInstance(
        IRouterManager routerManager,
        [Description("Instance ID")] string id,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var validationError = InputValidator.ValidateId(id, nameof(id));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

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

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Disable a BGP instance")]
    public static async Task<string> DisableBgpInstance(
        IRouterManager routerManager,
        [Description("Instance ID")] string id,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var validationError = InputValidator.ValidateId(id, nameof(id));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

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

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Modify an existing BGP instance")]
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
        var asError = string.IsNullOrWhiteSpace(asNumber) ? null : InputValidator.ValidateAsNumber(asNumber, nameof(asNumber));
        if (asError is not null)
        {
            return ResponseFormatter.FormatError(asError);
        }

        var validationError = InputValidator.ValidateAll(
            InputValidator.ValidateId(id, nameof(id)),
            InputValidator.ValidateTextLength(comment, nameof(comment)));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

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

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List BGP connections (outgoing and incoming connection templates)")]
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

    [McpServerTool(Destructive = false, Idempotent = false, OpenWorld = false), Description("Add a BGP connection")]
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
        var asError = string.IsNullOrWhiteSpace(remoteAs) ? null : InputValidator.ValidateAsNumber(remoteAs, nameof(remoteAs));
        if (asError is not null)
        {
            return ResponseFormatter.FormatError(asError);
        }

        var validationError = InputValidator.ValidateTextLength(comment, nameof(comment));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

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

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Remove a BGP connection")]
    public static async Task<string> RemoveBgpConnection(
        IRouterManager routerManager,
        [Description("Connection ID (e.g., '*1')")] string id,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var validationError = InputValidator.ValidateId(id, nameof(id));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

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

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Modify an existing BGP connection")]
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
        var asError = string.IsNullOrWhiteSpace(remoteAs) ? null : InputValidator.ValidateAsNumber(remoteAs, nameof(remoteAs));
        if (asError is not null)
        {
            return ResponseFormatter.FormatError(asError);
        }

        var validationError = InputValidator.ValidateAll(
            InputValidator.ValidateId(id, nameof(id)),
            InputValidator.ValidateTextLength(comment, nameof(comment)));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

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

    [McpServerTool(Destructive = false, Idempotent = true, OpenWorld = false), Description("Enable a BGP connection")]
    public static async Task<string> EnableBgpConnection(
        IRouterManager routerManager,
        [Description("Connection ID")] string id,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var validationError = InputValidator.ValidateId(id, nameof(id));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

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

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Disable a BGP connection")]
    public static async Task<string> DisableBgpConnection(
        IRouterManager routerManager,
        [Description("Connection ID")] string id,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var validationError = InputValidator.ValidateId(id, nameof(id));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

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

    // --- BGP Templates ---

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List BGP templates (protocol configuration inherited by connections)")]
    public static async Task<string> ListBgpTemplates(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/bgp/template/print")
                .PropList(".id", "name", "afi", "as", "hold-time", "keepalive-time",
                    "multihop", "nexthop-choice", "use-bfd",
                    "input.filter", "input.allow-as",
                    "output.filter-chain", "output.network", "output.redistribute",
                    "output.default-originate", "output.as-override", "output.remove-private-as",
                    "vrf", "routing-table", "disabled");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "BGP Templates",
                ["name", "afi", "as", "hold-time", "keepalive-time", "multihop",
                 "nexthop-choice", "use-bfd", "output.redistribute",
                 "output.default-originate", "vrf", "disabled"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = false, OpenWorld = false), Description("Add a BGP template")]
    public static async Task<string> AddBgpTemplate(
        IRouterManager routerManager,
        [Description("Template name")] string name,
        [Description("Address families (comma-separated: ip, ipv6, l2vpn, vpnv4, vpnv6, evpn)")] string? afi = null,
        [Description("AS number (overrides instance)")] string? asNumber = null,
        [Description("Hold time (e.g., '3m', '30s') — default: 3m")] string? holdTime = null,
        [Description("Keepalive interval")] string? keepaliveTime = null,
        [Description("Multi-hop (default: false)")] bool? multihop = null,
        [Description("Next-hop selection (default, force-self, propagate)")] string? nexthopChoice = null,
        [Description("Enable BFD (default: false)")] bool? useBfd = null,
        [Description("Input routing filter chain name")] string? inputFilter = null,
        [Description("Times to allow own AS in AS-PATH (0-10)")] int? inputAllowAs = null,
        [Description("Output routing filter chain name")] string? outputFilterChain = null,
        [Description("Output routing select chain name")] string? outputFilterSelect = null,
        [Description("Address list name for local network advertisement")] string? outputNetwork = null,
        [Description("Route types to redistribute (comma-separated: connected, static, ospf, rip, bgp, vpn, dhcp)")] string? outputRedistribute = null,
        [Description("Default route distribution (never, always, if-installed)")] string? outputDefaultOriginate = null,
        [Description("Replace remote AS in AS-PATH")] bool? outputAsOverride = null,
        [Description("Remove private AS from AS-PATH")] bool? outputRemovePrivateAs = null,
        [Description("VRF name")] string? vrf = null,
        [Description("Routing table name")] string? routingTable = null,
        [Description("Create disabled (default: false)")] bool disabled = false,
        [Description("Comment")] string? comment = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var asError = string.IsNullOrWhiteSpace(asNumber) ? null : InputValidator.ValidateAsNumber(asNumber, nameof(asNumber));
        if (asError is not null)
        {
            return ResponseFormatter.FormatError(asError);
        }

        var validationError = InputValidator.ValidateTextLength(comment, nameof(comment));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/bgp/template/add")
                .Attribute("name", name);

            ApplyTemplateAttributes(command, afi, asNumber, holdTime, keepaliveTime,
                multihop, nexthopChoice, useBfd, inputFilter, inputAllowAs,
                outputFilterChain, outputFilterSelect, outputNetwork, outputRedistribute,
                outputDefaultOriginate, outputAsOverride, outputRemovePrivateAs,
                vrf, routingTable);
            if (disabled) command.Attribute("disabled", "yes");
            if (comment is not null) command.Attribute("comment", comment);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                $"BGP template added: {name}", result.ReturnValue);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Remove a BGP template")]
    public static async Task<string> RemoveBgpTemplate(
        IRouterManager routerManager,
        [Description("Template ID (e.g., '*1')")] string id,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var validationError = InputValidator.ValidateId(id, nameof(id));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/bgp/template/remove").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"BGP template removed (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Modify an existing BGP template")]
    public static async Task<string> SetBgpTemplate(
        IRouterManager routerManager,
        [Description("Template ID or name")] string id,
        [Description("Address families (comma-separated: ip, ipv6, l2vpn, vpnv4, vpnv6, evpn)")] string? afi = null,
        [Description("AS number (overrides instance)")] string? asNumber = null,
        [Description("Hold time (e.g., '3m', '30s')")] string? holdTime = null,
        [Description("Keepalive interval")] string? keepaliveTime = null,
        [Description("Multi-hop")] bool? multihop = null,
        [Description("Next-hop selection (default, force-self, propagate)")] string? nexthopChoice = null,
        [Description("Enable BFD")] bool? useBfd = null,
        [Description("Input routing filter chain name")] string? inputFilter = null,
        [Description("Times to allow own AS in AS-PATH (0-10)")] int? inputAllowAs = null,
        [Description("Output routing filter chain name")] string? outputFilterChain = null,
        [Description("Output routing select chain name")] string? outputFilterSelect = null,
        [Description("Address list name for local network advertisement")] string? outputNetwork = null,
        [Description("Route types to redistribute (comma-separated)")] string? outputRedistribute = null,
        [Description("Default route distribution (never, always, if-installed)")] string? outputDefaultOriginate = null,
        [Description("Replace remote AS in AS-PATH")] bool? outputAsOverride = null,
        [Description("Remove private AS from AS-PATH")] bool? outputRemovePrivateAs = null,
        [Description("VRF name")] string? vrf = null,
        [Description("Routing table name")] string? routingTable = null,
        [Description("Enable/disable")] bool? disabled = null,
        [Description("Comment")] string? comment = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var asError = string.IsNullOrWhiteSpace(asNumber) ? null : InputValidator.ValidateAsNumber(asNumber, nameof(asNumber));
        if (asError is not null)
        {
            return ResponseFormatter.FormatError(asError);
        }

        var validationError = InputValidator.ValidateAll(
            InputValidator.ValidateId(id, nameof(id)),
            InputValidator.ValidateTextLength(comment, nameof(comment)));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/bgp/template/set").Id(id);

            ApplyTemplateAttributes(command, afi, asNumber, holdTime, keepaliveTime,
                multihop, nexthopChoice, useBfd, inputFilter, inputAllowAs,
                outputFilterChain, outputFilterSelect, outputNetwork, outputRedistribute,
                outputDefaultOriginate, outputAsOverride, outputRemovePrivateAs,
                vrf, routingTable);
            if (disabled.HasValue) command.Attribute("disabled", disabled.Value ? "yes" : "no");
            if (comment is not null) command.Attribute("comment", comment);

            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"BGP template updated (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    private static void ApplyTemplateAttributes(
        ApiCommand command,
        string? afi, string? asNumber, string? holdTime, string? keepaliveTime,
        bool? multihop, string? nexthopChoice, bool? useBfd,
        string? inputFilter, int? inputAllowAs,
        string? outputFilterChain, string? outputFilterSelect,
        string? outputNetwork, string? outputRedistribute,
        string? outputDefaultOriginate, bool? outputAsOverride,
        bool? outputRemovePrivateAs, string? vrf, string? routingTable)
    {
        if (afi is not null) command.Attribute("afi", afi);
        if (asNumber is not null) command.Attribute("as", asNumber);
        if (holdTime is not null) command.Attribute("hold-time", holdTime);
        if (keepaliveTime is not null) command.Attribute("keepalive-time", keepaliveTime);
        if (multihop.HasValue) command.Attribute("multihop", multihop.Value ? "yes" : "no");
        if (nexthopChoice is not null) command.Attribute("nexthop-choice", nexthopChoice);
        if (useBfd.HasValue) command.Attribute("use-bfd", useBfd.Value ? "yes" : "no");
        if (inputFilter is not null) command.Attribute("input.filter", inputFilter);
        if (inputAllowAs.HasValue) command.Attribute("input.allow-as", inputAllowAs.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (outputFilterChain is not null) command.Attribute("output.filter-chain", outputFilterChain);
        if (outputFilterSelect is not null) command.Attribute("output.filter-select", outputFilterSelect);
        if (outputNetwork is not null) command.Attribute("output.network", outputNetwork);
        if (outputRedistribute is not null) command.Attribute("output.redistribute", outputRedistribute);
        if (outputDefaultOriginate is not null) command.Attribute("output.default-originate", outputDefaultOriginate);
        if (outputAsOverride.HasValue) command.Attribute("output.as-override", outputAsOverride.Value ? "yes" : "no");
        if (outputRemovePrivateAs.HasValue) command.Attribute("output.remove-private-as", outputRemovePrivateAs.Value ? "yes" : "no");
        if (vrf is not null) command.Attribute("vrf", vrf);
        if (routingTable is not null) command.Attribute("routing-table", routingTable);
    }

    // --- BGP Sessions (read-only) ---

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List active BGP sessions (read-only)")]
    public static async Task<string> ListBgpSessions(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/bgp/session/print");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "BGP Sessions",
                ["name", "remote.address", "remote.as", "local.address", "local.role",
                 "established", "uptime", "hold-time", "keepalive-time",
                 "prefix-count", "updates-received", "updates-sent", "withdraws-received", "withdraws-sent"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    // --- BGP RPKI ---

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List RPKI (Resource Public Key Infrastructure) server configurations")]
    public static async Task<string> ListBgpRpki(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/rpki/print");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "BGP RPKI Servers",
                ["group", "address", "port", "refresh-interval", "disabled"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = false, OpenWorld = false), Description("Add an RPKI server configuration")]
    public static async Task<string> AddBgpRpki(
        IRouterManager routerManager,
        [Description("RPKI group name")] string group,
        [Description("RTR server IP address")] string address,
        [Description("RTR server port (default: 8282)")] int? port = null,
        [Description("Refresh interval in seconds (default: 20)")] int? refreshInterval = null,
        [Description("Comment")] string? comment = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var validationError = InputValidator.ValidateTextLength(comment, nameof(comment));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/rpki/add")
                .Attribute("group", group)
                .Attribute("address", address);

            if (port.HasValue) command.Attribute("port", port.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (refreshInterval.HasValue) command.Attribute("refresh-interval", refreshInterval.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (comment is not null) command.Attribute("comment", comment);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                $"RPKI server added: {group} ({address})", result.ReturnValue);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Remove an RPKI server configuration")]
    public static async Task<string> RemoveBgpRpki(
        IRouterManager routerManager,
        [Description("RPKI entry ID (e.g., '*1')")] string id,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var validationError = InputValidator.ValidateId(id, nameof(id));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/rpki/remove").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"RPKI server removed (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
