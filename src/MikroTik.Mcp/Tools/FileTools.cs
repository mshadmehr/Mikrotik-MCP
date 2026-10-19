using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class FileTools
{
    /// <summary>Largest file body create_file will send in one API value.</summary>
    internal const int MaxCreateFileBytes = 32_000;

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List files on the router")]
    public static async Task<string> ListFiles(
        IRouterManager routerManager,
        [Description("Filter by file type (e.g., 'backup', 'script', 'package')")] string? type = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/file/print")
                .PropList(".id", "name", "type", "size", "creation-time");

            if (type is not null) command.Where("type", type);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);
            return ResponseFormatter.FormatTable(result.ToList(), "Files",
                ["name", "type", "size", "creation-time"]);
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("Get the contents of a file on the router")]
    public static async Task<string> GetFileContents(
        IRouterManager routerManager,
        [Description("File name")] string name,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/file/print")
                .Where("name", name);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);

            if (result.Count == 0)
                return ResponseFormatter.FormatError($"File not found: {name}");

            if (result[0].TryGetValue("contents", out var contents))
                return $"File: {name}\n\n{contents}";

            // RouterOS leaves out "contents" for files of 4096 bytes or more (and for binary files).
            var hasSize = long.TryParse(result[0].GetValueOrDefault("size"),
                System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var size);
            if (hasSize && size == 0)
                return $"File: {name}\n\n(empty file)";

            if (hasSize && size > ExportImportTools.MaxInlineBytes)
                return ResponseFormatter.FormatError(
                    $"File '{name}' is {size} bytes. The RouterOS API returns file contents only below " +
                    $"{ExportImportTools.MaxInlineBytes + 1} bytes; use download_file (FTP) to retrieve it.");

            return ResponseFormatter.FormatError($"File '{name}' has no contents (may be binary or empty).");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Create or overwrite a text file on the router")]
    public static async Task<string> CreateFile(
        IRouterManager routerManager,
        [Description("File name")] string name,
        [Description("File contents (up to 32000 bytes; use upload_file for larger files)")] string contents,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return ResponseFormatter.FormatError("name is required.");
        }

        // RouterOS closes the API connection when a single value reaches 64 KB, so stay well below that.
        if (contents is null)
        {
            return ResponseFormatter.FormatError("contents is required (use an empty string for an empty file).");
        }

        var byteCount = System.Text.Encoding.UTF8.GetByteCount(contents);
        if (byteCount > MaxCreateFileBytes)
        {
            return ResponseFormatter.FormatError(
                $"contents is {byteCount} bytes; create_file accepts at most {MaxCreateFileBytes}. Use upload_file (FTP) for larger files.");
        }

        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);

            // Check if file already exists
            var findCommand = new ApiCommand("/file/print")
                .PropList(".id", "name")
                .Where("name", name);
            var findResult = await client.ExecuteAsync(findCommand).ConfigureAwait(false);

            if (findResult.Count > 0)
            {
                // File exists — update contents via /file/set
                var setCommand = new ApiCommand("/file/set")
                    .Attribute(".id", findResult[0][".id"])
                    .Attribute("contents", contents);
                await client.ExecuteAsync(setCommand).ConfigureAwait(false);
                return ResponseFormatter.FormatConfirmation($"File updated: {name}");
            }

            // File doesn't exist — create it via /file/add (RouterOS 7.x)
            var addCommand = new ApiCommand("/file/add")
                .Attribute("name", name)
                .Attribute("contents", contents);
            await client.ExecuteAsync(addCommand).ConfigureAwait(false);
            return ResponseFormatter.FormatConfirmation($"File created: {name}");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Remove a file from the router")]
    public static async Task<string> RemoveFile(
        IRouterManager routerManager,
        [Description("File name to remove")] string name,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);

            // Find the file by name to get its .id
            var findCommand = new ApiCommand("/file/print")
                .PropList(".id", "name")
                .Where("name", name);

            var findResult = await client.ExecuteAsync(findCommand).ConfigureAwait(false);

            if (findResult.Count == 0)
                return ResponseFormatter.FormatError($"File not found: {name}");

            var fileId = findResult[0][".id"];

            // Remove the file by its .id
            var removeCommand = new ApiCommand("/file/remove").Id(fileId);
            await client.ExecuteAsync(removeCommand).ConfigureAwait(false);

            return ResponseFormatter.FormatConfirmation($"File removed: {name}");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = false, OpenWorld = true), Description("Download a file from a URL to the router")]
    public static async Task<string> FetchUrl(
        IRouterManager routerManager,
        [Description("URL to fetch")] string url,
        [Description("Destination file path on the router")] string? dstPath = null,
        [Description("Transfer mode (http, https, ftp, tftp)")] string? mode = null,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var client = router is null ? routerManager.GetDefaultClient() : routerManager.GetClient(router);
            var command = new ApiCommand("/tool/fetch")
                .Attribute("url", url);

            if (dstPath is not null) command.Attribute("dst-path", dstPath);
            if (mode is not null) command.Attribute("mode", mode);

            var result = await client.ExecuteAsync(command).ConfigureAwait(false);

            if (result.Count == 1)
                return ResponseFormatter.FormatSingle(result[0], "Fetch Result");

            return ResponseFormatter.FormatConfirmation($"Fetch completed: {url}");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
