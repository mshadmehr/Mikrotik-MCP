namespace MikroTik.RouterOs.Api.Connection;

/// <summary>
/// Represents the state of a connection to a RouterOS device.
/// </summary>
public enum ConnectionState
{
    Disconnected,
    Connecting,
    Authenticating,
    Connected,
    Faulted
}
