using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api.Commands;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class RoutingToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task ListRoutes_Returns_At_Least_One_Route()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RoutingTools.ListRoutes(rm);
        Assert.DoesNotContain("Error", output);
        Assert.Contains("Routes", output);
    }

    [Fact]
    public async Task AddAndRemoveStaticRoute()
    {
        var rm = fixture.CreateRouterManager();

        var addOutput = await RoutingTools.AddRoute(
            rm, dstAddress: "10.77.77.0/24", gateway: "10.99.99.1",
            comment: "integration-test-route");
        Assert.Contains("Route added", addOutput);

        // Clean up
        var client = fixture.Client;
        var cmd = new ApiCommand("/ip/route/print")
            .PropList(".id", "comment");
        var result = await client.ExecuteAsync(cmd);
        var testRoute = result.ToList().FirstOrDefault(r =>
            r.TryGetValue("comment", out var c) && c == "integration-test-route");

        if (testRoute is not null && testRoute.TryGetValue(".id", out var routeId))
        {
            var removeOutput = await RoutingTools.RemoveRoute(rm, routeId);
            Assert.Contains("removed", removeOutput, StringComparison.OrdinalIgnoreCase);
        }
    }
}
