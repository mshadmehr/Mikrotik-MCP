using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using AwesomeAssertions;
using MikroTik.RouterOs.Api.Commands;
using MikroTik.RouterOs.Api.Connection;
using MikroTik.RouterOs.Api.Exceptions;
using MikroTik.RouterOs.Api.Protocol;

namespace MikroTik.RouterOs.Api.Tests.Integration;

/// <summary>
/// API-SSL certificate validation: on by default, so a router's self-signed certificate is rejected before any
/// credentials are sent; accepted only when <see cref="ConnectionOptions.ValidateCertificate"/> is turned off.
/// </summary>
public sealed class TlsCertificateValidationTests : IAsyncDisposable
{
    private readonly X509Certificate2 certificate = CreateSelfSignedCertificate("router.test");
    private readonly MockRouterOsServer server;

    public TlsCertificateValidationTests()
    {
        server = new MockRouterOsServer(certificate);
        server.OnCommand("/system/identity/print", new ApiSentence("!re", "=name=TLS-R1"), new ApiSentence("!done"));
        server.Start();
    }

    public async ValueTask DisposeAsync()
    {
        await server.DisposeAsync().ConfigureAwait(false);
        certificate.Dispose();
    }

    /// <summary>Options that leave <see cref="ConnectionOptions.ValidateCertificate"/> at its default.</summary>
    private ConnectionOptions DefaultOptions(bool useSsl = true) => new()
    {
        Host = "127.0.0.1",
        Port = server.Port,
        Username = "admin",
        Password = "secret",
        UseSsl = useSsl,
        ConnectionTimeout = TimeSpan.FromSeconds(5),
    };

    private ConnectionOptions Options(bool validateCertificate, bool useSsl = true) => new()
    {
        Host = "127.0.0.1",
        Port = server.Port,
        Username = "admin",
        Password = "secret",
        UseSsl = useSsl,
        ConnectionTimeout = TimeSpan.FromSeconds(5),
        ValidateCertificate = validateCertificate,
    };

    /// <summary>
    /// A server certificate the way RouterOS makes one with <c>/certificate add + sign</c>: self-signed, and its name
    /// does not match the IP address the client connects to.
    /// </summary>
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

    [Fact]
    public void Certificates_Are_Validated_By_Default()
    {
        DefaultOptions().ValidateCertificate.Should().BeTrue();
    }

    [Fact]
    public async Task Self_Signed_Certificate_Is_Rejected_By_Default_Before_Credentials_Are_Sent()
    {
        await using var client = new RouterOsApiClient();

        var act = () => client.ConnectAsync(DefaultOptions());

        var error = (await act.Should().ThrowAsync<RouterOsConnectionException>()).Which;
        error.Message.Should().StartWith($"TLS certificate validation failed for 127.0.0.1:{server.Port}: ");
        error.Message.Should().Contain("the certificate chain is not trusted");
        error.Message.Should().Contain("the certificate does not match the host name '127.0.0.1'");
        error.Message.Should().Contain("ValidateCertificate=false");
        error.InnerException.Should().BeOfType<System.Security.Authentication.AuthenticationException>();
        client.State.Should().Be(ConnectionState.Faulted);
        server.ReceivedCommands.Should().BeEmpty("the login must not be sent over an unverified channel");
    }

    [Fact]
    public async Task Self_Signed_Certificate_Is_Accepted_When_Validation_Is_Disabled()
    {
        await using var client = new RouterOsApiClient();

        await client.ConnectAsync(Options(validateCertificate: false));
        var identity = await client.ExecuteAsync(new ApiCommand("/system/identity/print"))
            .WaitAsync(TimeSpan.FromSeconds(5));

        client.State.Should().Be(ConnectionState.Connected);
        identity[0]["name"].Should().Be("TLS-R1");
        server.ReceivedCommands.Should().Contain(s => s.FirstWord == "/login");
    }

    [Fact]
    public async Task Pool_Does_Not_Reuse_An_Unverified_Connection_For_A_Validating_Caller()
    {
        await using var pool = new RouterOsConnectionPool();

        var unverified = await pool.GetClientAsync(Options(validateCertificate: false));
        var act = () => pool.GetClientAsync(Options(validateCertificate: true));

        unverified.State.Should().Be(ConnectionState.Connected);
        await act.Should().ThrowAsync<RouterOsConnectionException>()
            .WithMessage("TLS certificate validation failed*");
    }

    [Fact]
    public void Pool_Key_Distinguishes_Verified_Tls_Unverified_Tls_And_Plain()
    {
        var verified = RouterOsConnectionPool.GetKey(Options(validateCertificate: true));
        var unverified = RouterOsConnectionPool.GetKey(Options(validateCertificate: false));
        var plain = RouterOsConnectionPool.GetKey(DefaultOptions(useSsl: false));

        new[] { verified, unverified, plain }.Should().OnlyHaveUniqueItems();
        RouterOsConnectionPool.GetKey(Options(validateCertificate: false, useSsl: false)).Should().Be(plain,
            "certificate validation is irrelevant without TLS");
    }
}
