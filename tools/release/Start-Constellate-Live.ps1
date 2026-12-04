#Requires -Version 7.4
[CmdletBinding()]
param([string]$Workspace, [switch]$VerifyOnly, [string]$FrozenSource)

$ErrorActionPreference = 'Stop'
if (!$IsWindows) { throw 'This walkthrough uses the prepared Windows kit.' }
. (Join-Path $PSScriptRoot 'ReplayKit.Common.ps1')
$repo = Assert-ReplayKitRealPath ([IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..')))
$frozen = $PSBoundParameters.ContainsKey('FrozenSource')
$revision = if ($frozen) { $FrozenSource } else { '31bbd1e' }
$candidates = Import-PowerShellDataFile -LiteralPath (Join-Path $PSScriptRoot 'FrozenCheckpointKits.psd1')
if ([string]::IsNullOrWhiteSpace($revision) -or !$candidates.ContainsKey($revision)) {
    throw 'Use the pinned source revision recorded at freeze.'
}
$revision = $revision.ToLowerInvariant()
$candidate = $candidates[$revision]
$kit = Join-Path $repo $candidate.Kit
$manifestPath = Get-ReplayKitFile $kit 'kit.manifest.json'
if ((Get-FileHash -LiteralPath $manifestPath).Hash -cne $candidate.Manifest) {
    throw 'The local Windows walkthrough kit differs from its verified copy.'
}
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
if (!$manifest.Source.Revision.StartsWith($revision, [StringComparison]::Ordinal)) {
    throw 'The local Windows walkthrough kit has a different source revision.'
}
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
$appModule = Get-ReplayKitFile $kit 'app/Constellate.App.dll'
$relate = Get-ReplayKitFile $kit 'relate/relate-windows-amd64.exe'
$claude = Get-ReplayKitFile $repo '.relate/morning-demo-20261203/claude-2.1.334/claude.exe'
$pins = [ordered]@{
    $app = $candidate.AppHost
    $appModule = $candidate.AppModule
    $relate = '08F3E1BA00737C4600B73605AD8FA576B5EEE7706BB03DD33E05D9276836AE4A'
    $claude = '2D475C75332DFEB351A5B3596AFDEF2D9C9A221364B8C975C52BF350A3F62886'
}
foreach ($pin in $pins.GetEnumerator()) {
    if ((Get-FileHash -LiteralPath $pin.Key).Hash -cne $pin.Value) {
        throw "The prepared Windows walkthrough input differs at $($pin.Key)."
    }
}
$git = (Get-Command git.exe -CommandType Application | Select-Object -First 1).Source
$dotnet = if ($frozen) { Get-ReplayKitFile 'C:/Program Files/dotnet' 'dotnet.exe' }
    else { (Get-Command dotnet.exe -CommandType Application | Select-Object -First 1).Source }
if (!(Test-Path -LiteralPath 'D:/' -PathType Container)) { throw 'The live walkthrough needs the local D: drive.' }
$runRoot = if ($frozen) { Assert-ReplayKitRealPath "D:/Constellate-Frozen-Checkpoint/$revision" }
    else { Assert-ReplayKitRealPath 'D:/Constellate-Live-Walkthrough' }
$verification = [ordered]@{ Source=$manifest.Source.Revision; VerifiedFiles=$inventory.Count; RunRoot=$runRoot; Model='zai-org/GLM-5.3' }
if ($VerifyOnly -and $frozen) {
    $verification['ManifestSha256'] = $candidate.Manifest
    return [pscustomobject]$verification
}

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
    $verification['CredentialSource'] = $credentialSource
    return [pscustomobject]$verification
}

if ($PSBoundParameters.ContainsKey('Workspace')) {
    if ([string]::IsNullOrWhiteSpace($Workspace)) { throw 'Supply the workspace path printed by the launcher.' }
    $checkout = Assert-ReplayKitRealPath $Workspace
    $attempt = [IO.Path]::GetDirectoryName($checkout)
    $gitDirectory = Assert-ReplayKitRealPath (Join-Path $checkout '.git')
    if (!(Test-ReplayKitInside $checkout $runRoot) -or [IO.Path]::GetDirectoryName($attempt) -cne $runRoot -or
        [IO.Path]::GetFileName($attempt) -cnotmatch '^[a-f0-9]{32}$' -or [IO.Path]::GetFileName($checkout) -cne 'workspace' -or
        ![IO.Directory]::Exists($gitDirectory)) { throw 'Choose a Git workspace in the run directory for this launch.' }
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
    if (!$PSBoundParameters.ContainsKey('Workspace')) {
        $env:BITDEER_API_KEY = $null
        $template = Join-Path $attempt 'git-template'
        [void][IO.Directory]::CreateDirectory($checkout)
        [void][IO.Directory]::CreateDirectory($template)
        $gitArguments = @('--no-optional-locks','-c','core.fsmonitor=false','init','--quiet','--initial-branch=main',"--template=$template")
        $initialized = Invoke-ReplayKitProcess $git $gitArguments $checkout ([TimeSpan]::FromSeconds(10)) -CleanGitEnvironment
        $gitDirectory = Assert-ReplayKitRealPath (Join-Path $checkout '.git')
        if ($initialized.Exit -ne 0 -or ![IO.Directory]::Exists($gitDirectory)) {
            throw 'Could not initialize the walkthrough workspace.'
        }
    }
    Write-Host "Using the Bitdeer key from $credentialSource."
    Write-Host ('Workspace {0}' -f $checkout)
    $reopen = if ($frozen) { "-FrozenSource $revision " } else { '' }
    Write-Host ('To reopen, run .\Start-Constellate-Live.cmd {0}-Workspace "{1}" from the repository.' -f $reopen, $checkout)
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
