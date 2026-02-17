# MikroTik MCP Server - Development TODOs

## Phase 1: Project Scaffolding & RouterOS API Client

### 1.1 - Solution Setup

- [x] Create solution file `MikroTik-MCP.sln`
- [x] Create `global.json` to pin .NET 10 SDK
- [x] Create `Directory.Build.props` with shared build settings
- [x] Create `Directory.Packages.props` with central package management
- [x] Create `.gitignore` for .NET projects
- [x] Create `.editorconfig` for code style
- [x] Create `src/MikroTik.RouterOs.Api/` class library project
- [x] Create `src/MikroTik.Mcp/` console application project
- [x] Create `tests/MikroTik.RouterOs.Api.Tests/` xUnit test project
- [x] Create `tests/MikroTik.Mcp.Tests/` xUnit test project
- [x] Add all projects to the solution
- [x] Add NuGet package references (ModelContextProtocol, Hosting, xUnit, NSubstitute, AwesomeAssertions)
- [x] Add project references (MCP → API client; tests → respective projects)
- [x] Verify `dotnet build` succeeds
- [x] Verify `dotnet test` succeeds (no tests yet, but runner works)

### 1.2 - RouterOS Wire Protocol

- [x] Create `Protocol/ApiConstants.cs` - protocol constants (default ports, encoding thresholds)
- [x] Create `Protocol/ApiWordEncoder.cs` - word length encoding (1-5 byte variable length)
- [x] Create `Protocol/ApiWordDecoder.cs` - word length decoding
- [x] Create `Protocol/ApiSentence.cs` - sentence model (list of string words)
- [x] Create `Protocol/ApiSentenceWriter.cs` - write sentences to stream (async)
- [x] Create `Protocol/ApiSentenceReader.cs` - read sentences from stream (async)
- [x] Write unit tests: `ApiWordEncoderTests.cs` - all length ranges (0-127, 128-16383, etc.)
- [x] Write unit tests: `ApiWordDecoderTests.cs` - decode all length ranges + edge cases
- [x] Write unit tests: `ApiSentenceWriterTests.cs` - write full sentences with terminator
- [x] Write unit tests: `ApiSentenceReaderTests.cs` - read sentences, handle empty, multi-word
- [x] Verify all protocol tests pass (45 tests passing)

### 1.3 - Word Types & Command Building

- [x] Create `Commands/ApiCommand.cs` - fluent command builder (Word types handled via ApiSentence string model)
- [x] Create `Commands/ApiQueryBuilder.cs` - query filter builder (equals, gt, lt, logic ops)
- [x] Create `Commands/ApiCommandResult.cs` - parsed result (list of dictionaries)
- [x] Response parsing integrated into `RouterOsApiClient` (handles !re, !done, !trap, !fatal)
- [x] Write unit tests: `ApiCommandTests.cs` - command building, serialization to words
- [x] Write unit tests: `ApiQueryBuilderTests.cs` - query filter generation
- [x] Verify all 63 tests pass

### 1.4 - Exceptions

- [x] Create `Exceptions/RouterOsException.cs` - base exception
- [x] Create `Exceptions/RouterOsApiException.cs` - API error from !trap (category, message)
- [x] Create `Exceptions/RouterOsConnectionException.cs` - connection/network errors
- [x] Create `Exceptions/RouterOsFatalException.cs` - fatal error from !fatal

### 1.5 - Connection & Authentication

- [x] Create `Connection/ConnectionOptions.cs` - host, port, username, password, useSsl, timeouts
- [x] Create `Connection/ConnectionState.cs` - enum (Disconnected, Connecting, Authenticating, Connected, Faulted)
- [x] Create `Connection/IRouterOsConnection.cs` - low-level connection interface
- [x] Create `Connection/RouterOsConnection.cs` - TCP/TLS connection with SslStream
- [x] Create `Authentication/LoginHandler.cs` - RouterOS 7.x plain-text login
- [x] Create `IRouterOsApiClient.cs` - high-level client interface
- [x] Create `RouterOsApiClient.cs` - high-level client implementation (execute, stream)
- [ ] Write integration tests with mock TCP server: connect, authenticate, execute commands
- [x] Verify all tests pass

### 1.6 - Connection Pool

- [x] Create `Connection/RouterOsConnectionPool.cs` - pool connections per router
- [ ] Add keepalive mechanism (periodic /system/identity/print)
- [ ] Add automatic reconnection with exponential backoff

## Phase 2: MCP Server Core & Essential Tools

### 2.1 - MCP Server Bootstrap

- [x] Create `Program.cs` with Host.CreateEmptyApplicationBuilder
- [x] Register MCP server (AddMcpServer, WithStdioServerTransport, WithToolsFromAssembly)
- [x] Create `Configuration/MikroTikOptions.cs` - root config model
- [x] Create `Configuration/RouterConfig.cs` - per-router config model
- [x] Register configuration binding (appsettings.json + env vars)
- [x] Register RouterOS services in DI (IRouterManager, etc.)
- [x] Create `appsettings.json` with defaults
- [x] Create `Services/IRouterManager.cs` - interface
- [x] Create `Services/RouterManager.cs` - implementation
- [x] Create `Helpers/ResponseFormatter.cs` - format API responses as text tables
- [ ] Create `Helpers/InputValidator.cs` - validate tool input parameters
- [ ] Verify the MCP server starts and responds to initialize handshake

### 2.2 - Connection Management Tools

- [x] Create `Tools/ConnectionTools.cs` - connect, disconnect, list_connections
- [ ] Write tests for ConnectionTools

### 2.3 - System Tools

- [x] Create `Tools/SystemTools.cs` - get_identity, set_identity, get_system_resource, get_routerboard_info, get_system_health, get_clock, reboot_router
- [ ] Write tests for SystemTools

### 2.4 - Interface Tools

- [x] Create `Tools/InterfaceTools.cs` - list_interfaces, get_interface, enable/disable, set_comment, get_traffic
- [ ] Write tests for InterfaceTools

### 2.5 - IP Address Tools

- [x] Create `Tools/IpAddressTools.cs` - list, add, remove, set IP addresses
- [ ] Write tests for IpAddressTools

## Phase 3: Networking & Security Tools

### 3.1 - Firewall Tools

- [x] Create `Tools/FirewallTools.cs` - filter rules, NAT rules, connections
- [ ] Write tests for FirewallTools

### 3.2 - DHCP Tools

- [x] Create `Tools/DhcpTools.cs` - servers, leases, networks
- [ ] Write tests for DhcpTools

### 3.3 - DNS Tools

- [x] Create `Tools/DnsTools.cs` - settings, static entries, cache, flush
- [ ] Write tests for DnsTools

### 3.4 - Routing Tools

- [x] Create `Tools/RoutingTools.cs` - routes
- [ ] Write tests for RoutingTools

### 3.5 - ARP Tools

- [x] Create `Tools/ArpTools.cs` - ARP table, static entries
- [ ] Write tests for ArpTools

## Phase 4: Advanced Features & Diagnostics

### 4.1 - Diagnostic Tools

- [x] Create `Tools/DiagnosticTools.cs` - ping, traceroute
- [ ] Write tests for DiagnosticTools

### 4.2 - Wireless Tools

- [x] Create `Tools/WirelessTools.cs` - WiFi interfaces, clients
- [ ] Write tests for WirelessTools

### 4.3 - VPN Tools

- [x] Create `Tools/VpnTools.cs` - WireGuard, IPsec, active VPN sessions
- [ ] Write tests for VpnTools

### 4.4 - Bridge & VLAN Tools

- [x] Create `Tools/BridgeVlanTools.cs` - bridges, ports, VLANs
- [ ] Write tests for BridgeVlanTools

### 4.5 - Queue Tools

- [x] Create `Tools/QueueTools.cs` - simple queues
- [ ] Write tests for QueueTools

### 4.6 - User Tools

- [x] Create `Tools/UserTools.cs` - users, active sessions
- [ ] Write tests for UserTools

### 4.7 - Log Tools

- [x] Create `Tools/LogTools.cs` - system log
- [ ] Write tests for LogTools

## Phase 5: Resources, Prompts & Polish

### 5.1 - Raw Command Tool

- [x] Create `Tools/RawCommandTools.cs` - execute_command (arbitrary API commands)
- [ ] Write tests for RawCommandTools

### 5.2 - MCP Resources

- [x] Create `Resources/RouterResources.cs` - URI template resources for router data
- [ ] Write tests for RouterResources

### 5.3 - MCP Prompts

- [x] Create `Prompts/DiagnosticPrompts.cs` - diagnose_connectivity, security_audit, configure_basic_firewall
- [ ] Write tests for DiagnosticPrompts

### 5.4 - Docker Support

- [x] Create `docker/Dockerfile` (multi-stage, Ubuntu-based runtime)
- [x] Create `docker/docker-compose.yml`
- [ ] Verify Docker build succeeds
- [ ] Verify Docker run with stdio works

### 5.5 - Documentation & Final Polish

- [x] Create `README.md` with usage examples, configuration, Claude Desktop/Code setup
- [x] Create `LICENSE` (MIT)
- [ ] Final review and cleanup
