using System.Net;
using System.Net.Sockets;
using System.Text;
using AwesomeAssertions;
using MikroTik.RouterOs.Api.Ftp;

namespace MikroTik.RouterOs.Api.Tests.Ftp;

/// <summary>
/// Regression tests for E2E finding F-022 using a fake FTP server that behaves like RouterOS:
/// it advertises an unreachable private address in the 227 reply and answers DELE with "200".
/// </summary>
public sealed class FtpClientRouterOsBehaviourTests : IAsyncDisposable
{
    private readonly FakeRouterOsFtpServer server = new();

    public async ValueTask DisposeAsync()
    {
        await server.DisposeAsync().ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }

    private FtpClient CreateClient() => new(new FtpOptions
    {
        Host = "127.0.0.1",
        Port = server.ControlPort,
        Username = "admin",
        Password = "",
    });

    [Fact]
    public async Task List_Uses_The_Control_Host_Not_The_Address_In_The_PASV_Reply()
    {
        server.Files["a.txt"] = "x";
        server.Files["b.rsc"] = "y";
        server.Start();

        var files = await CreateClient().ListAsync("/").WaitAsync(TimeSpan.FromSeconds(10));

        files.Should().BeEquivalentTo(["a.txt", "b.rsc"]);
    }

    [Fact]
    public async Task Upload_And_Download_Round_Trip_With_Unreachable_Advertised_Address()
    {
        server.Start();
        var local = Path.GetTempFileName();
        var downloaded = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(local, "hello ftp");

            await CreateClient().UploadAsync(local, "up.txt").WaitAsync(TimeSpan.FromSeconds(10));
            await CreateClient().DownloadAsync("up.txt", downloaded).WaitAsync(TimeSpan.FromSeconds(10));

            (await File.ReadAllTextAsync(downloaded)).Should().Be("hello ftp");
        }
        finally
        {
            File.Delete(local);
            File.Delete(downloaded);
        }
    }

    [Fact]
    public async Task Delete_Accepts_The_200_Reply_RouterOs_Sends()
    {
        server.Files["old.txt"] = "x";
        server.Start();

        await CreateClient().DeleteAsync("old.txt").WaitAsync(TimeSpan.FromSeconds(10));

        server.Files.Should().NotContainKey("old.txt");
    }

    [Fact]
    public async Task Failed_Data_Connection_Does_Not_Create_An_Empty_Remote_File()
    {
        server.RefuseDataConnections = true;
        server.Start();
        var local = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(local, "payload");

            var act = () => CreateClient().UploadAsync(local, "never.txt").WaitAsync(TimeSpan.FromSeconds(15));
            await act.Should().ThrowAsync<Exception>();

            server.Commands.Should().NotContain(c => c.StartsWith("STOR", StringComparison.Ordinal));
            server.Files.Should().NotContainKey("never.txt");
        }
        finally
        {
            File.Delete(local);
        }
    }

    private sealed class FakeRouterOsFtpServer : IAsyncDisposable
    {
        private readonly TcpListener control = new(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource cts = new();
        private TcpListener? data;
        private Task? loop;

        public Dictionary<string, string> Files { get; } = new();
        public List<string> Commands { get; } = [];
        public bool RefuseDataConnections { get; set; }
        public int ControlPort => ((IPEndPoint)control.LocalEndpoint).Port;

        public void Start()
        {
            control.Start();
            loop = Task.Run(() => AcceptAsync(cts.Token));
        }

        private async Task AcceptAsync(CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    var client = await control.AcceptTcpClientAsync(ct).ConfigureAwait(false);
                    _ = Task.Run(() => SessionAsync(client, ct), CancellationToken.None);
                }
            }
            catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException or SocketException)
            {
                // shutdown
            }
        }

        private async Task SessionAsync(TcpClient client, CancellationToken ct)
        {
            using var tcp = client;
            await using var stream = tcp.GetStream();
            using var reader = new StreamReader(stream, Encoding.ASCII);
            await using var writer = new StreamWriter(stream, Encoding.ASCII) { AutoFlush = true, NewLine = "\r\n" };

            async Task Reply(string text) => await writer.WriteLineAsync(text).ConfigureAwait(false);

            try
            {
                await Reply("220 MikroTik FTP server ready").ConfigureAwait(false);
                while (!ct.IsCancellationRequested)
                {
                    var line = await reader.ReadLineAsync(ct).ConfigureAwait(false);
                    if (line is null) break;
                    lock (Commands) { Commands.Add(line); }
                    var parts = line.Split(' ', 2);
                    var arg = parts.Length > 1 ? parts[1] : string.Empty;

                    switch (parts[0].ToUpperInvariant())
                    {
                        case "USER": await Reply("331 Password required").ConfigureAwait(false); break;
                        case "PASS": await Reply("230 User logged in").ConfigureAwait(false); break;
                        case "TYPE": await Reply("200 Type set").ConfigureAwait(false); break;
                        case "PASV":
                            data?.Stop();
                            data = new TcpListener(IPAddress.Loopback, 0);
                            data.Start();
                            var port = ((IPEndPoint)data.LocalEndpoint).Port;
                            // RouterOS advertises its own (here: unreachable) address
                            await Reply($"227 Entering Passive Mode (192,0,2,77,{port / 256},{port % 256})").ConfigureAwait(false);
                            if (RefuseDataConnections) { data.Stop(); }
                            break;
                        case "NLST":
                            await Reply("150 Opening data connection").ConfigureAwait(false);
                            using (var d = await data!.AcceptTcpClientAsync(ct).ConfigureAwait(false))
                            {
                                var bytes = Encoding.UTF8.GetBytes(string.Join("\r\n", Files.Keys) + "\r\n");
                                await d.GetStream().WriteAsync(bytes, ct).ConfigureAwait(false);
                            }
                            await Reply("226 Transfer complete").ConfigureAwait(false);
                            break;
                        case "STOR":
                            await Reply("150 Opening data connection").ConfigureAwait(false);
                            using (var d = await data!.AcceptTcpClientAsync(ct).ConfigureAwait(false))
                            using (var ms = new MemoryStream())
                            {
                                await d.GetStream().CopyToAsync(ms, ct).ConfigureAwait(false);
                                Files[arg] = Encoding.UTF8.GetString(ms.ToArray());
                            }
                            await Reply("226 Transfer complete").ConfigureAwait(false);
                            break;
                        case "RETR":
                            await Reply("150 Opening data connection").ConfigureAwait(false);
                            using (var d = await data!.AcceptTcpClientAsync(ct).ConfigureAwait(false))
                            {
                                await d.GetStream().WriteAsync(Encoding.UTF8.GetBytes(Files[arg]), ct).ConfigureAwait(false);
                            }
                            await Reply("226 Transfer complete").ConfigureAwait(false);
                            break;
                        case "DELE":
                            Files.Remove(arg);
                            await Reply("200 Command okay").ConfigureAwait(false); // RouterOS: 200, not 250
                            break;
                        case "QUIT": await Reply("221 Goodbye").ConfigureAwait(false); return;
                        default: await Reply("502 Not implemented").ConfigureAwait(false); break;
                    }
                }
            }
            catch (Exception ex) when (ex is OperationCanceledException or IOException or ObjectDisposedException or SocketException)
            {
                // client closed
            }
        }

        public async ValueTask DisposeAsync()
        {
            await cts.CancelAsync().ConfigureAwait(false);
            control.Stop();
            data?.Stop();
            if (loop is not null)
            {
                try { await loop.WaitAsync(TimeSpan.FromSeconds(3)).ConfigureAwait(false); }
                catch (Exception ex) when (ex is TimeoutException or OperationCanceledException) { /* teardown */ }
            }

            cts.Dispose();
        }
    }
}
