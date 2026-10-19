using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MikroTik.Mcp.Tests.Tools;

public class ExportImportToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public ExportImportToolsTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
        _routerManager.GetClient(Arg.Any<string>()).Returns(_client);
    }

    private static string Word(ApiCommand c, string prefix) =>
        c.ToSentence().First(w => w.StartsWith(prefix, StringComparison.Ordinal));

    private void RouterWritesExportFile(string contents, string? size = null, bool includeContents = true)
    {
        // Any export command succeeds; /file/print then finds "<name>.rsc" (RouterOS appends .rsc).
        _client.ExecuteAsync(Arg.Is<ApiCommand>(c => c.Command.EndsWith("/export", StringComparison.Ordinal)), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());
        _client.ExecuteAsync(Arg.Is<ApiCommand>(c => c.Command == "/file/print"), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var requested = Word(call.Arg<ApiCommand>(), "?name=")["?name=".Length..];
                if (!requested.EndsWith(".rsc", StringComparison.Ordinal))
                {
                    return ApiCommandResult.SuccessWithRows([]);
                }

                var row = new Dictionary<string, string>
                {
                    [".id"] = "*7", ["name"] = requested, ["size"] = size ?? contents.Length.ToString(System.Globalization.CultureInfo.InvariantCulture),
                };
                if (includeContents) row["contents"] = contents;
                return ApiCommandResult.SuccessWithRows([row]);
            });
        _client.ExecuteAsync(Arg.Is<ApiCommand>(c => c.Command == "/file/remove"), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());
    }

    // --- ExportConfiguration ---

    [Fact]
    public async Task ExportConfiguration_Exports_To_A_File_Reads_It_Back_And_Cleans_Up()
    {
        RouterWritesExportFile("/ip address\nadd address=10.0.0.1/24 interface=ether1");

        var output = await ExportImportTools.ExportConfiguration(_routerManager);

        Assert.StartsWith("Configuration Export:", output);
        Assert.Contains("add address=10.0.0.1/24", output);
        var export = _client.ReceivedCalls().Select(c => c.GetArguments()[0]).OfType<ApiCommand>().First(c => c.Command == "/export");
        Assert.StartsWith("=file=mcp-export-", Word(export, "=file="));
        await _client.Received().ExecuteAsync(
            Arg.Is<ApiCommand>(c => c.Command == "/file/remove"), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExportConfiguration_Section_Uses_The_Menu_Path_Export_Command()
    {
        RouterWritesExportFile("/ip firewall filter\nadd chain=input action=accept");

        var output = await ExportImportTools.ExportConfiguration(_routerManager, section: "ip/firewall");

        Assert.Contains("add chain=input", output);
        await _client.Received().ExecuteAsync(
            Arg.Is<ApiCommand>(c => c.Command == "/ip/firewall/export"), Arg.Any<CancellationToken>());
        // "section" is not a RouterOS parameter and must never be sent
        Assert.DoesNotContain(
            _client.ReceivedCalls().Select(c => c.GetArguments()[0]).OfType<ApiCommand>().SelectMany(c => c.ToSentence()),
            w => w.StartsWith("=section=", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExportConfiguration_ShowSensitive_Sends_The_Flag()
    {
        RouterWritesExportFile("x");

        await ExportImportTools.ExportConfiguration(_routerManager, showSensitive: true);

        await _client.Received().ExecuteAsync(
            Arg.Is<ApiCommand>(c => c.Command == "/export" && c.ToSentence().Contains("=show-sensitive=")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExportConfiguration_Larger_Than_The_Api_Read_Limit_Keeps_The_File_And_Explains_How_To_Fetch_It()
    {
        RouterWritesExportFile("ignored", size: "9000", includeContents: false);

        var output = await ExportImportTools.ExportConfiguration(_routerManager);

        Assert.Contains("9000 bytes", output);
        Assert.Contains("download_file", output);
        Assert.Contains("mcp-export-", output);
        await _client.DidNotReceive().ExecuteAsync(
            Arg.Is<ApiCommand>(c => c.Command == "/file/remove"), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExportConfiguration_With_File_Keeps_The_File_And_Reports_It()
    {
        RouterWritesExportFile("add a=b");

        var output = await ExportImportTools.ExportConfiguration(_routerManager, file: "backup");

        Assert.Contains("exported to file", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("backup.rsc", output);
        await _client.DidNotReceive().ExecuteAsync(
            Arg.Is<ApiCommand>(c => c.Command == "/file/remove"), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("ip address; reboot")]
    [InlineData("../etc")]
    public async Task ExportConfiguration_Rejects_Invalid_Section(string section)
    {
        var output = await ExportImportTools.ExportConfiguration(_routerManager, section: section);

        Assert.StartsWith("Error:", output);
        _routerManager.DidNotReceiveWithAnyArgs().GetDefaultClient();
    }

    [Theory]
    [InlineData("a/b")]
    [InlineData("name with space")]
    public async Task ExportConfiguration_Rejects_Invalid_File_Names(string file)
    {
        var output = await ExportImportTools.ExportConfiguration(_routerManager, file: file);

        Assert.StartsWith("Error:", output);
        _routerManager.DidNotReceiveWithAnyArgs().GetDefaultClient();
    }

    [Fact]
    public async Task ExportConfiguration_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("no such command"));

        var output = await ExportImportTools.ExportConfiguration(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("no such command", output);
    }

    // --- ImportConfiguration ---

    [Fact]
    public async Task ImportConfiguration_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await ExportImportTools.ImportConfiguration(_routerManager, "backup.rsc");

        Assert.Contains("imported", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("backup.rsc", output);
    }

    [Fact]
    public async Task ImportConfiguration_On_Exception_Returns_Error()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("file not found"));

        var output = await ExportImportTools.ImportConfiguration(_routerManager, "missing.rsc");

        Assert.Contains("Error", output);
        Assert.Contains("file not found", output);
    }
}
