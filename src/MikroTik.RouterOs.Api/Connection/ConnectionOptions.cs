namespace MikroTik.RouterOs.Api.Connection;

/// <summary>
/// Configuration options for connecting to a RouterOS device.
/// </summary>
public sealed class ConnectionOptions
{
    public required string Host { get; init; }
    public int Port { get; init; } = Protocol.ApiConstants.DefaultApiSslPort;
    public required string Username { get; init; }
    public required string Password { get; init; }
    public bool UseSsl { get; init; } = true;
    public TimeSpan ConnectionTimeout { get; init; } = TimeSpan.FromSeconds(10);
    public TimeSpan CommandTimeout { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Validate the router's TLS certificate: it must chain to a root trusted by this machine and match
    /// <see cref="Host"/>. Set to <c>false</c> to accept any certificate (e.g. a router's self-signed one).
    /// Ignored when <see cref="UseSsl"/> is <c>false</c>.
    /// </summary>
    public bool ValidateCertificate { get; init; } = true;
}
