using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api.Commands;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class RoutingTableToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task ListRoutingTables_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RoutingTableTools.ListRoutingTables(rm);
        Assert.Contains("Routing Tables", output);
        Assert.DoesNotContain("Error", output);
        // "main" table should always exist
        Assert.Contains("main", output);
    }

    [Fact]
    public async Task AddAndRemoveRoutingTable()
    {
        var rm = fixture.CreateRouterManager();

        // Add a test routing table
        var addOutput = await RoutingTableTools.AddRoutingTable(
            rm, name: "integration-test-table", fib: true, comment: "integration-test-rt");
        Assert.Contains("added", addOutput, StringComparison.OrdinalIgnoreCase);

        // Verify it appears
        var listOutput = await RoutingTableTools.ListRoutingTables(rm);
        Assert.Contains("integration-test-table", listOutput);

        // Find table ID and clean up
        var client = fixture.Client;
        var cmd = new ApiCommand("/routing/table/print")
            .PropList(".id", "name");
        var result = await client.ExecuteAsync(cmd);
        var testTable = result.ToList().FirstOrDefault(r =>
            r.TryGetValue("name", out var n) && n == "integration-test-table");

        if (testTable is not null && testTable.TryGetValue(".id", out var tableId))
        {
            var removeOutput = await RoutingTableTools.RemoveRoutingTable(rm, tableId);
            Assert.Contains("removed", removeOutput, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task ListRoutingRules_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RoutingTableTools.ListRoutingRules(rm);
        Assert.Contains("Routing Rules", output);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task AddAndRemoveRoutingRule()
    {
        var rm = fixture.CreateRouterManager();

        // Add a test routing rule
        var addOutput = await RoutingTableTools.AddRoutingRule(
            rm, action: "lookup", table: "main",
            srcAddress: "10.99.0.0/24", comment: "integration-test-rule");
        Assert.Contains("added", addOutput, StringComparison.OrdinalIgnoreCase);

        // Verify it appears
        var listOutput = await RoutingTableTools.ListRoutingRules(rm);
        Assert.Contains("10.99.0.0", listOutput);

        // Find rule ID and clean up
        var client = fixture.Client;
        var cmd = new ApiCommand("/routing/rule/print")
            .PropList(".id", "comment");
        var result = await client.ExecuteAsync(cmd);
        var testRule = result.ToList().FirstOrDefault(r =>
            r.TryGetValue("comment", out var c) && c == "integration-test-rule");

        if (testRule is not null && testRule.TryGetValue(".id", out var ruleId))
        {
            var removeOutput = await RoutingTableTools.RemoveRoutingRule(rm, ruleId);
            Assert.Contains("removed", removeOutput, StringComparison.OrdinalIgnoreCase);
        }
    }
}
