# MCP Tools Specification

This document specifies every MCP tool the server should expose, including parameter schemas,
RouterOS API commands used, and expected output format.

Each tool entry includes:
- **Tool name** and description (for the `[McpServerTool]` attribute)
- **Parameters** with types, descriptions, and whether required
- **RouterOS API command(s)** used internally
- **Output format** description

> **Status note (updated after the end-to-end run, docs/test-runs/20261019-1344-93afceb).** This document is the original
> design. The generated, authoritative list of all 141 tools (with read-only/destructive effect) is in the README, the
> resource list (26 URIs) is in `src/MikroTik.Mcp/Resources/RouterResources.cs`, and the prompts (4) in
> `Prompts/DiagnosticPrompts.cs`. Where this document and the implementation differ, the "Implementation notes" below
> and the README win. Argument names on the wire are **camelCase** (`useSsl`, `macAddress`, `maxLimit`), not the
> snake_case shown in some tables below.

## Conventions

- All tools accept an optional `router` parameter (string, nullable) to specify which router
  to target. When omitted, the default/first connected router is used.
- Tool names use `snake_case` per MCP naming conventions.
- All tools return formatted text (not raw JSON) unless the raw format is explicitly more useful.
- Destructive operations (remove, disable) include the item identifier in the confirmation response.

### Implementation notes (current behaviour)

- **Argument names** are camelCase; tool names are snake_case.
- **Errors**: every failure is text starting with `Error:` and the MCP result has `isError = true`. Missing/ill-typed
  arguments are reported by the SDK as `isError = true` with a generic message.
- **Ids**: `remove_*`, `set_*`, `enable_*`, `disable_*`, `move_*` require a non-empty id; empty/blank/null is rejected
  before anything is sent to the router.
- **TLS**: API-SSL certificates are validated by default (per router `ValidateCertificate`, `connect` argument
  `validateCertificate`); see the README, "TLS certificate validation".
- **Timeouts**: `ConnectionTimeoutMs` bounds connect+TLS+login; `CommandTimeoutMs` is an idle timeout per command (no
  reply for that long -> error and `/cancel`). Both are configurable.
- **Concurrency**: commands are tagged and multiplexed on one connection per router; tool calls may run in parallel.
- **Annotations**: tools carry `readOnlyHint` / `destructiveHint` / `idempotentHint` / `openWorldHint`.
- **Limits**: comments <= 1024 characters; `create_file` <= 32000 bytes; the API returns file contents only below
  4096 bytes; `ping` / `traceroute` `count` must be 1-100 (0 or a huge count would run unbounded); every `limit`
  parameter (`get_log`, `list_firewall_connections`) must be >= 1.
- **Blank values**: required text parameters (`set_identity` name, firewall `chain`) are rejected when empty or
  whitespace-only. An empty or blank `router` is the same as omitting it (default router).

---

## 1. Connection Management Tools

**File**: `ConnectionTools.cs`

### `connect`

Connect to a MikroTik router via the RouterOS API.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `host` | string | yes | Router IP address or hostname |
| `port` | int | no | API port (default: 8729 for SSL, 8728 for plain) |
| `username` | string | yes | Router username |
| `password` | string | yes | Router password |
| `use_ssl` | bool | no | Use API-SSL/TLS (default: true) |
| `validateCertificate` | bool | no | Validate the router's TLS certificate: trusted chain and matching host name (default: true). `false` accepts any certificate, e.g. a self-signed one. Ignored when `useSsl` is false |
| `name` | string | no | Friendly name for this connection |

**API**: TCP/TLS connection + `/login`
**Returns**: `Connected to <host>:<port> as '<name>'` (identity and version are not included; call `get_identity` /
`get_system_resource`). Fails fast with `Error: Failed to connect to <host>:<port>: <reason>` for wrong credentials,
refused/unreachable hosts, timeouts and TLS handshake failures. A rejected certificate fails before the login with
`Error: TLS certificate validation failed for <host>:<port>: <problems>. To fix it, ...` (problems: chain not trusted,
with the chain status such as `UntrustedRoot`; certificate does not match the host name; no certificate). A failed
connect registers nothing. Connections are keyed by host, port, TLS mode (verified TLS, unverified TLS or plain), user
and password.

### `disconnect`

Disconnect from a MikroTik router.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | yes | Router identifier (name or host) |

**API**: Close TCP connection
**Returns**: Confirmation message.

### `list_connections`

List all active router connections.

**Parameters**: None
**Returns**: Table of registered connections with identifier, host, port, SSL flag and state
(`Connected` / `NotConnected` for pre-configured routers that have not been used yet). The SSL column is `yes`,
`yes (certificate not verified)` (TLS with `ValidateCertificate=false`) or `no`.

---

## 2. System Tools

**File**: `SystemTools.cs`

### `get_identity`

Get the router's identity (name).

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/system/identity/print`
**Returns**: Router name.

### `set_identity`

Set the router's identity (name).

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | yes | New router name |
| `router` | string | no | Router identifier |

**API**: `/system/identity/set` with `=name=<value>`
**Returns**: Confirmation.

### `get_system_resource`

Get system resource information (CPU, memory, storage, uptime, version).

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/system/resource/print`
**Returns**: Formatted system info including: uptime, version, board-name, architecture,
CPU model, CPU count, CPU frequency, CPU load %, free memory, total memory, free HDD, total HDD.

### `get_routerboard_info`

Get RouterBOARD hardware information.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/system/routerboard/print`
**Returns**: Board model, serial number, firmware type, current/upgrade firmware versions.

### `get_system_health`

Get system health metrics (temperature, voltage, fan speed).

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/system/health/print`
**Returns**: Health metrics (varies by hardware: voltage, temperature, fan-speed, etc.).

### `get_clock`

Get the router's current date and time.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/system/clock/print`
**Returns**: Current date, time, and timezone.

### `reboot_router`

Reboot the router. **Destructive operation — the tool description should emphasize this.**

| Parameter | Type | Required | Description |
|---|---|---|---|
| `confirm` | bool | yes | Must be true to proceed |
| `router` | string | no | Router identifier |

**API**: `/system/reboot`
**Returns**: Confirmation that reboot was initiated.

---

## 3. Interface Tools

**File**: `InterfaceTools.cs`

### `list_interfaces`

List all interfaces on the router.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `type` | string | no | Filter by type (ether, bridge, vlan, wlan, etc.) |
| `running_only` | bool | no | Only show running interfaces (default: false) |
| `router` | string | no | Router identifier |

**API**: `/interface/print` with `.proplist=name,type,mtu,mac-address,running,disabled,comment`
Optional query: `?type=<type>`, `?running=true`
**Returns**: Table of interfaces.

### `get_interface`

Get detailed information for a specific interface.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | yes | Interface name |
| `router` | string | no | Router identifier |

**API**: `/interface/print` with `?name=<name>` and full proplist
**Returns**: All properties of the interface.

### `enable_interface`

Enable a disabled interface.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | yes | Interface name |
| `router` | string | no | Router identifier |

**API**: `/interface/enable` with `=.id=<name>`
**Returns**: Confirmation.

### `disable_interface`

Disable an interface. **Potentially disruptive — may disconnect the management session.**

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | yes | Interface name |
| `router` | string | no | Router identifier |

**API**: `/interface/disable` with `=.id=<name>`
**Returns**: Confirmation with warning if interface is the management interface.

### `set_interface_comment`

Set or update the comment on an interface.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | yes | Interface name |
| `comment` | string | yes | New comment text |
| `router` | string | no | Router identifier |

**API**: `/interface/set` with `=.id=<name>` and `=comment=<comment>`
**Returns**: Confirmation.

### `get_interface_traffic`

Get traffic statistics for an interface.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | yes | Interface name |
| `router` | string | no | Router identifier |

**API**: `/interface/print` with `?name=<name>` and `.proplist=name,tx-byte,rx-byte,tx-packet,rx-packet,tx-error,rx-error,tx-drop,rx-drop`
**Returns**: Traffic stats formatted with human-readable byte sizes.

---

## 4. IP Address Tools

**File**: `IpAddressTools.cs`

### `list_ip_addresses`

List all IP addresses configured on the router.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `interface` | string | no | Filter by interface name |
| `router` | string | no | Router identifier |

**API**: `/ip/address/print` with `.proplist=address,network,interface,disabled,comment`
Optional query: `?interface=<name>`
**Returns**: Table of IP addresses.

### `add_ip_address`

Add an IP address to an interface.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `address` | string | yes | IP address with prefix (e.g., "192.168.1.1/24") |
| `interface` | string | yes | Interface to add the address to |
| `comment` | string | no | Comment for the address |
| `disabled` | bool | no | Create in disabled state (default: false) |
| `router` | string | no | Router identifier |

**API**: `/ip/address/add` with `=address=`, `=interface=`, optional `=comment=`, `=disabled=`
**Returns**: Confirmation with the new item ID.

### `remove_ip_address`

Remove an IP address by its ID or address string.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Item ID (e.g., "*1") or the address string to find and remove |
| `router` | string | no | Router identifier |

**API**: `/ip/address/remove` with `=.id=<id>`
If `id` is not in `*N` format, first query `/ip/address/print` with `?address=<id>` to find the `.id`.
**Returns**: Confirmation.

### `set_ip_address`

Modify an existing IP address entry.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Item ID or current address to find |
| `address` | string | no | New address |
| `interface` | string | no | New interface |
| `comment` | string | no | New comment |
| `disabled` | bool | no | Enable/disable |
| `router` | string | no | Router identifier |

**API**: `/ip/address/set` with `=.id=<id>` and changed attributes
**Returns**: Confirmation.

---

## 5. Firewall Tools

**File**: `FirewallTools.cs`

### `list_firewall_filter_rules`

List firewall filter rules.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `chain` | string | no | Filter by chain (input, forward, output) |
| `router` | string | no | Router identifier |

**API**: `/ip/firewall/filter/print` with `.proplist=chain,action,src-address,dst-address,protocol,dst-port,in-interface,out-interface,comment,disabled,bytes,packets`
Optional query: `?chain=<chain>`
**Returns**: Numbered table of firewall rules.

### `add_firewall_filter_rule`

Add a firewall filter rule.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `chain` | string | yes | Chain (input, forward, output) |
| `action` | string | yes | Action (accept, drop, reject, log, etc.) |
| `src_address` | string | no | Source address/subnet |
| `dst_address` | string | no | Destination address/subnet |
| `protocol` | string | no | Protocol (tcp, udp, icmp, etc.) |
| `dst_port` | string | no | Destination port(s) |
| `src_port` | string | no | Source port(s) |
| `in_interface` | string | no | Input interface |
| `out_interface` | string | no | Output interface |
| `comment` | string | no | Rule comment |
| `disabled` | bool | no | Create disabled (default: false) |
| `place_before` | string | no | Place before this rule ID |
| `router` | string | no | Router identifier |

**API**: `/ip/firewall/filter/add` with corresponding attributes
**Returns**: Confirmation with new rule ID and position.

### `remove_firewall_filter_rule`

Remove a firewall filter rule.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Rule ID |
| `router` | string | no | Router identifier |

**API**: `/ip/firewall/filter/remove` with `=.id=<id>`
**Returns**: Confirmation.

### `enable_firewall_rule` / `disable_firewall_rule`

Enable or disable a firewall filter rule.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Rule ID |
| `router` | string | no | Router identifier |

**API**: `/ip/firewall/filter/enable` or `/ip/firewall/filter/disable` with `=.id=<id>`
**Returns**: Confirmation.

### `move_firewall_rule`

Move a firewall rule to a different position.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Rule ID to move |
| `destination` | string | no | Rule ID to place before (omit to move to end) |
| `router` | string | no | Router identifier |

**API**: `/ip/firewall/filter/move` with `=.id=<id>` and optional `=destination=<dest_id>`
**Returns**: Confirmation.

### `list_firewall_nat_rules`

List NAT rules.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `chain` | string | no | Filter by chain (srcnat, dstnat) |
| `router` | string | no | Router identifier |

**API**: `/ip/firewall/nat/print`
**Returns**: Numbered table of NAT rules.

### `add_firewall_nat_rule`

Add a NAT rule.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `chain` | string | yes | Chain (srcnat, dstnat) |
| `action` | string | yes | Action (masquerade, dst-nat, src-nat, etc.) |
| `src_address` | string | no | Source address |
| `dst_address` | string | no | Destination address |
| `protocol` | string | no | Protocol |
| `dst_port` | string | no | Destination port |
| `to_addresses` | string | no | NAT to-addresses |
| `to_ports` | string | no | NAT to-ports |
| `in_interface` | string | no | Input interface |
| `out_interface` | string | no | Output interface |
| `comment` | string | no | Comment |
| `router` | string | no | Router identifier |

**API**: `/ip/firewall/nat/add` with corresponding attributes
**Returns**: Confirmation with new rule ID.

### `remove_firewall_nat_rule`

Remove a NAT rule.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Rule ID |
| `router` | string | no | Router identifier |

**API**: `/ip/firewall/nat/remove`
**Returns**: Confirmation.

### `list_firewall_connections`

List active connection tracking entries.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `protocol` | string | no | Filter by protocol |
| `src_address` | string | no | Filter by source address |
| `dst_address` | string | no | Filter by destination address |
| `limit` | int | no | Max entries to return, at least 1 (default: 50) |
| `router` | string | no | Router identifier |

**API**: `/ip/firewall/connection/print` with queries and `.proplist`
**Returns**: Table of connections.

---

## 6. DHCP Tools

**File**: `DhcpTools.cs`

### `list_dhcp_leases`

List DHCP leases.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `server` | string | no | Filter by DHCP server name |
| `status` | string | no | Filter by status (bound, waiting, offered) |
| `router` | string | no | Router identifier |

**API**: `/ip/dhcp-server/lease/print` with `.proplist=address,mac-address,host-name,server,status,expires-after,comment`
**Returns**: Table of leases.

### `add_dhcp_lease`

Add a static DHCP lease.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `address` | string | yes | IP address to assign |
| `mac_address` | string | yes | Client MAC address |
| `server` | string | no | DHCP server name |
| `comment` | string | no | Comment |
| `router` | string | no | Router identifier |

**API**: `/ip/dhcp-server/lease/add`
**Returns**: Confirmation with lease ID.

### `remove_dhcp_lease`

Remove a DHCP lease.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Lease ID |
| `router` | string | no | Router identifier |

**API**: `/ip/dhcp-server/lease/remove`
**Returns**: Confirmation.

### `list_dhcp_servers`

List DHCP server configurations.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/ip/dhcp-server/print`
**Returns**: Table of DHCP servers.

### `list_dhcp_networks`

List DHCP network configurations.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/ip/dhcp-server/network/print`
**Returns**: Table of DHCP networks with gateway, DNS, domain settings.

---

## 7. DNS Tools

**File**: `DnsTools.cs`

### `get_dns_settings`

Get DNS resolver configuration.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/ip/dns/print`
**Returns**: DNS servers, cache settings, allow-remote-requests status.

### `set_dns_settings`

Configure DNS settings.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `servers` | string | no | Comma-separated DNS server IPs |
| `allow_remote_requests` | bool | no | Allow remote DNS requests |
| `cache_size` | int | no | DNS cache size in KiB |
| `router` | string | no | Router identifier |

**API**: `/ip/dns/set`
**Returns**: Confirmation.

### `list_dns_static`

List static DNS entries.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/ip/dns/static/print`
**Returns**: Table of static DNS entries.

### `add_dns_static`

Add a static DNS entry.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | yes | DNS name |
| `address` | string | yes | IP address |
| `ttl` | string | no | TTL value |
| `comment` | string | no | Comment |
| `router` | string | no | Router identifier |

**API**: `/ip/dns/static/add`
**Returns**: Confirmation.

### `remove_dns_static`

Remove a static DNS entry.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Entry ID |
| `router` | string | no | Router identifier |

**API**: `/ip/dns/static/remove`
**Returns**: Confirmation.

### `flush_dns_cache`

Clear the DNS cache.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/ip/dns/cache/flush`
**Returns**: Confirmation.

---

## 8. Routing Tools

**File**: `RoutingTools.cs`

### `list_routes`

List routing table entries.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `active_only` | bool | no | Only show active routes (default: false) |
| `static_only` | bool | no | Only show static routes (default: false) |
| `router` | string | no | Router identifier |

**API**: `/ip/route/print` with `.proplist=dst-address,gateway,distance,routing-table,scope,pref-src,active,disabled,static,comment`
**Returns**: Table of routes.

### `add_route`

Add a static route.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `dst_address` | string | yes | Destination network (e.g., "10.0.0.0/8") |
| `gateway` | string | yes | Gateway address or interface |
| `distance` | int | no | Administrative distance |
| `routing_table` | string | no | Routing table name (default: "main") |
| `comment` | string | no | Comment |
| `router` | string | no | Router identifier |

**API**: `/ip/route/add`
**Returns**: Confirmation with route ID.

### `remove_route`

Remove a static route.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Route ID |
| `router` | string | no | Router identifier |

**API**: `/ip/route/remove`
**Returns**: Confirmation.

---

## 9. ARP Tools

**File**: `ArpTools.cs`

### `list_arp`

List ARP table entries.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `interface` | string | no | Filter by interface |
| `router` | string | no | Router identifier |

**API**: `/ip/arp/print`
**Returns**: Table of ARP entries with address, MAC, interface, status.

### `add_arp_entry`

Add a static ARP entry.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `address` | string | yes | IP address |
| `mac_address` | string | yes | MAC address |
| `interface` | string | yes | Interface |
| `comment` | string | no | Comment |
| `router` | string | no | Router identifier |

**API**: `/ip/arp/add`
**Returns**: Confirmation.

---

## 10. Diagnostic Tools

**File**: `DiagnosticTools.cs`

### `ping`

Ping a host from the router.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `address` | string | yes | Target IP or hostname |
| `count` | int | no | Number of pings, 1-100 (default: 4) |
| `size` | int | no | Packet size |
| `interface` | string | no | Source interface |
| `router` | string | no | Router identifier |

**API**: `/tool/ping` with `=address=`, `=count=`, optional `=size=`, `=interface=`
This is a streaming command — it returns `!re` sentences until `count` is reached, then `!done`.
**Returns**: Ping results with RTT, TTL, and summary (sent, received, loss %).

### `traceroute`

Traceroute to a host from the router.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `address` | string | yes | Target IP or hostname |
| `timeout` | string | no | Timeout per hop |
| `count` | int | no | Packets per hop, 1-100 (default: 1) |
| `router` | string | no | Router identifier |

**API**: `/tool/traceroute` with `=address=`, optional `=timeout=`, `=count=`
Streaming command.
**Returns**: The last round, one row per hop: hop number, address, loss, sent, last/avg/best/worst/std-dev (ms), status.

---

## 11. Wireless/WiFi Tools

**File**: `WirelessTools.cs`

### `list_wifi_interfaces`

List WiFi interfaces.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/interface/wifi/print` (RouterOS 7.13+) or `/interface/wireless/print` (older)
**Returns**: Table of WiFi interfaces with SSID, band, frequency, mode, status.

### `list_wifi_clients`

List connected wireless clients.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `interface` | string | no | Filter by WiFi interface |
| `router` | string | no | Router identifier |

**API**: `/interface/wifi/registration-table/print` or `/interface/wireless/registration-table/print`
**Returns**: Table of connected clients with MAC, signal strength, TX/RX rate, uptime.

---

## 12. VPN Tools

**File**: `VpnTools.cs`

### `list_wireguard_peers`

List WireGuard peers.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `interface` | string | no | Filter by WireGuard interface |
| `router` | string | no | Router identifier |

**API**: `/interface/wireguard/peers/print`
**Returns**: Table of WireGuard peers with endpoint, allowed-address, last-handshake, TX/RX.

### `list_ipsec_peers`

List IPsec peers.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/ip/ipsec/peer/print`
**Returns**: Table of IPsec peers.

### `list_active_vpn_sessions`

List active PPP/L2TP/SSTP/PPTP sessions.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/ppp/active/print`
**Returns**: Table of active VPN sessions.

---

## 13. Bridge & VLAN Tools

**File**: `BridgeVlanTools.cs`

### `list_bridges`

List bridge interfaces.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/interface/bridge/print`
**Returns**: Table of bridges.

### `list_bridge_ports`

List ports assigned to bridges.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `bridge` | string | no | Filter by bridge name |
| `router` | string | no | Router identifier |

**API**: `/interface/bridge/port/print`
**Returns**: Table of bridge port assignments.

### `list_vlans`

List VLAN interfaces.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/interface/vlan/print`
**Returns**: Table of VLANs with VLAN ID, interface, name.

---

## 14. Queue Tools

**File**: `QueueTools.cs`

### `list_simple_queues`

List simple queues.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/queue/simple/print`
**Returns**: Table of queues with target, max-limit, burst, bytes, packets.

### `add_simple_queue`

Add a simple queue.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | yes | Queue name |
| `target` | string | yes | Target address/subnet |
| `maxLimit` | string | no | Max bandwidth (e.g., "10M/10M") |
| `burstLimit` | string | no | Burst limit (RouterOS also requires `burstThreshold` and `burstTime`) |
| `burstThreshold` | string | no | Burst threshold (e.g., "5M/5M") |
| `burstTime` | string | no | Burst time (e.g., "10s/10s") |
| `comment` | string | no | Comment |
| `router` | string | no | Router identifier |

**API**: `/queue/simple/add`
**Returns**: Confirmation.

---

## 15. User Tools

**File**: `UserTools.cs`

### `list_users`

List system users.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/user/print` with `.proplist=name,group,last-logged-in,disabled,comment`
**Returns**: Table of users.

### `list_active_users`

List currently active user sessions.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/user/active/print`
**Returns**: Table of active sessions with user, address, via (api/winbox/ssh/etc.), when.

---

## 16. Log Tools

**File**: `LogTools.cs`

### `get_log`

Get recent system log entries.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `topics` | string | no | Filter by topics (e.g., "system", "firewall", "dhcp") |
| `limit` | int | no | Max entries to return, at least 1 (default: 50) |
| `router` | string | no | Router identifier |

**API**: `/log/print`; the `topics` filter (all listed topics must be present, comma-separated) is applied on the client
because the API has no "contains" operator for list-valued properties.
**Returns**: The last `limit` entries with time, topics, and message.

---

## 17. Raw Command Tool

**File**: `RawCommandTools.cs`

### `execute_command`

Execute an arbitrary RouterOS API command. This is the escape hatch for any operation
not covered by the specific tools above.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `command` | string | yes | API command path (e.g., "/ip/service/print") |
| `attributes` | string | no | key=value items separated by newlines, or by a comma followed by the next `name=` (e.g., "address=1.2.3.4,interface=ether1"). Commas inside a value are kept ("dst-port=80,443"); a backslash before a comma forces a literal comma. Items without `name=` are an error |
| `query` | string | no | Query words starting with `?`, separated by newlines or commas (e.g., "?name=ether1,?type=ether") |
| `proplist` | string | no | Comma-separated properties to return (sent as `=.proplist=`) |
| `router` | string | no | Router identifier |

**API**: Constructs and sends the specified command with given attributes and queries.
**Returns**: Raw response data formatted as key-value pairs per result sentence.

---

## 18. MCP Resources

**File**: `RouterResources.cs`

Resources are read-only contextual data the AI agent can pull in. They use URI templates.

| URI Template | Description | API Command |
|---|---|---|
| `mikrotik://{router}/identity` | Router identity | `/system/identity/print` |
| `mikrotik://{router}/system/resource` | System resources | `/system/resource/print` |
| `mikrotik://{router}/interfaces` | Interface listing | `/interface/print` |
| `mikrotik://{router}/ip/addresses` | IP addresses | `/ip/address/print` |
| `mikrotik://{router}/ip/routes` | Routing table | `/ip/route/print` |
| `mikrotik://{router}/firewall/filter` | Firewall filter rules | `/ip/firewall/filter/print` |
| `mikrotik://{router}/firewall/nat` | NAT rules | `/ip/firewall/nat/print` |
| `mikrotik://{router}/dhcp/leases` | DHCP leases | `/ip/dhcp-server/lease/print` |
| `mikrotik://{router}/dns/static` | Static DNS entries | `/ip/dns/static/print` |
| `mikrotik://{router}/arp` | ARP table | `/ip/arp/print` |
| `mikrotik://{router}/log` | Recent log entries | `/log/print` |

---

## 19. MCP Prompts

**File**: `DiagnosticPrompts.cs`

### `diagnose_connectivity`

A guided network connectivity diagnostic workflow.

**Arguments**: `target_host` (the host having connectivity issues), `router` (optional)

**Returns messages**:
```
role: user
content: |
  I need to diagnose connectivity issues to {target_host} on router {router}.
  Please help me by:
  1. Check the router's interfaces status (any interfaces down?)
  2. Check the routing table for a route to {target_host}
  3. Ping {target_host} from the router
  4. If ping fails, traceroute to {target_host}
  5. Check firewall rules that might block traffic
  6. Check ARP table for the target or gateway
  7. Provide a summary of findings and recommendations
```

### `security_audit`

A basic security configuration review.

**Arguments**: `router` (optional)

**Returns messages**:
```
role: user
content: |
  Please perform a basic security audit on router {router}:
  1. Check which services are enabled (/ip/service/print)
  2. Check if there are any users with empty passwords
  3. Review firewall filter rules for common security issues
  4. Check if DNS allows remote requests
  5. Check active user sessions
  6. Review the system log for any security-related events
  7. Provide a summary with security recommendations
```

### `configure_basic_firewall`

Guided basic firewall setup.

**Arguments**: `wan_interface` (WAN interface name), `lan_subnet` (LAN subnet), `router` (optional)

**Returns messages** with a step-by-step firewall configuration template.

---

## 20. Firewall Raw Tools

**File**: `FirewallRawTools.cs`

Raw rules operate before connection tracking (conntrack). Useful for notrack, early drops, and bypassing stateful inspection.

### `list_firewall_raw_rules`

List firewall raw rules.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `chain` | string | no | Filter by chain (prerouting, output) |
| `router` | string | no | Router identifier |

**API**: `/ip/firewall/raw/print`
**Returns**: Table of raw rules with chain, action, addresses, protocol, ports, status, counters.

### `add_firewall_raw_rule`

Add a firewall raw rule.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `chain` | string | yes | Chain (prerouting, output) |
| `action` | string | yes | Action (accept, drop, notrack, jump, log, return) |
| `src_address` | string | no | Source address/subnet |
| `dst_address` | string | no | Destination address/subnet |
| `protocol` | string | no | Protocol (tcp, udp, icmp, etc.) |
| `dst_port` | string | no | Destination port(s) |
| `src_port` | string | no | Source port(s) |
| `in_interface` | string | no | Input interface |
| `out_interface` | string | no | Output interface |
| `comment` | string | no | Rule comment |
| `disabled` | bool | no | Create in disabled state (default: false) |
| `place_before` | string | no | Place before this rule ID |
| `router` | string | no | Router identifier |

**API**: `/ip/firewall/raw/add`
**Returns**: Confirmation with rule ID.

### `remove_firewall_raw_rule`

Remove a firewall raw rule.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Rule ID |
| `router` | string | no | Router identifier |

**API**: `/ip/firewall/raw/remove`
**Returns**: Confirmation.

### `enable_firewall_raw_rule` / `disable_firewall_raw_rule`

Enable or disable a firewall raw rule.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Rule ID |
| `router` | string | no | Router identifier |

**API**: `/ip/firewall/raw/enable` or `/ip/firewall/raw/disable`
**Returns**: Confirmation.

### `move_firewall_raw_rule`

Move a firewall raw rule to a different position.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Rule ID to move |
| `destination` | string | no | Rule ID to place before (omit to move to end) |
| `router` | string | no | Router identifier |

**API**: `/ip/firewall/raw/move`
**Returns**: Confirmation.

---

## 21. Firewall Mangle Tools

**File**: `FirewallMangleTools.cs`

### `list_firewall_mangle_rules`

List firewall mangle rules.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `chain` | string | no | Filter by chain (prerouting, input, forward, output, postrouting) |
| `router` | string | no | Router identifier |

**API**: `/ip/firewall/mangle/print` with `.proplist=.id,chain,action,src-address,dst-address,protocol,dst-port,new-connection-mark,new-packet-mark,new-routing-mark,passthrough,comment,disabled,bytes,packets`
Optional query: `?chain=<chain>`
**Returns**: Numbered table of mangle rules.

### `add_firewall_mangle_rule`

Add a firewall mangle rule.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `chain` | string | yes | Chain (prerouting, input, forward, output, postrouting) |
| `action` | string | yes | Action (accept, mark-connection, mark-packet, mark-routing, passthrough, log, jump, return, etc.) |
| `src_address` | string | no | Source address/subnet |
| `dst_address` | string | no | Destination address/subnet |
| `protocol` | string | no | Protocol (tcp, udp, icmp, etc.) |
| `dst_port` | string | no | Destination port(s) |
| `src_port` | string | no | Source port(s) |
| `in_interface` | string | no | Input interface |
| `out_interface` | string | no | Output interface |
| `connection_mark` | string | no | Match connection mark |
| `packet_mark` | string | no | Match packet mark |
| `routing_mark` | string | no | Match routing mark |
| `new_connection_mark` | string | no | Set new connection mark |
| `new_packet_mark` | string | no | Set new packet mark |
| `new_routing_mark` | string | no | Set new routing mark |
| `passthrough` | bool | no | Pass to next rule (default: true) |
| `comment` | string | no | Rule comment |
| `disabled` | bool | no | Create disabled (default: false) |
| `place_before` | string | no | Place before this rule ID |
| `router` | string | no | Router identifier |

**API**: `/ip/firewall/mangle/add` with corresponding attributes
**Returns**: Confirmation with new rule ID.

### `remove_firewall_mangle_rule`

Remove a firewall mangle rule.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Rule ID |
| `router` | string | no | Router identifier |

**API**: `/ip/firewall/mangle/remove` with `=.id=<id>`
**Returns**: Confirmation.

### `enable_firewall_mangle_rule` / `disable_firewall_mangle_rule`

Enable or disable a firewall mangle rule.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Rule ID |
| `router` | string | no | Router identifier |

**API**: `/ip/firewall/mangle/enable` or `/ip/firewall/mangle/disable` with `=.id=<id>`
**Returns**: Confirmation.

### `move_firewall_mangle_rule`

Move a firewall mangle rule to a different position.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Rule ID to move |
| `destination` | string | no | Rule ID to place before (omit to move to end) |
| `router` | string | no | Router identifier |

**API**: `/ip/firewall/mangle/move` with `=.id=<id>` and optional `=destination=<dest_id>`
**Returns**: Confirmation.

---

## 22. Firewall Address List Tools

**File**: `FirewallAddressListTools.cs`

### `list_firewall_address_list`

List firewall address list entries.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `list` | string | no | Filter by list name |
| `router` | string | no | Router identifier |

**API**: `/ip/firewall/address-list/print` with `.proplist=.id,list,address,timeout,creation-time,dynamic,disabled,comment`
Optional query: `?list=<name>`
**Returns**: Table of address list entries.

### `add_firewall_address_list_entry`

Add an entry to a firewall address list.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `list` | string | yes | Address list name |
| `address` | string | yes | IP address or subnet |
| `timeout` | string | no | Auto-remove timeout (e.g., "1d", "12h", "30m") |
| `comment` | string | no | Comment |
| `router` | string | no | Router identifier |

**API**: `/ip/firewall/address-list/add` with corresponding attributes
**Returns**: Confirmation with new entry ID.

### `remove_firewall_address_list_entry`

Remove an entry from a firewall address list.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Entry ID |
| `router` | string | no | Router identifier |

**API**: `/ip/firewall/address-list/remove` with `=.id=<id>`
**Returns**: Confirmation.

---

## 23. Routing Table & Rule Tools

**File**: `RoutingTableTools.cs`

### `list_routing_tables`

List routing tables.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/routing/table/print` with `.proplist=.id,name,fib`
**Returns**: Table of routing tables.

### `add_routing_table`

Add a routing table.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | yes | Table name |
| `fib` | bool | no | Create FIB for this table (default: true) |
| `comment` | string | no | Comment |
| `router` | string | no | Router identifier |

**API**: `/routing/table/add` with `=name=`, optional `=fib=`
**Returns**: Confirmation with new table ID.

### `remove_routing_table`

Remove a routing table.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Table ID |
| `router` | string | no | Router identifier |

**API**: `/routing/table/remove` with `=.id=<id>`
**Returns**: Confirmation.

### `list_routing_rules`

List routing rules.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/routing/rule/print` with `.proplist=.id,src-address,dst-address,routing-mark,action,table,disabled,comment`
**Returns**: Table of routing rules.

### `add_routing_rule`

Add a routing rule.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `action` | string | yes | Action (lookup, lookup-only-in-table, drop, unreachable) |
| `table` | string | no | Routing table to look up in |
| `src_address` | string | no | Source address/subnet |
| `dst_address` | string | no | Destination address/subnet |
| `routing_mark` | string | no | Match routing mark |
| `comment` | string | no | Comment |
| `router` | string | no | Router identifier |

**API**: `/routing/rule/add` with corresponding attributes
**Returns**: Confirmation with new rule ID.

### `remove_routing_rule`

Remove a routing rule.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Rule ID |
| `router` | string | no | Router identifier |

**API**: `/routing/rule/remove` with `=.id=<id>`
**Returns**: Confirmation.

---

## 24. File Management Tools

**File**: `FileTools.cs`

### `list_files`

List files on the router.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/file/print` with `.proplist=.id,name,type,size,creation-time`
**Returns**: Table of files with name, type, size, creation time.

### `get_file_contents`

Get the contents of a text file on the router.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | yes | File name |
| `router` | string | no | Router identifier |

**API**: `/file/print` with `?name=<name>` and `.proplist=name,contents`
**Returns**: File contents as text. Only works for text files.

### `create_file`

Create or overwrite a text file on the router.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | yes | File name |
| `contents` | string | yes | File contents |
| `router` | string | no | Router identifier |

**API**: `/file/set` with `=.id=<name>` and `=contents=<contents>` (file must exist first, created by writing content)
**Returns**: Confirmation.

### `remove_file`

Remove a file from the router.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | yes | File name or ID |
| `router` | string | no | Router identifier |

**API**: `/file/remove` with `=.id=<name>`
**Returns**: Confirmation.

### `fetch_url`

Download a file from a URL to the router.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `url` | string | yes | URL to download from |
| `dst_path` | string | no | Destination file name on router |
| `mode` | string | no | Transfer mode (http, https, ftp, tftp — default: http) |
| `router` | string | no | Router identifier |

**API**: `/tool/fetch` with `=url=`, optional `=dst-path=`, `=mode=`
**Returns**: Confirmation with downloaded file details (status, downloaded bytes, file name).

---

## 25. Export/Import Tools

**File**: `ExportImportTools.cs`

### `export_configuration`

Export router configuration.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `section` | string | no | Menu path to export (e.g., "ip/firewall", "interface"); runs `/<section>/export` |
| `showSensitive` | bool | no | Include sensitive data like passwords and keys (default: false) |
| `file` | string | no | Keep the export under this file name on the router (omit for a temporary file) |
| `router` | string | no | Router identifier |

**API**: `/export` or `/<section>/export` with `=file=<name>` and optional `=show-sensitive=`, then `/file/print` to read the
result. RouterOS cannot stream an export over the API.
- Without `file`: exports to a temporary file, returns the text if it is below 4096 bytes and deletes the file; larger
  exports stay on the router and the tool explains how to fetch them (`download_file`).
- With `file`: keeps the file and returns confirmation (plus the text when it fits).
**Returns**: Export text or file confirmation with size.

### `import_configuration`

Import configuration from a file on the router.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `file_name` | string | yes | File on router to import (upload text via create_file first, then import) |
| `router` | string | no | Router identifier |

**API**: `/import` with `=file-name=<name>`
**Returns**: Import result/confirmation.

---

## 26. FTP Client for Binary File Transfer

**File**: `FtpTools.cs` (tools), `src/MikroTik.RouterOs.Api/Ftp/` (API layer)

### `upload_file`

Upload a local file to the router via FTP.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `local_path` | string | yes | Local file path to upload |
| `remote_path` | string | yes | Destination file path on the router |
| `port` | int | no | FTP port (default: 21) |
| `router` | string | no | Router identifier |

**API**: FTP PUT to router's FTP server (same credentials as API connection)
**Returns**: Confirmation with uploaded file details.

### `download_file`

Download a file from the router via FTP to a local path.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `remote_path` | string | yes | Source file path on the router |
| `local_path` | string | yes | Local file path to save to |
| `port` | int | no | FTP port (default: 21) |
| `router` | string | no | Router identifier |

**API**: FTP GET from router's FTP server
**Returns**: Confirmation with downloaded file details.

### `list_ftp_files`

List files on the router via FTP directory listing.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `remote_path` | string | no | Remote directory path (default: "/") |
| `port` | int | no | FTP port (default: 21) |
| `router` | string | no | Router identifier |

**API**: FTP LIST on router's FTP server
**Returns**: List of files in the directory.

### `delete_ftp_file`

Delete a file on the router via FTP.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `remote_path` | string | yes | Remote file path to delete |
| `port` | int | no | FTP port (default: 21) |
| `router` | string | no | Router identifier |

**API**: FTP DELE on router's FTP server
**Returns**: Confirmation of deletion.

---

## 28. BGP Tools

**File**: `BgpTools.cs`

### `list_bgp_instances`

List BGP instances.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/routing/bgp/instance/print` with `.proplist=.id,name,as,router-id,routing-table,vrf,cluster-id,ignore-as-path-len,disabled`
**Returns**: Table of BGP instances.

### `add_bgp_instance`

Add a BGP instance.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | yes | Instance name |
| `as` | string | yes | BGP autonomous system number (0-4294967295) |
| `routerId` | string | no | Router ID (IP address or router-id instance name) |
| `routingTable` | string | no | Routing table name (default: main) |
| `vrf` | string | no | VRF name (default: main) |
| `clusterId` | string | no | Route reflector cluster ID |
| `ignoreAsPathLen` | bool | no | Ignore AS_PATH length in route selection |
| `comment` | string | no | Comment |
| `router` | string | no | Router identifier |

**API**: `/routing/bgp/instance/add`
**Returns**: Confirmation with new instance ID.

### `remove_bgp_instance`

Remove a BGP instance.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Instance ID |
| `router` | string | no | Router identifier |

**API**: `/routing/bgp/instance/remove`
**Returns**: Confirmation.

### `set_bgp_instance`

Modify an existing BGP instance.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Instance ID or name |
| `as` | string | no | BGP autonomous system number |
| `routerId` | string | no | Router ID |
| `routingTable` | string | no | Routing table name |
| `vrf` | string | no | VRF name |
| `clusterId` | string | no | Route reflector cluster ID |
| `ignoreAsPathLen` | bool | no | Ignore AS_PATH length |
| `comment` | string | no | Comment |
| `router` | string | no | Router identifier |

**API**: `/routing/bgp/instance/set`
**Returns**: Confirmation.

### `list_bgp_connections`

List BGP connections (outgoing and incoming templates).

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/routing/bgp/connection/print` with `.proplist=.id,name,remote.address,remote.as,remote.port,local.address,local.port,local.role,connect,listen,multihop,templates,instance,tcp-md5-key,disabled`
**Returns**: Table of BGP connections.

### `add_bgp_connection`

Add a BGP connection.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | yes | Connection name |
| `remoteAddress` | string | yes | Remote peer IP address |
| `remoteAs` | string | no | Remote AS number |
| `remotePort` | int | no | Remote port (default: 179) |
| `localAddress` | string | no | Local address |
| `localPort` | int | no | Local port (default: 179) |
| `localRole` | string | no | Local role (ebgp, ibgp, ebgp-customer, ebgp-peer, ebgp-provider, ebgp-rs, ebgp-rs-client, ibgp-rr) |
| `connect` | bool | no | Allow initiating connections (default: true) |
| `listen` | bool | no | Listen for incoming connections (default: true) |
| `multihop` | bool | no | Remote peer is more than one hop away |
| `templates` | string | no | Comma-separated template names to inherit from |
| `instance` | string | no | BGP instance name |
| `tcpMd5Key` | string | no | TCP MD5 authentication key |
| `disabled` | bool | no | Create disabled (default: false) |
| `comment` | string | no | Comment |
| `router` | string | no | Router identifier |

**API**: `/routing/bgp/connection/add`
**Returns**: Confirmation with new connection ID.

### `remove_bgp_connection`

Remove a BGP connection.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Connection ID |
| `router` | string | no | Router identifier |

**API**: `/routing/bgp/connection/remove`
**Returns**: Confirmation.

### `set_bgp_connection`

Modify an existing BGP connection.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Connection ID or name |
| `remoteAddress` | string | no | Remote peer IP address |
| `remoteAs` | string | no | Remote AS number |
| `localAddress` | string | no | Local address |
| `localRole` | string | no | Local role |
| `connect` | bool | no | Allow initiating connections |
| `listen` | bool | no | Listen for incoming connections |
| `multihop` | bool | no | Multi-hop |
| `templates` | string | no | Template names |
| `instance` | string | no | BGP instance name |
| `disabled` | bool | no | Enable/disable |
| `comment` | string | no | Comment |
| `router` | string | no | Router identifier |

**API**: `/routing/bgp/connection/set`
**Returns**: Confirmation.

### `enable_bgp_connection` / `disable_bgp_connection`

Enable or disable a BGP connection.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Connection ID |
| `router` | string | no | Router identifier |

**API**: `/routing/bgp/connection/enable` or `/routing/bgp/connection/disable`
**Returns**: Confirmation.

### `list_bgp_templates`

List BGP templates (protocol configuration inherited by connections).

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/routing/bgp/template/print` with `.proplist=.id,name,afi,as,hold-time,keepalive-time,multihop,nexthop-choice,use-bfd,disabled,input.filter,input.allow-as,input.accept-nlri,output.filter-chain,output.filter-select,output.network,output.redistribute,output.default-originate,output.as-override,output.remove-private-as,vrf,routing-table`
**Returns**: Table of BGP templates.

### `add_bgp_template`

Add a BGP template.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | yes | Template name |
| `afi` | string | no | Address families (ip, ipv6, l2vpn, vpnv4, vpnv6, evpn — comma-separated) |
| `as` | string | no | AS number (overrides instance) |
| `holdTime` | string | no | Hold time (e.g., "3m", "30s") — default: 3m |
| `keepaliveTime` | string | no | Keepalive interval |
| `multihop` | bool | no | Multi-hop (default: false) |
| `nexthopChoice` | string | no | Next-hop selection (default, force-self, propagate) |
| `useBfd` | bool | no | Enable BFD (default: false) |
| `inputFilter` | string | no | Input routing filter chain name |
| `inputAllowAs` | int | no | Times to allow own AS in AS-PATH (0-10) |
| `outputFilterChain` | string | no | Output routing filter chain name |
| `outputFilterSelect` | string | no | Output routing select chain name |
| `outputNetwork` | string | no | Address list name for local network advertisement |
| `outputRedistribute` | string | no | Route types to redistribute (comma-separated: connected, static, ospf, rip, bgp, vpn, dhcp) |
| `outputDefaultOriginate` | string | no | Default route distribution (never, always, if-installed) |
| `outputAsOverride` | bool | no | Replace remote AS in AS-PATH |
| `outputRemovePrivateAs` | bool | no | Remove private AS from AS-PATH |
| `vrf` | string | no | VRF name |
| `routingTable` | string | no | Routing table name |
| `disabled` | bool | no | Create disabled (default: false) |
| `comment` | string | no | Comment |
| `router` | string | no | Router identifier |

**API**: `/routing/bgp/template/add`
**Returns**: Confirmation with new template ID.

### `remove_bgp_template`

Remove a BGP template.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Template ID |
| `router` | string | no | Router identifier |

**API**: `/routing/bgp/template/remove`
**Returns**: Confirmation.

### `set_bgp_template`

Modify an existing BGP template.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Template ID or name |
| (same optional parameters as `add_bgp_template`) | | | |
| `router` | string | no | Router identifier |

**API**: `/routing/bgp/template/set`
**Returns**: Confirmation.

### `list_bgp_sessions`

List active BGP sessions (read-only).

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/routing/bgp/session/print`
**Returns**: Table of active BGP sessions with remote address, remote AS, local AS, state, uptime, hold time, prefix count.

### `list_bgp_rpki`

List RPKI (Resource Public Key Infrastructure) server configurations.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/routing/bgp/rpki/print`
**Returns**: Table of RPKI configurations with group, address, port, refresh interval, status.

### `add_bgp_rpki`

Add an RPKI server configuration.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `group` | string | yes | RPKI group name |
| `address` | string | yes | RTR server IP address |
| `port` | int | no | RTR server port (default: 8282) |
| `refreshInterval` | int | no | Refresh interval in seconds (default: 20) |
| `comment` | string | no | Comment |
| `router` | string | no | Router identifier |

**API**: `/routing/bgp/rpki/add`
**Returns**: Confirmation.

### `remove_bgp_rpki`

Remove an RPKI server configuration.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | RPKI entry ID |
| `router` | string | no | Router identifier |

**API**: `/routing/bgp/rpki/remove`
**Returns**: Confirmation.

---

## 29. OSPF Tools

**File**: `OspfTools.cs`

### `list_ospf_instances`

List OSPF instances.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/routing/ospf/instance/print` with `.proplist=.id,name,version,router-id,vrf,redistribute,originate-default,in-filter,out-filter-chain,out-filter-select,domain-id,domain-tag,mpls-te-address,mpls-te-area,disabled`
**Returns**: Table of OSPF instances.

### `add_ospf_instance`

Add an OSPF instance.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | yes | Instance name |
| `version` | int | no | OSPF version: 2 (IPv4) or 3 (IPv6) — default: 2 |
| `routerId` | string | no | Router ID (IP or router-id instance name) |
| `vrf` | string | no | VRF name (default: main) |
| `redistribute` | string | no | Route types to redistribute (comma-separated: connected, static, bgp, rip, ospf, vpn, dhcp) |
| `originateDefault` | string | no | Default route distribution (never, always, if-installed) |
| `inFilter` | string | no | Input filter chain name |
| `outFilterChain` | string | no | Output filter chain name |
| `outFilterSelect` | string | no | Output filter select chain name |
| `comment` | string | no | Comment |
| `router` | string | no | Router identifier |

**API**: `/routing/ospf/instance/add`
**Returns**: Confirmation with new instance ID.

### `remove_ospf_instance`

Remove an OSPF instance.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Instance ID |
| `router` | string | no | Router identifier |

**API**: `/routing/ospf/instance/remove`
**Returns**: Confirmation.

### `set_ospf_instance`

Modify an existing OSPF instance.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Instance ID or name |
| (same optional parameters as `add_ospf_instance`) | | | |
| `router` | string | no | Router identifier |

**API**: `/routing/ospf/instance/set`
**Returns**: Confirmation.

### `enable_ospf_instance` / `disable_ospf_instance`

Enable or disable an OSPF instance.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Instance ID |
| `router` | string | no | Router identifier |

**API**: `/routing/ospf/instance/enable` or `/routing/ospf/instance/disable`
**Returns**: Confirmation.

### `list_ospf_areas`

List OSPF areas.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `instance` | string | no | Filter by instance name |
| `router` | string | no | Router identifier |

**API**: `/routing/ospf/area/print` with `.proplist=.id,name,area-id,instance,type,default-cost,no-summaries,nssa-translate,disabled`
Optional query: `?instance=<name>`
**Returns**: Table of OSPF areas.

### `add_ospf_area`

Add an OSPF area.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | yes | Area name |
| `areaId` | string | yes | Area ID (e.g., "0.0.0.0" for backbone) |
| `instance` | string | yes | OSPF instance name |
| `type` | string | no | Area type (default, stub, nssa) — default: default |
| `defaultCost` | int | no | Default cost for injected LSAs in stub/NSSA areas |
| `noSummaries` | bool | no | Block summary LSAs in stub area (totally stubby) |
| `nssaTranslate` | string | no | NSSA type-7 to type-5 translation (yes, no, candidate) |
| `comment` | string | no | Comment |
| `router` | string | no | Router identifier |

**API**: `/routing/ospf/area/add`
**Returns**: Confirmation with new area ID.

### `remove_ospf_area`

Remove an OSPF area.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Area ID |
| `router` | string | no | Router identifier |

**API**: `/routing/ospf/area/remove`
**Returns**: Confirmation.

### `set_ospf_area`

Modify an existing OSPF area.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Area ID or name |
| (same optional parameters as `add_ospf_area`) | | | |
| `router` | string | no | Router identifier |

**API**: `/routing/ospf/area/set`
**Returns**: Confirmation.

### `list_ospf_area_ranges`

List OSPF area ranges (route summarization).

| Parameter | Type | Required | Description |
|---|---|---|---|
| `area` | string | no | Filter by area name |
| `router` | string | no | Router identifier |

**API**: `/routing/ospf/area/range/print` with `.proplist=.id,prefix,area,advertise,cost,disabled`
Optional query: `?area=<name>`
**Returns**: Table of area ranges.

### `add_ospf_area_range`

Add an OSPF area range for route summarization.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `prefix` | string | yes | Network prefix (e.g., "10.0.0.0/16") |
| `area` | string | yes | Area name |
| `advertise` | bool | no | Advertise summary LSA (default: true) |
| `cost` | int | no | Summary LSA cost |
| `comment` | string | no | Comment |
| `router` | string | no | Router identifier |

**API**: `/routing/ospf/area/range/add`
**Returns**: Confirmation.

### `remove_ospf_area_range`

Remove an OSPF area range.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Range ID |
| `router` | string | no | Router identifier |

**API**: `/routing/ospf/area/range/remove`
**Returns**: Confirmation.

### `list_ospf_interface_templates`

List OSPF interface templates.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `area` | string | no | Filter by area name |
| `router` | string | no | Router identifier |

**API**: `/routing/ospf/interface-template/print` with `.proplist=.id,interfaces,networks,area,cost,priority,hello-interval,dead-interval,retransmit-interval,transmit-delay,type,auth,passive,instance-id,disabled`
Optional query: `?area=<name>`
**Returns**: Table of OSPF interface templates.

### `add_ospf_interface_template`

Add an OSPF interface template.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `area` | string | yes | OSPF area name |
| `interfaces` | string | no | Interface name(s) or interface list |
| `networks` | string | no | Network prefix(es) to match |
| `cost` | int | no | Interface cost metric (0-65535) |
| `priority` | int | no | DR election priority (0-255, 0 = ineligible) — default: 128 |
| `helloInterval` | string | no | Hello interval (default: 10s) |
| `deadInterval` | string | no | Dead interval (default: 40s) |
| `retransmitInterval` | string | no | Retransmit interval (default: 5s) |
| `transmitDelay` | string | no | Transmit delay (default: 1s) |
| `type` | string | no | Network type (broadcast, nbma, ptp, ptmp, ptp-unnumbered, virtual-link) — default: broadcast |
| `auth` | string | no | Authentication method (simple, md5, sha1, sha256, sha384, sha512) |
| `authId` | int | no | Authentication key ID |
| `authenticationKey` | string | no | Authentication key |
| `passive` | bool | no | Passive interface (no OSPF traffic sent/received) |
| `instanceId` | int | no | OSPFv3 instance ID (0-255) — default: 0 |
| `vlinkNeighborId` | string | no | Virtual link neighbor router ID |
| `vlinkTransitArea` | string | no | Virtual link transit area |
| `disabled` | bool | no | Create disabled (default: false) |
| `comment` | string | no | Comment |
| `router` | string | no | Router identifier |

**API**: `/routing/ospf/interface-template/add`
**Returns**: Confirmation with new template ID.

### `remove_ospf_interface_template`

Remove an OSPF interface template.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Template ID |
| `router` | string | no | Router identifier |

**API**: `/routing/ospf/interface-template/remove`
**Returns**: Confirmation.

### `set_ospf_interface_template`

Modify an existing OSPF interface template.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Template ID |
| (same optional parameters as `add_ospf_interface_template`) | | | |
| `router` | string | no | Router identifier |

**API**: `/routing/ospf/interface-template/set`
**Returns**: Confirmation.

### `enable_ospf_interface_template` / `disable_ospf_interface_template`

Enable or disable an OSPF interface template.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Template ID |
| `router` | string | no | Router identifier |

**API**: `/routing/ospf/interface-template/enable` or `/routing/ospf/interface-template/disable`
**Returns**: Confirmation.

### `list_ospf_interfaces`

List active OSPF interfaces (read-only, matched from templates).

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/routing/ospf/interface/print`
**Returns**: Table of active OSPF interfaces with area, cost, state, DR/BDR, priority, type.

### `list_ospf_neighbors`

List OSPF neighbors (read-only).

| Parameter | Type | Required | Description |
|---|---|---|---|
| `instance` | string | no | Filter by instance name |
| `router` | string | no | Router identifier |

**API**: `/routing/ospf/neighbor/print` with `.proplist=.id,address,router-id,instance,area,state,adjacency,priority,dr,bdr,state-changes,db-summaries,ls-requests,ls-retransmits`
Optional query: `?instance=<name>`
**Returns**: Table of OSPF neighbors with state, adjacency duration, DR/BDR info.

### `list_ospf_lsa`

List OSPF LSA database entries (read-only).

| Parameter | Type | Required | Description |
|---|---|---|---|
| `instance` | string | no | Filter by instance name |
| `type` | string | no | Filter by LSA type |
| `router` | string | no | Router identifier |

**API**: `/routing/ospf/lsa/print` with `.proplist=.id,type,id,originator,area,instance,age,sequence,checksum,self-originated,flushing`
Optional query: `?instance=<name>`, `?type=<type>`
**Returns**: Table of LSA database entries.

### `list_ospf_static_neighbors`

List OSPF static neighbors (for NBMA networks).

| Parameter | Type | Required | Description |
|---|---|---|---|
| `router` | string | no | Router identifier |

**API**: `/routing/ospf/static-neighbor/print` with `.proplist=.id,address,area,poll-interval,instance-id,disabled`
**Returns**: Table of static neighbors.

### `add_ospf_static_neighbor`

Add an OSPF static neighbor.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `address` | string | yes | Neighbor IP address with interface (e.g., "10.0.0.2%ether1") |
| `area` | string | yes | Area name |
| `pollInterval` | string | no | Hello interval for down neighbors (default: 2m) |
| `instanceId` | int | no | OSPFv3 instance ID (0-255) |
| `disabled` | bool | no | Create disabled (default: false) |
| `comment` | string | no | Comment |
| `router` | string | no | Router identifier |

**API**: `/routing/ospf/static-neighbor/add`
**Returns**: Confirmation.

### `remove_ospf_static_neighbor`

Remove an OSPF static neighbor.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Neighbor ID |
| `router` | string | no | Router identifier |

**API**: `/routing/ospf/static-neighbor/remove`
**Returns**: Confirmation.

---

## 30. Routing Protocol MCP Prompts

**File**: `DiagnosticPrompts.cs` (extended)

### `diagnose_routing`

A guided routing protocol diagnostic workflow.

**Arguments**: `protocol` (bgp or ospf), `router` (optional)

**Returns messages**:
```
role: user
content: |
  I need to diagnose {protocol} routing issues on router {router}.
  Please help me by:
  1. Check the {protocol} instance configuration
  2. Check {protocol} peer/neighbor status and adjacency states
  3. Review the routing table for {protocol}-learned routes
  4. Check interface status on {protocol}-enabled interfaces
  5. Review {protocol}-specific log entries for errors
  6. If BGP: check session states, hold time, AS path issues
  7. If OSPF: check area configuration, LSA database, DR/BDR election
  8. Provide a summary of findings and recommendations
```

---

## 31. Extended MCP Resources (BGP & OSPF)

**File**: `RouterResources.cs` (modified)

Additional URI template resources:

| URI Template | Description | API Command |
|---|---|---|
| `mikrotik://{router}/routing/bgp/instances` | BGP instances | `/routing/bgp/instance/print` |
| `mikrotik://{router}/routing/bgp/connections` | BGP connections | `/routing/bgp/connection/print` |
| `mikrotik://{router}/routing/bgp/sessions` | Active BGP sessions | `/routing/bgp/session/print` |
| `mikrotik://{router}/routing/bgp/templates` | BGP templates | `/routing/bgp/template/print` |
| `mikrotik://{router}/routing/ospf/instances` | OSPF instances | `/routing/ospf/instance/print` |
| `mikrotik://{router}/routing/ospf/areas` | OSPF areas | `/routing/ospf/area/print` |
| `mikrotik://{router}/routing/ospf/interfaces` | Active OSPF interfaces | `/routing/ospf/interface/print` |
| `mikrotik://{router}/routing/ospf/neighbors` | OSPF neighbors | `/routing/ospf/neighbor/print` |
| `mikrotik://{router}/routing/ospf/lsa` | OSPF LSA database | `/routing/ospf/lsa/print` |

---

## 32. Previously Added MCP Resources

**File**: `RouterResources.cs` (modified)

Additional URI template resources added in earlier phases:

| URI Template | Description | API Command |
|---|---|---|
| `mikrotik://{router}/firewall/raw` | Firewall raw rules (pre-conntrack) | `/ip/firewall/raw/print` |
| `mikrotik://{router}/firewall/mangle` | Firewall mangle rules | `/ip/firewall/mangle/print` |
| `mikrotik://{router}/firewall/address-list` | Firewall address lists | `/ip/firewall/address-list/print` |
| `mikrotik://{router}/routing/tables` | Routing tables | `/routing/table/print` |
| `mikrotik://{router}/routing/rules` | Routing rules | `/routing/rule/print` |
| `mikrotik://{router}/files` | Files on router | `/file/print` |
