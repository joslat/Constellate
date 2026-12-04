#Requires -Version 7.4
[CmdletBinding()]
param([switch]$RunSolutionTests, [switch]$AllowDirtySource)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'ReplayKit.Common.ps1')
$checkout = Assert-ReplayKitRealPath ([IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..')))
$pwsh = [Environment]::ProcessPath
$git = (Get-Command git -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
$dotnet = (Get-Command dotnet -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
$nativeRid = Get-ReplayKitNativeRid
$head = Invoke-ReplayKitProcess $git @('-C',$checkout,'rev-parse','HEAD') $checkout ([TimeSpan]::FromMinutes(1)) -ResolveTrustedTool
$status = Invoke-ReplayKitProcess $git @('-C',$checkout,'status','--porcelain=v1','-z','--untracked-files=all') $checkout ([TimeSpan]::FromMinutes(1)) -ResolveTrustedTool
if ($head.Exit -ne 0 -or $status.Exit -ne 0) { throw 'Cannot inspect source identity.' }
if ($status.Output.Length -and -not $AllowDirtySource) { throw 'Qualification requires clean source, or explicit -AllowDirtySource with recorded builder hashes.' }
if ($RunSolutionTests -and $status.Output.Length) { throw 'Full solution qualification requires clean source to bind its tests and kit to the same commit.' }
$root = Join-Path $checkout ('.relate/native-qualification/' + [Guid]::NewGuid().ToString('N'))
[void](Assert-ReplayKitRealPath $root)
[void][IO.Directory]::CreateDirectory($root)
[void](Assert-ReplayKitRealPath $root)
$utf8 = [Text.UTF8Encoding]::new($false)
$summary = [ordered]@{
    Passed=$false; NativeRid=$nativeRid; SourceRevision=$head.Output.Trim(); SourceClean=($status.Output.Length -eq 0)
    PowerShell=$PSVersionTable.PSVersion.ToString(); OS=[Runtime.InteropServices.RuntimeInformation]::OSDescription
    SolutionTestsRequested=[bool]$RunSolutionTests; SolutionTestsStarted=$false; SolutionTestsCompleted=$false
    EvidenceDirectory=$root; ReleaseReady=$false; NativeGuiAcceptance=$false; NewPersonAcceptance=$false
}
$stage = 'preflight'
$previousRelateBinary = [Environment]::GetEnvironmentVariable('CONSTELLATE_RELATE_BINARY')
function Invoke-Stage([string]$Name, [string]$Executable, [string[]]$Parameters, [TimeSpan]$Deadline, [string]$Directory=$checkout) {
    $script:stage = $Name
    $result = Invoke-ReplayKitProcess $Executable $Parameters $Directory $Deadline -ResolveTrustedTool
    $failure = if ($result.Exit -ne 0) { [InvalidOperationException]::new("Qualification stage '$Name' failed with original exit $($result.Exit). Evidence: $root") } else { $null }
    try {
        [IO.File]::WriteAllText((Join-Path $root ($Name+'.stdout.log')), $result.Output, $utf8)
        [IO.File]::WriteAllText((Join-Path $root ($Name+'.stderr.log')), $result.Error, $utf8)
        [IO.File]::WriteAllText((Join-Path $root ($Name+'.exit')), [string]$result.Exit, $utf8)
    }
    catch {
        if ($failure) { $failure.Data['StageLogFailure'] = $_.Exception.GetType().FullName; throw $failure }
        throw
    }
    if ($failure) { throw $failure }
    return $result
}
function Test-ReplayKitSymbolicLinks([string]$EvidenceDirectory) {
    $target = Join-Path $EvidenceDirectory 'link-target'
    [void][IO.Directory]::CreateDirectory($target)
    $sentinel = Join-Path $target 'sentinel.txt'
    $content = 'Constellate qualification probe'
    [IO.File]::WriteAllText($sentinel, $content)
    $results = [ordered]@{}
    foreach ($kind in @('File', 'Directory')) {
        $link = Join-Path $EvidenceDirectory ("probe-$kind")
        try {
            if ($kind -eq 'File') {
                $info = [IO.File]::CreateSymbolicLink($link, $sentinel)
                $readPath = $link
            }
            else {
                $info = [IO.Directory]::CreateSymbolicLink($link, $target)
                $readPath = Join-Path $link 'sentinel.txt'
            }
            try {
                if (-not $info.LinkTarget -or [IO.File]::ReadAllText($readPath) -cne $content) {
                    throw 'The symbolic link did not read back the qualification sentinel.'
                }
            }
            finally {
                if ($kind -eq 'File') { [IO.File]::Delete($link) }
                else { [IO.Directory]::Delete($link) }
            }
            $results[$kind] = @{ Passed = $true }
        }
        catch {
            $cause = $_.Exception.GetBaseException()
            $results[$kind] = @{ Passed = $false; HResult = $cause.HResult; Error = $cause.Message }
        }
    }
    return $results
}
function Read-ReplayKitTestResults([string]$ResultsDirectory) {
    $trx = @(Get-ChildItem -LiteralPath $ResultsDirectory -Filter '*.trx' -File)
    $counts = [ordered]@{Suites=$trx.Count; Executed=0L; Passed=0L; Failed=0L; NotExecuted=0L}
    $expected = @('CheckpointLab.Tests.dll','Constellate.App.Tests.dll','Constellate.Budget.Tests.dll','Constellate.Checks.Tests.dll','Constellate.Contracts.Tests.dll','Constellate.Memory.Tests.dll','Constellate.Mind.Host.Tests.dll','Constellate.Mind.Tests.dll','Constellate.Recorder.Ahp.Tests.dll','Constellate.Recorder.Hooks.Tests.dll','Constellate.Store.Relate.Tests.dll')
    $targets = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($file in $trx) {
        $settings=[Xml.XmlReaderSettings]::new(); $settings.DtdProcessing=[Xml.DtdProcessing]::Prohibit; $settings.XmlResolver=$null
        $reader=[Xml.XmlReader]::Create($file.FullName,$settings)
        $xml=[Xml.XmlDocument]::new(); $xml.XmlResolver=$null
        try { $xml.Load($reader) } finally { $reader.Dispose() }
        $counter=$xml.SelectSingleNode("//*[local-name()='ResultSummary']/*[local-name()='Counters']")
        $resultRows=@($xml.SelectNodes("//*[local-name()='Results']/*[local-name()='UnitTestResult']"))
        $definitions=@($xml.SelectNodes("//*[local-name()='TestDefinitions']/*[local-name()='UnitTest']"))
        $storage=@($xml.SelectNodes("//*[local-name()='TestDefinitions']/*[local-name()='UnitTest']/@storage") | ForEach-Object Value | Sort-Object -Unique)
        if ($null -eq $counter -or $storage.Count -ne 1) { throw 'Ambiguous current solution test results.' }
        $target = [IO.Path]::GetFileName($storage[0])
        if ($target -notin $expected -or -not $targets.Add($target)) { throw 'Unexpected or duplicate solution suite.' }
        $testIds=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
        foreach ($definition in $definitions) { if (-not $definition.GetAttribute('id') -or -not $testIds.Add($definition.GetAttribute('id'))) { throw 'Missing or duplicate test definition identity.' } }
        $executionIds=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
        $resultIds=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
        foreach ($row in $resultRows) {
            if ($row.GetAttribute('outcome') -cne 'Passed' -or -not $testIds.Contains($row.GetAttribute('testId')) -or -not $resultIds.Add($row.GetAttribute('testId')) -or -not $row.GetAttribute('executionId') -or -not $executionIds.Add($row.GetAttribute('executionId'))) { throw 'Failed, unlinked or duplicate test result.' }
        }
        if ($resultRows.Count -ne [long]$counter.GetAttribute('executed') -or $resultRows.Count -ne [long]$counter.GetAttribute('total') -or $definitions.Count -ne $resultRows.Count) { throw 'Test results/definitions/counters do not agree.' }
        foreach ($field in @('Executed','Passed','Failed','NotExecuted')) { $counts[$field]+=[long]$counter.GetAttribute($field.Substring(0,1).ToLowerInvariant()+$field.Substring(1)) }
        if ([long]$counter.GetAttribute('executed') -le 0 -or $counter.GetAttribute('aborted') -ne '0' -or $counter.GetAttribute('error') -ne '0') { throw 'A solution suite did not complete successfully.' }
    }
    if ($counts.Suites -ne 11 -or $counts.Executed -le 0 -or $counts.Failed -ne 0 -or $counts.NotExecuted -ne 0 -or $counts.Passed -ne $counts.Executed) { throw 'Expected eleven complete passing solution suites.' }
    return $counts
}
try {
    if ($nativeRid.StartsWith('win-')) {
        $stage = 'windows-symbolic-links'
        $summary.WindowsSymbolicLinks = Test-ReplayKitSymbolicLinks $root
        if (-not ($summary.WindowsSymbolicLinks.File.Passed -and $summary.WindowsSymbolicLinks.Directory.Passed)) {
            throw "Windows qualification could not create and verify file and directory symbolic links. Check the filesystem and permissions. See qualification.json in $root."
        }
    }
    $sdk = Invoke-Stage 'sdk' $dotnet @('--version') ([TimeSpan]::FromMinutes(1))
    $summary.Sdk = $sdk.Output.Trim()
    if ($RunSolutionTests) {
        $guardedGit = Invoke-Stage 'guarded-git' $git @('--no-lazy-fetch','--no-replace-objects','--version') ([TimeSpan]::FromMinutes(1))
        $summary.Git = $guardedGit.Output.Trim()
        if ($nativeRid.StartsWith('linux-')) {
            $stage = 'fontconfig'
            $fontconfig = [IntPtr]::Zero
            if (![Runtime.InteropServices.NativeLibrary]::TryLoad('libfontconfig.so.1', [ref]$fontconfig)) {
                throw 'Linux App tests require libfontconfig.so.1. Install libfontconfig1 on Ubuntu or Debian.'
            }
            [Runtime.InteropServices.NativeLibrary]::Free($fontconfig)
            $summary.Fontconfig = $true
        }
        $pins = Get-Content -LiteralPath (Join-Path $checkout 'tools/relate/releases.json') -Raw | ConvertFrom-Json -AsHashtable
        $pin = $pins.platforms[$nativeRid]
        if ($null -eq $pin) { throw 'No pinned Relate binary for this native target.' }
        [void](Assert-ReplayKitRealPath (Join-Path $checkout ('tools/relate/bin/' + $pin.asset)))
        [void](Invoke-Stage 'relate' $pwsh @('-NoProfile','-File',(Join-Path $checkout 'tools/relate/Get-Relate.ps1')) ([TimeSpan]::FromMinutes(5)))
        $binary = Get-ReplayKitFile $checkout ('tools/relate/bin/' + $pin.asset)
        if ((Get-FileHash -LiteralPath $binary).Hash -cne $pin.sha256.ToUpperInvariant()) { throw 'Pinned Relate prerequisite hash differs.' }
        $env:CONSTELLATE_RELATE_BINARY = $binary
        [void](Invoke-Stage 'restore' $dotnet @('restore','Constellate.slnx') ([TimeSpan]::FromMinutes(15)))
        # Build variants reached through different project references can write to the same output path.
        [void](Invoke-Stage 'build' $dotnet @('build','Constellate.slnx','-c','Release','--no-restore','-m:1') ([TimeSpan]::FromMinutes(15)))
        $results = Join-Path $root 'tests'
        $summary.SolutionTestsStarted=$true
        [void](Invoke-Stage 'test' $dotnet @('test','Constellate.slnx','-c','Release','--no-build','--no-restore','-m:1','--blame-hang-timeout','5m','--blame-hang-dump-type','none','--logger','trx;LogFilePrefix=native','--results-directory',$results) ([TimeSpan]::FromMinutes(60)))
        # A terminal exit alone cannot establish that the intended solution suites executed.
        $counts = Read-ReplayKitTestResults $results
        $summary.SolutionTestsCompleted=$true; $summary.TestCounts=$counts
    }
    $qualificationChecks = Invoke-Stage 'qualification-checks' $pwsh @('-NoProfile','-File',(Join-Path $PSScriptRoot 'Test-ReplayKitQualification.ps1')) ([TimeSpan]::FromMinutes(3))
    $qualificationReport = $qualificationChecks.Output | ConvertFrom-Json -AsHashtable
    if ($qualificationReport.Passed -le 0 -or $qualificationReport.Failed -ne 0) { throw 'Qualification evidence checks did not complete.' }
    $summary.QualificationChecks=$qualificationReport.Passed
    $helpers = Invoke-Stage 'helpers' $pwsh @('-NoProfile','-File',(Join-Path $PSScriptRoot 'Test-ReplayKitHelpers.ps1')) ([TimeSpan]::FromMinutes(3))
    $helperReport = $helpers.Output | ConvertFrom-Json -AsHashtable
    if ($helperReport.Passed -le 0 -or $helperReport.Failed -ne 0 -or $helperReport.NativeRid -cne $nativeRid) { throw 'Native helper checks were not established.' }
    $summary.HelperChecks=$helperReport.Passed
    $kit = Join-Path $root 'kit'
    $buildArgs = @('-NoProfile','-File',(Join-Path $PSScriptRoot 'Build-ReplayKit.ps1'),'-OutputDirectory',$kit)
    if ($AllowDirtySource) { $buildArgs += '-AllowDirtySource' }
    $built = Invoke-Stage 'kit-build' $pwsh $buildArgs ([TimeSpan]::FromMinutes(25))
    $buildReport = $built.Output | ConvertFrom-Json -AsHashtable
    if ($buildReport.KitDirectory -cne $kit -or $buildReport.RuntimeIdentifier -cne $nativeRid -or $buildReport.PublishExit -ne 0 -or $buildReport.SourceRevision -cne $summary.SourceRevision -or $buildReport.SourceClean -ne $summary.SourceClean) { throw 'Native kit build/source report differs.' }
    $summary.ManifestSha256=$buildReport.ManifestSha256
    $summary.PayloadFiles=$buildReport.PayloadFiles
    $stage='kit-relocate'
    $outside = New-ReplayKitRuntimeDirectory @($checkout,$kit)
    $relocated = Join-Path $outside 'kit'
    Copy-Item -LiteralPath $kit -Destination $relocated -Recurse
    $summary.RelocatedKit=$relocated
    $verified = Invoke-Stage 'kit-verify' $pwsh @('-NoProfile','-File',(Join-Path $PSScriptRoot 'Test-ReplayKit.ps1'),'-KitDirectory',$relocated,'-ManifestSha256',$buildReport.ManifestSha256) ([TimeSpan]::FromMinutes(10)) $outside
    $verifyReport = $verified.Output | ConvertFrom-Json -AsHashtable
    if ($verifyReport.Passed -ne $true -or $verifyReport.KitUnchanged -ne $true -or @($verifyReport.Replays).Count -ne 2) { throw 'Relocated replay verification was not established.' }
    $summary.Replays=$verifyReport.Replays
    $failures = Invoke-Stage 'artifact-failures' $pwsh @('-NoProfile','-File',(Join-Path $PSScriptRoot 'Test-ReplayKitFailures.ps1'),'-KitDirectory',$relocated,'-ManifestSha256',$buildReport.ManifestSha256) ([TimeSpan]::FromMinutes(10))
    $failureReport=$failures.Output | ConvertFrom-Json -AsHashtable
    if ($failureReport.Passed -ne $true -or $failureReport.NativePublishFailureFixtureExecuted -ne $true) { throw 'Native publish-failure checks did not execute.' }
    $summary.FailureChecks=$failureReport.Checks
    $finalHead = Invoke-Stage 'source-head' $git @('-C',$checkout,'rev-parse','HEAD') ([TimeSpan]::FromMinutes(1))
    $finalStatus = Invoke-Stage 'source-status' $git @('-C',$checkout,'status','--porcelain=v1','-z','--untracked-files=all') ([TimeSpan]::FromMinutes(1))
    if ($finalHead.Output -cne $head.Output -or $finalStatus.Output -cne $status.Output) { throw 'Source identity changed during qualification.' }
    $summary.Passed=$true
    $summary.Stage='complete'
}
catch {
    $summary.FailureStage=$stage
    # Preserve original failure even if supplemental summary persistence fails.
    try { [IO.File]::WriteAllText((Join-Path $root 'qualification.json'), ($summary | ConvertTo-Json -Depth 8), $utf8) } catch { }
    throw
}
finally { [Environment]::SetEnvironmentVariable('CONSTELLATE_RELATE_BINARY', $previousRelateBinary) }
[IO.File]::WriteAllText((Join-Path $root 'qualification.json'), ($summary | ConvertTo-Json -Depth 8), $utf8)
$summary | ConvertTo-Json -Depth 8
