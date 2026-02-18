using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api.Commands;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class DnsToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task GetDnsSettings_Returns_Settings()
    {
        var rm = fixture.CreateRouterManager();
        var output = await DnsTools.GetDnsSettings(rm);
        Assert.DoesNotContain("Error", output);
        Assert.Contains("DNS Settings", output);
    }

    [Fact]
    public async Task ListDnsStatic_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await DnsTools.ListDnsStatic(rm);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task AddAndRemoveDnsStatic()
    {
        var rm = fixture.CreateRouterManager();

        var addOutput = await DnsTools.AddDnsStatic(
            rm, name: "test.integration.local", address: "10.99.77.1",
            comment: "integration-test-dns");
        Assert.Contains("Static DNS entry added", addOutput);

        // Clean up
        var client = fixture.Client;
        var cmd = new ApiCommand("/ip/dns/static/print")
            .PropList(".id", "comment");
        var result = await client.ExecuteAsync(cmd);
        var testEntry = result.ToList().FirstOrDefault(r =>
            r.TryGetValue("comment", out var c) && c == "integration-test-dns");

        if (testEntry is not null && testEntry.TryGetValue(".id", out var entryId))
        {
            var removeOutput = await DnsTools.RemoveDnsStatic(rm, entryId);
            Assert.Contains("removed", removeOutput, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task FlushDnsCache_Succeeds()
    {
        var rm = fixture.CreateRouterManager();
        var output = await DnsTools.FlushDnsCache(rm);
        Assert.Contains("flushed", output, StringComparison.OrdinalIgnoreCase);
    }
}
