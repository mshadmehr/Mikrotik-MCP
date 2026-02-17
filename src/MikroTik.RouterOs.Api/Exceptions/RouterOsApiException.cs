namespace MikroTik.RouterOs.Api.Exceptions;

/// <summary>
/// Exception thrown when the router returns a !trap error response.
/// </summary>
public class RouterOsApiException : RouterOsException
{
    /// <summary>Error category code from the !trap response.</summary>
    public int? Category { get; }

    /// <summary>Error message from the !trap response.</summary>
    public string ApiMessage { get; }

    public RouterOsApiException(string message, int? category = null)
        : base(message)
    {
        ApiMessage = message;
        Category = category;
    }

    public RouterOsApiException(string message, int? category, Exception innerException)
        : base(message, innerException)
    {
        ApiMessage = message;
        Category = category;
    }

    public override string ToString() =>
        Category.HasValue
            ? $"RouterOS API Error (category {Category}): {ApiMessage}"
            : $"RouterOS API Error: {ApiMessage}";
}
