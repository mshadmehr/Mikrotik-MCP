using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class FirewallMangleTools
{
    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List firewall mangle rules")]
    public static async Task<string> ListFirewallMangleRules(
        IRouterManager routerManager,
        [Description("Filter by chain (prerouting, input, forward, output, postrouting)")] string? chain = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/firewall/mangle/print")
                .PropList(".id", "chain", "action", "src-address", "dst-address", "protocol",
                    "dst-port", "new-connection-mark", "new-packet-mark", "new-routing-mark",
                    "passthrough", "comment", "disabled", "bytes", "packets");

            if (chain is not null) command.Where("chain", chain);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "Firewall Mangle Rules",
                ["chain", "action", "src-address", "dst-address", "protocol", "dst-port",
                 "new-connection-mark", "new-packet-mark", "new-routing-mark",
                 "passthrough", "disabled", "bytes", "packets", "comment"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = false, OpenWorld = false), Description("Add a firewall mangle rule")]
    public static async Task<string> AddFirewallMangleRule(
        IRouterManager routerManager,
        [Description("Chain (prerouting, input, forward, output, postrouting)")] string chain,
        [Description("Action (accept, mark-connection, mark-packet, mark-routing, passthrough, log, jump, return)")] string action,
        [Description("Source address/subnet")] string? srcAddress = null,
        [Description("Destination address/subnet")] string? dstAddress = null,
        [Description("Protocol (tcp, udp, icmp, etc.)")] string? protocol = null,
        [Description("Destination port(s)")] string? dstPort = null,
        [Description("Source port(s)")] string? srcPort = null,
        [Description("Input interface")] string? inInterface = null,
        [Description("Output interface")] string? outInterface = null,
        [Description("Match connection mark")] string? connectionMark = null,
        [Description("Match packet mark")] string? packetMark = null,
        [Description("Match routing mark")] string? routingMark = null,
        [Description("Set new connection mark")] string? newConnectionMark = null,
        [Description("Set new packet mark")] string? newPacketMark = null,
        [Description("Set new routing mark")] string? newRoutingMark = null,
        [Description("Pass to next rule (default: true)")] bool passthrough = true,
        [Description("Rule comment")] string? comment = null,
        [Description("Create in disabled state")] bool disabled = false,
        [Description("Place before this rule ID")] string? placeBefore = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var validationError = InputValidator.ValidateAll(
            InputValidator.ValidateFirewallChain(chain, nameof(chain)),
            InputValidator.ValidateTextLength(comment, nameof(comment)),
            action.ToUpperInvariant() switch
            {
                "MARK-CONNECTION" when string.IsNullOrWhiteSpace(newConnectionMark) =>
                    "action 'mark-connection' requires newConnectionMark.",
                "MARK-PACKET" when string.IsNullOrWhiteSpace(newPacketMark) =>
                    "action 'mark-packet' requires newPacketMark.",
                "MARK-ROUTING" when string.IsNullOrWhiteSpace(newRoutingMark) =>
                    "action 'mark-routing' requires newRoutingMark.",
                _ => null,
            });
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/firewall/mangle/add")
                .Attribute("chain", chain)
                .Attribute("action", action);

            if (srcAddress is not null) command.Attribute("src-address", srcAddress);
            if (dstAddress is not null) command.Attribute("dst-address", dstAddress);
            if (protocol is not null) command.Attribute("protocol", protocol);
            if (dstPort is not null) command.Attribute("dst-port", dstPort);
            if (srcPort is not null) command.Attribute("src-port", srcPort);
            if (inInterface is not null) command.Attribute("in-interface", inInterface);
            if (outInterface is not null) command.Attribute("out-interface", outInterface);
            if (connectionMark is not null) command.Attribute("connection-mark", connectionMark);
            if (packetMark is not null) command.Attribute("packet-mark", packetMark);
            if (routingMark is not null) command.Attribute("routing-mark", routingMark);
            if (newConnectionMark is not null) command.Attribute("new-connection-mark", newConnectionMark);
            if (newPacketMark is not null) command.Attribute("new-packet-mark", newPacketMark);
            if (newRoutingMark is not null) command.Attribute("new-routing-mark", newRoutingMark);
            if (!passthrough) command.Attribute("passthrough", "no");
            if (comment is not null) command.Attribute("comment", comment);
            if (disabled) command.Attribute("disabled", "yes");
            if (placeBefore is not null) command.Attribute("place-before", placeBefore);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                $"Mangle rule added: chain={chain} action={action}", result.ReturnValue);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Remove a firewall mangle rule")]
    public static async Task<string> RemoveFirewallMangleRule(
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
            var command = new ApiCommand("/ip/firewall/mangle/remove").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"Mangle rule removed (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = true, OpenWorld = false), Description("Enable a firewall mangle rule")]
    public static async Task<string> EnableFirewallMangleRule(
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
            var command = new ApiCommand("/ip/firewall/mangle/enable").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"Mangle rule enabled (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Disable a firewall mangle rule")]
    public static async Task<string> DisableFirewallMangleRule(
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
            var command = new ApiCommand("/ip/firewall/mangle/disable").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"Mangle rule disabled (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = false, OpenWorld = false), Description("Move a firewall mangle rule to a different position")]
    public static async Task<string> MoveFirewallMangleRule(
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
            var command = new ApiCommand("/ip/firewall/mangle/move").Id(id);
            if (destination is not null) command.Attribute("destination", destination);

            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                destination is not null
                    ? $"Mangle rule {id} moved before {destination}"
                    : $"Mangle rule {id} moved to end");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
