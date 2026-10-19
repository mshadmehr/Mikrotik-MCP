using System.Net.Security;
using System.Net.Sockets;
using MikroTik.RouterOs.Api.Exceptions;
using MikroTik.RouterOs.Api.Protocol;

namespace MikroTik.RouterOs.Api.Connection;

/// <summary>
/// TCP/TLS connection to a RouterOS device.
/// </summary>
public sealed class RouterOsConnection : IRouterOsConnection
{
    private TcpClient? _tcpClient;
    private Stream? _stream;
    private ApiSentenceReader? _reader;
    private ApiSentenceWriter? _writer;
    private ConnectionOptions? _options;

    public ConnectionState State { get; private set; } = ConnectionState.Disconnected;

    public async Task ConnectAsync(ConnectionOptions options, CancellationToken ct = default)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        State = ConnectionState.Connecting;

        try
        {
            _tcpClient = new TcpClient();
            using var connectCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            connectCts.CancelAfter(options.ConnectionTimeout);

            await _tcpClient.ConnectAsync(options.Host, options.Port, connectCts.Token)
                .ConfigureAwait(false);

            Stream networkStream = _tcpClient.GetStream();

            if (options.UseSsl)
            {
                // MikroTik routers typically use self-signed certificates.
                // When ValidateCertificate is false, we accept any certificate.
#pragma warning disable CA5359 // Intentional: MikroTik routers use self-signed certs by default
                var sslStream = new SslStream(
                    networkStream,
                    leaveInnerStreamOpen: false,
                    userCertificateValidationCallback: options.ValidateCertificate
                        ? null
                        : (_, _, _, _) => true);
#pragma warning restore CA5359

                await sslStream.AuthenticateAsClientAsync(
                    new SslClientAuthenticationOptions
                    {
                        TargetHost = options.Host,
                    }, connectCts.Token).ConfigureAwait(false);

                networkStream = sslStream;
            }

            _stream = networkStream;
            _reader = new ApiSentenceReader(_stream);
            _writer = new ApiSentenceWriter(_stream);
            State = ConnectionState.Authenticating;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            State = ConnectionState.Faulted;
            throw new RouterOsConnectionException(
                $"Connection to {options.Host}:{options.Port} timed out.",
                options.Host, options.Port);
        }
        catch (SocketException ex)
        {
            State = ConnectionState.Faulted;
            throw new RouterOsConnectionException(
                $"Failed to connect to {options.Host}:{options.Port}: {ex.Message}",
                options.Host, options.Port, ex);
        }
        catch (Exception) when (State == ConnectionState.Connecting)
        {
            State = ConnectionState.Faulted;
            throw;
        }
    }

    public async Task WriteSentenceAsync(ApiSentence sentence, CancellationToken ct = default)
    {
        if (_writer is null || State is not (ConnectionState.Authenticating or ConnectionState.Connected))
        {
            throw new RouterOsConnectionException(
                "Not connected.", _options?.Host ?? "unknown", _options?.Port ?? 0);
        }
        await _writer.WriteSentenceAsync(sentence, ct).ConfigureAwait(false);
    }

    public async Task<ApiSentence?> ReadSentenceAsync(CancellationToken ct = default)
    {
        if (_reader is null || State is not (ConnectionState.Authenticating or ConnectionState.Connected))
        {
            throw new RouterOsConnectionException(
                "Not connected.", _options?.Host ?? "unknown", _options?.Port ?? 0);
        }
        return await _reader.ReadSentenceAsync(ct).ConfigureAwait(false);
    }

    /// <summary>Mark the connection as authenticated and ready for commands.</summary>
    public void SetConnected() => State = ConnectionState.Connected;

    /// <summary>
    /// Mark the connection as unusable (I/O failure, peer closed, stream out of sync).
    /// The pool replaces faulted connections on next use.
    /// </summary>
    public void SetFaulted()
    {
        if (State is not ConnectionState.Disconnected)
        {
            State = ConnectionState.Faulted;
        }
    }

    /// <summary>Host the connection was opened to (for error messages).</summary>
    public string Host => _options?.Host ?? "unknown";

    /// <summary>Port the connection was opened to (for error messages).</summary>
    public int Port => _options?.Port ?? 0;

    public async Task DisconnectAsync(CancellationToken ct = default)
    {
        State = ConnectionState.Disconnected;
        _writer?.Dispose();
        _writer = null;
        _reader = null;

        if (_stream is not null)
        {
            await _stream.DisposeAsync().ConfigureAwait(false);
            _stream = null;
        }

        _tcpClient?.Dispose();
        _tcpClient = null;
    }

    public async ValueTask DisposeAsync()
    {
        await DisconnectAsync().ConfigureAwait(false);
    }
}
