#Requires -Version 7.4
# Behavioral helper regressions; no model, GUI, application build or external service.
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'ReplayKit.Common.ps1')
$checkout = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$root = Join-Path $checkout ('.relate/replay-helper-tests/' + [Guid]::NewGuid().ToString('N'))
[void](Assert-ReplayKitRealPath $root)
[void][IO.Directory]::CreateDirectory($root)
$count = 0
function Check($Condition, [string]$Message) { if (-not $Condition) { throw $Message }; $script:count++ }
function Refuses([scriptblock]$Operation, [string]$Message) {
    $refused = $false
    try { & $Operation | Out-Null } catch { $refused = $true }
    Check $refused $Message
}
try {
    Check ((Get-ReplayKitNativeRid) -match '^(win|linux|osx)-(x64|arm64)$') 'Native RID must use the pinned vocabulary.'
    Check (-not (Test-ReplayKitInside $root $root)) 'A root is not its own strict descendant.'
    $volume = [IO.Path]::GetPathRoot($root)
    Check (-not (Test-ReplayKitInside $volume $volume)) 'Volume-root equality is not containment.'
    Check (-not (Test-ReplayKitInside ($root + '-sibling') $root)) 'Sibling prefixes are not containment.'
    [IO.File]::WriteAllText((Join-Path $root 'z.txt'), 'last')
    [IO.File]::WriteAllText((Join-Path $root 'A.txt'), 'first')
    [void][IO.Directory]::CreateDirectory((Join-Path $root 'nested'))
    [IO.File]::WriteAllText((Join-Path $root 'nested/LICENSE.txt'), 'license')
    $inventory = @(Get-ReplayKitInventory $root)
    Check (($inventory.Path -join ',') -ceq 'A.txt,nested/LICENSE.txt,z.txt') 'Inventory paths must be ordinally sorted.'
    Check ($inventory[0].Sha256 -ceq (Get-FileHash -LiteralPath (Join-Path $root 'A.txt')).Hash) 'Inventory must hash actual bytes.'
    Check (@(Get-ReplayKitInventory $root @('z.txt')).Count -eq 2) 'Only exact excluded paths may be omitted.'
    Check (@(Get-ReplayKitNoticeFiles $root).Count -eq 1) 'Nested license files must be discovered.'
    foreach ($relative in @('../z.txt','/z.txt','nested/../z.txt','nested\LICENSE.txt','missing','z.txt:other')) {
        Refuses { Get-ReplayKitFile $root $relative } 'Traversal, rooted, missing and ambiguous paths must be refused.'
    }
    [void][IO.Directory]::CreateSymbolicLink((Join-Path $root 'alias'), (Join-Path $root 'nested'))
    Refuses { Assert-ReplayKitRealPath (Join-Path $root 'alias/new/path') } 'Redirected ancestors must be refused even for missing leaves.'
    Refuses { Get-ReplayKitInventory $root } 'Inventory must refuse directory redirects.'
    [IO.Directory]::Delete((Join-Path $root 'alias'))
    [void][IO.File]::CreateSymbolicLink((Join-Path $root 'dangling'), (Join-Path $root 'absent'))
    Refuses { Assert-ReplayKitRealPath (Join-Path $root 'dangling') } 'Dangling links must be refused.'
    [IO.File]::Delete((Join-Path $root 'dangling'))

    $shell = [Environment]::ProcessPath
    $worker = Join-Path $root 'worker.ps1'
    [IO.File]::WriteAllText($worker, 'param([string]$Value) [Console]::Out.Write($Value); [Console]::Error.Write("err"); exit 7')
    $run = Invoke-ReplayKitProcess $shell @('-NoProfile','-File',$worker,'space ; $(no-shell)') $root ([TimeSpan]::FromSeconds(10))
    Check ($run.Exit -eq 7 -and $run.Output -ceq 'space ; $(no-shell)' -and $run.Error -ceq 'err') 'Original exit, arguments and both streams must be preserved.'
    [IO.File]::WriteAllText($worker, 'param([string]$PidFile) [IO.File]::WriteAllText($PidFile,[string]$PID); Start-Sleep -Seconds 60')
    $pidFile = Join-Path $root 'child.pid'
    $failure = $null
    try { Invoke-ReplayKitProcess $shell @('-NoProfile','-File',$worker,$pidFile) $root ([TimeSpan]::FromSeconds(2)) | Out-Null } catch { $failure = $_ }
    Check ($null -ne $failure -and $failure.Exception -is [TimeoutException]) 'Deadline must preserve the original timeout failure.'
    $child = [int][IO.File]::ReadAllText($pidFile)
    Check (-not (Get-Process -Id $child -ErrorAction SilentlyContinue)) 'The original timed-out process must be absent.'

    # Explicit trusted-tool opt-in must be narrow: kit payloads remain redirect-free.
    $toolLink = Join-Path $root ('trusted-pwsh' + $(if ((Get-ReplayKitNativeRid).StartsWith('win-')) { '.exe' } else { '' }))
    [void][IO.File]::CreateSymbolicLink($toolLink, $shell)
    Refuses { Invoke-ReplayKitProcess $toolLink @('-NoProfile','-Version') $root ([TimeSpan]::FromSeconds(10)) } 'Payload process paths must reject symlinks by default.'
    $linkedRun = Invoke-ReplayKitProcess $toolLink @('-NoProfile','-Version') $root ([TimeSpan]::FromSeconds(10)) -ResolveTrustedTool
    Check ($linkedRun.Exit -eq 0 -and $linkedRun.Output.StartsWith('PowerShell ')) 'Explicit trusted build tools must support normal executable symlinks.'
    Refuses { Get-ReplayKitFile $root ([IO.Path]::GetFileName($toolLink)) } 'Trusted tool resolution must not weaken payload file confinement.'
    [IO.File]::Delete($toolLink)
    $toolDirectoryLink = Join-Path $root 'trusted-tool-directory'
    [void][IO.Directory]::CreateSymbolicLink($toolDirectoryLink, [IO.Path]::GetDirectoryName($shell))
    $throughDirectory = Join-Path $toolDirectoryLink ([IO.Path]::GetFileName($shell))
    Refuses { Invoke-ReplayKitProcess $throughDirectory @('-NoProfile','-Version') $root ([TimeSpan]::FromSeconds(10)) } 'Payload execution must reject redirected tool ancestors by default.'
    $directoryRun = Invoke-ReplayKitProcess $throughDirectory @('-NoProfile','-Version') $root ([TimeSpan]::FromSeconds(10)) -ResolveTrustedTool
    Check ($directoryRun.Exit -eq 0 -and $directoryRun.Output.StartsWith('PowerShell ')) 'Trusted tool resolution must canonicalize ancestor links deliberately.'
    [IO.Directory]::Delete($toolDirectoryLink)
    [void][IO.File]::CreateSymbolicLink($toolLink, (Join-Path $root 'absent-tool'))
    Refuses { Invoke-ReplayKitProcess $toolLink @('-Version') $root ([TimeSpan]::FromSeconds(10)) -ResolveTrustedTool } 'Trusted-tool opt-in must still reject dangling links.'
    [IO.File]::Delete($toolLink)

    $runtime = New-ReplayKitRuntimeDirectory @($root)
    Check (-not (Test-ReplayKitInside $runtime $root)) 'Runtime state must be outside excluded roots.'
    [IO.Directory]::Delete($runtime)
    Refuses { New-ReplayKitRuntimeDirectory @([IO.Path]::GetTempPath()) } 'Excluding the entire temp root must fail before creation.'
    # OS temporary-directory aliases are common on macOS. Change only this
    # test process's normal OS temp variables and restore all of them on failure.
    $physicalTemp = Join-Path $root 'os-temp-real'
    $aliasedTemp = Join-Path $root 'os-temp-alias'
    [void][IO.Directory]::CreateDirectory($physicalTemp)
    [void][IO.Directory]::CreateSymbolicLink($aliasedTemp, $physicalTemp)
    $previousTempVariables = @{}
    foreach ($name in @('TMPDIR','TMP','TEMP')) { $previousTempVariables[$name] = [Environment]::GetEnvironmentVariable($name) }
    try {
        foreach ($name in @('TMPDIR','TMP','TEMP')) { [Environment]::SetEnvironmentVariable($name, $aliasedTemp) }
        Check ([IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetTempPath()) -ceq $aliasedTemp) 'The test must exercise a genuine selected OS temporary alias.'
        $aliasedRuntime = New-ReplayKitRuntimeDirectory @((Join-Path $root 'nested'))
        Check ((Test-ReplayKitInside $aliasedRuntime $physicalTemp) -and [IO.Directory]::Exists($aliasedRuntime)) 'An OS temp alias must create state under its canonical physical root.'
        [IO.Directory]::Delete($aliasedRuntime)
        $beforeRefusal = @([IO.Directory]::EnumerateFileSystemEntries($physicalTemp))
        Refuses { New-ReplayKitRuntimeDirectory @($physicalTemp) } 'A temp alias resolving into an excluded root must be refused.'
        Check (@([IO.Directory]::EnumerateFileSystemEntries($physicalTemp)).Count -eq $beforeRefusal.Count) 'Excluded temp aliases must be refused before creating runtime state.'
        Refuses { Assert-ReplayKitRealPath $aliasedTemp } 'OS temp alias support must not weaken payload root confinement.'
    }
    finally {
        foreach ($name in @('TMPDIR','TMP','TEMP')) { [Environment]::SetEnvironmentVariable($name, $previousTempVariables[$name]) }
        [IO.Directory]::Delete($aliasedTemp)
    }
    [pscustomobject]@{Passed=$count; Failed=0; NativeRid=(Get-ReplayKitNativeRid)} | ConvertTo-Json
}
finally {
    # All paths are owned by this unique fixture. Never recursively follow a failed-test link.
    if ([IO.Directory]::Exists($root)) {
        foreach ($link in @('alias','dangling','trusted-pwsh','trusted-pwsh.exe','trusted-tool-directory')) {
            $path = Join-Path $root $link
            try {
                $attributes = [IO.File]::GetAttributes($path)
                if (($attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
                    if (($attributes -band [IO.FileAttributes]::Directory) -ne 0) { [IO.Directory]::Delete($path) } else { [IO.File]::Delete($path) }
                }
            } catch [IO.FileNotFoundException] { } catch [IO.DirectoryNotFoundException] { }
        }
        [IO.Directory]::Delete($root, $true)
    }
}
