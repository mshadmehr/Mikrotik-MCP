using System.ComponentModel;
using MikroTik.Mcp.Helpers;
using MikroTik.Mcp.Services;
using MikroTik.RouterOs.Api.Commands;
using ModelContextProtocol.Server;

namespace MikroTik.Mcp.Resources;

[McpServerResourceType]
public sealed class RouterResources
{
    [McpServerResource(UriTemplate = "mikrotik://{router}/identity", Name = "Router Identity"),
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

    [McpServerResource(UriTemplate = "mikrotik://{router}/system/resource", Name = "System Resource"),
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

    [McpServerResource(UriTemplate = "mikrotik://{router}/interfaces", Name = "Interfaces"),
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

    [McpServerResource(UriTemplate = "mikrotik://{router}/ip/addresses", Name = "IP Addresses"),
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

    [McpServerResource(UriTemplate = "mikrotik://{router}/ip/routes", Name = "Routes"),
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

    [McpServerResource(UriTemplate = "mikrotik://{router}/firewall/filter", Name = "Firewall Filter"),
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

    [McpServerResource(UriTemplate = "mikrotik://{router}/firewall/nat", Name = "Firewall NAT"),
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

    [McpServerResource(UriTemplate = "mikrotik://{router}/dhcp/leases", Name = "DHCP Leases"),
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

    [McpServerResource(UriTemplate = "mikrotik://{router}/dns/static", Name = "DNS Static"),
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

    [McpServerResource(UriTemplate = "mikrotik://{router}/arp", Name = "ARP Table"),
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

    [McpServerResource(UriTemplate = "mikrotik://{router}/log", Name = "System Log"),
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
}
