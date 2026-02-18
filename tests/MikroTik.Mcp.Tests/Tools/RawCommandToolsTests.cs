using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MikroTik.Mcp.Tests.Tools;

public class RawCommandToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public RawCommandToolsTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
        _routerManager.GetClient(Arg.Any<string>()).Returns(_client);
    }

    // --- ExecuteCommand: No results ---

    [Fact]
    public async Task ExecuteCommand_No_Results_Returns_Success_Message()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await RawCommandTools.ExecuteCommand(_routerManager, "/system/reboot");

        Assert.Contains("Command completed successfully", output);
    }

    [Fact]
    public async Task ExecuteCommand_No_Results_With_ReturnValue()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1A"));

        var output = await RawCommandTools.ExecuteCommand(_routerManager, "/ip/address/add");

        Assert.Contains("Return value", output);
        Assert.Contains("*1A", output);
    }

    // --- ExecuteCommand: Single result ---

    [Fact]
    public async Task ExecuteCommand_Single_Result_Returns_Formatted_Single()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "MyRouter",
                ["version"] = "7.21"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RawCommandTools.ExecuteCommand(_routerManager, "/system/identity/print");

        Assert.Contains("MyRouter", output);
        Assert.Contains("7.21", output);
        Assert.Contains("/system/identity/print", output);
    }

    // --- ExecuteCommand: Multiple results ---

    [Fact]
    public async Task ExecuteCommand_Multiple_Results_Returns_Formatted_Table()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "ether1",
                ["type"] = "ether"
            },
            new Dictionary<string, string>
            {
                ["name"] = "ether2",
                ["type"] = "ether"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RawCommandTools.ExecuteCommand(_routerManager, "/interface/print");

        Assert.Contains("ether1", output);
        Assert.Contains("ether2", output);
        Assert.Contains("2 total", output);
    }

    // --- ExecuteCommand: With attributes ---

    [Fact]
    public async Task ExecuteCommand_With_Attributes()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1"));

        var output = await RawCommandTools.ExecuteCommand(_routerManager,
            "/ip/address/add",
            attributes: "address=192.168.1.1/24,interface=ether1");

        Assert.Contains("Return value", output);
        Assert.Contains("*1", output);
    }

    // --- ExecuteCommand: With query ---

    [Fact]
    public async Task ExecuteCommand_With_Query()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "ether1",
                ["type"] = "ether"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RawCommandTools.ExecuteCommand(_routerManager,
            "/interface/print",
            query: "?name=ether1,?type=ether");

        Assert.Contains("ether1", output);
    }

    // --- ExecuteCommand: With proplist ---

    [Fact]
    public async Task ExecuteCommand_With_Proplist()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "bridge1",
                ["type"] = "bridge"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RawCommandTools.ExecuteCommand(_routerManager,
            "/interface/print",
            proplist: "name,type");

        Assert.Contains("bridge1", output);
        Assert.Contains("bridge", output);
    }

    // --- ExecuteCommand: Error ---

    [Fact]
    public async Task ExecuteCommand_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("no such command prefix"));

        var output = await RawCommandTools.ExecuteCommand(_routerManager, "/invalid/command");

        Assert.Contains("Error", output);
        Assert.Contains("no such command prefix", output);
    }

    [Fact]
    public async Task ExecuteCommand_With_Named_Router_Uses_GetClient()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await RawCommandTools.ExecuteCommand(_routerManager,
            "/system/identity/print",
            router: "remote");

        _routerManager.Received(1).GetClient("remote");
        Assert.Contains("Command completed successfully", output);
    }

    // --- ExecuteCommand: Combined attributes, query, and proplist ---

    [Fact]
    public async Task ExecuteCommand_With_All_Optional_Params()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "ether1"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RawCommandTools.ExecuteCommand(_routerManager,
            "/interface/print",
            attributes: "disabled=false",
            query: "?type=ether",
            proplist: "name");

        Assert.Contains("ether1", output);
    }
}
