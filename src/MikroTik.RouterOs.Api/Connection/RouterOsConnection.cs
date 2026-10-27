using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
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
                networkStream = await AuthenticateTlsAsync(networkStream, options, connectCts.Token)
                    .ConfigureAwait(false);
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

    /// <summary>
    /// Wraps the socket in TLS. With <see cref="ConnectionOptions.ValidateCertificate"/> the certificate must pass the
    /// platform's chain and host-name checks; a failure names the problem. Otherwise any certificate is accepted.
    /// </summary>
    private static async Task<Stream> AuthenticateTlsAsync(Stream inner, ConnectionOptions options, CancellationToken ct)
    {
        string? certificateProblem = null;

#pragma warning disable CA5359 // Opt-in per router (ValidateCertificate=false) for routers with self-signed certificates
        RemoteCertificateValidationCallback callback = options.ValidateCertificate
            ? (_, _, chain, errors) =>
            {
                if (errors == SslPolicyErrors.None)
                {
                    return true;
                }

                certificateProblem = DescribeCertificateErrors(errors, chain, options.Host);
                return false;
            }
            : (_, _, _, _) => true;
#pragma warning restore CA5359

        var sslStream = new SslStream(inner, leaveInnerStreamOpen: false);
        try
        {
            await sslStream.AuthenticateAsClientAsync(
                new SslClientAuthenticationOptions
                {
                    TargetHost = options.Host,
                    RemoteCertificateValidationCallback = callback,
                }, ct).ConfigureAwait(false);

            return sslStream;
        }
        catch (AuthenticationException ex) when (certificateProblem is not null)
        {
            await sslStream.DisposeAsync().ConfigureAwait(false);
            throw new RouterOsConnectionException(
                $"TLS certificate validation failed for {options.Host}:{options.Port}: {certificateProblem}.",
                options.Host, options.Port, ex);
        }
        catch
        {
            await sslStream.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>What is wrong with the certificate and how to fix each problem.</summary>
    private static string DescribeCertificateErrors(SslPolicyErrors errors, X509Chain? chain, string host)
    {
        var problems = new List<string>();
        var fixes = new List<string>();

        if (errors.HasFlag(SslPolicyErrors.RemoteCertificateNotAvailable))
        {
            problems.Add("the router presented no certificate");
            fixes.Add("assign a certificate to the router's api-ssl service");
        }

        if (errors.HasFlag(SslPolicyErrors.RemoteCertificateChainErrors))
        {
            var statuses = (chain?.ChainStatus ?? [])
                .Where(s => s.Status != X509ChainStatusFlags.NoError)
                .Select(s => s.Status.ToString())
                .Distinct(StringComparer.Ordinal)
                .ToList();
            problems.Add(statuses.Count > 0
                ? $"the certificate chain is not trusted ({string.Join(", ", statuses)})"
                : "the certificate chain is not trusted");
            fixes.Add("trust the certificate's issuing CA on the machine running this client");
        }

        if (errors.HasFlag(SslPolicyErrors.RemoteCertificateNameMismatch))
        {
            problems.Add($"the certificate does not match the host name '{host}'");
            fixes.Add("connect using a host name or address the certificate was issued for (its subject-alt-name)");
        }

        return $"{string.Join("; ", problems)}. To fix it, {string.Join(" and ", fixes)}, or accept the " +
               "certificate without validation by setting ValidateCertificate=false for this router";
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
