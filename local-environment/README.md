# Local Environment

Local development environment for MikroTik MCP Server, including Docker Compose
for running a MikroTik CHR (Cloud Hosted Router) test instance.

## Prerequisites

- **Docker Desktop** (Windows/Mac) or Docker Engine (Linux)

## Docker Setup

Docker is the simplest way to run a MikroTik CHR test instance. The CHR requires `--privileged` mode
for QEMU/KVM emulation.

### Start the CHR Test Instance

```bash
cd local-environment/docker

# Start the MikroTik CHR test router
docker compose -f docker-compose.chr.yml up -d
```

This starts a MikroTik CHR container with:
- **API**: `localhost:12728`
- **API-SSL**: `localhost:12729`
- **SSH**: `localhost:12222`
- **WebFig**: `localhost:12080`
- **WinBox**: `localhost:12291`

### Verify It's Running

```bash
# Check the container is healthy
docker ps --filter "name=mikrotik-chr-test"

# Connect via SSH (default: admin / empty password)
ssh -p 12222 admin@127.0.0.1
```

The CHR takes ~30-60 seconds to fully boot (QEMU emulation). Wait for the API port to respond
before running integration tests.

### Run Integration Tests Against CHR

```bash
# From the repo root
dotnet test --filter "Category=Integration"
```

The tests connect to `localhost:12728` by default. Override with environment variables:

| Variable | Default | Description |
|----------|---------|-------------|
| `ROUTEROS_TEST_HOST` | `127.0.0.1` | CHR host address |
| `ROUTEROS_TEST_PORT` | `12728` | CHR API port |
| `ROUTEROS_TEST_USER` | `admin` | Login username |
| `ROUTEROS_TEST_PASSWORD` | *(empty)* | Login password |

### Build and Run the MCP Server

```bash
cd local-environment/docker

# Build the image once (keeps build output off the MCP stdio stream), then run against the CHR started above
docker build -f Dockerfile -t mikrotik-mcp ../..
MIKROTIK_HOST=host.docker.internal MIKROTIK_PORT=12728 MIKROTIK_USE_SSL=false docker compose run --rm -T mikrotik-mcp
```

The compose file passes `MIKROTIK__Routers__0__*` variables to the server (see the main README for the full list). Alternatively mount a routers file at `/config/routers.json` (commented `volumes:` entry in `docker-compose.yml`; main README, "Routers file"), for example:

```json
{ "MikroTik": { "Routers": [ { "Name": "chr", "Host": "host.docker.internal", "Port": 12728, "Username": "admin", "Password": "", "UseSsl": false } ] } }
```

### Notes on the CHR container

- The `evilfreelancer/docker-routeros` image hands the **container's Docker address to the RouterOS guest** (typically `172.20.0.2` on the compose network). Published ports (`127.0.0.1:12728` etc.) reach the guest through Docker's port mapping.
- **FTP** (`upload_file`, `download_file`, `list_ftp_files`, `delete_ftp_file`): the FTP control port can be published (add `"12021:21"`), but the passive *data* ports are random and cannot be published, so transfers from the host fail. Run the MCP server in a container on the same Docker network instead and connect to the guest address, e.g.
  `docker run -i --rm --network docker_default mikrotik-mcp` and `connect host=172.20.0.2 port=8728 useSsl=false`.
- **REST** (`http://127.0.0.1:12080/rest`, user `admin`, empty password) is handy as an independent view of the router's state when verifying tool results.
- A paused container (`docker pause mikrotik-chr-test`) is a convenient way to test timeouts; `docker restart` tests reconnection.
- A stock CHR has **no certificate** for `api-ssl`; create one (see the main README) before using `useSsl=true` against port 12729. The server validates it by default: a self-signed certificate needs `validateCertificate=false` (`MIKROTIK_VALIDATE_CERTIFICATE=false` with compose). To test with validation on, issue the certificate from a CA on the router (main README, "TLS certificate validation"), give it a subject-alt-name the server uses to reach the CHR (e.g. `DNS:host.docker.internal` from a container), and trust the CA in the image ("Trust a router CA in the image").

### Stop Everything

```bash
docker compose -f docker-compose.chr.yml down
```

## Default Credentials

A fresh MikroTik CHR instance uses:
- **Username:** `admin`
- **Password:** *(empty — just press Enter)*

## Troubleshooting

### Connection refused on API port
The CHR takes 30-60 seconds to boot. Wait and retry. Check with:
```bash
docker logs mikrotik-chr-test
```

### "already have such address/arp/lease" in tests
Leftover test data from a previous run. Clean up via SSH:
```bash
ssh -p 12222 admin@127.0.0.1
> /ip/address/remove [find where comment~"integration"]
> /ip/arp/remove [find where comment~"integration"]
> /system/identity/set name=MikroTik
```
