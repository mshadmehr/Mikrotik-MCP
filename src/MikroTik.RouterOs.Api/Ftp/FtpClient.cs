using System.Globalization;
using System.Net.Sockets;
using System.Text;

namespace MikroTik.RouterOs.Api.Ftp;

/// <summary>
/// FTP client for MikroTik RouterOS devices using raw TCP sockets and passive mode.
/// </summary>
public class FtpClient(FtpOptions options) : IFtpClient
{
    private const int BufferSize = 8192;

    public async Task UploadAsync(string localPath, string remotePath, CancellationToken ct = default)
    {
        if (!File.Exists(localPath))
            throw new FileNotFoundException($"Local file not found: {localPath}", localPath);

        using var controlClient = new TcpClient();
        await ConnectControlAsync(controlClient, ct).ConfigureAwait(false);
        using var controlStream = controlClient.GetStream();
        using var reader = new StreamReader(controlStream, Encoding.ASCII);
        using var writer = new StreamWriter(controlStream, Encoding.ASCII) { AutoFlush = true };

        await ReadResponseAsync(reader, ct).ConfigureAwait(false); // 220 welcome
        await LoginAsync(reader, writer, ct).ConfigureAwait(false);
        await SetBinaryModeAsync(reader, writer, ct).ConfigureAwait(false);

        // Use the control connection's host for the data channel: the address in the 227 reply is the router's
        // own (often private/NATed) address and is unreachable when the router sits behind port mappings.
        var (_, dataPort) = await EnterPassiveModeAsync(reader, writer, ct).ConfigureAwait(false);
        var dataHost = options.Host;

        using var dataClient = new TcpClient();
        await ConnectWithTimeoutAsync(dataClient, dataHost, dataPort, ct).ConfigureAwait(false);
        using var dataStream = dataClient.GetStream();

        await SendCommandAsync(writer, $"STOR {remotePath}", ct).ConfigureAwait(false);

        var response = await ReadResponseAsync(reader, ct).ConfigureAwait(false); // 150 opening data connection
        EnsureResponseCode(response, 150, 125);

        using (var fileStream = File.OpenRead(localPath))
        {
            await fileStream.CopyToAsync(dataStream, BufferSize, ct).ConfigureAwait(false);
        }

        dataClient.Close();

        response = await ReadResponseAsync(reader, ct).ConfigureAwait(false); // 226 transfer complete
        EnsureResponseCode(response, 226);

        await SendCommandAsync(writer, "QUIT", ct).ConfigureAwait(false);
    }

    public async Task DownloadAsync(string remotePath, string localPath, CancellationToken ct = default)
    {
        var directory = Path.GetDirectoryName(localPath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            Directory.CreateDirectory(directory);

        using var controlClient = new TcpClient();
        await ConnectControlAsync(controlClient, ct).ConfigureAwait(false);
        using var controlStream = controlClient.GetStream();
        using var reader = new StreamReader(controlStream, Encoding.ASCII);
        using var writer = new StreamWriter(controlStream, Encoding.ASCII) { AutoFlush = true };

        await ReadResponseAsync(reader, ct).ConfigureAwait(false); // 220 welcome
        await LoginAsync(reader, writer, ct).ConfigureAwait(false);
        await SetBinaryModeAsync(reader, writer, ct).ConfigureAwait(false);

        // Use the control connection's host for the data channel: the address in the 227 reply is the router's
        // own (often private/NATed) address and is unreachable when the router sits behind port mappings.
        var (_, dataPort) = await EnterPassiveModeAsync(reader, writer, ct).ConfigureAwait(false);
        var dataHost = options.Host;

        await SendCommandAsync(writer, $"RETR {remotePath}", ct).ConfigureAwait(false);

        using var dataClient = new TcpClient();
        await ConnectWithTimeoutAsync(dataClient, dataHost, dataPort, ct).ConfigureAwait(false);
        using var dataStream = dataClient.GetStream();

        var response = await ReadResponseAsync(reader, ct).ConfigureAwait(false); // 150 opening data connection
        EnsureResponseCode(response, 150, 125);

        using (var fileStream = File.Create(localPath))
        {
            await dataStream.CopyToAsync(fileStream, BufferSize, ct).ConfigureAwait(false);
        }

        dataClient.Close();

        response = await ReadResponseAsync(reader, ct).ConfigureAwait(false); // 226 transfer complete
        EnsureResponseCode(response, 226);

        await SendCommandAsync(writer, "QUIT", ct).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<string>> ListAsync(string remotePath = "/", CancellationToken ct = default)
    {
        using var controlClient = new TcpClient();
        await ConnectControlAsync(controlClient, ct).ConfigureAwait(false);
        using var controlStream = controlClient.GetStream();
        using var reader = new StreamReader(controlStream, Encoding.ASCII);
        using var writer = new StreamWriter(controlStream, Encoding.ASCII) { AutoFlush = true };

        await ReadResponseAsync(reader, ct).ConfigureAwait(false); // 220 welcome
        await LoginAsync(reader, writer, ct).ConfigureAwait(false);

        // Use the control connection's host for the data channel: the address in the 227 reply is the router's
        // own (often private/NATed) address and is unreachable when the router sits behind port mappings.
        var (_, dataPort) = await EnterPassiveModeAsync(reader, writer, ct).ConfigureAwait(false);
        var dataHost = options.Host;

        await SendCommandAsync(writer, $"NLST {remotePath}", ct).ConfigureAwait(false);

        using var dataClient = new TcpClient();
        await ConnectWithTimeoutAsync(dataClient, dataHost, dataPort, ct).ConfigureAwait(false);
        using var dataStream = dataClient.GetStream();

        var response = await ReadResponseAsync(reader, ct).ConfigureAwait(false); // 150 opening data connection
        EnsureResponseCode(response, 150, 125);

        using var dataReader = new StreamReader(dataStream, Encoding.UTF8);
        var listing = await dataReader.ReadToEndAsync(ct).ConfigureAwait(false);

        dataClient.Close();

        response = await ReadResponseAsync(reader, ct).ConfigureAwait(false); // 226 transfer complete
        EnsureResponseCode(response, 226);

        await SendCommandAsync(writer, "QUIT", ct).ConfigureAwait(false);

        var files = listing
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(f => f.Trim())
            .Where(f => f.Length > 0)
            .ToList();

        return files;
    }

    public async Task DeleteAsync(string remotePath, CancellationToken ct = default)
    {
        using var controlClient = new TcpClient();
        await ConnectControlAsync(controlClient, ct).ConfigureAwait(false);
        using var controlStream = controlClient.GetStream();
        using var reader = new StreamReader(controlStream, Encoding.ASCII);
        using var writer = new StreamWriter(controlStream, Encoding.ASCII) { AutoFlush = true };

        await ReadResponseAsync(reader, ct).ConfigureAwait(false); // 220 welcome
        await LoginAsync(reader, writer, ct).ConfigureAwait(false);

        await SendCommandAsync(writer, $"DELE {remotePath}", ct).ConfigureAwait(false);
        var response = await ReadResponseAsync(reader, ct).ConfigureAwait(false);
        EnsureResponseCode(response, 250, 200); // RouterOS replies "200 Command okay"

        await SendCommandAsync(writer, "QUIT", ct).ConfigureAwait(false);
    }

    private async Task ConnectControlAsync(TcpClient client, CancellationToken ct)
    {
        await ConnectWithTimeoutAsync(client, options.Host, options.Port, ct).ConfigureAwait(false);
    }

    private async Task ConnectWithTimeoutAsync(TcpClient client, string host, int port, CancellationToken ct)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(options.Timeout);
        await client.ConnectAsync(host, port, timeoutCts.Token).ConfigureAwait(false);
    }

    private async Task LoginAsync(StreamReader reader, StreamWriter writer, CancellationToken ct)
    {
        await SendCommandAsync(writer, $"USER {options.Username}", ct).ConfigureAwait(false);
        var response = await ReadResponseAsync(reader, ct).ConfigureAwait(false);

        if (GetResponseCode(response) == 331) // 331 Password required
        {
            await SendCommandAsync(writer, $"PASS {options.Password}", ct).ConfigureAwait(false);
            response = await ReadResponseAsync(reader, ct).ConfigureAwait(false);
            EnsureResponseCode(response, 230); // 230 User logged in
        }
        else
        {
            EnsureResponseCode(response, 230); // 230 User logged in (no password needed)
        }
    }

    private static async Task SetBinaryModeAsync(StreamReader reader, StreamWriter writer, CancellationToken ct)
    {
        await SendCommandAsync(writer, "TYPE I", ct).ConfigureAwait(false);
        var response = await ReadResponseAsync(reader, ct).ConfigureAwait(false);
        EnsureResponseCode(response, 200);
    }

    internal static async Task<(string Host, int Port)> EnterPassiveModeAsync(
        StreamReader reader, StreamWriter writer, CancellationToken ct)
    {
        await SendCommandAsync(writer, "PASV", ct).ConfigureAwait(false);
        var response = await ReadResponseAsync(reader, ct).ConfigureAwait(false);
        EnsureResponseCode(response, 227);
        return ParsePasvResponse(response);
    }

    internal static (string Host, int Port) ParsePasvResponse(string response)
    {
        // Response format: 227 Entering Passive Mode (h1,h2,h3,h4,p1,p2)
        var start = response.IndexOf('(');
        var end = response.IndexOf(')');

        if (start < 0 || end < 0 || end <= start)
            throw new InvalidOperationException($"Invalid PASV response: {response}");

        var parts = response[(start + 1)..end].Split(',');
        if (parts.Length != 6)
            throw new InvalidOperationException($"Invalid PASV response format: {response}");

        var host = $"{parts[0]}.{parts[1]}.{parts[2]}.{parts[3]}";
        var port = int.Parse(parts[4], CultureInfo.InvariantCulture) * 256
                 + int.Parse(parts[5], CultureInfo.InvariantCulture);

        return (host, port);
    }

    private static async Task SendCommandAsync(StreamWriter writer, string command, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await writer.WriteLineAsync(command.AsMemory(), ct).ConfigureAwait(false);
    }

    private static async Task<string> ReadResponseAsync(StreamReader reader, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var line = await reader.ReadLineAsync(ct).ConfigureAwait(false);
        if (line is null)
            throw new InvalidOperationException("FTP server closed the connection unexpectedly.");

        // Handle multi-line responses (e.g., "220-Welcome\r\n220 Ready")
        while (line.Length >= 4 && line[3] == '-')
        {
            var nextLine = await reader.ReadLineAsync(ct).ConfigureAwait(false);
            if (nextLine is null) break;
            line = nextLine;
        }

        return line;
    }

    internal static int GetResponseCode(string response)
    {
        if (response.Length >= 3 && int.TryParse(response[..3], CultureInfo.InvariantCulture, out var code))
            return code;

        throw new InvalidOperationException($"Unable to parse FTP response code: {response}");
    }

    private static void EnsureResponseCode(string response, params int[] expectedCodes)
    {
        var code = GetResponseCode(response);
        if (!expectedCodes.Contains(code))
        {
            throw new InvalidOperationException(
                $"Unexpected FTP response: {response} (expected: {string.Join(" or ", expectedCodes)})");
        }
    }
}
