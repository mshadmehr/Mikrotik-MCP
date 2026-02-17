using System.ComponentModel;
using System.Globalization;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class DiagnosticTools
{
    [McpServerTool, Description("Ping a host from the router")]
    public static async Task<string> Ping(
        IRouterManager routerManager,
        [Description("Target IP or hostname")] string address,
        [Description("Number of pings (default: 4)")] int count = 4,
        [Description("Packet size in bytes")] int? size = null,
        [Description("Source interface")] string? @interface = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/ping")
                .Attribute("address", address)
                .Attribute("count", count.ToString(CultureInfo.InvariantCulture));

            if (size.HasValue)
                command.Attribute("size", size.Value.ToString(CultureInfo.InvariantCulture));
            if (@interface is not null)
                command.Attribute("interface", @interface);

            var results = new List<Dictionary<string, string>>();
            await foreach (var sentence in client.ExecuteStreamAsync(command).ConfigureAwait(false))
            {
                var attrs = sentence.GetAttributes();
                if (attrs.Count > 0)
                {
                    results.Add(attrs);
                }
            }

            if (results.Count == 0) return $"No ping response from {address}.";

            return ResponseFormatter.FormatTable(results, $"Ping results: {address}",
                ["seq", "host", "time", "ttl", "size", "status"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool, Description("Traceroute to a host from the router")]
    public static async Task<string> Traceroute(
        IRouterManager routerManager,
        [Description("Target IP or hostname")] string address,
        [Description("Timeout per hop (e.g., '1s')")] string? timeout = null,
        [Description("Packets per hop (default: 1)")] int count = 1,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/tool/traceroute")
                .Attribute("address", address)
                .Attribute("count", count.ToString(CultureInfo.InvariantCulture));

            if (timeout is not null) command.Attribute("timeout", timeout);

            var results = new List<Dictionary<string, string>>();
            await foreach (var sentence in client.ExecuteStreamAsync(command).ConfigureAwait(false))
            {
                var attrs = sentence.GetAttributes();
                if (attrs.Count > 0)
                {
                    results.Add(attrs);
                }
            }

            if (results.Count == 0) return $"No traceroute data for {address}.";

            return ResponseFormatter.FormatTable(results, $"Traceroute: {address}",
                ["hop", "address", "time1", "time2", "time3", "status", "loss"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
