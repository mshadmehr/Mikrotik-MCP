using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MikroTik.Mcp.Tests.Tools;

public class FileToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public FileToolsTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
        _routerManager.GetClient(Arg.Any<string>()).Returns(_client);
    }

    // --- ListFiles ---

    [Fact]
    public async Task ListFiles_Returns_Files()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "backup.rsc",
                ["type"] = "script",
                ["size"] = "1024",
                ["creation-time"] = "2024-01-15 10:30:00"
            },
            new Dictionary<string, string>
            {
                ["name"] = "system.backup",
                ["type"] = "backup",
                ["size"] = "51200",
                ["creation-time"] = "2024-01-14 08:00:00"
            },
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await FileTools.ListFiles(_routerManager);

        Assert.Contains("backup.rsc", output);
        Assert.Contains("system.backup", output);
        Assert.Contains("script", output);
    }

    [Fact]
    public async Task ListFiles_With_TypeFilter_Returns_Filtered()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.SuccessWithRows([]));

        var output = await FileTools.ListFiles(_routerManager, type: "backup");

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListFiles_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("not connected"));

        var output = await FileTools.ListFiles(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("not connected", output);
    }

    // --- GetFileContents ---

    [Fact]
    public async Task GetFileContents_Returns_Contents()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "script.rsc",
                ["contents"] = "/ip address add address=10.0.0.1/24 interface=ether1"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await FileTools.GetFileContents(_routerManager, "script.rsc");

        Assert.Contains("script.rsc", output);
        Assert.Contains("/ip address add", output);
    }

    [Fact]
    public async Task GetFileContents_File_Not_Found_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.SuccessWithRows([]));

        var output = await FileTools.GetFileContents(_routerManager, "nonexistent.rsc");

        Assert.Contains("Error", output);
        Assert.Contains("not found", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetFileContents_No_Contents_Field_Returns_Error()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "firmware.npk",
                ["type"] = "package"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await FileTools.GetFileContents(_routerManager, "firmware.npk");

        Assert.Contains("Error", output);
        Assert.Contains("no contents", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetFileContents_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Connection lost"));

        var output = await FileTools.GetFileContents(_routerManager, "test.rsc");

        Assert.Contains("Error", output);
        Assert.Contains("Connection lost", output);
    }

    [Fact]
    public async Task GetFileContents_Large_File_Explains_The_Api_Limit()
    {
        // RouterOS omits "contents" for files of 4096+ bytes (E2E F-012)
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string> { ["name"] = "big.txt", ["type"] = ".txt file", ["size"] = "5000" }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await FileTools.GetFileContents(_routerManager, "big.txt");

        Assert.StartsWith("Error:", output);
        Assert.Contains("5000 bytes", output);
        Assert.Contains("download_file", output);
        Assert.DoesNotContain("binary or empty", output);
    }

    [Fact]
    public async Task GetFileContents_Empty_File_Says_So()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string> { ["name"] = "empty.txt", ["size"] = "0" }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await FileTools.GetFileContents(_routerManager, "empty.txt");

        Assert.Contains("empty file", output);
    }

    [Fact]
    public async Task CreateFile_Rejects_Content_That_Would_Break_The_Api_Connection()
    {
        var output = await FileTools.CreateFile(_routerManager, "huge.txt", new string('x', 70_000));

        Assert.StartsWith("Error:", output);
        Assert.Contains("upload_file", output);
        _routerManager.DidNotReceiveWithAnyArgs().GetDefaultClient();
    }

    [Fact]
    public async Task CreateFile_Counts_Bytes_Not_Characters()
    {
        // 20 000 four-byte characters = 80 000 bytes
        var output = await FileTools.CreateFile(_routerManager, "emoji.txt", string.Concat(Enumerable.Repeat("\U0001F642", 20_000)));

        Assert.StartsWith("Error:", output);
    }

    // --- CreateFile ---

    [Fact]
    public async Task CreateFile_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await FileTools.CreateFile(_routerManager, "test.rsc", "/ip address add address=10.0.0.1/24");

        Assert.Contains("created", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("test.rsc", output);
    }

    [Fact]
    public async Task CreateFile_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Permission denied"));

        var output = await FileTools.CreateFile(_routerManager, "test.rsc", "contents");

        Assert.Contains("Error", output);
        Assert.Contains("Permission denied", output);
    }

    // --- RemoveFile ---

    [Fact]
    public async Task RemoveFile_Returns_Confirmation()
    {
        // First call: find file by name
        var findResult = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                [".id"] = "*1",
                ["name"] = "old-backup.rsc"
            }
        ]);
        // Second call: remove by .id
        var removeResult = ApiCommandResult.Success();

        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(findResult, removeResult);

        var output = await FileTools.RemoveFile(_routerManager, "old-backup.rsc");

        Assert.Contains("removed", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("old-backup.rsc", output);
    }

    [Fact]
    public async Task RemoveFile_File_Not_Found_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.SuccessWithRows([]));

        var output = await FileTools.RemoveFile(_routerManager, "nonexistent.rsc");

        Assert.Contains("Error", output);
        Assert.Contains("not found", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RemoveFile_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Permission denied"));

        var output = await FileTools.RemoveFile(_routerManager, "protected.rsc");

        Assert.Contains("Error", output);
        Assert.Contains("Permission denied", output);
    }

    // --- FetchUrl ---

    [Fact]
    public async Task FetchUrl_Returns_Single_Result()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["status"] = "finished",
                ["downloaded"] = "1024",
                ["duration"] = "1s"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await FileTools.FetchUrl(_routerManager, "https://example.com/file.txt");

        Assert.Contains("finished", output);
        Assert.Contains("1024", output);
    }

    [Fact]
    public async Task FetchUrl_With_DstPath_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await FileTools.FetchUrl(_routerManager, "https://example.com/file.txt", dstPath: "download.txt");

        Assert.Contains("Fetch completed", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task FetchUrl_With_Mode_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await FileTools.FetchUrl(_routerManager, "ftp://192.168.1.1/file.bin", mode: "ftp");

        Assert.Contains("Fetch completed", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task FetchUrl_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("DNS resolution failed"));

        var output = await FileTools.FetchUrl(_routerManager, "https://invalid.example.com/file.txt");

        Assert.Contains("Error", output);
        Assert.Contains("DNS resolution failed", output);
    }
}
