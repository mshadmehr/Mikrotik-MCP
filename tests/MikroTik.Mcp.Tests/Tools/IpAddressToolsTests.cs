using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;

namespace MikroTik.Mcp.Tests.Tools;

public class IpAddressToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public IpAddressToolsTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
    }

    [Fact]
    public async Task ListIpAddresses_Returns_Address_Table()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["address"] = "192.168.1.1/24",
                ["network"] = "192.168.1.0",
                ["interface"] = "ether1"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await IpAddressTools.ListIpAddresses(_routerManager);

        Assert.Contains("192.168.1.1/24", output);
        Assert.Contains("ether1", output);
    }

    [Fact]
    public async Task AddIpAddress_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1"));

        var output = await IpAddressTools.AddIpAddress(
            _routerManager, "10.0.0.1/24", "ether2");

        Assert.Contains("10.0.0.1/24", output);
        Assert.Contains("ether2", output);
    }

    [Fact]
    public async Task RemoveIpAddress_By_Id_Removes_Directly()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await IpAddressTools.RemoveIpAddress(_routerManager, "*3");

        Assert.Contains("removed", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*3", output);
    }

    [Fact]
    public async Task RemoveIpAddress_By_Address_Looks_Up_Id_First()
    {
        // First call: lookup returns the ID
        var lookupResult = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string> { [".id"] = "*7" }
        ]);
        // Second call: remove succeeds
        var removeResult = ApiCommandResult.Success();

        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(lookupResult, removeResult);

        var output = await IpAddressTools.RemoveIpAddress(_routerManager, "192.168.1.1/24");

        Assert.Contains("removed", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*7", output);
    }

    [Fact]
    public async Task RemoveIpAddress_Not_Found_Returns_Message()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success()); // empty result

        var output = await IpAddressTools.RemoveIpAddress(_routerManager, "10.99.99.99/32");

        Assert.Contains("not found", output, StringComparison.OrdinalIgnoreCase);
    }
}
