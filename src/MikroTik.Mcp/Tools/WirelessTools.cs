using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class WirelessTools
{
    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List WiFi interfaces (RouterOS 7.13+ wifi or legacy wireless)")]
    public static async Task<string> ListWifiInterfaces(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);

            // Try the new wifi package first (RouterOS 7.13+), fall back to legacy wireless
            try
            {
                var command = new ApiCommand("/interface/wifi/print");
                var result = await client.ExecuteAsync(command).ConfigureAwait(false);
                return ResponseFormatter.FormatTable(result.ToList(), "WiFi Interfaces");
            }
            catch
            {
                var command = new ApiCommand("/interface/wireless/print");
                var result = await client.ExecuteAsync(command).ConfigureAwait(false);
                return ResponseFormatter.FormatTable(result.ToList(), "Wireless Interfaces");
            }
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List connected wireless clients")]
    public static async Task<string> ListWifiClients(
        IRouterManager routerManager,
        [Description("Filter by WiFi interface")] string? @interface = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);

            // Try new wifi package first, fall back to legacy
            try
            {
                var command = new ApiCommand("/interface/wifi/registration-table/print");
                if (@interface is not null) command.Where("interface", @interface);

                var result = await client.ExecuteAsync(command).ConfigureAwait(false);
                return ResponseFormatter.FormatTable(result.ToList(), "WiFi Clients",
                    ["interface", "mac-address", "signal", "tx-rate", "rx-rate", "uptime", "packets", "bytes"]);
            }
            catch
            {
                var command = new ApiCommand("/interface/wireless/registration-table/print");
                if (@interface is not null) command.Where("interface", @interface);

                var result = await client.ExecuteAsync(command).ConfigureAwait(false);
                return ResponseFormatter.FormatTable(result.ToList(), "Wireless Clients",
                    ["interface", "mac-address", "signal-strength", "tx-rate", "rx-rate", "uptime", "packets", "bytes"]);
            }
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
