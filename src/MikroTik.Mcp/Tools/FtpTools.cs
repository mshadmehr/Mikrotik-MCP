using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Ftp;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class FtpTools
{
    [McpServerTool(Destructive = true, Idempotent = false, OpenWorld = true), Description("Upload a local file to the router via FTP")]
    public static async Task<string> UploadFile(
        IRouterManager routerManager,
        [Description("Local file path to upload")] string localPath,
        [Description("Remote file path on the router (e.g., 'firmware.npk')")] string remotePath,
        [Description("FTP port (default: 21)")] int port = 21,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var credentials = router is null
                ? routerManager.GetDefaultCredentials()
                : routerManager.GetCredentials(router);

            var ftpOptions = new FtpOptions
            {
                Host = credentials.Host,
                Port = port,
                Username = credentials.Username,
                Password = credentials.Password,
            };

            var client = new FtpClient(ftpOptions);
            await client.UploadAsync(localPath, remotePath).ConfigureAwait(false);

            return ResponseFormatter.FormatConfirmation(
                $"File uploaded: {localPath} -> {remotePath} on {credentials.Host}");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = false, OpenWorld = true), Description("Download a file from the router via FTP")]
    public static async Task<string> DownloadFile(
        IRouterManager routerManager,
        [Description("Remote file path on the router (e.g., 'backup.rsc')")] string remotePath,
        [Description("Local file path to save to")] string localPath,
        [Description("FTP port (default: 21)")] int port = 21,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var credentials = router is null
                ? routerManager.GetDefaultCredentials()
                : routerManager.GetCredentials(router);

            var ftpOptions = new FtpOptions
            {
                Host = credentials.Host,
                Port = port,
                Username = credentials.Username,
                Password = credentials.Password,
            };

            var client = new FtpClient(ftpOptions);
            await client.DownloadAsync(remotePath, localPath).ConfigureAwait(false);

            return ResponseFormatter.FormatConfirmation(
                $"File downloaded: {remotePath} from {credentials.Host} -> {localPath}");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(ReadOnly = true, OpenWorld = false), Description("List files on the router via FTP")]
    public static async Task<string> ListFtpFiles(
        IRouterManager routerManager,
        [Description("Remote directory path (default: '/')")] string remotePath = "/",
        [Description("FTP port (default: 21)")] int port = 21,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var credentials = router is null
                ? routerManager.GetDefaultCredentials()
                : routerManager.GetCredentials(router);

            var ftpOptions = new FtpOptions
            {
                Host = credentials.Host,
                Port = port,
                Username = credentials.Username,
                Password = credentials.Password,
            };

            var client = new FtpClient(ftpOptions);
            var files = await client.ListAsync(remotePath).ConfigureAwait(false);

            if (files.Count == 0)
                return $"FTP Files on {credentials.Host} ({remotePath}): (none)";

            var result = $"FTP Files on {credentials.Host} ({remotePath}) ({files.Count} total):\n";
            foreach (var file in files)
            {
                result += $"  {file}\n";
            }

            return result.TrimEnd();
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }

    [McpServerTool(Destructive = true, Idempotent = true, OpenWorld = false), Description("Delete a file on the router via FTP")]
    public static async Task<string> DeleteFtpFile(
        IRouterManager routerManager,
        [Description("Remote file path to delete")] string remotePath,
        [Description("FTP port (default: 21)")] int port = 21,
        [Description("Router identifier. Leave empty for default router.")] string? router = null)
    {
        try
        {
            var credentials = router is null
                ? routerManager.GetDefaultCredentials()
                : routerManager.GetCredentials(router);

            var ftpOptions = new FtpOptions
            {
                Host = credentials.Host,
                Port = port,
                Username = credentials.Username,
                Password = credentials.Password,
            };

            var client = new FtpClient(ftpOptions);
            await client.DeleteAsync(remotePath).ConfigureAwait(false);

            return ResponseFormatter.FormatConfirmation(
                $"File deleted via FTP: {remotePath} on {credentials.Host}");
        }
        catch (Exception ex)
        {
            return ResponseFormatter.FormatError(ex.Message);
        }
    }
}
