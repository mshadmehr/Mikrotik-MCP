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

    // --- ExportConfiguration ---

    [Fact]
    public async Task ExportConfiguration_Returns_Export_With_Ret_Field()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["ret"] = "/ip address add address=10.0.0.1/24 interface=ether1\n/ip route add dst-address=0.0.0.0/0 gateway=10.0.0.254"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await ExportImportTools.ExportConfiguration(_routerManager);

        Assert.Contains("Configuration Export", output);
        Assert.Contains("/ip address add", output);
    }

    [Fact]
    public async Task ExportConfiguration_Returns_Export_With_Row_Data()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["line"] = "/ip address add address=192.168.1.1/24 interface=bridge"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await ExportImportTools.ExportConfiguration(_routerManager);

        Assert.Contains("Configuration Export", output);
        Assert.Contains("/ip address add", output);
    }

    [Fact]
    public async Task ExportConfiguration_Empty_Result_Returns_Suggestion()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await ExportImportTools.ExportConfiguration(_routerManager);

        Assert.Contains("No configuration data", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ExportConfiguration_With_Section_Returns_Export()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["ret"] = "/ip firewall filter add chain=input action=accept"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await ExportImportTools.ExportConfiguration(_routerManager, section: "ip/firewall");

        Assert.Contains("Configuration Export", output);
        Assert.Contains("firewall", output);
    }

    [Fact]
    public async Task ExportConfiguration_With_File_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await ExportImportTools.ExportConfiguration(_routerManager, file: "backup");

        Assert.Contains("exported to file", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("backup.rsc", output);
    }

    [Fact]
    public async Task ExportConfiguration_On_Exception_Returns_Error_With_Suggestion()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("no such command"));

        var output = await ExportImportTools.ExportConfiguration(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("no such command", output);
        Assert.Contains("RawCommandTools", output);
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
