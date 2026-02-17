namespace MikroTik.RouterOs.Api.Exceptions;

/// <summary>
/// Exception thrown when the router returns a !fatal error.
/// A fatal error means the connection has been closed by the router.
/// </summary>
public class RouterOsFatalException : RouterOsException
{
    public RouterOsFatalException(string message) : base(message) { }
    public RouterOsFatalException(string message, Exception innerException) : base(message, innerException) { }
}
