using MikroTik.Mcp.Prompts;

namespace MikroTik.Mcp.Tests.Prompts;

public class DiagnosticPromptsTests
{
    [Fact]
    public void DiagnoseConnectivity_Includes_TargetHost()
    {
        var output = DiagnosticPrompts.DiagnoseConnectivity("8.8.8.8");

        Assert.Contains("8.8.8.8", output);
    }

    [Fact]
    public void DiagnoseConnectivity_With_Router_Includes_Router_Name()
    {
        var output = DiagnosticPrompts.DiagnoseConnectivity("10.0.0.1", router: "office");

        Assert.Contains("office", output);
        Assert.Contains("10.0.0.1", output);
    }

    [Fact]
    public void DiagnoseConnectivity_Without_Router_Says_Default()
    {
        var output = DiagnosticPrompts.DiagnoseConnectivity("google.com");

        Assert.Contains("the default router", output);
    }

    [Fact]
    public void DiagnoseConnectivity_Includes_Diagnostic_Steps()
    {
        var output = DiagnosticPrompts.DiagnoseConnectivity("example.com");

        Assert.Contains("ping", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("traceroute", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("firewall", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SecurityAudit_Includes_Security_Keywords()
    {
        var output = DiagnosticPrompts.SecurityAudit();

        Assert.Contains("security", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("firewall", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("password", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SecurityAudit_With_Router_Includes_Router_Name()
    {
        var output = DiagnosticPrompts.SecurityAudit(router: "datacenter");

        Assert.Contains("datacenter", output);
    }

    [Fact]
    public void SecurityAudit_Without_Router_Says_Default()
    {
        var output = DiagnosticPrompts.SecurityAudit();

        Assert.Contains("the default router", output);
    }

    [Fact]
    public void ConfigureBasicFirewall_Includes_WanInterface()
    {
        var output = DiagnosticPrompts.ConfigureBasicFirewall("ether1", "192.168.88.0/24");

        Assert.Contains("ether1", output);
    }

    [Fact]
    public void ConfigureBasicFirewall_Includes_LanSubnet()
    {
        var output = DiagnosticPrompts.ConfigureBasicFirewall("ether1", "192.168.88.0/24");

        Assert.Contains("192.168.88.0/24", output);
    }

    [Fact]
    public void ConfigureBasicFirewall_With_Router_Includes_Router_Name()
    {
        var output = DiagnosticPrompts.ConfigureBasicFirewall("ether1", "10.0.0.0/24", router: "home");

        Assert.Contains("home", output);
    }

    [Fact]
    public void ConfigureBasicFirewall_Without_Router_Says_Default()
    {
        var output = DiagnosticPrompts.ConfigureBasicFirewall("ether1", "192.168.1.0/24");

        Assert.Contains("the default router", output);
    }

    [Fact]
    public void ConfigureBasicFirewall_Includes_Firewall_Concepts()
    {
        var output = DiagnosticPrompts.ConfigureBasicFirewall("ether1", "192.168.88.0/24");

        Assert.Contains("masquerade", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("NAT", output);
        Assert.Contains("input", output);
        Assert.Contains("forward", output);
    }

    // --- DiagnoseRouting ---

    [Fact]
    public void DiagnoseRouting_Bgp_Includes_Bgp_Steps()
    {
        var output = DiagnosticPrompts.DiagnoseRouting("bgp");

        Assert.Contains("BGP", output);
        Assert.Contains("list_bgp_instances", output);
        Assert.Contains("list_bgp_sessions", output);
        Assert.Contains("list_bgp_connections", output);
    }

    [Fact]
    public void DiagnoseRouting_Ospf_Includes_Ospf_Steps()
    {
        var output = DiagnosticPrompts.DiagnoseRouting("ospf");

        Assert.Contains("OSPF", output);
        Assert.Contains("list_ospf_instances", output);
        Assert.Contains("list_ospf_neighbors", output);
        Assert.Contains("list_ospf_areas", output);
        Assert.Contains("list_ospf_lsa", output);
    }

    [Fact]
    public void DiagnoseRouting_With_Router_Includes_Router_Name()
    {
        var output = DiagnosticPrompts.DiagnoseRouting("bgp", router: "core-router");

        Assert.Contains("core-router", output);
    }

    [Fact]
    public void DiagnoseRouting_Without_Router_Says_Default()
    {
        var output = DiagnosticPrompts.DiagnoseRouting("ospf");

        Assert.Contains("the default router", output);
    }

    [Fact]
    public void DiagnoseRouting_Unknown_Protocol_Returns_Generic()
    {
        var output = DiagnosticPrompts.DiagnoseRouting("rip");

        Assert.Contains("rip", output);
        Assert.Contains("instance configuration", output);
    }
}
