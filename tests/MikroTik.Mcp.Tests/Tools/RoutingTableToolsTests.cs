using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;

namespace MikroTik.Mcp.Tests.Tools;

public class RoutingTableToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public RoutingTableToolsTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
    }

    // --- Routing Tables ---

    [Fact]
    public async Task ListRoutingTables_Returns_Tables()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string> { ["name"] = "main", ["fib"] = "yes" },
            new Dictionary<string, string> { ["name"] = "vpn", ["fib"] = "yes" },
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RoutingTableTools.ListRoutingTables(_routerManager);

        Assert.Contains("main", output);
        Assert.Contains("vpn", output);
    }

    [Fact]
    public async Task ListRoutingTables_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.SuccessWithRows([]));

        var output = await RoutingTableTools.ListRoutingTables(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AddRoutingTable_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1"));

        var output = await RoutingTableTools.AddRoutingTable(_routerManager, name: "vpn");

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("vpn", output);
    }

    [Fact]
    public async Task AddRoutingTable_With_Comment()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*2"));

        var output = await RoutingTableTools.AddRoutingTable(
            _routerManager, name: "isp-backup", comment: "Backup ISP table");

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("isp-backup", output);
    }

    [Fact]
    public async Task RemoveRoutingTable_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await RoutingTableTools.RemoveRoutingTable(_routerManager, "*1");

        Assert.Contains("removed", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*1", output);
    }

    // --- Routing Rules ---

    [Fact]
    public async Task ListRoutingRules_Returns_Rules()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["src-address"] = "192.168.1.0/24",
                ["action"] = "lookup",
                ["table"] = "vpn"
            },
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RoutingTableTools.ListRoutingRules(_routerManager);

        Assert.Contains("192.168.1.0/24", output);
        Assert.Contains("lookup", output);
        Assert.Contains("vpn", output);
    }

    [Fact]
    public async Task AddRoutingRule_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1"));

        var output = await RoutingTableTools.AddRoutingRule(
            _routerManager, action: "lookup", table: "vpn",
            srcAddress: "192.168.1.0/24");

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("lookup", output);
    }

    [Fact]
    public async Task AddRoutingRule_With_RoutingMark()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*2"));

        var output = await RoutingTableTools.AddRoutingRule(
            _routerManager, action: "lookup-only-in-table", table: "vpn",
            routingMark: "to_vpn");

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RemoveRoutingRule_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await RoutingTableTools.RemoveRoutingRule(_routerManager, "*3");

        Assert.Contains("removed", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*3", output);
    }

    [Fact]
    public async Task ListRoutingTables_Error_Returns_Error_Message()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns<ApiCommandResult>(x => throw new InvalidOperationException("timeout"));

        var output = await RoutingTableTools.ListRoutingTables(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("timeout", output);
    }
}
