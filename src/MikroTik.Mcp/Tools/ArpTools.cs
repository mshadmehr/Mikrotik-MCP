using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class ArpTools
{
    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List ARP table entries")]
    public static async Task<string> ListArp(
        IRouterManager routerManager,
        [Description("Filter by interface")] string? @interface = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/arp/print")
                .PropList(".id", "address", "mac-address", "interface", "dynamic", "complete", "comment");

            if (@interface is not null) command.Where("interface", @interface);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "ARP Table",
                ["address", "mac-address", "interface", "dynamic", "complete", "comment"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = false, OpenWorld = false), Description("Add a static ARP entry")]
    public static async Task<string> AddArpEntry(
        IRouterManager routerManager,
        [Description("IP address")] string address,
        [Description("MAC address")] string macAddress,
        [Description("Interface")] string @interface,
        [Description("Comment")] string? comment = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var inputError = InputValidator.ValidateAll(InputValidator.ValidateIpAddress(address, nameof(address)), InputValidator.ValidateMacAddress(macAddress, nameof(macAddress)));
        if (inputError is not null)
        {
            return ResponseFormatter.FormatError(inputError);
        }

        var validationError = InputValidator.ValidateTextLength(comment, nameof(comment));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/arp/add")
                .Attribute("address", address)
                .Attribute("mac-address", macAddress)
                .Attribute("interface", @interface);

            if (comment is not null) command.Attribute("comment", comment);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                $"ARP entry added: {address} -> {macAddress} on {@interface}", result.ReturnValue);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Remove an ARP entry")]
    public static async Task<string> RemoveArpEntry(
        IRouterManager routerManager,
        [Description("ARP entry ID")] string id,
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
            var command = new ApiCommand("/ip/arp/remove").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"ARP entry removed (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
