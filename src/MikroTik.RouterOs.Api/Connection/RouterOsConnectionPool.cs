using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace MikroTik.RouterOs.Api.Connection;

/// <summary>
/// Manages a pool of RouterOS API client connections.
/// Each router (identified by host:port) gets its own client instance.
/// </summary>
public sealed partial class RouterOsConnectionPool : IAsyncDisposable
{
    private readonly ConcurrentDictionary<string, PooledConnection> _connections = new();
    private readonly ILogger<RouterOsConnectionPool> _logger;
    private readonly SemaphoreSlim _connectLock = new(1, 1);

    public RouterOsConnectionPool(ILogger<RouterOsConnectionPool>? logger = null)
    {
        _logger = logger ?? NullLogger<RouterOsConnectionPool>.Instance;
    }

    /// <summary>
    /// Gets or creates a connected client for the given connection options.
    /// </summary>
    public async Task<IRouterOsApiClient> GetClientAsync(
        ConnectionOptions options, CancellationToken ct = default)
    {
        var key = GetKey(options);

        if (_connections.TryGetValue(key, out var existing) && existing.Client.State == ConnectionState.Connected)
        {
            return existing.Client;
        }

        await _connectLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            // Double-check after acquiring lock
            if (_connections.TryGetValue(key, out existing) && existing.Client.State == ConnectionState.Connected)
            {
                return existing.Client;
            }

            // Clean up existing faulted connection if any
            if (existing is not null)
            {
                LogReplacingFaultedConnection(_logger, options.Host, options.Port);
                await existing.Client.DisposeAsync().ConfigureAwait(false);
                _connections.TryRemove(key, out _);
            }

            var client = new RouterOsApiClient();
            LogConnecting(_logger, options.Host, options.Port, options.UseSsl);

            await client.ConnectAsync(options, ct).ConfigureAwait(false);

            var pooled = new PooledConnection(client, options);
            _connections[key] = pooled;

            LogConnected(_logger, options.Host, options.Port);
            return client;
        }
        finally
        {
            _connectLock.Release();
        }
    }

    /// <summary>
    /// Disconnects and removes a client from the pool.
    /// </summary>
    public async Task RemoveAsync(ConnectionOptions options, CancellationToken ct = default)
    {
        var key = GetKey(options);
        if (_connections.TryRemove(key, out var pooled))
        {
            await pooled.Client.DisconnectAsync(ct).ConfigureAwait(false);
            await pooled.Client.DisposeAsync().ConfigureAwait(false);
            LogDisconnected(_logger, options.Host, options.Port);
        }
    }

    /// <summary>
    /// Disconnects and removes a client by its key.
    /// </summary>
    public async Task RemoveByKeyAsync(string key, CancellationToken ct = default)
    {
        if (_connections.TryRemove(key, out var pooled))
        {
            await pooled.Client.DisconnectAsync(ct).ConfigureAwait(false);
            await pooled.Client.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Gets all active connections.
    /// </summary>
    public IReadOnlyDictionary<string, PooledConnection> GetAll() => _connections;

    public async ValueTask DisposeAsync()
    {
        _connectLock.Dispose();
        foreach (var (_, pooled) in _connections)
        {
            await pooled.Client.DisposeAsync().ConfigureAwait(false);
        }
        _connections.Clear();
    }

    private static string GetKey(ConnectionOptions options) => $"{options.Host}:{options.Port}";

    public sealed record PooledConnection(RouterOsApiClient Client, ConnectionOptions Options);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Replacing faulted connection to {Host}:{Port}")]
    private static partial void LogReplacingFaultedConnection(ILogger logger, string host, int port);

    [LoggerMessage(Level = LogLevel.Information, Message = "Connecting to {Host}:{Port} (SSL: {UseSsl})")]
    private static partial void LogConnecting(ILogger logger, string host, int port, bool useSsl);

    [LoggerMessage(Level = LogLevel.Information, Message = "Connected to {Host}:{Port}")]
    private static partial void LogConnected(ILogger logger, string host, int port);

    [LoggerMessage(Level = LogLevel.Information, Message = "Disconnected from {Host}:{Port}")]
    private static partial void LogDisconnected(ILogger logger, string host, int port);
}
