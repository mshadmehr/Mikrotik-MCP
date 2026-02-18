using MikroTik.Mcp.Tools;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class QueueToolsIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task ListSimpleQueues_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await QueueTools.ListSimpleQueues(rm);
        Assert.DoesNotContain("Error", output);
    }

    [Fact]
    public async Task AddAndRemoveSimpleQueue()
    {
        var rm = fixture.CreateRouterManager();

        var addOutput = await QueueTools.AddSimpleQueue(
            rm, name: "integration-test-queue", target: "10.99.55.0/24",
            maxLimit: "10M/10M", comment: "integration-test");
        Assert.Contains("added", addOutput, StringComparison.OrdinalIgnoreCase);

        // Clean up
        var client = fixture.Client;
        var cmd = new MikroTik.RouterOs.Api.Commands.ApiCommand("/queue/simple/print")
            .PropList(".id", "name");
        var result = await client.ExecuteAsync(cmd);
        var testQueue = result.ToList().FirstOrDefault(r =>
            r.TryGetValue("name", out var n) && n == "integration-test-queue");

        if (testQueue is not null && testQueue.TryGetValue(".id", out var queueId))
        {
            var removeOutput = await QueueTools.RemoveSimpleQueue(rm, queueId);
            Assert.Contains("removed", removeOutput, StringComparison.OrdinalIgnoreCase);
        }
    }
}
