using System.Runtime.CompilerServices;
using MikroTik.RouterOs.Api.Authentication;
using MikroTik.RouterOs.Api.Commands;
using MikroTik.RouterOs.Api.Connection;
using MikroTik.RouterOs.Api.Exceptions;
using MikroTik.RouterOs.Api.Protocol;

namespace MikroTik.RouterOs.Api;

/// <summary>
/// High-level client for communicating with a MikroTik RouterOS device.
/// Handles connection, authentication, command execution, and response parsing.
/// </summary>
public sealed class RouterOsApiClient : IRouterOsApiClient
{
    private readonly RouterOsConnection _connection;
    private readonly SemaphoreSlim _commandLock = new(1, 1);
    private int _nextTag;

    public RouterOsApiClient()
    {
        _connection = new RouterOsConnection();
    }

    /// <summary>For testing — inject a connection.</summary>
    internal RouterOsApiClient(RouterOsConnection connection)
    {
        _connection = connection;
    }

    public ConnectionState State => _connection.State;

    public async Task ConnectAsync(ConnectionOptions options, CancellationToken ct = default)
    {
        await _connection.ConnectAsync(options, ct).ConfigureAwait(false);
        await LoginHandler.AuthenticateAsync(_connection, options.Username, options.Password, ct)
            .ConfigureAwait(false);
        _connection.SetConnected();
    }

    public async Task DisconnectAsync(CancellationToken ct = default)
    {
        await _connection.DisconnectAsync(ct).ConfigureAwait(false);
    }

    public async Task<ApiCommandResult> ExecuteAsync(ApiCommand command, CancellationToken ct = default)
    {
        var sentence = command.ToSentence();
        var rows = new List<Dictionary<string, string>>();
        string? returnValue = null;

        await _commandLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            await _connection.WriteSentenceAsync(sentence, ct).ConfigureAwait(false);

            while (true)
            {
                var response = await _connection.ReadSentenceAsync(ct).ConfigureAwait(false);
                if (response is null)
                {
                    throw new RouterOsConnectionException(
                        "Connection closed while waiting for response.", "unknown", 0);
                }

                switch (response.FirstWord)
                {
                    case "!re":
                        rows.Add(response.GetAttributes());
                        break;

                    case "!done":
                        var doneAttrs = response.GetAttributes();
                        returnValue = doneAttrs.GetValueOrDefault("ret");
                        return ApiCommandResult.SuccessWithRows(rows, returnValue);

                    case "!empty":
                        // RouterOS sends !empty for commands with no results,
                        // typically followed by a !done sentence. Skip it and
                        // continue reading so the !done is properly consumed.
                        break;

                    case "!trap":
                        var trapAttrs = response.GetAttributes();
                        var message = trapAttrs.GetValueOrDefault("message", "Unknown error");
                        var categoryStr = trapAttrs.GetValueOrDefault("category");
                        int? category = categoryStr is not null ? int.Parse(categoryStr, System.Globalization.CultureInfo.InvariantCulture) : null;

                        // Drain until !done — RouterOS may send !empty between !trap and !done
                        while (true)
                        {
                            var followUp = await _connection.ReadSentenceAsync(ct).ConfigureAwait(false);
                            if (followUp is null || followUp.FirstWord == "!done") break;
                        }

                        throw new RouterOsApiException(message, category);

                    case "!fatal":
                        var fatalAttrs = response.GetAttributes();
                        var fatalMessage = fatalAttrs.GetValueOrDefault("message", "Fatal error");
                        throw new RouterOsFatalException(fatalMessage);

                    default:
                        throw new RouterOsException(
                            $"Unexpected response word: {response.FirstWord}");
                }
            }
        }
        finally
        {
            _commandLock.Release();
        }
    }

    public async IAsyncEnumerable<ApiSentence> ExecuteStreamAsync(
        ApiCommand command, [EnumeratorCancellation] CancellationToken ct = default)
    {
        var tag = Interlocked.Increment(ref _nextTag).ToString(System.Globalization.CultureInfo.InvariantCulture);
        command.Tag(tag);
        var sentence = command.ToSentence();

        await _connection.WriteSentenceAsync(sentence, ct).ConfigureAwait(false);

        while (!ct.IsCancellationRequested)
        {
            var response = await _connection.ReadSentenceAsync(ct).ConfigureAwait(false);
            if (response is null)
            {
                yield break;
            }

            // Only process responses with our tag
            if (response.Tag != tag)
            {
                continue;
            }

            switch (response.FirstWord)
            {
                case "!re":
                    yield return response;
                    break;

                case "!done":
                    yield break;

                case "!empty":
                    // Skip and continue reading — !done follows
                    break;

                case "!trap":
                    var attrs = response.GetAttributes();
                    var message = attrs.GetValueOrDefault("message", "Unknown error");
                    var categoryStr = attrs.GetValueOrDefault("category");
                    int? category = categoryStr is not null ? int.Parse(categoryStr, System.Globalization.CultureInfo.InvariantCulture) : null;
                    throw new RouterOsApiException(message, category);

                case "!fatal":
                    var fatalAttrs = response.GetAttributes();
                    var fatalMessage = fatalAttrs.GetValueOrDefault("message", "Fatal error");
                    throw new RouterOsFatalException(fatalMessage);
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        _commandLock.Dispose();
        await _connection.DisposeAsync().ConfigureAwait(false);
    }
}
