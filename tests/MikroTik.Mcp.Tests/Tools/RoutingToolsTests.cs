using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MikroTik.Mcp.Tests.Tools;

public class RoutingToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public RoutingToolsTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
        _routerManager.GetClient(Arg.Any<string>()).Returns(_client);
    }

    // --- ListRoutes ---

    [Fact]
    public async Task ListRoutes_Returns_Routes()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["dst-address"] = "0.0.0.0/0",
                ["gateway"] = "192.168.1.1",
                ["distance"] = "1",
                ["routing-table"] = "main",
                ["active"] = "true",
                ["static"] = "true",
                ["disabled"] = "false",
                ["comment"] = "default route"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RoutingTools.ListRoutes(_routerManager);

        Assert.Contains("0.0.0.0/0", output);
        Assert.Contains("192.168.1.1", output);
    }

    [Fact]
    public async Task ListRoutes_ActiveOnly_Filter()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["dst-address"] = "10.0.0.0/8",
                ["gateway"] = "10.0.0.1",
                ["distance"] = "1",
                ["routing-table"] = "main",
                ["active"] = "true",
                ["static"] = "true",
                ["disabled"] = "false",
                ["comment"] = ""
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RoutingTools.ListRoutes(_routerManager, activeOnly: true);

        Assert.Contains("10.0.0.0/8", output);
    }

    [Fact]
    public async Task ListRoutes_StaticOnly_Filter()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["dst-address"] = "172.16.0.0/12",
                ["gateway"] = "172.16.0.1",
                ["distance"] = "1",
                ["routing-table"] = "main",
                ["active"] = "true",
                ["static"] = "true",
                ["disabled"] = "false",
                ["comment"] = ""
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RoutingTools.ListRoutes(_routerManager, staticOnly: true);

        Assert.Contains("172.16.0.0/12", output);
    }

    [Fact]
    public async Task ListRoutes_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await RoutingTools.ListRoutes(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListRoutes_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Connection refused"));

        var output = await RoutingTools.ListRoutes(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("Connection refused", output);
    }

    // --- AddRoute ---

    [Fact]
    public async Task AddRoute_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1"));

        var output = await RoutingTools.AddRoute(_routerManager, "10.0.0.0/8", "192.168.1.1");

        Assert.Contains("10.0.0.0/8", output);
        Assert.Contains("192.168.1.1", output);
        Assert.Contains("Success", output);
    }

    [Fact]
    public async Task AddRoute_With_Optional_Params()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*2"));

        var output = await RoutingTools.AddRoute(_routerManager, "172.16.0.0/12", "10.0.0.1",
            distance: 10, routingTable: "main", comment: "office network");

        Assert.Contains("172.16.0.0/12", output);
        Assert.Contains("Success", output);
    }

    [Fact]
    public async Task AddRoute_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Invalid gateway"));

        var output = await RoutingTools.AddRoute(_routerManager, "10.0.0.0/8", "999.999.999.999");

        Assert.Contains("Error", output);
        Assert.Contains("Invalid gateway", output);
    }

    // --- RemoveRoute ---

    [Fact]
    public async Task RemoveRoute_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await RoutingTools.RemoveRoute(_routerManager, "*1");

        Assert.Contains("*1", output);
        Assert.Contains("removed", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RemoveRoute_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("No such item"));

        var output = await RoutingTools.RemoveRoute(_routerManager, "*99");

        Assert.Contains("Error", output);
        Assert.Contains("No such item", output);
    }
}
