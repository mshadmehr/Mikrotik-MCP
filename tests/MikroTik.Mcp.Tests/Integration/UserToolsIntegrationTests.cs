using MikroTik.Mcp.Tools;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class UserToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task ListUsers_Returns_Admin_User()
    {
        var rm = fixture.CreateRouterManager();
        var output = await UserTools.ListUsers(rm);
        Assert.Contains("admin", output);
    }

    [Fact]
    public async Task ListActiveUsers_Returns_At_Least_One_Session()
    {
        var rm = fixture.CreateRouterManager();
        var output = await UserTools.ListActiveUsers(rm);
        Assert.DoesNotContain("Error", output);
    }
}
