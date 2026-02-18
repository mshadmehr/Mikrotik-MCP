using MikroTik.Mcp.Tools;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class LogToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task GetLog_Returns_Log_Entries()
    {
        var rm = fixture.CreateRouterManager();
        var output = await LogTools.GetLog(rm);
        Assert.Contains("System Log", output);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task GetLog_With_Limit_Returns_Limited_Entries()
    {
        var rm = fixture.CreateRouterManager();
        var output = await LogTools.GetLog(rm, limit: 5);
        Assert.DoesNotContain("Error", output);
    }
}
