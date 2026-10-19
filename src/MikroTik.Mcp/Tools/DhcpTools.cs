using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class DhcpTools
{
    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List DHCP leases")]
    public static async Task<string> ListDhcpLeases(
        IRouterManager routerManager,
        [Description("Filter by DHCP server name")] string? server = null,
        [Description("Filter by status (bound, waiting, offered)")] string? status = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/dhcp-server/lease/print")
                .PropList(".id", "address", "mac-address", "host-name", "server", "status",
                    "expires-after", "comment");

            if (server is not null) command.Where("server", server);
            if (status is not null) command.Where("status", status);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "DHCP Leases",
                ["address", "mac-address", "host-name", "server", "status", "expires-after", "comment"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = false, OpenWorld = false), Description("Add a static DHCP lease")]
    public static async Task<string> AddDhcpLease(
        IRouterManager routerManager,
        [Description("IP address to assign")] string address,
        [Description("Client MAC address")] string macAddress,
        [Description("DHCP server name")] string? server = null,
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
            var command = new ApiCommand("/ip/dhcp-server/lease/add")
                .Attribute("address", address)
                .Attribute("mac-address", macAddress);

            if (server is not null) command.Attribute("server", server);
            if (comment is not null) command.Attribute("comment", comment);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                $"DHCP lease added: {address} -> {macAddress}", result.ReturnValue);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Remove a DHCP lease")]
    public static async Task<string> RemoveDhcpLease(
        IRouterManager routerManager,
        [Description("Lease ID")] string id,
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
            var command = new ApiCommand("/ip/dhcp-server/lease/remove").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"DHCP lease removed (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List DHCP server configurations")]
    public static async Task<string> ListDhcpServers(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/dhcp-server/print")
                .PropList(".id", "name", "interface", "address-pool", "lease-time", "disabled");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "DHCP Servers",
                ["name", "interface", "address-pool", "lease-time", "disabled"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List DHCP network configurations (gateway, DNS, domain)")]
    public static async Task<string> ListDhcpNetworks(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/dhcp-server/network/print")
                .PropList(".id", "address", "gateway", "dns-server", "domain", "comment");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "DHCP Networks",
                ["address", "gateway", "dns-server", "domain", "comment"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
