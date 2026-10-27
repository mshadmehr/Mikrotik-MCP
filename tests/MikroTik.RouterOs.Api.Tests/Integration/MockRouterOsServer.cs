using System.Collections.Concurrent;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using MikroTik.RouterOs.Api.Protocol;

namespace MikroTik.RouterOs.Api.Tests.Integration;

/// <summary>
/// A mock TCP server that speaks the RouterOS API wire protocol.
/// Listens on a random available port, accepts any number of connections and answers commands like a
/// real router: every reply carries the <c>.tag</c> of the request, commands run concurrently, long-running
/// commands can be streamed and are stopped by <c>/cancel =tag=X</c>. With a server certificate it speaks API-SSL.
/// </summary>
public sealed class MockRouterOsServer : IAsyncDisposable
{
    private readonly TcpListener listener;
    private readonly X509Certificate2? serverCertificate;
    private readonly Dictionary<string, Func<ApiSentence, List<ApiSentence>>> handlers = new();
    private readonly Dictionary<string, Func<ApiSentence, CancellationToken, IAsyncEnumerable<ApiSentence>>> streams = new();
    private readonly HashSet<string> silentCommands = [];
    private readonly ConcurrentBag<ApiSentence> received = [];
    private readonly ConcurrentDictionary<int, Session> sessions = new();
    private readonly CancellationTokenSource cts = new();
    private Task? acceptTask;
    private int nextSessionId;

    /// <param name="serverCertificate">When set, every connection starts with a TLS handshake using this certificate.</param>
    public MockRouterOsServer(X509Certificate2? serverCertificate = null)
    {
        listener = new TcpListener(IPAddress.Loopback, 0);
        this.serverCertificate = serverCertificate;
    }

    /// <summary>The port the server is listening on (available after Start).</summary>
    public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

    /// <summary>Every command sentence received so far (all connections).</summary>
    public IReadOnlyCollection<ApiSentence> ReceivedCommands => received;

    /// <summary>Number of connections accepted so far.</summary>
    public int AcceptedConnections => nextSessionId;

    /// <summary>
    /// Configures the server to respond with the sentences returned by <paramref name="handler"/> when it
    /// receives a command whose first word matches <paramref name="command"/>.
    /// </summary>
    public void OnCommand(string command, Func<ApiSentence, List<ApiSentence>> handler)
    {
        handlers[command] = handler;
    }

    /// <summary>Responds with fixed sentences for the given command.</summary>
    public void OnCommand(string command, params ApiSentence[] responses)
    {
        handlers[command] = _ => [.. responses];
    }

    /// <summary>
    /// Registers a long-running command: sentences are written as the async sequence produces them and the
    /// final <c>!done</c> is added automatically. The token is cancelled by <c>/cancel</c> or disconnect.
    /// </summary>
    public void OnStream(string command, Func<ApiSentence, CancellationToken, IAsyncEnumerable<ApiSentence>> handler)
    {
        streams[command] = handler;
    }

    /// <summary>Commands that are read but never answered (a stalled router).</summary>
    public void Silent(string command) => silentCommands.Add(command);

    /// <summary>Abruptly closes every open connection (router reboot / network drop).</summary>
    public void DropConnections()
    {
        foreach (var session in sessions.Values)
        {
            session.Close();
        }
    }

    /// <summary>
    /// Starts the mock server. Configures a default login handler that responds with !done.
    /// </summary>
    public void Start()
    {
        if (!handlers.ContainsKey("/login"))
        {
            handlers["/login"] = _ => [new ApiSentence("!done")];
        }

        listener.Start();
        acceptTask = Task.Run(() => AcceptLoopAsync(cts.Token));
    }

    private async Task AcceptLoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                var tcp = await listener.AcceptTcpClientAsync(ct).ConfigureAwait(false);
                var id = Interlocked.Increment(ref nextSessionId);
                var session = new Session(tcp);
                sessions[id] = session;
                _ = Task.Run(() => RunSessionAsync(session, ct), CancellationToken.None);
            }
        }
        catch (OperationCanceledException)
        {
            // Expected on shutdown
        }
        catch (ObjectDisposedException)
        {
            // Listener stopped
        }
        catch (SocketException)
        {
            // Listener stopped
        }
    }

    private async Task RunSessionAsync(Session session, CancellationToken serverCt)
    {
        using var sessionCts = CancellationTokenSource.CreateLinkedTokenSource(serverCt);
        var running = new ConcurrentDictionary<string, CancellationTokenSource>();
        Stream transport = session.Stream;

        if (serverCertificate is not null)
        {
            var ssl = new SslStream(transport, leaveInnerStreamOpen: false);
            try
            {
                await ssl.AuthenticateAsServerAsync(serverCertificate).WaitAsync(sessionCts.Token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is AuthenticationException or IOException or OperationCanceledException)
            {
                // The client rejected the certificate (or went away) during the handshake.
                await ssl.DisposeAsync().ConfigureAwait(false);
                session.Close();
                return;
            }

            transport = ssl;
        }

        var reader = new ApiSentenceReader(transport);
        var writer = new ApiSentenceWriter(transport);

        async Task SendAsync(IEnumerable<ApiSentence> sentences, string? tag)
        {
            await session.WriteLock.WaitAsync(sessionCts.Token).ConfigureAwait(false);
            try
            {
                foreach (var sentence in sentences)
                {
                    await writer.WriteSentenceAsync(Tagged(sentence, tag), sessionCts.Token).ConfigureAwait(false);
                }
            }
            finally
            {
                session.WriteLock.Release();
            }
        }

        try
        {
            while (!sessionCts.IsCancellationRequested)
            {
                var sentence = await reader.ReadSentenceAsync(sessionCts.Token).ConfigureAwait(false);
                if (sentence is null)
                {
                    break;
                }

                received.Add(sentence);
                var command = sentence.FirstWord;
                var tag = sentence.Tag;

                if (command == "/cancel")
                {
                    var target = sentence.GetAttributes().GetValueOrDefault("tag");
                    if (target is not null && running.TryGetValue(target, out var targetCts))
                    {
                        await targetCts.CancelAsync().ConfigureAwait(false);
                    }

                    await SendAsync([new ApiSentence("!done")], tag).ConfigureAwait(false);
                    continue;
                }

                if (command is not null && silentCommands.Contains(command))
                {
                    continue;
                }

                if (command is not null && streams.TryGetValue(command, out var stream))
                {
                    var streamCts = CancellationTokenSource.CreateLinkedTokenSource(sessionCts.Token);
                    if (tag is not null)
                    {
                        running[tag] = streamCts;
                    }

                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            await foreach (var item in stream(sentence, streamCts.Token).ConfigureAwait(false))
                            {
                                await SendAsync([item], tag).ConfigureAwait(false);
                            }

                            await SendAsync([new ApiSentence("!done")], tag).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException)
                        {
                            if (!sessionCts.IsCancellationRequested)
                            {
                                // RouterOS answers a cancelled command with an "interrupted" trap and !done.
                                await SendAsync(
                                    [new ApiSentence("!trap", "=message=interrupted"), new ApiSentence("!done")], tag)
                                    .ConfigureAwait(false);
                            }
                        }
                        catch (Exception ex) when (ex is IOException or ObjectDisposedException or OperationCanceledException)
                        {
                            // connection gone
                        }
                        finally
                        {
                            if (tag is not null)
                            {
                                running.TryRemove(tag, out _);
                            }

                            streamCts.Dispose();
                        }
                    }, CancellationToken.None);
                    continue;
                }

                if (command is not null && handlers.TryGetValue(command, out var handler))
                {
                    await SendAsync(handler(sentence), tag).ConfigureAwait(false);
                }
                else
                {
                    // Unknown command: respond like RouterOS with !trap then !done
                    await SendAsync(
                        [new ApiSentence("!trap", "=message=unknown command"), new ApiSentence("!done")], tag)
                        .ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected on shutdown
        }
        catch (IOException)
        {
            // Client disconnected
        }
        catch (ObjectDisposedException)
        {
            // Closed
        }
        finally
        {
            await sessionCts.CancelAsync().ConfigureAwait(false);
            session.Close();
        }
    }

    private static ApiSentence Tagged(ApiSentence sentence, string? tag)
    {
        if (tag is null || sentence.Tag is not null)
        {
            return sentence;
        }

        var words = new List<string>(sentence) { $".tag={tag}" };
        return new ApiSentence(words);
    }

    public async ValueTask DisposeAsync()
    {
        await cts.CancelAsync().ConfigureAwait(false);
        listener.Stop();

        foreach (var session in sessions.Values)
        {
            session.Close();
        }

        if (acceptTask is not null)
        {
            try
            {
                await acceptTask.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
            }
            catch (TimeoutException)
            {
                // Server task did not complete in time; acceptable during test teardown
            }
            catch (OperationCanceledException)
            {
                // Expected
            }
        }

        cts.Dispose();
    }

    private sealed class Session(TcpClient tcp)
    {
        public NetworkStream Stream { get; } = tcp.GetStream();
        public SemaphoreSlim WriteLock { get; } = new(1, 1);

        public void Close()
        {
            try { tcp.Close(); } catch (ObjectDisposedException) { /* already closed */ }
        }
    }
}
