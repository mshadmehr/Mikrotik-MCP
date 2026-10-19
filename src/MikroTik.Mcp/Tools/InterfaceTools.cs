using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class InterfaceTools
{
    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List all interfaces on the router with status information")]
    public static async Task<string> ListInterfaces(
        IRouterManager routerManager,
        [Description("Filter by type (ether, bridge, vlan, wlan, etc.)")] string? type = null,
        [Description("Only show running interfaces")] bool runningOnly = false,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/interface/print")
                .PropList("name", "type", "mtu", "mac-address", "running", "disabled", "comment");

            if (type is not null) command.Where("type", type);
            if (runningOnly) command.Where("running", "true");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "Interfaces",
                ["name", "type", "running", "disabled", "mtu", "mac-address", "comment"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("Get detailed information for a specific interface")]
    public static async Task<string> GetInterface(
        IRouterManager routerManager,
        [Description("Interface name (e.g., ether1, bridge1)")] string name,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/interface/print").Where("name", name);
            var result = await client.ExecuteAsync(command).ConfigureAwait(false);

            if (result.Count == 0) return ResponseFormatter.FormatError($"Interface '{name}' not found.");
            return ResponseFormatter.FormatSingle(result[0], $"Interface: {name}");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = false, Idempotent = true, OpenWorld = false), Description("Enable a disabled interface")]
    public static async Task<string> EnableInterface(
        IRouterManager routerManager,
        [Description("Interface name")] string name,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/interface/enable").Id(name);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"Interface '{name}' enabled");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Disable an interface. WARNING: May disconnect your management session if disabling the management interface.")]
    public static async Task<string> DisableInterface(
        IRouterManager routerManager,
        [Description("Interface name")] string name,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/interface/disable").Id(name);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"Interface '{name}' disabled");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Set or update the comment on an interface")]
    public static async Task<string> SetInterfaceComment(
        IRouterManager routerManager,
        [Description("Interface name")] string name,
        [Description("New comment text")] string comment,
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
            var command = new ApiCommand("/interface/set").Id(name).Attribute("comment", comment);
            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"Comment set on interface '{name}'");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("Get traffic statistics for an interface (TX/RX bytes, packets, errors, drops)")]
    public static async Task<string> GetInterfaceTraffic(
        IRouterManager routerManager,
        [Description("Interface name")] string name,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/interface/print")
                .Where("name", name)
                .PropList("name", "tx-byte", "rx-byte", "tx-packet", "rx-packet",
                    "tx-error", "rx-error", "tx-drop", "rx-drop");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            if (result.Count == 0) return ResponseFormatter.FormatError($"Interface '{name}' not found.");
            return ResponseFormatter.FormatSingle(result[0], $"Traffic stats: {name}");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
