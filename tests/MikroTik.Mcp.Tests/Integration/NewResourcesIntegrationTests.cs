using MikroTik.Mcp.Resources;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class NewResourcesIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task GetFirewallRaw_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetFirewallRaw(rm, "test");
        Assert.Contains("Raw Rules", output);
    }

    [Fact]
    public async Task GetFirewallMangle_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetFirewallMangle(rm, "test");
        Assert.Contains("Mangle Rules", output);
    }

    [Fact]
    public async Task GetFirewallAddressList_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetFirewallAddressList(rm, "test");
        Assert.Contains("Address List", output);
    }

    [Fact]
    public async Task GetRoutingTables_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetRoutingTables(rm, "test");
        Assert.Contains("Routing Tables", output);
        Assert.Contains("main", output);
    }

    [Fact]
    public async Task GetRoutingRules_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetRoutingRules(rm, "test");
        Assert.Contains("Routing Rules", output);
    }

    [Fact]
    public async Task GetFiles_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetFiles(rm, "test");
        Assert.Contains("Files", output);
    }
}
