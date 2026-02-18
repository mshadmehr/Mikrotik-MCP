using System.Net;
using System.Net.Sockets;
using MikroTik.RouterOs.Api.Protocol;

namespace MikroTik.RouterOs.Api.Tests.Integration;

/// <summary>
/// A mock TCP server that speaks the RouterOS API wire protocol.
/// Listens on a random available port, accepts a single connection,
/// reads incoming sentences, and responds according to configured handlers.
/// </summary>
public sealed class MockRouterOsServer : IAsyncDisposable
{
    private readonly TcpListener listener;
    private readonly Dictionary<string, Func<ApiSentence, List<ApiSentence>>> handlers = new();
    private readonly CancellationTokenSource cts = new();
    private TcpClient? client;
    private NetworkStream? stream;
    private Task? serverTask;

    public MockRouterOsServer()
    {
        listener = new TcpListener(IPAddress.Loopback, 0);
    }

    /// <summary>The port the server is listening on (available after Start).</summary>
    public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

    /// <summary>
    /// Configures the server to respond with the given sentences when it receives
    /// a command sentence whose first word matches the specified command.
    /// </summary>
    public void OnCommand(string command, Func<ApiSentence, List<ApiSentence>> handler)
    {
        handlers[command] = handler;
    }

    /// <summary>
    /// Configures the server to respond with fixed sentences when it receives
    /// a command whose first word matches the specified command.
    /// </summary>
    public void OnCommand(string command, params ApiSentence[] responses)
    {
        handlers[command] = _ => [.. responses];
    }

    /// <summary>
    /// Starts the mock server. Configures a default login handler that responds with !done.
    /// </summary>
    public void Start()
    {
        // Default login handler: respond with !done
        if (!handlers.ContainsKey("/login"))
        {
            handlers["/login"] = _ => [new ApiSentence("!done")];
        }

        listener.Start();
        serverTask = Task.Run(() => RunServerAsync(cts.Token));
    }

    private async Task RunServerAsync(CancellationToken ct)
    {
        try
        {
            client = await listener.AcceptTcpClientAsync(ct).ConfigureAwait(false);
            stream = client.GetStream();

            var reader = new ApiSentenceReader(stream);
            var writer = new ApiSentenceWriter(stream);

            while (!ct.IsCancellationRequested)
            {
                var sentence = await reader.ReadSentenceAsync(ct).ConfigureAwait(false);
                if (sentence is null)
                {
                    break;
                }

                var command = sentence.FirstWord;
                if (command is not null && handlers.TryGetValue(command, out var handler))
                {
                    var responses = handler(sentence);
                    foreach (var response in responses)
                    {
                        await writer.WriteSentenceAsync(response, ct).ConfigureAwait(false);
                    }
                }
                else
                {
                    // Unknown command: respond with !trap then !done
                    await writer.WriteSentenceAsync(
                        new ApiSentence("!trap", "=message=unknown command"), ct).ConfigureAwait(false);
                    await writer.WriteSentenceAsync(
                        new ApiSentence("!done"), ct).ConfigureAwait(false);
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
            // Listener stopped
        }
    }

    public async ValueTask DisposeAsync()
    {
        await cts.CancelAsync().ConfigureAwait(false);
        listener.Stop();

        if (stream is not null)
        {
            await stream.DisposeAsync().ConfigureAwait(false);
        }

        client?.Dispose();

        if (serverTask is not null)
        {
            try
            {
                await serverTask.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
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
}
