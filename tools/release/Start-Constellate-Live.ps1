#Requires -Version 7.4
[CmdletBinding()]
param([string]$Workspace, [switch]$VerifyOnly)

$ErrorActionPreference = 'Stop'
if (!$IsWindows) { throw 'This walkthrough uses the prepared Windows kit.' }
. (Join-Path $PSScriptRoot 'ReplayKit.Common.ps1')
$repo = Assert-ReplayKitRealPath ([IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..')))
$kit = Join-Path $repo '.relate/freeze-engineering-31bbd1e-20261204/Windows full kit'
$manifestPath = Get-ReplayKitFile $kit 'kit.manifest.json'
if ((Get-FileHash -LiteralPath $manifestPath).Hash -cne '96E64F5CB80A100023116BC64F4E7C122CE0B5429AECEA6C91E8173ACCFCD7DE') {
    throw 'The local Windows walkthrough kit differs from its verified copy.'
}
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
$inventory = @(Get-ReplayKitInventory $kit @('kit.manifest.json'))
if ($inventory.Count -ne $manifest.Files.Count) { throw 'The Windows walkthrough kit is incomplete.' }
for ($index = 0; $index -lt $inventory.Count; $index++) {
    $actual = $inventory[$index]
    $expected = $manifest.Files[$index]
    if ($actual.Path -cne $expected.Path -or $actual.Bytes -ne $expected.Bytes -or $actual.Sha256 -cne $expected.Sha256) {
        throw "The Windows walkthrough kit differs at $($actual.Path)."
    }
}
$app = Get-ReplayKitFile $kit 'app/Constellate.App.exe'
$relate = Get-ReplayKitFile $kit 'relate/relate-windows-amd64.exe'
$claude = Get-ReplayKitFile $repo '.relate/morning-demo-20261203/claude-2.1.334/claude.exe'
if ((Get-FileHash -LiteralPath $claude).Hash -cne '2D475C75332DFEB351A5B3596AFDEF2D9C9A221364B8C975C52BF350A3F62886') {
    throw 'The prepared Claude Code executable differs from its verified copy.'
}
$git = (Get-Command git.exe -CommandType Application | Select-Object -First 1).Source
$dotnet = (Get-Command dotnet.exe -CommandType Application | Select-Object -First 1).Source
$runRoot = Assert-ReplayKitRealPath 'D:/Constellate-Live-Walkthrough'
if (!(Test-Path -LiteralPath 'D:/' -PathType Container)) { throw 'The live walkthrough needs the local D: drive.' }
$originalKey = $env:BITDEER_API_KEY
$key = $originalKey
$credentialSource = 'the launch environment'
if ([string]::IsNullOrWhiteSpace($key)) {
    $key = [Environment]::GetEnvironmentVariable('BITDEER_API_KEY', 'User')
    $credentialSource = 'your Windows user environment'
}
$needsPrompt = [string]::IsNullOrWhiteSpace($key)
if ($needsPrompt) { $credentialSource = 'manual entry' }
if ($VerifyOnly) {
    [pscustomobject]@{ Source=$manifest.Source.Revision; VerifiedFiles=$inventory.Count; RunRoot=$runRoot; Model='zai-org/GLM-5.3'; CredentialSource=$credentialSource }
    return
}

if ($Workspace) {
    $checkout = Assert-ReplayKitRealPath $Workspace
    $attempt = [IO.Path]::GetDirectoryName($checkout)
    if (!(Test-ReplayKitInside $checkout $runRoot) -or [IO.Path]::GetDirectoryName($attempt) -cne $runRoot -or
        [IO.Path]::GetFileName($attempt) -cnotmatch '^[a-f0-9]{32}$' -or [IO.Path]::GetFileName($checkout) -cne 'workspace' -or
        ![IO.Directory]::Exists((Join-Path $checkout '.git'))) { throw 'Choose a workspace created by Start-Constellate-Live.cmd.' }
} else {
    $attempt = Join-Path $runRoot ([Guid]::NewGuid().ToString('N'))
    $checkout = Join-Path $attempt 'workspace'
}

try {
    if ($needsPrompt) {
        Write-Host 'Set BITDEER_API_KEY as a Windows user environment variable to skip this prompt on future launches.'
        $key = Read-Host 'Bitdeer API key' -MaskInput
    }
    if ([string]::IsNullOrWhiteSpace($key)) { throw 'Enter a Bitdeer API key to open the live walkthrough.' }
    if (!$Workspace) {
        $env:BITDEER_API_KEY = $null
        $template = Join-Path $attempt 'git-template'
        [void][IO.Directory]::CreateDirectory($checkout)
        [void][IO.Directory]::CreateDirectory($template)
        & $git -c core.fsmonitor=false init --quiet --initial-branch=main "--template=$template" $checkout
        if ($LASTEXITCODE -ne 0) { throw 'Could not initialize the walkthrough workspace.' }
    }
    Write-Host "Using the Bitdeer key from $credentialSource."
    Write-Host ('Workspace {0}' -f $checkout)
    Write-Host ('To reopen, run .\Start-Constellate-Live.cmd -Workspace "{0}" from the repository.' -f $checkout)
    $launch = @('--live','--dotnet',$dotnet,'--relate-binary',$relate,
        '--live-root',(Join-Path $attempt 'runs'),'--workspace',$checkout,
        '--harness','claude-code','--claude-executable',$claude,
        '--claude-bitdeer-model','zai-org/GLM-5.3','--claude-bitdeer-client-limits')
    $env:BITDEER_API_KEY = $key
    & $app @launch | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Constellate exited $LASTEXITCODE." }
} finally {
    $env:BITDEER_API_KEY = $originalKey
}
