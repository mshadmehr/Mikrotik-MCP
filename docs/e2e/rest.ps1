<#
.SYNOPSIS
  Independent "oracle" channel to the RouterOS test instance, used to set up fixtures and to verify what the
  MCP server did. Talks to the RouterOS REST API (HTTP, RouterOS 7.1+) — a completely different code path
  from the custom binary API client under test.

.DESCRIPTION
  Dot-source this file:   . docs/e2e/rest.ps1
  Configure (optional):   $env:E2E_REST_BASE = 'http://127.0.0.1:12080/rest'   (default)
                          $env:E2E_REST_USER = 'admin' ; $env:E2E_REST_PASS = ''

  Functions
    Rest <METHOD> <path> [<json-or-hashtable>]   -> parsed JSON (or $null); throws with the router's error body
    RestTry <METHOD> <path> [<body>]             -> same, but returns @{ ok=$false; error='...' } instead of throwing
    RestFind <path> <query-hashtable>            -> GET with ?k=v filters (e.g. RestFind /ip/address @{comment='mcptest-ipa1'})
    RestSnapshot <outfile.json>                  -> inventory of every menu the tests touch (used for before/after diff)
    RestCleanupMcptest                           -> deletes every object whose name/comment starts with 'mcptest' (reverse dependency order)

  RouterOS REST verbs:  GET read | PUT create | PATCH update | DELETE remove (path .../<id>) | POST run a command
  Quirks: singleton menus (/system/identity, /ip/dns) cannot be PATCHed -> POST <menu>/set with the fields;
          /file rows are deleted by file name, not by .id; /ip/service also lists dynamic connection rows
          named api/www (RestSnapshot keeps only dynamic=false).
#>

$script:RestBase = if ($env:E2E_REST_BASE) { $env:E2E_REST_BASE } else { 'http://127.0.0.1:12080/rest' }
$script:RestUser = if ($env:E2E_REST_USER) { $env:E2E_REST_USER } else { 'admin' }
$script:RestPass = if ($null -ne $env:E2E_REST_PASS) { $env:E2E_REST_PASS } else { '' }

function Rest {
    param([Parameter(Mandatory)][string]$Method, [Parameter(Mandatory)][string]$Path, $Body)
    $auth = 'Basic ' + [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("$($script:RestUser):$($script:RestPass)"))
    $args2 = @{ Uri = "$($script:RestBase)$Path"; Method = $Method.ToUpper(); Headers = @{ Authorization = $auth }; TimeoutSec = 30 }
    if ($PSBoundParameters.ContainsKey('Body') -and $null -ne $Body) {
        $args2.ContentType = 'application/json'
        $args2.Body = if ($Body -is [string]) { $Body } else { $Body | ConvertTo-Json -Depth 10 -Compress }
    }
    try {
        Invoke-RestMethod @args2
    } catch {
        $detail = $_.ErrorDetails.Message
        throw "REST $Method $Path failed: $($_.Exception.Message) $detail"
    }
}

function RestTry {
    param([Parameter(Mandatory)][string]$Method, [Parameter(Mandatory)][string]$Path, $Body)
    try { @{ ok = $true; result = (Rest -Method $Method -Path $Path -Body $Body) } }
    catch { @{ ok = $false; error = $_.Exception.Message } }
}

function RestFind {
    param([Parameter(Mandatory)][string]$Path, [hashtable]$Query = @{})
    $qs = ($Query.GetEnumerator() | ForEach-Object { '{0}={1}' -f [uri]::EscapeDataString($_.Key), [uri]::EscapeDataString([string]$_.Value) }) -join '&'
    Rest -Method GET -Path ($(if ($qs) { "${Path}?$qs" } else { $Path }))
}

# Menus that the test plan creates objects in (or whose state it asserts on). Menus that do not exist on the
# target RouterOS version are recorded as "unavailable" rather than failing the snapshot.
$script:SnapshotMenus = @(
    '/system/identity', '/ip/dns', '/ip/address', '/ip/route', '/ip/arp', '/ip/dns/static',
    '/ip/dhcp-server', '/ip/dhcp-server/lease', '/ip/dhcp-server/network', '/ip/pool',
    '/ip/firewall/filter', '/ip/firewall/nat', '/ip/firewall/mangle', '/ip/firewall/raw', '/ip/firewall/address-list',
    '/queue/simple', '/routing/table', '/routing/rule',
    '/routing/bgp/instance', '/routing/bgp/connection', '/routing/bgp/template', '/routing/rpki',
    '/routing/ospf/instance', '/routing/ospf/area', '/routing/ospf/area/range', '/routing/ospf/interface-template', '/routing/ospf/static-neighbor',
    '/interface', '/interface/bridge', '/interface/bridge/port', '/interface/vlan', '/interface/wireguard', '/interface/wireguard/peers',
    '/ip/ipsec/peer', '/ip/service', '/user', '/user/group', '/file', '/system/script', '/certificate'
)

function RestSnapshot {
    param([Parameter(Mandatory)][string]$OutFile)
    $snap = [ordered]@{ taken = (Get-Date -Format 'o'); menus = [ordered]@{} }
    foreach ($m in $script:SnapshotMenus) {
        $r = RestTry GET $m
        # An empty menu comes back as $null -> record an empty array; drop dynamic rows of /ip/service
        $snap.menus[$m] = if (-not $r.ok) { @{ unavailable = $r.error } }
                          elseif ($m -eq '/ip/service') { @(@($r.result) | Where-Object { [string]$_.dynamic -ne 'true' }) }
                          else { @($r.result) }
    }
    $snap | ConvertTo-Json -Depth 20 | Set-Content -Path $OutFile -Encoding utf8NoBOM
    "snapshot written: $OutFile ($($snap.menus.Count) menus)"
}

function RestCleanupMcptest {
    # Reverse dependency order. Matches on 'name' or 'comment' starting with 'mcptest' (or list == mcptest-*).
    $menus = @(
        '/routing/ospf/static-neighbor', '/routing/ospf/interface-template', '/routing/ospf/area/range', '/routing/ospf/area', '/routing/ospf/instance',
        '/routing/bgp/connection', '/routing/bgp/template', '/routing/bgp/instance', '/routing/rpki',
        '/routing/rule', '/ip/firewall/mangle', '/ip/firewall/raw', '/ip/firewall/filter', '/ip/firewall/nat', '/ip/firewall/address-list',
        '/queue/simple', '/ip/dns/static', '/ip/arp', '/ip/dhcp-server/lease', '/ip/dhcp-server/network', '/ip/dhcp-server', '/ip/pool',
        '/ip/route', '/ip/address', '/ip/ipsec/peer', '/interface/wireguard/peers', '/interface/wireguard', '/interface/bridge/port', '/interface/vlan', '/interface/bridge',
        '/routing/table', '/user', '/file', '/system/script', '/certificate'
    )
    foreach ($m in $menus) {
        $rows = RestTry GET $m
        if (-not $rows.ok) { continue }
        foreach ($row in @($rows.result)) {
            $hit = ($row.name -like 'mcptest*') -or ($row.comment -like 'mcptest*') -or ($row.list -like 'mcptest*') -or ($row.'routing-mark' -like 'mcptest*')
            # bridge-port rows carry no name/comment of their own: match on the member interface or the bridge
            if ($m -eq '/interface/bridge/port') { $hit = $hit -or ($row.interface -like 'mcptest*') -or ($row.bridge -like 'mcptest*') }
            # REST returns booleans as the strings "true"/"false" ("false" is truthy in PowerShell) -> compare explicitly
            if ($hit -and $row.'.id' -and ([string]$row.dynamic -ne 'true')) {
                $key = if ($m -eq '/file') { $row.name } else { $row.'.id' }   # REST cannot delete a file by .id
                $d = RestTry DELETE "$m/$key"
                '{0,-8} {1}/{2} {3}' -f ($(if ($d.ok) { 'deleted' } else { 'FAILED' })), $m, $row.'.id', ($row.name ?? $row.comment ?? $row.list)
            }
        }
    }
}
