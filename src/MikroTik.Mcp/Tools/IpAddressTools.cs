using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class IpAddressTools
{
    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List all IP addresses configured on the router")]
    public static async Task<string> ListIpAddresses(
        IRouterManager routerManager,
        [Description("Filter by interface name")] string? @interface = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/address/print")
                .PropList(".id", "address", "network", "interface", "disabled", "comment");

            if (@interface is not null) command.Where("interface", @interface);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "IP Addresses",
                ["address", "network", "interface", "disabled", "comment"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = false, OpenWorld = false), Description("Add an IP address to an interface")]
    public static async Task<string> AddIpAddress(
        IRouterManager routerManager,
        [Description("IP address with prefix length (e.g., '192.168.1.1/24')")] string address,
        [Description("Interface to add the address to (e.g., 'ether1', 'bridge1')")] string @interface,
        [Description("Optional comment")] string? comment = null,
        [Description("Create in disabled state")] bool disabled = false,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var addressError = InputValidator.ValidateCidr(address, nameof(address));
        if (addressError is not null)
        {
            return ResponseFormatter.FormatError(addressError);
        }

        var validationError = InputValidator.ValidateTextLength(comment, nameof(comment));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/address/add")
                .Attribute("address", address)
                .Attribute("interface", @interface);

            if (comment is not null) command.Attribute("comment", comment);
            if (disabled) command.Attribute("disabled", "yes");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                $"IP address {address} added to {@interface}", result.ReturnValue);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Remove an IP address")]
    public static async Task<string> RemoveIpAddress(
        IRouterManager routerManager,
        [Description("Item ID (e.g., '*1') or the address string to find and remove")] string id,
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

            // If not an internal ID, look it up by address
            var actualId = id;
            if (!id.StartsWith('*'))
            {
                var findCmd = new ApiCommand("/ip/address/print")
                    .PropList(".id")
                    .Where("address", id);
                var found = await client.ExecuteAsync(findCmd).ConfigureAwait(false);
                if (found.Count == 0) return ResponseFormatter.FormatError($"IP address '{id}' not found.");
                actualId = found[0].GetValueOrDefault(".id", id);
            }

            var command = new ApiCommand("/ip/address/remove").Id(actualId);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"IP address removed (ID: {actualId})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Modify an existing IP address entry")]
    public static async Task<string> SetIpAddress(
        IRouterManager routerManager,
        [Description("Item ID (e.g., '*1') or current address to find")] string id,
        [Description("New address")] string? address = null,
        [Description("New interface")] string? @interface = null,
        [Description("New comment")] string? comment = null,
        [Description("Enable or disable")] bool? disabled = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var addressError = address is null ? null : InputValidator.ValidateCidr(address, nameof(address));
        if (addressError is not null)
        {
            return ResponseFormatter.FormatError(addressError);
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

            // Look up by address if not internal ID
            var actualId = id;
            if (!id.StartsWith('*'))
            {
                var findCmd = new ApiCommand("/ip/address/print")
                    .PropList(".id")
                    .Where("address", id);
                var found = await client.ExecuteAsync(findCmd).ConfigureAwait(false);
                if (found.Count == 0) return ResponseFormatter.FormatError($"IP address '{id}' not found.");
                actualId = found[0].GetValueOrDefault(".id", id);
            }

            var command = new ApiCommand("/ip/address/set").Id(actualId);
            if (address is not null) command.Attribute("address", address);
            if (@interface is not null) command.Attribute("interface", @interface);
            if (comment is not null) command.Attribute("comment", comment);
            if (disabled.HasValue) command.Attribute("disabled", disabled.Value ? "yes" : "no");

            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"IP address updated (ID: {actualId})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
