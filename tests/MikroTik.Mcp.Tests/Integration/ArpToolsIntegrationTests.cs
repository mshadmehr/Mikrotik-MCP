using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api.Commands;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class ArpToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task ListArp_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await ArpTools.ListArp(rm);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task AddAndRemoveArpEntry()
    {
        var rm = fixture.CreateRouterManager();

        var addOutput = await ArpTools.AddArpEntry(
            rm, address: "10.99.66.1", macAddress: "AA:BB:CC:DD:EE:01",
            @interface: "ether1", comment: "integration-test-arp");
        Assert.Contains("ARP entry added", addOutput);

        // Clean up
        var client = fixture.Client;
        var cmd = new ApiCommand("/ip/arp/print")
            .PropList(".id", "comment");
        var result = await client.ExecuteAsync(cmd);
        var testEntry = result.ToList().FirstOrDefault(r =>
            r.TryGetValue("comment", out var c) && c == "integration-test-arp");

        if (testEntry is not null && testEntry.TryGetValue(".id", out var entryId))
        {
            var removeOutput = await ArpTools.RemoveArpEntry(rm, entryId);
            Assert.Contains("removed", removeOutput, StringComparison.OrdinalIgnoreCase);
        }
    }
}
