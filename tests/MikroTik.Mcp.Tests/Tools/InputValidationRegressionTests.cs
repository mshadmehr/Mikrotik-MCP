using System.Reflection;
using MikroTik.Mcp.Services;
using MikroTik.Mcp.Tools;
using ModelContextProtocol.Server;
using NSubstitute;

namespace MikroTik.Mcp.Tests.Tools;

/// <summary>
/// Regression tests for the E2E findings F-017 (empty ids reported as success), F-019 (validators never wired in)
/// and F-021 (unbounded comment length).
/// </summary>
public class InputValidationRegressionTests
{
    private static IEnumerable<MethodInfo> ToolMethods() =>
        typeof(ConnectionTools).Assembly.GetTypes()
            .Where(t => t.GetCustomAttribute<McpServerToolTypeAttribute>() is not null)
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
            .Where(m => m.GetCustomAttribute<McpServerToolAttribute>() is not null
                        && m.ReturnType == typeof(Task<string>));

    public static IEnumerable<object[]> ToolsWithIdParameter() =>
        ToolMethods()
            .Where(m => m.GetParameters().Any(p => p.Name == "id" && p.ParameterType == typeof(string)))
            .Select(m => new object[] { $"{m.DeclaringType!.Name}.{m.Name}" });

    public static IEnumerable<object[]> ToolsWithCommentParameter() =>
        ToolMethods()
            .Where(m => m.GetParameters().Any(p => p.Name == "comment"))
            .Select(m => new object[] { $"{m.DeclaringType!.Name}.{m.Name}" });

    private static MethodInfo Find(string key) =>
        ToolMethods().Single(m => $"{m.DeclaringType!.Name}.{m.Name}" == key);

    /// <summary>Valid values for parameters that are validated before the one under test.</summary>
    private static readonly Dictionary<string, Dictionary<string, object>> ValidValues = new()
    {
        ["RoutingTools.AddRoute"] = new() { ["dstAddress"] = "203.0.113.0/24", ["gateway"] = "192.0.2.1" },
        ["IpAddressTools.AddIpAddress"] = new() { ["address"] = "192.0.2.1/24" },
        ["ArpTools.AddArpEntry"] = new() { ["address"] = "192.0.2.5", ["macAddress"] = "AA:BB:CC:DD:EE:FF" },
        ["DhcpTools.AddDhcpLease"] = new() { ["address"] = "192.0.2.5", ["macAddress"] = "AA:BB:CC:DD:EE:FF" },
        ["BgpTools.AddBgpInstance"] = new() { ["asNumber"] = "64512" },
        ["OspfTools.AddOspfArea"] = new() { ["areaId"] = "0.0.0.1" },
    };

    private static object?[] BuildArgs(MethodInfo method, IRouterManager manager, string param, object? value)
    {
        var key = $"{method.DeclaringType!.Name}.{method.Name}";
        ValidValues.TryGetValue(key, out var valid);
        return method.GetParameters().Select(p =>
        {
            if (p.ParameterType == typeof(IRouterManager)) return manager;
            if (p.Name == param) return value;
            if (valid is not null && p.Name is not null && valid.TryGetValue(p.Name, out var v)) return v;
            if (p.HasDefaultValue) return p.DefaultValue;
            if (p.ParameterType == typeof(string)) return "valid";
            if (p.ParameterType == typeof(int)) return 1;
            if (p.ParameterType == typeof(bool)) return false;
            return null;
        }).ToArray();
    }

    [Fact]
    public void The_Reflection_Based_Tests_Cover_A_Meaningful_Number_Of_Tools()
    {
        Assert.True(ToolsWithIdParameter().Count() >= 40);
        Assert.True(ToolsWithCommentParameter().Count() >= 25);
    }

    [Theory]
    [MemberData(nameof(ToolsWithIdParameter))]
    public async Task Tool_Rejects_Empty_Or_Null_Id_Without_Touching_The_Router(string key)
    {
        var method = Find(key);

        foreach (var bad in new object?[] { "", " ", null })
        {
            var manager = Substitute.For<IRouterManager>();
            var output = await (Task<string>)method.Invoke(null, BuildArgs(method, manager, "id", bad))!;

            Assert.StartsWith("Error:", output);
            Assert.Contains("id", output);
            manager.DidNotReceiveWithAnyArgs().GetDefaultClient();
            manager.DidNotReceiveWithAnyArgs().GetClient(default!);
        }
    }

    [Theory]
    [MemberData(nameof(ToolsWithCommentParameter))]
    public async Task Tool_Rejects_Oversized_Comments_Without_Touching_The_Router(string key)
    {
        var method = Find(key);
        var manager = Substitute.For<IRouterManager>();

        var output = await (Task<string>)method.Invoke(
            null, BuildArgs(method, manager, "comment", new string('c', 60_000)))!;

        Assert.StartsWith("Error:", output);
        Assert.Contains("comment", output);
        manager.DidNotReceiveWithAnyArgs().GetDefaultClient();
        manager.DidNotReceiveWithAnyArgs().GetClient(default!);
    }

    [Theory]
    [InlineData("addip", "198.51.100.9", "address")]
    [InlineData("addip", "999.1.1.1/24", "address")]
    [InlineData("addroute", "203.0.113.0", "dstAddress")]
    [InlineData("bgpas", "4294967296", "asNumber")]
    [InlineData("bgpas", "-1", "asNumber")]
    [InlineData("ospfarea", "1.2.3", "areaId")]
    public async Task Obviously_Invalid_Values_Are_Rejected_Before_Reaching_The_Router(string kind, string value, string what)
    {
        var manager = Substitute.For<IRouterManager>();

        var output = kind switch
        {
            "addip" => await IpAddressTools.AddIpAddress(manager, value, "ether1"),
            "addroute" => await RoutingTools.AddRoute(manager, value, "192.0.2.1"),
            "bgpas" => await BgpTools.AddBgpInstance(manager, "i", value),
            "ospfarea" => await OspfTools.AddOspfArea(manager, "a", value, "inst"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };

        Assert.StartsWith("Error:", output);
        Assert.Contains(what, output);
        manager.DidNotReceiveWithAnyArgs().GetDefaultClient();
    }

    [Fact]
    public async Task SetDnsSettings_Without_Any_Setting_Is_An_Error_Not_A_Fake_Success()
    {
        var manager = Substitute.For<IRouterManager>();

        var output = await DnsTools.SetDnsSettings(manager);

        Assert.StartsWith("Error:", output);
        manager.DidNotReceiveWithAnyArgs().GetDefaultClient();
    }

    [Fact]
    public async Task AddDnsStatic_Rejects_Names_With_Whitespace()
    {
        var manager = Substitute.For<IRouterManager>();

        var output = await DnsTools.AddDnsStatic(manager, "bad name.example.test", "192.0.2.1");

        Assert.StartsWith("Error:", output);
        manager.DidNotReceiveWithAnyArgs().GetDefaultClient();
    }

    [Theory]
    [InlineData("mark-connection", "newConnectionMark")]
    [InlineData("mark-packet", "newPacketMark")]
    [InlineData("mark-routing", "newRoutingMark")]
    public async Task Mangle_Mark_Actions_Require_The_Matching_New_Mark(string action, string missing)
    {
        var manager = Substitute.For<IRouterManager>();

        var output = await FirewallMangleTools.AddFirewallMangleRule(manager, "prerouting", action);

        Assert.StartsWith("Error:", output);
        Assert.Contains(missing, output);
        manager.DidNotReceiveWithAnyArgs().GetDefaultClient();
    }

    [Fact]
    public async Task ImportConfiguration_Rejects_Empty_File_Name()
    {
        var manager = Substitute.For<IRouterManager>();

        var output = await ExportImportTools.ImportConfiguration(manager, "");

        Assert.StartsWith("Error:", output);
        manager.DidNotReceiveWithAnyArgs().GetDefaultClient();
    }
}
