namespace MikroTik.Mcp.Configuration;

/// <summary>
/// Configuration for a single MikroTik router connection.
/// </summary>
public sealed class RouterConfig
{
    public string Name { get; set; } = string.Empty;
    public required string Host { get; set; }
    public int Port { get; set; } = 8729;
    public string Username { get; set; } = "admin";
    public string Password { get; set; } = string.Empty;
    public bool UseSsl { get; set; } = true;

    /// <summary>
    /// Validate the router's API-SSL certificate (trusted chain, name matching <see cref="Host"/>). Set to
    /// <c>false</c> to accept a self-signed certificate. Ignored when <see cref="UseSsl"/> is <c>false</c>.
    /// </summary>
    public bool ValidateCertificate { get; set; } = true;
}
