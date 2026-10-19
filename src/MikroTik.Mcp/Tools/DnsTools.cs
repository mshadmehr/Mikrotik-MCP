using System.ComponentModel;
using System.Globalization;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class DnsTools
{
    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("Get DNS resolver configuration")]
    public static async Task<string> GetDnsSettings(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/dns/print");
            var result = await client.ExecuteAsync(command).ConfigureAwait(false);

            if (result.Count == 0) return "No DNS configuration data returned.";
            return ResponseFormatter.FormatSingle(result[0], "DNS Settings",
                ["servers", "dynamic-servers", "allow-remote-requests", "cache-size", "cache-used"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Configure DNS settings")]
    public static async Task<string> SetDnsSettings(
        IRouterManager routerManager,
        [Description("Comma-separated DNS server IPs")] string? servers = null,
        [Description("Allow remote DNS requests")] bool? allowRemoteRequests = null,
        [Description("DNS cache size in KiB")] int? cacheSize = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var noChangeError = servers is null && allowRemoteRequests is null && cacheSize is null ? "Nothing to change: specify at least one of servers, allowRemoteRequests or cacheSize." : null;
        if (noChangeError is not null)
        {
            return ResponseFormatter.FormatError(noChangeError);
        }

        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/dns/set");

            if (servers is not null) command.Attribute("servers", servers);
            if (allowRemoteRequests.HasValue)
                command.Attribute("allow-remote-requests", allowRemoteRequests.Value ? "yes" : "no");
            if (cacheSize.HasValue)
                command.Attribute("cache-size", cacheSize.Value.ToString(CultureInfo.InvariantCulture));

            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation("DNS settings updated");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List static DNS entries")]
    public static async Task<string> ListDnsStatic(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/dns/static/print")
                .PropList(".id", "name", "address", "ttl", "disabled", "comment");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "Static DNS Entries",
                ["name", "address", "ttl", "disabled", "comment"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = false, OpenWorld = false), Description("Add a static DNS entry")]
    public static async Task<string> AddDnsStatic(
        IRouterManager routerManager,
        [Description("DNS name")] string name,
        [Description("IP address")] string address,
        [Description("TTL value (e.g., '1d', '01:00:00')")] string? ttl = null,
        [Description("Comment")] string? comment = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var nameError = string.IsNullOrWhiteSpace(name) ? "name cannot be empty." : name.Any(char.IsWhiteSpace) ? "name must not contain whitespace." : null;
        if (nameError is not null)
        {
            return ResponseFormatter.FormatError(nameError);
        }

        var validationError = InputValidator.ValidateTextLength(comment, nameof(comment));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/dns/static/add")
                .Attribute("name", name)
                .Attribute("address", address);

            if (ttl is not null) command.Attribute("ttl", ttl);
            if (comment is not null) command.Attribute("comment", comment);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                $"Static DNS entry added: {name} -> {address}", result.ReturnValue);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Remove a static DNS entry")]
    public static async Task<string> RemoveDnsStatic(
        IRouterManager routerManager,
        [Description("Entry ID")] string id,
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
            var command = new ApiCommand("/ip/dns/static/remove").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"Static DNS entry removed (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Clear the DNS cache")]
    public static async Task<string> FlushDnsCache(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/dns/cache/flush");
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation("DNS cache flushed");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
