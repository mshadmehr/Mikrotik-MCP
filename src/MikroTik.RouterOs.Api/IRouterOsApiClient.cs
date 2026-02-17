using MikroTik.RouterOs.Api.Commands;
using MikroTik.RouterOs.Api.Connection;
using MikroTik.RouterOs.Api.Protocol;

namespace MikroTik.RouterOs.Api;

/// <summary>
/// High-level client for communicating with a MikroTik RouterOS device via the API protocol.
/// </summary>
public interface IRouterOsApiClient : IAsyncDisposable
{
    /// <summary>Current connection state.</summary>
    ConnectionState State { get; }

    /// <summary>Connect and authenticate to the router.</summary>
    Task ConnectAsync(ConnectionOptions options, CancellationToken ct = default);

    /// <summary>Disconnect from the router.</summary>
    Task DisconnectAsync(CancellationToken ct = default);

    /// <summary>Execute a command and return all result sentences.</summary>
    Task<ApiCommandResult> ExecuteAsync(ApiCommand command, CancellationToken ct = default);

    /// <summary>Execute a command and stream result sentences as they arrive.</summary>
    IAsyncEnumerable<ApiSentence> ExecuteStreamAsync(ApiCommand command, CancellationToken ct = default);
}
