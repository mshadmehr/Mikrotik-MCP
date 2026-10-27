# MikroTik MCP Server - Implementation Plan

## Overview

Build an MCP (Model Context Protocol) server in C# / .NET 10 that connects to MikroTik RouterOS 7.x devices via the RouterOS API protocol. The server exposes router management capabilities as MCP tools, resources, and prompts, enabling AI agents (Claude Code, Copilot, etc.) to interact with MikroTik routers.

## Goals

1. **Full RouterOS API client** - Custom, modern async implementation of the RouterOS binary API protocol
2. **Comprehensive MCP server** - Tools for all common router operations (interfaces, IP, firewall, DNS, DHCP, routing, system, etc.)
3. **Multi-router support** - Manage multiple routers from a single MCP server instance
4. **Dual deployment** - Run locally via `dotnet run` or in a Docker container
5. **Security first** - API-SSL by default, credential management, input validation

## Technology Stack

| Component | Choice | Rationale |
|-----------|--------|-----------|
| Language | C# 13 | Latest stable, excellent async/networking support |
| Runtime | .NET 10 (LTS) | Long-term support, Native AOT, performance |
| MCP SDK | `ModelContextProtocol` NuGet | Official C# MCP SDK from modelcontextprotocol org |
| Hosting | `Microsoft.Extensions.Hosting` | DI, configuration, logging, lifetime management |
| Logging | `Microsoft.Extensions.Logging` | Built-in, configurable, writes to stderr for stdio transport |
| Config | `Microsoft.Extensions.Configuration` | appsettings.json + optional routers file (`MIKROTIK_ROUTERS_FILE`) + environment variables |
| JSON | `System.Text.Json` | Native, source-gen compatible, AOT-friendly |
| TLS | `System.Net.Security.SslStream` | Built-in TLS for API-SSL (port 8729) |
| Testing | xUnit + NSubstitute + AwesomeAssertions | Standard .NET testing stack |
| Container | Docker multi-stage | Ubuntu-based |

### Why Build a Custom RouterOS API Client (Not Use tik4net)

- `tik4net` targets .NET Standard 2.0, uses legacy threading patterns, no modern `async/await`
- No `CancellationToken` propagation, no `IAsyncEnumerable`, no `System.IO.Pipelines`
- Not actively maintained (last significant updates in 2022-2023)
- We need a clean, modern implementation optimized for our use case
- The RouterOS API wire protocol is well-documented and not overly complex (~800-1000 lines of C#)
- We will reference `tik4net` source code for protocol edge cases

## Architecture

```
┌─────────────────────────────────────────────────┐
│                  MCP Host                       │
│        (Claude Code / Copilot / etc.)           │
└──────────────────┬──────────────────────────────┘
                   │ stdio (JSON-RPC 2.0)
                   │
┌──────────────────▼──────────────────────────────┐
│            MikroTik MCP Server                  │
│                                                 │
│  ┌─────────┐  ┌──────────┐  ┌───────────────┐  │
│  │  Tools   │  │Resources │  │   Prompts     │  │
│  └────┬─────┘  └────┬─────┘  └──────┬────────┘  │
│       │              │               │           │
│  ┌────▼──────────────▼───────────────▼────────┐  │
│  │          Router Manager Service            │  │
│  │   (connection pool, multi-router registry) │  │
│  └────────────────┬───────────────────────────┘  │
│                   │                              │
│  ┌────────────────▼───────────────────────────┐  │
│  │        RouterOS API Client Library         │  │
│  │  ┌──────────┐ ┌─────────┐ ┌────────────┐  │  │
│  │  │ Protocol │ │  Auth   │ │ Connection │  │  │
│  │  │ (Words,  │ │ Handler │ │   Pool     │  │  │
│  │  │Sentences)│ │         │ │            │  │  │
│  │  └──────────┘ └─────────┘ └────────────┘  │  │
│  └────────────────────────────────────────────┘  │
└──────────────────────────────────────────────────┘
                   │
            TCP / TLS (port 8728/8729)
                   │
         ┌─────────▼──────────┐
         │   MikroTik Router  │
         │   (RouterOS 7.x)   │
         └────────────────────┘
```

## Implementation Phases

### Phase 1: Project Scaffolding & RouterOS API Client

**Goal**: Set up the solution structure and implement the core RouterOS API wire protocol.

See: [PROJECT-STRUCTURE.md](./PROJECT-STRUCTURE.md) for detailed file layout.

#### 1.1 - Solution Setup
- Create .NET 10 solution with three projects (API client library, MCP server, tests)
- Set up `Directory.Build.props` for shared settings
- Set up `Directory.Packages.props` for central package management
- Add `.editorconfig`, `.gitignore`, `global.json`
- Add NuGet package references

#### 1.2 - RouterOS Wire Protocol
- Implement word length encoding/decoding (variable-length 1-5 bytes)
- Implement sentence reader/writer (word sequences terminated by zero-length word)
- Implement API word types (command, attribute, API attribute, query, reply)
- Full async implementation using `Stream` with `CancellationToken`
- Unit tests for all encoding edge cases

#### 1.3 - Connection & Authentication
- TCP connection management with `TcpClient`
- TLS support via `SslStream` for API-SSL (port 8729)
- RouterOS 7.x plain-text login (`/login` with `=name=` and `=password=`)
- Connection state machine (disconnected → connecting → authenticating → connected)
- Automatic reconnection with exponential backoff
- Keepalive mechanism (periodic lightweight command)

#### 1.4 - Command Execution
- Command builder for constructing API sentences
- Tag-based concurrent command support
- Response parser (handle `!re`, `!done`, `!trap`, `!fatal`)
- `IAsyncEnumerable<ApiSentence>` for streaming responses
- Query builder for server-side filtering (`?key=value`, `?#&`, `?#|`)
- `.proplist` support for selecting specific properties
- Error handling and typed exceptions

#### 1.5 - Connection Pool & Router Registry
- Connection pool per router (reuse connections across tool calls)
- Router registry (manage multiple router configurations)
- Health checking (periodic connectivity verification)

### Phase 2: MCP Server Core & Essential Tools

**Goal**: Set up the MCP server and implement the most commonly used tools.

#### 2.1 - MCP Server Bootstrap
- `Program.cs` with `Host.CreateEmptyApplicationBuilder` (critical for stdio)
- Register MCP server with `AddMcpServer().WithStdioServerTransport().WithToolsFromAssembly()`
- Register RouterOS services in DI container
- Configuration loading (appsettings.json + optional routers file + environment variables)
- Logging to stderr only (never stdout)

#### 2.2 - Connection Management Tools
- `connect` - Connect to a router (host, port, username, password, use_ssl, validateCertificate)
- `disconnect` - Disconnect from a router
- `list_connections` - List active router connections

#### 2.3 - System Information Tools
- `get_identity` - Get router identity/name
- `get_system_resource` - Get CPU, memory, storage, uptime, version, board info
- `get_routerboard_info` - Get RouterBOARD hardware details
- `get_system_health` - Get voltage, temperature, fan speed (if supported)
- `get_system_history` - Get system event history
- `get_clock` - Get router date/time

#### 2.4 - Interface Tools
- `list_interfaces` - List all interfaces with status
- `get_interface` - Get detailed info for a specific interface
- `enable_interface` / `disable_interface` - Enable/disable an interface
- `set_interface_comment` - Set comment on an interface
- `get_interface_traffic` - Get real-time traffic statistics

#### 2.5 - IP Address Tools
- `list_ip_addresses` - List all IP addresses
- `add_ip_address` - Add an IP address to an interface
- `remove_ip_address` - Remove an IP address
- `set_ip_address` - Modify an existing IP address

### Phase 3: Networking & Security Tools

**Goal**: Implement tools for core networking and security features.

#### 3.1 - Firewall Tools
- `list_firewall_filter_rules` - List filter rules
- `add_firewall_filter_rule` - Add a filter rule
- `remove_firewall_filter_rule` - Remove a filter rule
- `enable_firewall_rule` / `disable_firewall_rule` - Enable/disable a rule
- `move_firewall_rule` - Reorder a rule
- `list_firewall_nat_rules` - List NAT rules
- `add_firewall_nat_rule` - Add a NAT rule
- `remove_firewall_nat_rule` - Remove a NAT rule
- `list_firewall_mangle_rules` - List mangle rules
- `list_firewall_connections` - List active connection tracking entries

#### 3.2 - DHCP Tools
- `list_dhcp_servers` - List DHCP servers
- `list_dhcp_leases` - List current DHCP leases
- `add_dhcp_lease` - Add a static DHCP lease
- `remove_dhcp_lease` - Remove a DHCP lease
- `list_dhcp_networks` - List DHCP networks

#### 3.3 - DNS Tools
- `get_dns_settings` - Get DNS configuration
- `set_dns_settings` - Configure DNS servers, cache, etc.
- `list_dns_static` - List static DNS entries
- `add_dns_static` - Add a static DNS entry
- `remove_dns_static` - Remove a static DNS entry
- `flush_dns_cache` - Flush DNS cache
- `list_dns_cache` - List DNS cache entries

#### 3.4 - Routing Tools
- `list_routes` - List routing table entries
- `add_route` - Add a static route
- `remove_route` - Remove a static route
- `list_bgp_peers` - List BGP peers (if configured)
- `list_ospf_neighbors` - List OSPF neighbors (if configured)

#### 3.5 - ARP & Neighbor Discovery
- `list_arp` - List ARP table
- `add_arp_entry` - Add a static ARP entry
- `list_ipv6_neighbors` - List IPv6 neighbor discovery table

### Phase 4: Advanced Features & Diagnostics

**Goal**: Implement diagnostic tools, wireless, VPN, and advanced features.

#### 4.1 - Diagnostic Tools
- `ping` - Ping a host from the router
- `traceroute` - Traceroute from the router
- `torch` - Traffic monitoring (bandwidth test on an interface)
- `bandwidth_test` - Run bandwidth test
- `profile` - CPU profiling information
- `packet_sniffer` - Packet capture (start/stop/get results)

#### 4.2 - Wireless Tools (WiFi)
- `list_wifi_interfaces` - List WiFi interfaces
- `list_wifi_registrations` - List connected wireless clients
- `get_wifi_security` - Get wireless security settings
- `list_wifi_access_list` - List WiFi access list entries

#### 4.3 - VPN Tools
- `list_ipsec_peers` - List IPsec peers
- `list_l2tp_sessions` - List L2TP sessions
- `list_wireguard_peers` - List WireGuard peers
- `list_pptp_sessions` - List PPTP sessions
- `list_sstp_sessions` - List SSTP sessions

#### 4.4 - Bridge & VLAN Tools
- `list_bridges` - List bridge interfaces
- `list_bridge_ports` - List bridge ports
- `list_vlans` - List VLAN configurations
- `add_vlan` - Add a VLAN

#### 4.5 - Queue & Bandwidth Management
- `list_simple_queues` - List simple queues
- `add_simple_queue` - Add a simple queue
- `list_queue_tree` - List queue tree entries

#### 4.6 - User Management
- `list_users` - List system users
- `list_active_users` - List currently active user sessions

#### 4.7 - Log & Monitoring
- `get_log` - Get system log entries
- `list_log_actions` - List log actions/targets

### Phase 5: Resources, Prompts & Polish

**Goal**: Implement MCP resources, prompts, Docker support, and documentation.

#### 5.1 - MCP Resources
- `mikrotik://router/{host}/identity` - Router identity
- `mikrotik://router/{host}/system/resource` - System resources (CPU, RAM, etc.)
- `mikrotik://router/{host}/interfaces` - Interface listing
- `mikrotik://router/{host}/ip/addresses` - IP address listing
- `mikrotik://router/{host}/firewall/filter` - Firewall filter rules
- `mikrotik://router/{host}/dhcp/leases` - DHCP leases
- `mikrotik://router/{host}/routes` - Routing table
- `mikrotik://router/{host}/log` - Recent log entries

#### 5.2 - MCP Prompts
- `diagnose_network` - Network connectivity diagnostic workflow
- `security_audit` - Basic security configuration review
- `configure_basic_firewall` - Step-by-step firewall setup guidance
- `optimize_performance` - Performance optimization recommendations
- `backup_config` - Configuration backup guidance

#### 5.3 - Raw Command Tool
- `execute_raw_command` - Execute arbitrary RouterOS API commands for advanced users
  - Takes: command path, attributes dictionary, query filters
  - Returns: raw API response as structured data
  - This is the escape hatch for any operation not covered by specific tools

#### 5.4 - Docker Support
- Multi-stage Dockerfile (SDK build → runtime)
- Alpine-based runtime image for minimal size
- docker-compose.yml with environment variable configuration
- Health check endpoint
- Documentation for Docker deployment

#### 5.5 - Configuration & Documentation
- Complete `appsettings.json` with all options documented
- `CLAUDE.md` for Claude Code integration instructions
- `README.md` with usage examples
- Configuration examples for Claude Desktop, Claude Code, VS Code

## Configuration Schema

```json
{
  "MikroTik": {
    "DefaultPort": 8729,
    "DefaultUseSsl": true,
    "ConnectionTimeout": 10000,
    "CommandTimeout": 30000,
    "KeepaliveInterval": 30000,
    "MaxConnectionsPerRouter": 3,
    "Routers": [
      {
        "Name": "main-router",
        "Host": "192.168.88.1",
        "Port": 8729,
        "Username": "admin",
        "Password": "",
        "UseSsl": true,
        "ValidateCertificate": true
      }
    ]
  }
}
```

> As implemented: `DefaultPort`, `DefaultUseSsl`, `KeepaliveInterval` and `MaxConnectionsPerRouter` do not exist; the
> timeouts are `ConnectionTimeoutMs` / `CommandTimeoutMs`. The same `MikroTik` section can also come from an optional
> routers file (path in `MIKROTIK_ROUTERS_FILE`, default `routers.json` next to the app, `/config/routers.json` in the
> Docker image), layered between appsettings.json and environment variables. See the README.

Environment variable overrides:
- `MIKROTIK__DefaultPort` → `MikroTik:DefaultPort`
- `MIKROTIK__Routers__0__Host` → `MikroTik:Routers:0:Host`
- Or flat: `MIKROTIK_HOST`, `MIKROTIK_USER`, `MIKROTIK_PASSWORD`, `MIKROTIK_PORT`, `MIKROTIK_USE_SSL`

## Error Handling Strategy

1. **Protocol-level errors** (`!trap` from RouterOS) → wrap in `RouterOsApiException` with category code and message, return as MCP tool error (`isError: true`) so the LLM can self-correct
2. **Connection errors** (TCP/TLS failures) → `RouterOsConnectionException`, attempt reconnect, return error to MCP if reconnect fails
3. **Fatal errors** (`!fatal` from RouterOS) → close connection, attempt reconnect
4. **Validation errors** (bad tool input) → return as MCP tool error with descriptive message
5. **Never throw unhandled exceptions** → all tool methods wrapped in try-catch, errors always returned as structured MCP error responses

## Security Considerations

1. **API-SSL by default** - Always prefer port 8729 with TLS
2. **Credential storage** - Support environment variables (preferred in containers), a mounted routers file, appsettings.json for local dev
3. **Input validation** - Validate all tool parameters before sending to router
4. **No command injection** - The RouterOS API protocol is binary/structured, not text-based CLI, so command injection is inherently mitigated. Still validate all inputs.
5. **Least privilege** - Document recommended RouterOS user group with minimal permissions
6. **Connection security** - Validate TLS certificates by default (chain + host name); per-router opt-out (`ValidateCertificate=false`) for self-signed router certificates
7. **Sensitive data** - Never log passwords, mask them in debug output

## Testing Strategy

1. **Unit tests** for wire protocol (word encoding, sentence parsing, length encoding edge cases)
2. **Unit tests** for command builder and query builder
3. **Unit tests** for response parser (all reply types: `!re`, `!done`, `!trap`, `!fatal`)
4. **Integration tests** with a mock TCP server simulating RouterOS responses
5. **MCP protocol tests** verifying tool schemas, parameter validation, and error responses
6. **Optional**: Integration tests against a real RouterOS device (CHR in Docker or GNS3)

### Phase 9: Dynamic Routing Protocols (BGP & OSPF)

**Goal**: Implement comprehensive tools for managing BGP and OSPF routing protocols on RouterOS 7.x.

#### 9.1 - BGP Tools
- BGP Instance management (list, add, remove, set)
- BGP Connection management (list, add, remove, set, enable/disable)
- BGP Template management (list, add, remove, set)
- BGP Session monitoring (list active sessions — read-only)
- BGP RPKI management (list, add, remove)
- Input validation for BGP-specific fields (AS numbers, AFI, roles, etc.)

#### 9.2 - OSPF Tools
- OSPF Instance management (list, add, remove, set, enable/disable)
- OSPF Area management (list, add, remove, set)
- OSPF Area Range management (list, add, remove — route summarization)
- OSPF Interface Template management (list, add, remove, set, enable/disable)
- OSPF Interface monitoring (list active interfaces — read-only)
- OSPF Neighbor monitoring (list neighbors — read-only)
- OSPF LSA database viewing (list LSAs — read-only)
- OSPF Static Neighbor management (list, add, remove — for NBMA networks)
- Input validation for OSPF-specific fields (area IDs, network types, auth methods, etc.)

#### 9.3 - BGP & OSPF Resources and Prompts
- MCP Resources for BGP (instances, connections, sessions, templates)
- MCP Resources for OSPF (instances, areas, interfaces, neighbors, LSA)
- `diagnose_routing` MCP prompt for guided routing diagnostics

## Non-Goals (Out of Scope for v1)

- Streamable HTTP transport (stdio is sufficient for local AI agent use)
- RouterOS REST API support (we use the native binary API for full feature coverage)
- Web UI or dashboard
- Configuration backup/restore to files (can be done via raw commands)
- Firmware upgrade management
- Multi-user authentication on the MCP server itself
- RouterOS scripting language execution (use raw command tool instead)
