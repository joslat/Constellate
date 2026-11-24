#Requires -Version 7.4
[CmdletBinding()]
param([string]$KitDirectory, [string]$ManifestSha256)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'ReplayKit.Common.ps1')
$checkout = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$root = Join-Path $checkout ('.relate/replay-kit-tests/' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($root)
$pwsh = (Get-Process -Id $PID).Path
$builder = Join-Path $PSScriptRoot 'Build-ReplayKit.ps1'
$verifier = Join-Path $PSScriptRoot 'Test-ReplayKit.ps1'
$checks = [Collections.Generic.List[string]]::new()
function Require([bool]$Condition, [string]$Name) {
    if (-not $Condition) { throw "Failed: $Name" }
    $checks.Add($Name)
}
function Refused([string]$Script, [string[]]$Parameters, [string]$Message) {
    $run = Invoke-ReplayKitProcess $pwsh (@('-NoProfile','-File',$Script) + $Parameters) $root ([TimeSpan]::FromMinutes(3)) -ResolveTrustedTool
    Require ($run.Exit -ne 0 -and $run.Error.Contains($Message)) $Message
    return $run
}
# Exercise the exact source-inventory ordering function without invoking a publish.
$tokens = $null; $parseErrors = $null
$ast = [Management.Automation.Language.Parser]::ParseFile($builder, [ref]$tokens, [ref]$parseErrors)
if ($parseErrors.Count) { throw 'Builder parse errors.' }
$ordinalFunction = $ast.Find({param($node) $node -is [Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -ceq 'Ordinal-Paths'}, $true)
if ($null -eq $ordinalFunction) { throw 'Missing source inventory ordering function.' }
. ([scriptblock]::Create($ordinalFunction.Extent.Text))
$paths = @(Ordinal-Paths @('foo.cs','Foo.cs','foo.cs'))
Require ($paths.Count -eq 2 -and $paths[0] -ceq 'Foo.cs' -and $paths[1] -ceq 'foo.cs') 'Source identity preserves distinct case paths and ordinal order'
$existing = Join-Path $root 'existing'
[void][IO.Directory]::CreateDirectory($existing)
$sentinel = Join-Path $existing 'sentinel.txt'
[IO.File]::WriteAllText($sentinel, 'keep-exactly')
$hash = (Get-FileHash -LiteralPath $sentinel).Hash
[void](Refused $builder @('-OutputDirectory',$existing,'-AllowDirtySource') 'Choose a new output directory')
Require ((Get-FileHash -LiteralPath $sentinel).Hash -ceq $hash) 'Existing destination sentinel unchanged'
$unsupported = Join-Path $root 'unsupported'
[void](Refused $builder @('-RuntimeIdentifier','unsupported-rid','-OutputDirectory',$unsupported,'-AllowDirtySource') 'Choose a pinned RID')
Require (-not (Test-Path -LiteralPath $unsupported)) 'Unsupported RID creates no output'

# Exercise the actual publish-failure branch with a disposable native tool shim.
# Windows needs an actual executable fixture; do not pretend a .cmd file is that proof.
if (-not $IsWindows) {
    $shim = Join-Path $root 'shim'
    [void][IO.Directory]::CreateDirectory($shim)
    $fakeDotnet = Join-Path $shim 'dotnet'
    [IO.File]::WriteAllText($fakeDotnet, @'
#!/bin/sh
if [ "$1" = "--version" ]; then echo fixture-sdk; exit 0; fi
if [ "$CONSTELLATE_FIXTURE_BREAK_LOG" = "1" ]; then
  while [ "$#" -gt 0 ]; do
    if [ "$1" = "--output" ]; then shift; fixture_stage=$(dirname "$1"); break; fi
    shift
  done
  fixture_nonce=${fixture_stage##*.partial-}
  fixture_log="$PWD/.relate/replay-kit-builds/$fixture_nonce"
  rmdir "$fixture_log" || exit 43
  echo block-diagnostics > "$fixture_log"
fi
echo controlled-publish-failure
echo controlled-publish-stderr >&2
exit 42
'@)
    & chmod '+x' $fakeDotnet
    if ($LASTEXITCODE -ne 0) { throw 'Could not activate the owned publish fixture.' }
    $output = Join-Path $root 'failed-kit'
    $buildLogs = Join-Path $checkout '.relate/replay-kit-builds'
    [void][IO.Directory]::CreateDirectory($buildLogs)
    $beforeLogs = @([IO.Directory]::GetDirectories($buildLogs))
    $previousPath = $env:PATH
    try {
        $env:PATH = $shim + [IO.Path]::PathSeparator + $previousPath
        [void](Refused $builder @('-OutputDirectory',$output,'-AllowDirtySource') 'Publish failed with original exit 42;')
    }
    finally { $env:PATH = $previousPath }
    Require (-not (Test-Path -LiteralPath $output)) 'Failed publish is never promoted'
    $partials = @(Get-ChildItem -LiteralPath $root -Directory | Where-Object Name -like 'failed-kit.partial-*')
    Require ($partials.Count -eq 1 -and (Test-Path -LiteralPath (Join-Path $partials[0].FullName '.incomplete'))) 'Incomplete staging retains its marker'
    $logs = @([IO.Directory]::GetDirectories((Join-Path $checkout '.relate/replay-kit-builds')) | Where-Object { $_ -notin $beforeLogs })
    Require ($logs.Count -eq 1) 'One owned publish log directory retained'
    Require (([IO.File]::ReadAllText((Join-Path $logs[0] 'publish.exit'))) -ceq '42') 'Original publish exit retained'
    Require (([IO.File]::ReadAllText((Join-Path $logs[0] 'publish.stdout.log'))).Contains('controlled-publish-failure')) 'Original publish stdout retained'
    Require (([IO.File]::ReadAllText((Join-Path $logs[0] 'publish.stderr.log'))).Contains('controlled-publish-stderr')) 'Original publish stderr retained'
    $previousBreakLog = $env:CONSTELLATE_FIXTURE_BREAK_LOG
    try {
        $env:PATH = $shim + [IO.Path]::PathSeparator + $previousPath
        $env:CONSTELLATE_FIXTURE_BREAK_LOG = '1'
        $blocked = Join-Path $root 'blocked-log-kit'
        $failure = Refused $builder @('-OutputDirectory',$blocked,'-AllowDirtySource') 'Publish failed with original exit 42;'
        Require (-not $failure.Error.Contains('failed.txt')) 'Supplemental diagnostic failure cannot replace primary log error'
        Require (-not $failure.Error.Contains('Exception calling "WriteAllText"')) 'Original publish exit remains primary when log writes fail'
        Require (-not (Test-Path -LiteralPath $blocked)) 'Diagnostic failure cannot promote output'
    }
    finally { $env:PATH = $previousPath; $env:CONSTELLATE_FIXTURE_BREAK_LOG = $previousBreakLog }
}

if ($KitDirectory) {
    if ($ManifestSha256 -cnotmatch '^[A-Fa-f0-9]{64}$') { throw 'Provide the original manifest SHA256 with the kit.' }
    $kit = Assert-ReplayKitRealPath ([IO.Path]::GetFullPath($KitDirectory))
    $manifest = Get-ReplayKitFile $kit 'kit.manifest.json'
    [void](Refused $verifier @('-KitDirectory',$kit,'-ManifestSha256',('0'*64)) 'Kit manifest does not match')
    # Test a modified real artifact, never mutate the original qualified kit.
    $copy = Join-Path $root 'tampered-kit'
    Copy-Item -LiteralPath $kit -Destination $copy -Recurse
    $runFile = Join-Path $copy 'RUN.md'
    [IO.File]::AppendAllText($runFile, 'tampered')
    [void](Refused $verifier @('-KitDirectory',$copy,'-ManifestSha256',$ManifestSha256) 'Kit payload path/order/size/hash differs.')
    Require ((Get-FileHash -LiteralPath $manifest).Hash -ceq $ManifestSha256.ToUpperInvariant()) 'Original manifest unchanged'
    # A valid caller hash cannot authorize a traversal entry in a rewritten manifest.
    Copy-Item -LiteralPath (Join-Path $kit 'RUN.md') -Destination $runFile -Force
    $copyManifest = Join-Path $copy 'kit.manifest.json'
    $data = Get-Content -LiteralPath $copyManifest -Raw | ConvertFrom-Json -AsHashtable
    $data.Files[0].Path = '../outside'
    [IO.File]::WriteAllText($copyManifest, ($data | ConvertTo-Json -Depth 20))
    $rewrittenHash = (Get-FileHash -LiteralPath $copyManifest).Hash
    [void](Refused $verifier @('-KitDirectory',$copy,'-ManifestSha256',$rewrittenHash) 'Ambiguous relative file path.')
}
[pscustomobject]@{Passed=$true; Checks=$checks.Count; Names=@($checks); EvidenceDirectory=$root; NativePublishFailureFixtureExecuted=(-not $IsWindows)} | ConvertTo-Json -Depth 4
