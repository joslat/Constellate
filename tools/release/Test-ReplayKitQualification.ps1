#Requires -Version 7.4
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'ReplayKit.Common.ps1')
$checkout=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$root=Join-Path $checkout ('.relate/qualification-tests/'+[Guid]::NewGuid().ToString('N'))
[void](Assert-ReplayKitRealPath $root)
[void][IO.Directory]::CreateDirectory($root)
$runner=Join-Path $PSScriptRoot 'Invoke-ReplayKitQualification.ps1'
$tokens=$null; $errors=$null
$ast=[Management.Automation.Language.Parser]::ParseFile($runner,[ref]$tokens,[ref]$errors)
if ($errors.Count) { throw 'Qualification entrypoint does not parse.' }
foreach ($functionName in @('Read-ReplayKitTestResults', 'Test-ReplayKitSymbolicLinks')) {
    $definition=$ast.Find({param($node) $node -is [Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -ceq $functionName},$true)
    if ($null -eq $definition) { throw "Qualification function is absent: $functionName" }
    . ([scriptblock]::Create($definition.Extent.Text))
}
$checks=0
function Require([bool]$Condition,[string]$Name) { if (-not $Condition) { throw $Name }; $script:checks++ }
function Refuses([scriptblock]$Operation,[string]$Name) { $refused=$false; try { & $Operation | Out-Null } catch { $refused=$true }; Require $refused $Name }
$suites=@('CheckpointLab.Tests.dll','Constellate.App.Tests.dll','Constellate.Budget.Tests.dll','Constellate.Checks.Tests.dll','Constellate.Contracts.Tests.dll','Constellate.Memory.Tests.dll','Constellate.Mind.Host.Tests.dll','Constellate.Mind.Tests.dll','Constellate.Recorder.Ahp.Tests.dll','Constellate.Recorder.Hooks.Tests.dll','Constellate.Store.Relate.Tests.dll')
$results=Join-Path $root 'results'
[void][IO.Directory]::CreateDirectory($results)
$sample=@'
<TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010"><Results><UnitTestResult testId="one" executionId="exec-one" outcome="Passed" /></Results><TestDefinitions><UnitTest id="one" storage="TARGET" /></TestDefinitions><ResultSummary><Counters total="1" executed="1" passed="1" failed="0" notExecuted="0" error="0" aborted="0" /></ResultSummary></TestRun>
'@
for ($i=0;$i -lt $suites.Count;$i++) { [IO.File]::WriteAllText((Join-Path $results "$i.trx"),$sample.Replace('TARGET',$suites[$i])) }
$good=Read-ReplayKitTestResults $results
Require ($good.Suites -eq 11 -and $good.Executed -eq 11 -and $good.Passed -eq 11) 'Linked complete suites must be accepted.'
$first=Join-Path $results '0.trx'
$normal=[IO.File]::ReadAllText($first)
$mutations=@(
    $normal.Replace('notExecuted="0"','notExecuted="1"'),
    $normal.Replace('total="1"','total="2"'),
    $normal.Replace('outcome="Passed"','outcome="Failed"'),
    $normal.Replace('testId="one"','testId="missing"'),
    $normal.Replace('CheckpointLab.Tests.dll','Other.Tests.dll'),
    $normal.Replace('executionId="exec-one"','executionId=""'),
    $normal.Replace('</Results>','<UnitTestResult testId="one" executionId="exec-two" outcome="Passed" /></Results>').Replace('</TestDefinitions>','<UnitTest id="two" storage="CheckpointLab.Tests.dll" /></TestDefinitions>').Replace('total="1"','total="2"').Replace('executed="1"','executed="2"').Replace('passed="1"','passed="2"'),
    ('<!DOCTYPE TestRun [<!ENTITY unsafe SYSTEM "file:///unavailable">]>'+$normal)
)
$index=0
foreach ($mutation in $mutations) {
    [IO.File]::WriteAllText($first,$mutation)
    Refuses { Read-ReplayKitTestResults $results } "Invalid test-evidence case $index must be refused."
    $index++
}
[IO.File]::WriteAllText($first,$normal)

$linkProbe=Join-Path $root 'link-probe'
[void][IO.Directory]::CreateDirectory($linkProbe)
$links=Test-ReplayKitSymbolicLinks $linkProbe
Require ($links.File.Passed -and $links.Directory.Passed) 'Both native symbolic link round trips must pass.'
Require (-not ([IO.Path]::Exists((Join-Path $linkProbe 'probe-File')) -or [IO.Path]::Exists((Join-Path $linkProbe 'probe-Directory')))) 'The probe must remove only the links it created.'
Require ([IO.File]::ReadAllText((Join-Path $linkProbe 'link-target/sentinel.txt')) -ceq 'Constellate qualification probe') 'The probe must retain the original target and its contents.'
$existing=Join-Path $linkProbe 'probe-File'
[IO.File]::WriteAllText($existing,'existing file')
$links=Test-ReplayKitSymbolicLinks $linkProbe
Require (-not $links.File.Passed -and $links.Directory.Passed -and $links.File.Error) 'An individual link failure must retain its reason and still check the other link type.'
Require ([IO.File]::ReadAllText($existing) -ceq 'existing file') 'A failed link creation must preserve existing data.'

# Exercise real entrypoint refusal before evidence writes using an owned fixture checkout.
$fixture=Join-Path $root 'checkout'
$scripts=Join-Path $fixture 'tools/release'
[void][IO.Directory]::CreateDirectory($scripts)
foreach ($name in @('Invoke-ReplayKitQualification.ps1','Test-ReplayKitFailures.ps1','ReplayKit.Common.ps1')) { Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination (Join-Path $scripts $name) }
[IO.File]::WriteAllText((Join-Path $fixture '.gitignore'),'.relate')
$git=(Get-Command git -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
foreach ($arguments in @(@('init','-q'),@('add','.'),@('-c','user.name=QualificationFixture','-c','user.email=fixture@example.invalid','commit','-qm','fixture'))) {
    $run=Invoke-ReplayKitProcess $git (@('-C',$fixture)+$arguments) $fixture ([TimeSpan]::FromSeconds(30)) -ResolveTrustedTool
    if ($run.Exit -ne 0) { throw 'Owned fixture repository setup failed.' }
}
$outside=Join-Path $root 'outside'
[void][IO.Directory]::CreateDirectory($outside)
$link=Join-Path $fixture '.relate'
[void][IO.Directory]::CreateSymbolicLink($link,$outside)
try {
    foreach ($name in @('Invoke-ReplayKitQualification.ps1','Test-ReplayKitFailures.ps1')) {
        $refusal=Invoke-ReplayKitProcess ([Environment]::ProcessPath) @('-NoProfile','-File',(Join-Path $scripts $name)) $fixture ([TimeSpan]::FromSeconds(30)) -ResolveTrustedTool
        Require ($refusal.Exit -ne 0 -and $refusal.Error.Contains('Redirected path is not permitted:')) 'Redirected evidence ancestry must fail before writing.'
        Require (@([IO.Directory]::EnumerateFileSystemEntries($outside)).Count -eq 0) 'Redirect target must remain unchanged.'
    }
}
finally { [IO.Directory]::Delete($link) }
[pscustomobject]@{Passed=$checks;Failed=0;EvidenceDirectory=$root} | ConvertTo-Json
