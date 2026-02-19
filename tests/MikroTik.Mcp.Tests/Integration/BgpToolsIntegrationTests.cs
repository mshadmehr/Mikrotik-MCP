using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api.Commands;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class BgpToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task ListBgpInstances_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await BgpTools.ListBgpInstances(rm);
        Assert.Contains("BGP Instances", output);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task AddAndRemoveBgpInstance()
    {
        var rm = fixture.CreateRouterManager();

        // Add
        var addOutput = await BgpTools.AddBgpInstance(rm,
            name: "integration-test-bgp", asNumber: "65999",
            comment: "integration-test-bgp-instance");
        Assert.Contains("added", addOutput, StringComparison.OrdinalIgnoreCase);

        // Verify in list
        var listOutput = await BgpTools.ListBgpInstances(rm);
        Assert.Contains("integration-test-bgp", listOutput);

        // Find ID
        var findCmd = new ApiCommand("/routing/bgp/instance/print")
            .Where("comment", "integration-test-bgp-instance");
        var found = await fixture.Client.ExecuteAsync(findCmd);
        Assert.True(found.Count > 0, "Could not find test BGP instance");
        var id = found[0][".id"];

        // Remove
        var removeOutput = await BgpTools.RemoveBgpInstance(rm, id);
        Assert.Contains("removed", removeOutput, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListBgpConnections_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await BgpTools.ListBgpConnections(rm);
        Assert.Contains("BGP Connections", output);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task AddAndRemoveBgpConnection()
    {
        var rm = fixture.CreateRouterManager();

        // First ensure we have an instance to reference
        var instOutput = await BgpTools.AddBgpInstance(rm,
            name: "inttest-bgp-conn-inst", asNumber: "65998",
            comment: "integration-test-bgp-conn-inst");

        // Add
        var addOutput = await BgpTools.AddBgpConnection(rm,
            name: "integration-test-conn", remoteAddress: "10.99.99.1",
            instance: "inttest-bgp-conn-inst", localRole: "ebgp",
            comment: "integration-test-bgp-conn");
        Assert.Contains("added", addOutput, StringComparison.OrdinalIgnoreCase);

        // Find ID
        var findCmd = new ApiCommand("/routing/bgp/connection/print")
            .Where("comment", "integration-test-bgp-conn");
        var found = await fixture.Client.ExecuteAsync(findCmd);
        Assert.True(found.Count > 0, "Could not find test BGP connection");
        var id = found[0][".id"];

        // Remove connection
        var removeOutput = await BgpTools.RemoveBgpConnection(rm, id);
        Assert.Contains("removed", removeOutput, StringComparison.OrdinalIgnoreCase);

        // Cleanup: remove the test instance
        var findInstCmd = new ApiCommand("/routing/bgp/instance/print")
            .Where("comment", "integration-test-bgp-conn-inst");
        var foundInst = await fixture.Client.ExecuteAsync(findInstCmd);
        if (foundInst.Count > 0)
            await BgpTools.RemoveBgpInstance(rm, foundInst[0][".id"]);
    }

    [Fact]
    public async Task ListBgpTemplates_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await BgpTools.ListBgpTemplates(rm);
        Assert.Contains("BGP Templates", output);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task AddAndRemoveBgpTemplate()
    {
        var rm = fixture.CreateRouterManager();

        // Add
        var addOutput = await BgpTools.AddBgpTemplate(rm,
            name: "integration-test-tmpl",
            comment: "integration-test-bgp-tmpl");
        Assert.Contains("added", addOutput, StringComparison.OrdinalIgnoreCase);

        // Find ID
        var findCmd = new ApiCommand("/routing/bgp/template/print")
            .Where("comment", "integration-test-bgp-tmpl");
        var found = await fixture.Client.ExecuteAsync(findCmd);
        Assert.True(found.Count > 0, "Could not find test BGP template");
        var id = found[0][".id"];

        // Remove
        var removeOutput = await BgpTools.RemoveBgpTemplate(rm, id);
        Assert.Contains("removed", removeOutput, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListBgpSessions_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await BgpTools.ListBgpSessions(rm);
        Assert.Contains("BGP Sessions", output);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task ListBgpRpki_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await BgpTools.ListBgpRpki(rm);
        Assert.Contains("RPKI", output);
        Assert.DoesNotContain("Error", output);
    }
}
