using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MikroTik.Mcp.Tests.Tools;

public class UserToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public UserToolsTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
        _routerManager.GetClient(Arg.Any<string>()).Returns(_client);
    }

    // --- ListUsers ---

    [Fact]
    public async Task ListUsers_Returns_Users()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "admin",
                ["group"] = "full",
                ["last-logged-in"] = "jan/15/2025 10:30:00",
                ["disabled"] = "false",
                ["comment"] = "System administrator"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await UserTools.ListUsers(_routerManager);

        Assert.Contains("admin", output);
        Assert.Contains("full", output);
        Assert.Contains("System Users", output);
    }

    [Fact]
    public async Task ListUsers_Multiple_Users()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "admin",
                ["group"] = "full",
                ["last-logged-in"] = "jan/15/2025 10:30:00",
                ["disabled"] = "false",
                ["comment"] = ""
            },
            new Dictionary<string, string>
            {
                ["name"] = "monitor",
                ["group"] = "read",
                ["last-logged-in"] = "jan/14/2025 08:00:00",
                ["disabled"] = "false",
                ["comment"] = "Read-only user"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await UserTools.ListUsers(_routerManager);

        Assert.Contains("admin", output);
        Assert.Contains("monitor", output);
        Assert.Contains("2 total", output);
    }

    [Fact]
    public async Task ListUsers_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await UserTools.ListUsers(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListUsers_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Connection refused"));

        var output = await UserTools.ListUsers(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("Connection refused", output);
    }

    // --- ListActiveUsers ---

    [Fact]
    public async Task ListActiveUsers_Returns_Active_Sessions()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "admin",
                ["address"] = "192.168.1.5",
                ["via"] = "api",
                ["when"] = "jan/15/2025 10:30:00"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await UserTools.ListActiveUsers(_routerManager);

        Assert.Contains("admin", output);
        Assert.Contains("192.168.1.5", output);
        Assert.Contains("api", output);
        Assert.Contains("Active User Sessions", output);
    }

    [Fact]
    public async Task ListActiveUsers_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await UserTools.ListActiveUsers(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListActiveUsers_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Permission denied"));

        var output = await UserTools.ListActiveUsers(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("Permission denied", output);
    }
}
