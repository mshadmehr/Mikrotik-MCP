using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class QueueTools
{
    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List simple queues")]
    public static async Task<string> ListSimpleQueues(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/queue/simple/print")
                .PropList(".id", "name", "target", "max-limit", "burst-limit",
                    "bytes", "packets", "disabled", "comment");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "Simple Queues",
                ["name", "target", "max-limit", "burst-limit", "bytes", "packets", "disabled", "comment"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = false, OpenWorld = false), Description("Add a simple queue")]
    public static async Task<string> AddSimpleQueue(
        IRouterManager routerManager,
        [Description("Queue name")] string name,
        [Description("Target address/subnet")] string target,
        [Description("Max bandwidth (e.g., '10M/10M' for upload/download)")] string? maxLimit = null,
        [Description("Burst limit (e.g., '15M/15M'); RouterOS also needs burstThreshold and burstTime")] string? burstLimit = null,
        [Description("Comment")] string? comment = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null,
        [Description("Burst threshold (e.g., '10M/10M'); required with burstLimit")] string? burstThreshold = null,
        [Description("Burst time (e.g., '10s/10s'); required with burstLimit")] string? burstTime = null)
    {
        var validationError = InputValidator.ValidateTextLength(comment, nameof(comment));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/queue/simple/add")
                .Attribute("name", name)
                .Attribute("target", target);

            if (maxLimit is not null) command.Attribute("max-limit", maxLimit);
            if (burstLimit is not null) command.Attribute("burst-limit", burstLimit);
            if (burstThreshold is not null) command.Attribute("burst-threshold", burstThreshold);
            if (burstTime is not null) command.Attribute("burst-time", burstTime);
            if (comment is not null) command.Attribute("comment", comment);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation(
                $"Simple queue '{name}' added for target {target}", result.ReturnValue);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Remove a simple queue")]
    public static async Task<string> RemoveSimpleQueue(
        IRouterManager routerManager,
        [Description("Queue ID or name")] string id,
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
            var command = new ApiCommand("/queue/simple/remove").Id(id);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"Simple queue removed (ID: {id})");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
