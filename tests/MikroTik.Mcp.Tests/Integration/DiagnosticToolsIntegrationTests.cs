using MikroTik.Mcp.Tools;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class DiagnosticToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task Ping_Localhost_Returns_Results()
    {
        var rm = fixture.CreateRouterManager();
        var output = await DiagnosticTools.Ping(rm, "127.0.0.1", count: 2);
        Assert.DoesNotContain("Error", output);
        // Should contain ping result data
        Assert.Contains("Ping results", output);
    }

    [Fact]
    public async Task Traceroute_Localhost_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await DiagnosticTools.Traceroute(rm, "127.0.0.1", count: 1);
        Assert.DoesNotContain("Error", output);
    }
}
