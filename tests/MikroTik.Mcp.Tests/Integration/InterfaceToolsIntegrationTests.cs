using MikroTik.Mcp.Tools;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class InterfaceToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task ListInterfaces_Returns_At_Least_One_Interface()
    {
        var rm = fixture.CreateRouterManager();
        var output = await InterfaceTools.ListInterfaces(rm);
        Assert.Contains("ether", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetInterface_Returns_Interface_Details()
    {
        var rm = fixture.CreateRouterManager();
        var output = await InterfaceTools.GetInterface(rm, "ether1");
        Assert.Contains("ether1", output);
    }

    [Fact]
    public async Task GetInterface_Nonexistent_Returns_NotFound()
    {
        var rm = fixture.CreateRouterManager();
        var output = await InterfaceTools.GetInterface(rm, "nonexistent999");
        Assert.Contains("not found", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetInterfaceTraffic_Returns_Traffic_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await InterfaceTools.GetInterfaceTraffic(rm, "ether1");
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task SetInterfaceComment_And_Clear()
    {
        var rm = fixture.CreateRouterManager();
        var output = await InterfaceTools.SetInterfaceComment(rm, "ether1", "integration-test-comment");
        Assert.Contains("Comment set", output);

        // Clear comment
        await InterfaceTools.SetInterfaceComment(rm, "ether1", "");
    }
}
