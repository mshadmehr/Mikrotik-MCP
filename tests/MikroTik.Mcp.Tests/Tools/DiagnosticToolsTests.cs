using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using MikroTik.RouterOs.Api.Protocol;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MikroTik.Mcp.Tests.Tools;

public class DiagnosticToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public DiagnosticToolsTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
        _routerManager.GetClient(Arg.Any<string>()).Returns(_client);
    }

    private static async IAsyncEnumerable<ApiSentence> ToAsyncEnumerable(params ApiSentence[] sentences)
    {
        foreach (var sentence in sentences)
        {
            yield return sentence;
        }
        await Task.CompletedTask;
    }

    private static async IAsyncEnumerable<ApiSentence> EmptyAsyncEnumerable()
    {
        await Task.CompletedTask;
        yield break;
    }

    // --- Ping ---

    [Fact]
    public async Task Ping_Returns_Ping_Results()
    {
        var sentence1 = new ApiSentence("=seq=0", "=host=8.8.8.8", "=time=10ms", "=ttl=64", "=size=64", "=status=");
        var sentence2 = new ApiSentence("=seq=1", "=host=8.8.8.8", "=time=12ms", "=ttl=64", "=size=64", "=status=");

        _client.ExecuteStreamAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ToAsyncEnumerable(sentence1, sentence2));

        var output = await DiagnosticTools.Ping(_routerManager, "8.8.8.8");

        Assert.Contains("8.8.8.8", output);
        Assert.Contains("10ms", output);
        Assert.Contains("12ms", output);
    }

    [Fact]
    public async Task Ping_With_Custom_Count_And_Size()
    {
        var sentence = new ApiSentence("=seq=0", "=host=1.1.1.1", "=time=5ms", "=ttl=128", "=size=128", "=status=");

        _client.ExecuteStreamAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ToAsyncEnumerable(sentence));

        var output = await DiagnosticTools.Ping(_routerManager, "1.1.1.1", count: 1, size: 128);

        Assert.Contains("1.1.1.1", output);
        Assert.Contains("5ms", output);
    }

    [Fact]
    public async Task Ping_No_Response_Returns_No_Response_Message()
    {
        _client.ExecuteStreamAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(EmptyAsyncEnumerable());

        var output = await DiagnosticTools.Ping(_routerManager, "10.99.99.99");

        Assert.Contains("No ping response", output);
        Assert.Contains("10.99.99.99", output);
    }

    [Fact]
    public async Task Ping_On_Exception_Returns_Error()
    {
        _client.ExecuteStreamAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns<IAsyncEnumerable<ApiSentence>>(_ => throw new InvalidOperationException("Host unreachable"));

        var output = await DiagnosticTools.Ping(_routerManager, "192.168.99.1");

        Assert.Contains("Error", output);
        Assert.Contains("Host unreachable", output);
    }

    [Fact]
    public async Task Ping_With_Named_Router_Uses_GetClient()
    {
        var sentence = new ApiSentence("=seq=0", "=host=8.8.8.8", "=time=15ms", "=ttl=64", "=size=64", "=status=");

        _client.ExecuteStreamAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ToAsyncEnumerable(sentence));

        var output = await DiagnosticTools.Ping(_routerManager, "8.8.8.8", router: "office");

        _routerManager.Received(1).GetClient("office");
        Assert.Contains("8.8.8.8", output);
    }

    // --- Traceroute ---

    [Fact]
    public async Task Traceroute_Returns_Hop_Results()
    {
        var hop1 = new ApiSentence("=hop=1", "=address=192.168.1.1", "=time1=1ms", "=time2=1ms", "=time3=1ms", "=status=", "=loss=0");
        var hop2 = new ApiSentence("=hop=2", "=address=10.0.0.1", "=time1=5ms", "=time2=5ms", "=time3=5ms", "=status=", "=loss=0");
        var hop3 = new ApiSentence("=hop=3", "=address=8.8.8.8", "=time1=10ms", "=time2=10ms", "=time3=10ms", "=status=", "=loss=0");

        _client.ExecuteStreamAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ToAsyncEnumerable(hop1, hop2, hop3));

        var output = await DiagnosticTools.Traceroute(_routerManager, "8.8.8.8");

        Assert.Contains("8.8.8.8", output);
        Assert.Contains("192.168.1.1", output);
        Assert.Contains("10.0.0.1", output);
    }

    [Fact]
    public async Task Traceroute_With_Timeout_Parameter()
    {
        var hop = new ApiSentence("=hop=1", "=address=192.168.1.1", "=time1=2ms", "=time2=2ms", "=time3=2ms", "=status=", "=loss=0");

        _client.ExecuteStreamAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ToAsyncEnumerable(hop));

        var output = await DiagnosticTools.Traceroute(_routerManager, "8.8.8.8", timeout: "2s");

        Assert.Contains("192.168.1.1", output);
    }

    [Fact]
    public async Task Traceroute_No_Data_Returns_No_Data_Message()
    {
        _client.ExecuteStreamAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(EmptyAsyncEnumerable());

        var output = await DiagnosticTools.Traceroute(_routerManager, "10.99.99.99");

        Assert.Contains("No traceroute data", output);
        Assert.Contains("10.99.99.99", output);
    }

    [Fact]
    public async Task Traceroute_On_Exception_Returns_Error()
    {
        _client.ExecuteStreamAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns<IAsyncEnumerable<ApiSentence>>(_ => throw new InvalidOperationException("Connection lost"));

        var output = await DiagnosticTools.Traceroute(_routerManager, "8.8.8.8");

        Assert.Contains("Error", output);
        Assert.Contains("Connection lost", output);
    }

    [Fact]
    public async Task Traceroute_With_Named_Router_Uses_GetClient()
    {
        var hop = new ApiSentence("=hop=1", "=address=10.0.0.1", "=time1=3ms", "=time2=3ms", "=time3=3ms", "=status=", "=loss=0");

        _client.ExecuteStreamAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ToAsyncEnumerable(hop));

        var output = await DiagnosticTools.Traceroute(_routerManager, "8.8.8.8", router: "remote");

        _routerManager.Received(1).GetClient("remote");
        Assert.Contains("10.0.0.1", output);
    }
}
