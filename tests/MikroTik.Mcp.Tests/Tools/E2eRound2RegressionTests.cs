using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using NSubstitute;

namespace MikroTik.Mcp.Tests.Tools;

/// <summary>
/// Regression tests for the findings of the second E2E run (20261019-1749-858bd02):
/// F-001 unbounded ping/traceroute count, F-002 whitespace-only values, F-005 non-positive limits.
/// Every rejected call must fail before any router access.
/// </summary>
public class E2eRound2RegressionTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public E2eRound2RegressionTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
        _routerManager.GetClient(Arg.Any<string>()).Returns(_client);
    }

    private void AssertRejectedBeforeRouterAccess(string output, string expectedFragment)
    {
        Assert.StartsWith("Error:", output, StringComparison.Ordinal);
        Assert.Contains(expectedFragment, output, StringComparison.Ordinal);
        _routerManager.DidNotReceiveWithAnyArgs().GetDefaultClient();
        _routerManager.DidNotReceiveWithAnyArgs().GetClient(default!);
    }

    // --- F-001 ---

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    [InlineData(100000)]
    public async Task Ping_Rejects_Count_Outside_1_To_100(int count)
    {
        var output = await DiagnosticTools.Ping(_routerManager, "127.0.0.1", count);

        AssertRejectedBeforeRouterAccess(output, "count must be between 1 and 100");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task Traceroute_Rejects_Count_Outside_1_To_100(int count)
    {
        var output = await DiagnosticTools.Traceroute(_routerManager, "127.0.0.1", count: count);

        AssertRejectedBeforeRouterAccess(output, "count must be between 1 and 100");
    }

    // --- F-002 ---

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public async Task SetIdentity_Rejects_Blank_Names(string name)
    {
        var output = await SystemTools.SetIdentity(_routerManager, name);

        AssertRejectedBeforeRouterAccess(output, "name cannot be empty or whitespace-only");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("two words")]
    public async Task Add_Firewall_Rules_Reject_Blank_Or_Invalid_Chain(string chain)
    {
        var outputs = new[]
        {
            await FirewallTools.AddFirewallFilterRule(_routerManager, chain, "accept"),
            await FirewallTools.AddFirewallNatRule(_routerManager, chain, "masquerade"),
            await FirewallMangleTools.AddFirewallMangleRule(_routerManager, chain, "accept"),
            await FirewallRawTools.AddFirewallRawRule(_routerManager, chain, "accept"),
        };

        foreach (var output in outputs)
        {
            Assert.StartsWith("Error:", output, StringComparison.Ordinal);
            Assert.Contains("chain", output, StringComparison.Ordinal);
        }

        _routerManager.DidNotReceiveWithAnyArgs().GetDefaultClient();
    }

    // --- F-005 ---

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetLog_Rejects_Non_Positive_Limit(int limit)
    {
        var output = await LogTools.GetLog(_routerManager, limit: limit);

        AssertRejectedBeforeRouterAccess(output, "limit must be at least 1");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task ListFirewallConnections_Rejects_Non_Positive_Limit(int limit)
    {
        var output = await FirewallTools.ListFirewallConnections(_routerManager, limit: limit);

        AssertRejectedBeforeRouterAccess(output, "limit must be at least 1");
    }

    // --- validators ---

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(100)]
    public void ValidateProbeCount_Accepts_1_To_100(int value) =>
        Assert.Null(InputValidator.ValidateProbeCount(value, "count"));

    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    [InlineData(int.MaxValue)]
    public void ValidateLimit_Accepts_Positive_Values(int value) =>
        Assert.Null(InputValidator.ValidateLimit(value, "limit"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void ValidateRequiredText_Rejects_Blank(string? value) =>
        Assert.NotNull(InputValidator.ValidateRequiredText(value, "name"));

    [Fact]
    public void ValidateRequiredText_Accepts_Text_With_Spaces_Inside() =>
        Assert.Null(InputValidator.ValidateRequiredText("my router", "name"));
}
