using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;

namespace MikroTik.Mcp.Tests.Tools;

public class FirewallAddressListToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public FirewallAddressListToolsTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
    }

    [Fact]
    public async Task ListFirewallAddressList_Returns_Entries()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["list"] = "blocklist",
                ["address"] = "10.0.0.1",
                ["dynamic"] = "false"
            },
            new Dictionary<string, string>
            {
                ["list"] = "blocklist",
                ["address"] = "192.168.1.0/24",
                ["timeout"] = "1d00:00:00"
            },
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await FirewallAddressListTools.ListFirewallAddressList(_routerManager);

        Assert.Contains("blocklist", output);
        Assert.Contains("10.0.0.1", output);
        Assert.Contains("192.168.1.0/24", output);
    }

    [Fact]
    public async Task ListFirewallAddressList_With_Filter_Returns_Filtered()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.SuccessWithRows([]));

        var output = await FirewallAddressListTools.ListFirewallAddressList(_routerManager, list: "whitelist");

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AddFirewallAddressListEntry_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1"));

        var output = await FirewallAddressListTools.AddFirewallAddressListEntry(
            _routerManager, list: "blocklist", address: "10.0.0.1", comment: "Bad actor");

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("blocklist", output);
        Assert.Contains("10.0.0.1", output);
    }

    [Fact]
    public async Task AddFirewallAddressListEntry_With_Timeout()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*2"));

        var output = await FirewallAddressListTools.AddFirewallAddressListEntry(
            _routerManager, list: "temp-ban", address: "172.16.0.0/12", timeout: "1d");

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("temp-ban", output);
    }

    [Fact]
    public async Task RemoveFirewallAddressListEntry_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await FirewallAddressListTools.RemoveFirewallAddressListEntry(_routerManager, "*3");

        Assert.Contains("removed", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*3", output);
    }

    [Fact]
    public async Task ListFirewallAddressList_Error_Returns_Error_Message()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns<ApiCommandResult>(x => throw new InvalidOperationException("not connected"));

        var output = await FirewallAddressListTools.ListFirewallAddressList(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("not connected", output);
    }
}
