using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MikroTik.Mcp.Tests.Tools;

public class InterfaceToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public InterfaceToolsTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
        _routerManager.GetClient(Arg.Any<string>()).Returns(_client);
    }

    // --- ListInterfaces ---

    [Fact]
    public async Task ListInterfaces_Returns_Interface_List()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "ether1",
                ["type"] = "ether",
                ["running"] = "true",
                ["disabled"] = "false",
                ["mtu"] = "1500",
                ["mac-address"] = "AA:BB:CC:DD:EE:FF",
                ["comment"] = ""
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await InterfaceTools.ListInterfaces(_routerManager);

        Assert.Contains("ether1", output);
        Assert.Contains("ether", output);
    }

    [Fact]
    public async Task ListInterfaces_With_Type_Filter()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "bridge1",
                ["type"] = "bridge",
                ["running"] = "true",
                ["disabled"] = "false",
                ["mtu"] = "1500",
                ["mac-address"] = "00:11:22:33:44:55",
                ["comment"] = ""
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await InterfaceTools.ListInterfaces(_routerManager, type: "bridge");

        Assert.Contains("bridge1", output);
    }

    [Fact]
    public async Task ListInterfaces_RunningOnly_Filter()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "ether1",
                ["type"] = "ether",
                ["running"] = "true",
                ["disabled"] = "false",
                ["mtu"] = "1500",
                ["mac-address"] = "AA:BB:CC:DD:EE:FF",
                ["comment"] = ""
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await InterfaceTools.ListInterfaces(_routerManager, runningOnly: true);

        Assert.Contains("ether1", output);
    }

    [Fact]
    public async Task ListInterfaces_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await InterfaceTools.ListInterfaces(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListInterfaces_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Connection refused"));

        var output = await InterfaceTools.ListInterfaces(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("Connection refused", output);
    }

    // --- GetInterface ---

    [Fact]
    public async Task GetInterface_Returns_Interface_Details()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "ether1",
                ["type"] = "ether",
                ["running"] = "true",
                ["mtu"] = "1500"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await InterfaceTools.GetInterface(_routerManager, "ether1");

        Assert.Contains("ether1", output);
        Assert.Contains("1500", output);
    }

    [Fact]
    public async Task GetInterface_Not_Found_Returns_Message()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await InterfaceTools.GetInterface(_routerManager, "ether99");

        Assert.Contains("not found", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetInterface_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Timeout"));

        var output = await InterfaceTools.GetInterface(_routerManager, "ether1");

        Assert.Contains("Error", output);
        Assert.Contains("Timeout", output);
    }

    // --- EnableInterface ---

    [Fact]
    public async Task EnableInterface_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await InterfaceTools.EnableInterface(_routerManager, "ether1");

        Assert.Contains("ether1", output);
        Assert.Contains("enabled", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EnableInterface_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("No such interface"));

        var output = await InterfaceTools.EnableInterface(_routerManager, "ether99");

        Assert.Contains("Error", output);
        Assert.Contains("No such interface", output);
    }

    // --- DisableInterface ---

    [Fact]
    public async Task DisableInterface_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await InterfaceTools.DisableInterface(_routerManager, "ether2");

        Assert.Contains("ether2", output);
        Assert.Contains("disabled", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DisableInterface_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Permission denied"));

        var output = await InterfaceTools.DisableInterface(_routerManager, "ether1");

        Assert.Contains("Error", output);
        Assert.Contains("Permission denied", output);
    }

    // --- SetInterfaceComment ---

    [Fact]
    public async Task SetInterfaceComment_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await InterfaceTools.SetInterfaceComment(_routerManager, "ether1", "WAN uplink");

        Assert.Contains("ether1", output);
        Assert.Contains("Comment", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SetInterfaceComment_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Not found"));

        var output = await InterfaceTools.SetInterfaceComment(_routerManager, "ether99", "test");

        Assert.Contains("Error", output);
        Assert.Contains("Not found", output);
    }

    // --- GetInterfaceTraffic ---

    [Fact]
    public async Task GetInterfaceTraffic_Returns_Traffic_Stats()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "ether1",
                ["tx-byte"] = "123456",
                ["rx-byte"] = "654321",
                ["tx-packet"] = "100",
                ["rx-packet"] = "200",
                ["tx-error"] = "0",
                ["rx-error"] = "0",
                ["tx-drop"] = "0",
                ["rx-drop"] = "0"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await InterfaceTools.GetInterfaceTraffic(_routerManager, "ether1");

        Assert.Contains("ether1", output);
        Assert.Contains("123456", output);
        Assert.Contains("654321", output);
    }

    [Fact]
    public async Task GetInterfaceTraffic_Not_Found_Returns_Message()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await InterfaceTools.GetInterfaceTraffic(_routerManager, "ether99");

        Assert.Contains("not found", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetInterfaceTraffic_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Connection lost"));

        var output = await InterfaceTools.GetInterfaceTraffic(_routerManager, "ether1");

        Assert.Contains("Error", output);
        Assert.Contains("Connection lost", output);
    }
}
