using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using MikroTik.RouterOs.Api.Protocol;
using NSubstitute;

namespace MikroTik.Mcp.Tests.Tools;

/// <summary>
/// Regression tests for E2E findings F-006, F-007, F-009 and F-018, using the reply shapes
/// RouterOS 7.20 really returns (verified against a live CHR).
/// </summary>
public class ToolBehaviourRegressionTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public ToolBehaviourRegressionTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
        _routerManager.GetClient(Arg.Any<string>()).Returns(_client);
    }

    private static async IAsyncEnumerable<ApiSentence> Stream(params ApiSentence[] sentences)
    {
        foreach (var s in sentences)
        {
            yield return s;
        }

        await Task.CompletedTask;
    }

    private List<string> LastExecutedWords()
    {
        var call = _client.ReceivedCalls().Last(c => c.GetMethodInfo().Name == nameof(IRouterOsApiClient.ExecuteAsync));
        return ((ApiCommand)call.GetArguments()[0]!).ToSentence().ToList();
    }

    // --- F-009 traceroute -------------------------------------------------------------------------

    [Fact]
    public async Task Traceroute_Shows_Hop_Numbers_And_Round_Trip_Times_From_The_Last_Round()
    {
        _client.ExecuteStreamAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(Stream(
            new ApiSentence("!re", "=address=172.20.0.1", "=loss=100", "=sent=1", "=last=", "=avg=", "=.section=0"),
            new ApiSentence("!re", "=address=172.20.0.1", "=loss=0", "=sent=2", "=last=0.4", "=avg=0.4", "=best=0.3", "=worst=0.5", "=std-dev=0.1", "=.section=1"),
            new ApiSentence("!re", "=address=1.1.1.1", "=loss=0", "=sent=2", "=last=9.6", "=avg=9.8", "=best=9.6", "=worst=10", "=std-dev=0.2", "=.section=1")));

        var output = await DiagnosticTools.Traceroute(_routerManager, "1.1.1.1", count: 2);

        Assert.Contains("Traceroute: 1.1.1.1 (2 total)", output); // only the last round (section 1)
        var lines = output.Split('\n');
        Assert.Matches(@"\|\s*1\s*\|\s*172\.20\.0\.1\s*\|\s*0\s*\|\s*2\s*\|\s*0\.4\s*\|\s*0\.4\s*\|\s*0\.3\s*\|\s*0\.5", lines.First(l => l.Contains("172.20.0.1")));
        Assert.Matches(@"\|\s*2\s*\|\s*1\.1\.1\.1\s*\|", lines.First(l => l.Contains("1.1.1.1") && l.Contains("9.6")));
    }

    // --- ping summary and target validation ------------------------------------------------------

    [Fact]
    public async Task Ping_Appends_The_Router_Summary()
    {
        _client.ExecuteStreamAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(Stream(
            new ApiSentence("!re", "=seq=0", "=host=127.0.0.1", "=time=44us", "=ttl=64", "=size=56", "=sent=1", "=received=1", "=packet-loss=0", "=min-rtt=44us", "=avg-rtt=44us", "=max-rtt=44us"),
            new ApiSentence("!re", "=seq=1", "=host=127.0.0.1", "=time=50us", "=ttl=64", "=size=56", "=sent=2", "=received=2", "=packet-loss=0", "=min-rtt=44us", "=avg-rtt=47us", "=max-rtt=50us")));

        var output = await DiagnosticTools.Ping(_routerManager, "127.0.0.1", count: 2);

        Assert.Contains("Summary: sent=2 received=2 packet-loss=0%", output);
        Assert.Contains("rtt min/avg/max=44us/47us/50us", output);
    }

    [Theory]
    [InlineData("")]
    [InlineData("bad host!")]
    public async Task Ping_And_Traceroute_Reject_Invalid_Targets(string target)
    {
        Assert.StartsWith("Error:", await DiagnosticTools.Ping(_routerManager, target));
        Assert.StartsWith("Error:", await DiagnosticTools.Traceroute(_routerManager, target));
        _routerManager.DidNotReceiveWithAnyArgs().GetDefaultClient();
    }

    // --- F-018 get_log topics ---------------------------------------------------------------------

    private static ApiCommandResult LogRows() => ApiCommandResult.SuccessWithRows(
    [
        new() { ["time"] = "12:00:01", ["topics"] = "system,info", ["message"] = "identity changed" },
        new() { ["time"] = "12:00:02", ["topics"] = "system,info,account", ["message"] = "user admin logged in" },
        new() { ["time"] = "12:00:03", ["topics"] = "firewall,info", ["message"] = "forward drop" },
        new() { ["time"] = "12:00:04", ["topics"] = "ipsec,error", ["message"] = "no identity for peer" },
    ]);

    [Theory]
    [InlineData("system", new[] { "identity changed", "user admin logged in" })]
    [InlineData("account", new[] { "user admin logged in" })]
    [InlineData("info,system", new[] { "identity changed", "user admin logged in" })]
    [InlineData("ipsec,error", new[] { "no identity for peer" })]
    [InlineData("SYSTEM", new[] { "identity changed", "user admin logged in" })]
    public async Task GetLog_Filters_By_Topic_On_The_Client(string topics, string[] expectedMessages)
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(LogRows());

        var output = await LogTools.GetLog(_routerManager, topics: topics);

        foreach (var message in expectedMessages)
        {
            Assert.Contains(message, output);
        }

        Assert.Contains($"{expectedMessages.Length} total", output);
        // No unsupported "~" query operator is sent to the router.
        Assert.DoesNotContain(LastExecutedWords(), w => w.Contains('~', StringComparison.Ordinal));
    }

    [Fact]
    public async Task GetLog_Unknown_Topic_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(LogRows());

        var output = await LogTools.GetLog(_routerManager, topics: "dhcp");

        Assert.Contains("(none)", output);
    }

    // --- F-007 OSPF auth key ----------------------------------------------------------------------

    [Fact]
    public async Task OspfInterfaceTemplate_Sends_Auth_Key_As_auth_key()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(ApiCommandResult.Success("*2"));

        await OspfTools.AddOspfInterfaceTemplate(
            _routerManager, area: "backbone", interfaces: "ether2", auth: "md5", authId: 1, authenticationKey: "secret123");

        var words = LastExecutedWords();
        Assert.Contains("=auth-key=secret123", words);
        Assert.DoesNotContain(words, w => w.StartsWith("=authentication-key", StringComparison.Ordinal));

        await OspfTools.SetOspfInterfaceTemplate(_routerManager, "*2", authenticationKey: "other");
        Assert.Contains("=auth-key=other", LastExecutedWords());
    }

    // --- F-006 queue burst ------------------------------------------------------------------------

    [Fact]
    public async Task AddSimpleQueue_Sends_Burst_Threshold_And_Time()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(ApiCommandResult.Success("*3"));

        await QueueTools.AddSimpleQueue(
            _routerManager, "q1", "198.51.100.0/24", maxLimit: "1M/2M", burstLimit: "2M/4M",
            burstThreshold: "1M/2M", burstTime: "10s/10s");

        var words = LastExecutedWords();
        Assert.Contains("=burst-limit=2M/4M", words);
        Assert.Contains("=burst-threshold=1M/2M", words);
        Assert.Contains("=burst-time=10s/10s", words);
    }
}
