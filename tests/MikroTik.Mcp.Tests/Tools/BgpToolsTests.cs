using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;

namespace MikroTik.Mcp.Tests.Tools;

public class BgpToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public BgpToolsTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
    }

    // --- BGP Instances ---

    [Fact]
    public async Task ListBgpInstances_Returns_Instances()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "default",
                ["as"] = "65000",
                ["router-id"] = "1.1.1.1",
                ["routing-table"] = "main",
                ["vrf"] = "main",
            },
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await BgpTools.ListBgpInstances(_routerManager);

        Assert.Contains("default", output);
        Assert.Contains("65000", output);
        Assert.Contains("1.1.1.1", output);
    }

    [Fact]
    public async Task ListBgpInstances_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.SuccessWithRows([]));

        var output = await BgpTools.ListBgpInstances(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AddBgpInstance_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1"));

        var output = await BgpTools.AddBgpInstance(
            _routerManager, name: "default", asNumber: "65000");

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("default", output);
        Assert.Contains("65000", output);
    }

    [Fact]
    public async Task AddBgpInstance_With_Optional_Params()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*2"));

        var output = await BgpTools.AddBgpInstance(
            _routerManager, name: "rr-instance", asNumber: "65001",
            routerId: "2.2.2.2", clusterId: "3.3.3.3",
            ignoreAsPathLen: true, comment: "Route reflector");

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("rr-instance", output);
    }

    [Fact]
    public async Task RemoveBgpInstance_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await BgpTools.RemoveBgpInstance(_routerManager, "*1");

        Assert.Contains("removed", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*1", output);
    }

    [Fact]
    public async Task SetBgpInstance_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await BgpTools.SetBgpInstance(
            _routerManager, id: "*1", asNumber: "65002", routerId: "4.4.4.4");

        Assert.Contains("updated", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*1", output);
    }

    [Fact]
    public async Task EnableBgpInstance_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await BgpTools.EnableBgpInstance(_routerManager, "*1");

        Assert.Contains("enabled", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*1", output);
    }

    [Fact]
    public async Task DisableBgpInstance_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await BgpTools.DisableBgpInstance(_routerManager, "*1");

        Assert.Contains("disabled", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*1", output);
    }

    [Fact]
    public async Task ListBgpInstances_Error_Returns_Error_Message()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns<ApiCommandResult>(x => throw new InvalidOperationException("connection timeout"));

        var output = await BgpTools.ListBgpInstances(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("connection timeout", output);
    }

    // --- BGP Connections ---

    [Fact]
    public async Task ListBgpConnections_Returns_Connections()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "peer1",
                ["remote.address"] = "10.0.0.1",
                ["remote.as"] = "65001",
                ["local.role"] = "ebgp",
                ["connect"] = "yes",
                ["listen"] = "yes",
            },
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await BgpTools.ListBgpConnections(_routerManager);

        Assert.Contains("peer1", output);
        Assert.Contains("10.0.0.1", output);
        Assert.Contains("65001", output);
        Assert.Contains("ebgp", output);
    }

    [Fact]
    public async Task ListBgpConnections_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.SuccessWithRows([]));

        var output = await BgpTools.ListBgpConnections(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AddBgpConnection_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1"));

        var output = await BgpTools.AddBgpConnection(
            _routerManager, name: "peer1", remoteAddress: "10.0.0.1",
            remoteAs: "65001", localRole: "ebgp");

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("peer1", output);
        Assert.Contains("10.0.0.1", output);
    }

    [Fact]
    public async Task AddBgpConnection_With_All_Options()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*2"));

        var output = await BgpTools.AddBgpConnection(
            _routerManager, name: "peer2", remoteAddress: "10.0.0.2",
            remoteAs: "65002", localRole: "ibgp", multihop: true,
            templates: "default", instance: "default",
            tcpMd5Key: "secret", comment: "iBGP peer");

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("peer2", output);
    }

    [Fact]
    public async Task RemoveBgpConnection_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await BgpTools.RemoveBgpConnection(_routerManager, "*1");

        Assert.Contains("removed", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*1", output);
    }

    [Fact]
    public async Task SetBgpConnection_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await BgpTools.SetBgpConnection(
            _routerManager, id: "*1", remoteAddress: "10.0.0.3",
            localRole: "ebgp-customer");

        Assert.Contains("updated", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*1", output);
    }

    [Fact]
    public async Task EnableBgpConnection_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await BgpTools.EnableBgpConnection(_routerManager, "*2");

        Assert.Contains("enabled", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*2", output);
    }

    [Fact]
    public async Task DisableBgpConnection_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await BgpTools.DisableBgpConnection(_routerManager, "*2");

        Assert.Contains("disabled", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*2", output);
    }

    // --- BGP Templates ---

    [Fact]
    public async Task ListBgpTemplates_Returns_Templates()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "default",
                ["afi"] = "ip",
                ["hold-time"] = "3m",
                ["nexthop-choice"] = "default",
                ["output.redistribute"] = "connected,static",
            },
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await BgpTools.ListBgpTemplates(_routerManager);

        Assert.Contains("default", output);
        Assert.Contains("3m", output);
        Assert.Contains("connected,static", output);
    }

    [Fact]
    public async Task ListBgpTemplates_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.SuccessWithRows([]));

        var output = await BgpTools.ListBgpTemplates(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AddBgpTemplate_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1"));

        var output = await BgpTools.AddBgpTemplate(
            _routerManager, name: "my-template", afi: "ip,ipv6",
            holdTime: "1m30s", nexthopChoice: "force-self");

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("my-template", output);
    }

    [Fact]
    public async Task AddBgpTemplate_With_Output_Options()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*2"));

        var output = await BgpTools.AddBgpTemplate(
            _routerManager, name: "full-template", afi: "ip",
            outputRedistribute: "connected,static,ospf",
            outputDefaultOriginate: "if-installed",
            outputAsOverride: true, outputRemovePrivateAs: true,
            useBfd: true, inputAllowAs: 2);

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("full-template", output);
    }

    [Fact]
    public async Task RemoveBgpTemplate_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await BgpTools.RemoveBgpTemplate(_routerManager, "*1");

        Assert.Contains("removed", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*1", output);
    }

    [Fact]
    public async Task SetBgpTemplate_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await BgpTools.SetBgpTemplate(
            _routerManager, id: "*1", holdTime: "2m",
            outputDefaultOriginate: "always");

        Assert.Contains("updated", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*1", output);
    }

    // --- BGP Sessions ---

    [Fact]
    public async Task ListBgpSessions_Returns_Sessions()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "peer1",
                ["remote.address"] = "10.0.0.1",
                ["remote.as"] = "65001",
                ["local.role"] = "ebgp",
                ["established"] = "true",
                ["uptime"] = "1d12h",
                ["prefix-count"] = "1500",
            },
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await BgpTools.ListBgpSessions(_routerManager);

        Assert.Contains("peer1", output);
        Assert.Contains("10.0.0.1", output);
        Assert.Contains("65001", output);
        Assert.Contains("1500", output);
    }

    [Fact]
    public async Task ListBgpSessions_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.SuccessWithRows([]));

        var output = await BgpTools.ListBgpSessions(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    // --- BGP RPKI ---

    [Fact]
    public async Task ListBgpRpki_Returns_Servers()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["group"] = "myRpki",
                ["address"] = "192.168.1.100",
                ["port"] = "8282",
                ["refresh-interval"] = "20",
            },
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await BgpTools.ListBgpRpki(_routerManager);

        Assert.Contains("myRpki", output);
        Assert.Contains("192.168.1.100", output);
        Assert.Contains("8282", output);
    }

    [Fact]
    public async Task ListBgpRpki_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.SuccessWithRows([]));

        var output = await BgpTools.ListBgpRpki(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AddBgpRpki_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1"));

        var output = await BgpTools.AddBgpRpki(
            _routerManager, group: "myRpki", address: "192.168.1.100",
            port: 8282, refreshInterval: 30);

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("myRpki", output);
        Assert.Contains("192.168.1.100", output);
    }

    [Fact]
    public async Task RemoveBgpRpki_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await BgpTools.RemoveBgpRpki(_routerManager, "*1");

        Assert.Contains("removed", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*1", output);
    }
}
