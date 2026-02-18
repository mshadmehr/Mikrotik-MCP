using MikroTik.Mcp.Resources;

namespace MikroTik.Mcp.Tests.Integration;

[Collection("RouterOS")]
[Trait("Category", "Integration")]
public class ResourcesIntegrationTests(RouterOsFixture fixture)
{
    [Fact]
    public async Task GetIdentity_Returns_Router_Name()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetIdentity(rm, "test");
        Assert.Contains("MikroTik", output);
    }

    [Fact]
    public async Task GetSystemResource_Returns_Data()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetSystemResource(rm, "test");
        Assert.DoesNotContain("No data", output);
    }

    [Fact]
    public async Task GetInterfaces_Returns_Table()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetInterfaces(rm, "test");
        Assert.Contains("Interfaces", output);
    }

    [Fact]
    public async Task GetIpAddresses_Returns_Table()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetIpAddresses(rm, "test");
        Assert.Contains("IP Addresses", output);
    }

    [Fact]
    public async Task GetRoutes_Returns_Table()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetRoutes(rm, "test");
        Assert.Contains("Routes", output);
    }

    [Fact]
    public async Task GetFirewallFilter_Returns_Table()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetFirewallFilter(rm, "test");
        Assert.Contains("Firewall Filter Rules", output);
    }

    [Fact]
    public async Task GetFirewallNat_Returns_Table()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetFirewallNat(rm, "test");
        Assert.Contains("NAT Rules", output);
    }

    [Fact]
    public async Task GetDhcpLeases_Returns_Table()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetDhcpLeases(rm, "test");
        Assert.Contains("DHCP Leases", output);
    }

    [Fact]
    public async Task GetDnsStatic_Returns_Table()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetDnsStatic(rm, "test");
        Assert.Contains("Static DNS Entries", output);
    }

    [Fact]
    public async Task GetArp_Returns_Table()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetArp(rm, "test");
        Assert.Contains("ARP Table", output);
    }

    [Fact]
    public async Task GetLog_Returns_Table()
    {
        var rm = fixture.CreateRouterManager();
        var output = await RouterResources.GetLog(rm, "test");
        Assert.Contains("System Log", output);
    }
}
