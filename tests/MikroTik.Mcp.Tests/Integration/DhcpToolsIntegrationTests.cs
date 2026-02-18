using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api.Commands;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class DhcpToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task ListDhcpLeases_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await DhcpTools.ListDhcpLeases(rm);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task ListDhcpServers_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await DhcpTools.ListDhcpServers(rm);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task ListDhcpNetworks_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await DhcpTools.ListDhcpNetworks(rm);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task AddAndRemoveDhcpLease()
    {
        var rm = fixture.CreateRouterManager();

        var addOutput = await DhcpTools.AddDhcpLease(
            rm, address: "10.99.88.100", macAddress: "AA:BB:CC:DD:EE:FF",
            comment: "integration-test-lease");
        Assert.Contains("DHCP lease added", addOutput);

        // Clean up
        var client = fixture.Client;
        var cmd = new ApiCommand("/ip/dhcp-server/lease/print")
            .PropList(".id", "comment");
        var result = await client.ExecuteAsync(cmd);
        var testLease = result.ToList().FirstOrDefault(r =>
            r.TryGetValue("comment", out var c) && c == "integration-test-lease");

        if (testLease is not null && testLease.TryGetValue(".id", out var leaseId))
        {
            var removeOutput = await DhcpTools.RemoveDhcpLease(rm, leaseId);
            Assert.Contains("removed", removeOutput, StringComparison.OrdinalIgnoreCase);
        }
    }
}
