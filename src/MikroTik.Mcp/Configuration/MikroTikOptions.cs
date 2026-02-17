namespace MikroTik.Mcp.Configuration;

/// <summary>
/// Root configuration for the MikroTik MCP server.
/// </summary>
public sealed class MikroTikOptions
{
    public const string SectionName = "MikroTik";

    public int DefaultPort { get; set; } = 8729;
    public bool DefaultUseSsl { get; set; } = true;
    public int ConnectionTimeoutMs { get; set; } = 10000;
    public int CommandTimeoutMs { get; set; } = 30000;
    public List<RouterConfig> Routers { get; set; } = [];
}
