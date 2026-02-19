using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api.Commands;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class FirewallRawToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task ListFirewallRawRules_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await FirewallRawTools.ListFirewallRawRules(rm);
        Assert.Contains("Raw Rules", output);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task AddAndRemoveRawRule()
    {
        var rm = fixture.CreateRouterManager();

        // Add a test raw rule
        var addOutput = await FirewallRawTools.AddFirewallRawRule(
            rm, chain: "prerouting", action: "accept",
            comment: "integration-test-raw", disabled: true);
        Assert.Contains("added", addOutput, StringComparison.OrdinalIgnoreCase);

        // Verify it appears in list
        var listOutput = await FirewallRawTools.ListFirewallRawRules(rm);
        Assert.Contains("integration-test-raw", listOutput);

        // Find rule ID and clean up
        var client = fixture.Client;
        var cmd = new ApiCommand("/ip/firewall/raw/print")
            .PropList(".id", "comment");
        var result = await client.ExecuteAsync(cmd);
        var testRule = result.ToList().FirstOrDefault(r =>
            r.TryGetValue("comment", out var c) && c == "integration-test-raw");

        if (testRule is not null && testRule.TryGetValue(".id", out var ruleId))
        {
            var removeOutput = await FirewallRawTools.RemoveFirewallRawRule(rm, ruleId);
            Assert.Contains("removed", removeOutput, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task EnableAndDisableRawRule()
    {
        var rm = fixture.CreateRouterManager();

        // Add a disabled test rule
        var addOutput = await FirewallRawTools.AddFirewallRawRule(
            rm, chain: "prerouting", action: "accept",
            comment: "integration-test-raw-toggle", disabled: true);
        Assert.Contains("added", addOutput, StringComparison.OrdinalIgnoreCase);

        // Find the rule ID
        var client = fixture.Client;
        var cmd = new ApiCommand("/ip/firewall/raw/print")
            .PropList(".id", "comment");
        var result = await client.ExecuteAsync(cmd);
        var testRule = result.ToList().FirstOrDefault(r =>
            r.TryGetValue("comment", out var c) && c == "integration-test-raw-toggle");

        Assert.NotNull(testRule);
        var ruleId = testRule[".id"];

        // Enable then disable
        var enableOutput = await FirewallRawTools.EnableFirewallRawRule(rm, ruleId);
        Assert.Contains("enabled", enableOutput, StringComparison.OrdinalIgnoreCase);

        var disableOutput = await FirewallRawTools.DisableFirewallRawRule(rm, ruleId);
        Assert.Contains("disabled", disableOutput, StringComparison.OrdinalIgnoreCase);

        // Clean up
        await FirewallRawTools.RemoveFirewallRawRule(rm, ruleId);
    }
}
