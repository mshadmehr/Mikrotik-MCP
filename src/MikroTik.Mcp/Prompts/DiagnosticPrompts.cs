using System.ComponentModel;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Prompts;

[McpServerPromptType]
public sealed class DiagnosticPrompts
{
    [McpServerPrompt, Description("Guided network connectivity diagnostic workflow")]
    public static string DiagnoseConnectivity(
        [Description("The host having connectivity issues")] string targetHost,
        [Description("Router identifier (optional)")] string? router = null)
    {
        var routerRef = router ?? "the default router";
        return $"""
            I need to diagnose connectivity issues to {targetHost} on {routerRef}.
            Please help me by:
            1. Check the router's interfaces status (any interfaces down?)
            2. Check the routing table for a route to {targetHost}
            3. Ping {targetHost} from the router
            4. If ping fails, traceroute to {targetHost}
            5. Check firewall rules that might block traffic
            6. Check ARP table for the target or gateway
            7. Provide a summary of findings and recommendations
            """;
    }

    [McpServerPrompt, Description("Basic security configuration review")]
    public static string SecurityAudit(
        [Description("Router identifier (optional)")] string? router = null)
    {
        var routerRef = router ?? "the default router";
        return $"""
            Please perform a basic security audit on {routerRef}:
            1. Check which services are enabled (use ExecuteCommand with /ip/service/print)
            2. Check if there are any users with empty passwords
            3. Review firewall filter rules for common security issues
            4. Check if DNS allows remote requests
            5. Check active user sessions for unauthorized access
            6. Review the system log for any security-related events
            7. Provide a summary with security recommendations
            """;
    }

    [McpServerPrompt, Description("Guided basic firewall setup for a router")]
    public static string ConfigureBasicFirewall(
        [Description("WAN interface name (e.g., ether1)")] string wanInterface,
        [Description("LAN subnet (e.g., 192.168.88.0/24)")] string lanSubnet,
        [Description("Router identifier (optional)")] string? router = null)
    {
        var routerRef = router ?? "the default router";
        return $"""
            Please configure a basic firewall on {routerRef} with WAN interface '{wanInterface}' and LAN subnet '{lanSubnet}'.
            Follow these steps:
            1. Add input chain rules:
               - Accept established,related connections
               - Accept ICMP
               - Drop all other input from WAN interface
            2. Add forward chain rules:
               - Accept established,related connections
               - Accept new connections from LAN to WAN
               - Drop all other forward from WAN
            3. Add NAT masquerade rule:
               - srcnat chain, masquerade action, out-interface={wanInterface}
            4. List all created rules to verify
            5. Provide a summary of the firewall configuration
            """;
    }
}
