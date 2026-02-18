using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MikroTik.Mcp.Tests.Tools;

public class QueueToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public QueueToolsTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
        _routerManager.GetClient(Arg.Any<string>()).Returns(_client);
    }

    // --- ListSimpleQueues ---

    [Fact]
    public async Task ListSimpleQueues_Returns_Queues()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "queue1",
                ["target"] = "192.168.1.0/24",
                ["max-limit"] = "10M/10M",
                ["burst-limit"] = "15M/15M",
                ["bytes"] = "123456/654321",
                ["packets"] = "1000/2000",
                ["disabled"] = "false",
                ["comment"] = "LAN queue"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await QueueTools.ListSimpleQueues(_routerManager);

        Assert.Contains("queue1", output);
        Assert.Contains("192.168.1.0/24", output);
        Assert.Contains("10M/10M", output);
        Assert.Contains("Simple Queues", output);
    }

    [Fact]
    public async Task ListSimpleQueues_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await QueueTools.ListSimpleQueues(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListSimpleQueues_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Connection refused"));

        var output = await QueueTools.ListSimpleQueues(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("Connection refused", output);
    }

    // --- AddSimpleQueue ---

    [Fact]
    public async Task AddSimpleQueue_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1"));

        var output = await QueueTools.AddSimpleQueue(_routerManager, "test-queue", "192.168.1.0/24");

        Assert.Contains("test-queue", output);
        Assert.Contains("192.168.1.0/24", output);
        Assert.Contains("Success", output);
    }

    [Fact]
    public async Task AddSimpleQueue_With_Optional_Params()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*2"));

        var output = await QueueTools.AddSimpleQueue(_routerManager, "bandwidth-limit", "10.0.0.0/24",
            maxLimit: "5M/5M", burstLimit: "8M/8M", comment: "Office subnet");

        Assert.Contains("bandwidth-limit", output);
        Assert.Contains("Success", output);
    }

    [Fact]
    public async Task AddSimpleQueue_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Duplicate name"));

        var output = await QueueTools.AddSimpleQueue(_routerManager, "test-queue", "192.168.1.0/24");

        Assert.Contains("Error", output);
        Assert.Contains("Duplicate name", output);
    }

    // --- RemoveSimpleQueue ---

    [Fact]
    public async Task RemoveSimpleQueue_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await QueueTools.RemoveSimpleQueue(_routerManager, "*1");

        Assert.Contains("*1", output);
        Assert.Contains("removed", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RemoveSimpleQueue_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("No such item"));

        var output = await QueueTools.RemoveSimpleQueue(_routerManager, "*99");

        Assert.Contains("Error", output);
        Assert.Contains("No such item", output);
    }
}
