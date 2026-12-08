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

function Get-VerifiedWindowsWalkthroughManifest([string]$Kit, [string]$Revision, [string]$ManifestHash) {
    $manifestPath = Get-ReplayKitFile $Kit 'kit.manifest.json'
    if ((Get-FileHash -LiteralPath $manifestPath).Hash -cne $ManifestHash) {
        throw 'The local Windows walkthrough kit differs from its verified copy.'
    }
    $manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
    if (!$manifest.Source.Revision.StartsWith($Revision, [StringComparison]::Ordinal)) {
        throw 'The local Windows walkthrough kit has a different source revision.'
    }
    $inventory = @(Get-ReplayKitInventory $Kit @('kit.manifest.json'))
    if ($inventory.Count -ne $manifest.Files.Count) { throw 'The Windows walkthrough kit is incomplete.' }
    for ($index = 0; $index -lt $inventory.Count; $index++) {
        $actual = $inventory[$index]
        $expected = $manifest.Files[$index]
        if ($actual.Path -cne $expected.Path -or $actual.Bytes -ne $expected.Bytes -or $actual.Sha256 -cne $expected.Sha256) {
            throw "The Windows walkthrough kit differs at $($actual.Path)."
        }
    }
    return $manifest
}

function Assert-ReplayKitReplayOnlyPayload([object[]]$AppInventory, [hashtable]$Dependencies, [string]$RuntimeIdentifier) {
    # Kits are built for Windows x64 and Linux x64; New-Bundle.ps1 checks the macOS downloads' publish the same way.
    if ($RuntimeIdentifier -cnotin @('win-x64','linux-x64','osx-arm64','osx-x64')) { throw 'Replay-only payloads are checked for Windows x64, Linux x64 and macOS.' }
    $sdkKey = 'GitHub.Copilot.SDK/1.0.31'
    $target = '.NETCoreApp,Version=v10.0/' + $RuntimeIdentifier
    if ($Dependencies.runtimeTarget.name -cne $target -or -not $Dependencies.targets[$target]) {
        throw 'Replay-only publish must use the requested active RID.'
    }
    $runtime = $Dependencies.targets[$target][$sdkKey].runtime
    $sdk = @($AppInventory | Where-Object Path -ceq 'GitHub.Copilot.SDK.dll')
    if ($Dependencies.libraries[$sdkKey].type -cne 'package' -or -not $runtime -or
        -not $runtime.ContainsKey('lib/net10.0/GitHub.Copilot.SDK.dll') -or $sdk.Count -ne 1 -or
        $sdk[0].Sha256 -cne 'AD9D1BF6628CC2B27CC041C9262CE6E7C209D319010979F4687A42C5AB4DEA07') {
        throw 'Replay-only publish must retain the pinned managed Copilot SDK for its active RID.'
    }
    $native = 'runtimes/' + $RuntimeIdentifier + '/native/'
    foreach ($entry in $AppInventory) {
        $path = $entry.Path
        if ($path.StartsWith($native, [StringComparison]::OrdinalIgnoreCase) -or
            $path -match '(?:^|/)copilot-cli/' -or
            [IO.Path]::GetFileName($path) -match '^(?:copilot(?:-runtime)?(?:\.exe)?|copilot_runtime\.dll|libcopilot_runtime\.(?:so|dylib)|copilotcomputeruse\.exe|runtime\.node|(?:rg|tgrep)(?:\.exe)?)$') {
            throw "Replay-only publish contains a downloaded Copilot CLI path: $path"
        }
    }
}

function Get-ReplayKitNoticeFiles([string]$Root) {
    foreach ($entry in @(Get-ReplayKitInventory $Root)) {
        $name = [IO.Path]::GetFileName($entry.Path)
        if ($name -match '^(licen[cs]e|notice|copying|copyright|third-party-notices)([._-].*)?$' -or
            $entry.Path -match '^ExternalDependencyLicenses/.+\.txt$') {
            Get-ReplayKitFile $Root $entry.Path
        }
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

function Invoke-ReplayKitProcess([string]$Executable, [string[]]$Arguments, [string]$WorkingDirectory, [TimeSpan]$Timeout, [switch]$ResolveTrustedTool, [switch]$CleanGitEnvironment) {
    if ($Timeout -le [TimeSpan]::Zero -or $Timeout.TotalMilliseconds -gt [int]::MaxValue) { throw 'Invalid process deadline.' }
    $start = [Diagnostics.ProcessStartInfo]::new()
    $start.FileName = if ($ResolveTrustedTool) { Resolve-ReplayKitTrustedTool $Executable }
        else { Get-ReplayKitFile ([IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($Executable))) ([IO.Path]::GetFileName($Executable)) }
    $start.WorkingDirectory = Assert-ReplayKitRealPath $WorkingDirectory
    if (-not [IO.Directory]::Exists($start.WorkingDirectory)) { throw 'Process working directory is missing.' }
    $start.UseShellExecute = $false; $start.CreateNoWindow = $true
    $start.RedirectStandardOutput = $true; $start.RedirectStandardError = $true
    if ($CleanGitEnvironment) {
        foreach ($name in @($start.Environment.Keys)) {
            if ($name.StartsWith('GIT_', [StringComparison]::OrdinalIgnoreCase)) { [void]$start.Environment.Remove($name) }
        }
        $start.Environment['GIT_CONFIG_NOSYSTEM'] = '1'
        $start.Environment['GIT_CONFIG_GLOBAL'] = if ($IsWindows) { 'NUL' } else { '/dev/null' }
    }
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

function Get-ReplayKitSearchExecutableBindings([string]$Kit, [string]$Rid, [System.Collections.IDictionary]$Component) {
    foreach ($pin in @($Component) + @($Component['AlternateExecutables'] ?? @())) {
        $relative = "app/runtimes/$Rid/native/" + $pin.Executable
        $file = Get-ReplayKitFile $Kit $relative
        $length = [IO.FileInfo]::new($file).Length
        $hash = (Get-FileHash -LiteralPath $file).Hash
        if ($length -ne $pin.ExecutableBytes -or $hash -cne $pin.ExecutableSha256) {
            throw "Published executable differs from the reviewed $Rid search notice pin for $($Component.Id): $relative."
        }
        [pscustomobject]@{ Path=$relative; Bytes=$length; Sha256=$hash }
    }
}

# Supplemental CLI terms are separate from the SDK package's license metadata.
function Copy-ReplayKitCliNotice([string]$Checkout,[string]$Stage,[hashtable]$Dependencies,[hashtable]$Assets,[string]$RuntimeIdentifier) {
    $checkoutRoot=Assert-ReplayKitRealPath $Checkout
    $stageRoot=Assert-ReplayKitRealPath $Stage
    $platforms=@{'win-x64'='win32-x64';'win-arm64'='win32-arm64';'linux-x64'='linux-x64';'linux-arm64'='linux-arm64';'osx-x64'='darwin-x64';'osx-arm64'='darwin-arm64'}
    if (-not $platforms.ContainsKey($RuntimeIdentifier)) { throw 'Unsupported CLI notice platform.' }
    $native='app/runtimes/'+$RuntimeIdentifier+'/native/'
    $runtimeLibrary=if($RuntimeIdentifier.StartsWith('win-')){'copilot_runtime.dll'}elseif($RuntimeIdentifier.StartsWith('osx-')){'libcopilot_runtime.dylib'}else{'libcopilot_runtime.so'}
    $sdkKeys=@($Dependencies.libraries.Keys|Where-Object { $_.Split('/',2)[0] -ieq 'GitHub.Copilot.SDK' })
    if ($sdkKeys.Count -eq 0) {
        foreach($name in @('copilot','copilot.exe','copilot-runtime','copilot-runtime.exe',$runtimeLibrary)) {
            if ([IO.File]::Exists((Join-Path $stageRoot ($native+$name)))) { throw 'Published CLI has no supported SDK identity.' }
        }
        return
    }
    $pinRoot='tools/release/notices/copilot-cli-1.0.109/'
    $pinPath=Get-ReplayKitFile $checkoutRoot ($pinRoot+'notice.json')
    if ([IO.FileInfo]::new($pinPath).Length -gt 65536) { throw 'Oversized CLI notice pin.' }
    $pin=Get-Content -LiteralPath $pinPath -Raw -Encoding UTF8|ConvertFrom-Json -AsHashtable
    if ($pin.SchemaVersion -ne 1 -or $pin.Id -cne 'GitHub.Copilot.CLI' -or $pin.Version -cne '1.0.109' -or $pin.SdkId -cne 'GitHub.Copilot.SDK' -or $pin.SdkVersion -cne '1.0.31' -or
        $pin.LicenseFile -cne 'LICENSE.md' -or $pin.LicenseSha256 -cnotmatch '^[0-9A-F]{64}$' -or $pin.LicenseBytes -le 0 -or $pin.LicenseBytes -gt 1048576) { throw 'Unsupported CLI notice pin.' }
    $sdkKey=$pin.SdkId+'/'+$pin.SdkVersion
    if ($sdkKeys.Count -ne 1 -or $sdkKeys[0] -cne $sdkKey -or $Dependencies.libraries[$sdkKey].type -cne 'package') { throw 'No reviewed notice for the published SDK identity.' }
    $targetName=[string]$Dependencies.runtimeTarget.name
    if (-not $Dependencies.targets -or -not $targetName.EndsWith('/'+$RuntimeIdentifier,[StringComparison]::Ordinal) -or
        -not $Dependencies.targets.ContainsKey($targetName) -or -not $Dependencies.targets[$targetName].ContainsKey($sdkKey)) { throw 'Published SDK is missing from the active RID runtime target.' }
    $sdkRuntime=$Dependencies.targets[$targetName][$sdkKey].runtime
    $sdkAssets=@($sdkRuntime.Keys|Where-Object {[IO.Path]::GetFileName($_) -ceq 'GitHub.Copilot.SDK.dll'})
    if ($sdkAssets.Count -ne 1) { throw 'Active SDK runtime assembly declaration is missing or ambiguous.' }
    $package=$null
    foreach($cache in $Assets.packageFolders.Keys) {
        $candidate=Join-Path $cache ($pin.SdkId.ToLowerInvariant()+'/'+$pin.SdkVersion)
        if ([IO.Directory]::Exists($candidate)) { $package=Assert-ReplayKitRealPath $candidate; break }
    }
    if (-not $package) { throw 'Restored SDK notice metadata is missing.' }
    $xmls=@{}
    foreach($relative in @('github.copilot.sdk.nuspec','build/GitHub.Copilot.SDK.props')) {
        $file=Get-ReplayKitFile $package $relative
        if ([IO.FileInfo]::new($file).Length -gt 1048576) { throw 'Oversized SDK notice metadata.' }
        $settings=[Xml.XmlReaderSettings]::new();$settings.DtdProcessing=[Xml.DtdProcessing]::Prohibit;$settings.XmlResolver=$null
        $reader=[Xml.XmlReader]::Create($file,$settings);$document=[Xml.XmlDocument]::new();$document.XmlResolver=$null
        try {$document.Load($reader)} finally {$reader.Dispose()}
        $xmls[$relative]=$document
    }
    $spec=$xmls['github.copilot.sdk.nuspec']
    $id=$spec.SelectSingleNode("/*[local-name()='package']/*[local-name()='metadata']/*[local-name()='id']")
    $version=$spec.SelectSingleNode("/*[local-name()='package']/*[local-name()='metadata']/*[local-name()='version']")
    if (-not $id -or -not $version -or $id.InnerText -cne $pin.SdkId -or $version.InnerText -cne $pin.SdkVersion) { throw 'Restored SDK identity differs.' }
    $sdkSource=Get-ReplayKitFile $package $sdkAssets[0]
    $sdkPublishedRelative='app/GitHub.Copilot.SDK.dll'
    $sdkPublished=Get-ReplayKitFile $stageRoot $sdkPublishedRelative
    $sdkHash=(Get-FileHash -LiteralPath $sdkSource).Hash;$sdkBytes=[IO.FileInfo]::new($sdkSource).Length
    if ([IO.FileInfo]::new($sdkPublished).Length -ne $sdkBytes -or (Get-FileHash -LiteralPath $sdkPublished).Hash -cne $sdkHash) { throw 'Published SDK assembly does not match its restored runtime asset.' }
    $sdkMatch=[pscustomobject]@{RuntimeTarget=$targetName;Path=$sdkPublishedRelative;CachedAsset=$sdkAssets[0];Bytes=$sdkBytes;Sha256=$sdkHash}
    $cliVersions=$xmls['build/GitHub.Copilot.SDK.props'].SelectNodes("/*[local-name()='Project']/*[local-name()='PropertyGroup']/*[local-name()='CopilotCliVersion']")
    if ($cliVersions.Count -ne 1 -or $cliVersions[0].InnerText -cne $pin.Version) { throw 'No reviewed notice for the configured CLI version.' }
    # This is the current Constellate publish pipeline, not a general MSBuild resolver.
    $bundleRelative='src/Constellate.Recorder.Ahp/obj/Release/net10.0/'+$RuntimeIdentifier+'/copilot-cli/'+$pin.Version+'/'+$platforms[$RuntimeIdentifier]
    $bundle=Assert-ReplayKitRealPath (Join-Path $checkoutRoot $bundleRelative)
    $metadataPath=Get-ReplayKitFile $bundle 'package.json'
    if ([IO.FileInfo]::new($metadataPath).Length -gt 65536) { throw 'Oversized CLI bundle metadata.' }
    $metadata=Get-Content -LiteralPath $metadataPath -Raw -Encoding UTF8|ConvertFrom-Json -AsHashtable
    if ($metadata.name -cne '@github/copilot' -or $metadata.version -cne $pin.Version -or $metadata.license -cne 'SEE LICENSE IN LICENSE.md') { throw 'Actual CLI bundle metadata differs from the reviewed notice.' }
    $marker=Get-ReplayKitFile $bundle '.copilot-runtime-complete'
    if ([IO.FileInfo]::new($marker).Length -gt 1024 -or [IO.File]::ReadAllText($marker).Trim() -cne $pin.Version) { throw 'Actual CLI bundle is incomplete or has another version.' }
    $license=Get-ReplayKitFile $checkoutRoot ($pinRoot+$pin.LicenseFile)
    $bundleLicense=Get-ReplayKitFile $bundle 'LICENSE.md'
    foreach($file in @($license,$bundleLicense)) {
        if ([IO.FileInfo]::new($file).Length -ne $pin.LicenseBytes -or (Get-FileHash -LiteralPath $file).Hash -cne $pin.LicenseSha256) { throw 'Exact reviewed CLI license bytes differ.' }
    }
    $suffix=if($RuntimeIdentifier.StartsWith('win-')){'.exe'}else{''}
    $matched=@()
    $core=@(
        @{Source='prebuilds/'+$platforms[$RuntimeIdentifier]+'/copilot-runtime'+$suffix;Published=@(('copilot'+$suffix),('copilot-runtime'+$suffix))},
        @{Source='prebuilds/'+$platforms[$RuntimeIdentifier]+'/runtime.node';Published=@('runtime.node',$runtimeLibrary)}
    )
    foreach($asset in $core) {
        $source=Get-ReplayKitFile $bundle $asset.Source
        $hash=(Get-FileHash -LiteralPath $source).Hash;$bytes=[IO.FileInfo]::new($source).Length
        foreach($name in $asset.Published) {
            $relative=$native+$name;$published=Get-ReplayKitFile $stageRoot $relative
            if ([IO.FileInfo]::new($published).Length -ne $bytes -or (Get-FileHash -LiteralPath $published).Hash -cne $hash) { throw 'Published CLI content does not match the actual versioned bundle; custom or unsupported association refused.' }
            $matched += [pscustomobject]@{Path=$relative;CachedAsset=$asset.Source;Bytes=$bytes;Sha256=$hash}
        }
    }
    $noticeRelative='notices/GitHub.Copilot.CLI/'+$pin.Version+'/LICENSE.md'
    $destination=Assert-ReplayKitRealPath (Join-Path $stageRoot $noticeRelative)
    if (-not (Test-ReplayKitInside $destination $stageRoot) -or [IO.File]::Exists($destination) -or [IO.Directory]::Exists($destination)) { throw 'Supplemental notice destination already exists or is unconfined.' }
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destination))
    [void](Assert-ReplayKitRealPath $destination)
    [IO.File]::Copy($license,$destination,$false)
    if ((Get-FileHash -LiteralPath $destination).Hash -cne $pin.LicenseSha256) { throw 'Copied CLI notice bytes differ; incomplete staging is retained.' }
    return [pscustomobject]@{
        Id=$pin.Id;Version=$pin.Version;IntroducedBy=$sdkKey
        LicenseDeclaration=$metadata.license;LicenseSource=$pin.SourceArchive.Replace('<platform>',$platforms[$RuntimeIdentifier])
        SourceMetadataSha256=(Get-FileHash -LiteralPath $metadataPath).Hash
        MatchedSdkAssembly=$sdkMatch
        MatchedPublishedCoreFiles=$matched
        PreservedNoticeFiles=@([pscustomobject]@{Path=$noticeRelative;Bytes=$pin.LicenseBytes;Sha256=$pin.LicenseSha256})
        NoticeReview='Unresolved: root license preserved; nested components, eligibility, service terms and redistribution conditions remain separately unverified.'
    }
}
