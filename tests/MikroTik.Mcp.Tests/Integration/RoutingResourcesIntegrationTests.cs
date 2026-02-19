using MikroTik.Mcp.Resources;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class RoutingResourcesIntegrationTests(RouterOsFixture fixture)
{
    // --- BGP Resources ---

    [Fact]
    public async Task GetBgpInstances_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetBgpInstances(rm, "test");
        Assert.Contains("BGP Instances", output);
    }

    [Fact]
    public async Task GetBgpConnections_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetBgpConnections(rm, "test");
        Assert.Contains("BGP Connections", output);
    }

    [Fact]
    public async Task GetBgpSessions_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetBgpSessions(rm, "test");
        Assert.Contains("BGP Sessions", output);
    }

    [Fact]
    public async Task GetBgpTemplates_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetBgpTemplates(rm, "test");
        Assert.Contains("BGP Templates", output);
    }

    // --- OSPF Resources ---

    [Fact]
    public async Task GetOspfInstances_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetOspfInstances(rm, "test");
        Assert.Contains("OSPF Instances", output);
    }

    [Fact]
    public async Task GetOspfAreas_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetOspfAreas(rm, "test");
        Assert.Contains("OSPF Areas", output);
    }

    [Fact]
    public async Task GetOspfInterfaces_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetOspfInterfaces(rm, "test");
        Assert.Contains("OSPF Interfaces", output);
    }

    [Fact]
    public async Task GetOspfNeighbors_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetOspfNeighbors(rm, "test");
        Assert.Contains("OSPF Neighbors", output);
    }

    [Fact]
    public async Task GetOspfLsa_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetOspfLsa(rm, "test");
        Assert.Contains("OSPF LSA", output);
    }
}
