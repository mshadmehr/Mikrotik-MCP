using System.ComponentModel;
using System.Globalization;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class RoutingTools
{
    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List routing table entries")]
    public static async Task<string> ListRoutes(
        IRouterManager routerManager,
        [Description("Only show active routes")] bool activeOnly = false,
        [Description("Only show static routes")] bool staticOnly = false,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/route/print")
                .PropList(".id", "dst-address", "gateway", "distance", "routing-table",
                    "scope", "pref-src", "active", "disabled", "static", "comment");

            if (activeOnly) command.Where("active", "true");
            if (staticOnly) command.Where("static", "true");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "Routes",
                ["dst-address", "gateway", "distance", "routing-table", "active", "static", "disabled", "comment"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = false, OpenWorld = false), Description("Add a static route")]
    public static async Task<string> AddRoute(
        IRouterManager routerManager,
        [Description("Destination network (e.g., '10.0.0.0/8')")] string dstAddress,
        [Description("Gateway address or interface")] string gateway,
        [Description("Administrative distance")] int? distance = null,
        [Description("Routing table name (default: 'main')")] string? routingTable = null,
        [Description("Comment")] string? comment = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var dstError = InputValidator.ValidateCidr(dstAddress, nameof(dstAddress));
        if (dstError is not null)
        {
            return ResponseFormatter.FormatError(dstError);
        }

        var validationError = InputValidator.ValidateTextLength(comment, nameof(comment));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ip/route/add")
                .Attribute("dst-address", dstAddress)
                .Attribute("gateway", gateway);

            if (distance.HasValue)
                command.Attribute("distance", distance.Value.ToString(CultureInfo.InvariantCulture));
            if (routingTable is not null) command.Attribute("routing-table", routingTable);
            if (comment is not null) command.Attribute("comment", comment);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                $"Route added: {dstAddress} via {gateway}", result.ReturnValue);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Remove a static route")]
    public static async Task<string> RemoveRoute(
        IRouterManager routerManager,
        [Description("Route ID")] string id,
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
            var command = new ApiCommand("/ip/route/remove").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"Route removed (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
