using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Connection;

namespace MikroTik.Mcp.Tests.Integration;

/// <summary>
/// Shared fixture that manages a real connection to the MikroTik CHR test instance.
/// The CHR runs via Docker: docker run -d --privileged -p 12728:8728 evilfreelancer/docker-routeros:latest
/// Default credentials: admin / (empty password)
/// </summary>
public sealed class RouterOsFixture : IAsyncLifetime, IDisposable
{
    private RouterOsApiClient? _client;

    public string Host { get; } = Environment.GetEnvironmentVariable("ROUTEROS_TEST_HOST") ?? "127.0.0.1";
    public int Port { get; } = int.TryParse(Environment.GetEnvironmentVariable("ROUTEROS_TEST_PORT"), out var p) ? p : 12728;
    public string Username { get; } = Environment.GetEnvironmentVariable("ROUTEROS_TEST_USER") ?? "admin";
    public string Password { get; } = Environment.GetEnvironmentVariable("ROUTEROS_TEST_PASSWORD") ?? "";

    public IRouterOsApiClient Client => _client ?? throw new InvalidOperationException("Not connected");

    public ConnectionOptions Options => new()
    {
        Host = Host,
        Port = Port,
        Username = Username,
        Password = Password,
        UseSsl = false,
        ConnectionTimeout = TimeSpan.FromSeconds(30),
        CommandTimeout = TimeSpan.FromSeconds(30),
    };

    /// <summary>
    /// Creates an IRouterManager wired to the real CHR for tool testing.
    /// </summary>
    public IRouterManager CreateRouterManager()
    {
        return new TestRouterManager(Client);
    }

    public async Task InitializeAsync()
    {
        _client = new RouterOsApiClient();
        await _client.ConnectAsync(Options);
    }

    public async Task DisposeAsync()
    {
        if (_client is not null)
        {
            await _client.DisposeAsync();
        }
    }

    public void Dispose()
    {
        _client?.DisposeAsync().AsTask().GetAwaiter().GetResult();
    }
}

/// <summary>
/// Simple IRouterManager backed by a single real client for integration tests.
/// </summary>
internal sealed class TestRouterManager(IRouterOsApiClient client) : IRouterManager
{
    public Task<string> ConnectAsync(string host, int port, string username, string password,
        bool useSsl, bool validateCertificate, string? name = null, CancellationToken ct = default)
        => Task.FromResult(name ?? $"{host}:{port}");

    public Task DisconnectAsync(string routerIdentifier, CancellationToken ct = default)
        => Task.CompletedTask;

    public IRouterOsApiClient GetClient(string routerIdentifier) => client;

    public IReadOnlyList<RouterConnectionInfo> ListConnections()
        => [new("test", "test", "127.0.0.1", 12728, false, true, "Connected")];

    public IRouterOsApiClient GetDefaultClient() => client;

    public RouterCredentials GetCredentials(string routerIdentifier)
        => new("127.0.0.1", "admin", "");

    public RouterCredentials GetDefaultCredentials()
        => new("127.0.0.1", "admin", "");
}

[CollectionDefinition("RouterOS")]
#pragma warning disable CA1711 // Identifiers should not have incorrect suffix — required by xUnit convention
public class RouterOsCollection : ICollectionFixture<RouterOsFixture>;
#pragma warning restore CA1711
