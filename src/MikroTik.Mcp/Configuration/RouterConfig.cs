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
}
