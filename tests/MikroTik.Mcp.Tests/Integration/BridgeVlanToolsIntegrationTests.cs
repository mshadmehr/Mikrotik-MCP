using MikroTik.Mcp.Tools;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class BridgeVlanToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task ListBridges_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await BridgeVlanTools.ListBridges(rm);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task ListBridgePorts_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await BridgeVlanTools.ListBridgePorts(rm);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task ListVlans_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await BridgeVlanTools.ListVlans(rm);
        Assert.DoesNotContain("Error", output);
    }
}
