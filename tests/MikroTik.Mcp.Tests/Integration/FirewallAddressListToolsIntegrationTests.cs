using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api.Commands;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class FirewallAddressListToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task ListFirewallAddressList_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await FirewallAddressListTools.ListFirewallAddressList(rm);
        Assert.Contains("Address List", output);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task AddAndRemoveAddressListEntry()
    {
        var rm = fixture.CreateRouterManager();

        // Add a test entry
        var addOutput = await FirewallAddressListTools.AddFirewallAddressListEntry(
            rm, list: "integration-test-list", address: "10.99.99.1",
            comment: "integration-test-entry");
        Assert.Contains("added", addOutput, StringComparison.OrdinalIgnoreCase);

        // Verify it appears
        var listOutput = await FirewallAddressListTools.ListFirewallAddressList(rm, list: "integration-test-list");
        Assert.Contains("10.99.99.1", listOutput);

        // Find entry ID and clean up
        var client = fixture.Client;
        var cmd = new ApiCommand("/ip/firewall/address-list/print")
            .PropList(".id", "list", "comment");
        var result = await client.ExecuteAsync(cmd);
        var testEntry = result.ToList().FirstOrDefault(r =>
            r.TryGetValue("comment", out var c) && c == "integration-test-entry");

        if (testEntry is not null && testEntry.TryGetValue(".id", out var entryId))
        {
            var removeOutput = await FirewallAddressListTools.RemoveFirewallAddressListEntry(rm, entryId);
            Assert.Contains("removed", removeOutput, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task AddAddressListEntry_WithTimeout()
    {
        var rm = fixture.CreateRouterManager();

        // Add entry with timeout
        var addOutput = await FirewallAddressListTools.AddFirewallAddressListEntry(
            rm, list: "integration-test-timeout-list", address: "10.99.99.2",
            timeout: "1h", comment: "integration-test-timeout");
        Assert.Contains("added", addOutput, StringComparison.OrdinalIgnoreCase);

        // Clean up
        var client = fixture.Client;
        var cmd = new ApiCommand("/ip/firewall/address-list/print")
            .PropList(".id", "comment");
        var result = await client.ExecuteAsync(cmd);
        var testEntry = result.ToList().FirstOrDefault(r =>
            r.TryGetValue("comment", out var c) && c == "integration-test-timeout");

        if (testEntry is not null && testEntry.TryGetValue(".id", out var entryId))
        {
            await FirewallAddressListTools.RemoveFirewallAddressListEntry(rm, entryId);
        }
    }
}
