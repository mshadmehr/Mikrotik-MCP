using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api.Commands;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class OspfToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task ListOspfInstances_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await OspfTools.ListOspfInstances(rm);
        Assert.Contains("OSPF Instances", output);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task AddAndRemoveOspfInstance()
    {
        var rm = fixture.CreateRouterManager();

        // Add
        var addOutput = await OspfTools.AddOspfInstance(rm,
            name: "inttest-ospf", version: 2,
            comment: "integration-test-ospf-instance");
        Assert.Contains("added", addOutput, StringComparison.OrdinalIgnoreCase);

        // Verify in list
        var listOutput = await OspfTools.ListOspfInstances(rm);
        Assert.Contains("inttest-ospf", listOutput);

        // Find ID
        var findCmd = new ApiCommand("/routing/ospf/instance/print")
            .Where("comment", "integration-test-ospf-instance");
        var found = await fixture.Client.ExecuteAsync(findCmd);
        Assert.True(found.Count > 0, "Could not find test OSPF instance");
        var id = found[0][".id"];

        // Remove
        var removeOutput = await OspfTools.RemoveOspfInstance(rm, id);
        Assert.Contains("removed", removeOutput, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AddAndRemoveOspfArea()
    {
        var rm = fixture.CreateRouterManager();

        // First create an instance
        await OspfTools.AddOspfInstance(rm,
            name: "inttest-ospf-area", comment: "integration-test-ospf-area-inst");

        // Add area
        var addOutput = await OspfTools.AddOspfArea(rm,
            name: "inttest-backbone", areaId: "0.0.0.99",
            instance: "inttest-ospf-area",
            comment: "integration-test-ospf-area");
        Assert.Contains("added", addOutput, StringComparison.OrdinalIgnoreCase);

        // Verify in list
        var listOutput = await OspfTools.ListOspfAreas(rm);
        Assert.Contains("inttest-backbone", listOutput);

        // Cleanup: remove area
        var findAreaCmd = new ApiCommand("/routing/ospf/area/print")
            .Where("comment", "integration-test-ospf-area");
        var foundArea = await fixture.Client.ExecuteAsync(findAreaCmd);
        if (foundArea.Count > 0)
            await OspfTools.RemoveOspfArea(rm, foundArea[0][".id"]);

        // Cleanup: remove instance
        var findInstCmd = new ApiCommand("/routing/ospf/instance/print")
            .Where("comment", "integration-test-ospf-area-inst");
        var foundInst = await fixture.Client.ExecuteAsync(findInstCmd);
        if (foundInst.Count > 0)
            await OspfTools.RemoveOspfInstance(rm, foundInst[0][".id"]);
    }

    [Fact]
    public async Task ListOspfAreas_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await OspfTools.ListOspfAreas(rm);
        Assert.Contains("OSPF Areas", output);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task ListOspfInterfaceTemplates_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await OspfTools.ListOspfInterfaceTemplates(rm);
        Assert.Contains("OSPF Interface Templates", output);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task ListOspfInterfaces_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await OspfTools.ListOspfInterfaces(rm);
        Assert.Contains("OSPF Interfaces", output);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task ListOspfNeighbors_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await OspfTools.ListOspfNeighbors(rm);
        Assert.Contains("OSPF Neighbors", output);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task ListOspfLsa_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await OspfTools.ListOspfLsa(rm);
        Assert.Contains("OSPF LSA", output);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task ListOspfStaticNeighbors_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await OspfTools.ListOspfStaticNeighbors(rm);
        Assert.Contains("OSPF Static Neighbors", output);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task ListOspfAreaRanges_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await OspfTools.ListOspfAreaRanges(rm);
        Assert.Contains("OSPF Area Ranges", output);
        Assert.DoesNotContain("Error", output);
    }
}
