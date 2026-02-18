using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MikroTik.Mcp.Configuration;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Connection;

namespace MikroTik.Mcp.Services;

/// <summary>
/// Manages connections to multiple MikroTik routers.
/// Connections can come from configuration (auto-connect) or be created dynamically via tools.
/// </summary>
public sealed partial class RouterManager : IRouterManager, IAsyncDisposable
{
    private readonly RouterOsConnectionPool _pool;
    private readonly ConcurrentDictionary<string, ConnectionOptions> _named = new(StringComparer.OrdinalIgnoreCase);
    private readonly ILogger<RouterManager> _logger;
    private string? _defaultIdentifier;

    public RouterManager(
        RouterOsConnectionPool pool,
        IOptions<MikroTikOptions> options,
        ILogger<RouterManager> logger)
    {
        _pool = pool;
        _logger = logger;

        // Register pre-configured routers (don't auto-connect, just register names)
        foreach (var router in options.Value.Routers)
        {
            var connOptions = new ConnectionOptions
            {
                Host = router.Host,
                Port = router.Port,
                Username = router.Username,
                Password = router.Password,
                UseSsl = router.UseSsl,
                ConnectionTimeout = TimeSpan.FromMilliseconds(options.Value.ConnectionTimeoutMs),
                CommandTimeout = TimeSpan.FromMilliseconds(options.Value.CommandTimeoutMs),
            };

            var identifier = string.IsNullOrWhiteSpace(router.Name)
                ? $"{router.Host}:{router.Port}"
                : router.Name;

            _named[identifier] = connOptions;
            _defaultIdentifier ??= identifier;
        }
    }

    public async Task<string> ConnectAsync(
        string host, int port, string username, string password,
        bool useSsl, string? name = null, CancellationToken ct = default)
    {
        var options = new ConnectionOptions
        {
            Host = host,
            Port = port,
            Username = username,
            Password = password,
            UseSsl = useSsl,
        };

        var identifier = name ?? $"{host}:{port}";
        _named[identifier] = options;

        await _pool.GetClientAsync(options, ct).ConfigureAwait(false);

        _defaultIdentifier ??= identifier;
        LogRouterConnected(_logger, identifier);

        return identifier;
    }

    public async Task DisconnectAsync(string routerIdentifier, CancellationToken ct = default)
    {
        if (!_named.TryRemove(routerIdentifier, out var options))
        {
            throw new KeyNotFoundException($"No router found with identifier '{routerIdentifier}'.");
        }

        await _pool.RemoveAsync(options, ct).ConfigureAwait(false);

        if (_defaultIdentifier == routerIdentifier)
        {
            _defaultIdentifier = _named.Keys.FirstOrDefault();
        }
    }

    public IRouterOsApiClient GetClient(string routerIdentifier)
    {
        if (!_named.TryGetValue(routerIdentifier, out var options))
        {
            throw new KeyNotFoundException($"No router found with identifier '{routerIdentifier}'.");
        }

        // GetClientAsync will return existing connected client or create new one
        // We call it synchronously here via .Result since the pool handles double-checked locking
        // This is safe because the pool's GetClientAsync only blocks on first connection
        return _pool.GetClientAsync(options).GetAwaiter().GetResult();
    }

    public IReadOnlyList<RouterConnectionInfo> ListConnections()
    {
        var connections = _pool.GetAll();
        var result = new List<RouterConnectionInfo>();

        foreach (var (identifier, options) in _named)
        {
            var key = $"{options.Host}:{options.Port}";
            var state = connections.TryGetValue(key, out var pooled)
                ? pooled.Client.State.ToString()
                : "NotConnected";

            result.Add(new RouterConnectionInfo(
                identifier,
                identifier.Contains(':') ? null : identifier,
                options.Host,
                options.Port,
                options.UseSsl,
                state));
        }

        return result;
    }

    public IRouterOsApiClient GetDefaultClient()
    {
        if (_defaultIdentifier is null)
        {
            throw new InvalidOperationException(
                "No router connections configured. Use the 'connect' tool to connect to a router first.");
        }
        return GetClient(_defaultIdentifier);
    }

    public RouterCredentials GetCredentials(string routerIdentifier)
    {
        if (!_named.TryGetValue(routerIdentifier, out var options))
        {
            throw new KeyNotFoundException($"No router found with identifier '{routerIdentifier}'.");
        }

        return new RouterCredentials(options.Host, options.Username, options.Password);
    }

    public RouterCredentials GetDefaultCredentials()
    {
        if (_defaultIdentifier is null)
        {
            throw new InvalidOperationException(
                "No router connections configured. Use the 'connect' tool to connect to a router first.");
        }
        return GetCredentials(_defaultIdentifier);
    }

    public async ValueTask DisposeAsync()
    {
        await _pool.DisposeAsync().ConfigureAwait(false);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Router connected: {Identifier}")]
    private static partial void LogRouterConnected(ILogger logger, string identifier);
}
