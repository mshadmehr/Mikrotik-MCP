using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MikroTik.Mcp.Tests.Tools;

public class DhcpToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public DhcpToolsTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
        _routerManager.GetClient(Arg.Any<string>()).Returns(_client);
    }

    // --- ListDhcpLeases ---

    [Fact]
    public async Task ListDhcpLeases_Returns_Leases()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["address"] = "192.168.1.100",
                ["mac-address"] = "AA:BB:CC:DD:EE:FF",
                ["host-name"] = "desktop-pc",
                ["server"] = "dhcp1",
                ["status"] = "bound",
                ["expires-after"] = "12:00:00",
                ["comment"] = ""
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await DhcpTools.ListDhcpLeases(_routerManager);

        Assert.Contains("192.168.1.100", output);
        Assert.Contains("AA:BB:CC:DD:EE:FF", output);
        Assert.Contains("desktop-pc", output);
    }

    [Fact]
    public async Task ListDhcpLeases_With_Server_Filter()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["address"] = "10.0.0.50",
                ["mac-address"] = "11:22:33:44:55:66",
                ["host-name"] = "laptop",
                ["server"] = "dhcp2",
                ["status"] = "bound",
                ["expires-after"] = "6:00:00",
                ["comment"] = ""
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await DhcpTools.ListDhcpLeases(_routerManager, server: "dhcp2");

        Assert.Contains("10.0.0.50", output);
        Assert.Contains("dhcp2", output);
    }

    [Fact]
    public async Task ListDhcpLeases_With_Status_Filter()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["address"] = "192.168.1.101",
                ["mac-address"] = "AA:BB:CC:DD:EE:00",
                ["host-name"] = "phone",
                ["server"] = "dhcp1",
                ["status"] = "waiting",
                ["expires-after"] = "",
                ["comment"] = ""
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await DhcpTools.ListDhcpLeases(_routerManager, status: "waiting");

        Assert.Contains("waiting", output);
    }

    [Fact]
    public async Task ListDhcpLeases_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await DhcpTools.ListDhcpLeases(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListDhcpLeases_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Connection refused"));

        var output = await DhcpTools.ListDhcpLeases(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("Connection refused", output);
    }

    // --- AddDhcpLease ---

    [Fact]
    public async Task AddDhcpLease_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1"));

        var output = await DhcpTools.AddDhcpLease(_routerManager, "192.168.1.200", "AA:BB:CC:DD:EE:FF");

        Assert.Contains("192.168.1.200", output);
        Assert.Contains("AA:BB:CC:DD:EE:FF", output);
        Assert.Contains("Success", output);
    }

    [Fact]
    public async Task AddDhcpLease_With_Optional_Params()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*2"));

        var output = await DhcpTools.AddDhcpLease(_routerManager, "192.168.1.201", "11:22:33:44:55:66",
            server: "dhcp1", comment: "printer");

        Assert.Contains("192.168.1.201", output);
        Assert.Contains("Success", output);
    }

    [Fact]
    public async Task AddDhcpLease_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Duplicate entry"));

        var output = await DhcpTools.AddDhcpLease(_routerManager, "192.168.1.200", "AA:BB:CC:DD:EE:FF");

        Assert.Contains("Error", output);
        Assert.Contains("Duplicate entry", output);
    }

    // --- RemoveDhcpLease ---

    [Fact]
    public async Task RemoveDhcpLease_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await DhcpTools.RemoveDhcpLease(_routerManager, "*1");

        Assert.Contains("*1", output);
        Assert.Contains("removed", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RemoveDhcpLease_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("No such item"));

        var output = await DhcpTools.RemoveDhcpLease(_routerManager, "*99");

        Assert.Contains("Error", output);
        Assert.Contains("No such item", output);
    }

    // --- ListDhcpServers ---

    [Fact]
    public async Task ListDhcpServers_Returns_Servers()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "dhcp1",
                ["interface"] = "bridge1",
                ["address-pool"] = "pool1",
                ["lease-time"] = "1d",
                ["disabled"] = "false"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await DhcpTools.ListDhcpServers(_routerManager);

        Assert.Contains("dhcp1", output);
        Assert.Contains("bridge1", output);
        Assert.Contains("pool1", output);
    }

    [Fact]
    public async Task ListDhcpServers_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Timeout"));

        var output = await DhcpTools.ListDhcpServers(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("Timeout", output);
    }

    // --- ListDhcpNetworks ---

    [Fact]
    public async Task ListDhcpNetworks_Returns_Networks()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["address"] = "192.168.1.0/24",
                ["gateway"] = "192.168.1.1",
                ["dns-server"] = "8.8.8.8",
                ["domain"] = "local",
                ["comment"] = ""
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await DhcpTools.ListDhcpNetworks(_routerManager);

        Assert.Contains("192.168.1.0/24", output);
        Assert.Contains("192.168.1.1", output);
        Assert.Contains("8.8.8.8", output);
    }

    [Fact]
    public async Task ListDhcpNetworks_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Connection lost"));

        var output = await DhcpTools.ListDhcpNetworks(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("Connection lost", output);
    }
}
