using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Resources;

[McpServerResourceType]
public sealed class RouterResources
{
    [McpServerResource(UriTemplate = "mikrotik://{router}/identity", Name = "Router Identity", MimeType = "text/plain"),
     Description("Get router identity")]
    public static async Task<string> GetIdentity(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/system/identity/print");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        if (result.Count == 0) return "Unknown";
        return ResponseFormatter.FormatSingle(result[0], "Router Identity");
    }

    [McpServerResource(UriTemplate = "mikrotik://{router}/system/resource", Name = "System Resource", MimeType = "text/plain"),
     Description("Get system resource information")]
    public static async Task<string> GetSystemResource(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/system/resource/print");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        if (result.Count == 0) return "No data.";
        return ResponseFormatter.FormatSingle(result[0], "System Resource");
    }

    [McpServerResource(UriTemplate = "mikrotik://{router}/interfaces", Name = "Interfaces", MimeType = "text/plain"),
     Description("List all interfaces")]
    public static async Task<string> GetInterfaces(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/interface/print")
            .PropList("name", "type", "running", "disabled", "mtu", "mac-address", "comment");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        return ResponseFormatter.FormatTable(result.ToList(), "Interfaces");
    }

    [McpServerResource(UriTemplate = "mikrotik://{router}/ip/addresses", Name = "IP Addresses", MimeType = "text/plain"),
     Description("List all IP addresses")]
    public static async Task<string> GetIpAddresses(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/ip/address/print")
            .PropList("address", "network", "interface", "disabled", "comment");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        return ResponseFormatter.FormatTable(result.ToList(), "IP Addresses");
    }

    [McpServerResource(UriTemplate = "mikrotik://{router}/ip/routes", Name = "Routes", MimeType = "text/plain"),
     Description("List routing table")]
    public static async Task<string> GetRoutes(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/ip/route/print")
            .PropList("dst-address", "gateway", "distance", "routing-table", "active", "static");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        return ResponseFormatter.FormatTable(result.ToList(), "Routes");
    }

    [McpServerResource(UriTemplate = "mikrotik://{router}/firewall/filter", Name = "Firewall Filter", MimeType = "text/plain"),
     Description("List firewall filter rules")]
    public static async Task<string> GetFirewallFilter(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/ip/firewall/filter/print")
            .PropList("chain", "action", "src-address", "dst-address", "protocol", "dst-port", "disabled", "comment");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        return ResponseFormatter.FormatTable(result.ToList(), "Firewall Filter Rules");
    }

    [McpServerResource(UriTemplate = "mikrotik://{router}/firewall/nat", Name = "Firewall NAT", MimeType = "text/plain"),
     Description("List NAT rules")]
    public static async Task<string> GetFirewallNat(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/ip/firewall/nat/print")
            .PropList("chain", "action", "src-address", "dst-address", "to-addresses", "to-ports", "disabled", "comment");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        return ResponseFormatter.FormatTable(result.ToList(), "NAT Rules");
    }

    [McpServerResource(UriTemplate = "mikrotik://{router}/dhcp/leases", Name = "DHCP Leases", MimeType = "text/plain"),
     Description("List DHCP leases")]
    public static async Task<string> GetDhcpLeases(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/ip/dhcp-server/lease/print")
            .PropList("address", "mac-address", "host-name", "server", "status", "expires-after");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        return ResponseFormatter.FormatTable(result.ToList(), "DHCP Leases");
    }

    [McpServerResource(UriTemplate = "mikrotik://{router}/dns/static", Name = "DNS Static", MimeType = "text/plain"),
     Description("List static DNS entries")]
    public static async Task<string> GetDnsStatic(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/ip/dns/static/print")
            .PropList("name", "address", "ttl", "disabled", "comment");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        return ResponseFormatter.FormatTable(result.ToList(), "Static DNS Entries");
    }

    [McpServerResource(UriTemplate = "mikrotik://{router}/arp", Name = "ARP Table", MimeType = "text/plain"),
     Description("List ARP table")]
    public static async Task<string> GetArp(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/ip/arp/print")
            .PropList("address", "mac-address", "interface", "dynamic", "complete");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        return ResponseFormatter.FormatTable(result.ToList(), "ARP Table");
    }

    [McpServerResource(UriTemplate = "mikrotik://{router}/log", Name = "System Log", MimeType = "text/plain"),
     Description("Get recent log entries")]
    public static async Task<string> GetLog(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/log/print")
            .PropList("time", "topics", "message");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        var items = result.ToList();
        if (items.Count > 50) items = items.Skip(items.Count - 50).ToList();
        return ResponseFormatter.FormatTable(items, "System Log (last 50 entries)");
    }

    [McpServerResource(UriTemplate = "mikrotik://{router}/firewall/raw", Name = "Firewall Raw", MimeType = "text/plain"),
     Description("List firewall raw rules (pre-connection tracking)")]
    public static async Task<string> GetFirewallRaw(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/ip/firewall/raw/print")
            .PropList("chain", "action", "src-address", "dst-address", "protocol", "dst-port", "disabled", "comment");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        return ResponseFormatter.FormatTable(result.ToList(), "Firewall Raw Rules");
    }

    [McpServerResource(UriTemplate = "mikrotik://{router}/firewall/mangle", Name = "Firewall Mangle", MimeType = "text/plain"),
     Description("List firewall mangle rules")]
    public static async Task<string> GetFirewallMangle(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/ip/firewall/mangle/print")
            .PropList("chain", "action", "src-address", "dst-address", "protocol", "dst-port", "new-connection-mark", "new-packet-mark", "new-routing-mark", "disabled", "comment");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        return ResponseFormatter.FormatTable(result.ToList(), "Firewall Mangle Rules");
    }

    [McpServerResource(UriTemplate = "mikrotik://{router}/firewall/address-list", Name = "Firewall Address List", MimeType = "text/plain"),
     Description("List firewall address list entries")]
    public static async Task<string> GetFirewallAddressList(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/ip/firewall/address-list/print")
            .PropList("list", "address", "timeout", "dynamic", "disabled", "comment");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        return ResponseFormatter.FormatTable(result.ToList(), "Firewall Address List");
    }

    [McpServerResource(UriTemplate = "mikrotik://{router}/routing/tables", Name = "Routing Tables", MimeType = "text/plain"),
     Description("List routing tables")]
    public static async Task<string> GetRoutingTables(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/routing/table/print")
            .PropList("name", "fib");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        return ResponseFormatter.FormatTable(result.ToList(), "Routing Tables");
    }

    [McpServerResource(UriTemplate = "mikrotik://{router}/routing/rules", Name = "Routing Rules", MimeType = "text/plain"),
     Description("List routing rules")]
    public static async Task<string> GetRoutingRules(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/routing/rule/print")
            .PropList("dst-address", "src-address", "routing-mark", "action", "table", "disabled", "comment");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        return ResponseFormatter.FormatTable(result.ToList(), "Routing Rules");
    }

    [McpServerResource(UriTemplate = "mikrotik://{router}/files", Name = "Files", MimeType = "text/plain"),
     Description("List files")]
    public static async Task<string> GetFiles(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/file/print")
            .PropList("name", "type", "size", "creation-time");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        return ResponseFormatter.FormatTable(result.ToList(), "Files");
    }

    // --- BGP Resources ---

    [McpServerResource(UriTemplate = "mikrotik://{router}/routing/bgp/instances", Name = "BGP Instances", MimeType = "text/plain"),
     Description("List BGP instances")]
    public static async Task<string> GetBgpInstances(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/routing/bgp/instance/print")
            .PropList("name", "as", "router-id", "routing-table", "vrf", "disabled");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        return ResponseFormatter.FormatTable(result.ToList(), "BGP Instances");
    }

    [McpServerResource(UriTemplate = "mikrotik://{router}/routing/bgp/connections", Name = "BGP Connections", MimeType = "text/plain"),
     Description("List BGP connections")]
    public static async Task<string> GetBgpConnections(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/routing/bgp/connection/print")
            .PropList("name", "remote.address", "remote.as", "local.role", "connect", "listen", "instance", "disabled");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        return ResponseFormatter.FormatTable(result.ToList(), "BGP Connections");
    }

    [McpServerResource(UriTemplate = "mikrotik://{router}/routing/bgp/sessions", Name = "BGP Sessions", MimeType = "text/plain"),
     Description("List active BGP sessions")]
    public static async Task<string> GetBgpSessions(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/routing/bgp/session/print");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        return ResponseFormatter.FormatTable(result.ToList(), "BGP Sessions");
    }

    [McpServerResource(UriTemplate = "mikrotik://{router}/routing/bgp/templates", Name = "BGP Templates", MimeType = "text/plain"),
     Description("List BGP templates")]
    public static async Task<string> GetBgpTemplates(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/routing/bgp/template/print")
            .PropList("name", "afi", "as", "hold-time", "nexthop-choice", "output.redistribute", "disabled");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        return ResponseFormatter.FormatTable(result.ToList(), "BGP Templates");
    }

    // --- OSPF Resources ---

    [McpServerResource(UriTemplate = "mikrotik://{router}/routing/ospf/instances", Name = "OSPF Instances", MimeType = "text/plain"),
     Description("List OSPF instances")]
    public static async Task<string> GetOspfInstances(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/routing/ospf/instance/print")
            .PropList("name", "version", "router-id", "vrf", "redistribute", "originate-default", "disabled");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        return ResponseFormatter.FormatTable(result.ToList(), "OSPF Instances");
    }

    [McpServerResource(UriTemplate = "mikrotik://{router}/routing/ospf/areas", Name = "OSPF Areas", MimeType = "text/plain"),
     Description("List OSPF areas")]
    public static async Task<string> GetOspfAreas(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/routing/ospf/area/print")
            .PropList("name", "area-id", "instance", "type", "disabled");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        return ResponseFormatter.FormatTable(result.ToList(), "OSPF Areas");
    }

    [McpServerResource(UriTemplate = "mikrotik://{router}/routing/ospf/interfaces", Name = "OSPF Interfaces", MimeType = "text/plain"),
     Description("List active OSPF interfaces")]
    public static async Task<string> GetOspfInterfaces(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/routing/ospf/interface/print");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        return ResponseFormatter.FormatTable(result.ToList(), "OSPF Interfaces");
    }

    [McpServerResource(UriTemplate = "mikrotik://{router}/routing/ospf/neighbors", Name = "OSPF Neighbors", MimeType = "text/plain"),
     Description("List OSPF neighbors")]
    public static async Task<string> GetOspfNeighbors(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/routing/ospf/neighbor/print")
            .PropList("address", "router-id", "instance", "area", "state", "adjacency", "priority");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        return ResponseFormatter.FormatTable(result.ToList(), "OSPF Neighbors");
    }

    [McpServerResource(UriTemplate = "mikrotik://{router}/routing/ospf/lsa", Name = "OSPF LSA", MimeType = "text/plain"),
     Description("List OSPF LSA database")]
    public static async Task<string> GetOspfLsa(
        IRouterManager routerManager,
        string router)
    {
        var client = routerManager.GetClient(router);
        var command = new ApiCommand("/routing/ospf/lsa/print")
            .PropList("type", "id", "originator", "area", "instance", "age", "sequence", "self-originated");
        var result = await client.ExecuteAsync(command).ConfigureAwait(false);
        return ResponseFormatter.FormatTable(result.ToList(), "OSPF LSA Database");
    }
}
