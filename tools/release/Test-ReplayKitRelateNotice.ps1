#Requires -Version 7.4
[CmdletBinding()]
param([Parameter(Mandatory)][string]$KitDirectory)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'ReplayKit.Common.ps1')
$kit = Assert-ReplayKitRealPath ([IO.Path]::GetFullPath($KitDirectory))
$manifest = Get-Content -LiteralPath (Get-ReplayKitFile $kit 'kit.manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json -AsHashtable
$inventory = Get-Content -LiteralPath (Get-ReplayKitFile $kit 'dependency-notices.json') -Raw -Encoding UTF8 | ConvertFrom-Json -AsHashtable
$pinned = Get-Content -LiteralPath (Get-ReplayKitFile $kit 'relate/releases.json') -Raw -Encoding UTF8 | ConvertFrom-Json -AsHashtable
$relate = @($inventory.BundledComponents | Where-Object Id -CEQ 'Relate')
$release = $pinned.platforms[$manifest.RuntimeIdentifier]
if (!$release -or $relate.Count -ne 1 -or $relate[0].Version -cne '1.0.1' -or $pinned.version -cne '1.0.1' -or
    $relate[0].BinaryPath -cne ('relate/' + $release.asset) -or
    $relate[0].BinarySha256 -cne $release.sha256.ToUpperInvariant() -or
    (Get-FileHash -LiteralPath (Get-ReplayKitFile $kit $relate[0].BinaryPath)).Hash -cne $relate[0].BinarySha256) {
    throw 'Relate binary identity differs from its versioned kit entry.'
}
$source = $relate[0].SourceDependencyEvidence
if ($source.SourceCommit -cne 'ef436ce10a54a43c8f84905bc45a8d053d99a0d8' -or
    $source.CargoLockSha256 -cne 'DD3C9A344D151CA2DFE2684D63C0B2C409418D02D614D790F2EED5C1A7C006EB' -or
    ($source.RuntimeIdentifiers -join ',') -cne 'win-x64,linux-x64,linux-arm64,osx-x64,osx-arm64' -or
    $source.CompleteBinaryInventory -ne $false -or $relate[0].NoticeReview -notlike 'Unresolved:*' -or
    $inventory.ReleaseReady -ne $false -or $manifest.ReleaseReady -ne $false) {
    throw 'Relate source evidence scope is missing or overstated.'
}
$expected = [ordered]@{
    'notices/Relate/1.0.1/LICENSE' = 'AC87D12E27D69F09130A7B4178E48E995AB131E4B476AA188E58FFAC7ED7FAB3'
    'notices/Relate/1.0.1/source-dependency-notices.zip' = '242EAC31EF180FDF2B77718B21738F58A48FE4BAEB09C802A50CD6FA26EFE8CE'
}
foreach ($path in $expected.Keys) {
    $file = Get-ReplayKitFile $kit $path
    $bytes = [IO.FileInfo]::new($file).Length
    $hash = $expected[$path]
    $bound = @($manifest.Files | Where-Object Path -CEQ $path)
    $listed = @($relate[0].PreservedNoticeFiles | Where-Object Path -CEQ $path)
    if ((Get-FileHash -LiteralPath $file).Hash -cne $hash -or
        $bound.Count -ne 1 -or $bound[0].Bytes -ne $bytes -or $bound[0].Sha256 -cne $hash -or
        $listed.Count -ne 1 -or $listed[0].Bytes -ne $bytes -or $listed[0].Sha256 -cne $hash) {
        throw "Relate notice bytes or inventory differ for $path."
    }
}
[ordered]@{Passed=4;Failed=0;RuntimeIdentifier=$manifest.RuntimeIdentifier;SourceRevision=$manifest.Source.Revision;NoticeFiles=$expected.Count;ReleaseReady=$false} | ConvertTo-Json
