using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class SystemTools
{
    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("Get the identity (name) of a MikroTik router")]
    public static async Task<string> GetIdentity(
        IRouterManager routerManager,
        [Description("Router identifier (name or host:port). Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/system/identity/print");
            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return result.Count > 0
                ? $"Router identity: {result[0].GetValueOrDefault("name", "Unknown")}"
                : "Router identity: Unknown";
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Set the identity (name) of a MikroTik router")]
    public static async Task<string> SetIdentity(
        IRouterManager routerManager,
        [Description("New router name")] string name,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var validationError = InputValidator.ValidateRequiredText(name, nameof(name));
        if (validationError is not null)
        {
            return ResponseFormatter.FormatError(validationError);
        }

        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/system/identity/set").Attribute("name", name);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"Router identity set to '{name}'");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("Get system resource information: CPU, memory, storage, uptime, RouterOS version, board info")]
    public static async Task<string> GetSystemResource(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/system/resource/print");
            var result = await client.ExecuteAsync(command).ConfigureAwait(false);

            if (result.Count == 0) return "No system resource data returned.";

            return ResponseFormatter.FormatSingle(result[0], "System Resource", [
                "uptime", "version", "board-name", "architecture-name",
                "cpu", "cpu-count", "cpu-frequency", "cpu-load",
                "free-memory", "total-memory", "free-hdd-space", "total-hdd-space"
            ]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("Get RouterBOARD hardware information: model, serial number, firmware")]
    public static async Task<string> GetRouterboardInfo(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/system/routerboard/print");
            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            if (result.Count == 0) return "No RouterBOARD data (may not be a RouterBOARD device).";
            return ResponseFormatter.FormatSingle(result[0], "RouterBOARD Info");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("Get system health metrics: temperature, voltage, fan speed (hardware dependent)")]
    public static async Task<string> GetSystemHealth(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/system/health/print");
            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            if (result.Count == 0) return "No health data available for this device.";

            return ResponseFormatter.FormatTable(result.ToList(), "System Health");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("Get router clock: current date, time, and timezone")]
    public static async Task<string> GetClock(
        IRouterManager routerManager,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/system/clock/print");
            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            if (result.Count == 0) return "No clock data returned.";
            return ResponseFormatter.FormatSingle(result[0], "System Clock");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = false, OpenWorld = false), Description("Reboot the router. WARNING: This will disconnect all sessions and interrupt network traffic.")]
    public static async Task<string> RebootRouter(
        IRouterManager routerManager,
        [Description("Must be true to confirm reboot")] bool confirm,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        if (!confirm)
        {
            return "Reboot cancelled. Set confirm=true to proceed with reboot.";
        }

        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/system/reboot");
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return "Router reboot initiated. The router will be unavailable for a short time.";
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
