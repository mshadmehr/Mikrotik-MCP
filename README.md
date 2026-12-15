# MikroTik MCP Server

An [MCP (Model Context Protocol)](https://modelcontextprotocol.io) server for MikroTik RouterOS 7.x that lets AI agents like Claude Code, GitHub Copilot, and others manage MikroTik routers through natural language.

Built with .NET 10 and a custom async RouterOS API client that speaks the native binary protocol over TCP/TLS.

## Features

- **141 MCP tools** (snake_case names, e.g. `list_interfaces`) covering system, interfaces, IP, routes, firewall (filter, NAT, mangle, raw, address lists), DHCP, DNS, ARP, BGP, OSPF, routing tables/rules, bridges/VLANs, queues, users, log, VPN, wireless, diagnostics, files, FTP transfer, export/import, and a raw-command escape hatch
- **26 MCP resources** exposing router data via `mikrotik://{router}/...` URIs
- **4 MCP prompts** for guided connectivity, routing, security and firewall workflows
- **Tool annotations** - every tool declares `readOnlyHint` / `destructiveHint` / `idempotentHint`, so hosts can auto-approve reads and ask before writes
- **Multi-router support** - manage several routers from one server instance; pre-configure them in `appsettings.json`, a separate routers file (easy to mount into the container) or environment variables
- **Validated TLS** - API-SSL certificates are checked (trusted chain, matching host name) by default, with a per-router opt-out for self-signed certificates
- **Reliable client** - tagged, multiplexed commands (long-running `ping` and parallel tool calls do not interfere), per-command timeouts, fail-fast `connect`, automatic replacement of dead connections
- **Custom RouterOS API client** - async/await, `IAsyncEnumerable` streaming, `CancellationToken` support
- **Failures are machine-readable** - tool errors are returned as text starting with `Error:` and with `isError = true`

## Quick Start

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- A MikroTik router running RouterOS 7.x with the API (or API-SSL) service enabled (developed and end-to-end tested against RouterOS 7.20.4)

### Enable the API on your router

Plain API (port 8728; credentials travel unencrypted - only for lab or trusted networks):

```
/ip service enable api
```

API-SSL (port 8729). A factory-fresh router has **no certificate** assigned to `api-ssl`, so TLS connections fail with a handshake error until you create one:

```
/certificate add name=api-cert common-name=router.local days-valid=3650 key-usage=tls-server
/certificate sign api-cert
/ip service set api-ssl certificate=api-cert
/ip service enable api-ssl
```

#### TLS certificate validation

The server **validates the API-SSL certificate by default**: it must chain to a CA trusted by the machine (or container) running the server, and its subject-alt-name must match the host you connect to. The self-signed certificate created above is therefore rejected, with the reason:

```
Error: TLS certificate validation failed for 192.168.88.1:8729: the certificate chain is not trusted (UntrustedRoot); the certificate does not match the host name '192.168.88.1'. To fix it, ...
```

Pick one per router:

- **Validate (recommended).** Issue the api-ssl certificate from your own CA, for the name or address the server connects to, and trust that CA where the server runs:

  ```
  /certificate add name=api-ca common-name=api-ca key-usage=key-cert-sign,crl-sign days-valid=3650
  /certificate sign api-ca
  /certificate add name=api-cert common-name=192.168.88.1 subject-alt-name=IP:192.168.88.1 key-usage=tls-server days-valid=825
  /certificate sign api-cert ca=api-ca
  /ip service set api-ssl certificate=api-cert
  /certificate export-certificate api-ca file-name=api-ca
  ```

  Download `api-ca.crt` (Files menu, FTP, or `download_file`) and add it to the trust store: Linux `cp api-ca.crt /usr/local/share/ca-certificates/ && update-ca-certificates`; Windows `Import-Certificate -FilePath api-ca.crt -CertStoreLocation Cert:\CurrentUser\Root`; macOS `security add-trusted-cert -r trustRoot -k ~/Library/Keychains/login.keychain-db api-ca.crt`. For Docker, see [Trust a router CA in the image](#trust-a-router-ca-in-the-image). Use `subject-alt-name=DNS:router.example.lan` instead if you connect by name.
- **Accept without validation.** Set `"ValidateCertificate": false` on that router (`MIKROTIK__Routers__0__ValidateCertificate=false`), or pass `validateCertificate=false` to `connect`. The traffic is still encrypted, but the router's identity is not checked, so a man-in-the-middle could impersonate it. `list_connections` shows such routers as `yes (certificate not verified)`.

### Run the server

```bash
dotnet build -c Release
dotnet src/MikroTik.Mcp/bin/Release/net10.0/MikroTik.Mcp.dll
# or: dotnet run --project src/MikroTik.Mcp
```

The server communicates over stdio using JSON-RPC 2.0 (the MCP transport protocol). It is designed to be launched by an MCP host, not run standalone. Logs go to stderr only.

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

Without configuration, call the `connect` tool at runtime. To have routers available at start-up, define them in `src/MikroTik.Mcp/appsettings.json`, in a separate [routers file](#routers-file), or with environment variables:

```json
{
  "MikroTik": {
    "ConnectionTimeoutMs": 10000,
    "CommandTimeoutMs": 30000,
    "Routers": [
      {
        "Name": "office",
        "Host": "192.168.88.1",
        "Port": 8729,
        "Username": "admin",
        "Password": "your-password",
        "UseSsl": true,
        "ValidateCertificate": true
      }
    ]
  }
}
```

Environment variables (double underscore = nesting level; the `MIKROTIK_MikroTik__...` form also works):

```bash
export MIKROTIK__Routers__0__Name=office
export MIKROTIK__Routers__0__Host=192.168.88.1
export MIKROTIK__Routers__0__Port=8729
export MIKROTIK__Routers__0__Username=admin
export MIKROTIK__Routers__0__Password=your-password
export MIKROTIK__Routers__0__UseSsl=true
export MIKROTIK__Routers__0__ValidateCertificate=true   # false = accept a self-signed certificate
export MIKROTIK__CommandTimeoutMs=30000   # optional
```

| Setting | Default | Meaning |
|---|---|---|
| `ConnectionTimeoutMs` | 10000 | TCP connect + TLS handshake + login must finish within this time |
| `CommandTimeoutMs` | 30000 | A command fails when the router sends nothing for this long (streaming commands such as `ping` may run longer as long as replies keep arriving); the router is told to cancel it |

Per router (`Routers[n]`):

| Setting | Default | Meaning |
|---|---|---|
| `Name` | `host:port` | Identifier passed as the `router` argument of the tools |
| `Host` | *(required)* | IP address or host name |
| `Port` | 8729 | API port (8728 for the plain API) |
| `Username` / `Password` | `admin` / empty | Login credentials |
| `UseSsl` | `true` | Use API-SSL (TLS) |
| `ValidateCertificate` | `true` | Validate the API-SSL certificate (trusted chain, matching host name). `false` accepts any certificate, e.g. a self-signed one; see [TLS certificate validation](#tls-certificate-validation). Ignored when `UseSsl` is `false` |

Routers are connected on first use (`list_connections` shows them as `NotConnected` until then).

### Routers file

To configure routers without touching the `appsettings.json` shipped with the server (or baked into the Docker image), put them in a separate JSON file. It has the same shape as `appsettings.json`:

```json
{
  "MikroTik": {
    "Routers": [
      { "Name": "office", "Host": "192.168.88.1", "Username": "admin", "Password": "your-password" },
      { "Name": "lab", "Host": "10.0.0.1", "Username": "api", "Password": "lab-password", "ValidateCertificate": false }
    ]
  }
}
```

- **Location:** the path in `MIKROTIK_ROUTERS_FILE` (absolute, or relative to the application directory); without it, `routers.json` next to `MikroTik.Mcp.dll`. The Docker image sets `MIKROTIK_ROUTERS_FILE=/config/routers.json`, so you can mount a file from your machine there ([Docker](#run-with-a-routers-file)).
- **Optional:** a missing file is ignored. At start-up the server logs (to stderr) `Routers file loaded: <path>` or `No routers file at <path>`, followed by `Pre-configured routers: <n>`. If the count is 0, check that the routers are under `MikroTik` → `Routers`.
- **Precedence** (later wins): `appsettings.json` → routers file → environment variables. Lists merge by index, so `MIKROTIK__Routers__0__Password` overrides the password of the first router in the file. Use that to keep secrets out of the file.
- The file is read once at start-up; restart the server after changing it. It holds passwords, so restrict its permissions (and mount it read-only).

## How the tools behave

- **Names and arguments.** Tool names are snake_case; argument names are camelCase (`macAddress`, `asNumber`, `useSsl`, ...). Every router-scoped tool takes an optional `router` argument (a name from `connect`/appsettings, or `host:port`); when omitted the first connected router is used.
- **Errors.** A failed call returns text beginning with `Error:` and `isError = true` (RouterOS message included). `connect` fails fast with the real reason (wrong password, refused, timeout, TLS handshake, untrusted or mismatched certificate) and never leaves a half-registered router behind. Connections are keyed by host, port, TLS mode (including certificate validation), user and password: a different credential set always performs a real login, and a connection opened without certificate validation is never reused for a router that requires it.
- **Item ids.** `remove_*`, `set_*`, `enable_*`, `disable_*`, `move_*` need the router's item id (`*1A`, as shown by the matching `list_*` tool; some also accept a name/address). An empty id is rejected.
- **Validation.** Obvious mistakes are rejected before they reach the router (IPv4/CIDR, MAC, AS number 0-4294967295, OSPF area id/version, port, mangle marks, comment length <= 1024); everything else is validated by RouterOS and its message is returned.
- **`execute_command`.** `attributes` and `query` take items separated by a newline, or by a comma followed by the next `name=` / `?`. Commas inside a value are kept (`dst-port=80,443`); write `\,` when the text after a comma looks like a new attribute. Items that are not `name=value` (or, for queries, do not start with `?`) are an error. `proplist` restricts the returned properties. The command path must look like `/ip/address/print`.
- **Log.** `get_log` downloads the log and returns the last `limit` entries; `topics` keeps only entries having all the given topics (client-side).
- **Export.** RouterOS cannot stream `/export` over the API, so `export_configuration` writes a temporary file on the router and reads it back. Results up to 4095 bytes are returned inline; larger exports (or `file=` exports) stay on the router as `.rsc` and must be fetched with `download_file`. `section` is a menu path such as `ip/firewall`.
- **Files.** The API returns file contents only for files below 4096 bytes (`get_file_contents`); `create_file` accepts up to 32000 bytes. Use `upload_file` / `download_file` for anything larger.
- **FTP transfer.** Uses the router's FTP service (plain FTP, passive mode) on the router host. The data channel is opened to the same host as the control connection, so it works through NAT as long as the router's passive data ports are reachable (they are not when only selected ports are published, e.g. Docker port mappings).
- **Traceroute / ping.** Both stream results; the last round of a traceroute is shown with hop number, loss and avg/best/worst times, and `ping` appends the router's summary line.

## Tools

### Connection management

| Tool | Description | Effect |
|---|---|---|
| `connect` | Connect to a MikroTik router via the RouterOS API. Returns a connection identifier for use with other tools. | changes state |
| `disconnect` | Disconnect from a MikroTik router | destructive |
| `list_connections` | List all active MikroTik router connections | read-only |

### System

| Tool | Description | Effect |
|---|---|---|
| `get_identity` | Get the identity (name) of a MikroTik router | read-only |
| `set_identity` | Set the identity (name) of a MikroTik router | destructive |
| `get_system_resource` | Get system resource information: CPU, memory, storage, uptime, RouterOS version, board info | read-only |
| `get_routerboard_info` | Get RouterBOARD hardware information: model, serial number, firmware | read-only |
| `get_system_health` | Get system health metrics: temperature, voltage, fan speed (hardware dependent) | read-only |
| `get_clock` | Get router clock: current date, time, and timezone | read-only |
| `reboot_router` | Reboot the router. WARNING: This will disconnect all sessions and interrupt network traffic. | destructive |

### Interfaces

| Tool | Description | Effect |
|---|---|---|
| `list_interfaces` | List all interfaces on the router with status information | read-only |
| `get_interface` | Get detailed information for a specific interface | read-only |
| `enable_interface` | Enable a disabled interface | changes state |
| `disable_interface` | Disable an interface. WARNING: May disconnect your management session if disabling the management interface. | destructive |
| `set_interface_comment` | Set or update the comment on an interface | destructive |
| `get_interface_traffic` | Get traffic statistics for an interface (TX/RX bytes, packets, errors, drops) | read-only |

### IP addresses

| Tool | Description | Effect |
|---|---|---|
| `list_ip_addresses` | List all IP addresses configured on the router | read-only |
| `add_ip_address` | Add an IP address to an interface | changes state |
| `remove_ip_address` | Remove an IP address | destructive |
| `set_ip_address` | Modify an existing IP address entry | destructive |

### Routes

| Tool | Description | Effect |
|---|---|---|
| `list_routes` | List routing table entries | read-only |
| `add_route` | Add a static route | changes state |
| `remove_route` | Remove a static route | destructive |

### ARP

| Tool | Description | Effect |
|---|---|---|
| `list_arp` | List ARP table entries | read-only |
| `add_arp_entry` | Add a static ARP entry | changes state |
| `remove_arp_entry` | Remove an ARP entry | destructive |

### DHCP

| Tool | Description | Effect |
|---|---|---|
| `list_dhcp_leases` | List DHCP leases | read-only |
| `add_dhcp_lease` | Add a static DHCP lease | changes state |
| `remove_dhcp_lease` | Remove a DHCP lease | destructive |
| `list_dhcp_servers` | List DHCP server configurations | read-only |
| `list_dhcp_networks` | List DHCP network configurations (gateway, DNS, domain) | read-only |

### DNS

| Tool | Description | Effect |
|---|---|---|
| `get_dns_settings` | Get DNS resolver configuration | read-only |
| `set_dns_settings` | Configure DNS settings | destructive |
| `list_dns_static` | List static DNS entries | read-only |
| `add_dns_static` | Add a static DNS entry | changes state |
| `remove_dns_static` | Remove a static DNS entry | destructive |
| `flush_dns_cache` | Clear the DNS cache | destructive |

### Firewall filter / NAT / connections

| Tool | Description | Effect |
|---|---|---|
| `list_firewall_filter_rules` | List firewall filter rules | read-only |
| `add_firewall_filter_rule` | Add a firewall filter rule | changes state |
| `remove_firewall_filter_rule` | Remove a firewall filter rule | destructive |
| `enable_firewall_rule` | Enable a firewall filter rule | changes state |
| `disable_firewall_rule` | Disable a firewall filter rule | destructive |
| `move_firewall_rule` | Move a firewall rule to a different position | destructive |
| `list_firewall_nat_rules` | List NAT rules | read-only |
| `add_firewall_nat_rule` | Add a NAT rule | changes state |
| `remove_firewall_nat_rule` | Remove a NAT rule | destructive |
| `list_firewall_connections` | List active connection tracking entries | read-only |

### Firewall mangle

| Tool | Description | Effect |
|---|---|---|
| `list_firewall_mangle_rules` | List firewall mangle rules | read-only |
| `add_firewall_mangle_rule` | Add a firewall mangle rule | changes state |
| `remove_firewall_mangle_rule` | Remove a firewall mangle rule | destructive |
| `enable_firewall_mangle_rule` | Enable a firewall mangle rule | changes state |
| `disable_firewall_mangle_rule` | Disable a firewall mangle rule | destructive |
| `move_firewall_mangle_rule` | Move a firewall mangle rule to a different position | destructive |

### Firewall raw

| Tool | Description | Effect |
|---|---|---|
| `list_firewall_raw_rules` | List firewall raw rules (pre-connection tracking) | read-only |
| `add_firewall_raw_rule` | Add a firewall raw rule (pre-connection tracking) | changes state |
| `remove_firewall_raw_rule` | Remove a firewall raw rule | destructive |
| `enable_firewall_raw_rule` | Enable a firewall raw rule | changes state |
| `disable_firewall_raw_rule` | Disable a firewall raw rule | destructive |
| `move_firewall_raw_rule` | Move a firewall raw rule to a different position | destructive |

### Firewall address lists

| Tool | Description | Effect |
|---|---|---|
| `list_firewall_address_list` | List firewall address list entries | read-only |
| `add_firewall_address_list_entry` | Add an entry to a firewall address list | changes state |
| `remove_firewall_address_list_entry` | Remove an entry from a firewall address list | destructive |

### Routing tables and rules

| Tool | Description | Effect |
|---|---|---|
| `list_routing_tables` | List routing tables | read-only |
| `add_routing_table` | Add a routing table | changes state |
| `remove_routing_table` | Remove a routing table | destructive |
| `list_routing_rules` | List routing rules | read-only |
| `add_routing_rule` | Add a routing rule | changes state |
| `remove_routing_rule` | Remove a routing rule | destructive |

### BGP

| Tool | Description | Effect |
|---|---|---|
| `list_bgp_instances` | List BGP instances | read-only |
| `add_bgp_instance` | Add a BGP instance | changes state |
| `remove_bgp_instance` | Remove a BGP instance | destructive |
| `enable_bgp_instance` | Enable a BGP instance | changes state |
| `disable_bgp_instance` | Disable a BGP instance | destructive |
| `set_bgp_instance` | Modify an existing BGP instance | destructive |
| `list_bgp_connections` | List BGP connections (outgoing and incoming connection templates) | read-only |
| `add_bgp_connection` | Add a BGP connection | changes state |
| `remove_bgp_connection` | Remove a BGP connection | destructive |
| `set_bgp_connection` | Modify an existing BGP connection | destructive |
| `enable_bgp_connection` | Enable a BGP connection | changes state |
| `disable_bgp_connection` | Disable a BGP connection | destructive |
| `list_bgp_templates` | List BGP templates (protocol configuration inherited by connections) | read-only |
| `add_bgp_template` | Add a BGP template | changes state |
| `remove_bgp_template` | Remove a BGP template | destructive |
| `set_bgp_template` | Modify an existing BGP template | destructive |
| `list_bgp_sessions` | List active BGP sessions (read-only) | read-only |
| `list_bgp_rpki` | List RPKI (Resource Public Key Infrastructure) server configurations | read-only |
| `add_bgp_rpki` | Add an RPKI server configuration | changes state |
| `remove_bgp_rpki` | Remove an RPKI server configuration | destructive |

### OSPF

| Tool | Description | Effect |
|---|---|---|
| `list_ospf_instances` | List OSPF instances | read-only |
| `add_ospf_instance` | Add an OSPF instance | changes state |
| `remove_ospf_instance` | Remove an OSPF instance | destructive |
| `enable_ospf_instance` | Enable an OSPF instance | changes state |
| `disable_ospf_instance` | Disable an OSPF instance | destructive |
| `set_ospf_instance` | Modify an existing OSPF instance | destructive |
| `list_ospf_areas` | List OSPF areas | read-only |
| `add_ospf_area` | Add an OSPF area | changes state |
| `remove_ospf_area` | Remove an OSPF area | destructive |
| `set_ospf_area` | Modify an existing OSPF area | destructive |
| `list_ospf_area_ranges` | List OSPF area ranges (route summarization) | read-only |
| `add_ospf_area_range` | Add an OSPF area range for route summarization | changes state |
| `remove_ospf_area_range` | Remove an OSPF area range | destructive |
| `list_ospf_interface_templates` | List OSPF interface templates | read-only |
| `add_ospf_interface_template` | Add an OSPF interface template | changes state |
| `remove_ospf_interface_template` | Remove an OSPF interface template | destructive |
| `set_ospf_interface_template` | Modify an existing OSPF interface template | destructive |
| `enable_ospf_interface_template` | Enable an OSPF interface template | changes state |
| `disable_ospf_interface_template` | Disable an OSPF interface template | destructive |
| `list_ospf_interfaces` | List active OSPF interfaces (read-only, matched from templates) | read-only |
| `list_ospf_neighbors` | List OSPF neighbors (read-only) | read-only |
| `list_ospf_lsa` | List OSPF LSA database entries (read-only) | read-only |
| `list_ospf_static_neighbors` | List OSPF static neighbors (for NBMA networks) | read-only |
| `add_ospf_static_neighbor` | Add an OSPF static neighbor | changes state |
| `remove_ospf_static_neighbor` | Remove an OSPF static neighbor | destructive |

### Bridge and VLAN

| Tool | Description | Effect |
|---|---|---|
| `list_bridges` | List bridge interfaces | read-only |
| `list_bridge_ports` | List ports assigned to bridges | read-only |
| `list_vlans` | List VLAN interfaces | read-only |

### Queues

| Tool | Description | Effect |
|---|---|---|
| `list_simple_queues` | List simple queues | read-only |
| `add_simple_queue` | Add a simple queue | changes state |
| `remove_simple_queue` | Remove a simple queue | destructive |

### Users

| Tool | Description | Effect |
|---|---|---|
| `list_users` | List system users | read-only |
| `list_active_users` | List currently active user sessions | read-only |

### Log

| Tool | Description | Effect |
|---|---|---|
| `get_log` | Get recent system log entries | read-only |

### VPN

| Tool | Description | Effect |
|---|---|---|
| `list_wireguard_peers` | List WireGuard peers | read-only |
| `list_ipsec_peers` | List IPsec peers | read-only |
| `list_active_vpn_sessions` | List active PPP/L2TP/SSTP/PPTP VPN sessions | read-only |

### Wireless

| Tool | Description | Effect |
|---|---|---|
| `list_wifi_interfaces` | List WiFi interfaces (RouterOS 7.13+ wifi or legacy wireless) | read-only |
| `list_wifi_clients` | List connected wireless clients | read-only |

### Diagnostics

| Tool | Description | Effect |
|---|---|---|
| `ping` | Ping a host from the router | read-only |
| `traceroute` | Traceroute to a host from the router | read-only |

### Files

| Tool | Description | Effect |
|---|---|---|
| `list_files` | List files on the router | read-only |
| `get_file_contents` | Get the contents of a file on the router | read-only |
| `create_file` | Create or overwrite a text file on the router | destructive |
| `remove_file` | Remove a file from the router | destructive |
| `fetch_url` | Download a file from a URL to the router | destructive |

### Export / import

| Tool | Description | Effect |
|---|---|---|
| `export_configuration` | Export router configuration. RouterOS cannot stream the export over the API, so it is written to a file on the router and read back: exports up to 4095 bytes are returned as text, larger ones stay on the router as an .rsc file (fetch it with download_file). Pass 'file' to keep the export under a name of your choice. | changes state |
| `import_configuration` | Import a configuration file on the router | destructive |

### FTP file transfer

| Tool | Description | Effect |
|---|---|---|
| `upload_file` | Upload a local file to the router via FTP | destructive |
| `download_file` | Download a file from the router via FTP | destructive |
| `list_ftp_files` | List files on the router via FTP | read-only |
| `delete_ftp_file` | Delete a file on the router via FTP | destructive |

### Raw command

| Tool | Description | Effect |
|---|---|---|
| `execute_command` | Execute an arbitrary RouterOS API command. Use this for any operation not covered by the specific tools. | destructive |


## Resources

MCP resources provide read-only access to router data via URI templates (plain text):

| URI template | Name | Data |
|---|---|---|
| `mikrotik://{router}/identity` | Router Identity | Get router identity |
| `mikrotik://{router}/system/resource` | System Resource | Get system resource information |
| `mikrotik://{router}/interfaces` | Interfaces | List all interfaces |
| `mikrotik://{router}/ip/addresses` | IP Addresses | List all IP addresses |
| `mikrotik://{router}/ip/routes` | Routes | List routing table |
| `mikrotik://{router}/firewall/filter` | Firewall Filter | List firewall filter rules |
| `mikrotik://{router}/firewall/nat` | Firewall NAT | List NAT rules |
| `mikrotik://{router}/dhcp/leases` | DHCP Leases | List DHCP leases |
| `mikrotik://{router}/dns/static` | DNS Static | List static DNS entries |
| `mikrotik://{router}/arp` | ARP Table | List ARP table |
| `mikrotik://{router}/log` | System Log | Get recent log entries |
| `mikrotik://{router}/firewall/raw` | Firewall Raw | List firewall raw rules (pre-connection tracking) |
| `mikrotik://{router}/firewall/mangle` | Firewall Mangle | List firewall mangle rules |
| `mikrotik://{router}/firewall/address-list` | Firewall Address List | List firewall address list entries |
| `mikrotik://{router}/routing/tables` | Routing Tables | List routing tables |
| `mikrotik://{router}/routing/rules` | Routing Rules | List routing rules |
| `mikrotik://{router}/files` | Files | List files |
| `mikrotik://{router}/routing/bgp/instances` | BGP Instances | List BGP instances |
| `mikrotik://{router}/routing/bgp/connections` | BGP Connections | List BGP connections |
| `mikrotik://{router}/routing/bgp/sessions` | BGP Sessions | List active BGP sessions |
| `mikrotik://{router}/routing/bgp/templates` | BGP Templates | List BGP templates |
| `mikrotik://{router}/routing/ospf/instances` | OSPF Instances | List OSPF instances |
| `mikrotik://{router}/routing/ospf/areas` | OSPF Areas | List OSPF areas |
| `mikrotik://{router}/routing/ospf/interfaces` | OSPF Interfaces | List active OSPF interfaces |
| `mikrotik://{router}/routing/ospf/neighbors` | OSPF Neighbors | List OSPF neighbors |
| `mikrotik://{router}/routing/ospf/lsa` | OSPF LSA | List OSPF LSA database |


## Prompts

| Prompt | Arguments | Description |
|---|---|---|
| `diagnose_connectivity` | `targetHost`*, `router` | Step-by-step connectivity troubleshooting |
| `diagnose_routing` | `protocol`* (`bgp`/`ospf`), `router` | Guided BGP or OSPF diagnostics |
| `security_audit` | `router` | Basic security configuration review |
| `configure_basic_firewall` | `wanInterface`*, `lanSubnet`*, `router` | Guided firewall setup for WAN/LAN (review before applying: it adds input-chain drop rules) |

## Docker

### Build

```bash
docker build -f local-environment/docker/Dockerfile -t mikrotik-mcp .
```

### Run (stdio)

```bash
docker run -i --rm \
  -e MIKROTIK__Routers__0__Name=office \
  -e MIKROTIK__Routers__0__Host=192.168.88.1 \
  -e MIKROTIK__Routers__0__Port=8729 \
  -e MIKROTIK__Routers__0__Username=admin \
  -e MIKROTIK__Routers__0__Password=secret \
  mikrotik-mcp
```

Add `-e MIKROTIK__Routers__0__ValidateCertificate=false` for a router with a self-signed certificate (see [TLS certificate validation](#tls-certificate-validation)).

### Run with a routers file

Keep the [routers file](#routers-file) on your machine and mount it at `/config/routers.json`; no image rebuild and no `appsettings.json` edits are needed:

```bash
docker run -i --rm -v "$HOME/mikrotik/routers.json:/config/routers.json:ro" mikrotik-mcp
```

```powershell
docker run -i --rm -v "${env:USERPROFILE}\mikrotik\routers.json:/config/routers.json:ro" mikrotik-mcp
```

Create the file before starting the container (if the host path does not exist, Docker creates an empty *directory* in its place and the server starts without routers). To use another path inside the container, set `-e MIKROTIK_ROUTERS_FILE=/path/in/container.json`. As an MCP server in Claude Code (`.mcp.json`):

```json
{
  "mcpServers": {
    "mikrotik": {
      "command": "docker",
      "args": ["run", "-i", "--rm", "-v", "/home/me/mikrotik/routers.json:/config/routers.json:ro", "mikrotik-mcp"]
    }
  }
}
```

### Trust a router CA in the image

To validate certificates issued by your own CA (see [TLS certificate validation](#tls-certificate-validation)), add the CA to the image's trust store:

```dockerfile
FROM mikrotik-mcp
COPY api-ca.crt /usr/local/share/ca-certificates/
RUN update-ca-certificates
```

```bash
docker build -t mikrotik-mcp-trusted .
```

### docker compose

Build the image once (see above), then run with `-T`. Compose reuses the `mikrotik-mcp` image; if it had to build it, the build progress would be written to the MCP stdout stream and break the session.

```bash
cd local-environment/docker
MIKROTIK_HOST=192.168.88.1 MIKROTIK_USER=admin MIKROTIK_PASSWORD=secret docker compose run --rm -T mikrotik-mcp
```

| Variable | Default | Description |
|---|---|---|
| `MIKROTIK_HOST` | *(required)* | Router IP or hostname (use `host.docker.internal` for a router published on the Docker host) |
| `MIKROTIK_PORT` | `8729` | API port |
| `MIKROTIK_USER` | `admin` | Username |
| `MIKROTIK_PASSWORD` | *(empty)* | Password |
| `MIKROTIK_USE_SSL` | `true` | Use API-SSL |
| `MIKROTIK_VALIDATE_CERTIFICATE` | `true` | Validate the API-SSL certificate (`false` accepts a self-signed one) |
| `MIKROTIK_NAME` | `default` | Connection name |

To use a routers file with compose instead, uncomment the `volumes:` entry in `local-environment/docker/docker-compose.yml` and remove the `MIKROTIK__Routers__0__*` lines (environment variables override `Routers[0]` of the file).

See [local-environment/README.md](local-environment/README.md) for a disposable RouterOS CHR test router in Docker.

## Architecture

```
┌─────────────────────────────────────────────────┐
│                  MCP Host                       │
│        (Claude Code / Copilot / etc.)           │
└──────────────────┬──────────────────────────────┘
                   │ stdio (JSON-RPC 2.0)
┌──────────────────▼──────────────────────────────┐
│            MikroTik MCP Server                  │
│  ┌──────────┐ ┌───────────┐ ┌───────────────┐   │
│  │141 Tools │ │26 Resource│ │  4 Prompts    │   │
│  └────┬─────┘ └─────┬─────┘ └──────┬────────┘   │
│  ┌────▼─────────────▼──────────────▼─────────┐  │
│  │          Router Manager Service           │  │
│  │ (credential-aware pool, multi-router,     │  │
│  │  keepalive, reconnect on use)             │  │
│  └──────────────────┬────────────────────────┘  │
│  ┌──────────────────▼────────────────────────┐  │
│  │        RouterOS API Client Library        │  │
│  │ (tagged multiplexing, timeouts, cancel)   │  │
│  └───────────────────────────────────────────┘  │
└──────────────────────────────────────────────────┘
                   │ TCP/TLS (8728/8729)
         ┌─────────▼──────────┐
         │   MikroTik Router  │
         │   (RouterOS 7.x)   │
         └────────────────────┘
```

## Development

### Build and unit tests

```bash
dotnet build
dotnet test --filter "Category!=Integration"      # no router needed
```

### Integration tests (need a RouterOS CHR)

```bash
cd local-environment/docker && docker compose -f docker-compose.chr.yml up -d
dotnet test --filter "Category=Integration"
```

### End-to-end validation

[docs/E2E-TEST-PLAN.md](docs/E2E-TEST-PLAN.md) drives the real server over stdio against a real RouterOS CHR and checks every result with an independent oracle (RouterOS REST). Run reports are written to `docs/test-runs/<run-id>/`, which is git-ignored (raw logs and session transcripts stay on the machine that ran them). Every finding from past runs is fixed and pinned by regression tests (`E2eRound2RegressionTests`, `InputValidationRegressionTests`, `ToolBehaviourRegressionTests`).

### Project structure

```
src/
  MikroTik.RouterOs.Api/     # RouterOS binary API client library
    Protocol/                 # Wire protocol (word encoding, sentences)
    Connection/               # TCP/TLS connection, credential-aware connection pool
    Authentication/           # RouterOS 7.x login handler
    Commands/                 # Command builder, query builder, result parser
    Ftp/                      # Passive-mode FTP client
    Exceptions/               # Typed exceptions (API, connection, timeout, fatal)
  MikroTik.Mcp/              # MCP server application
    Tools/                    # All MCP tool implementations
    Resources/                # MCP resource templates
    Prompts/                  # MCP prompt templates
    Services/                 # Router manager
    Configuration/            # Options models, configuration sources
    Helpers/                  # Formatting, input validation, request filters
tests/
  MikroTik.RouterOs.Api.Tests/  # Protocol, client, pool and FTP tests (mock RouterOS server)
  MikroTik.Mcp.Tests/           # Tool, resource, prompt and helper tests
local-environment/docker/      # Dockerfile, compose files, RouterOS CHR test router
docs/                          # Plan, specification, E2E test plan and run reports
```

## Security Notes

- **API-SSL** is the default for `connect` (port 8729). Plain-text API (8728) is supported but sends credentials unencrypted.
- **API-SSL certificates are validated** by default (trusted chain + matching host name), and a rejected certificate is detected before any credentials are sent. `ValidateCertificate=false` (per router) or `validateCertificate=false` (`connect`) accepts any certificate: still encrypted, but not authenticated. Prefer a certificate from your own CA (see [TLS certificate validation](#tls-certificate-validation)).
- Credentials in `appsettings.json` are for local development. In production, use environment variables, a secret store, or a [routers file](#routers-file) kept outside the repository with restrictive permissions and mounted read-only.
- **`execute_command` is unrestricted**: it can run any API command with the connecting user's rights (including creating users or changing services). `upload_file` / `download_file` read and write any local path the server process can access. Connect with a dedicated RouterOS user whose group limits what the agent may do - the server honours it (a read-only user's writes are rejected by the router).
- Router-supplied text (identity, comments, log lines) is returned to the model verbatim; treat it as untrusted data.
- `reboot_router` requires `confirm=true`; MCP hosts can use the tool annotations (`destructiveHint`) to ask the user first.
- The RouterOS binary API protocol is structured (not text-based CLI), which inherently mitigates command injection risks.

## Requirements

- .NET 10 SDK
- MikroTik RouterOS 7.x (end-to-end tested with 7.20.4)
- API or API-SSL service enabled on the router

## License

[MIT](LICENSE)
