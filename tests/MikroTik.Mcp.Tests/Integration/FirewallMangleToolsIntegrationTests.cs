using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api.Commands;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class FirewallMangleToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task ListFirewallMangleRules_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await FirewallMangleTools.ListFirewallMangleRules(rm);
        Assert.Contains("Mangle Rules", output);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task AddAndRemoveMangleRule()
    {
        var rm = fixture.CreateRouterManager();

        // Add a test mangle rule
        var addOutput = await FirewallMangleTools.AddFirewallMangleRule(
            rm, chain: "prerouting", action: "accept",
            comment: "integration-test-mangle", disabled: true);
        Assert.Contains("added", addOutput, StringComparison.OrdinalIgnoreCase);

        // Verify it appears in list
        var listOutput = await FirewallMangleTools.ListFirewallMangleRules(rm);
        Assert.Contains("integration-test-mangle", listOutput);

        // Find rule ID and clean up
        var client = fixture.Client;
        var cmd = new ApiCommand("/ip/firewall/mangle/print")
            .PropList(".id", "comment");
        var result = await client.ExecuteAsync(cmd);
        var testRule = result.ToList().FirstOrDefault(r =>
            r.TryGetValue("comment", out var c) && c == "integration-test-mangle");

        if (testRule is not null && testRule.TryGetValue(".id", out var ruleId))
        {
            var removeOutput = await FirewallMangleTools.RemoveFirewallMangleRule(rm, ruleId);
            Assert.Contains("removed", removeOutput, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task EnableAndDisableMangleRule()
    {
        var rm = fixture.CreateRouterManager();

        // Add a disabled test rule
        var addOutput = await FirewallMangleTools.AddFirewallMangleRule(
            rm, chain: "prerouting", action: "accept",
            comment: "integration-test-mangle-toggle", disabled: true);
        Assert.Contains("added", addOutput, StringComparison.OrdinalIgnoreCase);

        // Find the rule ID
        var client = fixture.Client;
        var cmd = new ApiCommand("/ip/firewall/mangle/print")
            .PropList(".id", "comment");
        var result = await client.ExecuteAsync(cmd);
        var testRule = result.ToList().FirstOrDefault(r =>
            r.TryGetValue("comment", out var c) && c == "integration-test-mangle-toggle");

        Assert.NotNull(testRule);
        var ruleId = testRule[".id"];

        // Enable then disable
        var enableOutput = await FirewallMangleTools.EnableFirewallMangleRule(rm, ruleId);
        Assert.Contains("enabled", enableOutput, StringComparison.OrdinalIgnoreCase);

        var disableOutput = await FirewallMangleTools.DisableFirewallMangleRule(rm, ruleId);
        Assert.Contains("disabled", disableOutput, StringComparison.OrdinalIgnoreCase);

        // Clean up
        await FirewallMangleTools.RemoveFirewallMangleRule(rm, ruleId);
    }
}
