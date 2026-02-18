using System.ComponentModel;
using System.Text;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class ExportImportTools
{
    [McpServerTool, Description("Export router configuration")]
    public static async Task<string> ExportConfiguration(
        IRouterManager routerManager,
        [Description("Configuration section to export (e.g., 'ip/firewall', 'ip/address'). Leave empty for full export.")] string? section = null,
        [Description("Include sensitive data like passwords in the export")] bool showSensitive = false,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/export");

            if (section is not null) command.Attribute("section", section);
            if (showSensitive) command.Attribute("show-sensitive", "");

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);

            // The export result may come back in different formats depending on RouterOS version
            if (result.Count > 0)
            {
                // Check for "ret" field which contains the export text
                if (result[0].TryGetValue("ret", out var ret))
                    return $"Configuration Export:\n\n{ret}";

                // Otherwise, format all result data
                var sb = new StringBuilder();
                sb.AppendLine("Configuration Export:");
                sb.AppendLine();
                foreach (var row in result)
                {
                    foreach (var (key, value) in row)
                    {
                        sb.AppendLine(value);
                    }
                }
                return sb.ToString().TrimEnd();
            }

            return result.ReturnValue is not null
                ? $"Configuration Export:\n\n{result.ReturnValue}"
                : "No configuration data returned. The /export command may not be supported via API on this RouterOS version. Try using the ExecuteCommand tool with '/export' instead.";
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(
                $"{ex.Message}. Note: The /export command may not be fully supported via API on all RouterOS versions. " +
                "Try using the ExecuteCommand tool (RawCommandTools) as an alternative.");
        }
    }

    [McpServerTool, Description("Import a configuration file on the router")]
    public static async Task<string> ImportConfiguration(
        IRouterManager routerManager,
        [Description("File name on the router to import (e.g., 'backup.rsc')")] string fileName,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/import")
                .Attribute("file-name", fileName);

            await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"Configuration imported from: {fileName}");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
