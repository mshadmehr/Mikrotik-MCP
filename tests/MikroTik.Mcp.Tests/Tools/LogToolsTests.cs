using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MikroTik.Mcp.Tests.Tools;

public class LogToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public LogToolsTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
        _routerManager.GetClient(Arg.Any<string>()).Returns(_client);
    }

    // --- GetLog ---

    [Fact]
    public async Task GetLog_Returns_Log_Entries()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["time"] = "jan/15 10:30:00",
                ["topics"] = "system,info",
                ["message"] = "router rebooted"
            },
            new Dictionary<string, string>
            {
                ["time"] = "jan/15 10:30:05",
                ["topics"] = "dhcp,info",
                ["message"] = "lease assigned 192.168.1.100"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await LogTools.GetLog(_routerManager);

        Assert.Contains("router rebooted", output);
        Assert.Contains("lease assigned", output);
        Assert.Contains("System Log", output);
    }

    [Fact]
    public async Task GetLog_With_Topics_Filter()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["time"] = "jan/15 11:00:00",
                ["topics"] = "firewall,info",
                ["message"] = "input: in:ether1 blocked"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await LogTools.GetLog(_routerManager, topics: "firewall");

        Assert.Contains("firewall", output);
        Assert.Contains("blocked", output);
    }

    [Fact]
    public async Task GetLog_With_Limit_Truncates_Results()
    {
        var rows = new List<Dictionary<string, string>>();
        for (var i = 0; i < 10; i++)
        {
            rows.Add(new Dictionary<string, string>
            {
                ["time"] = $"jan/15 10:{i:D2}:00",
                ["topics"] = "system,info",
                ["message"] = $"log entry {i}"
            });
        }
        var result = ApiCommandResult.SuccessWithRows(rows);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await LogTools.GetLog(_routerManager, limit: 3);

        // Should only contain the last 3 entries (entries 7, 8, 9)
        Assert.Contains("log entry 7", output);
        Assert.Contains("log entry 8", output);
        Assert.Contains("log entry 9", output);
        Assert.Contains("last 3", output);
        Assert.DoesNotContain("log entry 0", output);
    }

    [Fact]
    public async Task GetLog_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await LogTools.GetLog(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetLog_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Connection refused"));

        var output = await LogTools.GetLog(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("Connection refused", output);
    }

    [Fact]
    public async Task GetLog_With_Named_Router_Uses_GetClient()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["time"] = "jan/15 12:00:00",
                ["topics"] = "system,info",
                ["message"] = "test message"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await LogTools.GetLog(_routerManager, router: "office");

        _routerManager.Received(1).GetClient("office");
        Assert.Contains("test message", output);
    }
}
