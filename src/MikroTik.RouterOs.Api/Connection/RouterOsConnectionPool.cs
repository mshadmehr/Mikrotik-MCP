using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using MikroTik.RouterOs.Api.Commands;

namespace MikroTik.RouterOs.Api.Connection;

/// <summary>
/// Manages a pool of RouterOS API client connections.
/// Each distinct endpoint + credential set (see <see cref="GetKey"/>) gets its own client instance, so a
/// connection is never reused for a caller that supplied different credentials.
/// Provides background keepalive probes; a dead connection is replaced on next use or by the keepalive.
/// </summary>
public sealed partial class RouterOsConnectionPool : IAsyncDisposable
{
    private readonly ConcurrentDictionary<string, PooledConnection> _connections = new();
    private readonly ILogger<RouterOsConnectionPool> _logger;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _connectLocks = new();
    private readonly TimeSpan _keepaliveInterval;
    private readonly CancellationTokenSource _keepaliveCts = new();
    private Task? _keepaliveTask;
    private int _keepaliveStarted;

    public RouterOsConnectionPool(
        ILogger<RouterOsConnectionPool>? logger = null,
        TimeSpan? keepaliveInterval = null)
    {
        _logger = logger ?? NullLogger<RouterOsConnectionPool>.Instance;
        _keepaliveInterval = keepaliveInterval ?? TimeSpan.FromSeconds(30);
    }

    /// <summary>
    /// Gets or creates a connected client for the given connection options.
    /// A dead (faulted) pooled connection is replaced. Connecting is a single attempt bounded by
    /// <see cref="ConnectionOptions.ConnectionTimeout"/>; failures (network, TLS, login) are thrown to the caller.
    /// </summary>
    public async Task<IRouterOsApiClient> GetClientAsync(
        ConnectionOptions options, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        var key = GetKey(options);

        if (_connections.TryGetValue(key, out var existing) && existing.Client.State == ConnectionState.Connected)
        {
            return existing.Client;
        }

        // One lock per router so a slow or failing router never blocks connecting to another one.
        var connectLock = _connectLocks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
        await connectLock.WaitAsync(ct).ConfigureAwait(false);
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
                _connections.TryRemove(key, out _);
                await SafeDisposeAsync(existing.Client, options).ConfigureAwait(false);
            }

            var client = await ConnectOnceAsync(options, ct).ConfigureAwait(false);

            _connections[key] = new PooledConnection(client, options);

            EnsureKeepaliveStarted();

            LogConnected(_logger, options.Host, options.Port);
            return client;
        }
        finally
        {
            connectLock.Release();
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
        try
        {
            await _keepaliveCts.CancelAsync().ConfigureAwait(false);
        }
        catch (ObjectDisposedException)
        {
            // Already disposed
        }

        if (_keepaliveTask is not null)
        {
            try
            {
                await _keepaliveTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Expected during shutdown
            }
            catch (ObjectDisposedException)
            {
                // Already disposed
            }
        }

        try { _keepaliveCts.Dispose(); } catch (ObjectDisposedException) { }

        foreach (var (_, pooled) in _connections)
        {
            await pooled.Client.DisposeAsync().ConfigureAwait(false);
        }

        _connections.Clear();
    }

    /// <summary>
    /// Creates a new client and connects once. On failure the half-open client is disposed and the
    /// original exception (login failure, connection refused, timeout, TLS error) is thrown.
    /// </summary>
    private async Task<RouterOsApiClient> ConnectOnceAsync(ConnectionOptions options, CancellationToken ct)
    {
        var client = new RouterOsApiClient();
        try
        {
            LogConnecting(_logger, options.Host, options.Port, options.UseSsl);
            await client.ConnectAsync(options, ct).ConfigureAwait(false);
            return client;
        }
        catch
        {
            await SafeDisposeAsync(client, options).ConfigureAwait(false);
            throw;
        }
    }

    private async Task SafeDisposeAsync(RouterOsApiClient client, ConnectionOptions options)
    {
        try
        {
            await client.DisposeAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            LogDisposeError(_logger, options.Host, options.Port, ex);
        }
    }

    /// <summary>
    /// Ensures the background keepalive loop is running. Thread-safe via Interlocked.
    /// </summary>
    private void EnsureKeepaliveStarted()
    {
        if (Interlocked.CompareExchange(ref _keepaliveStarted, 1, 0) == 0)
        {
            _keepaliveTask = Task.Run(() => KeepaliveLoopAsync(_keepaliveCts.Token));
            LogKeepaliveStarted(_logger, _keepaliveInterval.TotalSeconds);
        }
    }

    /// <summary>
    /// Background loop that periodically probes all pooled connections with a lightweight command.
    /// Faulted connections are automatically reconnected with exponential backoff.
    /// </summary>
    private async Task KeepaliveLoopAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(_keepaliveInterval);

        try
        {
            while (await timer.WaitForNextTickAsync(ct).ConfigureAwait(false))
            {
                // Snapshot the current connections to avoid holding locks during probes
                var snapshot = _connections.ToArray();

                foreach (var (key, pooled) in snapshot)
                {
                    if (ct.IsCancellationRequested)
                    {
                        return;
                    }

                    await ProbeOrReconnectAsync(key, pooled, ct).ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Normal shutdown
        }
    }

    /// <summary>
    /// Probes a single pooled connection with a keepalive command.
    /// If the connection is faulted or the probe fails, attempts reconnection.
    /// </summary>
    private async Task ProbeOrReconnectAsync(
        string key, PooledConnection pooled, CancellationToken ct)
    {
        var options = pooled.Options;

        if (pooled.Client.State == ConnectionState.Faulted)
        {
            LogKeepaliveDetectedFaulted(_logger, options.Host, options.Port);
            await ReconnectPooledAsync(key, pooled, ct).ConfigureAwait(false);
            return;
        }

        if (pooled.Client.State != ConnectionState.Connected)
        {
            return;
        }

        try
        {
            var command = new ApiCommand("/system/identity/print");
            using var probeCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            probeCts.CancelAfter(TimeSpan.FromSeconds(10));
            await pooled.Client.ExecuteAsync(command, probeCts.Token).ConfigureAwait(false);
            LogKeepaliveSuccess(_logger, options.Host, options.Port);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw; // Pool is shutting down, propagate
        }
        catch (Exception ex)
        {
            LogKeepaliveProbeFailed(_logger, options.Host, options.Port, ex);
            await ReconnectPooledAsync(key, pooled, ct).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Disposes a faulted pooled connection and replaces it with a new one (single attempt).
    /// If the attempt fails the entry is dropped; the next tool call reconnects on demand and reports the error.
    /// </summary>
    private async Task ReconnectPooledAsync(
        string key, PooledConnection pooled, CancellationToken ct)
    {
        var options = pooled.Options;
        LogReconnecting(_logger, options.Host, options.Port);

        var connectLock = _connectLocks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
        await connectLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            // A caller may already have replaced the connection while we were waiting.
            if (!_connections.TryGetValue(key, out var current) || !ReferenceEquals(current, pooled))
            {
                return;
            }

            await SafeDisposeAsync(pooled.Client, options).ConfigureAwait(false);

            try
            {
                var newClient = await ConnectOnceAsync(options, ct).ConfigureAwait(false);
                _connections[key] = new PooledConnection(newClient, options);
                LogReconnected(_logger, options.Host, options.Port, 0);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                _connections.TryRemove(key, out _);
            }
            catch (Exception ex)
            {
                _connections.TryRemove(key, out _);
                LogReconnectGaveUp(_logger, options.Host, options.Port, ex);
            }
        }
        finally
        {
            connectLock.Release();
        }
    }

    /// <summary>
    /// Identifies a pooled connection: endpoint + TLS mode (including whether the certificate is validated) + user +
    /// a hash of the password. Different credentials therefore never share (or reuse) a connection, a wrong password
    /// always goes through the login handshake, and a connection opened without certificate validation is never
    /// handed to a caller that asked for validation. The password itself is not kept in the key.
    /// </summary>
    public static string GetKey(ConnectionOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var hash = Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(options.Password)))[..12];
        var mode = !options.UseSsl ? "plain" : options.ValidateCertificate ? "tls" : "tls-unverified";
        return $"{options.Host}:{options.Port}|{mode}|{options.Username}|{hash}";
    }

    public sealed record PooledConnection(RouterOsApiClient Client, ConnectionOptions Options);

    // --- Existing log messages ---

    [LoggerMessage(Level = LogLevel.Warning, Message = "Replacing faulted connection to {Host}:{Port}")]
    private static partial void LogReplacingFaultedConnection(ILogger logger, string host, int port);

    [LoggerMessage(Level = LogLevel.Information, Message = "Connecting to {Host}:{Port} (SSL: {UseSsl})")]
    private static partial void LogConnecting(ILogger logger, string host, int port, bool useSsl);

    [LoggerMessage(Level = LogLevel.Information, Message = "Connected to {Host}:{Port}")]
    private static partial void LogConnected(ILogger logger, string host, int port);

    [LoggerMessage(Level = LogLevel.Information, Message = "Disconnected from {Host}:{Port}")]
    private static partial void LogDisconnected(ILogger logger, string host, int port);

    // --- Keepalive log messages ---

    [LoggerMessage(Level = LogLevel.Information, Message = "Keepalive background task started with interval {IntervalSeconds}s")]
    private static partial void LogKeepaliveStarted(ILogger logger, double intervalSeconds);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Keepalive probe succeeded for {Host}:{Port}")]
    private static partial void LogKeepaliveSuccess(ILogger logger, string host, int port);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Keepalive probe failed for {Host}:{Port}")]
    private static partial void LogKeepaliveProbeFailed(ILogger logger, string host, int port, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Keepalive detected faulted connection to {Host}:{Port}")]
    private static partial void LogKeepaliveDetectedFaulted(ILogger logger, string host, int port);

    // --- Reconnection log messages ---

    [LoggerMessage(Level = LogLevel.Information, Message = "Attempting reconnection to {Host}:{Port}")]
    private static partial void LogReconnecting(ILogger logger, string host, int port);

    [LoggerMessage(Level = LogLevel.Information, Message = "Successfully reconnected to {Host}:{Port} after {Attempts} retries")]
    private static partial void LogReconnected(ILogger logger, string host, int port, int attempts);

    [LoggerMessage(Level = LogLevel.Error, Message = "Reconnect to {Host}:{Port} failed; will reconnect on next use")]
    private static partial void LogReconnectGaveUp(ILogger logger, string host, int port, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Error disposing faulted connection to {Host}:{Port}")]
    private static partial void LogDisposeError(ILogger logger, string host, int port, Exception exception);
}
