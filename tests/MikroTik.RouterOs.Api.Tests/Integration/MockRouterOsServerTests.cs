using AwesomeAssertions;
using MikroTik.RouterOs.Api.Commands;
using MikroTik.RouterOs.Api.Connection;
using MikroTik.RouterOs.Api.Exceptions;
using MikroTik.RouterOs.Api.Protocol;

namespace MikroTik.RouterOs.Api.Tests.Integration;

/// <summary>
/// Integration tests that spin up a mock TCP server speaking the RouterOS API
/// wire protocol and connect a real RouterOsApiClient to it.
/// </summary>
public class MockRouterOsServerTests : IAsyncDisposable
{
    private readonly MockRouterOsServer server = new();

    private ConnectionOptions CreateOptions() => new()
    {
        Host = "127.0.0.1",
        Port = server.Port,
        Username = "admin",
        Password = "",
        UseSsl = false,
        ConnectionTimeout = TimeSpan.FromSeconds(5),
        CommandTimeout = TimeSpan.FromSeconds(5)
    };

    public async ValueTask DisposeAsync()
    {
        await server.DisposeAsync().ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task Connect_And_Authenticate_Succeeds()
    {
        // Arrange: default login handler responds with !done
        server.Start();

        await using var client = new RouterOsApiClient();

        // Act
        await client.ConnectAsync(CreateOptions());

        // Assert
        client.State.Should().Be(ConnectionState.Connected);
    }

    [Fact]
    public async Task Execute_Print_Command_Returns_Results()
    {
        // Arrange
        server.OnCommand("/system/identity/print",
            new ApiSentence("!re", "=name=TestRouter"),
            new ApiSentence("!done"));

        server.Start();

        await using var client = new RouterOsApiClient();
        await client.ConnectAsync(CreateOptions());

        // Act
        var command = new ApiCommand("/system/identity/print");
        var result = await client.ExecuteAsync(command);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Count.Should().Be(1);
        result[0].Should().ContainKey("name");
        result[0]["name"].Should().Be("TestRouter");
    }

    [Fact]
    public async Task Execute_Print_Command_Returns_Multiple_Rows()
    {
        // Arrange
        server.OnCommand("/interface/print",
            new ApiSentence("!re", "=name=ether1", "=type=ether"),
            new ApiSentence("!re", "=name=ether2", "=type=ether"),
            new ApiSentence("!re", "=name=wlan1", "=type=wlan"),
            new ApiSentence("!done"));

        server.Start();

        await using var client = new RouterOsApiClient();
        await client.ConnectAsync(CreateOptions());

        // Act
        var command = new ApiCommand("/interface/print");
        var result = await client.ExecuteAsync(command);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Count.Should().Be(3);
        result[0]["name"].Should().Be("ether1");
        result[1]["name"].Should().Be("ether2");
        result[2]["name"].Should().Be("wlan1");
        result[2]["type"].Should().Be("wlan");
    }

    [Fact]
    public async Task Execute_Command_With_Trap_Throws_ApiException()
    {
        // Arrange
        server.OnCommand("/interface/set",
            new ApiSentence("!trap", "=message=no such item"),
            new ApiSentence("!done"));

        server.Start();

        await using var client = new RouterOsApiClient();
        await client.ConnectAsync(CreateOptions());

        // Act & Assert
        var command = new ApiCommand("/interface/set")
            .Attribute("name", "ether99")
            .Attribute("disabled", "yes");

        var act = () => client.ExecuteAsync(command);
        var exception = await act.Should().ThrowAsync<RouterOsApiException>();
        exception.And.Message.Should().Contain("no such item");
    }

    [Fact]
    public async Task Execute_Command_With_Trap_And_Category_Throws_ApiException_With_Category()
    {
        // Arrange
        server.OnCommand("/ip/address/add",
            new ApiSentence("!trap", "=category=2", "=message=already have such address"),
            new ApiSentence("!done"));

        server.Start();

        await using var client = new RouterOsApiClient();
        await client.ConnectAsync(CreateOptions());

        // Act & Assert
        var command = new ApiCommand("/ip/address/add")
            .Attribute("address", "192.168.1.1/24")
            .Attribute("interface", "ether1");

        var act = () => client.ExecuteAsync(command);
        var exception = await act.Should().ThrowAsync<RouterOsApiException>();
        exception.And.Message.Should().Contain("already have such address");
        exception.And.Category.Should().Be(2);
    }

    [Fact]
    public async Task Disconnect_Changes_State()
    {
        // Arrange
        server.Start();

        await using var client = new RouterOsApiClient();
        await client.ConnectAsync(CreateOptions());
        client.State.Should().Be(ConnectionState.Connected);

        // Act
        await client.DisconnectAsync();

        // Assert
        client.State.Should().Be(ConnectionState.Disconnected);
    }

    [Fact]
    public async Task Execute_Add_Command_Returns_ReturnValue()
    {
        // Arrange: RouterOS add commands return the new item ID in !done =ret=*XX
        server.OnCommand("/ip/address/add",
            new ApiSentence("!done", "=ret=*1A"));

        server.Start();

        await using var client = new RouterOsApiClient();
        await client.ConnectAsync(CreateOptions());

        // Act
        var command = new ApiCommand("/ip/address/add")
            .Attribute("address", "10.0.0.1/24")
            .Attribute("interface", "ether1");

        var result = await client.ExecuteAsync(command);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Count.Should().Be(0);
        result.ReturnValue.Should().Be("*1A");
    }

    [Fact]
    public async Task Execute_Done_Only_Returns_Empty_Success()
    {
        // Arrange: Some commands just return !done with no data
        server.OnCommand("/system/reboot",
            new ApiSentence("!done"));

        server.Start();

        await using var client = new RouterOsApiClient();
        await client.ConnectAsync(CreateOptions());

        // Act
        var command = new ApiCommand("/system/reboot");
        var result = await client.ExecuteAsync(command);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Count.Should().Be(0);
        result.ReturnValue.Should().BeNull();
    }

    [Fact]
    public async Task Execute_Unknown_Command_Gets_Trap_From_Server()
    {
        // Arrange: no handler registered for this command, so server sends default !trap
        server.Start();

        await using var client = new RouterOsApiClient();
        await client.ConnectAsync(CreateOptions());

        // Act & Assert
        var command = new ApiCommand("/nonexistent/command");
        var act = () => client.ExecuteAsync(command);
        await act.Should().ThrowAsync<RouterOsApiException>();
    }

    [Fact]
    public async Task Connect_With_Custom_Login_Handler_Validates_Credentials()
    {
        // Arrange: login handler that checks credentials
        server.OnCommand("/login", sentence =>
        {
            var attrs = sentence.GetAttributes();
            var username = attrs.GetValueOrDefault("name", "");
            var password = attrs.GetValueOrDefault("password", "");

            if (username == "admin" && password == "")
            {
                return [new ApiSentence("!done")];
            }

            return
            [
                new ApiSentence("!trap", "=message=cannot log in"),
                new ApiSentence("!done")
            ];
        });

        server.Start();

        await using var client = new RouterOsApiClient();

        // Act: connect with the correct credentials (admin / empty password)
        await client.ConnectAsync(CreateOptions());

        // Assert
        client.State.Should().Be(ConnectionState.Connected);
    }

    [Fact]
    public async Task Connect_With_Wrong_Credentials_Throws()
    {
        // Arrange: login handler that rejects all credentials
        server.OnCommand("/login", _ =>
        [
            new ApiSentence("!trap", "=message=cannot log in"),
            new ApiSentence("!done")
        ]);

        server.Start();

        await using var client = new RouterOsApiClient();

        // Act & Assert
        var act = () => client.ConnectAsync(CreateOptions());
        await act.Should().ThrowAsync<RouterOsApiException>();
    }

    [Fact]
    public async Task Execute_Command_With_Attributes_Sends_Correct_Wire_Data()
    {
        // Arrange: handler that inspects the received sentence
        string? receivedCommand = null;
        Dictionary<string, string>? receivedAttrs = null;

        server.OnCommand("/ip/firewall/filter/add", sentence =>
        {
            receivedCommand = sentence.FirstWord;
            receivedAttrs = sentence.GetAttributes();
            return [new ApiSentence("!done", "=ret=*5")];
        });

        server.Start();

        await using var client = new RouterOsApiClient();
        await client.ConnectAsync(CreateOptions());

        // Act
        var command = new ApiCommand("/ip/firewall/filter/add")
            .Attribute("chain", "forward")
            .Attribute("action", "accept")
            .Attribute("protocol", "tcp")
            .Attribute("dst-port", "80");

        var result = await client.ExecuteAsync(command);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.ReturnValue.Should().Be("*5");
        receivedCommand.Should().Be("/ip/firewall/filter/add");
        receivedAttrs.Should().NotBeNull();
        receivedAttrs!["chain"].Should().Be("forward");
        receivedAttrs["action"].Should().Be("accept");
        receivedAttrs["protocol"].Should().Be("tcp");
        receivedAttrs["dst-port"].Should().Be("80");
    }

    [Fact]
    public async Task Execute_Multiple_Commands_Sequentially()
    {
        // Arrange
        server.OnCommand("/system/identity/print",
            new ApiSentence("!re", "=name=TestRouter"),
            new ApiSentence("!done"));

        server.OnCommand("/system/resource/print",
            new ApiSentence("!re", "=uptime=1d2h3m4s", "=cpu-load=5"),
            new ApiSentence("!done"));

        server.Start();

        await using var client = new RouterOsApiClient();
        await client.ConnectAsync(CreateOptions());

        // Act
        var result1 = await client.ExecuteAsync(new ApiCommand("/system/identity/print"));
        var result2 = await client.ExecuteAsync(new ApiCommand("/system/resource/print"));

        // Assert
        result1.Count.Should().Be(1);
        result1[0]["name"].Should().Be("TestRouter");

        result2.Count.Should().Be(1);
        result2[0]["uptime"].Should().Be("1d2h3m4s");
        result2[0]["cpu-load"].Should().Be("5");
    }
}
