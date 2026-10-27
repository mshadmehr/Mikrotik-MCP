using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MikroTik.Mcp.Configuration;

/// <summary>
/// Configuration sources for the MCP server.
/// </summary>
public static partial class ConfigurationSetup
{
    /// <summary>Environment variable holding the path of the optional routers file.</summary>
    public const string RoutersFileVariable = "MIKROTIK_ROUTERS_FILE";

    /// <summary>Routers file used when <see cref="RoutersFileVariable"/> is not set (in the application directory).</summary>
    public const string DefaultRoutersFile = "routers.json";

    /// <summary>
    /// Adds, from lowest to highest precedence: appsettings.json, the optional routers file, environment variables.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The routers file has the same shape as appsettings.json (a <c>MikroTik</c> section with <c>Routers</c>) and is
    /// meant to be kept on the host and mounted into the container, so routers can be configured without editing the
    /// appsettings.json inside the image. Its path is <c>MIKROTIK_ROUTERS_FILE</c> (the Docker image sets
    /// <c>/config/routers.json</c>), otherwise <c>routers.json</c> next to the application. A missing file is ignored.
    /// </para>
    /// <para>
    /// Environment variables are bound without a prefix filter, so the documented form
    /// <c>MIKROTIK__Routers__0__Host</c> maps to <c>MIKROTIK:Routers:0:Host</c>, which binds to the
    /// <c>MikroTik</c> section (configuration keys are case-insensitive). The legacy <c>MIKROTIK_</c>-prefixed form
    /// (<c>MIKROTIK_MikroTik__Routers__0__Host</c>) keeps working.
    /// </para>
    /// </remarks>
    public static IConfigurationBuilder AddMikroTikSources(this IConfigurationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
            .AddJsonFile(GetRoutersFilePath(), optional: true, reloadOnChange: false)
            .AddEnvironmentVariables()
            .AddEnvironmentVariables("MIKROTIK_");
    }

    /// <summary>
    /// Full path of the routers file: <c>MIKROTIK_ROUTERS_FILE</c> or <see cref="DefaultRoutersFile"/>. A relative
    /// path is resolved against the application directory, like appsettings.json.
    /// </summary>
    public static string GetRoutersFilePath()
    {
        var path = Environment.GetEnvironmentVariable(RoutersFileVariable);
        return Path.GetFullPath(
            string.IsNullOrWhiteSpace(path) ? DefaultRoutersFile : path.Trim(), AppContext.BaseDirectory);
    }

    /// <summary>Logs whether the routers file was found and how many routers are configured in total.</summary>
    public static void LogConfiguredRouters(ILogger logger, MikroTikOptions options)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(options);

        var path = GetRoutersFilePath();
        if (File.Exists(path))
        {
            LogRoutersFileLoaded(logger, path);
        }
        else
        {
            LogRoutersFileNotFound(logger, path, RoutersFileVariable);
        }

        LogPreconfiguredRouters(logger, options.Routers.Count);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Routers file loaded: {Path}")]
    private static partial void LogRoutersFileLoaded(ILogger logger, string path);

    [LoggerMessage(Level = LogLevel.Information,
        Message = "No routers file at {Path} (optional; set {Variable} to use another path)")]
    private static partial void LogRoutersFileNotFound(ILogger logger, string path, string variable);

    [LoggerMessage(Level = LogLevel.Information, Message = "Pre-configured routers: {Count}")]
    private static partial void LogPreconfiguredRouters(ILogger logger, int count);
}
