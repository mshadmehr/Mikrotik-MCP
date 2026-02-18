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
}
