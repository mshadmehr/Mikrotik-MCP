using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MikroTik.Mcp.Tests.Tools;

public class BridgeVlanToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public BridgeVlanToolsTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
        _routerManager.GetClient(Arg.Any<string>()).Returns(_client);
    }

    // --- ListBridges ---

    [Fact]
    public async Task ListBridges_Returns_Bridges()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "bridge1",
                ["mtu"] = "1500",
                ["protocol-mode"] = "rstp",
                ["vlan-filtering"] = "true",
                ["running"] = "true",
                ["disabled"] = "false",
                ["comment"] = "Main bridge"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await BridgeVlanTools.ListBridges(_routerManager);

        Assert.Contains("bridge1", output);
        Assert.Contains("rstp", output);
        Assert.Contains("Bridges", output);
    }

    [Fact]
    public async Task ListBridges_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await BridgeVlanTools.ListBridges(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListBridges_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Connection refused"));

        var output = await BridgeVlanTools.ListBridges(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("Connection refused", output);
    }

    // --- ListBridgePorts ---

    [Fact]
    public async Task ListBridgePorts_Returns_Ports()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["interface"] = "ether2",
                ["bridge"] = "bridge1",
                ["pvid"] = "1",
                ["hw"] = "yes",
                ["disabled"] = "false",
                ["comment"] = ""
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await BridgeVlanTools.ListBridgePorts(_routerManager);

        Assert.Contains("ether2", output);
        Assert.Contains("bridge1", output);
        Assert.Contains("Bridge Ports", output);
    }

    [Fact]
    public async Task ListBridgePorts_With_Bridge_Filter()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["interface"] = "ether3",
                ["bridge"] = "bridge2",
                ["pvid"] = "10",
                ["hw"] = "no",
                ["disabled"] = "false",
                ["comment"] = "VLAN 10 port"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await BridgeVlanTools.ListBridgePorts(_routerManager, bridge: "bridge2");

        Assert.Contains("ether3", output);
        Assert.Contains("bridge2", output);
    }

    [Fact]
    public async Task ListBridgePorts_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await BridgeVlanTools.ListBridgePorts(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListBridgePorts_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Timeout"));

        var output = await BridgeVlanTools.ListBridgePorts(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("Timeout", output);
    }

    // --- ListVlans ---

    [Fact]
    public async Task ListVlans_Returns_Vlans()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "vlan10",
                ["vlan-id"] = "10",
                ["interface"] = "ether1",
                ["mtu"] = "1500",
                ["running"] = "true",
                ["disabled"] = "false",
                ["comment"] = "Management VLAN"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await BridgeVlanTools.ListVlans(_routerManager);

        Assert.Contains("vlan10", output);
        Assert.Contains("10", output);
        Assert.Contains("VLANs", output);
    }

    [Fact]
    public async Task ListVlans_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await BridgeVlanTools.ListVlans(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListVlans_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Connection lost"));

        var output = await BridgeVlanTools.ListVlans(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("Connection lost", output);
    }
}
