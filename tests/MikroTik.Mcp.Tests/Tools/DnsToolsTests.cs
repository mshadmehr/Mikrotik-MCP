using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MikroTik.Mcp.Tests.Tools;

public class DnsToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public DnsToolsTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
        _routerManager.GetClient(Arg.Any<string>()).Returns(_client);
    }

    // --- GetDnsSettings ---

    [Fact]
    public async Task GetDnsSettings_Returns_Dns_Config()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["servers"] = "8.8.8.8,8.8.4.4",
                ["dynamic-servers"] = "",
                ["allow-remote-requests"] = "true",
                ["cache-size"] = "2048",
                ["cache-used"] = "512"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await DnsTools.GetDnsSettings(_routerManager);

        Assert.Contains("8.8.8.8", output);
        Assert.Contains("2048", output);
    }

    [Fact]
    public async Task GetDnsSettings_Empty_Returns_No_Data()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await DnsTools.GetDnsSettings(_routerManager);

        Assert.Contains("No DNS configuration", output);
    }

    [Fact]
    public async Task GetDnsSettings_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Connection refused"));

        var output = await DnsTools.GetDnsSettings(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("Connection refused", output);
    }

    // --- SetDnsSettings ---

    [Fact]
    public async Task SetDnsSettings_With_Servers_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await DnsTools.SetDnsSettings(_routerManager, servers: "1.1.1.1,8.8.8.8");

        Assert.Contains("updated", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SetDnsSettings_With_AllowRemote_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await DnsTools.SetDnsSettings(_routerManager, allowRemoteRequests: true);

        Assert.Contains("updated", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SetDnsSettings_With_CacheSize_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await DnsTools.SetDnsSettings(_routerManager, cacheSize: 4096);

        Assert.Contains("updated", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SetDnsSettings_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Permission denied"));

        var output = await DnsTools.SetDnsSettings(_routerManager, servers: "1.1.1.1");

        Assert.Contains("Error", output);
        Assert.Contains("Permission denied", output);
    }

    // --- ListDnsStatic ---

    [Fact]
    public async Task ListDnsStatic_Returns_Static_Entries()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "myhost.local",
                ["address"] = "192.168.1.10",
                ["ttl"] = "1d",
                ["disabled"] = "false",
                ["comment"] = "My server"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await DnsTools.ListDnsStatic(_routerManager);

        Assert.Contains("myhost.local", output);
        Assert.Contains("192.168.1.10", output);
    }

    [Fact]
    public async Task ListDnsStatic_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await DnsTools.ListDnsStatic(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListDnsStatic_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Timeout"));

        var output = await DnsTools.ListDnsStatic(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("Timeout", output);
    }

    // --- AddDnsStatic ---

    [Fact]
    public async Task AddDnsStatic_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1"));

        var output = await DnsTools.AddDnsStatic(_routerManager, "test.local", "10.0.0.1");

        Assert.Contains("test.local", output);
        Assert.Contains("10.0.0.1", output);
        Assert.Contains("Success", output);
    }

    [Fact]
    public async Task AddDnsStatic_With_Optional_Params()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*2"));

        var output = await DnsTools.AddDnsStatic(_routerManager, "web.local", "10.0.0.2",
            ttl: "1d", comment: "Web server");

        Assert.Contains("web.local", output);
        Assert.Contains("Success", output);
    }

    [Fact]
    public async Task AddDnsStatic_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Duplicate name"));

        var output = await DnsTools.AddDnsStatic(_routerManager, "test.local", "10.0.0.1");

        Assert.Contains("Error", output);
        Assert.Contains("Duplicate name", output);
    }

    // --- RemoveDnsStatic ---

    [Fact]
    public async Task RemoveDnsStatic_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await DnsTools.RemoveDnsStatic(_routerManager, "*1");

        Assert.Contains("*1", output);
        Assert.Contains("removed", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RemoveDnsStatic_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("No such item"));

        var output = await DnsTools.RemoveDnsStatic(_routerManager, "*99");

        Assert.Contains("Error", output);
        Assert.Contains("No such item", output);
    }

    // --- FlushDnsCache ---

    [Fact]
    public async Task FlushDnsCache_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await DnsTools.FlushDnsCache(_routerManager);

        Assert.Contains("flushed", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task FlushDnsCache_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Connection lost"));

        var output = await DnsTools.FlushDnsCache(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("Connection lost", output);
    }
}
