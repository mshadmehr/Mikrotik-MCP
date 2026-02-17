using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MikroTik.Mcp.Tests.Tools;

public class SystemToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public SystemToolsTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
        _routerManager.GetClient(Arg.Any<string>()).Returns(_client);
    }

    [Fact]
    public async Task GetIdentity_Returns_Router_Name()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string> { ["name"] = "MyRouter" }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await SystemTools.GetIdentity(_routerManager);

        Assert.Contains("MyRouter", output);
    }

    [Fact]
    public async Task GetIdentity_With_Named_Router_Uses_GetClient()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string> { ["name"] = "Router2" }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await SystemTools.GetIdentity(_routerManager, router: "office");

        _routerManager.Received(1).GetClient("office");
        Assert.Contains("Router2", output);
    }

    [Fact]
    public async Task GetIdentity_Empty_Result_Returns_Unknown()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await SystemTools.GetIdentity(_routerManager);

        Assert.Contains("Unknown", output);
    }

    [Fact]
    public async Task SetIdentity_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await SystemTools.SetIdentity(_routerManager, "NewName");

        Assert.Contains("NewName", output);
    }

    [Fact]
    public async Task GetSystemResource_Returns_Resource_Info()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["uptime"] = "3d12h",
                ["version"] = "7.21",
                ["cpu-load"] = "5",
                ["free-memory"] = "128000000",
                ["total-memory"] = "256000000"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await SystemTools.GetSystemResource(_routerManager);

        Assert.Contains("7.21", output);
        Assert.Contains("3d12h", output);
    }

    [Fact]
    public async Task RebootRouter_Without_Confirm_Returns_Cancelled()
    {
        var output = await SystemTools.RebootRouter(_routerManager, confirm: false);

        Assert.Contains("cancelled", output, StringComparison.OrdinalIgnoreCase);
        await _client.DidNotReceive().ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RebootRouter_With_Confirm_Executes_Reboot()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await SystemTools.RebootRouter(_routerManager, confirm: true);

        Assert.Contains("reboot", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetIdentity_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Connection refused"));

        var output = await SystemTools.GetIdentity(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("Connection refused", output);
    }
}
