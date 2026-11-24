#Requires -Version 7.4
# Shared qualification helpers. Paths are local owned trees, never arbitrary links.
function Get-ReplayKitNativeRid {
    $platform = if ([Runtime.InteropServices.RuntimeInformation]::IsOSPlatform([Runtime.InteropServices.OSPlatform]::Windows)) { 'win' }
        elseif ([Runtime.InteropServices.RuntimeInformation]::IsOSPlatform([Runtime.InteropServices.OSPlatform]::Linux)) { 'linux' }
        elseif ([Runtime.InteropServices.RuntimeInformation]::IsOSPlatform([Runtime.InteropServices.OSPlatform]::OSX)) { 'osx' }
        else { throw 'Unsupported native operating system.' }
    $architecture = [Runtime.InteropServices.RuntimeInformation]::OSArchitecture.ToString().ToLowerInvariant()
    if ($architecture -notin @('x64','arm64')) { throw 'Unsupported native architecture.' }
    return "$platform-$architecture"
}

function Assert-ReplayKitRealPath([string]$Path) {
    if ([string]::IsNullOrWhiteSpace($Path)) { throw 'An explicit local path is required.' }
    $full = [IO.Path]::GetFullPath($Path)
    $current = [IO.Path]::GetPathRoot($full)
    $segments = $full.Substring($current.Length).Split([char[]]@([IO.Path]::DirectorySeparatorChar,[IO.Path]::AltDirectorySeparatorChar), [StringSplitOptions]::RemoveEmptyEntries)
    foreach ($segment in $segments) {
        $current = [IO.Path]::Combine($current,$segment)
        try { $attributes = [IO.File]::GetAttributes($current) }
        catch [IO.FileNotFoundException] { continue }
        catch [IO.DirectoryNotFoundException] { continue }
        if (($attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw "Redirected path is not permitted: $current" }
    }
    return $full
}

function Test-ReplayKitInside([string]$Path, [string]$Root) {
    $candidate = [IO.Path]::TrimEndingDirectorySeparator((Assert-ReplayKitRealPath $Path))
    $boundary = [IO.Path]::TrimEndingDirectorySeparator((Assert-ReplayKitRealPath $Root))
    $comparison = if ([Runtime.InteropServices.RuntimeInformation]::IsOSPlatform([Runtime.InteropServices.OSPlatform]::Windows)) { [StringComparison]::OrdinalIgnoreCase } else { [StringComparison]::Ordinal }
    $prefix = $boundary.TrimEnd([char[]]@([IO.Path]::DirectorySeparatorChar,[IO.Path]::AltDirectorySeparatorChar)) + [IO.Path]::DirectorySeparatorChar
    # Strict descendant: equality is deliberately not inside.
    return (-not $candidate.Equals($boundary,$comparison) -and $candidate.StartsWith($prefix,$comparison))
}

function Get-ReplayKitFile([string]$Root, [string]$RelativePath) {
    if ([string]::IsNullOrWhiteSpace($RelativePath) -or [IO.Path]::IsPathRooted($RelativePath) -or $RelativePath.Contains('\') -or $RelativePath.Contains(':') -or $RelativePath -match '[\x00-\x1f]') { throw 'Expected a confined portable relative file path.' }
    foreach ($segment in $RelativePath.Split('/')) {
        if ($segment -in @('','.','..') -or $segment.EndsWith('.') -or $segment.EndsWith(' ')) { throw 'Ambiguous relative file path.' }
    }
    $file = Assert-ReplayKitRealPath ([IO.Path]::Combine($Root,$RelativePath))
    if (-not (Test-ReplayKitInside $file $Root) -or -not [IO.File]::Exists($file)) { throw "Missing or unconfined file: $RelativePath" }
    return $file
}

# Only explicitly trusted host locations may be canonicalized: selected build
# tools and the OS temporary root. Payload roots/files continue to reject links.
function Resolve-ReplayKitHostPath([string]$Path, [ValidateSet('Tool','TemporaryDirectory')][string]$Kind) {
    if ([string]::IsNullOrWhiteSpace($Path) -or -not [IO.Path]::IsPathRooted($Path)) { throw 'A trusted host location requires an explicit absolute path.' }
    $full = [IO.Path]::GetFullPath($Path)
    for ($redirects = 0; $redirects -lt 64; $redirects++) {
        $current = [IO.Path]::GetPathRoot($full)
        $segments = $full.Substring($current.Length).Split([char[]]@([IO.Path]::DirectorySeparatorChar,[IO.Path]::AltDirectorySeparatorChar), [StringSplitOptions]::RemoveEmptyEntries)
        $redirected = $false
        for ($index = 0; $index -lt $segments.Count; $index++) {
            $current = [IO.Path]::Combine($current, $segments[$index])
            $attributes = [IO.File]::GetAttributes($current)
            if (($attributes -band [IO.FileAttributes]::ReparsePoint) -eq 0) { continue }
            $entry = if (($attributes -band [IO.FileAttributes]::Directory) -ne 0) { [IO.DirectoryInfo]::new($current) } else { [IO.FileInfo]::new($current) }
            $target = $entry.ResolveLinkTarget($true)
            if ($null -eq $target) { throw 'Trusted host redirect could not be resolved.' }
            $full = $target.FullName
            for ($remaining = $index + 1; $remaining -lt $segments.Count; $remaining++) { $full = [IO.Path]::Combine($full, $segments[$remaining]) }
            $full = [IO.Path]::GetFullPath($full)
            $redirected = $true
            break
        }
        if (-not $redirected) {
            [void](Assert-ReplayKitRealPath $full)
            if ($Kind -ceq 'Tool' -and -not [IO.File]::Exists($full)) { throw 'Trusted tool is not an existing executable file.' }
            if ($Kind -ceq 'TemporaryDirectory' -and -not [IO.Directory]::Exists($full)) { throw 'OS temporary root is not an existing directory.' }
            return $full
        }
    }
    throw 'Trusted host redirect limit exceeded.'
}

function Resolve-ReplayKitTrustedTool([string]$Executable) {
    return (Resolve-ReplayKitHostPath $Executable 'Tool')
}

function Get-ReplayKitInventory([string]$Root, [string[]]$Exclude = @()) {
    $boundary = Assert-ReplayKitRealPath $Root
    if (-not [IO.Directory]::Exists($boundary)) { throw 'Inventory root is not a directory.' }
    $paths = [Collections.Generic.List[string]]::new()
    $pending = [Collections.Generic.Stack[string]]::new(); $pending.Push($boundary)
    while ($pending.Count) {
        foreach ($entry in [IO.Directory]::EnumerateFileSystemEntries($pending.Pop())) {
            [void](Assert-ReplayKitRealPath $entry)
            $attributes = [IO.File]::GetAttributes($entry)
            if (($attributes -band [IO.FileAttributes]::Directory) -ne 0) { $pending.Push($entry) }
            else { $paths.Add([IO.Path]::GetRelativePath($boundary,$entry).Replace('\','/')) }
        }
    }
    $paths.Sort([StringComparer]::Ordinal)
    foreach ($relative in $paths) {
        if ($Exclude -ccontains $relative) { continue }
        $file = Get-ReplayKitFile $boundary $relative
        [pscustomobject]@{Path=$relative; Bytes=[IO.FileInfo]::new($file).Length; Sha256=(Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash}
    }
}

function Get-ReplayKitNoticeFiles([string]$Root) {
    foreach ($entry in @(Get-ReplayKitInventory $Root)) {
        if ([IO.Path]::GetFileName($entry.Path) -match '(?i)^(licen[cs]e|notice|copying|copyright)([._-].*)?$') { Get-ReplayKitFile $Root $entry.Path }
    }
}

function New-ReplayKitRuntimeDirectory([string[]]$ExcludedRoots) {
    $temporary = Resolve-ReplayKitHostPath ([IO.Path]::GetTempPath()) 'TemporaryDirectory'
    if (-not [IO.Directory]::Exists($temporary)) { throw 'Temporary root is unavailable.' }
    # Check the prospective child, including equality/ancestors, before creating it.
    $candidate = [IO.Path]::Combine($temporary, 'constellate-replay-kit-' + [Guid]::NewGuid().ToString('N'))
    foreach ($excluded in $ExcludedRoots) {
        $boundary = Assert-ReplayKitRealPath $excluded
        $comparison = if ([Runtime.InteropServices.RuntimeInformation]::IsOSPlatform([Runtime.InteropServices.OSPlatform]::Windows)) { [StringComparison]::OrdinalIgnoreCase } else { [StringComparison]::Ordinal }
        if ($candidate.Equals($boundary,$comparison) -or (Test-ReplayKitInside $candidate $boundary)) { throw 'Temporary replay state would be inside an excluded source/kit directory.' }
    }
    if ([IO.Directory]::Exists($candidate) -or [IO.File]::Exists($candidate)) { throw 'Runtime destination already exists.' }
    [void][IO.Directory]::CreateDirectory($candidate)
    return (Assert-ReplayKitRealPath $candidate)
}

function Invoke-ReplayKitProcess([string]$Executable, [string[]]$Arguments, [string]$WorkingDirectory, [TimeSpan]$Timeout, [switch]$ResolveTrustedTool) {
    if ($Timeout -le [TimeSpan]::Zero -or $Timeout.TotalMilliseconds -gt [int]::MaxValue) { throw 'Invalid process deadline.' }
    $start = [Diagnostics.ProcessStartInfo]::new()
    $start.FileName = if ($ResolveTrustedTool) { Resolve-ReplayKitTrustedTool $Executable }
        else { Get-ReplayKitFile ([IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($Executable))) ([IO.Path]::GetFileName($Executable)) }
    $start.WorkingDirectory = Assert-ReplayKitRealPath $WorkingDirectory
    if (-not [IO.Directory]::Exists($start.WorkingDirectory)) { throw 'Process working directory is missing.' }
    $start.UseShellExecute = $false; $start.CreateNoWindow = $true
    $start.RedirectStandardOutput = $true; $start.RedirectStandardError = $true
    foreach ($argument in $Arguments) { $start.ArgumentList.Add($argument) }
    $process = [Diagnostics.Process]::new(); $process.StartInfo = $start
    $started = $false; $primary = $null; $cleanup = [Collections.Generic.List[string]]::new()
    $stdoutTask = $null; $stderrTask = $null; $result = $null
    $timer = [Diagnostics.Stopwatch]::StartNew()
    try {
        if (-not $process.Start()) { throw 'Process did not start.' }
        $started = $true
        $stdoutTask = $process.StandardOutput.ReadToEndAsync(); $stderrTask = $process.StandardError.ReadToEndAsync()
        if (-not $process.WaitForExit([int][Math]::Max(1,$Timeout.TotalMilliseconds - $timer.Elapsed.TotalMilliseconds))) { throw [TimeoutException]::new('Original process exceeded its deadline.') }
        foreach ($readerTask in @($stdoutTask,$stderrTask)) {
            $remaining = [int][Math]::Max(1,$Timeout.TotalMilliseconds - $timer.Elapsed.TotalMilliseconds)
            if (-not $readerTask.Wait($remaining)) { throw [TimeoutException]::new('Original process output did not settle within its deadline.') }
        }
        $result = [pscustomobject]@{Exit=$process.ExitCode; Output=$stdoutTask.GetAwaiter().GetResult(); Error=$stderrTask.GetAwaiter().GetResult()}
    }
    catch { $primary = $_ }
    finally {
        # Each settlement is independent: one failure must never skip the next reader/child.
        if ($started) {
            try { if (-not $process.HasExited) { $process.Kill($true) } } catch { $cleanup.Add('original child termination failed') }
            try { if (-not $process.WaitForExit(10000)) { $cleanup.Add('original child exit unconfirmed') } } catch { $cleanup.Add('original child wait failed') }
            foreach ($pair in @(@($stdoutTask,$process.StandardOutput),@($stderrTask,$process.StandardError))) {
                $readerTask = $pair[0]; $reader = $pair[1]
                try {
                    if ($null -ne $readerTask -and -not $readerTask.IsCompleted) { $reader.Dispose() }
                    if ($null -ne $readerTask -and -not $readerTask.Wait(10000)) { $cleanup.Add('output reader join unconfirmed') }
                }
                catch { $cleanup.Add('output reader settlement failed') }
            }
        }
        try { $process.Dispose() } catch { $cleanup.Add('process disposal failed') }
        $timer.Stop()
    }
    if ($null -ne $primary) {
        if ($cleanup.Count) { $primary.Exception.Data['ReplayKitCleanup'] = $cleanup -join '; ' }
        throw $primary
    }
    if ($cleanup.Count) { throw ('Process cleanup unconfirmed: ' + ($cleanup -join '; ')) }
    return $result
}
