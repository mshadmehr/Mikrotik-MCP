using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class FirewallTools
{
    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List firewall filter rules")]
    public static async Task<string> ListFirewallFilterRules(
        IRouterManager routerManager,
        [Description("Filter by chain (input, forward, output)")] string? chain = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/firewall/filter/print")
                .PropList(".id", "chain", "action", "src-address", "dst-address", "protocol",
                    "dst-port", "in-interface", "out-interface", "comment", "disabled", "bytes", "packets");

            if (chain is not null) command.Where("chain", chain);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "Firewall Filter Rules",
                ["chain", "action", "src-address", "dst-address", "protocol", "dst-port",
                 "in-interface", "out-interface", "disabled", "bytes", "packets", "comment"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = false, OpenWorld = false), Description("Add a firewall filter rule")]
    public static async Task<string> AddFirewallFilterRule(
        IRouterManager routerManager,
        [Description("Chain (input, forward, output)")] string chain,
        [Description("Action (accept, drop, reject, log, etc.)")] string action,
        [Description("Source address/subnet")] string? srcAddress = null,
        [Description("Destination address/subnet")] string? dstAddress = null,
        [Description("Protocol (tcp, udp, icmp, etc.)")] string? protocol = null,
        [Description("Destination port(s)")] string? dstPort = null,
        [Description("Source port(s)")] string? srcPort = null,
        [Description("Input interface")] string? inInterface = null,
        [Description("Output interface")] string? outInterface = null,
        [Description("Rule comment")] string? comment = null,
        [Description("Create in disabled state")] bool disabled = false,
        [Description("Place before this rule ID")] string? placeBefore = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var validationError = InputValidator.ValidateAll(
            InputValidator.ValidateFirewallChain(chain, nameof(chain)),
            InputValidator.ValidateTextLength(comment, nameof(comment)));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/firewall/filter/add")
                .Attribute("chain", chain)
                .Attribute("action", action);

            if (srcAddress is not null) command.Attribute("src-address", srcAddress);
            if (dstAddress is not null) command.Attribute("dst-address", dstAddress);
            if (protocol is not null) command.Attribute("protocol", protocol);
            if (dstPort is not null) command.Attribute("dst-port", dstPort);
            if (srcPort is not null) command.Attribute("src-port", srcPort);
            if (inInterface is not null) command.Attribute("in-interface", inInterface);
            if (outInterface is not null) command.Attribute("out-interface", outInterface);
            if (comment is not null) command.Attribute("comment", comment);
            if (disabled) command.Attribute("disabled", "yes");
            if (placeBefore is not null) command.Attribute("place-before", placeBefore);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                $"Firewall filter rule added: chain={chain} action={action}", result.ReturnValue);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Remove a firewall filter rule")]
    public static async Task<string> RemoveFirewallFilterRule(
        IRouterManager routerManager,
        [Description("Rule ID (e.g., '*1')")] string id,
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
            var command = new ApiCommand("/ip/firewall/filter/remove").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"Firewall filter rule removed (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = true, OpenWorld = false), Description("Enable a firewall filter rule")]
    public static async Task<string> EnableFirewallRule(
        IRouterManager routerManager,
        [Description("Rule ID")] string id,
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
            var command = new ApiCommand("/ip/firewall/filter/enable").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"Firewall rule enabled (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Disable a firewall filter rule")]
    public static async Task<string> DisableFirewallRule(
        IRouterManager routerManager,
        [Description("Rule ID")] string id,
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
            var command = new ApiCommand("/ip/firewall/filter/disable").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"Firewall rule disabled (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = false, OpenWorld = false), Description("Move a firewall rule to a different position")]
    public static async Task<string> MoveFirewallRule(
        IRouterManager routerManager,
        [Description("Rule ID to move")] string id,
        [Description("Rule ID to place before (omit to move to end)")] string? destination = null,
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
            var command = new ApiCommand("/ip/firewall/filter/move").Id(id);
            if (destination is not null) command.Attribute("destination", destination);

            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                destination is not null
                    ? $"Firewall rule {id} moved before {destination}"
                    : $"Firewall rule {id} moved to end");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List NAT rules")]
    public static async Task<string> ListFirewallNatRules(
        IRouterManager routerManager,
        [Description("Filter by chain (srcnat, dstnat)")] string? chain = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/firewall/nat/print")
                .PropList(".id", "chain", "action", "src-address", "dst-address", "protocol",
                    "dst-port", "to-addresses", "to-ports", "in-interface", "out-interface",
                    "comment", "disabled");

            if (chain is not null) command.Where("chain", chain);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "NAT Rules",
                ["chain", "action", "src-address", "dst-address", "protocol", "dst-port",
                 "to-addresses", "to-ports", "disabled", "comment"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = false, OpenWorld = false), Description("Add a NAT rule")]
    public static async Task<string> AddFirewallNatRule(
        IRouterManager routerManager,
        [Description("Chain (srcnat, dstnat)")] string chain,
        [Description("Action (masquerade, dst-nat, src-nat, etc.)")] string action,
        [Description("Source address")] string? srcAddress = null,
        [Description("Destination address")] string? dstAddress = null,
        [Description("Protocol")] string? protocol = null,
        [Description("Destination port")] string? dstPort = null,
        [Description("NAT to-addresses")] string? toAddresses = null,
        [Description("NAT to-ports")] string? toPorts = null,
        [Description("Input interface")] string? inInterface = null,
        [Description("Output interface")] string? outInterface = null,
        [Description("Comment")] string? comment = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var validationError = InputValidator.ValidateAll(
            InputValidator.ValidateFirewallChain(chain, nameof(chain)),
            InputValidator.ValidateTextLength(comment, nameof(comment)));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/firewall/nat/add")
                .Attribute("chain", chain)
                .Attribute("action", action);

            if (srcAddress is not null) command.Attribute("src-address", srcAddress);
            if (dstAddress is not null) command.Attribute("dst-address", dstAddress);
            if (protocol is not null) command.Attribute("protocol", protocol);
            if (dstPort is not null) command.Attribute("dst-port", dstPort);
            if (toAddresses is not null) command.Attribute("to-addresses", toAddresses);
            if (toPorts is not null) command.Attribute("to-ports", toPorts);
            if (inInterface is not null) command.Attribute("in-interface", inInterface);
            if (outInterface is not null) command.Attribute("out-interface", outInterface);
            if (comment is not null) command.Attribute("comment", comment);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                $"NAT rule added: chain={chain} action={action}", result.ReturnValue);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Remove a NAT rule")]
    public static async Task<string> RemoveFirewallNatRule(
        IRouterManager routerManager,
        [Description("Rule ID")] string id,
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
            var command = new ApiCommand("/ip/firewall/nat/remove").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"NAT rule removed (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List active connection tracking entries")]
    public static async Task<string> ListFirewallConnections(
        IRouterManager routerManager,
        [Description("Filter by protocol")] string? protocol = null,
        [Description("Filter by source address")] string? srcAddress = null,
        [Description("Filter by destination address")] string? dstAddress = null,
        [Description("Max entries to return, at least 1 (default: 50)")] int limit = 50,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var validationError = InputValidator.ValidateLimit(limit, nameof(limit));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/firewall/connection/print")
                .PropList("protocol", "src-address", "dst-address", "reply-src-address",
                    "reply-dst-address", "tcp-state", "timeout");

            if (protocol is not null) command.Where("protocol", protocol);
            if (srcAddress is not null) command.Where("src-address", srcAddress);
            if (dstAddress is not null) command.Where("dst-address", dstAddress);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            var items = result.ToList();
            if (items.Count > limit) items = items.Take(limit).ToList();

            return ResponseFormatter.FormatTable(items, $"Active Connections (showing {items.Count})",
                ["protocol", "src-address", "dst-address", "tcp-state", "timeout"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
