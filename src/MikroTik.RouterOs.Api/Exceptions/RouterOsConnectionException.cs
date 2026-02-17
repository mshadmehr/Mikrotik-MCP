namespace MikroTik.RouterOs.Api.Exceptions;

/// <summary>
/// Exception thrown when a connection to the router fails or is lost.
/// </summary>
public class RouterOsConnectionException : RouterOsException
{
    public string Host { get; }
    public int Port { get; }

    public RouterOsConnectionException(string message, string host, int port)
        : base(message)
    {
        Host = host;
        Port = port;
    }

    public RouterOsConnectionException(string message, string host, int port, Exception innerException)
        : base(message, innerException)
    {
        Host = host;
        Port = port;
    }
}
