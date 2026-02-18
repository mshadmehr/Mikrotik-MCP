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

# Build and run the MCP server (requires a router to connect to)
MIKROTIK_HOST=host.docker.internal MIKROTIK_PORT=12728 MIKROTIK_USE_SSL=false docker compose up --build
```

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
