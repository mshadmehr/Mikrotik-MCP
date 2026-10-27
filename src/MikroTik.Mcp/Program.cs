using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MikroTik.Mcp.Configuration;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Connection;

var builder = Host.CreateEmptyApplicationBuilder(settings: null);

// Configuration: appsettings.json + optional routers file (MIKROTIK_ROUTERS_FILE) + environment variables
// (MIKROTIK__Routers__0__Host=...)
builder.Configuration.AddMikroTikSources();

// Logging to stderr only (stdout is reserved for MCP JSON-RPC)
builder.Logging
    .AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace)
    .SetMinimumLevel(LogLevel.Information);

// RouterOS services
builder.Services.Configure<MikroTikOptions>(
    builder.Configuration.GetSection(MikroTikOptions.SectionName));
builder.Services.AddSingleton<RouterOsConnectionPool>();
builder.Services.AddSingleton<IRouterManager, RouterManager>();

// MCP server
builder.Services.AddMcpServer()
    .AddCallToolFilter(ToolResultFilters.FlagErrors)
    .AddReadResourceFilter(RequestErrorFilters.ExplainResourceErrors)
    .AddGetPromptFilter(RequestErrorFilters.ExplainPromptErrors)
    .WithStdioServerTransport()
    .WithToolsFromAssembly()
    .WithPromptsFromAssembly()
    .WithResourcesFromAssembly();

var app = builder.Build();

ConfigurationSetup.LogConfiguredRouters(
    app.Services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(ConfigurationSetup).FullName!),
    app.Services.GetRequiredService<IOptions<MikroTikOptions>>().Value);

await app.RunAsync();
