<#
.SYNOPSIS
Starts the Constellate desktop app in live mode, with Claude Code, from this checkout.

.DESCRIPTION
Checks what live mode needs, fetches the pinned Relate binary, builds the app in Release and starts it on a Git
workspace. Unless -Workspace names one, each launch makes a new, empty Git workspace under
%LOCALAPPDATA%\Constellate\workspaces and prints how to reopen it. The guide is docs/setup-windows.md.

  pwsh demo/live.ps1                                   your signed-in Claude Code
  pwsh demo/live.ps1 -BitdeerModel zai-org/GLM-5.3     Bitdeer; set BITDEER_API_KEY in this window first
  pwsh demo/live.ps1 -DryRun                           check what it can, print the commands, start nothing
  pwsh demo/live.ps1 -VerifyStartup                    start the store and the mind host without a window
                                                       or a model, report, and close them

.PARAMETER Workspace
The Git repository the app keeps its ledger in, such as one an earlier launch made. Default: a new, empty one.

.PARAMETER ClaudeExecutable
The native Claude Code executable (claude.exe). Default: found from the claude command on PATH.

.PARAMETER BitdeerModel
Use Bitdeer instead of your signed-in Claude Code, for example zai-org/GLM-5.3. Needs BITDEER_API_KEY. The app's
client limits are always on for this route: each Claude Code session gets --max-budget-usd 0.25 and --max-turns 8.

.PARAMETER LiveRoot
Where the app keeps each run's private folders. Default: the app's own, %LOCALAPPDATA%\Constellate\live.
#>
[CmdletBinding()]
param(
    [string]$Workspace,
    [string]$ClaudeExecutable,
    [string]$BitdeerModel,
    [string]$LiveRoot,
    [switch]$NoBuild,
    [switch]$DryRun,
    [switch]$VerifyStartup
)
$ErrorActionPreference = 'Stop'

# This part must also parse in Windows PowerShell 5.1, so that an old shell gets a plain sentence.
function Stop-Launch([string]$Message) {
    [Console]::Error.WriteLine('live.ps1: ' + $Message)
    exit 1
}
$version = $PSVersionTable.PSVersion
if ($version.Major -lt 7 -or ($version.Major -eq 7 -and $version.Minor -lt 4)) {
    Stop-Launch ("PowerShell 7.4 or later is needed; this is $version. Install it with " +
        "'winget install --id Microsoft.PowerShell -e', open a new window and run 'pwsh demo/live.ps1'.")
}

$checkout = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))

function Get-FullPath([string]$Path) { $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Path) }

# The app refuses a launch file or folder that is, or sits under, a symbolic link or junction.
function Get-RedirectedPart([string]$Path) {
    $item = [IO.FileInfo]::new($Path)
    if ($item.Exists -and ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) { return $item.FullName }
    for ($directory = [IO.DirectoryInfo]::new($Path); $directory; $directory = $directory.Parent) {
        if ($directory.Exists -and ($directory.Attributes -band [IO.FileAttributes]::ReparsePoint)) { return $directory.FullName }
    }
    $null
}

function Resolve-RealFile([string]$Path) {
    $target = [IO.File]::ResolveLinkTarget($Path, $true)
    if ($target) { $target.FullName } else { [IO.Path]::GetFullPath($Path) }
}

function Find-Claude {
    $candidates = [Collections.Generic.List[string]]::new()
    foreach ($command in @(Get-Command claude -All -ErrorAction SilentlyContinue)) {
        if ($command.CommandType -notin 'Application', 'ExternalScript') { continue }
        $source = $command.Source
        if (-not $IsWindows -or [IO.Path]::GetExtension($source) -ieq '.exe') { $candidates.Add($source); continue }
        # npm puts a shell wrapper on PATH. The native executable is in the package beside it.
        $candidates.Add((Join-Path (Split-Path -Parent $source) 'node_modules/@anthropic-ai/claude-code/bin/claude.exe'))
    }
    if ($IsWindows) { $candidates.Add((Join-Path $HOME '.local/bin/claude.exe')) }   # Anthropic's own installer
    foreach ($candidate in $candidates) {
        if (Test-Path -LiteralPath $candidate -PathType Leaf) { return Resolve-RealFile $candidate }
    }
    $null
}

function Format-Command([string]$Executable, [string[]]$Arguments) {
    $parts = foreach ($value in @($Executable) + $Arguments) {
        if ($value -cmatch '^[A-Za-z0-9_\-./:=]+$' -and $value -ne $Executable) { $value }
        else { "'" + ($value -replace "'", "''") + "'" }
    }
    '& ' + ($parts -join ' ')
}

function Write-Found([string]$What, [string]$Value) { Write-Host ('  {0,-18} {1}' -f $What, $Value) }

Write-Host 'Constellate live mode: checking what it needs.'
Write-Found 'PowerShell' $version

# The app runs from this clone and refuses a folder under a link. OneDrive and other synced folders are marked so.
if ($redirected = Get-RedirectedPart $checkout) {
    Stop-Launch ("This clone is under $redirected, which is a link or a synced folder such as OneDrive, and the app " +
        "will not run from there. Clone the repository into a plain local folder, for example C:\src\Constellate.")
}

# --- Git -------------------------------------------------------------------------------------------
if (-not (Get-Command git -CommandType Application -ErrorAction SilentlyContinue)) {
    Stop-Launch "Git is needed. Install it with 'winget install --id Git.Git -e' and open a new PowerShell window."
}

# --- The .NET SDK that global.json asks for ---------------------------------------------------------
$dotnetCommand = Get-Command dotnet -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
$sdkInstall = "Install it with 'winget install --id Microsoft.DotNet.SDK.10 -e' and open a new PowerShell window."
if (-not $dotnetCommand) { Stop-Launch ".NET SDK 10 is needed and the dotnet command was not found. $sdkInstall" }
$dotnet = Resolve-RealFile $dotnetCommand.Source
$wanted = [version](Get-Content -LiteralPath (Join-Path $checkout 'global.json') -Raw | ConvertFrom-Json).sdk.version
$sdks = @(& $dotnet --list-sdks) | ForEach-Object {
    if ($_ -match '^(\d+)\.(\d+)\.(\d+)\s') { [version]::new([int]$Matches[1], [int]$Matches[2], [int]$Matches[3]) }
}
# rollForward latestPatch: the same major, minor and feature band (the hundreds of the patch), at least that patch.
$sdk = $sdks | Where-Object {
    $_.Major -eq $wanted.Major -and $_.Minor -eq $wanted.Minor -and
    [math]::Floor($_.Build / 100) -eq [math]::Floor($wanted.Build / 100) -and $_.Build -ge $wanted.Build
} | Sort-Object -Descending | Select-Object -First 1
if (-not $sdk) {
    $band = '{0}.{1}.{2}xx' -f $wanted.Major, $wanted.Minor, [math]::Floor($wanted.Build / 100)
    Stop-Launch ".NET SDK $band ($wanted or a later patch) is needed; installed: $(@($sdks) -join ', '). $sdkInstall"
}
if ($IsWindows -and [IO.Path]::GetFileName($dotnet) -cne 'dotnet.exe') { Stop-Launch "The app needs the real dotnet.exe; found $dotnet." }
if ($redirected = Get-RedirectedPart $dotnet) { Stop-Launch "dotnet is reached through a link at $redirected; the app needs its real folder." }
Write-Found '.NET SDK' "$sdk  ($dotnet)"

# --- The Visual C++ runtime that the Relate binary uses on Windows ----------------------------------
if ($IsWindows -and -not (Test-Path -LiteralPath (Join-Path ([Environment]::SystemDirectory) 'vcruntime140.dll'))) {
    Stop-Launch ("Relate needs the Visual C++ v14 x64 runtime. Install it with " +
        "'winget install --id Microsoft.VCRedist.2015+.x64 -e'.")
}

# --- Claude Code ------------------------------------------------------------------------------------
$claudeInstall = "Install it with 'winget install --id Anthropic.ClaudeCode -e' and open a new PowerShell window, or pass -ClaudeExecutable C:\path\to\claude.exe."
if ($ClaudeExecutable) {
    $requested = Get-FullPath $ClaudeExecutable
    if (-not (Test-Path -LiteralPath $requested -PathType Leaf)) { Stop-Launch "Claude Code was not found at $requested." }
    $claude = Resolve-RealFile $requested
} else {
    $claude = Find-Claude
    if (-not $claude) { Stop-Launch "The Claude Code command line (claude) was not found. $claudeInstall" }
}
if ([IO.Path]::GetExtension($claude).ToLowerInvariant() -in '.cmd', '.bat', '.ps1') {
    Stop-Launch "The app needs the native claude.exe, not the wrapper $claude. $claudeInstall"
}
if ($redirected = Get-RedirectedPart $claude) { Stop-Launch "claude is reached through a link at $redirected; pass its real path with -ClaudeExecutable." }
$claudeVersion = @(& $claude --version 2>&1) -join ' '
if ($LASTEXITCODE -ne 0) { Stop-Launch "'$claude --version' failed: $claudeVersion" }
Write-Found 'Claude Code' "$claudeVersion  ($claude)"

# --- The model route --------------------------------------------------------------------------------
if ($BitdeerModel) {
    # The same rules as the app's ClaudeBitdeerRoute, so that a dry run fails where a real launch would.
    $modelPrefix = 'zai-org/GLM-'
    if (-not $BitdeerModel.StartsWith($modelPrefix, [StringComparison]::Ordinal) -or $BitdeerModel.Length -gt 128 -or
        $BitdeerModel.Substring($modelPrefix.Length) -cnotmatch '^[A-Za-z0-9._-]+\z') {
        Stop-Launch ("The app accepts Bitdeer models named zai-org/GLM- and a version of letters, digits, '.', '_' or '-', " +
            "such as zai-org/GLM-5.3; got $BitdeerModel.")
    }
    $setKey = "In this window run `$env:BITDEER_API_KEY = Read-Host 'Bitdeer API key' -MaskInput (this keeps the key out of your history)"
    $key = $env:BITDEER_API_KEY
    if ([string]::IsNullOrWhiteSpace($key)) {
        Stop-Launch ("-BitdeerModel needs your Bitdeer key in BITDEER_API_KEY. $setKey and start again, " +
            "or leave out -BitdeerModel to use your signed-in Claude Code.")
    }
    if ($key.Length -lt 16 -or $key.Length -gt 8192 -or $key -match '[\s\p{Cc}]') {
        Stop-Launch ("The value of BITDEER_API_KEY is not one the app accepts: it needs 16 to 8192 characters, with no spaces " +
            "or control characters. $setKey, paste the key and start again.")
    }
    $key = $null
    Write-Found 'Model route' "Bitdeer, $BitdeerModel; key from BITDEER_API_KEY (not shown)"
    Write-Found 'Spending limits' 'on: each Claude Code session gets --max-budget-usd 0.25 (Claude Code''s own estimate) and --max-turns 8'
} else {
    Write-Found 'Model route' 'your signed-in Claude Code, Claude Sonnet (sign in first with claude, then /login; not checked here)'
}

# --- Workspace and run folder -----------------------------------------------------------------------
# A checkpoint demo runs once per workspace, and the workspace receives the live ledger and the approved rules.
# So, like the verified release launcher, each launch gets a new, empty Git folder unless -Workspace names one.
$newWorkspace = -not $Workspace
if ($newWorkspace) {
    $workspaceRoot = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Constellate/workspaces'
    $attempt = [IO.Path]::GetFullPath((Join-Path $workspaceRoot (Get-Date -Format 'yyyyMMdd-HHmmss')))
    $workspacePath = Join-Path $attempt 'workspace'
    if (Test-Path -LiteralPath $attempt) { Stop-Launch "$attempt already exists; wait a second and start again." }
    if ($redirected = Get-RedirectedPart $workspaceRoot) {
        Stop-Launch "$workspaceRoot is under a link or a synced folder at $redirected. Make an empty Git folder elsewhere and pass it with -Workspace."
    }
    Write-Found 'Workspace' "$workspacePath  (new and empty; made with git init just before the app starts)"
} else {
    $workspacePath = Get-FullPath $Workspace
    if (-not (Test-Path -LiteralPath $workspacePath -PathType Container)) { Stop-Launch "The workspace folder was not found: $workspacePath" }
    $workspacePath = [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetFullPath($workspacePath))
    if (-not (Test-Path -LiteralPath (Join-Path $workspacePath '.git'))) {
        Stop-Launch "The workspace must be the top folder of a Git repository; $workspacePath has no .git. Run 'git init' there or choose another folder."
    }
    if ($redirected = Get-RedirectedPart $workspacePath) {
        Stop-Launch "The workspace is under $redirected, which is a link or a synced folder such as OneDrive; use a plain local folder."
    }
    Write-Found 'Workspace' $workspacePath
}
if ($LiveRoot) {
    $liveRootPath = Get-FullPath $LiveRoot
    if ($redirected = Get-RedirectedPart $liveRootPath) { Stop-Launch "-LiveRoot is reached through a link at $redirected; use its real folder." }
    Write-Found 'Run folders' $liveRootPath
}

# --- Relate -----------------------------------------------------------------------------------------
$getRelate = Join-Path $checkout 'tools/relate/Get-Relate.ps1'
if ($DryRun) {
    # Report without downloading: the same pin that Get-Relate.ps1 checks.
    $manifest = Get-Content -LiteralPath (Join-Path $checkout 'tools/relate/releases.json') -Raw | ConvertFrom-Json
    $os = if ($IsWindows) { 'win' } elseif ($IsMacOS) { 'osx' } else { 'linux' }
    $platform = $os + '-' + [Runtime.InteropServices.RuntimeInformation]::OSArchitecture.ToString().ToLowerInvariant()
    $asset = $manifest.platforms.PSObject.Properties[$platform]
    if (-not $asset) { Stop-Launch "Relate $($manifest.version) has no pinned binary for $platform." }
    $relate = Join-Path $checkout ('tools/relate/bin/' + $asset.Value.asset)
    $pinned = (Test-Path -LiteralPath $relate -PathType Leaf) -and (Get-FileHash -LiteralPath $relate -Algorithm SHA256).Hash -eq $asset.Value.sha256
    Write-Found 'Relate' ("$($manifest.version), $platform, " + $(if ($pinned) { "present, SHA-256 matches ($relate)" } else { 'not fetched yet; a real launch fetches it' }))
} else {
    $relateLines = @(& $getRelate)
    $relate = $relateLines[-1]
    Write-Found 'Relate' "$($relateLines[0])  ($relate)"
}

# --- Build and start --------------------------------------------------------------------------------
$project = Join-Path $checkout 'src/Constellate.App/Constellate.App.csproj'
$build = @('build', $project, '-c', 'Release', '-nologo', '-v:minimal')
$mode = if ($VerifyStartup) { '--verify-live-startup' } else { '--live' }
$run = @('run', '--project', $project, '-c', 'Release', '--no-build', '--',
    $mode, '--dotnet', $dotnet, '--harness', 'claude-code', '--claude-executable', $claude,
    '--relate-binary', $relate, '--workspace', $workspacePath)
if ($LiveRoot) { $run += @('--live-root', $liveRootPath) }
if ($BitdeerModel) { $run += @('--claude-bitdeer-model', $BitdeerModel, '--claude-bitdeer-client-limits') }

# The replay (demo/replay.ps1) builds into .relate/replay-build, so only this build counts for -NoBuild.
$builtApp = Join-Path $checkout 'src/Constellate.App/bin/Release/net10.0/Constellate.App.dll'
if ($NoBuild -and -not (Test-Path -LiteralPath $builtApp -PathType Leaf)) {
    Stop-Launch 'The app has not been built in Release here yet (the replay builds elsewhere). Run again without -NoBuild.'
}

if ($DryRun) {
    Write-Host ''
    Write-Host 'Dry run: nothing was fetched, made, built or started. A real launch runs:'
    if ($newWorkspace) { Write-Host (Format-Command 'git' @('init', '--quiet', '--initial-branch=main', $workspacePath)) }
    if (-not $NoBuild) { Write-Host (Format-Command $dotnet $build) }
    Write-Host (Format-Command $dotnet $run)
    exit 0
}

if (-not $NoBuild) {
    Write-Host 'Building the app in Release (the first build also restores packages and takes longer).'
    & $dotnet @build
    if ($LASTEXITCODE -ne 0) {
        # A build can fail once when another process (a second build, a virus scanner) holds a file it writes: CS2012.
        Write-Host 'The build failed; trying once more in five seconds, in case a file was in use.'
        Start-Sleep -Seconds 5
        & $dotnet @build
    }
    if ($LASTEXITCODE -ne 0) { Stop-Launch "The build failed with exit code $LASTEXITCODE; its errors are above." }
}

if ($newWorkspace) {
    # An empty template keeps hooks from a global Git template out of the workspace.
    $template = Join-Path $attempt 'git-template'
    [void][IO.Directory]::CreateDirectory($workspacePath)
    [void][IO.Directory]::CreateDirectory($template)
    & git -c core.fsmonitor=false init --quiet --initial-branch=main "--template=$template" $workspacePath
    if ($LASTEXITCODE -ne 0) { Stop-Launch "git init failed in $workspacePath with exit code $LASTEXITCODE." }
    Write-Host "New workspace: $workspacePath"
    Write-Host 'To reopen it later, run from this clone:'
    $reopen = "pwsh demo/live.ps1 -Workspace '{0}'" -f ($workspacePath -replace "'", "''")
    if ($BitdeerModel) { $reopen += " -BitdeerModel $BitdeerModel" }
    Write-Host $reopen
}

if ($VerifyStartup) { Write-Host 'Verifying live startup: no window, no model. The app prints a report and closes what it started.' }
else { Write-Host 'Starting Constellate. Close its window to stop.' }
& $dotnet @run
$exit = $LASTEXITCODE
if ($exit -ne 0) { Stop-Launch "Constellate exited with code $exit; its message is above." }
