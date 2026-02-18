using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;

namespace MikroTik.Mcp.Tests.Tools;

public class FirewallMangleToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public FirewallMangleToolsTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
    }

    [Fact]
    public async Task ListFirewallMangleRules_Returns_Rules()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["chain"] = "prerouting",
                ["action"] = "mark-connection",
                ["new-connection-mark"] = "vpn_conn"
            },
            new Dictionary<string, string>
            {
                ["chain"] = "prerouting",
                ["action"] = "mark-routing",
                ["new-routing-mark"] = "to_vpn"
            },
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await FirewallMangleTools.ListFirewallMangleRules(_routerManager);

        Assert.Contains("mark-connection", output);
        Assert.Contains("vpn_conn", output);
        Assert.Contains("mark-routing", output);
        Assert.Contains("to_vpn", output);
    }

    [Fact]
    public async Task ListFirewallMangleRules_With_Chain_Filter()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.SuccessWithRows([]));

        var output = await FirewallMangleTools.ListFirewallMangleRules(_routerManager, chain: "forward");

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AddFirewallMangleRule_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1"));

        var output = await FirewallMangleTools.AddFirewallMangleRule(
            _routerManager, chain: "prerouting", action: "mark-connection",
            newConnectionMark: "my_conn", comment: "VPN traffic");

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("prerouting", output);
        Assert.Contains("mark-connection", output);
    }

    [Fact]
    public async Task AddFirewallMangleRule_With_Routing_Mark()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*2"));

        var output = await FirewallMangleTools.AddFirewallMangleRule(
            _routerManager, chain: "prerouting", action: "mark-routing",
            srcAddress: "192.168.1.0/24", newRoutingMark: "to_vpn", passthrough: false);

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RemoveFirewallMangleRule_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await FirewallMangleTools.RemoveFirewallMangleRule(_routerManager, "*5");

        Assert.Contains("removed", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*5", output);
    }

    [Fact]
    public async Task EnableFirewallMangleRule_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await FirewallMangleTools.EnableFirewallMangleRule(_routerManager, "*3");

        Assert.Contains("enabled", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DisableFirewallMangleRule_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await FirewallMangleTools.DisableFirewallMangleRule(_routerManager, "*3");

        Assert.Contains("disabled", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task MoveFirewallMangleRule_With_Destination_Shows_Position()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await FirewallMangleTools.MoveFirewallMangleRule(_routerManager, "*2", destination: "*1");

        Assert.Contains("moved", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("before", output);
    }

    [Fact]
    public async Task MoveFirewallMangleRule_Without_Destination_Moves_To_End()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await FirewallMangleTools.MoveFirewallMangleRule(_routerManager, "*2");

        Assert.Contains("moved", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("end", output);
    }

    [Fact]
    public async Task ListFirewallMangleRules_Error_Returns_Error_Message()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns<ApiCommandResult>(x => throw new InvalidOperationException("connection failed"));

        var output = await FirewallMangleTools.ListFirewallMangleRules(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("connection failed", output);
    }
}
