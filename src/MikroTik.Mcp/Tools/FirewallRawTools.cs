using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class FirewallRawTools
{
    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List firewall raw rules (pre-connection tracking)")]
    public static async Task<string> ListFirewallRawRules(
        IRouterManager routerManager,
        [Description("Filter by chain (prerouting, output)")] string? chain = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/firewall/raw/print")
                .PropList(".id", "chain", "action", "src-address", "dst-address", "protocol",
                    "dst-port", "src-port", "in-interface", "out-interface",
                    "comment", "disabled", "bytes", "packets");

            if (chain is not null) command.Where("chain", chain);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "Firewall Raw Rules",
                ["chain", "action", "src-address", "dst-address", "protocol", "dst-port",
                 "in-interface", "out-interface", "disabled", "bytes", "packets", "comment"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = false, OpenWorld = false), Description("Add a firewall raw rule (pre-connection tracking)")]
    public static async Task<string> AddFirewallRawRule(
        IRouterManager routerManager,
        [Description("Chain (prerouting, output)")] string chain,
        [Description("Action (accept, drop, notrack, jump, log, return)")] string action,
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
            var command = new ApiCommand("/ip/firewall/raw/add")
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
                $"Raw rule added: chain={chain} action={action}", result.ReturnValue);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Remove a firewall raw rule")]
    public static async Task<string> RemoveFirewallRawRule(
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
            var command = new ApiCommand("/ip/firewall/raw/remove").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"Raw rule removed (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = true, OpenWorld = false), Description("Enable a firewall raw rule")]
    public static async Task<string> EnableFirewallRawRule(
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
            var command = new ApiCommand("/ip/firewall/raw/enable").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"Raw rule enabled (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Disable a firewall raw rule")]
    public static async Task<string> DisableFirewallRawRule(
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
            var command = new ApiCommand("/ip/firewall/raw/disable").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"Raw rule disabled (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = false, OpenWorld = false), Description("Move a firewall raw rule to a different position")]
    public static async Task<string> MoveFirewallRawRule(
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
            var command = new ApiCommand("/ip/firewall/raw/move").Id(id);
            if (destination is not null) command.Attribute("destination", destination);

            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                destination is not null
                    ? $"Raw rule {id} moved before {destination}"
                    : $"Raw rule {id} moved to end");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
