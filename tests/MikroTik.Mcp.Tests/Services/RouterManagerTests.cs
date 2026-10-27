using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MikroTik.Mcp.Configuration;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Connection;

namespace MikroTik.Mcp.Tests.Services;

public class RouterManagerTests
{
    private static int GetClosedPort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    [Fact]
    public async Task Failed_Connect_Throws_Quickly_And_Leaves_No_Registration()
    {
        await using var pool = new RouterOsConnectionPool();
        var manager = new RouterManager(
            pool,
            Options.Create(new MikroTikOptions { ConnectionTimeoutMs = 2000 }),
            NullLogger<RouterManager>.Instance);

        var sw = Stopwatch.StartNew();
        await Assert.ThrowsAnyAsync<Exception>(() => manager.ConnectAsync(
            "127.0.0.1", GetClosedPort(), "admin", "", useSsl: false, validateCertificate: true, name: "ghost"));

        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(8), $"connect took {sw.Elapsed}");
        Assert.Empty(manager.ListConnections());
        Assert.Throws<InvalidOperationException>(() => manager.GetDefaultClient());
    }
}
