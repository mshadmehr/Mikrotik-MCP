using MikroTik.Mcp.Tools;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class RawCommandToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task ExecuteCommand_Print_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RawCommandTools.ExecuteCommand(rm, "/system/identity/print");
        Assert.DoesNotContain("Error", output);
        Assert.Contains("MikroTik", output);
    }

    [Fact]
    public async Task ExecuteCommand_With_PropList_Filters_Output()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RawCommandTools.ExecuteCommand(
            rm, "/system/resource/print", proplist: "version,uptime");
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task ExecuteCommand_ServicePrint_Returns_Services()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RawCommandTools.ExecuteCommand(rm, "/ip/service/print");
        Assert.DoesNotContain("Error", output);
        Assert.Contains("api", output);
    }

    [Fact]
    public async Task ExecuteCommand_Invalid_Command_Returns_Error()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RawCommandTools.ExecuteCommand(rm, "/nonexistent/command/print");
        Assert.Contains("Error", output);
    }
}
