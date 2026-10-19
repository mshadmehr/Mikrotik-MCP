using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using MikroTik.RouterOs.Api.Authentication;
using MikroTik.RouterOs.Api.Commands;
using MikroTik.RouterOs.Api.Connection;
using MikroTik.RouterOs.Api.Exceptions;
using MikroTik.RouterOs.Api.Protocol;

namespace MikroTik.RouterOs.Api;

/// <summary>
/// High-level client for communicating with a MikroTik RouterOS device.
/// Handles connection, authentication, command execution, and response parsing.
/// </summary>
/// <remarks>
/// Every command is sent with a unique <c>.tag</c>. A single background reader loop owns the socket and
/// routes each reply sentence to the channel of the command it belongs to, so any number of commands
/// (including long-running streams such as ping) can be in flight at the same time. Replies for tags that
/// are no longer registered (finished, cancelled or timed-out commands) are discarded, which keeps the
/// stream in sync after errors. If the socket fails, the connection is marked <see cref="ConnectionState.Faulted"/>
/// and all pending commands fail with <see cref="RouterOsConnectionException"/>.
/// </remarks>
public sealed class RouterOsApiClient : IRouterOsApiClient
{
    private readonly RouterOsConnection _connection;
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly ConcurrentDictionary<string, Channel<ApiSentence>> _pending = new();
    private CancellationTokenSource? _readerCts;
    private Task? _readerTask;
    private TimeSpan _commandTimeout = TimeSpan.FromSeconds(30);
    private int _nextTag;
    private int _disposed;

    public RouterOsApiClient()
    {
        _connection = new RouterOsConnection();
    }

    /// <summary>For testing — inject a connection.</summary>
    internal RouterOsApiClient(RouterOsConnection connection)
    {
        _connection = connection;
    }

    public ConnectionState State => _connection.State;

    public async Task ConnectAsync(ConnectionOptions options, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        _commandTimeout = options.CommandTimeout > TimeSpan.Zero ? options.CommandTimeout : Timeout.InfiniteTimeSpan;

        // One deadline for TCP connect + TLS handshake + login, so a router that accepts the socket
        // but never answers cannot hang the caller.
        using var connectCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        connectCts.CancelAfter(options.ConnectionTimeout);

        try
        {
            await _connection.ConnectAsync(options, connectCts.Token).ConfigureAwait(false);
            await LoginHandler.AuthenticateAsync(_connection, options.Username, options.Password, connectCts.Token)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            _connection.SetFaulted();
            throw new RouterOsConnectionException(
                $"Connection to {options.Host}:{options.Port} timed out after {options.ConnectionTimeout.TotalSeconds:0.#}s.",
                options.Host, options.Port);
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
        {
            _connection.SetFaulted();
            throw new RouterOsConnectionException(
                $"Failed to connect to {options.Host}:{options.Port}: {ex.Message}",
                options.Host, options.Port, ex);
        }
        catch
        {
            _connection.SetFaulted();
            throw;
        }

        _connection.SetConnected();
        StartReader();
    }

    public async Task DisconnectAsync(CancellationToken ct = default)
    {
        await StopReaderAsync().ConfigureAwait(false);
        FailAllPending(new RouterOsConnectionException("Disconnected.", _connection.Host, _connection.Port));
        await _connection.DisconnectAsync(ct).ConfigureAwait(false);
    }

    public async Task<ApiCommandResult> ExecuteAsync(ApiCommand command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var rows = new List<Dictionary<string, string>>();
        string? returnValue = null;

        await foreach (var sentence in RunAsync(command, ct).ConfigureAwait(false))
        {
            if (sentence.FirstWord == "!re")
            {
                rows.Add(sentence.GetAttributes());
            }
            else if (sentence.FirstWord == "!done")
            {
                returnValue = sentence.GetAttributes().GetValueOrDefault("ret");
            }
        }

        return ApiCommandResult.SuccessWithRows(rows, returnValue);
    }

    public async IAsyncEnumerable<ApiSentence> ExecuteStreamAsync(
        ApiCommand command, [EnumeratorCancellation] CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        await foreach (var sentence in RunAsync(command, ct).ConfigureAwait(false))
        {
            if (sentence.FirstWord == "!re")
            {
                yield return sentence;
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1)
        {
            return;
        }

        await StopReaderAsync().ConfigureAwait(false);
        FailAllPending(new RouterOsConnectionException(
            $"The connection to {_connection.Host}:{_connection.Port} was closed while the command was running " +
            "(the router stopped responding and the connection was replaced, or the session ended). Retry the call.",
            _connection.Host, _connection.Port));
        await _connection.DisposeAsync().ConfigureAwait(false);
    }

    // ---------------------------------------------------------------------------------------------
    // Command pipeline
    // ---------------------------------------------------------------------------------------------

    /// <summary>
    /// Sends one tagged command and yields its <c>!re</c> sentences followed by the final <c>!done</c>.
    /// Throws on <c>!trap</c>, <c>!fatal</c>, timeout or connection failure. When the command ends early
    /// (error, timeout, cancellation, or the consumer stops iterating) the router is told to <c>/cancel</c> it.
    /// </summary>
    private async IAsyncEnumerable<ApiSentence> RunAsync(
        ApiCommand command, [EnumeratorCancellation] CancellationToken ct)
    {
        if (_connection.State != ConnectionState.Connected)
        {
            throw new RouterOsConnectionException(
                $"Not connected (state: {_connection.State}).", _connection.Host, _connection.Port);
        }

        var tag = Interlocked.Increment(ref _nextTag).ToString(CultureInfo.InvariantCulture);
        command.Tag(tag);

        var channel = Channel.CreateUnbounded<ApiSentence>(
            new UnboundedChannelOptions { SingleReader = true, SingleWriter = true });
        _pending[tag] = channel;

        var finished = false;
        try
        {
            await WriteAsync(command.ToSentence(), ct).ConfigureAwait(false);

            while (true)
            {
                var sentence = await ReadNextAsync(channel.Reader, command.Command, ct).ConfigureAwait(false);

                switch (sentence.FirstWord)
                {
                    case "!re":
                        yield return sentence;
                        break;

                    case "!done":
                        finished = true;
                        yield return sentence;
                        yield break;

                    case "!trap":
                        finished = true; // RouterOS ends a trapped command with !done; it is discarded below
                        throw CreateApiException(sentence);

                    case "!fatal":
                        finished = true;
                        throw new RouterOsFatalException(
                            sentence.GetAttributes().GetValueOrDefault("message", "Fatal error"));

                    default:
                        // !empty and anything unknown: keep waiting for !done
                        break;
                }
            }
        }
        finally
        {
            _pending.TryRemove(tag, out _);
            channel.Writer.TryComplete();

            if (!finished && _connection.State == ConnectionState.Connected)
            {
                _ = CancelOnRouterAsync(tag);
            }
        }
    }

    private async Task<ApiSentence> ReadNextAsync(
        ChannelReader<ApiSentence> reader, string commandPath, CancellationToken ct)
    {
        using var idleCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        if (_commandTimeout != Timeout.InfiniteTimeSpan)
        {
            idleCts.CancelAfter(_commandTimeout);
        }

        try
        {
            while (true)
            {
                if (reader.TryRead(out var sentence))
                {
                    return sentence;
                }

                if (!await reader.WaitToReadAsync(idleCts.Token).ConfigureAwait(false))
                {
                    throw new RouterOsConnectionException(
                        "Connection closed while waiting for a response.", _connection.Host, _connection.Port);
                }
            }
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new RouterOsTimeoutException(
                $"No response from the router for {_commandTimeout.TotalSeconds:0.#}s while running '{commandPath}'.");
        }
    }

    private async Task WriteAsync(ApiSentence sentence, CancellationToken ct)
    {
        await _writeLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (_connection.State != ConnectionState.Connected)
            {
                throw new RouterOsConnectionException(
                    $"Not connected (state: {_connection.State}).", _connection.Host, _connection.Port);
            }

            // A cancelled write could leave half a sentence on the wire, so the write itself is not
            // cancellable by the caller; it is bounded by the command timeout instead.
            using var writeCts = new CancellationTokenSource();
            if (_commandTimeout != Timeout.InfiniteTimeSpan)
            {
                writeCts.CancelAfter(_commandTimeout);
            }

            await _connection.WriteSentenceAsync(sentence, writeCts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            MarkFaulted(new RouterOsTimeoutException("Timed out sending a command to the router."));
            throw new RouterOsTimeoutException("Timed out sending a command to the router.");
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
        {
            var failure = new RouterOsConnectionException(
                $"Connection to the router was lost: {ex.Message}", _connection.Host, _connection.Port, ex);
            MarkFaulted(failure);
            throw failure;
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private async Task CancelOnRouterAsync(string tag)
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            var cancel = new ApiCommand("/cancel").Attribute("tag", tag);
            cancel.Tag(Interlocked.Increment(ref _nextTag).ToString(CultureInfo.InvariantCulture));
            await WriteAsync(cancel.ToSentence(), cts.Token).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is RouterOsException or OperationCanceledException or ObjectDisposedException)
        {
            // Best effort only: the connection may already be gone.
        }
    }

    private static RouterOsApiException CreateApiException(ApiSentence trap)
    {
        var attrs = trap.GetAttributes();
        var message = attrs.GetValueOrDefault("message", "Unknown error");
        int? category = attrs.TryGetValue("category", out var c)
            && int.TryParse(c, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
        return new RouterOsApiException(message, category);
    }

    // ---------------------------------------------------------------------------------------------
    // Reader loop
    // ---------------------------------------------------------------------------------------------

    private void StartReader()
    {
        _readerCts = new CancellationTokenSource();
        var token = _readerCts.Token;
        _readerTask = Task.Run(() => ReadLoopAsync(token), CancellationToken.None);
    }

    private async Task StopReaderAsync()
    {
        var cts = _readerCts;
        var task = _readerTask;
        _readerCts = null;
        _readerTask = null;

        if (cts is null)
        {
            return;
        }

        try
        {
            await cts.CancelAsync().ConfigureAwait(false);
            if (task is not null)
            {
                // The loop may be blocked in a socket read; closing the connection (done by the caller)
                // unblocks it. Do not wait indefinitely here.
                await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(2))).ConfigureAwait(false);
            }
        }
        finally
        {
            cts.Dispose();
        }
    }

    private async Task ReadLoopAsync(CancellationToken ct)
    {
        Exception? failure = null;

        try
        {
            while (!ct.IsCancellationRequested)
            {
                var sentence = await _connection.ReadSentenceAsync(ct).ConfigureAwait(false);
                if (sentence is null)
                {
                    failure = new RouterOsConnectionException(
                        "Connection closed by the router.", _connection.Host, _connection.Port);
                    break;
                }

                if (sentence.FirstWord == "!fatal")
                {
                    var text = string.Join(' ', sentence.Skip(1));
                    failure = new RouterOsFatalException(
                        string.IsNullOrWhiteSpace(text) ? "Fatal error reported by the router." : text);
                    break;
                }

                var tag = sentence.Tag;
                if (tag is not null && _pending.TryGetValue(tag, out var channel))
                {
                    channel.Writer.TryWrite(sentence);
                }

                // Sentences without a (known) tag belong to finished/cancelled commands and are dropped.
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return;
        }
        catch (Exception ex)
        {
            failure = new RouterOsConnectionException(
                $"Connection to the router was lost: {ex.Message}", _connection.Host, _connection.Port, ex);
        }

        if (failure is not null && !ct.IsCancellationRequested)
        {
            MarkFaulted(failure);
        }
    }

    private void MarkFaulted(Exception failure)
    {
        _connection.SetFaulted();
        FailAllPending(failure);
    }

    private void FailAllPending(Exception failure)
    {
        foreach (var (tag, channel) in _pending)
        {
            channel.Writer.TryComplete(failure);
            _pending.TryRemove(tag, out _);
        }
    }
}
