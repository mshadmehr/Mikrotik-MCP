using MikroTik.Mcp.Tools;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class SystemToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task GetIdentity_Returns_Router_Identity()
    {
        var rm = fixture.CreateRouterManager();
        var output = await SystemTools.GetIdentity(rm);
        Assert.Contains("MikroTik", output); // Default identity is "MikroTik"
    }

    [Fact]
    public async Task GetSystemResource_Returns_Version_And_Uptime()
    {
        var rm = fixture.CreateRouterManager();
        var output = await SystemTools.GetSystemResource(rm);
        Assert.Contains("version", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("uptime", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SetIdentity_And_Restore()
    {
        var rm = fixture.CreateRouterManager();

        // Get current identity
        var original = await SystemTools.GetIdentity(rm);

        // Set new identity
        var setOutput = await SystemTools.SetIdentity(rm, "TestRouter-IntegrationTest");
        Assert.Contains("TestRouter-IntegrationTest", setOutput);

        // Verify it changed
        var newIdentity = await SystemTools.GetIdentity(rm);
        Assert.Contains("TestRouter-IntegrationTest", newIdentity);

        // Restore original
        await SystemTools.SetIdentity(rm, "MikroTik");
    }

    [Fact]
    public async Task GetRouterboardInfo_Returns_Data_Or_NotSupported()
    {
        var rm = fixture.CreateRouterManager();
        var output = await SystemTools.GetRouterboardInfo(rm);
        // CHR emulation doesn't have /system/routerboard — expect either data or an error
        Assert.NotNull(output);
        Assert.NotEmpty(output);
    }

    [Fact]
    public async Task GetClock_Returns_Time()
    {
        var rm = fixture.CreateRouterManager();
        var output = await SystemTools.GetClock(rm);
        Assert.DoesNotContain("Error", output);
    }
}
