using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MikroTik.Mcp.Tests.Tools;

public class FirewallRawToolsTests
{
    private readonly IRouterManager routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient client = Substitute.For<IRouterOsApiClient>();

    public FirewallRawToolsTests()
    {
        routerManager.GetDefaultClient().Returns(client);
        routerManager.GetClient(Arg.Any<string>()).Returns(client);
    }

    // --- ListFirewallRawRules ---

    [Fact]
    public async Task ListFirewallRawRules_Returns_Rules()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["chain"] = "prerouting",
                ["action"] = "notrack",
                ["protocol"] = "udp",
                ["dst-port"] = "53"
            },
            new Dictionary<string, string>
            {
                ["chain"] = "prerouting",
                ["action"] = "drop",
                ["src-address"] = "10.0.0.0/8"
            },
        ]);
        client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await FirewallRawTools.ListFirewallRawRules(routerManager);

        Assert.Contains("Raw Rules", output);
        Assert.Contains("notrack", output);
        Assert.Contains("drop", output);
        Assert.Contains("53", output);
    }

    [Fact]
    public async Task ListFirewallRawRules_With_Chain_Filter()
    {
        client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.SuccessWithRows([]));

        var output = await FirewallRawTools.ListFirewallRawRules(routerManager, chain: "prerouting");

        Assert.Contains("Raw Rules", output);
    }

    [Fact]
    public async Task ListFirewallRawRules_On_Exception_Returns_Error()
    {
        client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("not connected"));

        var output = await FirewallRawTools.ListFirewallRawRules(routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("not connected", output);
    }

    // --- AddFirewallRawRule ---

    [Fact]
    public async Task AddFirewallRawRule_Returns_Confirmation()
    {
        client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1"));

        var output = await FirewallRawTools.AddFirewallRawRule(
            routerManager, chain: "prerouting", action: "notrack",
            protocol: "udp", dstPort: "53", comment: "Bypass conntrack for DNS");

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("prerouting", output);
        Assert.Contains("notrack", output);
    }

    [Fact]
    public async Task AddFirewallRawRule_Disabled_Returns_Confirmation()
    {
        client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*2"));

        var output = await FirewallRawTools.AddFirewallRawRule(
            routerManager, chain: "prerouting", action: "drop",
            srcAddress: "192.168.1.0/24", disabled: true);

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AddFirewallRawRule_On_Exception_Returns_Error()
    {
        client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("invalid chain"));

        var output = await FirewallRawTools.AddFirewallRawRule(
            routerManager, chain: "invalid", action: "drop");

        Assert.Contains("Error", output);
        Assert.Contains("invalid chain", output);
    }

    // --- RemoveFirewallRawRule ---

    [Fact]
    public async Task RemoveFirewallRawRule_Returns_Confirmation()
    {
        client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await FirewallRawTools.RemoveFirewallRawRule(routerManager, "*1");

        Assert.Contains("removed", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*1", output);
    }

    [Fact]
    public async Task RemoveFirewallRawRule_On_Exception_Returns_Error()
    {
        client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("no such item"));

        var output = await FirewallRawTools.RemoveFirewallRawRule(routerManager, "*999");

        Assert.Contains("Error", output);
        Assert.Contains("no such item", output);
    }

    // --- EnableFirewallRawRule ---

    [Fact]
    public async Task EnableFirewallRawRule_Returns_Confirmation()
    {
        client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await FirewallRawTools.EnableFirewallRawRule(routerManager, "*1");

        Assert.Contains("enabled", output, StringComparison.OrdinalIgnoreCase);
    }

    // --- DisableFirewallRawRule ---

    [Fact]
    public async Task DisableFirewallRawRule_Returns_Confirmation()
    {
        client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await FirewallRawTools.DisableFirewallRawRule(routerManager, "*1");

        Assert.Contains("disabled", output, StringComparison.OrdinalIgnoreCase);
    }

    // --- MoveFirewallRawRule ---

    [Fact]
    public async Task MoveFirewallRawRule_With_Destination_Returns_Confirmation()
    {
        client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await FirewallRawTools.MoveFirewallRawRule(routerManager, "*2", destination: "*1");

        Assert.Contains("moved before", output);
        Assert.Contains("*2", output);
        Assert.Contains("*1", output);
    }

    [Fact]
    public async Task MoveFirewallRawRule_Without_Destination_Moves_To_End()
    {
        client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await FirewallRawTools.MoveFirewallRawRule(routerManager, "*2");

        Assert.Contains("moved to end", output);
    }
}
