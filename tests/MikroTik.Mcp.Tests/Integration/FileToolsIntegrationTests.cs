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
    public async Task CreateFile_And_GetContents_And_Remove()
    {
        var rm = fixture.CreateRouterManager();

        // Create a test file
        var createOutput = await FileTools.CreateFile(rm, "integration-test.rsc",
            "/ip address add address=10.99.99.1/24 interface=ether1");
        Assert.Contains("created", createOutput, StringComparison.OrdinalIgnoreCase);

        // Small delay for file to be available
        await Task.Delay(500);

        // Read it back
        var getOutput = await FileTools.GetFileContents(rm, "integration-test.rsc");
        Assert.Contains("10.99.99.1", getOutput);

        // Clean up - remove the file
        var removeOutput = await FileTools.RemoveFile(rm, "integration-test.rsc");
        Assert.Contains("removed", removeOutput, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RemoveFile_NonExistent_Returns_NotFound()
    {
        var rm = fixture.CreateRouterManager();
        var output = await FileTools.RemoveFile(rm, "nonexistent-file-12345.txt");
        Assert.Contains("not found", output, StringComparison.OrdinalIgnoreCase);
    }
}
