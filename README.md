# MikroTik MCP Server

An [MCP (Model Context Protocol)](https://modelcontextprotocol.io) server for MikroTik RouterOS 7.x that lets AI agents like Claude Code, GitHub Copilot, and others manage MikroTik routers through natural language.

Built with .NET 10 and a custom async RouterOS API client that speaks the native binary protocol over TCP/TLS.

## Features

- **64 MCP tools** covering system, interfaces, IP, firewall, NAT, DHCP, DNS, routing, ARP, diagnostics, wireless, VPN, bridge/VLAN, queues, users, and logs
- **11 MCP resources** exposing router data via URI templates (`mikrotik://{router}/...`)
- **3 MCP prompts** for guided diagnostics, security audits, and firewall configuration
- **Multi-router support** — manage multiple routers from a single server instance
- **Custom RouterOS API client** — modern async/await, `IAsyncEnumerable` streaming, `CancellationToken` support
- **API-SSL by default** — connects over TLS (port 8729)
- **Raw command escape hatch** — execute any RouterOS API command not covered by specific tools

## Quick Start

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- A MikroTik router running RouterOS 7.x with the API (or API-SSL) service enabled

### Enable the API on your router

```
/ip service enable api-ssl
```

Or for plain-text API (not recommended):
```
/ip service enable api
```

### Run the server

```bash
dotnet run --project src/MikroTik.Mcp
```

The server communicates over stdio using JSON-RPC 2.0 (the MCP transport protocol). It is designed to be launched by an MCP host, not run standalone.

## Configuration

### Claude Desktop

Add to your `claude_desktop_config.json`:

```json
{
  "mcpServers": {
    "mikrotik": {
      "command": "dotnet",
      "args": ["run", "--project", "/path/to/MikroTik-MCP/src/MikroTik.Mcp"]
    }
  }
}
```

### Claude Code

Add to your project's `.mcp.json`:

```json
{
  "mcpServers": {
    "mikrotik": {
      "command": "dotnet",
      "args": ["run", "--project", "/path/to/MikroTik-MCP/src/MikroTik.Mcp"]
    }
  }
}
```

### VS Code (GitHub Copilot)

Add to `.vscode/mcp.json`:

```json
{
  "servers": {
    "mikrotik": {
      "command": "dotnet",
      "args": ["run", "--project", "/path/to/MikroTik-MCP/src/MikroTik.Mcp"]
    }
  }
}
```

### Pre-configured routers

You can pre-configure routers in `src/MikroTik.Mcp/appsettings.json` so they're available without calling the `Connect` tool:

```json
{
  "MikroTik": {
    "Routers": [
      {
        "Name": "office",
        "Host": "192.168.88.1",
        "Port": 8729,
        "Username": "admin",
        "Password": "your-password",
        "UseSsl": true
      }
    ]
  }
}
```

Or use environment variables:

```bash
export MIKROTIK__Routers__0__Name=office
export MIKROTIK__Routers__0__Host=192.168.88.1
export MIKROTIK__Routers__0__Username=admin
export MIKROTIK__Routers__0__Password=your-password
```

## Tools

### Connection Management
| Tool | Description |
|------|-------------|
| `Connect` | Connect to a MikroTik router via the RouterOS API |
| `Disconnect` | Disconnect from a router |
| `ListConnections` | List all active router connections |

### System
| Tool | Description |
|------|-------------|
| `GetIdentity` | Get the router's identity (name) |
| `SetIdentity` | Set the router's identity |
| `GetSystemResource` | CPU, memory, storage, uptime, RouterOS version |
| `GetRouterboardInfo` | Hardware model, serial number, firmware |
| `GetSystemHealth` | Temperature, voltage, fan speed |
| `GetClock` | Current date, time, and timezone |
| `RebootRouter` | Reboot the router (requires confirmation) |

### Interfaces
| Tool | Description |
|------|-------------|
| `ListInterfaces` | List all interfaces with status |
| `GetInterface` | Get detailed info for a specific interface |
| `EnableInterface` | Enable a disabled interface |
| `DisableInterface` | Disable an interface |
| `SetInterfaceComment` | Set or update the comment on an interface |
| `GetInterfaceTraffic` | TX/RX bytes, packets, errors, drops |

### IP Addresses
| Tool | Description |
|------|-------------|
| `ListIpAddresses` | List all IP addresses |
| `AddIpAddress` | Add an IP address to an interface |
| `RemoveIpAddress` | Remove an IP address (by ID or address string) |
| `SetIpAddress` | Modify an existing IP address entry |

### Firewall
| Tool | Description |
|------|-------------|
| `ListFirewallFilterRules` | List firewall filter rules |
| `AddFirewallFilterRule` | Add a filter rule with full parameter support |
| `RemoveFirewallFilterRule` | Remove a filter rule |
| `EnableFirewallRule` | Enable a firewall rule |
| `DisableFirewallRule` | Disable a firewall rule |
| `MoveFirewallRule` | Move a rule to a different position |
| `ListFirewallNatRules` | List NAT rules |
| `AddFirewallNatRule` | Add a NAT rule |
| `RemoveFirewallNatRule` | Remove a NAT rule |
| `ListFirewallConnections` | List active connection tracking entries |

### DHCP
| Tool | Description |
|------|-------------|
| `ListDhcpLeases` | List DHCP leases |
| `AddDhcpLease` | Add a static DHCP lease |
| `RemoveDhcpLease` | Remove a DHCP lease |
| `ListDhcpServers` | List DHCP server configurations |
| `ListDhcpNetworks` | List DHCP network configurations |

### DNS
| Tool | Description |
|------|-------------|
| `GetDnsSettings` | Get DNS resolver configuration |
| `SetDnsSettings` | Configure DNS servers, cache, remote requests |
| `ListDnsStatic` | List static DNS entries |
| `AddDnsStatic` | Add a static DNS entry |
| `RemoveDnsStatic` | Remove a static DNS entry |
| `FlushDnsCache` | Clear the DNS cache |

### Routing
| Tool | Description |
|------|-------------|
| `ListRoutes` | List routing table (with active/static filters) |
| `AddRoute` | Add a static route |
| `RemoveRoute` | Remove a static route |

### ARP
| Tool | Description |
|------|-------------|
| `ListArp` | List ARP table entries |
| `AddArpEntry` | Add a static ARP entry |
| `RemoveArpEntry` | Remove an ARP entry |

### Diagnostics
| Tool | Description |
|------|-------------|
| `Ping` | Ping a host from the router |
| `Traceroute` | Traceroute to a host from the router |

### Wireless
| Tool | Description |
|------|-------------|
| `ListWifiInterfaces` | List WiFi interfaces (auto-detects wifi vs legacy wireless) |
| `ListWifiClients` | List connected wireless clients |

### VPN
| Tool | Description |
|------|-------------|
| `ListWireguardPeers` | List WireGuard peers |
| `ListIpsecPeers` | List IPsec peers |
| `ListActiveVpnSessions` | List active PPP/L2TP/SSTP/PPTP sessions |

### Bridge & VLAN
| Tool | Description |
|------|-------------|
| `ListBridges` | List bridge interfaces |
| `ListBridgePorts` | List ports assigned to bridges |
| `ListVlans` | List VLAN interfaces |

### Queues
| Tool | Description |
|------|-------------|
| `ListSimpleQueues` | List simple queues |
| `AddSimpleQueue` | Add a simple queue with bandwidth limits |
| `RemoveSimpleQueue` | Remove a simple queue |

### Users
| Tool | Description |
|------|-------------|
| `ListUsers` | List system users |
| `ListActiveUsers` | List currently active user sessions |

### Log
| Tool | Description |
|------|-------------|
| `GetLog` | Get recent system log entries (with topic filtering) |

### Raw Command
| Tool | Description |
|------|-------------|
| `ExecuteCommand` | Execute any RouterOS API command (escape hatch) |

## Resources

MCP resources provide read-only access to router data via URI templates:

| URI Template | Data |
|---|---|
| `mikrotik://{router}/identity` | Router identity |
| `mikrotik://{router}/system/resource` | CPU, memory, uptime, version |
| `mikrotik://{router}/interfaces` | Interface listing |
| `mikrotik://{router}/ip/addresses` | IP addresses |
| `mikrotik://{router}/ip/routes` | Routing table |
| `mikrotik://{router}/firewall/filter` | Firewall filter rules |
| `mikrotik://{router}/firewall/nat` | NAT rules |
| `mikrotik://{router}/dhcp/leases` | DHCP leases |
| `mikrotik://{router}/dns/static` | Static DNS entries |
| `mikrotik://{router}/arp` | ARP table |
| `mikrotik://{router}/log` | Recent log entries |

## Prompts

Pre-built diagnostic workflows that guide the AI through multi-step operations:

| Prompt | Description |
|---|---|
| `DiagnoseConnectivity` | Step-by-step connectivity troubleshooting |
| `SecurityAudit` | Basic security configuration review |
| `ConfigureBasicFirewall` | Guided firewall setup for WAN/LAN |

## Docker

### Build

```bash
docker build -t mikrotik-mcp -f docker/Dockerfile .
```

### Run with docker-compose

```bash
cd docker
MIKROTIK_HOST=192.168.88.1 MIKROTIK_USER=admin MIKROTIK_PASSWORD=secret docker compose up
```

Environment variables:

| Variable | Default | Description |
|---|---|---|
| `MIKROTIK_HOST` | *(required)* | Router IP or hostname |
| `MIKROTIK_PORT` | `8729` | API port |
| `MIKROTIK_USER` | `admin` | Username |
| `MIKROTIK_PASSWORD` | *(empty)* | Password |
| `MIKROTIK_USE_SSL` | `true` | Use API-SSL |
| `MIKROTIK_NAME` | `default` | Connection name |

## Architecture

```
┌─────────────────────────────────────────────────┐
│                  MCP Host                       │
│        (Claude Code / Copilot / etc.)           │
└──────────────────┬──────────────────────────────┘
                   │ stdio (JSON-RPC 2.0)
┌──────────────────▼──────────────────────────────┐
│            MikroTik MCP Server                  │
│  ┌─────────┐  ┌──────────┐  ┌───────────────┐  │
│  │ 64 Tools│  │11 Resrces│  │  3 Prompts    │  │
│  └────┬────┘  └────┬─────┘  └──────┬────────┘  │
│  ┌────▼─────────────▼───────────────▼────────┐  │
│  │          Router Manager Service           │  │
│  │   (connection pool, multi-router)         │  │
│  └──────────────────┬────────────────────────┘  │
│  ┌──────────────────▼────────────────────────┐  │
│  │        RouterOS API Client Library        │  │
│  │  (wire protocol, auth, commands)          │  │
│  └───────────────────────────────────────────┘  │
└──────────────────────────────────────────────────┘
                   │ TCP/TLS (8728/8729)
         ┌─────────▼──────────┐
         │   MikroTik Router  │
         │   (RouterOS 7.x)   │
         └────────────────────┘
```

## Development

### Build

```bash
dotnet build
```

### Test

```bash
dotnet test
```

97 tests covering the wire protocol, command building, response formatting, and MCP tool logic.

### Project Structure

```
src/
  MikroTik.RouterOs.Api/     # RouterOS binary API client library
    Protocol/                 # Wire protocol (word encoding, sentences)
    Connection/               # TCP/TLS connection, connection pool
    Authentication/           # RouterOS 7.x login handler
    Commands/                 # Command builder, query builder, result parser
    Exceptions/               # Typed exceptions (API, connection, fatal)
  MikroTik.Mcp/              # MCP server application
    Tools/                    # All MCP tool implementations
    Resources/                # MCP resource templates
    Prompts/                  # MCP prompt templates
    Services/                 # Router manager, connection management
    Configuration/            # Options models
    Helpers/                  # Response formatting
tests/
  MikroTik.RouterOs.Api.Tests/  # Protocol & command tests
  MikroTik.Mcp.Tests/           # Tool & helper tests
docker/
  Dockerfile                 # Multi-stage build (Ubuntu-based)
  docker-compose.yml         # Ready-to-use compose config
```

## Security Notes

- **API-SSL** is enabled by default (port 8729). Plain-text API (port 8728) is supported but not recommended.
- RouterOS self-signed certificates are accepted by default. This is intentional since most MikroTik routers use auto-generated certificates.
- Credentials in `appsettings.json` are for local development. In production, use environment variables.
- The RouterOS binary API protocol is structured (not text-based CLI), which inherently mitigates command injection risks.
- Consider creating a dedicated RouterOS user with limited permissions for API access.

## Requirements

- .NET 10 SDK
- MikroTik RouterOS 7.x (tested with 7.21+)
- API or API-SSL service enabled on the router

## License

[MIT](LICENSE)
