<#
.SYNOPSIS
  Sends one JSON-RPC request through a running mcp-broker session and waits for the matching response.

.DESCRIPTION
  Prints a compact summary on stdout and exits 0 on a response, 2 on timeout, 3 if the broker is not running.
  The full raw response line is always kept in <Dir>/responses.jsonl and <Dir>/transcript.log.

.EXAMPLE
  # Invoke with the call operator from a pwsh session (nested `pwsh -File` re-parses and mangles the JSON quotes).
  # tools/call
  & docs/e2e/mcp-call.ps1 -Dir $s -Tool get_identity -Arguments '{}'
  & docs/e2e/mcp-call.ps1 -Dir $s -Tool add_ip_address -Arguments '{"address":"198.51.100.1/24","interface":"mcptest-br1","comment":"mcptest-ip1"}'
  # any other method
  & docs/e2e/mcp-call.ps1 -Dir $s -Method resources/read -Params '{"uri":"mikrotik://chr1/identity"}'
  & docs/e2e/mcp-call.ps1 -Dir $s -Method prompts/get -Params '{"name":"diagnose_routing","arguments":{"protocol":"bgp"}}'
  & docs/e2e/mcp-call.ps1 -Dir $s -Method tools/list
#>
param(
    [Parameter(Mandatory)][string]$Dir,
    [string]$Tool,
    [string]$Arguments = '{}',
    [string]$Method,
    [string]$Params = '{}',
    [int]$TimeoutSec = 60,
    [switch]$Raw   # print the raw response line instead of the summary
)

$ErrorActionPreference = 'Stop'
$Dir = (Resolve-Path $Dir).Path
$utf8 = [System.Text.UTF8Encoding]::new($false)
$pidFile = Join-Path $Dir 'broker.pid'
if (-not (Test-Path $pidFile) -or -not (Get-Process -Id ([int](Get-Content $pidFile)) -ErrorAction SilentlyContinue) -or (Test-Path (Join-Path $Dir 'exit.txt'))) {
    Write-Output 'BROKER-NOT-RUNNING (server exited or broker not started)'; exit 3
}

# monotonically increasing request ids shared by all callers of this session (starts at 1; 0 is the handshake)
$idFile = Join-Path $Dir 'next-id.txt'
$id = if (Test-Path $idFile) { [int](Get-Content $idFile) } else { 1 }
Set-Content -Path $idFile -Value ($id + 1)

if ($Tool) {
    $msg = '{{"jsonrpc":"2.0","id":{0},"method":"tools/call","params":{{"name":{1},"arguments":{2}}}}}' -f $id, ($Tool | ConvertTo-Json -Compress), $Arguments
} elseif ($Method) {
    $msg = '{{"jsonrpc":"2.0","id":{0},"method":{1},"params":{2}}}' -f $id, ($Method | ConvertTo-Json -Compress), $Params
} else { throw 'Specify -Tool or -Method.' }
$null = $msg | ConvertFrom-Json   # fail fast on invalid JSON before sending

$sw = [System.Diagnostics.Stopwatch]::StartNew()
for ($i = 0; $i -lt 40; $i++) {
    try { $fs = [System.IO.File]::Open((Join-Path $Dir 'requests.jsonl'), 'Append', 'Write', 'ReadWrite'); try { $w = [System.IO.StreamWriter]::new($fs, $utf8); $w.Write($msg + "`n"); $w.Flush() } finally { $fs.Dispose() }; break }
    catch [System.IO.IOException] { Start-Sleep -Milliseconds 25 }
}

$resFile = Join-Path $Dir 'responses.jsonl'
while ($sw.Elapsed.TotalSeconds -lt $TimeoutSec) {
        $lines = @()
    try { $fs = [System.IO.File]::Open($resFile, 'Open', 'Read', 'ReadWrite'); try { $lines = ([System.IO.StreamReader]::new($fs, $utf8)).ReadToEnd() -split "`n" | ForEach-Object { $_.TrimEnd("`r") } | Where-Object { $_ } } finally { $fs.Dispose() } } catch [System.IO.IOException] { }
    foreach ($line in $lines) {
        if ($line -notmatch '"id"\s*:\s*' + $id + '\s*[,}]') { continue }
        $r = $line | ConvertFrom-Json
        if ($r.id -ne $id) { continue }
        if ($Raw) { Write-Output $line; exit 0 }
        Write-Output ("[id={0} elapsed={1:n2}s]" -f $id, $sw.Elapsed.TotalSeconds)
        if ($r.error) { Write-Output ("JSON-RPC ERROR code={0} message={1}" -f $r.error.code, $r.error.message); exit 0 }
        if ($Tool) {
            Write-Output ("isError={0}" -f ($r.result.isError -eq $true))
            foreach ($c in $r.result.content) { Write-Output $c.text }
        } else {
            Write-Output ($r.result | ConvertTo-Json -Depth 20)
        }
        exit 0
    }
    Start-Sleep -Milliseconds 100
}
Write-Output ("TIMEOUT after {0}s waiting for id={1} (request still pending in the server; see transcript.log)" -f $TimeoutSec, $id)
exit 2
