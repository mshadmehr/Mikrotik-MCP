using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MikroTik.Mcp.Tests.Tools;

public class VpnToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public VpnToolsTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
        _routerManager.GetClient(Arg.Any<string>()).Returns(_client);
    }

    // --- ListWireguardPeers ---

    [Fact]
    public async Task ListWireguardPeers_Returns_Peers()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["interface"] = "wg0",
                ["public-key"] = "abcd1234publickey==",
                ["endpoint-address"] = "203.0.113.1",
                ["endpoint-port"] = "51820",
                ["allowed-address"] = "10.0.0.2/32",
                ["last-handshake"] = "1m30s",
                ["tx"] = "1234567",
                ["rx"] = "7654321",
                ["disabled"] = "false"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await VpnTools.ListWireguardPeers(_routerManager);

        Assert.Contains("wg0", output);
        Assert.Contains("203.0.113.1", output);
        Assert.Contains("10.0.0.2/32", output);
    }

    [Fact]
    public async Task ListWireguardPeers_With_Interface_Filter()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["interface"] = "wg1",
                ["public-key"] = "xyz789key==",
                ["endpoint-address"] = "198.51.100.1",
                ["endpoint-port"] = "51821",
                ["allowed-address"] = "10.0.1.0/24",
                ["last-handshake"] = "5m",
                ["tx"] = "100000",
                ["rx"] = "200000",
                ["disabled"] = "false"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await VpnTools.ListWireguardPeers(_routerManager, @interface: "wg1");

        Assert.Contains("wg1", output);
        Assert.Contains("198.51.100.1", output);
    }

    [Fact]
    public async Task ListWireguardPeers_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await VpnTools.ListWireguardPeers(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListWireguardPeers_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("WireGuard not installed"));

        var output = await VpnTools.ListWireguardPeers(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("WireGuard not installed", output);
    }

    // --- ListIpsecPeers ---

    [Fact]
    public async Task ListIpsecPeers_Returns_Peers()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["address"] = "203.0.113.50",
                ["local-address"] = "192.168.1.1",
                ["profile"] = "default",
                ["disabled"] = "false"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await VpnTools.ListIpsecPeers(_routerManager);

        Assert.Contains("203.0.113.50", output);
        Assert.Contains("IPsec Peers", output);
    }

    [Fact]
    public async Task ListIpsecPeers_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await VpnTools.ListIpsecPeers(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListIpsecPeers_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Connection refused"));

        var output = await VpnTools.ListIpsecPeers(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("Connection refused", output);
    }

    // --- ListActiveVpnSessions ---

    [Fact]
    public async Task ListActiveVpnSessions_Returns_Sessions()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "user1",
                ["service"] = "l2tp",
                ["caller-id"] = "203.0.113.100",
                ["address"] = "10.0.0.10",
                ["uptime"] = "2h30m",
                ["encoding"] = "MPPE128"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await VpnTools.ListActiveVpnSessions(_routerManager);

        Assert.Contains("user1", output);
        Assert.Contains("l2tp", output);
        Assert.Contains("203.0.113.100", output);
        Assert.Contains("Active VPN Sessions", output);
    }

    [Fact]
    public async Task ListActiveVpnSessions_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await VpnTools.ListActiveVpnSessions(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListActiveVpnSessions_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Timeout"));

        var output = await VpnTools.ListActiveVpnSessions(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("Timeout", output);
    }
}
