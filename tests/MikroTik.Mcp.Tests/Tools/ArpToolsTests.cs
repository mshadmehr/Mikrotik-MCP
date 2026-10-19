using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MikroTik.Mcp.Tests.Tools;

public class ArpToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public ArpToolsTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
        _routerManager.GetClient(Arg.Any<string>()).Returns(_client);
    }

    // --- ListArp ---

    [Fact]
    public async Task ListArp_Returns_Arp_Entries()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["address"] = "192.168.1.100",
                ["mac-address"] = "AA:BB:CC:DD:EE:FF",
                ["interface"] = "ether1",
                ["dynamic"] = "true",
                ["complete"] = "true",
                ["comment"] = ""
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await ArpTools.ListArp(_routerManager);

        Assert.Contains("192.168.1.100", output);
        Assert.Contains("AA:BB:CC:DD:EE:FF", output);
        Assert.Contains("ether1", output);
    }

    [Fact]
    public async Task ListArp_With_Interface_Filter()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["address"] = "10.0.0.5",
                ["mac-address"] = "11:22:33:44:55:66",
                ["interface"] = "bridge1",
                ["dynamic"] = "false",
                ["complete"] = "true",
                ["comment"] = "static entry"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await ArpTools.ListArp(_routerManager, @interface: "bridge1");

        Assert.Contains("10.0.0.5", output);
        Assert.Contains("bridge1", output);
    }

    [Fact]
    public async Task ListArp_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await ArpTools.ListArp(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListArp_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Connection refused"));

        var output = await ArpTools.ListArp(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("Connection refused", output);
    }

    // --- AddArpEntry ---

    [Fact]
    public async Task AddArpEntry_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1"));

        var output = await ArpTools.AddArpEntry(_routerManager, "192.168.1.50", "AA:BB:CC:DD:EE:FF", "ether1");

        Assert.Contains("192.168.1.50", output);
        Assert.Contains("AA:BB:CC:DD:EE:FF", output);
        Assert.Contains("ether1", output);
        Assert.Contains("Success", output);
    }

    [Fact]
    public async Task AddArpEntry_With_Comment()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*2"));

        var output = await ArpTools.AddArpEntry(_routerManager, "10.0.0.10", "11:22:33:44:55:66", "bridge1",
            comment: "printer");

        Assert.Contains("10.0.0.10", output);
        Assert.Contains("Success", output);
    }

    [Fact]
    public async Task AddArpEntry_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Invalid MAC address"));

        var output = await ArpTools.AddArpEntry(_routerManager, "192.168.1.50", "AA:BB:CC:DD:EE:FF", "ether1");

        Assert.Contains("Error", output);
        Assert.Contains("Invalid MAC address", output);
    }

    [Theory]
    [InlineData("192.168.1.50", "INVALID", "macAddress")]
    [InlineData("999.1.1.1", "AA:BB:CC:DD:EE:FF", "address")]
    public async Task AddArpEntry_Rejects_Invalid_Input_Without_Calling_The_Router(string ip, string mac, string what)
    {
        var output = await ArpTools.AddArpEntry(_routerManager, ip, mac, "ether1");

        Assert.StartsWith("Error:", output);
        Assert.Contains(what, output);
        await _client.DidNotReceiveWithAnyArgs().ExecuteAsync(default!, default);
    }

    // --- RemoveArpEntry ---

    [Fact]
    public async Task RemoveArpEntry_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await ArpTools.RemoveArpEntry(_routerManager, "*1");

        Assert.Contains("*1", output);
        Assert.Contains("removed", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RemoveArpEntry_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("No such item"));

        var output = await ArpTools.RemoveArpEntry(_routerManager, "*99");

        Assert.Contains("Error", output);
        Assert.Contains("No such item", output);
    }
}
