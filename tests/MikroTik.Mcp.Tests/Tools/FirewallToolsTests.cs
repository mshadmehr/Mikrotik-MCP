using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;

namespace MikroTik.Mcp.Tests.Tools;

public class FirewallToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public FirewallToolsTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
    }

    [Fact]
    public async Task ListFirewallFilterRules_Returns_Rules()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["chain"] = "input",
                ["action"] = "accept",
                ["protocol"] = "tcp",
                ["dst-port"] = "22"
            },
            new Dictionary<string, string>
            {
                ["chain"] = "input",
                ["action"] = "drop"
            },
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await FirewallTools.ListFirewallFilterRules(_routerManager);

        Assert.Contains("accept", output);
        Assert.Contains("drop", output);
        Assert.Contains("22", output);
    }

    [Fact]
    public async Task AddFirewallFilterRule_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1"));

        var output = await FirewallTools.AddFirewallFilterRule(
            _routerManager, chain: "input", action: "accept",
            protocol: "tcp", dstPort: "443", comment: "Allow HTTPS");

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("input", output);
        Assert.Contains("accept", output);
    }

    [Fact]
    public async Task RemoveFirewallFilterRule_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await FirewallTools.RemoveFirewallFilterRule(_routerManager, "*5");

        Assert.Contains("removed", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*5", output);
    }

    [Fact]
    public async Task EnableFirewallRule_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await FirewallTools.EnableFirewallRule(_routerManager, "*3");

        Assert.Contains("enabled", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task MoveFirewallRule_With_Destination_Shows_Position()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await FirewallTools.MoveFirewallRule(_routerManager, "*2", destination: "*1");

        Assert.Contains("moved", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("before", output);
    }

    [Fact]
    public async Task AddFirewallNatRule_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1"));

        var output = await FirewallTools.AddFirewallNatRule(
            _routerManager, chain: "srcnat", action: "masquerade",
            outInterface: "ether1");

        Assert.Contains("NAT rule added", output);
        Assert.Contains("srcnat", output);
    }
}
