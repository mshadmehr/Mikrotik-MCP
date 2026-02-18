using MikroTik.Mcp.Tools;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class VpnToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task ListWireguardPeers_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await VpnTools.ListWireguardPeers(rm);
        // May have no peers, but should not error
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task ListIpsecPeers_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await VpnTools.ListIpsecPeers(rm);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task ListActiveVpnSessions_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await VpnTools.ListActiveVpnSessions(rm);
        Assert.DoesNotContain("Error", output);
    }
}
