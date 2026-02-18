using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api.Commands;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class IpAddressToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task ListIpAddresses_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await IpAddressTools.ListIpAddresses(rm);
        // Default CHR has at least one IP from DHCP
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task AddAndRemoveIpAddress()
    {
        var rm = fixture.CreateRouterManager();
        var client = fixture.Client;

        // Clean up any leftover from previous runs
        await CleanupTestIpAddress(client);

        // Add a test IP
        var addOutput = await IpAddressTools.AddIpAddress(rm, "10.99.99.1/24", "ether1");
        Assert.Contains("10.99.99.1/24", addOutput);

        // List and verify it exists
        var listOutput = await IpAddressTools.ListIpAddresses(rm);
        Assert.Contains("10.99.99.1/24", listOutput);

        // Remove it
        var removeOutput = await IpAddressTools.RemoveIpAddress(rm, "10.99.99.1/24");
        Assert.Contains("removed", removeOutput, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task CleanupTestIpAddress(MikroTik.RouterOs.Api.IRouterOsApiClient client)
    {
        var cmd = new ApiCommand("/ip/address/print")
            .PropList(".id", "address");
        var result = await client.ExecuteAsync(cmd);
        foreach (var row in result.ToList())
        {
            if (row.TryGetValue("address", out var addr) && addr.StartsWith("10.99.99.", StringComparison.Ordinal) &&
                row.TryGetValue(".id", out var id))
            {
                await client.ExecuteAsync(new ApiCommand("/ip/address/remove").Attribute(".id", id));
            }
        }
    }
}
