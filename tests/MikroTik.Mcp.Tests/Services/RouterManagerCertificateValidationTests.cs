using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MikroTik.Mcp.Configuration;
using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api.Connection;
using MikroTik.RouterOs.Api.Protocol;

namespace MikroTik.Mcp.Tests.Services;

/// <summary>
/// Per-router API-SSL certificate validation, end to end through <see cref="RouterManager"/> and the tools, against a
/// TLS endpoint with a self-signed certificate (what a router gets from <c>/certificate add + sign</c>).
/// </summary>
public sealed class RouterManagerCertificateValidationTests
{
    private static RouterManager Create(RouterOsConnectionPool pool, params RouterConfig[] routers) =>
        new(pool,
            Options.Create(new MikroTikOptions { ConnectionTimeoutMs = 5000, Routers = [.. routers] }),
            NullLogger<RouterManager>.Instance);

    [Fact]
    public async Task Preconfigured_Routers_Validate_Certificates_Unless_Disabled()
    {
        await using var pool = new RouterOsConnectionPool();
        var manager = Create(pool,
            new RouterConfig { Name = "strict", Host = "192.0.2.1" },
            new RouterConfig { Name = "selfsigned", Host = "192.0.2.2", ValidateCertificate = false });

        var connections = manager.ListConnections().ToDictionary(c => c.Identifier);

        Assert.True(connections["strict"].ValidateCertificate);
        Assert.False(connections["selfsigned"].ValidateCertificate);
    }

    [Fact]
    public async Task Preconfigured_Router_With_Self_Signed_Certificate_Is_Rejected_With_A_Hint()
    {
        await using var router = SelfSignedTlsRouter.Start();
        await using var pool = new RouterOsConnectionPool();
        var manager = Create(pool, router.Config("r1"));

        var output = await SystemTools.GetIdentity(manager, "r1");

        Assert.StartsWith($"Error: TLS certificate validation failed for 127.0.0.1:{router.Port}: ", output, StringComparison.Ordinal);
        Assert.Contains("the certificate chain is not trusted", output, StringComparison.Ordinal);
        Assert.Contains("ValidateCertificate=false", output, StringComparison.Ordinal);
        Assert.Equal(0, router.LoginAttempts);
    }

    [Fact]
    public async Task Preconfigured_Router_With_Validation_Disabled_Accepts_The_Self_Signed_Certificate()
    {
        await using var router = SelfSignedTlsRouter.Start();
        await using var pool = new RouterOsConnectionPool();
        var config = router.Config("r1");
        config.ValidateCertificate = false;
        var manager = Create(pool, config);

        var output = await SystemTools.GetIdentity(manager, "r1");

        Assert.Equal("Router identity: TLS-R1", output);
        Assert.Contains("r1 | 127.0.0.1 |", ConnectionTools.ListConnections(manager), StringComparison.Ordinal);
        Assert.Contains("| yes (certificate not verified) | Connected", ConnectionTools.ListConnections(manager), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Connect_Tool_Validates_By_Default_And_Registers_Nothing_On_Failure()
    {
        await using var router = SelfSignedTlsRouter.Start();
        await using var pool = new RouterOsConnectionPool();
        var manager = Create(pool);

        var rejected = await ConnectionTools.Connect(
            manager, "127.0.0.1", "admin", "pw", port: router.Port, name: "lab");
        var accepted = await ConnectionTools.Connect(
            manager, "127.0.0.1", "admin", "pw", port: router.Port, validateCertificate: false, name: "lab");

        Assert.StartsWith($"Error: TLS certificate validation failed for 127.0.0.1:{router.Port}: ", rejected, StringComparison.Ordinal);
        Assert.Equal($"Connected to 127.0.0.1:{router.Port} as 'lab'", accepted);
        Assert.False(Assert.Single(manager.ListConnections()).ValidateCertificate);
        Assert.Equal(1, router.LoginAttempts);
    }

    /// <summary>
    /// A minimal API-SSL endpoint: TLS with a self-signed certificate for <c>router.test</c>, then answers
    /// <c>/login</c> and <c>/system/identity/print</c> like RouterOS (replies carry the request's <c>.tag</c>).
    /// </summary>
    private sealed class SelfSignedTlsRouter : IAsyncDisposable
    {
        private readonly TcpListener listener = new(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource cts = new();
        private readonly X509Certificate2 certificate = CreateSelfSignedCertificate("router.test");
        private Task? acceptLoop;
        private int loginAttempts;

        public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

        public int LoginAttempts => Volatile.Read(ref loginAttempts);

        public RouterConfig Config(string name) => new()
        {
            Name = name, Host = "127.0.0.1", Port = Port, Username = "admin", Password = "pw", UseSsl = true,
        };

        public static SelfSignedTlsRouter Start()
        {
            var router = new SelfSignedTlsRouter();
            router.listener.Start();
            router.acceptLoop = Task.Run(() => router.AcceptLoopAsync(router.cts.Token));
            return router;
        }

        private async Task AcceptLoopAsync(CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    var tcp = await listener.AcceptTcpClientAsync(ct).ConfigureAwait(false);
                    _ = Task.Run(() => ServeAsync(tcp, ct), CancellationToken.None);
                }
            }
            catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException or SocketException)
            {
                // Stopped
            }
        }

        private async Task ServeAsync(TcpClient tcp, CancellationToken ct)
        {
            using (tcp)
            {
                try
                {
                    await using var tls = new SslStream(tcp.GetStream(), leaveInnerStreamOpen: false);
                    await tls.AuthenticateAsServerAsync(certificate).WaitAsync(ct).ConfigureAwait(false);

                    var reader = new ApiSentenceReader(tls);
                    using var writer = new ApiSentenceWriter(tls);
                    while (await reader.ReadSentenceAsync(ct).ConfigureAwait(false) is { } sentence)
                    {
                        if (sentence.FirstWord == "/login")
                        {
                            Interlocked.Increment(ref loginAttempts);
                        }

                        var tag = sentence.Tag is { } t ? $".tag={t}" : null;
                        if (sentence.FirstWord == "/system/identity/print")
                        {
                            await writer.WriteSentenceAsync(Words(tag, "!re", "=name=TLS-R1"), ct).ConfigureAwait(false);
                        }

                        await writer.WriteSentenceAsync(Words(tag, "!done"), ct).ConfigureAwait(false);
                    }
                }
                catch (Exception ex) when (ex is IOException or OperationCanceledException or ObjectDisposedException
                    or System.Security.Authentication.AuthenticationException)
                {
                    // Client rejected the certificate, disconnected, or the server is stopping.
                }
            }
        }

        private static ApiSentence Words(string? tag, params string[] words) =>
            tag is null ? new ApiSentence(words) : new ApiSentence([.. words, tag]);

        private static X509Certificate2 CreateSelfSignedCertificate(string commonName)
        {
            using var key = RSA.Create(2048);
            var request = new CertificateRequest($"CN={commonName}", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            request.CertificateExtensions.Add(
                new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.1")], critical: false)); // serverAuth
            var san = new SubjectAlternativeNameBuilder();
            san.AddDnsName(commonName);
            request.CertificateExtensions.Add(san.Build());

            using var ephemeral = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddDays(1));

            // SChannel (Windows) cannot serve TLS with an ephemeral private key; a PFX round-trip gives it a usable one.
            return X509CertificateLoader.LoadPkcs12(ephemeral.Export(X509ContentType.Pfx), password: null);
        }

        public async ValueTask DisposeAsync()
        {
            await cts.CancelAsync().ConfigureAwait(false);
            listener.Stop();
            if (acceptLoop is not null)
            {
                await acceptLoop.ConfigureAwait(false);
            }

            cts.Dispose();
            certificate.Dispose();
        }
    }
}
