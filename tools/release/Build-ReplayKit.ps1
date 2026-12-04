#Requires -Version 7.4
[CmdletBinding()]
param([string]$RuntimeIdentifier, [string]$OutputDirectory, [switch]$AllowDirtySource, [switch]$ReplayOnly)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'ReplayKit.Common.ps1')
[Environment]::CurrentDirectory = (Get-Location).ProviderPath
$checkout = Assert-ReplayKitRealPath ([IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..')))
$nativeRid = Get-ReplayKitNativeRid
if (-not $RuntimeIdentifier) { $RuntimeIdentifier = $nativeRid }
$releaseFile = Join-Path $checkout 'tools/relate/releases.json'
$releases = Get-Content -LiteralPath $releaseFile -Raw -Encoding UTF8 | ConvertFrom-Json -AsHashtable
if ($releases.version -cne '1.0.1') { throw 'This qualification builder requires the reviewed Relate1.0.1 pin.' }
if (-not $releases.platforms.ContainsKey($RuntimeIdentifier) -or $RuntimeIdentifier -cne $nativeRid) { throw 'Choose a pinned RID matching the native OS/architecture. Cross-publish/emulation is not qualified by this tool.' }
if ($ReplayOnly -and $RuntimeIdentifier -cnotin @('win-x64','linux-x64')) { throw 'Replay-only kits currently support Windows x64 and Linux x64.' }
$noticePins = [ordered]@{
    'Relate 1.0.1' = @{
        Source='tools/release/notices/relate-1.0.1/LICENSE'; Path='notices/Relate/1.0.1/LICENSE'
        Sha256='AC87D12E27D69F09130A7B4178E48E995AB131E4B476AA188E58FFAC7ED7FAB3'
    }
    'Relate 1.0.1 source dependency notices' = @{
        Source='tools/release/notices/relate-1.0.1/source-dependency-notices.zip'
        Path='notices/Relate/1.0.1/source-dependency-notices.zip'
        Sha256='242EAC31EF180FDF2B77718B21738F58A48FE4BAEB09C802A50CD6FA26EFE8CE'
    }
    'Inter 3.019' = @{
        Source='tools/release/notices/inter-3.019/LICENSE.txt'; Path='notices/Inter/3.019/LICENSE.txt'
        Sha256='4D7D9C95E7D7F2F0EBF76D5E0B344826B74E903A34028EE18AB54BB639E45906'
    }
    'Avalonia 12.1.6' = @{
        Source='tools/release/notices/avalonia-12.1.6/licence.md'; Path='notices/Avalonia/12.1.6/licence.md'
        Sha256='213814D306090074D234D760239FF0F67EB9B8D20EEFB4D5631BB39DBE0B769B'
    }
    'GitHub.Copilot.SDK 1.0.31' = @{
        Source='tools/release/notices/copilot-sdk-1.0.31/LICENSE'; Path='notices/GitHub.Copilot.SDK/1.0.31/LICENSE'
        Sha256='2510B446BC1F0CF9702453075D20CD88631E20E5642658EDB7325D9C1EB534F7'
    }
    'Neo4j.Driver 6.3.0 license' = @{
        Source='tools/release/notices/neo4j-driver-6.3.0/LICENSE'; Path='notices/Neo4j.Driver/6.3.0/LICENSE'
        Sha256='58D1E17FFE5109A7AE296CAAFCADFDBE6A7D176F0BC4AB01E12A689B0499D8BD'
    }
    'Neo4j.Driver 6.3.0 notice' = @{
        Source='tools/release/notices/neo4j-driver-6.3.0/NOTICE'; Path='notices/Neo4j.Driver/6.3.0/NOTICE'
        Sha256='38BBC8F93D66944837706D5A48EAAEACF563FBCD1F65B20E64FBCAA455332C83'
    }
    'MCP C# SDK 2.4.0 license' = @{
        Source='tools/release/notices/mcp-csharp-sdk-2.4.0/LICENSE'; Path='notices/ModelContextProtocol/2.4.0/LICENSE'
        Sha256='7C6A686D2B34B86AD8C726E0AC4D76903B525F251D73E617F8DB3879FA8F11FC'
    }
    'MCP C# SDK 2.4.0 third-party notices' = @{
        Source='tools/release/notices/mcp-csharp-sdk-2.4.0/THIRD-PARTY-NOTICES.txt'
        Path='notices/ModelContextProtocol/2.4.0/THIRD-PARTY-NOTICES.txt'
        Sha256='B9C35F6AB075077D5C2B644FDC58EB5696B8B70F539947F9E1E57331599FC5CE'
    }
    '.NET Extensions license' = @{
        Source='tools/release/notices/dotnet-extensions/LICENSE'; Path='notices/Microsoft.Extensions/LICENSE'
        Sha256='47F0AD8BA753EAE5DE6178291CD8F38BBB42D2368B177F8E11714AD17C701275'
    }
    '.NET Extensions third-party notices' = @{
        Source='tools/release/notices/dotnet-extensions/THIRD-PARTY-NOTICES.TXT'
        Path='notices/Microsoft.Extensions/THIRD-PARTY-NOTICES.TXT'
        Sha256='07F3E74329ED32AC9229A75AE994B98B30AADB1D9947EEE926EED3D3FC4CF0C6'
    }
    'FuzzySharp 2.0.2' = @{
        Source='tools/release/notices/fuzzysharp-2.0.2/LICENSE'; Path='notices/FuzzySharp/2.0.2/LICENSE'
        Sha256='83E4DD21429A91FB7CEA67A476032A9641425E5355DF2E0F589A738B6EC9FD2C'
    }
    'Google.Protobuf 3.30.2' = @{
        Source='tools/release/notices/google-protobuf-3.30.2/LICENSE'; Path='notices/Google.Protobuf/3.30.2/LICENSE'
        Sha256='6E5E117324AFD944DCF67F36CF329843BC1A92229A8CD9BB573D7A83130FEA7D'
    }
    'Humanizer 2.14.1' = @{
        Source='tools/release/notices/humanizer-2.14.1/LICENSE'; Path='notices/Humanizer.Core/2.14.1/LICENSE'
        Sha256='E24EC7F2EEA5C5F4B3E2C08308109BA99B49B4B56EA7FF0E0A178F2BDD4BBCE8'
    }
    'Humanizer 2.14.1 Bytes' = @{
        Source='tools/release/notices/humanizer-2.14.1/Bytes/LICENSE'; Path='notices/Humanizer.Core/2.14.1/Bytes/LICENSE'
        Sha256='448B44BF6E128EE1537ECDF57F556473BB53892C594BE393F92BD7A993EF764A'
    }
    'Humanizer 2.14.1 Inflections' = @{
        Source='tools/release/notices/humanizer-2.14.1/Inflections/LICENSE'; Path='notices/Humanizer.Core/2.14.1/Inflections/LICENSE'
        Sha256='5592FB5B203B5FFE9FC1F9B66CE5418198B89911B5A3952E32FD487874A40932'
    }
    'MicroCom 0.11.6' = @{
        Source='tools/release/notices/microcom-0.11.6/LICENSE'; Path='notices/MicroCom.Runtime/0.11.6/LICENSE'
        Sha256='6EE769C9AC4DAC9ABB16B98B1341E9528FF9F4AB685481410D3376D14148F3A9'
    }
    'Tmds.DBus 0.94.1' = @{
        Source='tools/release/notices/tmds-dbus-0.94.1/COPYING'; Path='notices/Tmds.DBus.Protocol/0.94.1/COPYING'
        Sha256='ACA3B49277ABCC7886CCB2F115603A9F5B15FC3F96019A10C00F2974098B210C'
    }
    'YamlDotNet 16.3.0' = @{
        Source='tools/release/notices/yamldotnet-16.3.0/LICENSE.txt'; Path='notices/YamlDotNet/16.3.0/LICENSE.txt'
        Sha256='DAEA8B7F1B2BAB48EA12AD50B0CE91634669D99D7DD0CB64AED8DFFEEEF69ED3'
    }
    'YamlDotNet 16.3.0 libyaml' = @{
        Source='tools/release/notices/yamldotnet-16.3.0/LICENSE-libyaml'; Path='notices/YamlDotNet/16.3.0/LICENSE-libyaml'
        Sha256='CB65F46DF0D9125BA60862117200EC6631FEF3A8169CD0B4513FFCAD4EF5CB9B'
    }
    'Microsoft Agent Framework 1.27.0' = @{
        Source='tools/release/notices/agent-framework-1.27.0/LICENSE'; Path='notices/Microsoft.Agents.AI/1.27.0/LICENSE'
        Sha256='C2CFCCB812FE482101A8F04597DFC5A9991A6B2748266C47AC91B6A5AAE15383'
    }
    'PDFsharp and MigraDoc 6.2.4' = @{
        Source='tools/release/notices/pdfsharp-6.2.4/LICENSE'; Path='notices/PDFsharp/6.2.4/LICENSE'
        Sha256='3C648A5072BD7F7386CA28687780489A708A57ED75F13927BC16DD3E34AF3BF7'
    }
    'PDFsharp 6.2.4 BigGustave' = @{
        Source='tools/release/notices/pdfsharp-6.2.4/BigGustave/LICENSE'; Path='notices/PDFsharp/6.2.4/BigGustave/LICENSE'
        Sha256='79D0FC44716007DDDC375601BCA8879AD45BC1165BF9342B7A16572B4F41ABE8'
    }
    'JetBrains Mono 2.304' = @{
        Source='src/Constellate.App/Assets/Fonts/OFL.txt'; Path='notices/JetBrains.Mono/2.304/OFL.txt'
        Sha256='60D55F23C6CE05A81099A762CB67CA2C9B6EA251C7912720998B4C89EBFD4FAA'
    }
}
foreach ($name in $noticePins.Keys) {
    $pin = $noticePins[$name]
    $pin.Source = Get-ReplayKitFile $checkout $pin.Source
    if ((Get-FileHash -LiteralPath $pin.Source).Hash -cne $pin.Sha256) { throw "The $name license did not match its pin." }
}
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $checkout ('.relate/replay-kits/' + [Guid]::NewGuid().ToString('N')) }
$target = Assert-ReplayKitRealPath ([IO.Path]::GetFullPath($OutputDirectory))
$ownedRoot = Join-Path $checkout '.relate'
if (-not (Test-ReplayKitInside $target $ownedRoot) -or [IO.File]::Exists($target) -or [IO.Directory]::Exists($target)) { throw 'Choose a new output directory inside the checkout ignored .relate directory.' }

$git = (Get-Command git -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
$dotnet = (Get-Command dotnet -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
function Git-Text([string[]]$Arguments) {
    $result = Invoke-ReplayKitProcess $git (@('-c', 'core.quotepath=false', '-C', $checkout) + $Arguments) $checkout ([TimeSpan]::FromMinutes(1)) -ResolveTrustedTool
    if ($result.Exit -ne 0) { throw 'Cannot inspect source identity.' }
    return $result.Output
}
function Ordinal-Paths([string[]]$Paths) {
    $unique = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($path in $Paths) { [void]$unique.Add($path) }
    [string[]]$ordered = @($unique)
    [Array]::Sort($ordered, [StringComparer]::Ordinal)
    return $ordered
}
function Source-Inputs {
    $roots = @('src','fixture','demo','tools/relate','tools/release','Directory.*','NuGet.Config','nuget.config','global.json','Constellate.slnx','LICENSE','docs/reuse.md')
    [string[]]$paths = @(Ordinal-Paths ((Git-Text (@('ls-files','-z','--cached','--others','--exclude-standard','--') + $roots)).Split([char]0, [StringSplitOptions]::RemoveEmptyEntries)))
    foreach ($relative in $paths) {
        $path = Get-ReplayKitFile $checkout $relative
        [pscustomobject]@{ Path=$relative; Bytes=[IO.FileInfo]::new($path).Length; Sha256=(Get-FileHash -LiteralPath $path).Hash }
    }
}
function Source-Identity {
    $head = (Git-Text @('rev-parse','HEAD')).Trim()
    if ($head -cnotmatch '^[0-9a-f]{40}$') { throw 'Invalid source revision.' }
    $status = Git-Text @('status','--porcelain=v1','-z','--untracked-files=all')
    $paths = @(Ordinal-Paths (((Git-Text @('diff','--name-only','-z','HEAD')) + (Git-Text @('ls-files','-z','--others','--exclude-standard'))).Split([char]0, [StringSplitOptions]::RemoveEmptyEntries)))
    $facts = @($paths | ForEach-Object { $file=Get-ReplayKitFile $checkout $_; [pscustomobject]@{Path=$_; Sha256=(Get-FileHash -LiteralPath $file).Hash} })
    return [ordered]@{Revision=$head; StatusSha256=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($status))); DirtyPaths=$facts}
}
function Copy-PinnedNotice([string]$Stage, [hashtable]$Pin) {
    $file = Assert-ReplayKitRealPath (Join-Path $Stage $Pin.Path)
    if (-not (Test-ReplayKitInside $file $Stage)) { throw 'The notice destination is outside kit staging.' }
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($file))
    [void](Assert-ReplayKitRealPath $file)
    [IO.File]::Copy($Pin.Source, $file, $false)
    if ((Get-FileHash -LiteralPath $file).Hash -cne $Pin.Sha256) { throw "The copied license at $($Pin.Path) differs from its pin." }
    return [pscustomobject]@{Path=$Pin.Path; Bytes=[IO.FileInfo]::new($file).Length; Sha256=$Pin.Sha256}
}
function Copy-QuestPdfWindowsRuntimeNotices([string]$Stage, [string[]]$NativeAssets) {
    $root = 'tools/release/notices/questpdf-2026.2.4/win-x64'
    $profilePath = Get-ReplayKitFile $checkout "$root/runtime-notices.json"
    if ((Get-FileHash -LiteralPath $profilePath).Hash -cne 'CA5E46C9D0D097ACC6B08AFBEDBB41D4E58363B99E8D646AAFA515ACDF1D40C4') {
        throw 'The QuestPDF Windows runtime notice profile differs from the reviewed pin.'
    }
    $profile = Get-Content -LiteralPath $profilePath -Raw -Encoding UTF8 | ConvertFrom-Json -AsHashtable
    $expected = @($profile.NativeAssets.Keys)
    if ($NativeAssets.Count -ne $expected.Count -or (Compare-Object $expected $NativeAssets -CaseSensitive)) {
        throw 'The QuestPDF Windows runtime asset list differs from the reviewed profile.'
    }
    foreach ($asset in $expected) {
        $published = Get-ReplayKitFile $Stage ('app/' + [IO.Path]::GetFileName($asset))
        if ((Get-FileHash -LiteralPath $published).Hash -cne $profile.NativeAssets[$asset]) {
            throw "The QuestPDF Windows runtime asset $asset differs from its reviewed pin."
        }
    }
    foreach ($component in $profile.Components) {
        $prefix = "$($component.Id)/$($component.Version)"
        $notices = @(foreach ($notice in $component.NoticeFiles.GetEnumerator()) {
            $source = Get-ReplayKitFile $checkout "$root/$prefix/$($notice.Key)"
            Copy-PinnedNotice $Stage @{
                Source=$source; Path="notices/QuestPDF/2026.2.4/win-x64/$prefix/$($notice.Key)"; Sha256=$notice.Value
            }
        })
        [pscustomobject]@{
            Id=$component.Id; Version=$component.Version; IntroducedBy=$profile.Package; RuntimeIdentifier=$profile.RuntimeIdentifier
            LicenseDeclaration=$component.LicenseDeclaration; Archive=$component.Archive; ArchiveSha256=$component.ArchiveSha256
            ArchiveSigner=$profile.ArchiveSigner; RuntimeFiles=$component.RuntimeFiles; PreservedNoticeFiles=$notices
            NoticeReview='Publisher archive notices preserved for the matched Windows DLLs. Redistribution review remains pending.'
        }
    }
}
function Copy-CopilotSdkNotice([string]$Stage, [string]$Package, [Xml.XmlElement]$Metadata, [hashtable]$Pin) {
    if ($null -eq $Metadata) { throw 'The restored Copilot SDK package metadata is unavailable.' }
    $id = $Metadata.SelectSingleNode("*[local-name()='id']")
    $version = $Metadata.SelectSingleNode("*[local-name()='version']")
    $license = $Metadata.SelectSingleNode("*[local-name()='license']")
    $project = $Metadata.SelectSingleNode("*[local-name()='projectUrl']")
    $repository = $Metadata.SelectSingleNode("*[local-name()='repository']")
    $packageCommit = '6bbff9d354a12fec60642daefce48628722b4ae6'
    if ($id.InnerText -cne 'GitHub.Copilot.SDK' -or $version.InnerText -cne '1.0.31' -or
        $null -eq $license -or $license.GetAttribute('type') -cne 'expression' -or $license.InnerText -cne 'MIT' -or
        $project.InnerText -cne 'https://github.com/github/copilot-sdk' -or $null -eq $repository -or
        $repository.GetAttribute('url') -cne 'https://github.com/github/copilot-agent-runtime' -or
        $repository.GetAttribute('commit') -cne $packageCommit) {
        throw 'The restored Copilot SDK package differs from the reviewed notice binding.'
    }
    $assembly = 'app/GitHub.Copilot.SDK.dll'
    $shippedHash = (Get-FileHash -LiteralPath (Get-ReplayKitFile $Stage $assembly)).Hash
    $packageHash = (Get-FileHash -LiteralPath (Get-ReplayKitFile $Package 'lib/net10.0/GitHub.Copilot.SDK.dll')).Hash
    if ($shippedHash -cne $packageHash) { throw 'The published Copilot SDK assembly differs from the restored package.' }
    $licenseCommit = '15de061c7c871e34698a74e353e9afbf0250a1a3'
    [pscustomobject]@{
        Id=$id.InnerText; Version=$version.InnerText; LicenseDeclaration='MIT'
        LicenseSource="https://github.com/microsoft/copilot-sdk/blob/$licenseCommit/LICENSE"; LicenseSourceCommit=$licenseCommit
        PackageRepository=$repository.GetAttribute('url'); PackageRepositoryCommit=$packageCommit
        AssemblyPath=$assembly; AssemblySha256=$shippedHash
        PreservedNoticeFiles=@(Copy-PinnedNotice $Stage $Pin)
        NoticeReview='Publisher release license preserved. Equivalence of the NuGet build source and the public release source remains unverified.'
    }
}
function Get-SourceNoticePackageEvidence([string]$Stage, [string]$Package, [Xml.XmlElement]$Metadata,
    [string]$Id, [hashtable]$Group, [string[]]$RuntimeAssets) {
    if ($null -eq $Metadata) { throw "Restored package metadata for $Id is unavailable." }
    $packageId = $Metadata.SelectSingleNode("*[local-name()='id']")
    $version = $Metadata.SelectSingleNode("*[local-name()='version']")
    $license = $Metadata.SelectSingleNode("*[local-name()='license']")
    $project = $Metadata.SelectSingleNode("*[local-name()='projectUrl']")
    $repository = $Metadata.SelectSingleNode("*[local-name()='repository']")
    $metadataCommit = if ($Group.AssemblyProductVersion) { '' } else { $Group.SourceCommit }
    if ($packageId.InnerText -cne $Id -or $version.InnerText -cne $Group.Version -or
        $null -eq $license -or $license.GetAttribute('type') -cne 'expression' -or $license.InnerText -cne $Group.LicenseDeclaration -or
        ($Group.ProjectUrl -and $project.InnerText -cne $Group.ProjectUrl) -or $null -eq $repository -or
        $repository.GetAttribute('type') -cne 'git' -or $repository.GetAttribute('url') -cne $Group.PackageRepository -or
        $repository.GetAttribute('commit') -cne $metadataCommit) {
        throw "Restored package metadata for $Id differs from its reviewed notice binding."
    }
    if ($Group.ManagedAssetsByPackage) {
        $pinnedAssets = $Group.ManagedAssetsByPackage[$Id]
        if ($RuntimeAssets.Count -ne $pinnedAssets.Count -or
            (Compare-Object $pinnedAssets $RuntimeAssets -CaseSensitive)) {
            throw "The published $Id package differs from its reviewed managed runtime asset list."
        }
    } elseif ($RuntimeAssets.Count -ne 1) {
        throw "The published $Id package must identify a single managed runtime asset."
    }
    foreach ($runtimeAsset in $RuntimeAssets) {
        if ($runtimeAsset -cnotmatch '^lib/[A-Za-z0-9][A-Za-z0-9._+-]*/[A-Za-z0-9][A-Za-z0-9._+-]*\.dll$') {
            throw "The published $Id package includes an unsupported managed runtime asset."
        }
        $assembly = 'app/' + [IO.Path]::GetFileName($runtimeAsset)
        $publishedPath = Get-ReplayKitFile $Stage $assembly
        $publishedHash = (Get-FileHash -LiteralPath $publishedPath).Hash
        $restoredHash = (Get-FileHash -LiteralPath (Get-ReplayKitFile $Package $runtimeAsset)).Hash
        if ($publishedHash -cne $restoredHash) { throw "The published $Id assembly differs from the restored package." }
        $record = [ordered]@{Package="$Id/$($Group.Version)"; PackageAsset=$runtimeAsset; Path=$assembly; Sha256=$publishedHash}
        if ($Group.AssemblyProductVersion) {
            $productVersion = [Diagnostics.FileVersionInfo]::GetVersionInfo($publishedPath).ProductVersion
            if ($productVersion -cne $Group.AssemblyProductVersion) { throw "The published $Id assembly reports an unexpected product version." }
            $record.AssemblyProductVersion = $productVersion
        }
        [pscustomobject]$record
    }
}
function Copy-AgentMemoryNotice([string]$Stage, [string]$ArchivePath, [string]$ArchiveUrl, [string[]]$Packages, [object[]]$AppInventory) {
    $archiveSha256 = '0304BF8014AB99D59C35009F324484601D242C5539B3E1DCE2772C409C2666F6'
    $noticeSha256 = '982C42442FE872939952D33E90EE44DA72E8E5D09C5A7D1D7B57056AA971A329'
    $noticeMember = 'licenses/MIT/LICENSE'
    $runtimePrefix = 'tools/net10.0/any/'
    $assetOwners = [Collections.Generic.Dictionary[string,string]]::new([StringComparer]::Ordinal)
    foreach ($package in $Packages) { $assetOwners.Add(($package.Split('/')[0] + '.dll'), $package) }
    $assemblyPaths = @($assetOwners.Keys | Sort-Object -CaseSensitive)
    $publishedAssemblies = @($AppInventory | Where-Object Path -imatch '(?:^|/)AgentMemory\.[^/]+\.dll$' | ForEach-Object Path)
    if ($publishedAssemblies.Count -ne $assemblyPaths.Count -or
        (Compare-Object $assemblyPaths $publishedAssemblies -CaseSensitive)) {
        throw 'AgentMemory assembly inventory differs from the reviewed notice scope.'
    }
    $migrationPaths = @($AppInventory | Where-Object Path -ilike 'Schema/Migrations/*' | ForEach-Object Path)
    $files = [Collections.Generic.Dictionary[string,object]]::new([StringComparer]::Ordinal)
    foreach ($file in $AppInventory) { $files.Add($file.Path, $file) }

    $stream = [IO.File]::Open((Assert-ReplayKitRealPath $ArchivePath), [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::Read)
    try {
        if ([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)) -cne $archiveSha256) {
            throw 'AgentMemory notice package differs from the reviewed NuGet.org archive.'
        }
        $stream.Position = 0
        $archive = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Read, $true)
        try {
            $migrations = @($archive.Entries | Where-Object FullName -clike ($runtimePrefix + 'Schema/Migrations/*.cypher') | ForEach-Object { $_.FullName.Substring($runtimePrefix.Length) })
            if ($migrations.Count -ne 19 -or $migrationPaths.Count -ne $migrations.Count -or
                (Compare-Object $migrations $migrationPaths -CaseSensitive)) {
                throw 'AgentMemory migration inventory differs from the reviewed notice package.'
            }
            $payload = @(foreach ($path in @($assemblyPaths) + $migrations) {
                $file = $files[$path]
                $member = $archive.GetEntry($runtimePrefix + $path)
                if (!$file -or !$member -or $member.Length -ne $file.Bytes) { throw "AgentMemory payload is missing or has a different size: $path" }
                $entry = $member.Open()
                try { $sha256 = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($entry)) }
                finally { $entry.Dispose() }
                if ($sha256 -cne $file.Sha256) { throw "AgentMemory payload differs from the reviewed notice package: $path" }
                $owner = if ($assetOwners.ContainsKey($path)) { $assetOwners[$path] } else { 'AgentMemory.Neo4j/2.3.1' }
                [pscustomobject]@{Package=$owner; Path=('app/' + $path); ArchiveMember=$member.FullName; Sha256=$sha256}
            })

            $license = $archive.GetEntry($noticeMember)
            if (!$license -or $license.Length -ne 1081) { throw 'AgentMemory MIT notice is missing or has a different size.' }
            $buffer = [IO.MemoryStream]::new()
            $entry = $license.Open()
            try { $entry.CopyTo($buffer); $bytes = $buffer.ToArray() } finally { $entry.Dispose(); $buffer.Dispose() }
            if ([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)) -cne $noticeSha256) {
                throw 'AgentMemory MIT notice differs from its reviewed content.'
            }
            $relative = 'notices/AgentMemory/2.3.1/LICENSE'
            $destination = Assert-ReplayKitRealPath (Join-Path $Stage $relative)
            if (-not (Test-ReplayKitInside $destination $Stage)) { throw 'The AgentMemory notice destination is outside kit staging.' }
            [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destination))
            $output = [IO.File]::Open($destination, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write)
            try { $output.Write($bytes) } finally { $output.Dispose() }
        } finally { $archive.Dispose() }
    } finally { $stream.Dispose() }

    [pscustomobject]@{
        Id='AgentMemory'; Version='2.3.1'; LicenseDeclaration='MIT'
        LicenseSource=$ArchiveUrl; SourceCommit='e3af52ecb0d01647474aa562f823787427b895a0'
        NoticeSourcePackage='AgentMemory.McpHost/2.3.1'; NoticeSourceArchiveSha256=$archiveSha256; NoticeSourceMember=$noticeMember
        Packages=$Packages; PackageAssemblies=@($payload | Where-Object Path -clike '*.dll')
        PackageContent=@($payload | Where-Object Path -clike '*.cypher')
        PreservedNoticeFiles=@([pscustomobject]@{Path=$relative; Bytes=$bytes.Length; Sha256=$noticeSha256})
        NoticeReview='Publisher NuGet notice preserved for the three matching assemblies and Neo4j migration files. Whole-kit redistribution review remains pending.'
    }
}
function Copy-CopilotSearchNotices([string]$Stage, [string]$CliVersion, [string]$Rid) {
    $root = 'tools/release/notices/copilot-cli-1.0.109/'
    $pinFile = Get-ReplayKitFile $checkout ($root + $Rid + '/search-notices.json')
    $profile = Get-Content -LiteralPath $pinFile -Raw -Encoding UTF8 | ConvertFrom-Json -AsHashtable
    if ($profile.SchemaVersion -ne 1 -or $profile.RuntimeIdentifier -cne $Rid -or $profile.CliVersion -cne $CliVersion -or
        ($profile.Components.Id -join ',') -cne 'tgrep,ripgrep,PCRE2') { throw "Unsupported Copilot search notice profile for $Rid." }

    foreach ($component in $profile.Components) {
        $primary, $alternates = @(Get-ReplayKitSearchExecutableBindings $Stage $Rid $component)
        $noticePrefix = $component.Id + '/' + $component.Version + '/'
        $noticeRid = $component['NoticeSourceRid'] ?? $Rid
        $noticeVersion = $component['NoticeSourceVersion'] ?? $component.Version
        if ($noticeRid -cnotin @('win-x64','linux-x64') -or $noticeVersion -cnotmatch '^\d+(\.\d+)+$') {
            throw 'Unsupported search notice source.'
        }
        $preserved = @(foreach ($notice in $component.NoticeFiles) {
            $file = Get-ReplayKitFile $checkout "$root$noticeRid/$($component.Id)/$noticeVersion/$($notice.Path)"
            if ([IO.FileInfo]::new($file).Length -ne $notice.Bytes -or $notice.Bytes -le 0 -or $notice.Sha256 -cnotmatch '^[0-9A-F]{64}$') {
                throw "Unsupported $Rid search notice pin for $($component.Id)."
            }
            Copy-PinnedNotice $Stage @{Source=$file; Path=('notices/' + $noticePrefix + $notice.Path); Sha256=$notice.Sha256}
        })
        $record = [ordered]@{
            Id=$component.Id; Version=$component.Version; IntroducedBy="GitHub.Copilot.CLI/$CliVersion"
            LicenseSource=$component.Upstream; Executable=$primary.Path; ExecutableSha256=$primary.Sha256
            IdentificationEvidence=$component.Evidence; PreservedNoticeFiles=$preserved
            NoticeReview='Unresolved: upstream notices preserved for the identified components; complete embedded and downstream notices remain unverified.'
        }
        if ($alternates) { $record.AlternateExecutables = @($alternates) }
        [pscustomobject]$record
    }
}
$sourceIdentity = Source-Identity
$revision = $sourceIdentity.Revision
$dirtyFacts = @($sourceIdentity.DirtyPaths)
if ($dirtyFacts.Count -and -not $AllowDirtySource) { throw 'Source is dirty. Use explicit -AllowDirtySource only for a qualification kit with recorded input hashes.' }
$inputs = @(Source-Inputs)
$publicSourcePaths = @('demo/checkpoint-story.events.jsonl','demo/recordings/first-live-claude/README.md','demo/recordings/first-live-claude/events.json','demo/recordings/first-live-claude/manifest.json','demo/recordings/first-live-claude/source-evidence/importer-r1.cs.txt','demo/recordings/first-live-claude/source-evidence/importer-r2.cs.txt','demo/recordings/first-live-claude/source-evidence/summary-export.cs.txt')
[string[]]$sourceStory = @('demo/checkpoint-story.events.jsonl') + @(Get-ReplayKitInventory (Join-Path $checkout 'demo/recordings/first-live-claude') | ForEach-Object { 'demo/recordings/first-live-claude/' + $_.Path })
[Array]::Sort($sourceStory,[StringComparer]::Ordinal)
if (($sourceStory|ConvertTo-Json -Compress) -cne ($publicSourcePaths|ConvertTo-Json -Compress)) { throw 'Unexpected source Story files; only the seven reviewed public inputs may be packaged.' }
$sdk = Invoke-ReplayKitProcess $dotnet @('--version') $checkout ([TimeSpan]::FromMinutes(1)) -ResolveTrustedTool
if ($sdk.Exit -ne 0) { throw 'Cannot identify the SDK.' }

# Output refusal and source/RID validation happen before creating any build/staging directory.
$parent = [IO.Path]::GetDirectoryName($target)
[void][IO.Directory]::CreateDirectory($parent)
[void](Assert-ReplayKitRealPath $parent)
$nonce = [Guid]::NewGuid().ToString('N')
$stage = $target + '.partial-' + $nonce
if ([IO.File]::Exists($stage) -or [IO.Directory]::Exists($stage)) { throw 'Staging destination already exists.' }
[void][IO.Directory]::CreateDirectory($stage)
$logRoot = Join-Path $ownedRoot ('replay-kit-builds/' + $nonce)
[void][IO.Directory]::CreateDirectory($logRoot)
$incomplete = Join-Path $stage '.incomplete'
[IO.File]::WriteAllText($incomplete, 'Qualification build in progress; not a completed kit.')
$app = Join-Path $stage 'app'
$utf8 = [Text.UTF8Encoding]::new($false)
try {
    $publishArguments = @('publish','src/Constellate.App/Constellate.App.csproj','-c','Release','-r',$RuntimeIdentifier,'--self-contained','true','--nologo','-m:1','-nr:false','-p:UseSharedCompilation=false','-p:PublishSingleFile=false','-p:PublishTrimmed=false','-p:PublishAot=false','--output',$app)
    if ($ReplayOnly) { $publishArguments += @('-p:CopilotSkipCliDownload=true','-p:CopilotCliBinaryPath=') }
    $published = Invoke-ReplayKitProcess $dotnet $publishArguments $checkout ([TimeSpan]::FromMinutes(20)) -ResolveTrustedTool
    $publishFailure = $null
    if ($published.Exit -ne 0) {
        $publishFailure = [InvalidOperationException]::new("Publish failed with original exit $($published.Exit); incomplete staging is retained.")
        $publishFailure.Data['PublishExit'] = $published.Exit
    }
    try {
        [IO.File]::WriteAllText((Join-Path $logRoot 'publish.stdout.log'), $published.Output, $utf8)
        [IO.File]::WriteAllText((Join-Path $logRoot 'publish.stderr.log'), $published.Error, $utf8)
        [IO.File]::WriteAllText((Join-Path $logRoot 'publish.exit'), [string]$published.Exit, $utf8)
    }
    catch {
        if ($publishFailure) {
            $publishFailure.Data['PublishLogFailure'] = $_.Exception.GetType().FullName
            throw $publishFailure
        }
        throw
    }
    if ($publishFailure) { throw $publishFailure }
    $appHost = 'app/Constellate.App' + $(if ($RuntimeIdentifier.StartsWith('win-')) { '.exe' } else { '' })
    [void](Get-ReplayKitFile $stage $appHost)
    $appInventory = @(Get-ReplayKitInventory $app)

    $relateDirectory = Join-Path $stage 'relate'
    [void][IO.Directory]::CreateDirectory($relateDirectory)
    $previousBinary = [Environment]::GetEnvironmentVariable('CONSTELLATE_RELATE_BINARY')
    try {
        [void](Assert-ReplayKitRealPath (Join-Path $checkout ('tools/relate/bin/' + $releases.platforms[$RuntimeIdentifier].asset)))
        & (Join-Path $checkout 'tools/relate/Get-Relate.ps1') -Platform $RuntimeIdentifier *> (Join-Path $logRoot 'relate-acquisition.log')
        $selectedBinary = Assert-ReplayKitRealPath $env:CONSTELLATE_RELATE_BINARY
        $release = $releases.platforms[$RuntimeIdentifier]
        if (-not $selectedBinary -or (Get-FileHash -LiteralPath $selectedBinary).Hash -cne $release.sha256.ToUpperInvariant()) { throw 'Pinned Relate acquisition differs.' }
        Copy-Item -LiteralPath $selectedBinary -Destination (Join-Path $relateDirectory $release.asset)
    }
    finally { [Environment]::SetEnvironmentVariable('CONSTELLATE_RELATE_BINARY', $previousBinary) }
    Copy-Item -LiteralPath $releaseFile -Destination (Join-Path $relateDirectory 'releases.json')

    $publicInputs = @()
    foreach ($relative in $publicSourcePaths) {
        $packaged = if ($relative -ceq 'demo/checkpoint-story.events.jsonl') { 'app/Story/checkpoint-story.events.jsonl' } else { 'app/Story/' + $relative.Substring('demo/'.Length) }
        $source = Get-ReplayKitFile $checkout $relative
        $copy = Get-ReplayKitFile $stage $packaged
        $hash = (Get-FileHash -LiteralPath $source).Hash
        if ((Get-FileHash -LiteralPath $copy).Hash -cne $hash) { throw 'Published public replay input bytes differ.' }
        $publicInputs += [pscustomobject]@{ Source=$relative; Path=$packaged; Sha256=$hash }
    }
    $publishedStory = @(Get-ReplayKitInventory (Join-Path $app 'Story'))
    if ($publishedStory.Count -ne $publicInputs.Count) { throw 'Published Story contains unexpected or missing files.' }
    for ($index=0; $index -lt $publicInputs.Count; $index++) {
        if (('app/Story/' + $publishedStory[$index].Path) -cne $publicInputs[$index].Path -or $publishedStory[$index].Sha256 -cne $publicInputs[$index].Sha256) { throw 'Published Story scope/bytes differ from the seven reviewed public inputs.' }
    }

    $proofSource = Get-ReplayKitFile $checkout 'demo/checkpoint-proof.cypher'
    $proofPath = Join-Path $relateDirectory 'checkpoint-proof.cypher'
    [IO.File]::Copy($proofSource, $proofPath, $false)
    if ((Get-FileHash -LiteralPath $proofPath).Hash -cne (Get-FileHash -LiteralPath $proofSource).Hash) {
        throw 'The packaged checkpoint proof differs from its source.'
    }

    $notices = Join-Path $stage 'notices'
    [void][IO.Directory]::CreateDirectory($notices)
    Copy-Item -LiteralPath (Join-Path $checkout 'LICENSE') -Destination (Join-Path $notices 'Constellate.LICENSE')
    Copy-Item -LiteralPath (Join-Path $checkout 'docs/reuse.md') -Destination (Join-Path $notices 'REUSE.md')
    $relateNotice = [pscustomobject]@{
        Id='Relate'; Version=$releases.version; LicenseDeclaration='Apache-2.0'
        LicenseSource='https://github.com/relatedb/relate/blob/v1.0.1/LICENSE'
        BinaryPath='relate/'+$release.asset; BinarySha256=$release.sha256.ToUpperInvariant()
        PreservedNoticeFiles=@(
            Copy-PinnedNotice $stage $noticePins['Relate 1.0.1']
            Copy-PinnedNotice $stage $noticePins['Relate 1.0.1 source dependency notices']
        )
        SourceDependencyEvidence=[pscustomobject]@{
            SourceCommit='ef436ce10a54a43c8f84905bc45a8d053d99a0d8'
            CargoLockSha256='DD3C9A344D151CA2DFE2684D63C0B2C409418D02D614D790F2EED5C1A7C006EB'
            RuntimeIdentifiers=@('win-x64','linux-x64','linux-arm64','osx-x64','osx-arm64')
            CompleteBinaryInventory=$false
        }
        NoticeReview='Unresolved: tagged source dependency notices preserved. Per-binary link maps and redistribution review remain open.'
    }
    $dependencyFile = Get-ReplayKitFile $stage 'app/Constellate.App.deps.json'
    $deps = Get-Content -LiteralPath $dependencyFile -Raw -Encoding UTF8 | ConvertFrom-Json -AsHashtable
    $publishedTarget = $deps.targets[$deps.runtimeTarget.name]
    if ($ReplayOnly) { Assert-ReplayKitReplayOnlyPayload $appInventory $deps $RuntimeIdentifier }
    $interAssembly = 'app/Avalonia.Fonts.Inter.dll'
    $interAssemblyHash = 'A78D1D0E81539DAE7A8BC73ADB6935A84AB3C351EC654A7ECE63261B9C05AC5F'
    if (-not $deps.libraries.ContainsKey('Avalonia.Fonts.Inter/12.1.6') -or
        (Get-FileHash -LiteralPath (Get-ReplayKitFile $stage $interAssembly)).Hash -cne $interAssemblyHash) {
        throw 'The published Inter assembly does not match the reviewed font notice.'
    }
    $jetBrainsFont = 'src/Constellate.App/Assets/Fonts/JetBrainsMono-Regular.ttf'
    $jetBrainsHash = 'A0BF60EF0F83C5ED4D7A75D45838548B1F6873372DFAC88F71804491898D138F'
    if ((Get-FileHash -LiteralPath (Get-ReplayKitFile $checkout $jetBrainsFont)).Hash -cne $jetBrainsHash) {
        throw 'The source JetBrains Mono font does not match the reviewed font notice.'
    }
    $fontNotices = @(
        [pscustomobject]@{
            Id='Inter'; Version='3.019'; IntroducedBy='Avalonia.Fonts.Inter/12.1.6'; LicenseDeclaration='OFL-1.1'
            LicenseSource='https://github.com/rsms/inter/blob/v3.19/LICENSE.txt'
            EmbeddedIn=$interAssembly; AssemblySha256=$interAssemblyHash
            PreservedNoticeFiles=@(Copy-PinnedNotice $stage $noticePins['Inter 3.019'])
        }
        [pscustomobject]@{
            Id='JetBrains.Mono'; Version='2.304'; LicenseDeclaration='OFL-1.1'
            DeclaredResourceAssembly='app/Constellate.App.dll'; SourceAsset=$jetBrainsFont; SourceAssetSha256=$jetBrainsHash
            PreservedNoticeFiles=@(Copy-PinnedNotice $stage $noticePins['JetBrains Mono 2.304'])
        }
    )
    $assetsPath = Join-Path $checkout 'src/Constellate.App/obj/project.assets.json'
    $assets = Get-Content -LiteralPath $assetsPath -Raw -Encoding UTF8 | ConvertFrom-Json -AsHashtable
    $agentMemoryPackages = @('AgentMemory.Abstractions/2.3.1','AgentMemory.Core/2.3.1','AgentMemory.Neo4j/2.3.1')
    $agentMemoryPublished = @($deps.libraries.Keys | Where-Object { $_ -ilike 'AgentMemory.*' })
    if ($agentMemoryPublished.Count -ne $agentMemoryPackages.Count -or
        (Compare-Object $agentMemoryPackages $agentMemoryPublished -CaseSensitive)) {
        throw 'The published AgentMemory dependencies differ from the reviewed notice scope.'
    }
    $agentMemoryArchiveName = 'agentmemory.mcphost.2.3.1.nupkg'
    $agentMemoryUrl = 'https://api.nuget.org/v3-flatcontainer/agentmemory.mcphost/2.3.1/' + $agentMemoryArchiveName
    $agentMemoryArchive = foreach ($cache in $assets.packageFolders.Keys) {
        $candidate = Join-Path $cache ('agentmemory.mcphost/2.3.1/' + $agentMemoryArchiveName)
        if ([IO.File]::Exists($candidate)) { $candidate; break }
    }
    if (!$agentMemoryArchive) {
        $agentMemoryArchive = Join-Path $logRoot $agentMemoryArchiveName
        try {
            Invoke-WebRequest -Uri $agentMemoryUrl -OutFile $agentMemoryArchive -MaximumRedirection 0 -ConnectionTimeoutSeconds 20 -OperationTimeoutSeconds 60
        } catch {
            throw [InvalidOperationException]::new('Cannot obtain the AgentMemory notice package from NuGet.org. For offline packaging, pre-restore AgentMemory.McpHost 2.3.1 in an App NuGet package folder. See tools/release/README.md.', $_.Exception)
        }
    }
    $agentMemoryNotice = Copy-AgentMemoryNotice $stage $agentMemoryArchive $agentMemoryUrl $agentMemoryPackages $appInventory
    $avaloniaVersion = '12.1.6'
    $avaloniaRepository = 'https://github.com/AvaloniaUI/Avalonia'
    $avaloniaCommit = 'cf8e564674700348947e93ab19105f27afe859a9'
    $avaloniaPackages = [Collections.Generic.List[string]]::new()
    $avaloniaNotice = $noticePins["Avalonia $avaloniaVersion"]
    $extensionsRepository = 'https://github.com/dotnet/extensions'
    $extensionsNotices = @($noticePins['.NET Extensions license'], $noticePins['.NET Extensions third-party notices'])
    $packageNoticeGroups = @(
        @{
            Id='Neo4j.Driver'; Version='6.3.0'; LicenseDeclaration='Apache-2.0'; Packages=@('Neo4j.Driver/6.3.0')
            SourceRepository='https://github.com/neo4j/neo4j-dotnet-driver'
            SourceCommit='f8a4020c589489a92c969856d6a624619080d276'
            ProjectUrl='https://github.com/neo4j/neo4j-dotnet-driver'; PackageRepository=''
            Files=@($noticePins['Neo4j.Driver 6.3.0 license'], $noticePins['Neo4j.Driver 6.3.0 notice'])
            Assemblies=[Collections.Generic.List[object]]::new()
        }, @{
            Id='ModelContextProtocol'; Version='2.4.0'; LicenseDeclaration='Apache-2.0'
            Packages=@('ModelContextProtocol/2.4.0','ModelContextProtocol.Core/2.4.0','ModelContextProtocol.AspNetCore/2.4.0')
            SourceRepository='https://github.com/modelcontextprotocol/csharp-sdk'
            SourceCommit='4cbf42ef107763f0bc75c358af8cb2dfe47a769a'
            ProjectUrl='https://csharp.sdk.modelcontextprotocol.io/'; PackageRepository='https://github.com/modelcontextprotocol/csharp-sdk'
            Files=@($noticePins['MCP C# SDK 2.4.0 license'], $noticePins['MCP C# SDK 2.4.0 third-party notices'])
            Assemblies=[Collections.Generic.List[object]]::new()
        }, @{
            Id='Microsoft.Extensions'; Version='10.10.0'; LicenseDeclaration='MIT'
            Packages=@('Microsoft.Extensions.AI/10.10.0','Microsoft.Extensions.AI.Evaluation/10.10.0',
                'Microsoft.Extensions.AI.Evaluation.Quality/10.10.0','Microsoft.Extensions.Compliance.Abstractions/10.10.0',
                'Microsoft.Extensions.VectorData.Abstractions/10.10.0')
            SourceRepository=$extensionsRepository; PackageRepository=$extensionsRepository
            SourceCommit='02107c65bab30aad9e35b5133ed643eaa77bccd8'
            Files=$extensionsNotices; Assemblies=[Collections.Generic.List[object]]::new()
        }, @{
            Id='Microsoft.Extensions'; Version='10.11.0'; LicenseDeclaration='MIT'
            Packages=@('Microsoft.Extensions.AI.Abstractions/10.11.0')
            SourceRepository=$extensionsRepository; PackageRepository=$extensionsRepository
            SourceCommit='25f07afa51034e37b334210642d7dc5f191c142d'
            Files=$extensionsNotices; Assemblies=[Collections.Generic.List[object]]::new()
        }, @{
            Id='FuzzySharp'; Version='2.0.2'; LicenseDeclaration='MIT'; Packages=@('FuzzySharp/2.0.2')
            SourceRepository='https://github.com/JakeBayer/FuzzySharp'; PackageRepository='https://github.com/JakeBayer/FuzzySharp'
            SourceCommit='53b71acd66e53a4ff9f4229348de48295f99c0a5'
            Files=@($noticePins['FuzzySharp 2.0.2']); Assemblies=[Collections.Generic.List[object]]::new()
        }, @{
            Id='Google.Protobuf'; Version='3.30.2'; LicenseDeclaration='BSD-3-Clause'; Packages=@('Google.Protobuf/3.30.2')
            SourceRepository='https://github.com/protocolbuffers/protobuf'; PackageRepository='https://github.com/protocolbuffers/protobuf.git'
            SourceCommit='43e1626812c1b543e56a7bec59dc09eb18248bd2'
            Files=@($noticePins['Google.Protobuf 3.30.2']); Assemblies=[Collections.Generic.List[object]]::new()
        }, @{
            Id='Humanizer.Core'; Version='2.14.1'; LicenseDeclaration='MIT'; Packages=@('Humanizer.Core/2.14.1')
            SourceRepository='https://github.com/Humanizr/Humanizer'; PackageRepository='https://github.com/Humanizr/Humanizer'
            SourceCommit='3ebc38de585fc641a04b0e78ed69468453b0f8a1'
            Files=@($noticePins['Humanizer 2.14.1'], $noticePins['Humanizer 2.14.1 Bytes'], $noticePins['Humanizer 2.14.1 Inflections'])
            Assemblies=[Collections.Generic.List[object]]::new()
        }, @{
            Id='MicroCom.Runtime'; Version='0.11.6'; LicenseDeclaration='MIT'; Packages=@('MicroCom.Runtime/0.11.6')
            SourceRepository='https://github.com/kekekeks/MicroCom'; PackageRepository='https://github.com/kekekeks/MicroCom'
            SourceCommit='76785efcafd91b5902fd19dd11145f6dd655b7b4'
            Files=@($noticePins['MicroCom 0.11.6']); Assemblies=[Collections.Generic.List[object]]::new()
        }, @{
            Id='Tmds.DBus.Protocol'; Version='0.94.1'; LicenseDeclaration='MIT'; Packages=@('Tmds.DBus.Protocol/0.94.1')
            SourceRepository='https://github.com/tmds/Tmds.DBus'; PackageRepository='https://github.com/tmds/Tmds.DBus.git'
            SourceCommit='b4a7fed0b878f74cb54f7cca84d2889af4e596ba'
            Files=@($noticePins['Tmds.DBus 0.94.1']); Assemblies=[Collections.Generic.List[object]]::new()
        }, @{
            Id='YamlDotNet'; Version='16.3.0'; LicenseDeclaration='MIT'; Packages=@('YamlDotNet/16.3.0')
            SourceRepository='https://github.com/aaubry/YamlDotNet'; PackageRepository='https://github.com/aaubry/YamlDotNet'
            SourceCommit='ae480660f4fb26f3eb0b41c1d1fcf21c0e9d9e73'
            Files=@($noticePins['YamlDotNet 16.3.0'], $noticePins['YamlDotNet 16.3.0 libyaml'])
            Assemblies=[Collections.Generic.List[object]]::new()
        }, @{
            Id='Microsoft.Agents.AI'; Version='1.27.0'; LicenseDeclaration='MIT'
            Packages=@('Microsoft.Agents.AI/1.27.0','Microsoft.Agents.AI.Abstractions/1.27.0','Microsoft.Agents.AI.Workflows/1.27.0')
            SourceRepository='https://github.com/microsoft/agent-framework'; PackageRepository='https://github.com/microsoft/agent-framework'
            SourceCommit='4d1674b78951d6fd127ada532660514637f906e9'
            AssemblyProductVersion='1.27.0+4d1674b78951d6fd127ada532660514637f906e9'
            Files=@($noticePins['Microsoft Agent Framework 1.27.0']); Assemblies=[Collections.Generic.List[object]]::new()
        }, @{
            Id='PDFsharp'; Version='6.2.4'; LicenseDeclaration='MIT'; Packages=@('PDFsharp/6.2.4','PDFsharp-MigraDoc/6.2.4')
            SourceRepository='https://github.com/empira/PDFsharp'; PackageRepository='https://github.com/empira/PDFsharp'
            SourceCommit='9c3863a71b12067ff36e68a92c1a1f260114e2d1'
            AssemblyProductVersion='6.2.4+362d80539100d2d5bba04d58dd13ae14e12cd780'
            ManagedAssetsByPackage=@{
                'PDFsharp'=@('lib/net10.0/PdfSharp.BarCodes.dll','lib/net10.0/PdfSharp.Charting.dll','lib/net10.0/PdfSharp.Cryptography.dll',
                    'lib/net10.0/PdfSharp.Quality.dll','lib/net10.0/PdfSharp.Shared.dll','lib/net10.0/PdfSharp.Snippets.dll',
                    'lib/net10.0/PdfSharp.System.dll','lib/net10.0/PdfSharp.WPFonts.dll','lib/net10.0/PdfSharp.dll')
                'PDFsharp-MigraDoc'=@('lib/net10.0/MigraDoc.DocumentObjectModel.dll','lib/net10.0/MigraDoc.Rendering.dll','lib/net10.0/MigraDoc.RtfRendering.dll')
            }
            Files=@($noticePins['PDFsharp and MigraDoc 6.2.4'], $noticePins['PDFsharp 6.2.4 BigGustave'])
            Assemblies=[Collections.Generic.List[object]]::new()
            NoticeReview='Publisher release notices preserved. Equivalence of the reported build commit and the public release source remains unverified.'
        }
    )
    $sdkNotices = @()
    $dependencyInventory = @()
    foreach ($key in @($deps.libraries.Keys | Sort-Object)) {
        $library = $deps.libraries[$key]
        if ($library.type -notin @('package','runtimepack')) { continue }
        $parts = $key.Split('/',2)
        $id = $parts[0]; $version = $parts[1]
        $cacheId = $id -creplace '^runtimepack\.', ''
        if ($cacheId -cnotmatch '^[A-Za-z0-9][A-Za-z0-9._+-]*$' -or $version -cnotmatch '^[A-Za-z0-9][A-Za-z0-9._+-]*$') { throw 'Unsupported dependency identity.' }
        $package = $null
        foreach ($cache in $assets.packageFolders.Keys) {
            $candidate = Join-Path $cache ($cacheId.ToLowerInvariant() + '/' + $version.ToLowerInvariant())
            if ([IO.Directory]::Exists($candidate)) { $package = Assert-ReplayKitRealPath $candidate; break }
        }
        $licenseType = $null; $licenseValue = $null; $copied = @()
        $metadata = $null
        if ($package) {
            $nuspec = @(Get-ChildItem -LiteralPath $package -Filter '*.nuspec' -File)
            if ($nuspec.Count -eq 1) {
                $settings = [Xml.XmlReaderSettings]::new(); $settings.DtdProcessing=[Xml.DtdProcessing]::Prohibit; $settings.XmlResolver=$null
                $reader = [Xml.XmlReader]::Create($nuspec[0].FullName,$settings)
                $xml = [Xml.XmlDocument]::new(); $xml.XmlResolver=$null
                try { $xml.Load($reader) } finally { $reader.Dispose() }
                $metadata = $xml.SelectSingleNode("/*[local-name()='package']/*[local-name()='metadata']")
                $license = $xml.SelectSingleNode("/*[local-name()='package']/*[local-name()='metadata']/*[local-name()='license']")
                if ($license) { $licenseType=$license.GetAttribute('type'); $licenseValue=$license.InnerText }
                $candidates = @(Get-ReplayKitNoticeFiles $package)
                if ($licenseType -ceq 'file') {
                    $licensePath = Get-ReplayKitFile $package $licenseValue.Replace('\','/')
                    $candidates += $licensePath
                }
                foreach ($file in @($candidates | Sort-Object -Unique)) {
                    if ([IO.FileInfo]::new($file).Length -gt 1048576) { throw 'Unexpectedly large notice file.' }
                    $relativeNotice = [IO.Path]::GetRelativePath($package,$file).Replace('\','/')
                    [void](Get-ReplayKitFile $package $relativeNotice)
                    $destination = Join-Path $notices ($cacheId + '/' + $version + '/' + $relativeNotice)
                    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destination))
                    Copy-Item -LiteralPath $file -Destination $destination
                    $copied += [IO.Path]::GetRelativePath($stage,$destination).Replace('\','/')
                }
            }
        }
        if ($version -ceq $avaloniaVersion -and $id -cmatch '^Avalonia(?:\.|$)') {
            if ($null -eq $metadata -or $licenseType -cne 'expression' -or $licenseValue -cne 'MIT') {
                throw "The license declaration for $key differs from the reviewed Avalonia notice."
            }
            $packageId = $metadata.SelectSingleNode("*[local-name()='id']")
            $packageVersion = $metadata.SelectSingleNode("*[local-name()='version']")
            $repository = $metadata.SelectSingleNode("*[local-name()='repository']")
            if ($packageId.InnerText -cne $id -or $packageVersion.InnerText -cne $version -or $null -eq $repository -or
                $repository.GetAttribute('url').TrimEnd('/') -cne $avaloniaRepository -or
                $repository.GetAttribute('commit') -cne $avaloniaCommit) {
                throw "The source or license declaration for $key differs from the reviewed Avalonia notice."
            }
            $copied += $avaloniaNotice.Path
            $avaloniaPackages.Add($key)
        }
        if ($key -ceq 'GitHub.Copilot.SDK/1.0.31') {
            $sdkNotice = Copy-CopilotSdkNotice $stage $package $metadata $noticePins['GitHub.Copilot.SDK 1.0.31']
            $sdkNotices += $sdkNotice
            $copied += $sdkNotice.PreservedNoticeFiles.Path
        }
        if ($key -cin $agentMemoryNotice.Packages) {
            $expectedRuntime = 'lib/net10.0/' + $id + '.dll'
            $runtimeAssets = @($publishedTarget[$key].runtime.Keys)
            if ($library.type -cne 'package' -or $licenseType -cne 'expression' -or $licenseValue -cne 'MIT' -or
                $runtimeAssets.Count -ne 1 -or $runtimeAssets[0] -cne $expectedRuntime) {
                throw "The published $key asset or license differs from the reviewed AgentMemory notice."
            }
            $copied += $agentMemoryNotice.PreservedNoticeFiles.Path
        }
        $packageGroup = $packageNoticeGroups | Where-Object { $key -cin $_.Packages }
        if ($packageGroup) {
            $runtimeAssets = @($publishedTarget[$key].runtime.Keys)
            $packageGroup.Assemblies.AddRange(@(Get-SourceNoticePackageEvidence $stage $package $metadata $id $packageGroup $runtimeAssets))
            $copied += $packageGroup.Files.Path
        }
        $dependencyInventory += [pscustomobject]@{Id=$id; Version=$version; Kind=$library.type; PackageLicenseType=$licenseType; PackageLicense=$licenseValue; PreservedNoticeFiles=$copied; NoticeReview='Unresolved: package metadata is not a complete native/bundled-component redistribution review.'}
    }
    $avaloniaNotices = @(if ($avaloniaPackages.Count) {
        [pscustomobject]@{
            Id='Avalonia'; Version=$avaloniaVersion; LicenseDeclaration='MIT'
            LicenseSource="$avaloniaRepository/blob/$avaloniaCommit/licence.md"; SourceCommit=$avaloniaCommit
            Packages=$avaloniaPackages.ToArray(); PreservedNoticeFiles=@(Copy-PinnedNotice $stage $avaloniaNotice)
            NoticeReview='Pinned upstream license for the listed packages; embedded assets and native dependencies remain separate.'
        }
    })
    $noticeCopies = [Collections.Generic.Dictionary[string,object]]::new([StringComparer]::Ordinal)
    $packageSourceNotices = @(foreach ($group in $packageNoticeGroups) {
        if (!$group.Assemblies.Count) { continue }
        $files = @(foreach ($pin in $group.Files) {
            if (!$noticeCopies.ContainsKey($pin.Path)) { $noticeCopies[$pin.Path] = Copy-PinnedNotice $stage $pin }
            if ($noticeCopies[$pin.Path].Sha256 -cne $pin.Sha256) { throw "Conflicting source notices target $($pin.Path)." }
            $noticeCopies[$pin.Path]
        })
        [pscustomobject]@{
            Id=$group.Id; Version=$group.Version; LicenseDeclaration=$group.LicenseDeclaration
            LicenseSource="$($group.SourceRepository)/tree/$($group.SourceCommit)"; SourceCommit=$group.SourceCommit
            Packages=@($group.Assemblies.Package | Sort-Object -CaseSensitive -Unique); PackageAssemblies=$group.Assemblies.ToArray()
            PreservedNoticeFiles=$files
            NoticeReview=($group.NoticeReview ?? 'Pinned upstream license and notices for the listed assemblies. Whole-kit redistribution review remains pending.')
        }
    })
    $cliNotices = @(if (-not $ReplayOnly) { Copy-ReplayKitCliNotice $checkout $stage $deps $assets $RuntimeIdentifier })
    $searchNotices = @(if ($RuntimeIdentifier -cin @('win-x64','linux-x64','osx-arm64','osx-x64') -and $cliNotices.Count -eq 1) {
        Copy-CopilotSearchNotices $stage $cliNotices[0].Version $RuntimeIdentifier
    })
    $questPdfRuntimeNotices = @(if ($RuntimeIdentifier -ceq 'win-x64' -and $publishedTarget.ContainsKey('QuestPDF/2026.2.4')) {
        Copy-QuestPdfWindowsRuntimeNotices $stage @($publishedTarget['QuestPDF/2026.2.4'].native.Keys)
    })
    $noticeInventory = [ordered]@{
        ReleaseReady=$false
        SourceLicense='notices/Constellate.LICENSE applies to Constellate source only.'
        Dependencies=$dependencyInventory
        BundledComponents=@($relateNotice, $agentMemoryNotice) + $fontNotices + $avaloniaNotices + $packageSourceNotices + $sdkNotices + $cliNotices + $searchNotices + $questPdfRuntimeNotices
        PublishedNoticeFiles=@($appInventory | Where-Object Path -match '(?i)licen[cs]e|notice|copying|copyright|(?:^|/)OFL(?:\.(?:txt|md))?$')
        Unresolved=@(
            'Relate per-binary dependency confirmation and other bundled native dependencies require review before redistribution.'
            if ($ReplayOnly) { 'Managed Copilot SDK notices and redistribution review remain in scope.' }
            else { 'Copilot CLI terms are separate from the SDK package MIT metadata. See REUSE.md.' }
            'QuestPDF native components and their bundled assets require separate review.'
            'Frozen release qualification and redistribution review are pending.'
        )
    }
    $profileNote = ''
    if ($ReplayOnly) {
        $noticeInventory.Profile = 'replay-only'
        $noticeInventory.DownloadedCopilotCli = 'omitted'
        $profileNote = "Replay-only profile. The managed Copilot SDK is included. The downloaded Copilot CLI is omitted.$([Environment]::NewLine)"
    }
    [IO.File]::WriteAllText((Join-Path $stage 'dependency-notices.json'), ($noticeInventory|ConvertTo-Json -Depth 12), $utf8)
    $nativePrerequisites = if ($RuntimeIdentifier -ceq 'win-x64') {
        "The Relate binary needs the Windows Visual C++ v14 x64 runtime.$([Environment]::NewLine)"
    } elseif ($RuntimeIdentifier.StartsWith('linux-')) {
        "The Linux kit needs glibc 2.39 or newer and the .NET system libraries, including ICU. On Ubuntu 24.04, ICU is available as libicu74.$([Environment]::NewLine)" +
        "The Linux desktop also needs Fontconfig (libfontconfig.so.1, from the libfontconfig1 package on Ubuntu and Debian).$([Environment]::NewLine)"
    } elseif ($RuntimeIdentifier.StartsWith('osx-')) {
        "Use macOS 15 or newer with the kit for your CPU architecture. The bundled QuestPDF libraries declare a macOS 15.0 deployment target.$([Environment]::NewLine)"
    } else { '' }
    $replayInstructions = if ($RuntimeIdentifier.StartsWith('win-')) {
        @'
### See the recording

Extract the entire ZIP to a folder, then double-click **Open-Replay.cmd** in the
extracted folder. Workspace shows the recorded passing check. Select **Timeline**
on the left, then select the red square with an X in the **Importer** lane.
**Inspector** shows 23 rows and identifies row 17 as missing. The arrow at the
top right opens Inspector if it is collapsed.

Choose **History Waiting** below Timeline to see the proposal before approval.
Use the center triangle below the slider (**Play recording**) to play forward.
At the end, choose **History Passing** at the bottom right of the center pane,
then **Inspect recorded sentence** in Inspector to see the wording linked to
the 24-row result.

### Verify from the terminal

Recorded observations (22 events; original declared provenance retained). Paste this block into PowerShell from the kit directory.

```powershell
& {
    param([switch]$Authored)
    $tempName = 'constellate-replay-' + [Guid]::NewGuid().ToString('N')
    $runtime = [IO.Directory]::CreateDirectory((Join-Path ([IO.Path]::GetTempPath()) $tempName)).FullName
    $stdout = Join-Path $runtime 'replay.json'
    $stderr = Join-Path $runtime 'replay.stderr'
    $scenarioArguments = if ($Authored) { '--events ./app/Story/checkpoint-story.events.jsonl' }
        else { '--recording ./app/Story/recordings/first-live-claude/manifest.json' }
    $arguments = '--verify-replay {0} --relate-binary ./relate/__RELATE_ASSET__ --moment Passing --replay-root "{1}"' -f $scenarioArguments,(Join-Path $runtime 'replay')
    $process = Start-Process -FilePath './app/Constellate.App.exe' -ArgumentList $arguments -WorkingDirectory (Get-Location).Path `
        -WindowStyle Hidden -Wait -PassThru -RedirectStandardOutput $stdout -RedirectStandardError $stderr
    Get-Content -LiteralPath $stdout -Raw
    if ((Get-Item -LiteralPath $stderr).Length) { Write-Warning (Get-Content -LiteralPath $stderr -Raw).Trim() }
    if ($process.ExitCode -ne 0) { throw "Constellate replay exited $($process.ExitCode)." }
}
```

For the authored design preview (21 events), append `-Authored` after the closing `}`.
'@.Replace('__RELATE_ASSET__', $release.asset)
    } else {
        $posixReplay = @'
(
    set -eu
    temp_root=$(cd /tmp && pwd -P)
    runtime=$(mktemp -d "$temp_root/constellate-replay.XXXXXX")
    ./app/Constellate.App --verify-replay __STORY__ \
        --relate-binary ./relate/__RELATE_ASSET__ --moment Passing --replay-root "$runtime/replay"
)
'@.Replace('__RELATE_ASSET__', $release.asset)
        $recordedReplay = $posixReplay.Replace('__STORY__', '--recording ./app/Story/recordings/first-live-claude/manifest.json')
        $authoredReplay = $posixReplay.Replace('__STORY__', '--events ./app/Story/checkpoint-story.events.jsonl')
        @"
Paste either block into a shell from the kit directory. Each run creates a fresh replay directory under the system temporary directory.

Recorded observations (22 events; original declared provenance retained):
``````sh
$recordedReplay
``````

Authored design preview (21 events):
``````sh
$authoredReplay
``````
"@
    }
    $run = @"
# Constellate qualification replay kit

This kit is for internal qualification. Frozen release and redistribution review remain open.
The .NET runtime is included. Native library requirements vary by target.
$($profileNote)$($nativePrerequisites)The optional repository builder/verifier scripts require PowerShell 7.4 or newer.
Run the native app from this directory; no SDK, harness, account or API key is used by verification.

$replayInstructions

Both verification routes are headless and make no model calls. Each reports its
origin, event count, 24 passing rows, UiInitialized=false and the Relate process
ID. The app closes that process before exit. The recorded route traces the saved
human approval. The authored preview traces the sentence supplied by its fixture.

To inspect the graph in a separately supplied recorded checkpoint .rl snapshot,
run the command for your shell from the kit with the path to that snapshot.

``````powershell
./relate/$($release.asset) query (Get-Content ./relate/checkpoint-proof.cypher -Raw) --database ./checkpoint-story.rl --read-only --jsonl --no-agent-mode --timeout 15s
``````

``````sh
./relate/$($release.asset) query "`$(cat ./relate/checkpoint-proof.cypher)" --database ./checkpoint-story.rl --read-only --jsonl --no-agent-mode --timeout 15s
``````

The row traces the before and after checks, earlier-rule recipients, Fixer delivery, separate Control rule and the exact recorded approval.
Relate source dependency notices are in notices/Relate/1.0.1/source-dependency-notices.zip, with an inventory indexed by target.
See dependency-notices.json and notices/: unresolved inventories block redistribution readiness. No final H4/H5/H6/H10/macOS/B7/freeze/release acceptance is implied.
"@
    [IO.File]::WriteAllText((Join-Path $stage 'RUN.md'), $run, $utf8)
    if ($RuntimeIdentifier -ceq 'win-x64') {
        $launcher = Get-ReplayKitFile $checkout 'tools/release/Open-PackagedReplay.cmd'
        [IO.File]::Copy($launcher, (Join-Path $stage 'Open-Replay.cmd'), $false)
    }
    $after = @(Source-Inputs)
    if (($inputs|ConvertTo-Json -Depth 5 -Compress) -cne ($after|ConvertTo-Json -Depth 5 -Compress)) { throw 'Source/build inputs changed during publish.' }
    $manifest = [ordered]@{SchemaVersion=1; Purpose='H11 qualification'; ReleaseReady=$false; RuntimeIdentifier=$RuntimeIdentifier; CreatedUtc=[DateTimeOffset]::UtcNow.ToString('O'); Source=[ordered]@{Revision=$revision; Clean=($dirtyFacts.Count -eq 0); StatusSha256=$sourceIdentity.StatusSha256; DirtyPaths=$dirtyFacts; BuildInputs=$inputs}; Build=[ordered]@{Sdk=$sdk.Output.Trim(); SelfContained=$true; FolderBased=$true; PublishExit=$published.Exit; OS=[Runtime.InteropServices.RuntimeInformation]::OSDescription}; AppHost=$appHost; Relate=[ordered]@{Version=$releases.version; Path='relate/'+$release.asset; Sha256=$release.sha256.ToUpperInvariant()}; PublicInputs=$publicInputs; Files=@(Get-ReplayKitInventory $stage @('.incomplete'))}
    if ($ReplayOnly) { $manifest.Build.Profile = 'replay-only' }
    [IO.File]::WriteAllText((Join-Path $stage 'kit.manifest.json'), ($manifest|ConvertTo-Json -Depth 14), $utf8)
    $finalIdentity = Source-Identity
    if (($sourceIdentity|ConvertTo-Json -Depth 6 -Compress) -cne ($finalIdentity|ConvertTo-Json -Depth 6 -Compress)) { throw 'Source HEAD/status/dirty-file identity changed; incomplete staging is not promoted.' }
    if ([IO.File]::Exists($target) -or [IO.Directory]::Exists($target)) { throw 'Output destination appeared during build; retained staging is not promoted.' }
    Remove-Item -LiteralPath $incomplete -Force
    [IO.Directory]::Move($stage,$target)
    [pscustomobject]@{KitDirectory=$target; ManifestSha256=(Get-FileHash -LiteralPath (Join-Path $target 'kit.manifest.json')).Hash; RuntimeIdentifier=$RuntimeIdentifier; ReleaseReady=$false; PublishExit=$published.Exit; SourceRevision=$revision; SourceClean=($dirtyFacts.Count -eq 0); PayloadFiles=$manifest.Files.Count} | ConvertTo-Json -Depth 4
}
catch {
    # Failure diagnostics must not replace the original publish/integrity error.
    try { [IO.File]::WriteAllText((Join-Path $logRoot 'failed.txt'), 'Build failed; partial staging is not a complete kit. Original error is propagated.', $utf8) }
    catch { # Preserve the original error even when diagnostics cannot be written.
    }
    throw
}
