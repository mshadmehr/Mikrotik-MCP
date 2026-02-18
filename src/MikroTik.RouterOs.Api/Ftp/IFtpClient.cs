namespace MikroTik.RouterOs.Api.Ftp;

/// <summary>
/// FTP client for uploading/downloading files to/from a MikroTik RouterOS device.
/// </summary>
public interface IFtpClient
{
    /// <summary>Upload a local file to the router via FTP.</summary>
    Task UploadAsync(string localPath, string remotePath, CancellationToken ct = default);

    /// <summary>Download a file from the router via FTP.</summary>
    Task DownloadAsync(string remotePath, string localPath, CancellationToken ct = default);

    /// <summary>List files in a directory on the router via FTP.</summary>
    Task<IReadOnlyList<string>> ListAsync(string remotePath = "/", CancellationToken ct = default);

    /// <summary>Delete a file on the router via FTP.</summary>
    Task DeleteAsync(string remotePath, CancellationToken ct = default);
}
