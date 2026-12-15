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
- [x] Response parsing integrated into `RouterOsApiClient` (handles !re, !done, !trap, !fatal, !empty)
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
- [x] Write integration tests with mock TCP server: connect, authenticate, execute commands
- [x] Verify all tests pass

### 1.6 - Connection Pool

- [x] Create `Connection/RouterOsConnectionPool.cs` - pool connections per router
- [x] Add keepalive mechanism (periodic /system/identity/print with .tag=keepalive)
- [x] Add automatic reconnection with exponential backoff (1s-60s with jitter)

### 1.7 - Protocol Hardening

- [x] Handle `!empty` response word (non-standard, sent by some RouterOS versions for empty results)
- [x] Fix `!trap` stream corruption: drain sentences until `!done` after `!trap` (RouterOS sends `!empty` between `!trap` and `!done`)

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

### 2.2 - Connection Management Tools

- [x] Create `Tools/ConnectionTools.cs` - connect, disconnect, list_connections
- [x] Write unit tests for ConnectionTools

### 2.3 - System Tools

- [x] Create `Tools/SystemTools.cs` - get_identity, set_identity, get_system_resource, get_routerboard_info, get_system_health, get_clock, reboot_router
- [x] Write unit tests for SystemTools
- [x] Write integration tests for SystemTools (against live CHR)

### 2.4 - Interface Tools

- [x] Create `Tools/InterfaceTools.cs` - list_interfaces, get_interface, enable/disable, set_comment, get_traffic
- [x] Write unit tests for InterfaceTools (17 tests)
- [x] Write integration tests for InterfaceTools (against live CHR)

### 2.5 - IP Address Tools

- [x] Create `Tools/IpAddressTools.cs` - list, add, remove, set IP addresses
- [x] Write unit tests for IpAddressTools
- [x] Write integration tests for IpAddressTools (against live CHR)

## Phase 3: Networking & Security Tools

### 3.1 - Firewall Tools

- [x] Create `Tools/FirewallTools.cs` - filter rules, NAT rules, connections
- [x] Write unit tests for FirewallTools
- [x] Write integration tests for FirewallTools (against live CHR)

### 3.2 - DHCP Tools

- [x] Create `Tools/DhcpTools.cs` - servers, leases, networks
- [x] Write unit tests for DhcpTools (14 tests)
- [x] Write integration tests for DhcpTools (against live CHR)

### 3.3 - DNS Tools

- [x] Create `Tools/DnsTools.cs` - settings, static entries, cache, flush
- [x] Write unit tests for DnsTools (16 tests)
- [x] Write integration tests for DnsTools (against live CHR)

### 3.4 - Routing Tools

- [x] Create `Tools/RoutingTools.cs` - routes
- [x] Write unit tests for RoutingTools (10 tests)
- [x] Write integration tests for RoutingTools (against live CHR)

### 3.5 - ARP Tools

- [x] Create `Tools/ArpTools.cs` - ARP table, static entries
- [x] Write unit tests for ArpTools (9 tests)
- [x] Write integration tests for ArpTools (against live CHR)

## Phase 4: Advanced Features & Diagnostics

### 4.1 - Diagnostic Tools

- [x] Create `Tools/DiagnosticTools.cs` - ping, traceroute
- [x] Write unit tests for DiagnosticTools (10 tests)
- [x] Write integration tests for DiagnosticTools (against live CHR)

### 4.2 - Wireless Tools

- [x] Create `Tools/WirelessTools.cs` - WiFi interfaces, clients
- [x] Write unit tests for WirelessTools (8 tests)
- [x] Write integration tests for WirelessTools (against live CHR — expects "no such command" on CHR)

### 4.3 - VPN Tools

- [x] Create `Tools/VpnTools.cs` - WireGuard, IPsec, active VPN sessions
- [x] Write unit tests for VpnTools (10 tests)
- [x] Write integration tests for VpnTools (against live CHR)

### 4.4 - Bridge & VLAN Tools

- [x] Create `Tools/BridgeVlanTools.cs` - bridges, ports, VLANs
- [x] Write unit tests for BridgeVlanTools (10 tests)
- [x] Write integration tests for BridgeVlanTools (against live CHR)

### 4.5 - Queue Tools

- [x] Create `Tools/QueueTools.cs` - simple queues
- [x] Write unit tests for QueueTools (8 tests)
- [x] Write integration tests for QueueTools (against live CHR)

### 4.6 - User Tools

- [x] Create `Tools/UserTools.cs` - users, active sessions
- [x] Write unit tests for UserTools (7 tests)
- [x] Write integration tests for UserTools (against live CHR)

### 4.7 - Log Tools

- [x] Create `Tools/LogTools.cs` - system log
- [x] Write unit tests for LogTools (7 tests)
- [x] Write integration tests for LogTools (against live CHR)

## Phase 5: Resources, Prompts & Polish

### 5.1 - Raw Command Tool

- [x] Create `Tools/RawCommandTools.cs` - execute_command (arbitrary API commands)
- [x] Write unit tests for RawCommandTools (10 tests)
- [x] Write integration tests for RawCommandTools (against live CHR)

### 5.2 - MCP Resources

- [x] Create `Resources/RouterResources.cs` - URI template resources for router data
- [x] Write unit tests for RouterResources (16 tests)
- [x] Write integration tests for RouterResources (against live CHR)

### 5.3 - MCP Prompts

- [x] Create `Prompts/DiagnosticPrompts.cs` - diagnose_connectivity, security_audit, configure_basic_firewall
- [x] Write unit tests for DiagnosticPrompts (12 tests)

### 5.4 - Input Validation

- [x] Create `Helpers/InputValidator.cs` - validate IP, CIDR, MAC, interface names, ports, command paths, firewall chains/actions, protocols, hostnames
- [x] Write unit tests for InputValidator (42 tests)

### 5.5 - Docker Support

- [x] Create `docker/Dockerfile` (multi-stage, Ubuntu-based runtime)
- [x] Create `docker/docker-compose.yml`
- [x] Verify Docker build succeeds
- [x] Verify Docker image runs (stdio MCP server — tested with JSON-RPC initialize handshake)

### 5.6 - Testing Infrastructure

- [x] Set up MikroTik CHR test instance (Docker: `evilfreelancer/docker-routeros:latest` on port 12728)
- [x] Create `RouterOsFixture` shared xUnit fixture for integration tests
- [x] Create `TestRouterManager` for tool-level integration testing
- [x] Write protocol diagnostic tests (sequential command isolation, error recovery, empty results)
- [x] All 605 tests passing (102 API unit + 416 MCP unit + 87 MCP integration)

### 5.7 - Documentation & Final Polish

- [x] Create `README.md` with usage examples, configuration, Claude Desktop/Code setup
- [x] Create `LICENSE` (MIT)
- [x] Create local-environment with Docker Compose configuration for CHR test instance
- [x] Final review and cleanup

## Phase 6: Extended Firewall Tools

### 6.1 - Firewall Mangle Tools

- [x] Create `Tools/FirewallMangleTools.cs` - list, add, remove, enable, disable, move mangle rules
- [x] Write unit tests: `FirewallMangleToolsTests.cs` (10 tests)
- [x] Write integration tests: `FirewallMangleToolsIntegrationTests.cs` (3 tests against live CHR)

### 6.2 - Firewall Address List Tools

- [x] Create `Tools/FirewallAddressListTools.cs` - list, add, remove address list entries
- [x] Write unit tests: `FirewallAddressListToolsTests.cs` (6 tests)
- [x] Write integration tests: `FirewallAddressListToolsIntegrationTests.cs` (3 tests against live CHR)

### 6.3 - Firewall Raw Tools

- [x] Create `Tools/FirewallRawTools.cs` - list, add, remove, enable, disable, move raw rules (pre-conntrack)
- [x] Write unit tests: `FirewallRawToolsTests.cs` (13 tests)
- [x] Write integration tests: `FirewallRawToolsIntegrationTests.cs` (3 tests against live CHR)
- [x] Add `mikrotik://{router}/firewall/raw` resource with unit + integration tests

### 6.4 - Input Validation Updates

- [x] Add `ValidateMangleAction()` to `InputValidator.cs`
- [x] Add `ValidateAddressListName()` to `InputValidator.cs`
- [x] Add `ValidateRoutingMark()` to `InputValidator.cs`
- [x] Write unit tests for new validators in `InputValidatorTests.cs`

## Phase 7: Advanced Routing

### 7.1 - Routing Table Tools

- [x] Create `Tools/RoutingTableTools.cs` - list, add, remove routing tables
- [x] Write unit tests: `RoutingTableToolsTests.cs`

### 7.2 - Routing Rule Tools

- [x] Add routing rule tools to `RoutingTableTools.cs` - list, add, remove routing rules
- [x] Write unit tests for routing rules in `RoutingTableToolsTests.cs` (10 tests total)
- [x] Write integration tests: `RoutingTableToolsIntegrationTests.cs` (4 tests against live CHR)

## Phase 8: Export/Import & File Operations

### 8.1 - File Management Tools

- [x] Create `Tools/FileTools.cs` - list_files, get_file_contents, create_file, remove_file, fetch_url (with mode param)
- [x] Write unit tests: `FileToolsTests.cs` (16 tests)
- [x] Write integration tests: `FileToolsIntegrationTests.cs` (4 tests against live CHR)

### 8.2 - Configuration Export Tool

- [x] Create `Tools/ExportImportTools.cs` - export_configuration (with show-sensitive, section, file params)
- [x] Write unit tests: `ExportImportToolsTests.cs` (6 tests)

### 8.3 - Configuration Import Tool

- [x] Add import_configuration to `ExportImportTools.cs`
- [x] Write unit tests for import in `ExportImportToolsTests.cs` (2 tests)
- [x] Write integration tests: `ExportImportToolsIntegrationTests.cs` (2 tests against live CHR)

### 8.4 - Fetch Tool

- [x] Add fetch_url to `FileTools.cs` - download files to router via /tool/fetch
- [x] Write unit tests for fetch_url (included in FileToolsTests)

### 8.5 - FTP Client for Binary File Transfer

- [x] Create `src/MikroTik.RouterOs.Api/Ftp/IFtpClient.cs` - FTP client interface
- [x] Create `src/MikroTik.RouterOs.Api/Ftp/FtpClient.cs` - FTP client implementation (raw TCP, PASV mode)
- [x] Create `src/MikroTik.RouterOs.Api/Ftp/FtpOptions.cs` - FTP connection options
- [x] Create `Tools/FtpTools.cs` - upload_file, download_file, list_ftp_files, delete_ftp_file
- [x] Add `GetCredentials`/`GetDefaultCredentials` to IRouterManager for FTP credential access
- [x] Write unit tests: `FtpClientTests.cs` (26 tests)
- [x] Write unit tests for FTP tools in `FtpToolsTests.cs` (included in MCP test count)

### 8.6 - MCP Resources for New Features

- [x] Add `mikrotik://{router}/firewall/mangle` resource
- [x] Add `mikrotik://{router}/firewall/address-list` resource
- [x] Add `mikrotik://{router}/routing/tables` resource
- [x] Add `mikrotik://{router}/routing/rules` resource
- [x] Add `mikrotik://{router}/files` resource
- [x] Write unit tests for new resources (5 tests)
- [x] Write integration tests: `NewResourcesIntegrationTests.cs` (5 tests against live CHR)

## Phase 9: Dynamic Routing Protocols (BGP & OSPF)

### 9.1 - BGP Instance Tools

- [x] Create `Tools/BgpTools.cs` — `list_bgp_instances`, `add_bgp_instance`, `remove_bgp_instance`, `set_bgp_instance`
- [x] Write unit tests: `BgpToolsTests.cs` for instance tools (7 tests)

### 9.2 - BGP Connection Tools

- [x] Add BGP connection tools to `BgpTools.cs` — `list_bgp_connections`, `add_bgp_connection`, `remove_bgp_connection`, `set_bgp_connection`, `enable_bgp_connection`, `disable_bgp_connection`
- [x] Write unit tests for BGP connection tools (8 tests + 2 instance enable/disable tests)

### 9.3 - BGP Template Tools

- [x] Add BGP template tools to `BgpTools.cs` — `list_bgp_templates`, `add_bgp_template`, `remove_bgp_template`, `set_bgp_template`
- [x] Write unit tests for BGP template tools (6 tests)

### 9.4 - BGP Session & RPKI Tools

- [x] Add BGP session tool to `BgpTools.cs` — `list_bgp_sessions` (read-only)
- [x] Add BGP RPKI tools to `BgpTools.cs` — `list_bgp_rpki`, `add_bgp_rpki`, `remove_bgp_rpki`
- [x] Write unit tests for BGP session and RPKI tools (6 tests)

### 9.5 - BGP Input Validation

- [x] Add `ValidateAsNumber()` to `InputValidator.cs` — validate 32-bit AS numbers (0-4294967295)
- [x] Add `ValidateBgpRole()` to `InputValidator.cs` — validate local.role values (ebgp, ibgp, ebgp-customer, etc.)
- [x] Add `ValidateBgpAfi()` to `InputValidator.cs` — validate address family identifiers (ip, ipv6, l2vpn, vpnv4, vpnv6, evpn)
- [x] Add `ValidateNexthopChoice()` to `InputValidator.cs` — validate nexthop-choice values
- [x] Add `ValidateDefaultOriginate()` to `InputValidator.cs` — validate originate-default values (never, always, if-installed)
- [x] Write unit tests for all new BGP validators (25 tests)

### 9.6 - BGP Integration Tests

- [x] Write integration tests: `BgpToolsIntegrationTests.cs` (9 tests against live CHR)

### 9.7 - OSPF Instance Tools

- [x] Create `Tools/OspfTools.cs` — `list_ospf_instances`, `add_ospf_instance`, `remove_ospf_instance`, `set_ospf_instance`, `enable_ospf_instance`, `disable_ospf_instance`
- [x] Write unit tests: `OspfToolsTests.cs` for instance tools (9 tests)

### 9.8 - OSPF Area Tools

- [x] Add OSPF area tools to `OspfTools.cs` — `list_ospf_areas`, `add_ospf_area`, `remove_ospf_area`, `set_ospf_area`
- [x] Write unit tests for OSPF area tools (6 tests)

### 9.9 - OSPF Area Range Tools

- [x] Add OSPF area range tools to `OspfTools.cs` — `list_ospf_area_ranges`, `add_ospf_area_range`, `remove_ospf_area_range`
- [x] Write unit tests for OSPF area range tools (4 tests)

### 9.10 - OSPF Interface Template Tools

- [x] Add OSPF interface template tools to `OspfTools.cs` — `list_ospf_interface_templates`, `add_ospf_interface_template`, `remove_ospf_interface_template`, `set_ospf_interface_template`, `enable_ospf_interface_template`, `disable_ospf_interface_template`
- [x] Write unit tests for OSPF interface template tools (7 tests)

### 9.11 - OSPF Monitoring Tools (Read-Only)

- [x] Add OSPF monitoring tools to `OspfTools.cs` — `list_ospf_interfaces`, `list_ospf_neighbors`, `list_ospf_lsa`
- [x] Write unit tests for OSPF monitoring tools (6 tests)

### 9.12 - OSPF Static Neighbor Tools

- [x] Add OSPF static neighbor tools to `OspfTools.cs` — `list_ospf_static_neighbors`, `add_ospf_static_neighbor`, `remove_ospf_static_neighbor`
- [x] Write unit tests for OSPF static neighbor tools (4 tests)

### 9.13 - OSPF Input Validation

- [x] Add `ValidateOspfAreaId()` to `InputValidator.cs` — validate area ID format (IP-like: 0.0.0.0)
- [x] Add `ValidateOspfAreaType()` to `InputValidator.cs` — validate area type (default, stub, nssa)
- [x] Add `ValidateOspfNetworkType()` to `InputValidator.cs` — validate network type (broadcast, nbma, ptp, ptmp, ptp-unnumbered, virtual-link)
- [x] Add `ValidateOspfAuth()` to `InputValidator.cs` — validate auth method (simple, md5, sha1, sha256, sha384, sha512)
- [x] Add `ValidateOspfVersion()` to `InputValidator.cs` — validate OSPF version (2, 3)
- [x] Write unit tests for all new OSPF validators (25 tests)

### 9.14 - OSPF Integration Tests

- [x] Write integration tests: `OspfToolsIntegrationTests.cs` (10 tests against live CHR)

### 9.15 - BGP & OSPF MCP Resources

- [x] Add `mikrotik://{router}/routing/bgp/instances` resource to `RouterResources.cs`
- [x] Add `mikrotik://{router}/routing/bgp/connections` resource
- [x] Add `mikrotik://{router}/routing/bgp/sessions` resource
- [x] Add `mikrotik://{router}/routing/bgp/templates` resource
- [x] Add `mikrotik://{router}/routing/ospf/instances` resource
- [x] Add `mikrotik://{router}/routing/ospf/areas` resource
- [x] Add `mikrotik://{router}/routing/ospf/interfaces` resource
- [x] Add `mikrotik://{router}/routing/ospf/neighbors` resource
- [x] Add `mikrotik://{router}/routing/ospf/lsa` resource
- [x] Write unit tests for all new BGP & OSPF resources (9 tests)
- [x] Write integration tests: `RoutingResourcesIntegrationTests.cs` (9 tests against live CHR)

### 9.16 - Routing Diagnostic Prompt

- [x] Add `diagnose_routing` prompt to `DiagnosticPrompts.cs` — guided BGP/OSPF diagnostic workflow
- [x] Write unit tests for the new routing diagnostic prompt (5 tests)

## Phase 10: End-to-End Validation Against a Real RouterOS CHR

> The run folders under `docs/test-runs/` cited below were removed from the repository before it was made public
> (raw logs and transcripts); `docs/test-runs/` is git-ignored. All findings are fixed and covered by regression tests.

### 10.1 - Test Plan

- [x] Draft docs/E2E-TEST-PLAN.md (phases PRE/FIX/PRO/CFG/RO/lifecycles/DIA/FIL/RAW/RES/PRM/VAL/ROB/SEC/MUL/DOC/REB/END)
- [x] Add helper scripts: docs/e2e/mcp-broker.ps1, docs/e2e/mcp-call.ps1 (stdio session driver), docs/e2e/rest.ps1 (REST oracle)
- [x] Answer decisions D1-D7 (all proposed defaults accepted, 2026-10-19)
- [x] Review the rest of the plan and set Status to APPROVED (2026-10-19)
- [x] Verify docs/e2e/rest.ps1 against a live CHR (create/find/snapshot/cleanup exercised on CHR 7.20.4; fixed bridge-port cleanup, `*0` row exclusion, cleanup order)

### 10.2 - Execution

- [x] Execute the plan; results in docs/test-runs/20261019-1344-93afceb/ (REPORT.md, RUN-LOG.md, findings/) - 202 cases, 24 findings (S1 4, S2 9, S3 10, S4 1)
- [x] Triage findings; fix items added below (10.4)
- [x] Re-run the failed cases after fixes (docs/test-runs/20261019-fixverify/)

### 10.3 - Pre-identified hypotheses to confirm (see plan section 5)

- [x] H-01 env-var router configuration does not bind - CONFIRMED (F-004)
- [x] H-02 `InputValidator` is not called by any tool - CONFIRMED (F-019, F-017)
- [x] H-03 `connect` to a bad host/credentials retries without bound - CONFIRMED (F-002, F-003)
- [x] H-04 FTP data connection uses the host from the PASV reply - CONFIRMED by behaviour (F-022)
- [x] H-05 `execute_command` splits attribute values on commas - CONFIRMED (F-015)
- [x] H-06 .. H-18 verdicts in `docs/test-runs/20261019-1344-93afceb/REPORT.md` (H-16 refuted, H-13/H-15 partial, rest confirmed)
### 10.4 - Fixes from the E2E run (all fixed; verified live in docs/test-runs/20261019-fixverify/)

S1:
- [x] F-001 Pool is keyed by host, port, TLS, user and password hash; a second `connect` always logs in
- [x] F-002 `connect` is one bounded attempt (ConnectionTimeout covers TCP, TLS and login); no endless retry
- [x] F-010 Replies are routed by tag; stale sentences of finished commands are dropped (no shifted replies)
- [x] F-020 One reader loop per connection; streaming and regular commands run concurrently

S2:
- [x] F-004 Environment variables bind without prefix filter (`MIKROTIK__Routers__0__Host`); legacy `MIKROTIK_` form kept
- [x] F-005 `CommandTimeout` enforced as idle timeout with `/cancel`; unused `DefaultPort`/`DefaultUseSsl` removed
- [x] F-007 OSPF interface template sends `auth-key`
- [x] F-008 Keepalive no longer interferes with running commands
- [x] F-011 Socket failures mark the connection faulted; the pool replaces it on next use
- [x] F-013 `export_configuration` exports via a router file and reads it back (menu-path section)
- [x] F-015 `execute_command` parses attributes/queries context-aware (commas in values, `\,` escape, errors for bad items)
- [x] F-017 Empty/null ids rejected by every id-taking tool
- [x] F-018 `get_log` topic filter runs on the client

S3/S4:
- [x] F-003 No ghost registration after a failed connect
- [x] F-006 `add_simple_queue` has `burstThreshold` / `burstTime`
- [x] F-009 Traceroute shows hop, loss and avg/best/worst; ping appends the router summary
- [x] F-012 File size limits explained/enforced (4095-byte read limit, 32000-byte `create_file`)
- [x] F-014 `.proplist` is sent as `=.proplist=`
- [x] F-016 Resource and prompt errors carry the real cause
- [x] F-019 Validators wired in where silent corruption was observed (AS number, CIDR, MAC, OSPF area/version, mangle marks, ids, comments)
- [x] F-021 Comment length capped at 1024
- [x] F-022 FTP: data channel uses the control host, `STOR` after data connect, `DELE` accepts 200
- [x] F-023 `isError=true` for tool failures
- [x] F-024 README rewritten (generated tool table), tool annotations, text/plain resources, prompt names, Docker/TLS/env-var docs
- [x] Live end-to-end re-verification of all 24 findings (docs/test-runs/20261019-fixverify/)
- [x] Re-run the full E2E plan on the fixed build and compare with the first run (docs/test-runs/20261019-1749-858bd02/: 209 cases, PASS 179 / OBS 29 / FAIL 1; tools 141/141, resources 26/26, prompts 4/4)
- [x] Replace `docs/e2e/mcp-broker.ps1` and `mcp-call.ps1` with the fixed copies from the first run's `harness/` folder; apply the `rest.ps1` fixes listed in its REPORT.md (errata E-3/E-4)
- [x] Add live end-to-end tests to the integration suite: `RouterManagerIntegrationTests.cs` (5 tests: real `RouterManager`, failed `connect`, failing ping then reads, concurrent ping + reads, wrong password, env-var config); suite now 119 API + 876 MCP = 995 tests

### 10.5 - Findings from the re-run (docs/test-runs/20261019-1749-858bd02/findings/)

- [x] F-001 (S3) `ping`/`traceroute` `count` validated to 1-100 (0 or a huge count never returned): `InputValidator.ValidateProbeCount`
- [x] F-002 (S4) whitespace-only `set_identity` name and firewall `chain` (filter, NAT, mangle, raw) rejected: `ValidateRequiredText` / `ValidateFirewallChain` wired in
- [x] F-003 (S4) `router=""`/blank now selects the default router (`RouterManager.GetClient`/`GetCredentials`)
- [x] F-004 (S4) a command interrupted by a client replacement now fails with "The connection to host:port was closed while the command was running ..." instead of "Client disposed." (cause: the keepalive probe replaced the stalled client under the pending command)
- [x] F-005 (S4) `get_log` / `list_firewall_connections` reject `limit < 1` (`ValidateLimit`)

- [x] Document the stale-images policy (E2E-TEST-PLAN.md §4.1/DOC-01, CLAUDE.md): rebuilding/pulling/re-tagging images before an E2E run is always OK
- [x] Verify F-001..F-005 live on a CHR (docs/test-runs/20261019-fixverify2/) and add regression tests (E2eRound2RegressionTests, RouterManagerDefaultRouterTests, ClientReliabilityTests; suite now 120 API + 908 MCP incl. integration)

## Phase 11: TLS Certificate Validation & Router Config File

### 11.1 - Per-router TLS certificate validation (default: validate)

- [x] `ConnectionOptions.ValidateCertificate` defaults to `true`; a failed check throws `RouterOsConnectionException` naming the policy errors (untrusted chain / name mismatch / no certificate) and the `ValidateCertificate=false` escape hatch
- [x] `RouterConfig.ValidateCertificate` (default `true`) and `connect` tool `validateCertificate` argument (default `true`), passed through `IRouterManager.ConnectAsync`
- [x] Pool key includes the validation mode (a non-validating connection is never reused for a validating config); `list_connections` shows unverified TLS
- [x] Tests: TLS mock server with a self-signed certificate (rejected by default, accepted with validation off), pool key, router manager / tool pass-through

### 11.2 - Optional router config file (for container volume mounts)

- [x] `AddMikroTikSources` layers an optional JSON file (same shape as `appsettings.json`) between `appsettings.json` and environment variables; path from `MIKROTIK_ROUTERS_FILE`, default `routers.json` in the application directory
- [x] Docker image sets `MIKROTIK_ROUTERS_FILE=/config/routers.json`; startup log says whether the file was loaded and how many routers are configured
- [x] Tests: file is read, env vars override it, missing file is ignored
- [x] Docker smoke test: mounted routers file is picked up by the container (`Routers file loaded: /config/routers.json`, router from the file usable); without the mount the server logs `No routers file at ...`
- [x] Live TLS check on the CHR (api-ssl, from the container): untrusted CA rejected (`UntrustedRoot`), `validateCertificate=false` connects, CA trusted in a derived image connects with validation (DNS and IP subject-alt-name), wrong name rejected; CHR restored afterwards
- [x] Suite: 125 API + 919 MCP = 1044 tests (incl. integration against the CHR)

### 11.3 - Documentation

- [x] README (TLS section, pre-configured routers, routers file, Docker, security notes), local-environment README and compose file, MCP-TOOLS-SPECIFICATION (`connect`, `list_connections`), PROJECT-STRUCTURE, PLAN, ROUTEROS-API-REFERENCE, E2E-TEST-PLAN (CFG-13, CFG-17, SEC-05, DOC-04)

## Phase 12: Public Release

### 12.1 - Pre-publication audit

- [x] Audit all tracked files and the full git history for credentials, tokens, keys and personal data (no real secrets found)
- [x] Move the private repository to `Mikrotik-MCP-Private`; publish from a new repository with rewritten history (no dangling pre-rewrite commits)
- [x] Rewrite commit identities to GitHub `noreply` addresses
- [x] Remove `docs/test-runs/` (raw E2E logs/transcripts with local paths, host details and throwaway test keys) from all history; git-ignore it
- [x] Update README, E2E-TEST-PLAN, MCP-TOOLS-SPECIFICATION and TODOs references to the removed run folders
- [ ] Make the repository public; enable secret scanning and push protection
