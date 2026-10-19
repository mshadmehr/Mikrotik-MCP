<#
.SYNOPSIS
  Long-lived stdio broker for the MikroTik MCP server (Mode B of docs/E2E-TEST-PLAN.md).

.DESCRIPTION
  Starts the MCP server as a child process and keeps its stdin open (the server shuts down on
  stdin EOF and may drop pending replies, so a plain `echo ... | dotnet MikroTik.Mcp.dll` is unreliable).
  The session is file-based so an agent whose shell calls are stateless can drive it:

    <Dir>/requests.jsonl      append one JSON-RPC message per line  -> forwarded to server stdin
                              control lines:  #EOF  (close stdin)   #KILL  (kill the process)
    <Dir>/responses.jsonl     every stdout line from the server, verbatim
    <Dir>/server.stderr.log   every stderr line from the server, verbatim
    <Dir>/transcript.log      timestamped ">>" (sent) / "<<" (received) / "!!" (stderr) / "--" (broker) lines
    <Dir>/broker.pid          PID of this broker (delete <Dir>/broker.stop to... see below)
    <Dir>/exit.txt            written when the server exits: "<exit code> <timestamp>"

  Unless -NoInit is given, the broker performs the MCP initialize handshake itself (request id 0).
  Use docs/e2e/mcp-call.ps1 to send requests and wait for the matching response.

.EXAMPLE
  pwsh -File docs/e2e/mcp-broker.ps1 -Dir $run/sessions/main -ServerDll src/MikroTik.Mcp/bin/Release/net10.0/MikroTik.Mcp.dll
#>
param(
    [Parameter(Mandatory)][string]$Dir,
    [string]$ServerDll,
    [string]$FileName = 'dotnet',
    [string[]]$ServerArgs = @(),
    [hashtable]$ServerEnv = @{},
    [int]$MaxSeconds = 7200,
    [switch]$NoInit
)

$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force -Path $Dir | Out-Null
$Dir = (Resolve-Path $Dir).Path
$req = Join-Path $Dir 'requests.jsonl'
$res = Join-Path $Dir 'responses.jsonl'
$err = Join-Path $Dir 'server.stderr.log'
$trn = Join-Path $Dir 'transcript.log'
foreach ($f in $req, $res, $err, $trn, (Join-Path $Dir 'exit.txt')) { if (Test-Path $f) { Remove-Item $f -Force } }
New-Item -ItemType File -Force -Path $req, $res, $err, $trn | Out-Null
Set-Content -Path (Join-Path $Dir 'broker.pid') -Value $PID

$utf8 = [System.Text.UTF8Encoding]::new($false)

# Read all lines without taking an exclusive lock (mcp-call appends concurrently); returns @() on a transient IO error.
function ReadLinesShared([string]$path) {
    try {
        $fs = [System.IO.File]::Open($path, 'Open', 'Read', 'ReadWrite')
        try { $sr = [System.IO.StreamReader]::new($fs, $utf8); $txt = $sr.ReadToEnd() } finally { $fs.Dispose() }
        Write-Output -NoEnumerate ([string[]]@($txt -split "`n" | ForEach-Object { $_.TrimEnd("`r") } | Where-Object { $_ -ne '' }))
    } catch [System.IO.IOException] { return $null }
}
function AppendShared([string]$path, [string]$text) {
    for ($i = 0; $i -lt 20; $i++) {
        try { $fs = [System.IO.File]::Open($path, 'Append', 'Write', 'ReadWrite'); try { $w = [System.IO.StreamWriter]::new($fs, $utf8); $w.Write($text); $w.Flush() } finally { $fs.Dispose() }; return }
        catch [System.IO.IOException] { Start-Sleep -Milliseconds 25 }
    }
}
function Log([string]$tag, [string]$text) {
    AppendShared $trn ('{0} {1} {2}{3}' -f (Get-Date -Format 'o'), $tag, $text, "`n")
}

$psi = [System.Diagnostics.ProcessStartInfo]::new()
$psi.FileName = $FileName
if ($ServerDll) { $psi.ArgumentList.Add((Resolve-Path $ServerDll).Path) }
foreach ($a in ($ServerArgs | ForEach-Object { $_ -split ',' })) { if ($a) { $psi.ArgumentList.Add($a) } }
foreach ($k in $ServerEnv.Keys) { $psi.Environment[$k] = [string]$ServerEnv[$k] }
$psi.RedirectStandardInput = $true
$psi.RedirectStandardOutput = $true
$psi.RedirectStandardError = $true
$psi.UseShellExecute = $false
$psi.StandardInputEncoding = $utf8
$psi.StandardOutputEncoding = $utf8
$psi.StandardErrorEncoding = $utf8

$p = [System.Diagnostics.Process]::Start($psi)
Log '--' "server started pid=$($p.Id) file=$FileName dll=$ServerDll"

function Send([string]$line) {
    $p.StandardInput.WriteLine($line)
    $p.StandardInput.Flush()
    Log '>>' $line
}

if (-not $NoInit) {
    Send '{"jsonrpc":"2.0","id":0,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"e2e-broker","version":"1.0"}}}'
    Send '{"jsonrpc":"2.0","method":"notifications/initialized"}'
}

$outTask = $p.StandardOutput.ReadLineAsync()
$errTask = $p.StandardError.ReadLineAsync()
$sent = 0
$deadline = (Get-Date).AddSeconds($MaxSeconds)
$stdinOpen = $true

while (-not $p.HasExited -and (Get-Date) -lt $deadline) {
    if ($outTask.IsCompleted) {
        $line = $outTask.Result
        if ($null -eq $line) { break }
        AppendShared $res ($line + "`n")
        Log '<<' $line
        $outTask = $p.StandardOutput.ReadLineAsync()
    }
    if ($errTask.IsCompleted) {
        $line = $errTask.Result
        if ($null -ne $line) {
            AppendShared $err ($line + "`n")
            Log '!!' $line
            $errTask = $p.StandardError.ReadLineAsync()
        }
    }
    $all = ReadLinesShared $req; if ($null -eq $all) { Start-Sleep -Milliseconds 25; continue }
    while ($sent -lt $all.Length) {
        $l = $all[$sent++]
        if ([string]::IsNullOrWhiteSpace($l)) { continue }
        switch ($l.Trim()) {
            '#EOF'  { if ($stdinOpen) { $p.StandardInput.Close(); $stdinOpen = $false; Log '--' 'stdin closed (#EOF)' } }
            '#KILL' { Log '--' 'killing server (#KILL)'; $p.Kill($true) }
            default { if ($stdinOpen -and -not $p.HasExited) { Send $l } }
        }
    }
    Start-Sleep -Milliseconds 50
}

if (-not $p.HasExited) {
    Log '--' 'deadline reached or output closed; killing server'
    $p.Kill($true)
}
$p.WaitForExit()
# drain whatever is left
while ($outTask.Wait(500) -and $null -ne ($line = $outTask.Result)) {
    AppendShared $res ($line + "`n"); Log '<<' $line; $outTask = $p.StandardOutput.ReadLineAsync()
}
while ($errTask.Wait(500) -and $null -ne ($line = $errTask.Result)) {
    AppendShared $err ($line + "`n"); Log '!!' $line; $errTask = $p.StandardError.ReadLineAsync()
}
Set-Content -Path (Join-Path $Dir 'exit.txt') -Value ('{0} {1}' -f $p.ExitCode, (Get-Date -Format 'o'))
Log '--' "server exited code=$($p.ExitCode)"
