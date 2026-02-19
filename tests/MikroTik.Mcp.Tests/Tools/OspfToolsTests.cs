using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;

namespace MikroTik.Mcp.Tests.Tools;

public class OspfToolsTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public OspfToolsTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
    }

    // --- OSPF Instances ---

    [Fact]
    public async Task ListOspfInstances_Returns_Instances()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "default-v2",
                ["version"] = "2",
                ["router-id"] = "1.1.1.1",
                ["vrf"] = "main",
                ["disabled"] = "false",
            },
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await OspfTools.ListOspfInstances(_routerManager);

        Assert.Contains("default-v2", output);
        Assert.Contains("1.1.1.1", output);
    }

    [Fact]
    public async Task ListOspfInstances_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.SuccessWithRows([]));

        var output = await OspfTools.ListOspfInstances(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AddOspfInstance_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1"));

        var output = await OspfTools.AddOspfInstance(
            _routerManager, name: "my-ospf");

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("my-ospf", output);
    }

    [Fact]
    public async Task AddOspfInstance_With_Optional_Params()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*2"));

        var output = await OspfTools.AddOspfInstance(
            _routerManager, name: "ospf-v3", version: 3,
            routerId: "2.2.2.2", redistribute: "connected,static",
            originateDefault: "if-installed", comment: "OSPFv3 instance");

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ospf-v3", output);
    }

    [Fact]
    public async Task RemoveOspfInstance_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await OspfTools.RemoveOspfInstance(_routerManager, "*1");

        Assert.Contains("removed", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*1", output);
    }

    [Fact]
    public async Task SetOspfInstance_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await OspfTools.SetOspfInstance(
            _routerManager, id: "*1", routerId: "3.3.3.3",
            redistribute: "connected");

        Assert.Contains("updated", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*1", output);
    }

    [Fact]
    public async Task EnableOspfInstance_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await OspfTools.EnableOspfInstance(_routerManager, "*1");

        Assert.Contains("enabled", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DisableOspfInstance_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await OspfTools.DisableOspfInstance(_routerManager, "*1");

        Assert.Contains("disabled", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListOspfInstances_Error_Returns_Error_Message()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns<ApiCommandResult>(x => throw new InvalidOperationException("connection timeout"));

        var output = await OspfTools.ListOspfInstances(_routerManager);

        Assert.Contains("Error", output);
        Assert.Contains("connection timeout", output);
    }

    // --- OSPF Areas ---

    [Fact]
    public async Task ListOspfAreas_Returns_Areas()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "backbone",
                ["area-id"] = "0.0.0.0",
                ["instance"] = "default-v2",
                ["type"] = "default",
                ["disabled"] = "false",
            },
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await OspfTools.ListOspfAreas(_routerManager);

        Assert.Contains("backbone", output);
        Assert.Contains("0.0.0.0", output);
    }

    [Fact]
    public async Task ListOspfAreas_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.SuccessWithRows([]));

        var output = await OspfTools.ListOspfAreas(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AddOspfArea_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1"));

        var output = await OspfTools.AddOspfArea(
            _routerManager, name: "backbone", areaId: "0.0.0.0", instance: "default-v2");

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("backbone", output);
        Assert.Contains("0.0.0.0", output);
    }

    [Fact]
    public async Task AddOspfArea_With_Stub_Type()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*2"));

        var output = await OspfTools.AddOspfArea(
            _routerManager, name: "stub-area", areaId: "0.0.0.1", instance: "default-v2",
            type: "stub", defaultCost: 10, noSummaries: true);

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("stub-area", output);
    }

    [Fact]
    public async Task RemoveOspfArea_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await OspfTools.RemoveOspfArea(_routerManager, "*1");

        Assert.Contains("removed", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*1", output);
    }

    [Fact]
    public async Task SetOspfArea_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await OspfTools.SetOspfArea(
            _routerManager, id: "*1", type: "nssa",
            nssaTranslate: "candidate");

        Assert.Contains("updated", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*1", output);
    }

    // --- OSPF Area Ranges ---

    [Fact]
    public async Task ListOspfAreaRanges_Returns_Ranges()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["prefix"] = "10.0.0.0/16",
                ["area"] = "backbone",
                ["advertise"] = "yes",
                ["cost"] = "100",
                ["disabled"] = "false",
            },
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await OspfTools.ListOspfAreaRanges(_routerManager);

        Assert.Contains("10.0.0.0/16", output);
        Assert.Contains("backbone", output);
    }

    [Fact]
    public async Task ListOspfAreaRanges_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.SuccessWithRows([]));

        var output = await OspfTools.ListOspfAreaRanges(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AddOspfAreaRange_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1"));

        var output = await OspfTools.AddOspfAreaRange(
            _routerManager, prefix: "10.0.0.0/16", area: "backbone", cost: 50);

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("10.0.0.0/16", output);
    }

    [Fact]
    public async Task RemoveOspfAreaRange_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await OspfTools.RemoveOspfAreaRange(_routerManager, "*1");

        Assert.Contains("removed", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*1", output);
    }

    // --- OSPF Interface Templates ---

    [Fact]
    public async Task ListOspfInterfaceTemplates_Returns_Templates()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["interfaces"] = "ether1",
                ["area"] = "backbone",
                ["cost"] = "10",
                ["priority"] = "128",
                ["type"] = "broadcast",
                ["passive"] = "false",
                ["disabled"] = "false",
            },
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await OspfTools.ListOspfInterfaceTemplates(_routerManager);

        Assert.Contains("ether1", output);
        Assert.Contains("backbone", output);
        Assert.Contains("broadcast", output);
    }

    [Fact]
    public async Task ListOspfInterfaceTemplates_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.SuccessWithRows([]));

        var output = await OspfTools.ListOspfInterfaceTemplates(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AddOspfInterfaceTemplate_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1"));

        var output = await OspfTools.AddOspfInterfaceTemplate(
            _routerManager, area: "backbone", interfaces: "ether1",
            cost: 10, type: "broadcast");

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("backbone", output);
    }

    [Fact]
    public async Task AddOspfInterfaceTemplate_With_Auth()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*2"));

        var output = await OspfTools.AddOspfInterfaceTemplate(
            _routerManager, area: "backbone", interfaces: "ether2",
            auth: "md5", authId: 1, authenticationKey: "secret123",
            passive: true, comment: "Authenticated OSPF");

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RemoveOspfInterfaceTemplate_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await OspfTools.RemoveOspfInterfaceTemplate(_routerManager, "*1");

        Assert.Contains("removed", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*1", output);
    }

    [Fact]
    public async Task SetOspfInterfaceTemplate_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await OspfTools.SetOspfInterfaceTemplate(
            _routerManager, id: "*1", cost: 20, priority: 64);

        Assert.Contains("updated", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*1", output);
    }

    [Fact]
    public async Task EnableOspfInterfaceTemplate_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await OspfTools.EnableOspfInterfaceTemplate(_routerManager, "*1");

        Assert.Contains("enabled", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DisableOspfInterfaceTemplate_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await OspfTools.DisableOspfInterfaceTemplate(_routerManager, "*1");

        Assert.Contains("disabled", output, StringComparison.OrdinalIgnoreCase);
    }

    // --- OSPF Monitoring ---

    [Fact]
    public async Task ListOspfInterfaces_Returns_Interfaces()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["interface"] = "ether1",
                ["area"] = "backbone",
                ["cost"] = "10",
                ["state"] = "dr",
                ["priority"] = "128",
                ["type"] = "broadcast",
            },
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await OspfTools.ListOspfInterfaces(_routerManager);

        Assert.Contains("ether1", output);
        Assert.Contains("backbone", output);
    }

    [Fact]
    public async Task ListOspfInterfaces_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.SuccessWithRows([]));

        var output = await OspfTools.ListOspfInterfaces(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListOspfNeighbors_Returns_Neighbors()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["address"] = "10.0.0.2",
                ["router-id"] = "2.2.2.2",
                ["instance"] = "default-v2",
                ["area"] = "backbone",
                ["state"] = "full",
                ["adjacency"] = "4h30m",
                ["priority"] = "128",
            },
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await OspfTools.ListOspfNeighbors(_routerManager);

        Assert.Contains("10.0.0.2", output);
        Assert.Contains("2.2.2.2", output);
        Assert.Contains("full", output);
    }

    [Fact]
    public async Task ListOspfNeighbors_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.SuccessWithRows([]));

        var output = await OspfTools.ListOspfNeighbors(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListOspfLsa_Returns_Entries()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["type"] = "router",
                ["id"] = "1.1.1.1",
                ["originator"] = "1.1.1.1",
                ["area"] = "backbone",
                ["instance"] = "default-v2",
                ["age"] = "300",
                ["sequence"] = "0x80000001",
                ["self-originated"] = "true",
            },
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await OspfTools.ListOspfLsa(_routerManager);

        Assert.Contains("router", output);
        Assert.Contains("1.1.1.1", output);
        Assert.Contains("0x80000001", output);
    }

    [Fact]
    public async Task ListOspfLsa_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.SuccessWithRows([]));

        var output = await OspfTools.ListOspfLsa(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    // --- OSPF Static Neighbors ---

    [Fact]
    public async Task ListOspfStaticNeighbors_Returns_Neighbors()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["address"] = "10.0.0.2%ether1",
                ["area"] = "backbone",
                ["poll-interval"] = "2m",
                ["disabled"] = "false",
            },
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await OspfTools.ListOspfStaticNeighbors(_routerManager);

        Assert.Contains("10.0.0.2%ether1", output);
        Assert.Contains("backbone", output);
    }

    [Fact]
    public async Task ListOspfStaticNeighbors_Empty_Returns_None()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.SuccessWithRows([]));

        var output = await OspfTools.ListOspfStaticNeighbors(_routerManager);

        Assert.Contains("none", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AddOspfStaticNeighbor_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success("*1"));

        var output = await OspfTools.AddOspfStaticNeighbor(
            _routerManager, address: "10.0.0.2%ether1", area: "backbone");

        Assert.Contains("added", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("10.0.0.2%ether1", output);
    }

    [Fact]
    public async Task RemoveOspfStaticNeighbor_Returns_Confirmation()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await OspfTools.RemoveOspfStaticNeighbor(_routerManager, "*1");

        Assert.Contains("removed", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*1", output);
    }
}
