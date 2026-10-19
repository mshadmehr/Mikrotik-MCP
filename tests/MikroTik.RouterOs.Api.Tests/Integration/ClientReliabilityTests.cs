using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using AwesomeAssertions;
using MikroTik.RouterOs.Api.Commands;
using MikroTik.RouterOs.Api.Connection;
using MikroTik.RouterOs.Api.Exceptions;
using MikroTik.RouterOs.Api.Protocol;

namespace MikroTik.RouterOs.Api.Tests.Integration;

/// <summary>
/// Regression tests for the defects found by the end-to-end run against a real router
/// (F-001, F-002, F-005, F-008, F-010, F-011, F-020): tagged multiplexing, error recovery, timeouts and the pool.
/// </summary>
public class ClientReliabilityTests : IAsyncDisposable
{
    private readonly MockRouterOsServer server = new();

    private ConnectionOptions Options(
        string user = "admin", string password = "", TimeSpan? commandTimeout = null, int? port = null) => new()
    {
        Host = "127.0.0.1",
        Port = port ?? server.Port,
        Username = user,
        Password = password,
        UseSsl = false,
        ConnectionTimeout = TimeSpan.FromSeconds(3),
        CommandTimeout = commandTimeout ?? TimeSpan.FromSeconds(10),
    };

    public async ValueTask DisposeAsync()
    {
        await server.DisposeAsync().ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }

    private static async IAsyncEnumerable<ApiSentence> Rows(
        int count, TimeSpan delay, [EnumeratorCancellation] CancellationToken ct)
    {
        for (var i = 0; i < count; i++)
        {
            await Task.Delay(delay, ct).ConfigureAwait(false);
            yield return new ApiSentence("!re", $"=seq={i}");
        }
    }

    private static async IAsyncEnumerable<ApiSentence> Forever([EnumeratorCancellation] CancellationToken ct)
    {
        while (true)
        {
            await Task.Delay(50, ct).ConfigureAwait(false);
            yield return new ApiSentence("!re", "=tick=1");
        }
    }

    private void RequireLogin(string user, string password)
    {
        server.OnCommand("/login", sentence =>
        {
            var attrs = sentence.GetAttributes();
            return attrs.GetValueOrDefault("name") == user && attrs.GetValueOrDefault("password") == password
                ? [new ApiSentence("!done")]
                : [new ApiSentence("!trap", "=message=invalid user name or password (6)"), new ApiSentence("!done")];
        });
    }

    // --- F-020: a running stream must not break concurrent commands --------------------------------

    [Fact]
    public async Task Concurrent_Command_During_Stream_Gets_Its_Own_Reply()
    {
        server.OnStream("/ping", (_, ct) => Rows(5, TimeSpan.FromMilliseconds(100), ct));
        server.OnCommand("/system/identity/print", new ApiSentence("!re", "=name=R1"), new ApiSentence("!done"));
        server.Start();
        await using var client = new RouterOsApiClient();
        await client.ConnectAsync(Options());

        var streamTask = Task.Run(async () =>
        {
            var seen = new List<string>();
            await foreach (var s in client.ExecuteStreamAsync(new ApiCommand("/ping")))
            {
                seen.Add(s.GetAttributes()["seq"]);
            }

            return seen;
        });

        await Task.Delay(150);
        var identity = await client.ExecuteAsync(new ApiCommand("/system/identity/print"))
            .WaitAsync(TimeSpan.FromSeconds(3));

        identity.Count.Should().Be(1);
        identity[0]["name"].Should().Be("R1");
        (await streamTask.WaitAsync(TimeSpan.FromSeconds(5))).Should().Equal("0", "1", "2", "3", "4");
        client.State.Should().Be(ConnectionState.Connected);
    }

    [Fact]
    public async Task Many_Parallel_Commands_Each_Receive_Their_Own_Data()
    {
        server.OnCommand("/echo", sentence =>
        [
            new ApiSentence("!re", $"=value={sentence.GetAttributes()["value"]}"),
            new ApiSentence("!done"),
        ]);
        server.Start();
        await using var client = new RouterOsApiClient();
        await client.ConnectAsync(Options());

        var tasks = Enumerable.Range(0, 40)
            .Select(i => client.ExecuteAsync(new ApiCommand("/echo").Attribute("value", i.ToString(System.Globalization.CultureInfo.InvariantCulture))))
            .ToArray();
        var results = await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(5));

        for (var i = 0; i < results.Length; i++)
        {
            results[i][0]["value"].Should().Be(i.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    // --- F-010: an error on a streaming command must not shift later replies ----------------------

    [Fact]
    public async Task Failed_Stream_Does_Not_Corrupt_Following_Commands()
    {
        // RouterOS answers a bad ping with !trap, then !empty/!done - the stale sentences must be dropped.
        server.OnCommand("/ping",
            new ApiSentence("!trap", "=message=value of count out of range"),
            new ApiSentence("!empty"),
            new ApiSentence("!done"));
        server.OnCommand("/system/identity/print", new ApiSentence("!re", "=name=R1"), new ApiSentence("!done"));
        server.OnCommand("/interface/print",
            new ApiSentence("!re", "=name=ether1"), new ApiSentence("!re", "=name=ether2"), new ApiSentence("!done"));
        server.Start();
        await using var client = new RouterOsApiClient();
        await client.ConnectAsync(Options());

        var act = async () =>
        {
            await foreach (var unused in client.ExecuteStreamAsync(new ApiCommand("/ping"))) { }
        };
        await act.Should().ThrowAsync<RouterOsApiException>().WithMessage("*out of range*");

        var identity = await client.ExecuteAsync(new ApiCommand("/system/identity/print"));
        var interfaces = await client.ExecuteAsync(new ApiCommand("/interface/print"));

        identity.Count.Should().Be(1);
        identity[0]["name"].Should().Be("R1");
        interfaces.Count.Should().Be(2);
    }

    // --- F-005: command timeout ------------------------------------------------------------------

    [Fact]
    public async Task Silent_Router_Causes_Timeout_Instead_Of_Hanging_And_Cancels_On_Router()
    {
        server.Silent("/system/identity/print");
        server.OnCommand("/interface/print", new ApiSentence("!re", "=name=ether1"), new ApiSentence("!done"));
        server.Start();
        await using var client = new RouterOsApiClient();
        await client.ConnectAsync(Options(commandTimeout: TimeSpan.FromMilliseconds(400)));

        var sw = Stopwatch.StartNew();
        var act = () => client.ExecuteAsync(new ApiCommand("/system/identity/print"));
        await act.Should().ThrowAsync<RouterOsTimeoutException>();
        sw.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(3));

        // The connection stays usable and the router was told to stop the command.
        client.State.Should().Be(ConnectionState.Connected);
        (await client.ExecuteAsync(new ApiCommand("/interface/print"))).Count.Should().Be(1);
        server.ReceivedCommands.Should().Contain(s => s.FirstWord == "/cancel");
    }

    [Fact]
    public async Task Idle_Timeout_Is_Not_Triggered_By_A_Slow_But_Active_Stream()
    {
        server.OnStream("/ping", (_, ct) => Rows(6, TimeSpan.FromMilliseconds(150), ct));
        server.Start();
        await using var client = new RouterOsApiClient();
        await client.ConnectAsync(Options(commandTimeout: TimeSpan.FromMilliseconds(500)));

        var count = 0;
        await foreach (var unused in client.ExecuteStreamAsync(new ApiCommand("/ping")))
        {
            count++;
        }

        count.Should().Be(6); // total duration (~900 ms) exceeds the timeout, but no gap does
    }

    [Fact]
    public async Task Never_Ending_Stream_Is_Cancelled_On_Router_When_Consumer_Stops()
    {
        server.OnStream("/log/print", (_, ct) => Forever(ct));
        server.Start();
        await using var client = new RouterOsApiClient();
        await client.ConnectAsync(Options());

        await foreach (var unused in client.ExecuteStreamAsync(new ApiCommand("/log/print")))
        {
            break;
        }

        SpinWait.SpinUntil(() => server.ReceivedCommands.Any(s => s.FirstWord == "/cancel"), TimeSpan.FromSeconds(3))
            .Should().BeTrue();
        client.State.Should().Be(ConnectionState.Connected);
    }

    // --- F-011: dead connections are detected --------------------------------------------------------

    [Fact]
    public async Task Dropped_Connection_Fails_In_Flight_Command_And_Marks_Client_Faulted()
    {
        server.OnStream("/ping", (_, ct) => Forever(ct));
        server.Start();
        await using var client = new RouterOsApiClient();
        await client.ConnectAsync(Options());

        var pending = Task.Run(async () =>
        {
            await foreach (var unused in client.ExecuteStreamAsync(new ApiCommand("/ping"))) { }
        });
        await Task.Delay(200);
        server.DropConnections();

        var act = () => pending.WaitAsync(TimeSpan.FromSeconds(5));
        await act.Should().ThrowAsync<RouterOsConnectionException>();
        SpinWait.SpinUntil(() => client.State == ConnectionState.Faulted, TimeSpan.FromSeconds(3)).Should().BeTrue();

        var next = () => client.ExecuteAsync(new ApiCommand("/system/identity/print"));
        await next.Should().ThrowAsync<RouterOsConnectionException>();
    }

    // --- F-002 / F-001 / F-011 / F-008: the pool ---------------------------------------------------------

    [Fact]
    public async Task Pool_Wrong_Password_Fails_Fast()
    {
        RequireLogin("admin", "secret");
        server.Start();
        await using var pool = new RouterOsConnectionPool();

        var sw = Stopwatch.StartNew();
        var act = () => pool.GetClientAsync(Options(password: "wrong"));
        var ex = await act.Should().ThrowAsync<RouterOsApiException>();

        ex.And.Message.Should().Contain("invalid user name or password");
        sw.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(3));
        server.ReceivedCommands.Count(s => s.FirstWord == "/login").Should().Be(1); // no retry storm
    }

    [Fact]
    public async Task Pool_Closed_Port_Fails_Fast()
    {
        var closed = new TcpListener(IPAddress.Loopback, 0);
        closed.Start();
        var port = ((IPEndPoint)closed.LocalEndpoint).Port;
        closed.Stop();
        await using var pool = new RouterOsConnectionPool();

        var sw = Stopwatch.StartNew();
        var act = () => pool.GetClientAsync(Options(port: port));
        await act.Should().ThrowAsync<RouterOsConnectionException>();
        sw.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task Pool_Does_Not_Reuse_A_Session_For_Different_Credentials()
    {
        RequireLogin("admin", "secret");
        server.Start();
        await using var pool = new RouterOsConnectionPool();

        var good = await pool.GetClientAsync(Options(password: "secret"));
        good.State.Should().Be(ConnectionState.Connected);

        // Same host:port, wrong password: must hit the login handshake and fail (was: silently reused).
        var act = () => pool.GetClientAsync(Options(password: "wrong"));
        await act.Should().ThrowAsync<RouterOsApiException>();

        // Same credentials: shared connection.
        var again = await pool.GetClientAsync(Options(password: "secret"));
        again.Should().BeSameAs(good);
        server.AcceptedConnections.Should().Be(2);
    }

    [Fact]
    public async Task Pool_Keys_Differ_By_User_Password_And_Tls_But_Not_By_Timeouts()
    {
        var a = RouterOsConnectionPool.GetKey(Options());
        RouterOsConnectionPool.GetKey(Options(user: "other")).Should().NotBe(a);
        RouterOsConnectionPool.GetKey(Options(password: "x")).Should().NotBe(a);
        RouterOsConnectionPool.GetKey(Options(commandTimeout: TimeSpan.FromSeconds(1))).Should().Be(a);
        a.Should().NotContain("secret");
        await Task.CompletedTask;
    }

    [Fact]
    public async Task Pool_Replaces_A_Dead_Connection_On_Next_Use()
    {
        server.OnCommand("/system/identity/print", new ApiSentence("!re", "=name=R1"), new ApiSentence("!done"));
        server.Start();
        await using var pool = new RouterOsConnectionPool(keepaliveInterval: TimeSpan.FromMinutes(5));

        var first = await pool.GetClientAsync(Options());
        server.DropConnections();
        SpinWait.SpinUntil(() => first.State == ConnectionState.Faulted, TimeSpan.FromSeconds(3)).Should().BeTrue();

        var second = await pool.GetClientAsync(Options());

        second.Should().NotBeSameAs(first);
        second.State.Should().Be(ConnectionState.Connected);
        (await second.ExecuteAsync(new ApiCommand("/system/identity/print")))[0]["name"].Should().Be("R1");
    }

    // --- F-004 (second run): a command interrupted by a client replacement must say why ----------------

    [Fact]
    public async Task Command_Pending_When_Client_Is_Disposed_Fails_With_A_Readable_Message()
    {
        server.Silent("/system/identity/print");
        server.Start();
        var client = new RouterOsApiClient();
        await client.ConnectAsync(Options());

        var pending = client.ExecuteAsync(new ApiCommand("/system/identity/print"));
        await Task.Delay(200);
        await client.DisposeAsync();

        var ex = await Assert.ThrowsAsync<RouterOsConnectionException>(() => pending);
        ex.Message.Should().Contain("was closed while the command was running");
        ex.Message.Should().Contain($"127.0.0.1:{server.Port}");
        ex.Message.Should().NotBe("Client disposed.");
    }

    [Fact]
    public async Task Keepalive_Does_Not_Disturb_A_Running_Stream()
    {
        server.OnStream("/ping", (_, ct) => Rows(12, TimeSpan.FromMilliseconds(100), ct));
        server.OnCommand("/system/identity/print", new ApiSentence("!re", "=name=R1"), new ApiSentence("!done"));
        server.Start();
        await using var pool = new RouterOsConnectionPool(keepaliveInterval: TimeSpan.FromMilliseconds(150));
        var client = await pool.GetClientAsync(Options());

        var count = 0;
        await foreach (var unused in client.ExecuteStreamAsync(new ApiCommand("/ping")))
        {
            count++;
        }

        count.Should().Be(12);
        client.State.Should().Be(ConnectionState.Connected);
        server.ReceivedCommands.Count(s => s.FirstWord == "/system/identity/print").Should().BeGreaterThan(2);
        server.AcceptedConnections.Should().Be(1); // never reconnected
    }
}
