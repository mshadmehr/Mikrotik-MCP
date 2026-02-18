using MikroTik.Mcp.Tools;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class FileToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task ListFiles_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await FileTools.ListFiles(rm);
        Assert.Contains("Files", output);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task GetFileContents_NonExistent_Returns_NotFound()
    {
        var rm = fixture.CreateRouterManager();
        var output = await FileTools.GetFileContents(rm, "nonexistent-file-12345.txt");
        Assert.Contains("not found", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RemoveFile_NonExistent_Returns_NotFound()
    {
        var rm = fixture.CreateRouterManager();
        var output = await FileTools.RemoveFile(rm, "nonexistent-file-12345.txt");
        Assert.Contains("not found", output, StringComparison.OrdinalIgnoreCase);
    }
}
