using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class FirewallAddressListTools
{
    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List firewall address list entries")]
    public static async Task<string> ListFirewallAddressList(
        IRouterManager routerManager,
        [Description("Filter by list name")] string? list = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/firewall/address-list/print")
                .PropList(".id", "list", "address", "timeout", "creation-time", "dynamic", "disabled", "comment");

            if (list is not null) command.Where("list", list);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "Firewall Address List",
                ["list", "address", "timeout", "creation-time", "dynamic", "disabled", "comment"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = false, OpenWorld = false), Description("Add an entry to a firewall address list")]
    public static async Task<string> AddFirewallAddressListEntry(
        IRouterManager routerManager,
        [Description("Address list name")] string list,
        [Description("IP address or subnet")] string address,
        [Description("Auto-remove timeout (e.g., '1d', '12h', '30m')")] string? timeout = null,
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
            var command = new ApiCommand("/ip/firewall/address-list/add")
                .Attribute("list", list)
                .Attribute("address", address);

            if (timeout is not null) command.Attribute("timeout", timeout);
            if (comment is not null) command.Attribute("comment", comment);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                $"Address list entry added: list={list} address={address}", result.ReturnValue);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Remove an entry from a firewall address list")]
    public static async Task<string> RemoveFirewallAddressListEntry(
        IRouterManager routerManager,
        [Description("Entry ID (e.g., '*1')")] string id,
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
            var command = new ApiCommand("/ip/firewall/address-list/remove").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"Address list entry removed (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
