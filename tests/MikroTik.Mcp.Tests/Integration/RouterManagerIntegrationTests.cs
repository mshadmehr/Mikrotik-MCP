using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MikroTik.Mcp.Configuration;
using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api.Connection;

namespace MikroTik.Mcp.Tests.Integration;

/// <summary>
/// End-to-end tests through the real <see cref="RouterManager"/> and connection pool (not the single-client
/// test manager), covering the connection-level defects found by the first E2E run: failed connects, replies
/// of a failing command leaking into the next one, and streaming commands blocking other commands.
/// </summary>
[Collection("RouterOS")]
[Trait("Category", "Integration")]
#pragma warning disable CA1001 // The pool is disposed by IAsyncLifetime.DisposeAsync, which xUnit calls
public sealed class RouterManagerIntegrationTests(RouterOsFixture fixture) : IAsyncLifetime
{
    private readonly RouterOsConnectionPool _pool = new();
    private RouterManager _manager = null!;

    public Task InitializeAsync()
    {
        _manager = CreateManager(_pool, new MikroTikOptions { ConnectionTimeoutMs = 5000, CommandTimeoutMs = 30000 });
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await _pool.DisposeAsync();

    private static RouterManager CreateManager(RouterOsConnectionPool pool, MikroTikOptions options) =>
        new(pool, Options.Create(options), NullLogger<RouterManager>.Instance);

    private static int GetClosedPort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private Task<string> ConnectChrAsync(string name = "chr") =>
        _manager.ConnectAsync(fixture.Host, fixture.Port, fixture.Username, fixture.Password, useSsl: false, validateCertificate: true, name);

    [Fact]
    public async Task Failed_Connect_Is_Bounded_And_A_Later_Connect_Works()
    {
        var sw = Stopwatch.StartNew();
        var output = await ConnectionTools.Connect(
            _manager, "127.0.0.1", "admin", "", port: GetClosedPort(), useSsl: false, name: "ghost");

        Assert.StartsWith("Error:", output, StringComparison.Ordinal);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(10), $"failed connect took {sw.Elapsed}");
        Assert.Empty(_manager.ListConnections());

        await ConnectChrAsync();

        var connections = _manager.ListConnections();
        var chr = Assert.Single(connections);
        Assert.Equal("chr", chr.Identifier);
        Assert.Equal("Connected", chr.State);
        Assert.StartsWith("Router identity:", await SystemTools.GetIdentity(_manager), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Failing_Ping_Does_Not_Shift_The_Replies_Of_Later_Reads()
    {
        await ConnectChrAsync();
        var expectedIdentity = await SystemTools.GetIdentity(_manager);
        var expectedClock = await SystemTools.GetClock(_manager);

        // Unreachable documentation address: the ping ends with timeouts / an error, never with replies.
        var ping = await DiagnosticTools.Ping(_manager, "192.0.2.1", count: 2);
        Assert.NotNull(ping);

        // Every reply after the failed command must belong to the command that was sent.
        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(expectedIdentity, await SystemTools.GetIdentity(_manager));
            var interfaces = await InterfaceTools.ListInterfaces(_manager);
            Assert.Contains("ether1", interfaces, StringComparison.Ordinal);
            Assert.DoesNotContain("Router identity", interfaces, StringComparison.Ordinal);
        }

        Assert.Contains("time", expectedClock, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Ping_And_Reads_Run_Concurrently_On_One_Connection()
    {
        await ConnectChrAsync();
        var expectedIdentity = await SystemTools.GetIdentity(_manager);

        var sw = Stopwatch.StartNew();
        var pingTask = DiagnosticTools.Ping(_manager, "127.0.0.1", count: 5);

        var reads = Enumerable.Range(0, 6).Select(async _ =>
        {
            var identity = await SystemTools.GetIdentity(_manager);
            var interfaces = await InterfaceTools.ListInterfaces(_manager);
            return (identity, interfaces, elapsed: sw.Elapsed);
        }).ToArray();

        var results = await Task.WhenAll(reads);
        var ping = await pingTask;

        Assert.Contains("Ping results", ping, StringComparison.Ordinal);
        foreach (var (identity, interfaces, _) in results)
        {
            Assert.Equal(expectedIdentity, identity);
            Assert.Contains("ether1", interfaces, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Second_Connect_With_Same_Credentials_Reuses_And_Wrong_Password_Is_Rejected()
    {
        await ConnectChrAsync("first");
        await ConnectChrAsync("second");
        Assert.Equal(2, _manager.ListConnections().Count);
        Assert.All(_manager.ListConnections(), c => Assert.Equal("Connected", c.State));

        // A different password must never be served from a connection that logged in with another one.
        var wrong = await ConnectionTools.Connect(
            _manager, fixture.Host, fixture.Username, "definitely-not-the-password",
            port: fixture.Port, useSsl: false, name: "wrongpw");

        Assert.StartsWith("Error:", wrong, StringComparison.Ordinal);
        Assert.DoesNotContain(_manager.ListConnections(), c => c.Identifier == "wrongpw");
    }

    [Fact]
    public async Task Router_Configured_Through_Environment_Variables_Is_Reachable()
    {
        // Documented form: MIKROTIK__Routers__0__Host (no prefix filter). Unique variable names are not possible
        // for a bound array, so set and restore them around the test.
        var variables = new Dictionary<string, string>
        {
            ["MIKROTIK__Routers__0__Name"] = "envchr",
            ["MIKROTIK__Routers__0__Host"] = fixture.Host,
            ["MIKROTIK__Routers__0__Port"] = fixture.Port.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["MIKROTIK__Routers__0__Username"] = fixture.Username,
            ["MIKROTIK__Routers__0__Password"] = fixture.Password,
            ["MIKROTIK__Routers__0__UseSsl"] = "false",
        };
        var previous = variables.Keys.ToDictionary(k => k, Environment.GetEnvironmentVariable);

        try
        {
            foreach (var (key, value) in variables)
            {
                Environment.SetEnvironmentVariable(key, value);
            }

            var configuration = new ConfigurationBuilder().AddMikroTikSources().Build();
            var options = configuration.GetSection(MikroTikOptions.SectionName).Get<MikroTikOptions>();

            Assert.NotNull(options);
            var router = Assert.Single(options.Routers);
            Assert.Equal("envchr", router.Name);
            Assert.False(router.UseSsl);

            await using var pool = new RouterOsConnectionPool();
            var manager = CreateManager(pool, options);

            Assert.Equal("NotConnected", Assert.Single(manager.ListConnections()).State);
            Assert.StartsWith("Router identity:", await SystemTools.GetIdentity(manager), StringComparison.Ordinal);
            Assert.Equal("Connected", Assert.Single(manager.ListConnections()).State);
        }
        finally
        {
            foreach (var (key, value) in previous)
            {
                Environment.SetEnvironmentVariable(key, value);
            }
        }
    }
}
#pragma warning restore CA1001
