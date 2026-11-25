#Requires -Version 7.4
[CmdletBinding()]
param([Parameter(Mandatory)][string]$KitDirectory)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'ReplayKit.Common.ps1')
$kit=Assert-ReplayKitRealPath ([IO.Path]::GetFullPath($KitDirectory))
$manifest=Get-Content -LiteralPath (Get-ReplayKitFile $kit 'kit.manifest.json') -Raw -Encoding UTF8|ConvertFrom-Json -AsHashtable
$deps=Get-Content -LiteralPath (Get-ReplayKitFile $kit 'app/Constellate.App.deps.json') -Raw -Encoding UTF8|ConvertFrom-Json -AsHashtable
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
$targetName=[string]$deps.runtimeTarget.name
$sdkAssets=$deps.targets[$targetName]['GitHub.Copilot.SDK/1.0.31'].runtime
$sdkPath=Get-ReplayKitFile $kit 'app/GitHub.Copilot.SDK.dll'
if (-not $sdkMatch -or $sdkMatch.RuntimeTarget -cne $targetName -or $sdkMatch.Path -cne 'app/GitHub.Copilot.SDK.dll' -or -not $sdkAssets.ContainsKey($sdkMatch.CachedAsset) -or
    $sdkMatch.Sha256 -cne (Get-FileHash -LiteralPath $sdkPath).Hash -or $sdkMatch.Bytes -ne [IO.FileInfo]::new($sdkPath).Length) {throw 'Published SDK evidence must match the actual RID asset and assembly.'}
if($inventory.ReleaseReady -ne $false -or $manifest.ReleaseReady -ne $false -or -not $cli[0].NoticeReview.StartsWith('Unresolved:')) {throw 'Root notice presence must not claim full clearance.'}
[ordered]@{Passed=6;Failed=0;NativeRid=$manifest.RuntimeIdentifier;SourceRevision=$manifest.Source.Revision;Notice=$notice;Sha256=$hash;ReleaseReady=$false}|ConvertTo-Json
