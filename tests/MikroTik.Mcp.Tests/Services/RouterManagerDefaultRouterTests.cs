using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MikroTik.Mcp.Configuration;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Connection;

namespace MikroTik.Mcp.Tests.Services;

/// <summary>
/// F-003 of the second E2E run: every tool says "leave empty for default router", and MCP clients send an empty
/// string for an unset optional string. An empty or blank router identifier must select the default router.
/// </summary>
public class RouterManagerDefaultRouterTests
{
    private static int GetClosedPort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static RouterManager Create(RouterOsConnectionPool pool, params RouterConfig[] routers) =>
        new(pool,
            Options.Create(new MikroTikOptions { ConnectionTimeoutMs = 2000, Routers = [.. routers] }),
            NullLogger<RouterManager>.Instance);

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Blank_Router_Without_Any_Router_Reports_No_Router_Configured(string identifier)
    {
        await using var pool = new RouterOsConnectionPool();
        var manager = Create(pool);

        // Same outcome as omitting the router: "no router configured", not "No router found with identifier ''".
        var ex = Assert.Throws<InvalidOperationException>(() => manager.GetClient(identifier));
        Assert.Contains("No router connections configured", ex.Message, StringComparison.Ordinal);
        Assert.Throws<InvalidOperationException>(() => manager.GetCredentials(identifier));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Blank_Router_Selects_The_Default_Router(string identifier)
    {
        await using var pool = new RouterOsConnectionPool();
        var manager = Create(pool, new RouterConfig
        {
            Name = "r1", Host = "127.0.0.1", Port = GetClosedPort(), Username = "u", Password = "p", UseSsl = false,
        });

        // The default router (r1) is resolved: its connection attempt fails, but never with KeyNotFoundException.
        var ex = Assert.ThrowsAny<Exception>(() => manager.GetClient(identifier));
        Assert.IsNotType<KeyNotFoundException>(ex);

        var credentials = manager.GetCredentials(identifier);
        Assert.Equal("u", credentials.Username);
    }

    [Fact]
    public async Task Unknown_Router_Name_Still_Reports_Not_Found()
    {
        await using var pool = new RouterOsConnectionPool();
        var manager = Create(pool);

        Assert.Throws<KeyNotFoundException>(() => manager.GetClient("nope"));
    }
}
