namespace MikroTik.RouterOs.Api.Exceptions;

/// <summary>
/// Base exception for all RouterOS API errors.
/// </summary>
public class RouterOsException : Exception
{
    public RouterOsException(string message) : base(message) { }
    public RouterOsException(string message, Exception innerException) : base(message, innerException) { }
}
