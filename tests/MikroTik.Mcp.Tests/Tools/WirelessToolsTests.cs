using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MikroTik.Mcp.Tests.Tools;

public class WirelessToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public WirelessToolsTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
        _routerManager.GetClient(Arg.Any<string>()).Returns(_client);
    }

    // --- ListWifiInterfaces ---

    [Fact]
    public async Task ListWifiInterfaces_New_Wifi_Returns_Interfaces()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "wifi1",
                ["type"] = "wifi",
                ["running"] = "true"
            }
        ]);
        // First call (new wifi) succeeds
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await WirelessTools.ListWifiInterfaces(_routerManager);

        Assert.Contains("wifi1", output);
        Assert.Contains("WiFi Interfaces", output);
    }

    [Fact]
    public async Task ListWifiInterfaces_Falls_Back_To_Legacy_Wireless()
    {
        var legacyResult = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "wlan1",
                ["type"] = "wireless",
                ["running"] = "true"
            }
        ]);

        // First call (new wifi) throws, second call (legacy wireless) succeeds
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(
                _ => throw new InvalidOperationException("no such command"),
                _ => legacyResult);

        var output = await WirelessTools.ListWifiInterfaces(_routerManager);

        Assert.Contains("wlan1", output);
        Assert.Contains("Wireless Interfaces", output);
    }

    [Fact]
    public async Task ListWifiInterfaces_Both_Fail_Returns_Error()
    {
        // Both calls throw; the second exception is caught by the outer try-catch
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("No wireless package"));

        var output = await WirelessTools.ListWifiInterfaces(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("No wireless package", output);
    }

    // --- ListWifiClients ---

    [Fact]
    public async Task ListWifiClients_New_Wifi_Returns_Clients()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["interface"] = "wifi1",
                ["mac-address"] = "AA:BB:CC:DD:EE:FF",
                ["signal"] = "-55",
                ["tx-rate"] = "300Mbps",
                ["rx-rate"] = "150Mbps",
                ["uptime"] = "1h30m",
                ["packets"] = "12345",
                ["bytes"] = "6789012"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await WirelessTools.ListWifiClients(_routerManager);

        Assert.Contains("AA:BB:CC:DD:EE:FF", output);
        Assert.Contains("wifi1", output);
        Assert.Contains("WiFi Clients", output);
    }

    [Fact]
    public async Task ListWifiClients_With_Interface_Filter()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["interface"] = "wifi2",
                ["mac-address"] = "11:22:33:44:55:66",
                ["signal"] = "-40",
                ["tx-rate"] = "600Mbps",
                ["rx-rate"] = "300Mbps",
                ["uptime"] = "30m",
                ["packets"] = "5000",
                ["bytes"] = "1000000"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await WirelessTools.ListWifiClients(_routerManager, @interface: "wifi2");

        Assert.Contains("wifi2", output);
        Assert.Contains("11:22:33:44:55:66", output);
    }

    [Fact]
    public async Task ListWifiClients_Falls_Back_To_Legacy_Wireless()
    {
        var legacyResult = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["interface"] = "wlan1",
                ["mac-address"] = "AA:BB:CC:DD:EE:00",
                ["signal-strength"] = "-60",
                ["tx-rate"] = "54Mbps",
                ["rx-rate"] = "54Mbps",
                ["uptime"] = "2h",
                ["packets"] = "8000",
                ["bytes"] = "2000000"
            }
        ]);

        // First call (new wifi) throws, second call (legacy wireless) succeeds
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(
                _ => throw new InvalidOperationException("no such command"),
                _ => legacyResult);

        var output = await WirelessTools.ListWifiClients(_routerManager);

        Assert.Contains("wlan1", output);
        Assert.Contains("Wireless Clients", output);
    }

    [Fact]
    public async Task ListWifiClients_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await WirelessTools.ListWifiClients(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListWifiClients_Both_Fail_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("No wireless package"));

        var output = await WirelessTools.ListWifiClients(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("No wireless package", output);
    }
}
