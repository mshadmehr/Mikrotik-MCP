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
    [McpServerTool(ReadOnly = true, OpenWorld = true), Description("Ping a host from the router")]
    public static async Task<string> Ping(
        IRouterManager routerManager,
        [Description("Target IP or hostname")] string address,
        [Description("Number of pings, 1-100 (default: 4)")] int count = 4,
        [Description("Packet size in bytes")] int? size = null,
        [Description("Source interface")] string? @interface = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var validationError = InputValidator.ValidateAll(
            InputValidator.ValidateHost(address, nameof(address)),
            InputValidator.ValidateProbeCount(count, nameof(count)));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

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

            var table = ResponseFormatter.FormatTable(results, $"Ping results: {address}",
                ["seq", "host", "time", "ttl", "size", "status"]);

            // RouterOS reports running totals in every reply; the last row holds the final summary.
            var last = results[^1];
            if (last.TryGetValue("sent", out var sent) && last.TryGetValue("received", out var received))
            {
                var summary = $"Summary: sent={sent} received={received} packet-loss={last.GetValueOrDefault("packet-loss", "?")}%";
                if (last.TryGetValue("min-rtt", out var min) && last.TryGetValue("avg-rtt", out var avg)
                    && last.TryGetValue("max-rtt", out var max))
                {
                    summary += $" rtt min/avg/max={min}/{avg}/{max}";
                }

                table += "\n" + summary;
            }

            return table;
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(ReadOnly = true, OpenWorld = true), Description("Traceroute to a host from the router")]
    public static async Task<string> Traceroute(
        IRouterManager routerManager,
        [Description("Target IP or hostname")] string address,
        [Description("Timeout per hop (e.g., '1s')")] string? timeout = null,
        [Description("Packets per hop, 1-100 (default: 1)")] int count = 1,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var validationError = InputValidator.ValidateAll(
            InputValidator.ValidateHost(address, nameof(address)),
            InputValidator.ValidateProbeCount(count, nameof(count)));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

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

            // RouterOS repeats the hop list once per round (".section"); show the final state of the last
            // round, numbered by hop. Times are in milliseconds.
            var lastRound = results
                .GroupBy(r => int.TryParse(r.GetValueOrDefault(".section", "0"), NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out var section) ? section : 0)
                .OrderBy(g => g.Key)
                .Last();
            var hops = lastRound
                .Select((row, index) => new Dictionary<string, string>(row)
                {
                    ["hop"] = (index + 1).ToString(CultureInfo.InvariantCulture),
                })
                .ToList();

            return ResponseFormatter.FormatTable(hops, $"Traceroute: {address}",
                ["hop", "address", "loss", "sent", "last", "avg", "best", "worst", "std-dev", "status"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
