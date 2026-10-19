using System.ComponentModel;
using System.Globalization;
using System.Text.RegularExpressions;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed partial class ExportImportTools
{
    /// <summary>RouterOS returns a file's <c>contents</c> through the API only for files below 4096 bytes.</summary>
    internal const int MaxInlineBytes = 4095;

    [McpServerTool(Destructive = false, Idempotent = false, OpenWorld = false), Description(
        "Export router configuration. RouterOS cannot stream the export over the API, so it is written to a file on the router " +
        "and read back: exports up to 4095 bytes are returned as text, larger ones stay on the router as an .rsc file " +
        "(fetch it with download_file). Pass 'file' to keep the export under a name of your choice.")]
    public static async Task<string> ExportConfiguration(
        IRouterManager routerManager,
        [Description("Menu path to export (e.g., 'ip/firewall', 'ip/address'). Leave empty for a full export.")] string? section = null,
        [Description("Include sensitive data like passwords and private keys in the export")] bool showSensitive = false,
        [Description("File name to save the export under on the router (e.g., 'backup'; '.rsc' is added). The file is kept.")] string? file = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        string path;
        if (string.IsNullOrWhiteSpace(section))
        {
            path = "/export";
        }
        else
        {
            path = "/" + section.Trim().Trim('/') + "/export";
            var pathError = InputValidator.ValidateApiCommandPath(path, nameof(section));
            if (pathError is not null)
            {
                return ResponseFormatter.FormatError(pathError);
            }
        }

        if (file is not null && !FileNameRegex().IsMatch(file))
        {
            return ResponseFormatter.FormatError(
                "file may only contain letters, digits, '.', '_' and '-' (no directories), max 64 characters.");
        }

        var keepFile = file is not null;
        var baseName = file ?? "mcp-export-" + Guid.NewGuid().ToString("N")[..12];

        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);

            var command = new ApiCommand(path).Attribute("file", baseName);
            if (showSensitive) command.Attribute("show-sensitive", "");
            await client.ExecuteAsync(command).ConfigureAwait(false);

            // The export is written asynchronously; wait briefly for the file to show up.
            Dictionary<string, string>? exported = null;
            for (var attempt = 0; attempt < 10 && exported is null; attempt++)
            {
                foreach (var candidate in new[] { baseName + ".rsc", baseName })
                {
                    var lookup = new ApiCommand("/file/print")
                        .PropList(".id", "name", "size", "contents")
                        .Where("name", candidate);
                    var rows = await client.ExecuteAsync(lookup).ConfigureAwait(false);
                    if (rows.Count > 0)
                    {
                        exported = rows[0];
                        break;
                    }
                }

                if (exported is null)
                {
                    await Task.Delay(200).ConfigureAwait(false);
                }
            }

            if (exported is null)
            {
                return ResponseFormatter.FormatError(
                    $"The export command succeeded but the file '{baseName}.rsc' did not appear on the router.");
            }

            var fileName = exported["name"];
            var size = long.TryParse(exported.GetValueOrDefault("size"), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out var parsedSize) ? parsedSize : -1;

            if (exported.TryGetValue("contents", out var text) && (size < 0 || size <= MaxInlineBytes))
            {
                if (!keepFile)
                {
                    await RemoveQuietlyAsync(client, exported[".id"]).ConfigureAwait(false);
                    return $"Configuration Export:\n\n{text}";
                }

                return ResponseFormatter.FormatConfirmation($"Configuration exported to file: {fileName} ({size} bytes)")
                    + $"\n\n{text}";
            }

            return ResponseFormatter.FormatConfirmation(
                       $"Configuration exported to file: {fileName} ({(size >= 0 ? size.ToString(CultureInfo.InvariantCulture) : "unknown")} bytes)")
                   + $"\nThe RouterOS API only returns file contents below {MaxInlineBytes + 1} bytes, so it cannot be shown here. "
                   + $"Fetch it with download_file (remotePath='{fileName}') and delete it afterwards with remove_file.";
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = false, OpenWorld = false), Description("Import a configuration file on the router")]
    public static async Task<string> ImportConfiguration(
        IRouterManager routerManager,
        [Description("File name on the router to import (e.g., 'backup.rsc')")] string fileName,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        var fileError = string.IsNullOrWhiteSpace(fileName) ? "fileName is required (e.g. 'backup.rsc')." : null;
        if (fileError is not null)
        {
            return ResponseFormatter.FormatError(fileError);
        }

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

    private static async Task RemoveQuietlyAsync(MikroTik.RouterOs.Api.IRouterOsApiClient client, string id)
    {
        try
        {
            await client.ExecuteAsync(new ApiCommand("/file/remove").Id(id)).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is MikroTik.RouterOs.Api.Exceptions.RouterOsException)
        {
            // Leaving a temporary export behind is harmless; the export itself already succeeded.
        }
    }

    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9._\-]{0,63}$")]
    private static partial Regex FileNameRegex();
}
