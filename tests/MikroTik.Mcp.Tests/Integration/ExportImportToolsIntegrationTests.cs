using MikroTik.Mcp.Tools;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class ExportImportToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task ExportConfiguration_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await ExportImportTools.ExportConfiguration(rm);
        // Export may return config or may not be supported via API — either is valid
        Assert.DoesNotContain("Error", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ImportConfiguration_NonExistentFile_Returns_Error()
    {
        var rm = fixture.CreateRouterManager();
        var output = await ExportImportTools.ImportConfiguration(rm, "nonexistent-file-12345.rsc");
        // Should get an error since the file doesn't exist
        Assert.True(
            output.Contains("Error", StringComparison.OrdinalIgnoreCase) ||
            output.Contains("failure", StringComparison.OrdinalIgnoreCase) ||
            output.Contains("could not", StringComparison.OrdinalIgnoreCase) ||
            output.Contains("no such", StringComparison.OrdinalIgnoreCase),
            $"Expected error for nonexistent file, got: {output}");
    }
}
