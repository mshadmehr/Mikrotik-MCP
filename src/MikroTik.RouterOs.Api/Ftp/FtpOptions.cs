namespace MikroTik.RouterOs.Api.Ftp;

/// <summary>
/// Configuration options for connecting to a RouterOS FTP server.
/// </summary>
public sealed class FtpOptions
{
    public required string Host { get; init; }
    public int Port { get; init; } = 21;
    public string Username { get; init; } = "admin";
    public string Password { get; init; } = "";
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(30);
}
