using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class LogTools
{
    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("Get recent system log entries")]
    public static async Task<string> GetLog(
        IRouterManager routerManager,
        [Description("Only entries having all of these topics, comma-separated (e.g., 'system', 'firewall', 'system,error')")] string? topics = null,
        [Description("Max entries to return, at least 1 (default: 50)")] int limit = 50,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var validationError = InputValidator.ValidateLimit(limit, nameof(limit));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/log/print")
                .PropList("time", "topics", "message");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            var items = result.ToList();

            // The API has no "contains" operator for the list-valued topics property, so filter here.
            var wanted = (topics ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (wanted.Length > 0)
            {
                items = items.Where(entry =>
                {
                    var entryTopics = entry.GetValueOrDefault("topics", string.Empty)
                        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    return wanted.All(w => entryTopics.Contains(w, StringComparer.OrdinalIgnoreCase));
                }).ToList();
            }

            // Take only the last N entries (most recent)
            if (items.Count > limit)
            {
                items = items.Skip(items.Count - limit).ToList();
            }

            return ResponseFormatter.FormatTable(items, $"System Log (last {items.Count} entries)",
                ["time", "topics", "message"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
