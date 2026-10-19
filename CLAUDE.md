# MikroTik MCP Server — Project Instructions

## What Is This Project?

An MCP (Model Context Protocol) server written in C# / .NET 10 that connects to MikroTik RouterOS 7.x
devices via the native RouterOS API protocol (TCP binary, ports 8728/8729). It exposes router management
capabilities as MCP tools, resources, and prompts for AI agents (Claude Code, Copilot, etc.).

## Documentation

Read the docs in order before implementing:

1. `docs/PLAN.md` — Implementation plan, phases, architecture, tech stack
2. `docs/PROJECT-STRUCTURE.md` — Solution layout, file structure, project files, key interfaces
3. `docs/ROUTEROS-API-REFERENCE.md` — RouterOS API wire protocol specification
4. `docs/MCP-TOOLS-SPECIFICATION.md` — All MCP tools, parameters, API mappings
5. `docs/TODOs.md` — Step by step TODOs detailing the development steps

During the cource of development, new steps should be added to the TODOs.md file, and detailed as needed,
with pending status. Each step that is being done should be marked in progress, and after finished should
be marked as done, so the progress can be tracked at all the times.

## Key Technical Decisions

- **Custom RouterOS API client** — Do NOT use tik4net. Build a modern async client using `Stream`,
  `CancellationToken`, and `IAsyncEnumerable`. See `docs/ROUTEROS-API-REFERENCE.md` for the wire protocol.
- **Official MCP C# SDK** — Use the `ModelContextProtocol` NuGet package (may need `--prerelease`).
  Use `Host.CreateEmptyApplicationBuilder` (NOT `CreateDefaultBuilder`) for stdio transport.
- **Never write to stdout** — All logging must go to stderr. Never use `Console.WriteLine()`.
- **Tool return format** — Return human-readable formatted text, not raw JSON.
- **Multi-router** — Support connecting to multiple routers simultaneously via `IRouterManager`.

## Build & Run

```bash
# Build
dotnet build

# Run locally (stdio MCP server)
dotnet run --project src/MikroTik.Mcp

# Run tests
dotnet test

# Docker build
docker build -f docker/Dockerfile -t mikrotik-mcp .

# Docker run (stdio)
docker run -i --rm mikrotik-mcp
```

## E2E / Docker images

Stale local images are never a reason to work around anything: before running an E2E test it is always OK to
rebuild, pull or re-tag (`docker build ... -t mikrotik-mcp:latest`, `docker pull evilfreelancer/docker-routeros:latest`,
`docker compose up -d --build`), including overwriting a stale `mikrotik-mcp:latest`. See `docs/E2E-TEST-PLAN.md` §4.1.

## Code Style

- Use `file-scoped namespaces`
- Use `primary constructors` where appropriate
- Use `required` properties for mandatory configuration
- Use `[Description("...")]` attributes on all tool methods and parameters
- Prefer `readonly record struct` for simple data types
- All async methods must accept `CancellationToken`
