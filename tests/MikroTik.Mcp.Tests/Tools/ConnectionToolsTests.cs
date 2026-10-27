using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MikroTik.Mcp.Tests.Tools;

public class ConnectionToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();

    [Fact]
    public async Task Connect_Returns_Success_Message()
    {
        _routerManager.ConnectAsync(
            Arg.Any<string>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>(),
            Arg.Any<bool>(), Arg.Any<bool>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns("myrouter");

        var output = await ConnectionTools.Connect(
            _routerManager, "192.168.1.1", "admin", "secret");

        Assert.Contains("Connected", output);
        Assert.Contains("192.168.1.1", output);
    }

    [Fact]
    public async Task Connect_Uses_Port_8728_When_SSL_Disabled()
    {
        _routerManager.ConnectAsync(
            Arg.Any<string>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>(),
            Arg.Any<bool>(), Arg.Any<bool>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns("router");

        await ConnectionTools.Connect(
            _routerManager, "10.0.0.1", "admin", "pass", useSsl: false);

        await _routerManager.Received(1).ConnectAsync(
            "10.0.0.1", 8728, "admin", "pass", false, true, null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Connect_Uses_Port_8729_When_SSL_Enabled()
    {
        _routerManager.ConnectAsync(
            Arg.Any<string>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>(),
            Arg.Any<bool>(), Arg.Any<bool>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns("router");

        await ConnectionTools.Connect(
            _routerManager, "10.0.0.1", "admin", "pass");

        await _routerManager.Received(1).ConnectAsync(
            "10.0.0.1", 8729, "admin", "pass", true, true, null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Connect_Passes_ValidateCertificate_False_To_The_Manager()
    {
        _routerManager.ConnectAsync(
            Arg.Any<string>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>(),
            Arg.Any<bool>(), Arg.Any<bool>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns("router");

        await ConnectionTools.Connect(
            _routerManager, "10.0.0.1", "admin", "pass", validateCertificate: false, name: "selfsigned");

        await _routerManager.Received(1).ConnectAsync(
            "10.0.0.1", 8729, "admin", "pass", true, false, "selfsigned", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Connect_Uses_Custom_Port()
    {
        _routerManager.ConnectAsync(
            Arg.Any<string>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>(),
            Arg.Any<bool>(), Arg.Any<bool>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns("router");

        await ConnectionTools.Connect(
            _routerManager, "10.0.0.1", "admin", "pass", port: 9999);

        await _routerManager.Received(1).ConnectAsync(
            "10.0.0.1", 9999, "admin", "pass", true, true, null, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("", "admin", 8728, "host")]
    [InlineData("not a host!", "admin", 8728, "host")]
    [InlineData("10.0.0.1", "", 8728, "username")]
    [InlineData("10.0.0.1", "admin", 0, "port")]
    [InlineData("10.0.0.1", "admin", 70000, "port")]
    public async Task Connect_Rejects_Invalid_Input_Without_Connecting(string host, string user, int port, string what)
    {
        var output = await ConnectionTools.Connect(_routerManager, host, user, "pw", port: port);

        Assert.StartsWith("Error:", output);
        Assert.Contains(what, output);
        await _routerManager.DidNotReceiveWithAnyArgs().ConnectAsync(
            default!, default, default!, default!, default, default, default, default);
    }

    [Fact]
    public async Task Connect_Passes_The_Cancellation_Token_To_The_Manager()
    {
        using var cts = new CancellationTokenSource();
        _routerManager.ConnectAsync(
            Arg.Any<string>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>(),
            Arg.Any<bool>(), Arg.Any<bool>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns("router");

        await ConnectionTools.Connect(_routerManager, "10.0.0.1", "admin", "pw", ct: cts.Token);

        await _routerManager.Received(1).ConnectAsync(
            "10.0.0.1", 8729, "admin", "pw", true, true, null, cts.Token);
    }

    [Fact]
    public async Task Connect_On_Failure_Returns_Error()
    {
        _routerManager.ConnectAsync(
            Arg.Any<string>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>(),
            Arg.Any<bool>(), Arg.Any<bool>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Timeout"));

        var output = await ConnectionTools.Connect(
            _routerManager, "10.0.0.1", "admin", "pass");

        Assert.Contains("Error", output);
        Assert.Contains("Timeout", output);
    }

    [Fact]
    public async Task Disconnect_Returns_Confirmation()
    {
        var output = await ConnectionTools.Disconnect(_routerManager, "myrouter");

        Assert.Contains("Disconnected", output);
        await _routerManager.Received(1).DisconnectAsync("myrouter", Arg.Any<CancellationToken>());
    }

    [Fact]
    public void ListConnections_No_Connections_Returns_Message()
    {
        _routerManager.ListConnections().Returns(new List<RouterConnectionInfo>());

        var output = ConnectionTools.ListConnections(_routerManager);

        Assert.Contains("No active", output);
    }

    [Fact]
    public void ListConnections_Shows_Active_Connections()
    {
        _routerManager.ListConnections().Returns(new List<RouterConnectionInfo>
        {
            new("office", "office", "192.168.1.1", 8729, true, true, "Connected"),
            new("home", "home", "10.0.0.1", 8728, false, true, "Connected"),
        });

        var output = ConnectionTools.ListConnections(_routerManager);

        Assert.Contains("office", output);
        Assert.Contains("192.168.1.1", output);
        Assert.Contains("home", output);
        Assert.Contains("10.0.0.1", output);
    }

    [Fact]
    public void ListConnections_Flags_Tls_Without_Certificate_Validation()
    {
        _routerManager.ListConnections().Returns(new List<RouterConnectionInfo>
        {
            new("verified", "verified", "192.168.1.1", 8729, true, true, "Connected"),
            new("selfsigned", "selfsigned", "192.168.1.2", 8729, true, false, "Connected"),
            new("plain", "plain", "192.168.1.3", 8728, false, false, "Connected"),
        });

        var lines = ConnectionTools.ListConnections(_routerManager).Split('\n');

        Assert.Contains(lines, l => l.Contains("verified | 192.168.1.1 | 8729 | yes | Connected", StringComparison.Ordinal));
        Assert.Contains(lines, l => l.Contains("selfsigned | 192.168.1.2 | 8729 | yes (certificate not verified) | Connected", StringComparison.Ordinal));
        Assert.Contains(lines, l => l.Contains("plain | 192.168.1.3 | 8728 | no | Connected", StringComparison.Ordinal));
    }

    [Fact]
    public void DescribeConnectFailure_Does_Not_Repeat_The_Target()
    {
        var text = ConnectionTools.DescribeConnectFailure(
            new InvalidOperationException("Failed to connect to 10.0.0.1:8728: refused"), "10.0.0.1", 8728);

        Assert.Equal("Failed to connect to 10.0.0.1:8728: refused", text);
    }

    [Fact]
    public void DescribeConnectFailure_Adds_The_Target_When_Missing()
    {
        var text = ConnectionTools.DescribeConnectFailure(
            new InvalidOperationException("invalid user name or password (6)"), "10.0.0.1", 8728);

        Assert.Equal("Failed to connect to 10.0.0.1:8728: invalid user name or password (6)", text);
    }

    [Fact]
    public void DescribeConnectFailure_Explains_Missing_Certificate_For_Tls_Handshake_Failures()
    {
        var text = ConnectionTools.DescribeConnectFailure(
            new InvalidOperationException("Authentication failed because the remote party sent a TLS alert: 'HandshakeFailure'."),
            "10.0.0.1", 8729);

        Assert.Contains("api-ssl needs a certificate", text);
        Assert.Contains("validateCertificate=false", text);
        Assert.Contains("useSsl=false", text);
    }
}
