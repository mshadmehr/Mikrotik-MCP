using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api.Commands;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class FirewallToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task ListFirewallFilterRules_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await FirewallTools.ListFirewallFilterRules(rm);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task AddAndRemoveFirewallFilterRule()
    {
        var rm = fixture.CreateRouterManager();

        // Add a test rule
        var addOutput = await FirewallTools.AddFirewallFilterRule(
            rm, chain: "input", action: "accept",
            protocol: "tcp", dstPort: "9999",
            comment: "integration-test-rule", disabled: true);
        Assert.Contains("added", addOutput, StringComparison.OrdinalIgnoreCase);

        // List rules and find ours
        var listOutput = await FirewallTools.ListFirewallFilterRules(rm);
        Assert.Contains("integration-test-rule", listOutput);

        // Get the ID using raw command
        var client = fixture.Client;
        var cmd = new ApiCommand("/ip/firewall/filter/print")
            .PropList(".id", "comment");
        var result = await client.ExecuteAsync(cmd);
        var testRule = result.ToList().FirstOrDefault(r =>
            r.TryGetValue("comment", out var c) && c == "integration-test-rule");

        if (testRule is not null && testRule.TryGetValue(".id", out var ruleId))
        {
            var removeOutput = await FirewallTools.RemoveFirewallFilterRule(rm, ruleId);
            Assert.Contains("removed", removeOutput, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task AddAndRemoveNatRule()
    {
        var rm = fixture.CreateRouterManager();

        var addOutput = await FirewallTools.AddFirewallNatRule(
            rm, chain: "srcnat", action: "masquerade",
            comment: "integration-test-nat");
        Assert.Contains("NAT rule added", addOutput);

        // Clean up
        var client = fixture.Client;
        var cmd = new ApiCommand("/ip/firewall/nat/print")
            .PropList(".id", "comment");
        var result = await client.ExecuteAsync(cmd);
        var testRule = result.ToList().FirstOrDefault(r =>
            r.TryGetValue("comment", out var c) && c == "integration-test-nat");

        if (testRule is not null && testRule.TryGetValue(".id", out var ruleId))
        {
            await FirewallTools.RemoveFirewallNatRule(rm, ruleId);
        }
    }

    [Fact]
    public async Task ListFirewallConnections_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await FirewallTools.ListFirewallConnections(rm);
        // Our API connection should appear
        Assert.DoesNotContain("Error", output);
    }
}
