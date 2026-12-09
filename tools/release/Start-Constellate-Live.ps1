#Requires -Version 7.4
[CmdletBinding()]
param([string]$Workspace, [switch]$VerifyOnly, [string]$FrozenSource, [switch]$ClaudeAccount)

$ErrorActionPreference = 'Stop'
if (!$IsWindows) { throw 'This walkthrough uses the prepared Windows kit.' }
. (Join-Path $PSScriptRoot 'ReplayKit.Common.ps1')
$repo = Assert-ReplayKitRealPath ([IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..')))
$frozen = $PSBoundParameters.ContainsKey('FrozenSource')
if ($ClaudeAccount -and $frozen) { throw 'The frozen checkpoint launcher uses the verified Bitdeer route. Use the Claude account launcher for an ordinary session.' }
if ($ClaudeAccount) {
    $revision = 'd8d45a0'
    $candidate = @{
        Kit = '.relate/ordinary-source-preview-20261204/Windows replay kit'
        Manifest = '64122A6E93EF11CDA22C348F6B21717E849CD75067254C374A8C46B97A17EE6E'
        AppHost = '95346635876ACBF17D97291E739B4EDC649FE662AA40F091ACAD556D22D7F971'
        AppModule = '554C65F3502F5EA1B87116A771AABFAFBA512594752CCAA0312AA990708A5DD1'
    }
} else {
    $revision = if ($frozen) { $FrozenSource } else { 'e662b83' }
    $candidates = Import-PowerShellDataFile -LiteralPath (Join-Path $PSScriptRoot 'FrozenCheckpointKits.psd1')
    if ([string]::IsNullOrWhiteSpace($revision) -or !$candidates.ContainsKey($revision)) {
        throw 'Use the pinned source revision recorded at freeze.'
    }
    $revision = $revision.ToLowerInvariant()
    $candidate = $candidates[$revision]
}
$kit = Join-Path $repo $candidate.Kit
if (!$frozen -and ![IO.Path]::Exists($kit)) {
    # The prepared kit is made on the owner's machine and is not in Git. From a plain clone the root launchers start
    # live mode from source instead, as README.md ("Setup and run", path 5) and docs/setup-windows.md describe.
    $live = @{}
    if ($Workspace) { $live.Workspace = $Workspace }
    if ($VerifyOnly) { $live.DryRun = $true }
    if (!$ClaudeAccount -and ![string]::IsNullOrWhiteSpace($env:BITDEER_API_KEY)) { $live.BitdeerModel = 'zai-org/GLM-5.3' }
    $route = if ($live.BitdeerModel) { 'Bitdeer, zai-org/GLM-5.3' } else { 'your signed-in Claude Code' }
    Write-Host "No prepared Windows kit in this clone: starting live mode from source with demo/live.ps1 ($route)."
    & (Join-Path $repo 'demo/live.ps1') @live
    exit $LASTEXITCODE
}
$manifest = Get-VerifiedWindowsWalkthroughManifest $kit $revision $candidate.Manifest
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
    elseif ($ClaudeAccount) { Assert-ReplayKitRealPath 'D:/Constellate-Claude-Account' }
    else { Assert-ReplayKitRealPath 'D:/Constellate/runs/Constellate-Live-Walkthrough' }
$models = if ($ClaudeAccount) { 'Sonnet or Haiku' } else { 'zai-org/GLM-5.3' }
$verification = [ordered]@{ Source=$manifest.Source.Revision; VerifiedFiles=$manifest.Files.Count; RunRoot=$runRoot; Model=$models }
if ($VerifyOnly -and $frozen) {
    $verification['ManifestSha256'] = $candidate.Manifest
    return [pscustomobject]$verification
}

$originalKey = $env:BITDEER_API_KEY
$removedEnvironment = @()
try {
    if ($ClaudeAccount) {
        # Match StandardCliLaunch.OsEnvironment for the auth probe and the ordinary App launch.
        $ownedEnvironment = @('PATH', 'SystemRoot', 'WINDIR', 'TEMP', 'TMP', 'USERPROFILE', 'HOME', 'APPDATA', 'LOCALAPPDATA', 'PROGRAMDATA', 'CODEX_HOME')
        $removedEnvironment = @(Get-ChildItem Env: | Where-Object Name -notin $ownedEnvironment)
        foreach ($entry in $removedEnvironment) { [Environment]::SetEnvironmentVariable($entry.Name, $null, 'Process') }
        $auth = Invoke-ReplayKitProcess $claude @('auth','status') $kit ([TimeSpan]::FromSeconds(20))
        $account = $null
        if ($auth.Exit -eq 0) {
            try { $account = $auth.Output | ConvertFrom-Json -AsHashtable -ErrorAction Stop }
            catch { } # Authentication output can contain the account identity.
        }
        if ($account.loggedIn -isnot [bool] -or !$account.loggedIn -or
            $account.authMethod -isnot [string] -or $account.authMethod -cne 'claude.ai') {
            throw 'Sign in to the default Claude Code profile with `claude auth login` in a terminal, then open Start-Constellate-Claude.cmd again.'
        }
        $credentialSource = 'the signed-in Claude Code account'
    } else {
        $key = $originalKey
        $credentialSource = 'the launch environment'
        if ([string]::IsNullOrWhiteSpace($key)) {
            $key = [Environment]::GetEnvironmentVariable('BITDEER_API_KEY', 'User')
            $credentialSource = 'your Windows user environment'
        }
        $needsPrompt = [string]::IsNullOrWhiteSpace($key)
        if ($needsPrompt) { $credentialSource = 'manual entry' }
    }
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

    if (!$ClaudeAccount) {
        if ($needsPrompt) {
            Write-Host 'Set BITDEER_API_KEY as a Windows user environment variable to skip this prompt on future launches.'
            $key = Read-Host 'Bitdeer API key' -MaskInput
        }
        if ([string]::IsNullOrWhiteSpace($key)) { throw 'Enter a Bitdeer API key to open the live walkthrough.' }
    }
    $env:BITDEER_API_KEY = $null
    if (!$PSBoundParameters.ContainsKey('Workspace')) {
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
    if ($ClaudeAccount) { Write-Host 'Using your Claude Code account. Choose Sonnet or Haiku in Start session.' }
    else { Write-Host "Using the Bitdeer key from $credentialSource." }
    Write-Host ('Workspace {0}' -f $checkout)
    $sourceArgument = if ($frozen) { " -FrozenSource $revision" } elseif ($ClaudeAccount) { ' -ClaudeAccount' } else { '' }
    $scriptLiteral = [Management.Automation.Language.CodeGeneration]::EscapeSingleQuotedStringContent($PSCommandPath)
    $workspaceLiteral = [Management.Automation.Language.CodeGeneration]::EscapeSingleQuotedStringContent($checkout)
    Write-Host 'To reopen this workspace, paste the next line into PowerShell.'
    Write-Host ("pwsh -NoProfile -File '{0}'{1} -Workspace '{2}'" -f $scriptLiteral, $sourceArgument, $workspaceLiteral)
    $launch = @('--live','--dotnet',$dotnet,'--relate-binary',$relate,
        '--live-root',(Join-Path $attempt 'runs'),'--workspace',$checkout,
        '--harness','claude-code','--claude-executable',$claude)
    if (!$ClaudeAccount) {
        $launch += @('--claude-bitdeer-model','zai-org/GLM-5.3','--claude-bitdeer-client-limits')
        $env:BITDEER_API_KEY = $key
    }
    & $app @launch | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Constellate exited $LASTEXITCODE." }
} finally {
    if ($ClaudeAccount) {
        foreach ($entry in $removedEnvironment) { [Environment]::SetEnvironmentVariable($entry.Name, $entry.Value, 'Process') }
    } else { $env:BITDEER_API_KEY = $originalKey }
}
