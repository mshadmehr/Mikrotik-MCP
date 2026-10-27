# RouterOS API Protocol Reference

This document serves as a technical reference for implementing the RouterOS API client library.
It covers the wire protocol, authentication, command structure, and response handling.

**Applicable to**: RouterOS 7.x (7.21 and later)
**Ports**: 8728 (plain API), 8729 (API-SSL / TLS)

## 1. Wire Protocol Overview

The RouterOS API is a **TCP-based, binary-framed, sentence-oriented** protocol.

- **Word**: A length-prefixed UTF-8 string. The atomic unit of the protocol.
- **Sentence**: An ordered sequence of words, terminated by a **zero-length word** (a single `0x00` byte).

All communication consists of sending and receiving sentences over a persistent TCP connection.

## 2. Word Length Encoding

Each word is preceded by its length encoded in a variable-length format (1 to 5 bytes):

| Length Range | Bytes | Bit Pattern |
|---|---|---|
| 0 — 0x7F (0-127) | 1 | `0xxxxxxx` |
| 0x80 — 0x3FFF (128-16383) | 2 | `10xxxxxx xxxxxxxx` |
| 0x4000 — 0x1FFFFF (16384-2097151) | 3 | `110xxxxx xxxxxxxx xxxxxxxx` |
| 0x200000 — 0xFFFFFFF (2097152-268435455) | 4 | `1110xxxx xxxxxxxx xxxxxxxx xxxxxxxx` |
| 0x10000000+ | 5 | `11110000 xxxxxxxx xxxxxxxx xxxxxxxx xxxxxxxx` |

### Encoding Algorithm (C# pseudocode)

```csharp
void EncodeLength(Stream stream, int length)
{
    if (length < 0x80)
    {
        stream.WriteByte((byte)length);
    }
    else if (length < 0x4000)
    {
        stream.WriteByte((byte)((length >> 8) | 0x80));
        stream.WriteByte((byte)(length & 0xFF));
    }
    else if (length < 0x200000)
    {
        stream.WriteByte((byte)((length >> 16) | 0xC0));
        stream.WriteByte((byte)((length >> 8) & 0xFF));
        stream.WriteByte((byte)(length & 0xFF));
    }
    else if (length < 0x10000000)
    {
        stream.WriteByte((byte)((length >> 24) | 0xE0));
        stream.WriteByte((byte)((length >> 16) & 0xFF));
        stream.WriteByte((byte)((length >> 8) & 0xFF));
        stream.WriteByte((byte)(length & 0xFF));
    }
    else
    {
        stream.WriteByte(0xF0);
        stream.WriteByte((byte)((length >> 24) & 0xFF));
        stream.WriteByte((byte)((length >> 16) & 0xFF));
        stream.WriteByte((byte)((length >> 8) & 0xFF));
        stream.WriteByte((byte)(length & 0xFF));
    }
}
```

### Decoding Algorithm (C# pseudocode)

```csharp
int DecodeLength(Stream stream)
{
    int b = stream.ReadByte();
    if (b == -1) throw new EndOfStreamException();

    if ((b & 0x80) == 0x00)        // 0xxxxxxx
        return b;

    if ((b & 0xC0) == 0x80)        // 10xxxxxx
        return ((b & 0x3F) << 8) | ReadByte(stream);

    if ((b & 0xE0) == 0xC0)        // 110xxxxx
        return ((b & 0x1F) << 16) | (ReadByte(stream) << 8) | ReadByte(stream);

    if ((b & 0xF0) == 0xE0)        // 1110xxxx
        return ((b & 0x0F) << 24) | (ReadByte(stream) << 16)
             | (ReadByte(stream) << 8) | ReadByte(stream);

    if (b == 0xF0)                 // 11110000
        return (ReadByte(stream) << 24) | (ReadByte(stream) << 16)
             | (ReadByte(stream) << 8) | ReadByte(stream);

    throw new InvalidDataException($"Invalid length encoding byte: 0x{b:X2}");
}
```

## 3. Sentence Structure

A sentence is a sequence of words terminated by a zero-length word (`0x00`).

### Client Sentence Structure (Command)

```
Word 1: Command word     (starts with /)          — REQUIRED, first
Word 2: Attribute word    (starts with =)          — optional, any order
Word 3: API attribute     (starts with .)          — optional, any order
Word 4: Query word        (starts with ?)          — optional, any order
...
Word N: Zero-length word  (0x00)                   — terminator
```

### Server Sentence Structure (Reply)

```
Word 1: Reply word        (starts with !)          — !re, !done, !trap, or !fatal
Word 2: Attribute word    (=key=value)             — data/error attributes
Word 3: API attribute     (.tag=N)                 — if request had a tag
...
Word N: Zero-length word  (0x00)                   — terminator
```

## 4. Word Types

### Command Word (client → router)
- First word of every client sentence
- Format: `/path/to/command`
- Examples: `/login`, `/interface/print`, `/ip/address/add`, `/system/reboot`

### Attribute Word
- Format: `=key=value`
- Passes named parameters
- The `.id` attribute references internal item IDs: `=.id=*1`
- Examples: `=address=192.168.1.1/24`, `=interface=ether1`, `=disabled=no`

### API Attribute Word
- Format: `.key=value`
- Controls API behavior, not passed to command engine
- `.tag=N` — tags a command for concurrent multiplexing
- `.proplist=name,type,mtu` — limits returned properties (column selection)

### Query Word (filtering)
- Format varies by operator
- Used with `print` and similar commands for server-side filtering

| Syntax | Meaning |
|---|---|
| `?key=value` | Equals |
| `?=key=value` | Equals (explicit) |
| `?>key=value` | Greater than |
| `?<key=value` | Less than |
| `?key` | Property exists (is set) |
| `?-key` | Property does NOT exist |
| `?#!` | Logical NOT (stack-based) |
| `?#&` | Logical AND (stack-based) |
| `?#\|` | Logical OR (stack-based) |

Query logic uses **stack-based (postfix/RPN)** evaluation:
```
Find interfaces named "ether1" OR "ether2":
  ?name=ether1
  ?name=ether2
  ?#|

Find enabled addresses on ether1:
  ?interface=ether1
  ?disabled=false
  ?#&
```

### Reply Word (router → client)

| Word | Meaning | Followed by |
|---|---|---|
| `!re` | Result entry (one per data row) | Attribute words with data |
| `!done` | Command completed | Optional `=ret=*ID` for add commands |
| `!trap` | Error/warning | `=category=N`, `=message=...` |
| `!fatal` | Fatal error (connection closes) | `=message=...` |

## 5. Authentication (RouterOS 7.x)

RouterOS 7 uses **plain-text login only**. The legacy challenge-response method is NOT supported.

### Login Flow

**Client sends:**
```
/login
=name=admin
=password=secretpassword
<zero-length word>
```

**Router replies on success:**
```
!done
<zero-length word>
```

**Router replies on failure:**
```
!trap
=message=invalid user name or password (6)
<zero-length word>
!done
<zero-length word>
```

### API-SSL (TLS)

- Port `8729` by default
- Standard TLS wrapping around the TCP connection
- API protocol is identical inside the TLS tunnel
- **Strongly recommended** since passwords are sent in plaintext
- Most routers use self-signed certificates. The client validates the certificate by default (chain trusted by the
  local machine, subject-alt-name matching the host) and refuses the connection before `/login` if it fails;
  `ConnectionOptions.ValidateCertificate = false` accepts any certificate
- Uses `SslStream` with a `RemoteCertificateValidationCallback` that records the `SslPolicyErrors` / chain status so the
  error names the problem (e.g. `UntrustedRoot`, host-name mismatch)
- A stock router has no certificate assigned to `api-ssl`; the handshake then fails with a TLS `HandshakeFailure` alert

## 6. Common API Commands

### Generic Operations Pattern

For any menu path `/path/to/menu`:

| Operation | Command | Purpose |
|---|---|---|
| List items | `/path/to/menu/print` | Read all items |
| Create item | `/path/to/menu/add` | Create new item, returns `=ret=*ID` |
| Modify item | `/path/to/menu/set` | Modify existing item (needs `=.id=`) |
| Delete item | `/path/to/menu/remove` | Delete item (needs `=.id=`) |
| Get property | `/path/to/menu/get` | Get specific property value |
| Listen | `/path/to/menu/listen` | Real-time change notifications (long-running) |
| Move | `/path/to/menu/move` | Reorder items (ordered lists like firewall) |
| Enable | `/path/to/menu/enable` | Shortcut for `set disabled=no` |
| Disable | `/path/to/menu/disable` | Shortcut for `set disabled=yes` |
| Comment | `/path/to/menu/comment` | Set comment on item |

### Frequently Used Paths

| Path | Description |
|---|---|
| `/system/identity` | Router name |
| `/system/resource` | CPU, memory, storage, uptime, version |
| `/system/routerboard` | Hardware info |
| `/system/health` | Temperature, voltage, fan speed |
| `/system/clock` | Date and time |
| `/system/history` | Configuration change history |
| `/system/logging` | Log configuration |
| `/log` | System log entries |
| `/interface` | All interfaces |
| `/interface/ethernet` | Ethernet interfaces |
| `/interface/bridge` | Bridge interfaces |
| `/interface/bridge/port` | Bridge ports |
| `/interface/vlan` | VLAN interfaces |
| `/interface/wireless` or `/interface/wifi` | WiFi (varies by RouterOS version) |
| `/ip/address` | IP addresses |
| `/ip/route` | Routing table |
| `/ip/firewall/filter` | Firewall filter rules |
| `/ip/firewall/nat` | NAT rules |
| `/ip/firewall/mangle` | Mangle rules |
| `/ip/firewall/connection` | Connection tracking |
| `/ip/dhcp-server` | DHCP servers |
| `/ip/dhcp-server/lease` | DHCP leases |
| `/ip/dhcp-server/network` | DHCP networks |
| `/ip/dns` | DNS settings |
| `/ip/dns/static` | Static DNS entries |
| `/ip/dns/cache` | DNS cache |
| `/ip/arp` | ARP table |
| `/ip/neighbor` | Neighbor discovery |
| `/ip/pool` | IP address pools |
| `/ip/service` | IP services (API, SSH, etc.) |
| `/queue/simple` | Simple queues |
| `/queue/tree` | Queue trees |
| `/user` | System users |
| `/user/active` | Active user sessions |
| `/tool/ping` | Ping tool |
| `/tool/traceroute` | Traceroute tool |
| `/tool/torch` | Traffic monitoring |
| `/tool/bandwidth-test` | Bandwidth test |
| `/tool/profile` | CPU profiling |
| `/tool/packet-sniffer` | Packet capture |
| `/interface/wireguard` | WireGuard interfaces |
| `/interface/wireguard/peers` | WireGuard peers |
| `/ip/ipsec/peer` | IPsec peers |
| `/ppp/active` | Active PPP sessions |

### Example: Print with Property Selection

```
/interface/print
.proplist=name,type,running,disabled,mtu,comment
<zero-length word>
```

### Example: Add with Attributes

```
/ip/address/add
=address=192.168.88.1/24
=interface=bridge1
=comment=LAN network
<zero-length word>
```

Response:
```
!done
=ret=*15
<zero-length word>
```

### Example: Set with ID

```
/interface/set
=.id=*1
=comment=Updated comment
<zero-length word>
```

### Example: Remove

```
/ip/address/remove
=.id=*15
<zero-length word>
```

### Example: Print with Query Filter

```
/ip/address/print
?interface=ether1
<zero-length word>
```

## 7. Tag System (Concurrent Commands)

Tags allow multiplexing multiple concurrent commands on one connection.

**Client sends (two concurrent commands):**
```
/interface/print
.tag=1
<zero-length word>

/ip/address/print
.tag=2
<zero-length word>
```

**Router replies (interleaved):**
```
!re
.tag=1
=name=ether1
...
<zero-length word>

!re
.tag=2
=address=192.168.1.1/24
...
<zero-length word>

!done
.tag=1
<zero-length word>

!done
.tag=2
<zero-length word>
```

### Canceling a Tagged Command

```
/cancel
=tag=1
<zero-length word>
```

## 8. Error Categories

| Category | Meaning |
|---|---|
| 0 | Missing item or similar |
| 1 | Argument value failure |
| 2 | Command execution interrupted |
| 3 | Scripting related failure |
| 4 | General failure |
| 5 | API related failure |
| 6 | TTY related failure |
| 7 | Return value from `:return` |

## 9. Data Types in Responses

| Type | Format | Examples |
|---|---|---|
| Boolean | `true`/`false` or `yes`/`no` | `=running=true`, `=disabled=no` |
| Integer | Decimal string | `=mtu=1500` |
| Duration | `[Nd]HH:MM:SS` | `=uptime=3d12:30:45` |
| IP Address | Dotted decimal [/prefix] | `=address=192.168.1.1/24` |
| MAC Address | `XX:XX:XX:XX:XX:XX` | `=mac-address=AA:BB:CC:DD:EE:FF` |
| Internal ID | `*` + hex number | `=.id=*1`, `=.id=*2A` |
| String | UTF-8 text | `=name=ether1` |

## 10. Connection Lifecycle

1. Open TCP connection (or TLS handshake for API-SSL on port 8729)
2. Send `/login` with credentials
3. Receive `!done` (success) or `!trap` + `!done` (failure)
4. Send command sentences, receive reply sentences (repeat)
5. Close TCP connection (or send `/quit`)

### Keepalive

The router may close idle connections after a timeout. Implement keepalive by periodically sending:
```
/system/identity/print
.tag=keepalive
<zero-length word>
```

And consuming the `!re` + `!done` response.

## 11. Wire Format Example (Byte Level)

Sending `/login` with `admin` / empty password:

```
Hex: 06 2F 6C 6F 67 69 6E
     0B 3D 6E 61 6D 65 3D 61 64 6D 69 6E
     0A 3D 70 61 73 73 77 6F 72 64 3D
     00

Breakdown:
  06                          → length 6
  2F 6C 6F 67 69 6E          → "/login"
  0B                          → length 11
  3D 6E 61 6D 65 3D 61 64 6D 69 6E → "=name=admin"
  0A                          → length 10
  3D 70 61 73 73 77 6F 72 64 3D    → "=password="
  00                          → zero-length word (sentence terminator)
```

Response (`!done`):
```
Hex: 05 21 64 6F 6E 65 00

Breakdown:
  05                → length 5
  21 64 6F 6E 65    → "!done"
  00                → sentence terminator
```
