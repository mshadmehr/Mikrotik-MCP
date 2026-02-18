using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using MikroTik.RouterOs.Api.Commands;

namespace MikroTik.RouterOs.Api.Connection;

/// <summary>
/// Manages a pool of RouterOS API client connections.
/// Each router (identified by host:port) gets its own client instance.
/// Provides background keepalive probes and automatic reconnection with exponential backoff.
/// </summary>
public sealed partial class RouterOsConnectionPool : IAsyncDisposable
{
    private readonly ConcurrentDictionary<string, PooledConnection> _connections = new();
    private readonly ILogger<RouterOsConnectionPool> _logger;
    private readonly SemaphoreSlim _connectLock = new(1, 1);
    private readonly TimeSpan _keepaliveInterval;
    private readonly CancellationTokenSource _keepaliveCts = new();
    private Task? _keepaliveTask;
    private int _keepaliveStarted;

    private const double BaseBackoffSeconds = 1.0;
    private const double MaxBackoffSeconds = 60.0;
    private const double JitterFactor = 0.25;

    public RouterOsConnectionPool(
        ILogger<RouterOsConnectionPool>? logger = null,
        TimeSpan? keepaliveInterval = null)
    {
        _logger = logger ?? NullLogger<RouterOsConnectionPool>.Instance;
        _keepaliveInterval = keepaliveInterval ?? TimeSpan.FromSeconds(30);
    }

    /// <summary>
    /// Gets or creates a connected client for the given connection options.
    /// If the existing connection is faulted, attempts automatic reconnection with exponential backoff.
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

            var client = await ConnectWithBackoffAsync(options, ct).ConfigureAwait(false);

            var pooled = new PooledConnection(client, options);
            _connections[key] = pooled;

            EnsureKeepaliveStarted();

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
        try { _connectLock.Dispose(); } catch (ObjectDisposedException) { }

        foreach (var (_, pooled) in _connections)
        {
            await pooled.Client.DisposeAsync().ConfigureAwait(false);
        }

        _connections.Clear();
    }

    /// <summary>
    /// Creates a new client and connects with exponential backoff retry logic.
    /// </summary>
    private async Task<RouterOsApiClient> ConnectWithBackoffAsync(
        ConnectionOptions options, CancellationToken ct)
    {
        var attempt = 0;

        while (true)
        {
            var client = new RouterOsApiClient();
            try
            {
                LogConnecting(_logger, options.Host, options.Port, options.UseSsl);
                await client.ConnectAsync(options, ct).ConfigureAwait(false);
                if (attempt > 0)
                {
                    LogReconnected(_logger, options.Host, options.Port, attempt);
                }
                return client;
            }
            catch (OperationCanceledException)
            {
                await client.DisposeAsync().ConfigureAwait(false);
                throw;
            }
            catch (Exception ex)
            {
                await client.DisposeAsync().ConfigureAwait(false);
                attempt++;
                var delay = CalculateBackoff(attempt);
                LogReconnectAttemptFailed(_logger, options.Host, options.Port, attempt, delay, ex);
                await Task.Delay(delay, ct).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// Calculates the backoff delay with jitter for a given attempt number.
    /// </summary>
    private static TimeSpan CalculateBackoff(int attempt)
    {
        var exponential = Math.Min(
            BaseBackoffSeconds * Math.Pow(2, attempt - 1),
            MaxBackoffSeconds);

        var jitter = exponential * JitterFactor * Random.Shared.NextDouble();
        return TimeSpan.FromSeconds(exponential + jitter);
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
            var command = new ApiCommand("/system/identity/print").Tag("keepalive");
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
    /// Disposes a faulted pooled connection and replaces it with a new one using backoff retry.
    /// </summary>
    private async Task ReconnectPooledAsync(
        string key, PooledConnection pooled, CancellationToken ct)
    {
        var options = pooled.Options;
        LogReconnecting(_logger, options.Host, options.Port);

        try
        {
            await pooled.Client.DisposeAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            LogDisposeError(_logger, options.Host, options.Port, ex);
        }

        try
        {
            var newClient = await ConnectWithBackoffAsync(options, ct).ConfigureAwait(false);
            var newPooled = new PooledConnection(newClient, options);
            _connections[key] = newPooled;
            LogReconnected(_logger, options.Host, options.Port, 0);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Pool is shutting down; remove the stale entry
            _connections.TryRemove(key, out _);
        }
        catch (Exception ex)
        {
            // Reconnection failed after all retries exhausted (should not happen with infinite backoff,
            // but guard against unexpected errors). Remove from pool so next GetClientAsync retries.
            _connections.TryRemove(key, out _);
            LogReconnectGaveUp(_logger, options.Host, options.Port, ex);
        }
    }

    private static string GetKey(ConnectionOptions options) => $"{options.Host}:{options.Port}";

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

    [LoggerMessage(Level = LogLevel.Warning, Message = "Reconnect attempt {Attempt} to {Host}:{Port} failed, retrying in {Delay}")]
    private static partial void LogReconnectAttemptFailed(ILogger logger, string host, int port, int attempt, TimeSpan delay, Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "Successfully reconnected to {Host}:{Port} after {Attempts} retries")]
    private static partial void LogReconnected(ILogger logger, string host, int port, int attempts);

    [LoggerMessage(Level = LogLevel.Error, Message = "Gave up reconnecting to {Host}:{Port}")]
    private static partial void LogReconnectGaveUp(ILogger logger, string host, int port, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Error disposing faulted connection to {Host}:{Port}")]
    private static partial void LogDisposeError(ILogger logger, string host, int port, Exception exception);
}
