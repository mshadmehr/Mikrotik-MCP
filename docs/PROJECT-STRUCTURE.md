# MikroTik MCP Server - Project Structure

## Solution Layout

```
MikroTik-MCP/
│
├── MikroTik-MCP.sln                          # Solution file
├── global.json                                # Pin .NET SDK version
├── Directory.Build.props                      # Shared MSBuild properties
├── Directory.Packages.props                   # Central package management
├── .editorconfig                              # Code style rules
├── .gitignore                                 # Git ignore rules
├── CLAUDE.md                                  # Claude Code project instructions
├── README.md                                  # Project documentation
├── LICENSE                                    # License file (MIT)
│
├── docs/                                      # Documentation
│   ├── PLAN.md                                # This implementation plan
│   ├── PROJECT-STRUCTURE.md                   # This file
│   ├── ROUTEROS-API-REFERENCE.md              # RouterOS API protocol reference
│   └── MCP-TOOLS-SPECIFICATION.md             # Detailed MCP tool specifications
│
├── src/
│   ├── MikroTik.RouterOs.Api/                 # RouterOS API client library
│   │   ├── MikroTik.RouterOs.Api.csproj
│   │   │
│   │   ├── Protocol/                          # Wire protocol implementation
│   │   │   ├── ApiWordEncoder.cs              # Word length encoding (1-5 bytes)
│   │   │   ├── ApiWordDecoder.cs              # Word length decoding
│   │   │   ├── ApiSentence.cs                 # Sentence (list of words)
│   │   │   ├── ApiSentenceReader.cs           # Read sentences from stream
│   │   │   ├── ApiSentenceWriter.cs           # Write sentences to stream
│   │   │   └── ApiConstants.cs                # Protocol constants
│   │   │
│   │   ├── Words/                             # Word type representations
│   │   │   ├── ApiWord.cs                     # Base word type
│   │   │   ├── CommandWord.cs                 # Command word (/path/to/command)
│   │   │   ├── AttributeWord.cs              # Attribute word (=key=value)
│   │   │   ├── ApiAttributeWord.cs            # API attribute (.tag=, .proplist=)
│   │   │   ├── QueryWord.cs                   # Query word (?key=value)
│   │   │   └── ReplyWord.cs                   # Reply word (!done, !re, !trap, !fatal)
│   │   │
│   │   ├── Commands/                          # Command building
│   │   │   ├── ApiCommand.cs                  # Fluent command builder
│   │   │   ├── ApiQueryBuilder.cs             # Query filter builder
│   │   │   └── ApiCommandResult.cs            # Parsed command result
│   │   │
│   │   ├── Responses/                         # Response handling
│   │   │   ├── ApiResponse.cs                 # Base response type
│   │   │   ├── ApiResultSentence.cs           # !re sentence (data row)
│   │   │   ├── ApiDoneSentence.cs             # !done sentence
│   │   │   ├── ApiTrapSentence.cs             # !trap sentence (error)
│   │   │   └── ApiFatalSentence.cs            # !fatal sentence
│   │   │
│   │   ├── Connection/                        # Connection management
│   │   │   ├── IRouterOsConnection.cs         # Connection interface
│   │   │   ├── RouterOsConnection.cs          # TCP/TLS connection implementation
│   │   │   ├── ConnectionOptions.cs           # Connection configuration
│   │   │   ├── ConnectionState.cs             # Connection state enum
│   │   │   └── RouterOsConnectionPool.cs      # Connection pooling
│   │   │
│   │   ├── Authentication/                    # Authentication
│   │   │   └── LoginHandler.cs                # RouterOS 7.x plain-text login
│   │   │
│   │   ├── Exceptions/                        # Exception types
│   │   │   ├── RouterOsException.cs           # Base exception
│   │   │   ├── RouterOsApiException.cs        # API error (!trap)
│   │   │   ├── RouterOsConnectionException.cs # Connection error
│   │   │   └── RouterOsFatalException.cs      # Fatal error (!fatal)
│   │   │
│   │   └── IRouterOsApiClient.cs              # High-level client interface
│   │   └── RouterOsApiClient.cs               # High-level client implementation
│   │
│   └── MikroTik.Mcp/                         # MCP Server application
│       ├── MikroTik.Mcp.csproj
│       ├── Program.cs                         # Entry point, host builder
│       │
│       ├── Configuration/                     # Configuration models
│       │   ├── ConfigurationSetup.cs          # Sources: appsettings.json, routers file, env vars
│       │   ├── MikroTikOptions.cs             # Root configuration
│       │   └── RouterConfig.cs                # Per-router configuration (incl. ValidateCertificate)
│       │
│       ├── Services/                          # Core services
│       │   ├── IRouterManager.cs              # Router management interface
│       │   └── RouterManager.cs               # Multi-router connection manager
│       │
│       ├── Tools/                             # MCP Tool definitions
│       │   ├── ConnectionTools.cs             # connect, disconnect, list_connections
│       │   ├── SystemTools.cs                 # get_identity, get_system_resource, etc.
│       │   ├── InterfaceTools.cs              # list_interfaces, enable/disable, etc.
│       │   ├── IpAddressTools.cs              # list/add/remove/set IP addresses
│       │   ├── FirewallTools.cs               # filter, NAT, mangle rules
│       │   ├── DhcpTools.cs                   # DHCP server, leases, networks
│       │   ├── DnsTools.cs                    # DNS settings, static entries, cache
│       │   ├── RoutingTools.cs                # Routes, BGP, OSPF
│       │   ├── ArpTools.cs                    # ARP table management
│       │   ├── DiagnosticTools.cs             # ping, traceroute, torch
│       │   ├── WirelessTools.cs               # WiFi interfaces, clients
│       │   ├── VpnTools.cs                    # IPsec, L2TP, WireGuard
│       │   ├── BridgeVlanTools.cs             # Bridges, VLANs
│       │   ├── QueueTools.cs                  # Simple queues, queue trees
│       │   ├── UserTools.cs                   # System users, active sessions
│       │   ├── LogTools.cs                    # System log
│       │   └── RawCommandTools.cs             # Raw API command execution
│       │
│       ├── Resources/                         # MCP Resource definitions
│       │   └── RouterResources.cs             # Router resource provider
│       │
│       ├── Prompts/                           # MCP Prompt definitions
│       │   └── DiagnosticPrompts.cs           # Diagnostic prompt templates
│       │
│       └── Helpers/                           # Utility classes
│           ├── ResponseFormatter.cs           # Format API responses for MCP output
│           └── InputValidator.cs              # Validate tool input parameters
│
├── tests/
│   ├── MikroTik.RouterOs.Api.Tests/           # API client unit tests
│   │   ├── MikroTik.RouterOs.Api.Tests.csproj
│   │   ├── Protocol/
│   │   │   ├── ApiWordEncoderTests.cs         # Word encoding tests
│   │   │   ├── ApiWordDecoderTests.cs         # Word decoding tests
│   │   │   ├── ApiSentenceReaderTests.cs      # Sentence reading tests
│   │   │   └── ApiSentenceWriterTests.cs      # Sentence writing tests
│   │   ├── Commands/
│   │   │   ├── ApiCommandTests.cs             # Command builder tests
│   │   │   └── ApiQueryBuilderTests.cs        # Query builder tests
│   │   ├── Responses/
│   │   │   └── ApiResponseParserTests.cs      # Response parsing tests
│   │   ├── Connection/
│   │   │   └── MockRouterOsServerTests.cs     # Integration tests with mock TCP server
│   │   └── Helpers/
│   │       └── MockRouterOsServer.cs          # Mock TCP server for testing
│   │
│   └── MikroTik.Mcp.Tests/                   # MCP server tests
│       ├── MikroTik.Mcp.Tests.csproj
│       └── Tools/
│           ├── ConnectionToolsTests.cs
│           ├── SystemToolsTests.cs
│           └── InterfaceToolsTests.cs
│
└── docker/
    ├── Dockerfile                             # Multi-stage Docker build
    └── docker-compose.yml                     # Docker Compose configuration
```

## Project Files

### global.json

```json
{
  "sdk": {
    "version": "10.0.100",
    "rollForward": "latestMinor"
  }
}
```

### Directory.Build.props

```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <LangVersion>latest</LangVersion>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <AnalysisLevel>latest-recommended</AnalysisLevel>
    <EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
  </PropertyGroup>
</Project>
```

### Directory.Packages.props

```xml
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
  </PropertyGroup>
  <ItemGroup>
    <!-- MCP SDK -->
    <PackageVersion Include="ModelContextProtocol" Version="*-*" />

    <!-- Hosting & DI -->
    <PackageVersion Include="Microsoft.Extensions.Hosting" Version="10.0.*" />
    <PackageVersion Include="Microsoft.Extensions.Options.ConfigurationExtensions" Version="10.0.*" />

    <!-- Testing -->
    <PackageVersion Include="Microsoft.NET.Test.Sdk" Version="17.*" />
    <PackageVersion Include="xunit" Version="2.*" />
    <PackageVersion Include="xunit.runner.visualstudio" Version="2.*" />
    <PackageVersion Include="NSubstitute" Version="5.*" />
    <PackageVersion Include="FluentAssertions" Version="7.*" />
    <PackageVersion Include="coverlet.collector" Version="6.*" />
  </ItemGroup>
</Project>
```

> **Note**: The `*` versions above are placeholders. When implementing, resolve these
> to actual latest stable versions using `dotnet add package` or NuGet search. The
> `ModelContextProtocol` package may still be prerelease — use `--prerelease` flag.

### MikroTik.RouterOs.Api.csproj

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <RootNamespace>MikroTik.RouterOs.Api</RootNamespace>
    <Description>Modern async .NET client for the MikroTik RouterOS API protocol</Description>
  </PropertyGroup>
</Project>
```

### MikroTik.Mcp.csproj

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <RootNamespace>MikroTik.Mcp</RootNamespace>
    <Description>MCP server for MikroTik RouterOS management</Description>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="ModelContextProtocol" />
    <PackageReference Include="Microsoft.Extensions.Hosting" />
    <PackageReference Include="Microsoft.Extensions.Options.ConfigurationExtensions" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\MikroTik.RouterOs.Api\MikroTik.RouterOs.Api.csproj" />
  </ItemGroup>
</Project>
```

### Dockerfile

```dockerfile
# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution and project files first (for layer caching)
COPY MikroTik-MCP.sln .
COPY Directory.Build.props .
COPY Directory.Packages.props .
COPY src/MikroTik.RouterOs.Api/MikroTik.RouterOs.Api.csproj src/MikroTik.RouterOs.Api/
COPY src/MikroTik.Mcp/MikroTik.Mcp.csproj src/MikroTik.Mcp/

# Restore dependencies
RUN dotnet restore src/MikroTik.Mcp/MikroTik.Mcp.csproj

# Copy everything else and build
COPY . .
RUN dotnet publish src/MikroTik.Mcp/MikroTik.Mcp.csproj \
    -c Release \
    -o /app \
    --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/runtime:10.0-alpine AS runtime
WORKDIR /app
COPY --from=build /app .

# Optional routers file mounted from the host (same shape as appsettings.json)
ENV MIKROTIK_ROUTERS_FILE=/config/routers.json

# MCP stdio transport requires stdin to stay open
ENTRYPOINT ["dotnet", "MikroTik.Mcp.dll"]
```

### docker-compose.yml

```yaml
services:
  mikrotik-mcp:
    build:
      context: ../
      dockerfile: docker/Dockerfile
    stdin_open: true
    # volumes:
    #   - ./routers.json:/config/routers.json:ro
    environment:
      - MIKROTIK__Routers__0__Name=${MIKROTIK_NAME:-default}
      - MIKROTIK__Routers__0__Host=${MIKROTIK_HOST:?Router host is required}
      - MIKROTIK__Routers__0__Port=${MIKROTIK_PORT:-8729}
      - MIKROTIK__Routers__0__Username=${MIKROTIK_USER:-admin}
      - MIKROTIK__Routers__0__Password=${MIKROTIK_PASSWORD:-}
      - MIKROTIK__Routers__0__UseSsl=${MIKROTIK_USE_SSL:-true}
      - MIKROTIK__Routers__0__ValidateCertificate=${MIKROTIK_VALIDATE_CERTIFICATE:-true}
```

## Key Interfaces

### IRouterOsApiClient

```csharp
namespace MikroTik.RouterOs.Api;

/// <summary>
/// High-level client for communicating with a MikroTik RouterOS device via the API protocol.
/// </summary>
public interface IRouterOsApiClient : IAsyncDisposable
{
    /// <summary>Current connection state.</summary>
    ConnectionState State { get; }

    /// <summary>Connect and authenticate to the router.</summary>
    Task ConnectAsync(ConnectionOptions options, CancellationToken ct = default);

    /// <summary>Disconnect from the router.</summary>
    Task DisconnectAsync(CancellationToken ct = default);

    /// <summary>Execute a command and return all result sentences.</summary>
    Task<ApiCommandResult> ExecuteAsync(ApiCommand command, CancellationToken ct = default);

    /// <summary>Execute a command and stream result sentences as they arrive.</summary>
    IAsyncEnumerable<ApiResultSentence> ExecuteStreamAsync(
        ApiCommand command, CancellationToken ct = default);

    /// <summary>Execute a command that modifies data (add/set/remove) and return the result.</summary>
    Task<ApiCommandResult> ExecuteMutationAsync(ApiCommand command, CancellationToken ct = default);
}
```

### IRouterManager

```csharp
namespace MikroTik.Mcp.Services;

/// <summary>
/// Manages connections to multiple MikroTik routers.
/// </summary>
public interface IRouterManager
{
    /// <summary>
    /// Connect to a router by name or host, returns the connection identifier.
    /// <paramref name="validateCertificate"/> = false accepts any API-SSL certificate (self-signed routers).
    /// </summary>
    Task<string> ConnectAsync(string host, int port, string username, string password,
        bool useSsl, bool validateCertificate, string? name = null, CancellationToken ct = default);

    /// <summary>Disconnect from a router.</summary>
    Task DisconnectAsync(string routerIdentifier, CancellationToken ct = default);

    /// <summary>Get a client for an active router connection.</summary>
    IRouterOsApiClient GetClient(string routerIdentifier);

    /// <summary>List all active connections.</summary>
    IReadOnlyList<RouterConnectionInfo> ListConnections();

    /// <summary>Get the default router client (first connected or pre-configured).</summary>
    IRouterOsApiClient GetDefaultClient();
}
```

## MCP Tool Pattern

All tools follow this pattern using the official C# MCP SDK:

```csharp
using ModelContextProtocol.Server;
using System.ComponentModel;

namespace MikroTik.Mcp.Tools;

[McpServerToolType]
public sealed class SystemTools
{
    [McpServerTool, Description("Get the identity (name) of a MikroTik router")]
    public static async Task<string> GetIdentity(
        IRouterManager routerManager,
        [Description("Router identifier (name or host). Leave empty for default router.")]
        string? router = null)
    {
        var client = router is null
            ? routerManager.GetDefaultClient()
            : routerManager.GetClient(router);

        var command = new ApiCommand("/system/identity/print");
        var result = await client.ExecuteAsync(command);

        return result.FirstOrDefault()?["name"] ?? "Unknown";
    }
}
```

## Response Formatting

Tool results should be formatted as human-readable text (for the LLM to interpret), not raw JSON. Use tables, lists, or structured text:

```
Interface: ether1
  Type: ether
  MAC: AA:BB:CC:DD:EE:FF
  MTU: 1500
  Running: yes
  Disabled: no
  TX: 1.2 GB
  RX: 3.4 GB
  Comment: WAN uplink
```

For list operations, use a tabular format:

```
Interfaces (5 total):
  # | Name    | Type   | Running | Disabled | Comment
  1 | ether1  | ether  | yes     | no       | WAN uplink
  2 | ether2  | ether  | yes     | no       | LAN
  3 | ether3  | ether  | no      | no       |
  4 | bridge1 | bridge | yes     | no       | Main bridge
  5 | wlan1   | wlan   | yes     | no       | WiFi 2.4GHz
```
