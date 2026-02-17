using MikroTik.RouterOs.Api.Connection;
using MikroTik.RouterOs.Api.Exceptions;
using MikroTik.RouterOs.Api.Protocol;

namespace MikroTik.RouterOs.Api.Authentication;

/// <summary>
/// Handles RouterOS 7.x plain-text login authentication.
/// </summary>
public static class LoginHandler
{
    /// <summary>
    /// Authenticates with the router using the plain-text login method (RouterOS 7.x).
    /// </summary>
    public static async Task AuthenticateAsync(
        IRouterOsConnection connection,
        string username,
        string password,
        CancellationToken ct = default)
    {
        var loginSentence = new ApiSentence(
            "/login",
            $"=name={username}",
            $"=password={password}");

        await connection.WriteSentenceAsync(loginSentence, ct).ConfigureAwait(false);

        var response = await connection.ReadSentenceAsync(ct).ConfigureAwait(false)
            ?? throw new RouterOsConnectionException("Connection closed during login.", "unknown", 0);

        // Check for !trap (authentication failure)
        if (response.FirstWord == "!trap")
        {
            var attrs = response.GetAttributes();
            var message = attrs.GetValueOrDefault("message", "Authentication failed");

            // Read the following !done sentence
            await connection.ReadSentenceAsync(ct).ConfigureAwait(false);

            throw new RouterOsApiException(message);
        }

        if (response.FirstWord != "!done")
        {
            throw new RouterOsApiException($"Unexpected login response: {response.FirstWord}");
        }
    }
}
