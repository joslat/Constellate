#Requires -Version 7.4
[CmdletBinding()]
param([Parameter(Mandatory)][string]$KitDirectory)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'ReplayKit.Common.ps1')
$kit=Assert-ReplayKitRealPath ([IO.Path]::GetFullPath($KitDirectory))
$manifest=Get-Content -LiteralPath (Get-ReplayKitFile $kit 'kit.manifest.json') -Raw -Encoding UTF8|ConvertFrom-Json -AsHashtable
$deps=Get-Content -LiteralPath (Get-ReplayKitFile $kit 'app/Constellate.App.deps.json') -Raw -Encoding UTF8|ConvertFrom-Json -AsHashtable
$rid=[string]$manifest.RuntimeIdentifier
$targetName=[string]$deps.runtimeTarget.name
if (!$rid -or !$targetName.EndsWith('/'+$rid,[StringComparison]::Ordinal)) {throw 'Manifest RID differs from the published application target.'}
if (-not $deps.libraries.ContainsKey('GitHub.Copilot.SDK/1.0.31')) {throw 'This regression requires the qualified SDK 1.0.31 payload.'}
$notice='notices/GitHub.Copilot.CLI/1.0.109/LICENSE.md'
$path=Get-ReplayKitFile $kit $notice
$expected='B9680937E10425BF19862908856C16ED274E6B81A1368BD62BE7A757EAB21628'
$hash=(Get-FileHash -LiteralPath $path).Hash
if ($hash -cne $expected -or [IO.FileInfo]::new($path).Length -ne 2955) {throw 'Exact CLI 1.0.109 root license bytes are not preserved.'}
$entries=@($manifest.Files|Where-Object {$_.Path -ceq $notice})
if ($entries.Count -ne 1 -or $entries[0].Sha256 -cne $hash -or $entries[0].Bytes -ne 2955) {throw 'Manifest must cover the exact root notice once.'}
$inventory=Get-Content -LiteralPath (Get-ReplayKitFile $kit 'dependency-notices.json') -Raw -Encoding UTF8|ConvertFrom-Json -AsHashtable
$cli=@($inventory.BundledComponents|Where-Object {$_.Id -ceq 'GitHub.Copilot.CLI'})
if($cli.Count -ne 1 -or $cli[0].Version -cne '1.0.109' -or @($cli[0].PreservedNoticeFiles).Count -ne 1 -or $cli[0].PreservedNoticeFiles[0].Path -cne $notice -or $cli[0].PreservedNoticeFiles[0].Sha256 -cne $hash) {throw 'CLI identity/notice must be recorded separately from SDK metadata.'}
$sdkMatch=$cli[0].MatchedSdkAssembly
$sdkAssets=$deps.targets[$targetName]['GitHub.Copilot.SDK/1.0.31'].runtime
$sdkPath=Get-ReplayKitFile $kit 'app/GitHub.Copilot.SDK.dll'
if (-not $sdkMatch -or $sdkMatch.RuntimeTarget -cne $targetName -or $sdkMatch.Path -cne 'app/GitHub.Copilot.SDK.dll' -or -not $sdkAssets.ContainsKey($sdkMatch.CachedAsset) -or
    $sdkMatch.Sha256 -cne (Get-FileHash -LiteralPath $sdkPath).Hash -or $sdkMatch.Bytes -ne [IO.FileInfo]::new($sdkPath).Length) {throw 'Published SDK evidence must match the actual RID asset and assembly.'}
# The inventory says ReleaseReady exactly when the notice review has nothing open; the kit manifest never does.
$openNotices=@($inventory.Unresolved|Where-Object {$null -ne $_})
if($inventory.ReleaseReady -isnot [bool] -or !$inventory.ContainsKey('Unresolved') -or $inventory.ReleaseReady -ne ($openNotices.Count -eq 0) -or
    $manifest.ReleaseReady -ne $false -or -not $cli[0].NoticeReview.StartsWith('Unresolved:')) {throw 'Root notice presence must not claim full clearance.'}

$searchComponentCount = 0
$searchNoticeCount = 0
if ($rid -cin @('win-x64','linux-x64','osx-arm64','osx-x64')) {
    $pinFile = Get-ReplayKitFile $PSScriptRoot ("notices/copilot-cli-1.0.109/$rid/search-notices.json")
    $profile = Get-Content -LiteralPath $pinFile -Raw -Encoding UTF8 | ConvertFrom-Json -AsHashtable
    if ($profile.SchemaVersion -ne 1 -or $profile.RuntimeIdentifier -cne $rid -or $profile.CliVersion -cne $cli[0].Version -or
        ($profile.Components.Id -join ',') -cne 'tgrep,ripgrep,PCRE2') { throw "Unsupported Copilot search notice profile for $rid." }
    foreach ($component in $profile.Components) {
        $published = @($inventory.BundledComponents | Where-Object Id -CEQ $component.Id)
        $primary, $alternates = @(Get-ReplayKitSearchExecutableBindings $kit $rid $component)
        if ($published.Count -ne 1 -or $published[0].Version -cne $component.Version -or
            $published[0].IntroducedBy -cne 'GitHub.Copilot.CLI/1.0.109' -or
            $published[0].Executable -cne $primary.Path -or $published[0].ExecutableSha256 -cne $primary.Sha256 -or
            $published[0].LicenseSource -cne $component.Upstream -or $published[0].IdentificationEvidence -cne $component.Evidence -or
            !$published[0].NoticeReview.StartsWith('Unresolved:')) { throw "Search component evidence differs for $($component.Id) on $rid." }
        $listedAlternates = @($published[0]['AlternateExecutables'] ?? @())
        if ($listedAlternates.Count -ne @($alternates ?? @()).Count) {
            throw "Incorrect $rid alternate executable count for $($component.Id)."
        }
        foreach ($binding in @($primary) + @($alternates ?? @())) {
            $bound = @($manifest.Files | Where-Object Path -CEQ $binding.Path)
            if ($bound.Count -ne 1 -or $bound[0].Bytes -ne $binding.Bytes -or $bound[0].Sha256 -cne $binding.Sha256) {
                throw "Search executable manifest binding differs for $($binding.Path) on $rid."
            }
        }
        foreach ($alternate in $alternates) {
            $recorded = @($listedAlternates | Where-Object Path -CEQ $alternate.Path)
            if ($recorded.Count -ne 1 -or $recorded[0].Bytes -ne $alternate.Bytes -or $recorded[0].Sha256 -cne $alternate.Sha256) {
                throw "Alternate executable evidence differs for $($alternate.Path) on $rid."
            }
        }
        if (@($published[0].PreservedNoticeFiles).Count -ne @($component.NoticeFiles).Count) {
            throw "Incorrect $rid search notice count for $($component.Id)."
        }
        foreach ($item in $component.NoticeFiles) {
            $relative = 'notices/' + $component.Id + '/' + $component.Version + '/' + $item.Path
            $file = Get-ReplayKitFile $kit $relative
            $bound = @($manifest.Files | Where-Object Path -CEQ $relative)
            $listed = @($published[0].PreservedNoticeFiles | Where-Object Path -CEQ $relative)
            if ([IO.FileInfo]::new($file).Length -ne $item.Bytes -or (Get-FileHash -LiteralPath $file).Hash -cne $item.Sha256 -or
                $bound.Count -ne 1 -or $bound[0].Bytes -ne $item.Bytes -or $bound[0].Sha256 -cne $item.Sha256 -or
                $listed.Count -ne 1 -or $listed[0].Bytes -ne $item.Bytes -or $listed[0].Sha256 -cne $item.Sha256) {
                throw "Search notice bytes or inventory differ for $relative on $rid."
            }
            $searchNoticeCount++
        }
        $searchComponentCount++
    }
    if ($searchComponentCount -ne 3 -or $searchNoticeCount -ne 9) { throw "Expected all nine notices for the three identified $rid search components." }
}
[ordered]@{
    Passed=6 + $searchComponentCount + $searchNoticeCount; Failed=0
    NativeRid=$manifest.RuntimeIdentifier; SourceRevision=$manifest.Source.Revision; Notice=$notice; Sha256=$hash
    SearchComponents=$searchComponentCount; SearchNotices=$searchNoticeCount; ReleaseReady=$false
} | ConvertTo-Json
