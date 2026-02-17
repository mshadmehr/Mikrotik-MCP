using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class LogTools
{
    [McpServerTool, Description("Get recent system log entries")]
    public static async Task<string> GetLog(
        IRouterManager routerManager,
        [Description("Filter by topics (e.g., 'system', 'firewall', 'dhcp')")] string? topics = null,
        [Description("Max entries to return (default: 50)")] int limit = 50,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/log/print")
                .PropList("time", "topics", "message");

            if (topics is not null) command.Query($"?topics~{topics}");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            var items = result.ToList();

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
