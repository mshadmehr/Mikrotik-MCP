using MikroTik.Mcp.Tools;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class WirelessToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task ListWifiInterfaces_Returns_Data_Or_Empty()
    {
        var rm = fixture.CreateRouterManager();
        var output = await WirelessTools.ListWifiInterfaces(rm);
        // CHR won't have WiFi, so this may return empty or an error from the router
        // The tool should handle it gracefully (fall back from wifi to wireless)
        Assert.NotNull(output);
    }

    [Fact]
    public async Task ListWifiClients_Returns_Data_Or_Empty()
    {
        var rm = fixture.CreateRouterManager();
        var output = await WirelessTools.ListWifiClients(rm);
        Assert.NotNull(output);
    }
}
