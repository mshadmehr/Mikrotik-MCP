using Microsoft.Extensions.Configuration;

namespace MikroTik.Mcp.Configuration;

/// <summary>
/// Configuration sources for the MCP server.
/// </summary>
public static class ConfigurationSetup
{
    /// <summary>
    /// Adds appsettings.json and environment variables.
    /// </summary>
    /// <remarks>
    /// Environment variables are bound without a prefix filter, so the documented form
    /// <c>MIKROTIK__Routers__0__Host</c> maps to <c>MIKROTIK:Routers:0:Host</c>, which binds to the
    /// <c>MikroTik</c> section (configuration keys are case-insensitive). The legacy <c>MIKROTIK_</c>-prefixed form
    /// (<c>MIKROTIK_MikroTik__Routers__0__Host</c>) keeps working.
    /// </remarks>
    public static IConfigurationBuilder AddMikroTikSources(this IConfigurationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
            .AddEnvironmentVariables()
            .AddEnvironmentVariables("MIKROTIK_");
    }
}
