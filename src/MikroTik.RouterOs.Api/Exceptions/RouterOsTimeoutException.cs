namespace MikroTik.RouterOs.Api.Exceptions;

/// <summary>
/// Thrown when the router does not answer within the configured time.
/// </summary>
public class RouterOsTimeoutException : RouterOsException
{
    public RouterOsTimeoutException(string message) : base(message) { }
    public RouterOsTimeoutException(string message, Exception innerException) : base(message, innerException) { }
}
