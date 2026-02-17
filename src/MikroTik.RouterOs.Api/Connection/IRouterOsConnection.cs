using MikroTik.RouterOs.Api.Protocol;

namespace MikroTik.RouterOs.Api.Connection;

/// <summary>
/// Low-level connection to a RouterOS device.
/// Handles TCP/TLS transport and sentence-level read/write.
/// </summary>
public interface IRouterOsConnection : IAsyncDisposable
{
    ConnectionState State { get; }
    Task ConnectAsync(ConnectionOptions options, CancellationToken ct = default);
    Task DisconnectAsync(CancellationToken ct = default);
    Task WriteSentenceAsync(ApiSentence sentence, CancellationToken ct = default);
    Task<ApiSentence?> ReadSentenceAsync(CancellationToken ct = default);
}
