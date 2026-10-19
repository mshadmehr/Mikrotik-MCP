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
            1. Check which services are enabled (use execute_command with command=/ip/service/print)
            2. List the users (list_users) and check for default or unexpected accounts, overly broad groups and accounts that need a stronger password
            3. Review firewall filter rules for common security issues
            4. Check if DNS allows remote requests
            5. Check active user sessions for unauthorized access
            6. Review the system log for any security-related events
            7. Provide a summary with security recommendations
            """;
    }

    [McpServerPrompt, Description("Guided routing protocol diagnostic workflow for BGP or OSPF")]
    public static string DiagnoseRouting(
        [Description("Routing protocol to diagnose (bgp or ospf)")] string protocol,
        [Description("Router identifier (optional)")] string? router = null)
    {
        var routerRef = router ?? "the default router";
        var protocolUpper = protocol.ToUpperInvariant();
        return protocolUpper switch
        {
            "BGP" => $"""
                I need to diagnose BGP routing issues on {routerRef}.
                Please help me by:
                1. Check the BGP instance configuration (list_bgp_instances)
                2. Check BGP connection configuration (list_bgp_connections)
                3. Check BGP session status and adjacency states (list_bgp_sessions)
                4. Review the routing table for BGP-learned routes
                5. Check interface status on BGP-enabled interfaces
                6. Review BGP-specific log entries for errors
                7. Check session states, hold time, AS path issues
                8. If RPKI is configured, check RPKI server status (list_bgp_rpki)
                9. Provide a summary of findings and recommendations
                """,
            "OSPF" => $"""
                I need to diagnose OSPF routing issues on {routerRef}.
                Please help me by:
                1. Check the OSPF instance configuration (list_ospf_instances)
                2. Check OSPF area configuration (list_ospf_areas)
                3. Check OSPF neighbor status and adjacency states (list_ospf_neighbors)
                4. Review OSPF interface status (list_ospf_interfaces)
                5. Check the LSA database for anomalies (list_ospf_lsa)
                6. Review the routing table for OSPF-learned routes
                7. Check area configuration, DR/BDR election status
                8. Review OSPF-specific log entries for errors
                9. Provide a summary of findings and recommendations
                """,
            _ => $"""
                I need to diagnose {protocol} routing issues on {routerRef}.
                Please help me by:
                1. Check the {protocol} instance configuration
                2. Check {protocol} peer/neighbor status and adjacency states
                3. Review the routing table for {protocol}-learned routes
                4. Check interface status on {protocol}-enabled interfaces
                5. Review {protocol}-specific log entries for errors
                6. If BGP: check session states, hold time, AS path issues
                7. If OSPF: check area configuration, LSA database, DR/BDR election
                8. Provide a summary of findings and recommendations
                """
        };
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
