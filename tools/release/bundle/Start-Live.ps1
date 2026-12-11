# Opens Constellate on a live workspace you choose, with your signed-in Claude Code. Start-Live.cmd runs this script.
# It ships in the Windows download beside Constellate.exe (tools/release/New-Bundle.ps1) and runs in Windows PowerShell 5.1
# or PowerShell 7. It finds Git, the .NET 10 SDK and the native claude.exe, says what is missing, and starts the app with
# their real paths: the app takes no tool by name for a live session. The app then asks for the workspace folder.
#   Start-Live.cmd                                   your signed-in Claude Code
#   Start-Live.cmd -ClaudeExecutable C:\path\to\claude.exe
#   Start-Live.cmd -DryRun                           check, print the command, start nothing
param([string]$ClaudeExecutable, [switch]$DryRun)
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$app = Join-Path $here 'Constellate.exe'

function Stop-Live([string]$Message) {
    Write-Host ''
    Write-Host $Message -ForegroundColor Yellow
    exit 1
}

# The app refuses a live launch file or folder that is, or sits under, a link; OneDrive and other synced folders are marked so.
function Get-RedirectedPart([string]$Folder) {
    for ($directory = [IO.DirectoryInfo]::new($Folder); $directory; $directory = $directory.Parent) {
        if ($directory.Exists -and ($directory.Attributes -band [IO.FileAttributes]::ReparsePoint)) { return $directory.FullName }
    }
    $null
}

function Resolve-RealFile([string]$Path) {
    $item = Get-Item -LiteralPath $Path -Force
    for ($hops = 0; $item.LinkType -and $hops -lt 8; $hops++) {
        $target = @($item.Target)[0]
        if (-not [IO.Path]::IsPathRooted($target)) { $target = Join-Path $item.DirectoryName $target }
        $item = Get-Item -LiteralPath $target -Force
    }
    $item.FullName
}

function Find-Tool([string]$Name) {
    $command = Get-Command $Name -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($command) { Resolve-RealFile $command.Source }
}

function Find-Claude {
    $candidates = New-Object System.Collections.Generic.List[string]
    foreach ($command in @(Get-Command claude -All -ErrorAction SilentlyContinue)) {
        if ($command.CommandType -notin 'Application', 'ExternalScript') { continue }
        if ([IO.Path]::GetExtension($command.Source) -ieq '.exe') { $candidates.Add($command.Source); continue }
        # npm puts a wrapper on PATH; the native executable is in the package beside it.
        $candidates.Add((Join-Path (Split-Path -Parent $command.Source) 'node_modules\@anthropic-ai\claude-code\bin\claude.exe'))
    }
    $candidates.Add((Join-Path $HOME '.local\bin\claude.exe'))   # Anthropic's own installer
    foreach ($candidate in $candidates) {
        if (Test-Path -LiteralPath $candidate -PathType Leaf) { return Resolve-RealFile $candidate }
    }
    $null
}

# True or false from Claude Code's own "auth status" (only its loggedIn field is read), or $null when it gave no answer in 30 s.
# Asked with only the names the app gives a session (StandardCliLaunch.OsEnvironmentNames), so the answer is the session's own.
function Test-SignedIn([string]$Claude) {
    $start = New-Object System.Diagnostics.ProcessStartInfo $Claude, 'auth status'
    $start.UseShellExecute = $false; $start.CreateNoWindow = $true
    $start.RedirectStandardOutput = $true; $start.RedirectStandardError = $true
    $start.EnvironmentVariables.Clear()
    foreach ($name in 'PATH', 'SystemRoot', 'WINDIR', 'TEMP', 'TMP', 'TMPDIR', 'USERPROFILE', 'HOME', 'USER', 'LOGNAME', 'APPDATA',
            'LOCALAPPDATA', 'PROGRAMDATA', 'CODEX_HOME', 'DOTNET_ROOT', 'DOTNET_ROOT_X64') {
        $value = [Environment]::GetEnvironmentVariable($name)
        if ($null -ne $value) { $start.EnvironmentVariables[$name] = $value }
    }
    try { $process = [System.Diagnostics.Process]::Start($start) } catch { return $null }
    $output = $process.StandardOutput.ReadToEndAsync(); $null = $process.StandardError.ReadToEndAsync()
    if (-not $process.WaitForExit(30000)) { try { $process.Kill() } catch { }; return $null }
    $text = $output.Result -replace '\s', ''
    if ($text -match '"loggedIn":true') { return $true }
    if ($text -match '"loggedIn":false') { return $false }
    $null
}

Write-Host 'Constellate live: checking what it needs.'
if (-not (Test-Path -LiteralPath $app -PathType Leaf)) { Stop-Live "Constellate.exe is not beside this script in $here. Extract the whole zip and start again." }
if ($redirected = Get-RedirectedPart $here) {
    Stop-Live ("This folder is under $redirected, which is a link or a synced folder such as OneDrive, and live mode will not run from there. " +
        'Extract the zip into a plain local folder, for example C:\Constellate, and start again.')
}
if (-not (Test-Path -LiteralPath (Join-Path ([Environment]::SystemDirectory) 'vcruntime140.dll'))) {
    Stop-Live "Relate needs the Visual C++ v14 x64 runtime. Install it with 'winget install --id Microsoft.VCRedist.2015+.x64 -e' and start again."
}

$git = Find-Tool 'git.exe'
if (-not $git) { Stop-Live "Git is needed. Install it with 'winget install --id Git.Git -e', then start again." }
Write-Host "  Git          $git"

$dotnet = Find-Tool 'dotnet.exe'
$sdkInstall = "Install it with 'winget install --id Microsoft.DotNet.SDK.10 -e', then start again."
if (-not $dotnet) { Stop-Live "Live mode needs the .NET 10 SDK: the app builds the code the sessions write and starts its tool server with dotnet. $sdkInstall" }
$sdks = @(& $dotnet --list-sdks 2>$null) | Where-Object { $_ -match '^10\.' }
if (-not $sdks) { Stop-Live "Live mode needs the .NET 10 SDK; $dotnet lists none. $sdkInstall" }
Write-Host "  .NET SDK     $(($sdks[-1] -split ' ')[0])  ($dotnet)"

$claudeInstall = "Install it with 'winget install --id Anthropic.ClaudeCode -e', run claude once and sign in with /login, then start again."
if ($ClaudeExecutable) {
    if (-not (Test-Path -LiteralPath $ClaudeExecutable -PathType Leaf)) { Stop-Live "Claude Code was not found at $ClaudeExecutable." }
    $claude = Resolve-RealFile (Resolve-Path -LiteralPath $ClaudeExecutable).ProviderPath
} else {
    $claude = Find-Claude
    if (-not $claude) { Stop-Live "Claude Code (claude.exe) was not found. $claudeInstall" }
}
if ([IO.Path]::GetExtension($claude) -ine '.exe') { Stop-Live "The app needs the native claude.exe, not $claude. Pass its path: Start-Live.cmd -ClaudeExecutable C:\path\to\claude.exe" }
switch (Test-SignedIn $claude) {
    $true { Write-Host "  Claude Code  $claude  (signed in)" }
    $false { Stop-Live 'Claude Code is not signed in on this computer: run claude, then /login, and start again.' }
    default { Write-Host "  Claude Code  $claude  (its sign-in could not be checked: if a session says Not logged in, run claude, then /login)" }
}

Write-Host ''
if ($DryRun) {
    Write-Host 'Dry run: nothing was started. A real launch runs:'
    Write-Host ("& '{0}' --live --dotnet '{1}' --harness claude-code --claude-executable '{2}'" -f $app, $dotnet, $claude)
    exit 0
}
Write-Host 'Starting Constellate. Choose a workspace: a Git folder of yours, or a new, empty one. Close the window to stop.'
$ErrorActionPreference = 'Continue'
# Piped, so that this window waits and shows what the app says if it cannot start.
& $app --live --dotnet $dotnet --harness claude-code --claude-executable $claude 2>&1 | ForEach-Object { "$_" }
if ($LASTEXITCODE -ne 0) { Stop-Live "Constellate exited with code $LASTEXITCODE. Its run log is in $env:LOCALAPPDATA\Constellate\logs." }
