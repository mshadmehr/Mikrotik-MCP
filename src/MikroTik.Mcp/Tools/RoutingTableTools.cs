using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class RoutingTableTools
{
    // --- Routing Tables ---

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List routing tables")]
    public static async Task<string> ListRoutingTables(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/table/print")
                .PropList(".id", "name", "fib");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "Routing Tables",
                ["name", "fib"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = false, OpenWorld = false), Description("Add a routing table")]
    public static async Task<string> AddRoutingTable(
        IRouterManager routerManager,
        [Description("Table name")] string name,
        [Description("Create FIB for this table (default: true)")] bool fib = true,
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
            var command = new ApiCommand("/routing/table/add")
                .Attribute("name", name)
                .Attribute("fib", fib ? "yes" : "no");

            if (comment is not null) command.Attribute("comment", comment);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                $"Routing table added: {name}", result.ReturnValue);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Remove a routing table")]
    public static async Task<string> RemoveRoutingTable(
        IRouterManager routerManager,
        [Description("Table ID (e.g., '*1')")] string id,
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
            var command = new ApiCommand("/routing/table/remove").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"Routing table removed (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    // --- Routing Rules ---

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List routing rules")]
    public static async Task<string> ListRoutingRules(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/routing/rule/print")
                .PropList(".id", "src-address", "dst-address", "routing-mark", "action", "table", "disabled", "comment");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "Routing Rules",
                ["src-address", "dst-address", "routing-mark", "action", "table", "disabled", "comment"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = false, OpenWorld = false), Description("Add a routing rule")]
    public static async Task<string> AddRoutingRule(
        IRouterManager routerManager,
        [Description("Action (lookup, lookup-only-in-table, drop, unreachable)")] string action,
        [Description("Routing table to look up in")] string? table = null,
        [Description("Source address/subnet")] string? srcAddress = null,
        [Description("Destination address/subnet")] string? dstAddress = null,
        [Description("Match routing mark")] string? routingMark = null,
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
            var command = new ApiCommand("/routing/rule/add")
                .Attribute("action", action);

            if (table is not null) command.Attribute("table", table);
            if (srcAddress is not null) command.Attribute("src-address", srcAddress);
            if (dstAddress is not null) command.Attribute("dst-address", dstAddress);
            if (routingMark is not null) command.Attribute("routing-mark", routingMark);
            if (comment is not null) command.Attribute("comment", comment);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                $"Routing rule added: action={action}", result.ReturnValue);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Remove a routing rule")]
    public static async Task<string> RemoveRoutingRule(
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
            var command = new ApiCommand("/routing/rule/remove").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"Routing rule removed (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
