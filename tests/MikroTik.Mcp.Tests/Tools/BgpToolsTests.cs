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
    public async Task ListBgpInstances_Error_Returns_Error_Message()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns<ApiCommandResult>(x => throw new InvalidOperationException("connection timeout"));

        var output = await BgpTools.ListBgpInstances(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("connection timeout", output);
    }
}
