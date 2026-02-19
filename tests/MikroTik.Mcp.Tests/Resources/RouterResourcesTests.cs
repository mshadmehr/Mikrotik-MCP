using MikroTik.Mcp.Resources;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api;
using MikroTik.RouterOs.Api.Commands;
using NSubstitute;

namespace MikroTik.Mcp.Tests.Resources;

public class RouterResourcesTests
{
    private readonly IRouterManager _routerManager = Substitute.For<IRouterManager>();
    private readonly IRouterOsApiClient _client = Substitute.For<IRouterOsApiClient>();

    public RouterResourcesTests()
    {
        _routerManager.GetDefaultClient().Returns(_client);
        _routerManager.GetClient(Arg.Any<string>()).Returns(_client);
    }

    [Fact]
    public async Task GetIdentity_Returns_Name_When_Data_Exists()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string> { ["name"] = "OfficeRouter" }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RouterResources.GetIdentity(_routerManager, "main");

        Assert.Contains("OfficeRouter", output);
    }

    [Fact]
    public async Task GetIdentity_Returns_Unknown_On_Empty_Result()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await RouterResources.GetIdentity(_routerManager, "main");

        Assert.Equal("Unknown", output);
    }

    [Fact]
    public async Task GetIdentity_Uses_GetClient_With_Router_Name()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string> { ["name"] = "Router1" }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        await RouterResources.GetIdentity(_routerManager, "office");

        _routerManager.Received(1).GetClient("office");
    }

    [Fact]
    public async Task GetSystemResource_Returns_Resource_Info()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["uptime"] = "5d10h",
                ["version"] = "7.21",
                ["cpu-load"] = "12",
                ["free-memory"] = "64000000",
                ["total-memory"] = "128000000"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RouterResources.GetSystemResource(_routerManager, "main");

        Assert.Contains("System Resource", output);
        Assert.Contains("7.21", output);
        Assert.Contains("5d10h", output);
    }

    [Fact]
    public async Task GetSystemResource_Returns_NoData_On_Empty_Result()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await RouterResources.GetSystemResource(_routerManager, "main");

        Assert.Equal("No data.", output);
    }

    [Fact]
    public async Task GetInterfaces_Returns_Formatted_Table()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "ether1",
                ["type"] = "ether",
                ["running"] = "true",
                ["disabled"] = "false",
                ["mtu"] = "1500",
                ["mac-address"] = "AA:BB:CC:DD:EE:01",
                ["comment"] = "WAN"
            },
            new Dictionary<string, string>
            {
                ["name"] = "ether2",
                ["type"] = "ether",
                ["running"] = "true",
                ["disabled"] = "false",
                ["mtu"] = "1500",
                ["mac-address"] = "AA:BB:CC:DD:EE:02",
                ["comment"] = "LAN"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RouterResources.GetInterfaces(_routerManager, "main");

        Assert.Contains("Interfaces", output);
        Assert.Contains("ether1", output);
        Assert.Contains("ether2", output);
        Assert.Contains("2 total", output);
    }

    [Fact]
    public async Task GetInterfaces_Returns_None_On_Empty_Result()
    {
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>())
            .Returns(ApiCommandResult.Success());

        var output = await RouterResources.GetInterfaces(_routerManager, "main");

        Assert.Contains("(none)", output);
    }

    [Fact]
    public async Task GetIpAddresses_Returns_Formatted_Table()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["address"] = "192.168.1.1/24",
                ["network"] = "192.168.1.0",
                ["interface"] = "ether1",
                ["disabled"] = "false",
                ["comment"] = ""
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RouterResources.GetIpAddresses(_routerManager, "main");

        Assert.Contains("IP Addresses", output);
        Assert.Contains("192.168.1.1/24", output);
    }

    [Fact]
    public async Task GetRoutes_Returns_Formatted_Table()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["dst-address"] = "0.0.0.0/0",
                ["gateway"] = "10.0.0.1",
                ["distance"] = "1",
                ["routing-table"] = "main",
                ["active"] = "true",
                ["static"] = "true"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RouterResources.GetRoutes(_routerManager, "main");

        Assert.Contains("Routes", output);
        Assert.Contains("0.0.0.0/0", output);
        Assert.Contains("10.0.0.1", output);
    }

    [Fact]
    public async Task GetFirewallFilter_Returns_Formatted_Table()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["chain"] = "input",
                ["action"] = "accept",
                ["src-address"] = "",
                ["dst-address"] = "",
                ["protocol"] = "tcp",
                ["dst-port"] = "22",
                ["disabled"] = "false",
                ["comment"] = "Allow SSH"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RouterResources.GetFirewallFilter(_routerManager, "main");

        Assert.Contains("Firewall Filter Rules", output);
        Assert.Contains("input", output);
        Assert.Contains("accept", output);
    }

    [Fact]
    public async Task GetFirewallNat_Returns_Formatted_Table()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["chain"] = "srcnat",
                ["action"] = "masquerade",
                ["src-address"] = "",
                ["dst-address"] = "",
                ["to-addresses"] = "",
                ["to-ports"] = "",
                ["disabled"] = "false",
                ["comment"] = "NAT"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RouterResources.GetFirewallNat(_routerManager, "main");

        Assert.Contains("NAT Rules", output);
        Assert.Contains("masquerade", output);
    }

    [Fact]
    public async Task GetDhcpLeases_Returns_Formatted_Table()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["address"] = "192.168.1.100",
                ["mac-address"] = "AA:BB:CC:DD:EE:FF",
                ["host-name"] = "laptop",
                ["server"] = "dhcp1",
                ["status"] = "bound",
                ["expires-after"] = "12h30m"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RouterResources.GetDhcpLeases(_routerManager, "main");

        Assert.Contains("DHCP Leases", output);
        Assert.Contains("192.168.1.100", output);
        Assert.Contains("laptop", output);
    }

    [Fact]
    public async Task GetDnsStatic_Returns_Formatted_Table()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "server.local",
                ["address"] = "192.168.1.10",
                ["ttl"] = "1d",
                ["disabled"] = "false",
                ["comment"] = ""
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RouterResources.GetDnsStatic(_routerManager, "main");

        Assert.Contains("Static DNS Entries", output);
        Assert.Contains("server.local", output);
    }

    [Fact]
    public async Task GetArp_Returns_Formatted_Table()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["address"] = "192.168.1.50",
                ["mac-address"] = "11:22:33:44:55:66",
                ["interface"] = "bridge1",
                ["dynamic"] = "true",
                ["complete"] = "true"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RouterResources.GetArp(_routerManager, "main");

        Assert.Contains("ARP Table", output);
        Assert.Contains("192.168.1.50", output);
        Assert.Contains("11:22:33:44:55:66", output);
    }

    [Fact]
    public async Task GetLog_Returns_Formatted_Table()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["time"] = "jan/01 12:00:00",
                ["topics"] = "system,info",
                ["message"] = "router rebooted"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RouterResources.GetLog(_routerManager, "main");

        Assert.Contains("System Log", output);
        Assert.Contains("router rebooted", output);
    }

    [Fact]
    public async Task GetLog_Limits_To_Last_50_Entries()
    {
        var rows = new List<Dictionary<string, string>>();
        for (var i = 0; i < 100; i++)
        {
            rows.Add(new Dictionary<string, string>
            {
                ["time"] = $"jan/01 {i:D2}:00:00",
                ["topics"] = "system,info",
                ["message"] = $"log entry {i}"
            });
        }
        var result = ApiCommandResult.SuccessWithRows(rows);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RouterResources.GetLog(_routerManager, "main");

        Assert.Contains("50 total", output);
        // Should contain the last entries (50-99), not the first ones (0-49)
        Assert.Contains("log entry 99", output);
        Assert.Contains("log entry 50", output);
        Assert.DoesNotContain("log entry 49", output);
        Assert.DoesNotContain("log entry 0", output);
    }

    [Fact]
    public async Task GetFirewallRaw_Returns_Formatted_Table()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["chain"] = "prerouting",
                ["action"] = "notrack",
                ["protocol"] = "udp",
                ["dst-port"] = "53",
                ["disabled"] = "false",
                ["comment"] = "Bypass conntrack for DNS"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RouterResources.GetFirewallRaw(_routerManager, "main");

        Assert.Contains("Firewall Raw Rules", output);
        Assert.Contains("notrack", output);
        Assert.Contains("53", output);
    }

    [Fact]
    public async Task GetFirewallMangle_Returns_Formatted_Table()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["chain"] = "prerouting",
                ["action"] = "mark-connection",
                ["src-address"] = "192.168.1.0/24",
                ["dst-address"] = "",
                ["protocol"] = "tcp",
                ["dst-port"] = "80",
                ["new-connection-mark"] = "http-conn",
                ["new-packet-mark"] = "",
                ["new-routing-mark"] = "",
                ["disabled"] = "false",
                ["comment"] = "Mark HTTP"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RouterResources.GetFirewallMangle(_routerManager, "main");

        Assert.Contains("Firewall Mangle Rules", output);
        Assert.Contains("prerouting", output);
        Assert.Contains("mark-connection", output);
        Assert.Contains("http-conn", output);
    }

    [Fact]
    public async Task GetFirewallAddressList_Returns_Formatted_Table()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["list"] = "blocked",
                ["address"] = "10.0.0.5",
                ["timeout"] = "1d",
                ["dynamic"] = "false",
                ["disabled"] = "false",
                ["comment"] = "Bad actor"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RouterResources.GetFirewallAddressList(_routerManager, "main");

        Assert.Contains("Firewall Address List", output);
        Assert.Contains("blocked", output);
        Assert.Contains("10.0.0.5", output);
    }

    [Fact]
    public async Task GetRoutingTables_Returns_Formatted_Table()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "main",
                ["fib"] = "true"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RouterResources.GetRoutingTables(_routerManager, "main");

        Assert.Contains("Routing Tables", output);
        Assert.Contains("main", output);
    }

    [Fact]
    public async Task GetRoutingRules_Returns_Formatted_Table()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["dst-address"] = "10.10.0.0/16",
                ["src-address"] = "",
                ["routing-mark"] = "vpn",
                ["action"] = "lookup-only-in-table",
                ["table"] = "vpn-table",
                ["disabled"] = "false",
                ["comment"] = "VPN routing"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RouterResources.GetRoutingRules(_routerManager, "main");

        Assert.Contains("Routing Rules", output);
        Assert.Contains("10.10.0.0/16", output);
        Assert.Contains("lookup-only-in-table", output);
        Assert.Contains("vpn-table", output);
    }

    [Fact]
    public async Task GetFiles_Returns_Formatted_Table()
    {
        var result = ApiCommandResult.SuccessWithRows([
            new Dictionary<string, string>
            {
                ["name"] = "backup-20250101.rsc",
                ["type"] = ".rsc file",
                ["size"] = "4096",
                ["creation-time"] = "jan/01/2025 10:00:00"
            }
        ]);
        _client.ExecuteAsync(Arg.Any<ApiCommand>(), Arg.Any<CancellationToken>()).Returns(result);

        var output = await RouterResources.GetFiles(_routerManager, "main");

        Assert.Contains("Files", output);
        Assert.Contains("backup-20250101.rsc", output);
        Assert.Contains("4096", output);
    }
}
