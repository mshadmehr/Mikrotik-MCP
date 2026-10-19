using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class OspfTools
{
    // --- OSPF Instances ---

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List OSPF instances")]
    public static async Task<string> ListOspfInstances(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/ospf/instance/print")
                .PropList(".id", "name", "version", "router-id", "vrf", "redistribute",
                    "originate-default", "in-filter", "out-filter-chain", "out-filter-select",
                    "disabled");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "OSPF Instances",
                ["name", "version", "router-id", "vrf", "redistribute",
                 "originate-default", "disabled"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = false, OpenWorld = false), Description("Add an OSPF instance")]
    public static async Task<string> AddOspfInstance(
        IRouterManager routerManager,
        [Description("Instance name")] string name,
        [Description("OSPF version: 2 (IPv4) or 3 (IPv6) — default: 2")] int? version = null,
        [Description("Router ID (IP address format)")] string? routerId = null,
        [Description("VRF name (default: main)")] string? vrf = null,
        [Description("Route types to redistribute (comma-separated: connected, static, bgp, rip, ospf, vpn, dhcp)")] string? redistribute = null,
        [Description("Default route distribution (never, always, if-installed)")] string? originateDefault = null,
        [Description("Input filter chain name")] string? inFilter = null,
        [Description("Output filter chain name")] string? outFilterChain = null,
        [Description("Output filter select chain name")] string? outFilterSelect = null,
        [Description("Comment")] string? comment = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var versionError = version is null ? null : InputValidator.ValidateOspfVersion(version.Value, nameof(version));
        if (versionError is not null)
        {
            return ResponseFormatter.FormatError(versionError);
        }

        var validationError = InputValidator.ValidateTextLength(comment, nameof(comment));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/ospf/instance/add")
                .Attribute("name", name);

            if (version.HasValue) command.Attribute("version", version.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (routerId is not null) command.Attribute("router-id", routerId);
            if (vrf is not null) command.Attribute("vrf", vrf);
            if (redistribute is not null) command.Attribute("redistribute", redistribute);
            if (originateDefault is not null) command.Attribute("originate-default", originateDefault);
            if (inFilter is not null) command.Attribute("in-filter", inFilter);
            if (outFilterChain is not null) command.Attribute("out-filter-chain", outFilterChain);
            if (outFilterSelect is not null) command.Attribute("out-filter-select", outFilterSelect);
            if (comment is not null) command.Attribute("comment", comment);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                $"OSPF instance added: {name}", result.ReturnValue);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Remove an OSPF instance")]
    public static async Task<string> RemoveOspfInstance(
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
            var command = new ApiCommand("/routing/ospf/instance/remove").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"OSPF instance removed (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = true, OpenWorld = false), Description("Enable an OSPF instance")]
    public static async Task<string> EnableOspfInstance(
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
            var command = new ApiCommand("/routing/ospf/instance/enable").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"OSPF instance enabled (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Disable an OSPF instance")]
    public static async Task<string> DisableOspfInstance(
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
            var command = new ApiCommand("/routing/ospf/instance/disable").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"OSPF instance disabled (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Modify an existing OSPF instance")]
    public static async Task<string> SetOspfInstance(
        IRouterManager routerManager,
        [Description("Instance ID or name")] string id,
        [Description("OSPF version: 2 or 3")] int? version = null,
        [Description("Router ID (IP address format)")] string? routerId = null,
        [Description("VRF name")] string? vrf = null,
        [Description("Route types to redistribute (comma-separated)")] string? redistribute = null,
        [Description("Default route distribution (never, always, if-installed)")] string? originateDefault = null,
        [Description("Input filter chain name")] string? inFilter = null,
        [Description("Output filter chain name")] string? outFilterChain = null,
        [Description("Output filter select chain name")] string? outFilterSelect = null,
        [Description("Comment")] string? comment = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var versionError = version is null ? null : InputValidator.ValidateOspfVersion(version.Value, nameof(version));
        if (versionError is not null)
        {
            return ResponseFormatter.FormatError(versionError);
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
            var command = new ApiCommand("/routing/ospf/instance/set").Id(id);

            if (version.HasValue) command.Attribute("version", version.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (routerId is not null) command.Attribute("router-id", routerId);
            if (vrf is not null) command.Attribute("vrf", vrf);
            if (redistribute is not null) command.Attribute("redistribute", redistribute);
            if (originateDefault is not null) command.Attribute("originate-default", originateDefault);
            if (inFilter is not null) command.Attribute("in-filter", inFilter);
            if (outFilterChain is not null) command.Attribute("out-filter-chain", outFilterChain);
            if (outFilterSelect is not null) command.Attribute("out-filter-select", outFilterSelect);
            if (comment is not null) command.Attribute("comment", comment);

            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"OSPF instance updated (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    // --- OSPF Areas ---

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List OSPF areas")]
    public static async Task<string> ListOspfAreas(
        IRouterManager routerManager,
        [Description("Filter by instance name")] string? instance = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/ospf/area/print")
                .PropList(".id", "name", "area-id", "instance", "type", "default-cost",
                    "no-summaries", "nssa-translate", "disabled");

            if (instance is not null) command.Where("instance", instance);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "OSPF Areas",
                ["name", "area-id", "instance", "type", "default-cost",
                 "no-summaries", "nssa-translate", "disabled"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = false, OpenWorld = false), Description("Add an OSPF area")]
    public static async Task<string> AddOspfArea(
        IRouterManager routerManager,
        [Description("Area name")] string name,
        [Description("Area ID (e.g., '0.0.0.0' for backbone)")] string areaId,
        [Description("OSPF instance name")] string instance,
        [Description("Area type (default, stub, nssa) — default: default")] string? type = null,
        [Description("Default cost for injected LSAs in stub/NSSA areas")] int? defaultCost = null,
        [Description("Block summary LSAs in stub area (totally stubby)")] bool? noSummaries = null,
        [Description("NSSA type-7 to type-5 translation (yes, no, candidate)")] string? nssaTranslate = null,
        [Description("Comment")] string? comment = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var areaError = InputValidator.ValidateOspfAreaId(areaId, nameof(areaId));
        if (areaError is not null)
        {
            return ResponseFormatter.FormatError(areaError);
        }

        var validationError = InputValidator.ValidateTextLength(comment, nameof(comment));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/ospf/area/add")
                .Attribute("name", name)
                .Attribute("area-id", areaId)
                .Attribute("instance", instance);

            if (type is not null) command.Attribute("type", type);
            if (defaultCost.HasValue) command.Attribute("default-cost", defaultCost.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (noSummaries.HasValue) command.Attribute("no-summaries", noSummaries.Value ? "yes" : "no");
            if (nssaTranslate is not null) command.Attribute("nssa-translate", nssaTranslate);
            if (comment is not null) command.Attribute("comment", comment);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                $"OSPF area added: {name} (area-id: {areaId})", result.ReturnValue);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Remove an OSPF area")]
    public static async Task<string> RemoveOspfArea(
        IRouterManager routerManager,
        [Description("Area ID (e.g., '*1')")] string id,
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
            var command = new ApiCommand("/routing/ospf/area/remove").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"OSPF area removed (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Modify an existing OSPF area")]
    public static async Task<string> SetOspfArea(
        IRouterManager routerManager,
        [Description("Area ID or name")] string id,
        [Description("Area type (default, stub, nssa)")] string? type = null,
        [Description("Default cost for injected LSAs")] int? defaultCost = null,
        [Description("Block summary LSAs")] bool? noSummaries = null,
        [Description("NSSA type-7 to type-5 translation (yes, no, candidate)")] string? nssaTranslate = null,
        [Description("Comment")] string? comment = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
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
            var command = new ApiCommand("/routing/ospf/area/set").Id(id);

            if (type is not null) command.Attribute("type", type);
            if (defaultCost.HasValue) command.Attribute("default-cost", defaultCost.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (noSummaries.HasValue) command.Attribute("no-summaries", noSummaries.Value ? "yes" : "no");
            if (nssaTranslate is not null) command.Attribute("nssa-translate", nssaTranslate);
            if (comment is not null) command.Attribute("comment", comment);

            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"OSPF area updated (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    // --- OSPF Area Ranges ---

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List OSPF area ranges (route summarization)")]
    public static async Task<string> ListOspfAreaRanges(
        IRouterManager routerManager,
        [Description("Filter by area name")] string? area = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/ospf/area/range/print")
                .PropList(".id", "prefix", "area", "advertise", "cost", "disabled");

            if (area is not null) command.Where("area", area);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "OSPF Area Ranges",
                ["prefix", "area", "advertise", "cost", "disabled"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = false, OpenWorld = false), Description("Add an OSPF area range for route summarization")]
    public static async Task<string> AddOspfAreaRange(
        IRouterManager routerManager,
        [Description("Network prefix (e.g., '10.0.0.0/16')")] string prefix,
        [Description("Area name")] string area,
        [Description("Advertise summary LSA (default: true)")] bool? advertise = null,
        [Description("Summary LSA cost")] int? cost = null,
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
            var command = new ApiCommand("/routing/ospf/area/range/add")
                .Attribute("prefix", prefix)
                .Attribute("area", area);

            if (advertise.HasValue) command.Attribute("advertise", advertise.Value ? "yes" : "no");
            if (cost.HasValue) command.Attribute("cost", cost.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (comment is not null) command.Attribute("comment", comment);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                $"OSPF area range added: {prefix} in area {area}", result.ReturnValue);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Remove an OSPF area range")]
    public static async Task<string> RemoveOspfAreaRange(
        IRouterManager routerManager,
        [Description("Range ID (e.g., '*1')")] string id,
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
            var command = new ApiCommand("/routing/ospf/area/range/remove").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"OSPF area range removed (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    // --- OSPF Interface Templates ---

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List OSPF interface templates")]
    public static async Task<string> ListOspfInterfaceTemplates(
        IRouterManager routerManager,
        [Description("Filter by area name")] string? area = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/ospf/interface-template/print")
                .PropList(".id", "interfaces", "networks", "area", "cost", "priority",
                    "hello-interval", "dead-interval", "retransmit-interval", "transmit-delay",
                    "type", "auth", "passive", "instance-id", "disabled");

            if (area is not null) command.Where("area", area);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "OSPF Interface Templates",
                ["interfaces", "networks", "area", "cost", "priority", "type",
                 "auth", "passive", "disabled"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = false, OpenWorld = false), Description("Add an OSPF interface template")]
    public static async Task<string> AddOspfInterfaceTemplate(
        IRouterManager routerManager,
        [Description("OSPF area name")] string area,
        [Description("Interface name(s) or interface list")] string? interfaces = null,
        [Description("Network prefix(es) to match")] string? networks = null,
        [Description("Interface cost metric (0-65535)")] int? cost = null,
        [Description("DR election priority (0-255, 0 = ineligible) — default: 128")] int? priority = null,
        [Description("Hello interval (default: 10s)")] string? helloInterval = null,
        [Description("Dead interval (default: 40s)")] string? deadInterval = null,
        [Description("Retransmit interval (default: 5s)")] string? retransmitInterval = null,
        [Description("Transmit delay (default: 1s)")] string? transmitDelay = null,
        [Description("Network type (broadcast, nbma, ptp, ptmp, ptp-unnumbered, virtual-link)")] string? type = null,
        [Description("Authentication method (simple, md5, sha1, sha256, sha384, sha512)")] string? auth = null,
        [Description("Authentication key ID")] int? authId = null,
        [Description("Authentication key")] string? authenticationKey = null,
        [Description("Passive interface (no OSPF traffic sent/received)")] bool? passive = null,
        [Description("OSPFv3 instance ID (0-255) — default: 0")] int? instanceId = null,
        [Description("Virtual link neighbor router ID")] string? vlinkNeighborId = null,
        [Description("Virtual link transit area")] string? vlinkTransitArea = null,
        [Description("Create disabled (default: false)")] bool disabled = false,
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
            var command = new ApiCommand("/routing/ospf/interface-template/add")
                .Attribute("area", area);

            ApplyInterfaceTemplateAttributes(command, interfaces, networks, cost, priority,
                helloInterval, deadInterval, retransmitInterval, transmitDelay,
                type, auth, authId, authenticationKey, passive, instanceId,
                vlinkNeighborId, vlinkTransitArea);
            if (disabled) command.Attribute("disabled", "yes");
            if (comment is not null) command.Attribute("comment", comment);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                $"OSPF interface template added for area {area}", result.ReturnValue);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Remove an OSPF interface template")]
    public static async Task<string> RemoveOspfInterfaceTemplate(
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
            var command = new ApiCommand("/routing/ospf/interface-template/remove").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"OSPF interface template removed (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Modify an existing OSPF interface template")]
    public static async Task<string> SetOspfInterfaceTemplate(
        IRouterManager routerManager,
        [Description("Template ID")] string id,
        [Description("Interface name(s) or interface list")] string? interfaces = null,
        [Description("Network prefix(es) to match")] string? networks = null,
        [Description("Interface cost metric (0-65535)")] int? cost = null,
        [Description("DR election priority (0-255)")] int? priority = null,
        [Description("Hello interval")] string? helloInterval = null,
        [Description("Dead interval")] string? deadInterval = null,
        [Description("Retransmit interval")] string? retransmitInterval = null,
        [Description("Transmit delay")] string? transmitDelay = null,
        [Description("Network type (broadcast, nbma, ptp, ptmp, ptp-unnumbered, virtual-link)")] string? type = null,
        [Description("Authentication method (simple, md5, sha1, sha256, sha384, sha512)")] string? auth = null,
        [Description("Authentication key ID")] int? authId = null,
        [Description("Authentication key")] string? authenticationKey = null,
        [Description("Passive interface")] bool? passive = null,
        [Description("OSPFv3 instance ID (0-255)")] int? instanceId = null,
        [Description("Virtual link neighbor router ID")] string? vlinkNeighborId = null,
        [Description("Virtual link transit area")] string? vlinkTransitArea = null,
        [Description("Enable/disable")] bool? disabled = null,
        [Description("Comment")] string? comment = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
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
            var command = new ApiCommand("/routing/ospf/interface-template/set").Id(id);

            ApplyInterfaceTemplateAttributes(command, interfaces, networks, cost, priority,
                helloInterval, deadInterval, retransmitInterval, transmitDelay,
                type, auth, authId, authenticationKey, passive, instanceId,
                vlinkNeighborId, vlinkTransitArea);
            if (disabled.HasValue) command.Attribute("disabled", disabled.Value ? "yes" : "no");
            if (comment is not null) command.Attribute("comment", comment);

            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"OSPF interface template updated (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = true, OpenWorld = false), Description("Enable an OSPF interface template")]
    public static async Task<string> EnableOspfInterfaceTemplate(
        IRouterManager routerManager,
        [Description("Template ID")] string id,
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
            var command = new ApiCommand("/routing/ospf/interface-template/enable").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"OSPF interface template enabled (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Disable an OSPF interface template")]
    public static async Task<string> DisableOspfInterfaceTemplate(
        IRouterManager routerManager,
        [Description("Template ID")] string id,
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
            var command = new ApiCommand("/routing/ospf/interface-template/disable").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"OSPF interface template disabled (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    private static void ApplyInterfaceTemplateAttributes(
        ApiCommand command,
        string? interfaces, string? networks, int? cost, int? priority,
        string? helloInterval, string? deadInterval, string? retransmitInterval, string? transmitDelay,
        string? type, string? auth, int? authId, string? authenticationKey,
        bool? passive, int? instanceId, string? vlinkNeighborId, string? vlinkTransitArea)
    {
        if (interfaces is not null) command.Attribute("interfaces", interfaces);
        if (networks is not null) command.Attribute("networks", networks);
        if (cost.HasValue) command.Attribute("cost", cost.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (priority.HasValue) command.Attribute("priority", priority.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (helloInterval is not null) command.Attribute("hello-interval", helloInterval);
        if (deadInterval is not null) command.Attribute("dead-interval", deadInterval);
        if (retransmitInterval is not null) command.Attribute("retransmit-interval", retransmitInterval);
        if (transmitDelay is not null) command.Attribute("transmit-delay", transmitDelay);
        if (type is not null) command.Attribute("type", type);
        if (auth is not null) command.Attribute("auth", auth);
        if (authId.HasValue) command.Attribute("auth-id", authId.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (authenticationKey is not null) command.Attribute("auth-key", authenticationKey);
        if (passive.HasValue) command.Attribute("passive", passive.Value ? "yes" : "no");
        if (instanceId.HasValue) command.Attribute("instance-id", instanceId.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (vlinkNeighborId is not null) command.Attribute("vlink-neighbor-id", vlinkNeighborId);
        if (vlinkTransitArea is not null) command.Attribute("vlink-transit-area", vlinkTransitArea);
    }

    // --- OSPF Monitoring (Read-Only) ---

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List active OSPF interfaces (read-only, matched from templates)")]
    public static async Task<string> ListOspfInterfaces(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/ospf/interface/print");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "OSPF Interfaces",
                ["interface", "area", "cost", "state", "priority", "type",
                 "dr", "bdr", "network-type"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List OSPF neighbors (read-only)")]
    public static async Task<string> ListOspfNeighbors(
        IRouterManager routerManager,
        [Description("Filter by instance name")] string? instance = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/ospf/neighbor/print")
                .PropList(".id", "address", "router-id", "instance", "area", "state",
                    "adjacency", "priority", "dr", "bdr", "state-changes",
                    "db-summaries", "ls-requests", "ls-retransmits");

            if (instance is not null) command.Where("instance", instance);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "OSPF Neighbors",
                ["address", "router-id", "instance", "area", "state", "adjacency",
                 "priority", "dr", "bdr", "state-changes"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List OSPF LSA database entries (read-only)")]
    public static async Task<string> ListOspfLsa(
        IRouterManager routerManager,
        [Description("Filter by instance name")] string? instance = null,
        [Description("Filter by LSA type")] string? type = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/ospf/lsa/print")
                .PropList(".id", "type", "id", "originator", "area", "instance",
                    "age", "sequence", "checksum", "self-originated", "flushing");

            if (instance is not null) command.Where("instance", instance);
            if (type is not null) command.Where("type", type);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "OSPF LSA Database",
                ["type", "id", "originator", "area", "instance", "age",
                 "sequence", "checksum", "self-originated"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    // --- OSPF Static Neighbors ---

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List OSPF static neighbors (for NBMA networks)")]
    public static async Task<string> ListOspfStaticNeighbors(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/ospf/static-neighbor/print")
                .PropList(".id", "address", "area", "poll-interval", "instance-id", "disabled");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "OSPF Static Neighbors",
                ["address", "area", "poll-interval", "instance-id", "disabled"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = false, OpenWorld = false), Description("Add an OSPF static neighbor")]
    public static async Task<string> AddOspfStaticNeighbor(
        IRouterManager routerManager,
        [Description("Neighbor IP address with interface (e.g., '10.0.0.2%ether1')")] string address,
        [Description("Area name")] string area,
        [Description("Hello interval for down neighbors (default: 2m)")] string? pollInterval = null,
        [Description("OSPFv3 instance ID (0-255)")] int? instanceId = null,
        [Description("Create disabled (default: false)")] bool disabled = false,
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
            var command = new ApiCommand("/routing/ospf/static-neighbor/add")
                .Attribute("address", address)
                .Attribute("area", area);

            if (pollInterval is not null) command.Attribute("poll-interval", pollInterval);
            if (instanceId.HasValue) command.Attribute("instance-id", instanceId.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (disabled) command.Attribute("disabled", "yes");
            if (comment is not null) command.Attribute("comment", comment);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                $"OSPF static neighbor added: {address} in area {area}", result.ReturnValue);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Remove an OSPF static neighbor")]
    public static async Task<string> RemoveOspfStaticNeighbor(
        IRouterManager routerManager,
        [Description("Neighbor ID (e.g., '*1')")] string id,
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
            var command = new ApiCommand("/routing/ospf/static-neighbor/remove").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"OSPF static neighbor removed (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
