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

    $parseTokens = $parseErrors = $null
    $builderAst = [System.Management.Automation.Language.Parser]::ParseFile(
        (Join-Path $PSScriptRoot 'Build-ReplayKit.ps1'), [ref]$parseTokens, [ref]$parseErrors)
    Check (!$parseErrors.Count) 'The replay kit builder must parse.'
    $noticesAst = [System.Management.Automation.Language.Parser]::ParseFile(
        (Join-Path $PSScriptRoot 'ReplayKit.Notices.ps1'), [ref]$parseTokens, [ref]$parseErrors)
    Check (!$parseErrors.Count) 'The shared notice writer must parse.'
    $copyQuestPdfNotices = $noticesAst.Find({ param($node)
        $node -is [System.Management.Automation.Language.FunctionDefinitionAst] -and
        $node.Name -ceq 'Copy-QuestPdfWindowsRuntimeNotices'
    }, $false)
    . ([scriptblock]::Create($copyQuestPdfNotices.Extent.Text))
    $questProfile = Get-Content -LiteralPath (Join-Path $checkout 'tools/release/notices/questpdf-2026.2.4/win-x64/runtime-notices.json') -Raw | ConvertFrom-Json -AsHashtable
    $questAssets = @($questProfile.NativeAssets.Keys)
    $questStage = Join-Path $root 'questpdf'
    $questApp = Join-Path $questStage 'app'
    [void][IO.Directory]::CreateDirectory($questApp)
    foreach ($asset in $questAssets) {
        [IO.File]::WriteAllText((Join-Path $questApp ([IO.Path]::GetFileName($asset))), 'unrelated runtime bytes')
    }
    foreach ($scenario in @(
        @{ Assets=$questAssets[1..($questAssets.Count - 1)]; Message='runtime asset list differs' }
        @{ Assets=$questAssets; Message='differs from its reviewed pin' }
    )) {
        $fault = $null
        try { Copy-QuestPdfWindowsRuntimeNotices $questStage $scenario.Assets | Out-Null } catch { $fault = $_ }
        Check ($null -ne $fault -and $fault.Exception.Message.Contains($scenario.Message)) 'QuestPDF notice binding must reject a changed runtime payload.'
        Check (!(Test-Path -LiteralPath (Join-Path $questStage 'notices'))) 'QuestPDF runtime refusal must precede any notice copy.'
    }
    $copyAgentMemoryNotice = $noticesAst.Find({ param($node)
        $node -is [System.Management.Automation.Language.FunctionDefinitionAst] -and
        $node.Name -ceq 'Copy-AgentMemoryNotice'
    }, $false)
    . ([scriptblock]::Create($copyAgentMemoryNotice.Extent.Text))
    $unverifiedArchive = Join-Path $root 'agentmemory.mcphost.2.3.1.nupkg'
    [IO.File]::WriteAllText($unverifiedArchive, 'unverified package bytes')
    $agentMemoryStage = Join-Path $root 'agentmemory'
    $agentMemoryInventory = @([pscustomobject]@{Path='AgentMemory.Neo4j.dll'})
    foreach ($scenario in @(
        @{ Inventory=$agentMemoryInventory; Fault='AgentMemory notice package differs from the reviewed NuGet.org archive.' }
        @{ Inventory=$agentMemoryInventory + [pscustomobject]@{Path='extra/AgentMemory.McpHost.dll'}; Fault='AgentMemory assembly inventory differs from the reviewed notice scope.' }
    )) {
        $agentMemoryFault = $null
        try { Copy-AgentMemoryNotice $agentMemoryStage $unverifiedArchive '' @('AgentMemory.Neo4j/2.3.1') $scenario.Inventory | Out-Null }
        catch { $agentMemoryFault = $_ }
        Check ($agentMemoryFault.Exception.Message -ceq $scenario.Fault) $scenario.Fault
        Check (!(Test-Path -LiteralPath $agentMemoryStage)) 'Refused AgentMemory inputs must leave the notice destination untouched.'
    }
    $runAssignments = @($builderAst.FindAll({ param($node)
        $node -is [System.Management.Automation.Language.AssignmentStatementAst] -and
        $node.Left.Extent.Text -cin @('$nativePrerequisites','$replayInstructions','$run')
    },$true))
    Check ($runAssignments.Count -eq 3) 'Expected the production RUN.md assignments.'
    $renderRun = [scriptblock]::Create(($runAssignments.Extent.Text -join "`n") + "`n" + '$run')
    $profileNote = ''
    $platforms = (Get-Content -LiteralPath (Join-Path $checkout 'tools/relate/releases.json') -Raw | ConvertFrom-Json -AsHashtable).platforms
    foreach ($RuntimeIdentifier in $platforms.Keys) {
        $release = $platforms[$RuntimeIdentifier]
        $guide = & $renderRun
        Check ($guide.Contains("./relate/$($release.asset)")) "RUN.md must use the pinned binary for $RuntimeIdentifier."
        if ($RuntimeIdentifier.StartsWith('win-')) {
            Check ($guide.Contains('Visual C++ v14 x64') -and $guide.Contains('-Wait -PassThru')) 'Windows must document its loader and wait for the native apphost.'
            Check ($guide.Contains('Open-Replay.cmd') -and $guide.IndexOf('Open-Replay.cmd') -lt $guide.IndexOf('--verify-replay')) 'Windows must put the interactive recording before terminal proof.'
        } else {
            Check ([regex]::Matches($guide,'mktemp -d').Count -eq 2 -and $guide.Contains('pwd -P') -and
                $guide.Contains('--verify-replay --recording') -and $guide.Contains('--verify-replay --events') -and
                !$guide.Contains('<fresh-outside-kit-directory>')) "$RuntimeIdentifier must supply runnable recorded and authored shell blocks."
            if ($RuntimeIdentifier.StartsWith('linux-')) {
                Check ($guide.Contains('glibc 2.39') -and $guide.Contains('libicu74') -and $guide.Contains('libfontconfig.so.1')) 'Linux must document the reviewed loader and runtime prerequisites.'
            } else {
                Check ($guide.Contains('macOS 15 or newer') -and $guide.Contains('CPU architecture')) 'macOS must document the deployment target and CPU match.'
            }
        }
    }

    $sdkKey = 'GitHub.Copilot.SDK/1.0.31'
    $sdkTarget = '.NETCoreApp,Version=v10.0/win-x64'
    $sdkDeps = @{
        runtimeTarget=@{name=$sdkTarget}
        libraries=@{$sdkKey=@{type='package'}}
        targets=@{$sdkTarget=@{$sdkKey=@{runtime=@{'lib/net10.0/GitHub.Copilot.SDK.dll'=@{}}}}}
    }
    $managedSdk = @{Path='GitHub.Copilot.SDK.dll'; Sha256='AD9D1BF6628CC2B27CC041C9262CE6E7C209D319010979F4687A42C5AB4DEA07'}
    $replayFiles = @($managedSdk, @{Path='Constellate.App.exe'})
    Assert-ReplayKitReplayOnlyPayload $replayFiles $sdkDeps 'win-x64'
    Check $true 'Replay-only must accept the pinned managed SDK with no downloaded CLI.'
    Refuses { Assert-ReplayKitReplayOnlyPayload @(@{Path='Constellate.App.exe'}) $sdkDeps 'win-x64' } 'Replay-only must retain the managed SDK.'
    Refuses { Assert-ReplayKitReplayOnlyPayload @(@{Path=$managedSdk.Path; Sha256=('0'*64)}) $sdkDeps 'win-x64' } 'Replay-only must reject a changed SDK assembly.'
    Refuses { Assert-ReplayKitReplayOnlyPayload $replayFiles $sdkDeps 'linux-x64' } 'Replay-only must bind the SDK to the requested native RID.'
    foreach ($path in @('RUNTIMES/win-x64/native/package.json','helpers/CoPilot.exe','support/runtime.node','support/tgrep.exe','nested/copilot-cli/package.json')) {
        Refuses { Assert-ReplayKitReplayOnlyPayload ($replayFiles + @{Path=$path}) $sdkDeps 'win-x64' } "Replay-only must refuse the present CLI path: $path"
    }
    # The macOS downloads' publish is checked the same way (New-Bundle.ps1), with the macOS CLI library refused.
    $macTarget = '.NETCoreApp,Version=v10.0/osx-arm64'
    $macDeps = @{ runtimeTarget=@{name=$macTarget}; libraries=$sdkDeps.libraries; targets=@{$macTarget=$sdkDeps.targets[$sdkTarget]} }
    Assert-ReplayKitReplayOnlyPayload @($managedSdk, @{Path='Constellate.App'}) $macDeps 'osx-arm64'
    Check $true 'Replay-only must accept a macOS publish with the pinned managed SDK and no downloaded CLI.'
    Refuses { Assert-ReplayKitReplayOnlyPayload @($managedSdk, @{Path='libcopilot_runtime.dylib'}) $macDeps 'osx-arm64' } 'Replay-only must refuse the macOS CLI library.'
    Refuses { Assert-ReplayKitReplayOnlyPayload $replayFiles $sdkDeps 'linux-arm64' } 'Replay-only must refuse a system no download is built for.'

    # The notice review's open items: sentences, and a download (replay-only, no Copilot CLI) never inherits the CLI's.
    . ([scriptblock]::Create($noticesAst.Find({ param($node)
        $node -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -ceq 'Get-ReplayKitOpenNotices'
    }, $false).Extent.Text))
    $openReplay = @(Get-ReplayKitOpenNotices -ReplayOnly)
    Check (@($openReplay + @(Get-ReplayKitOpenNotices) | Where-Object { $_ -cnotmatch '^[A-Z].+\.$' }).Count -eq 0) 'Open notice items must be sentences.'
    Check (!($openReplay -match 'Copilot CLI')) 'A replay-only publish must not list the Copilot CLI terms.'

    # Conventional third-party notices are actual notice candidates, including in nested packages.
    $thirdPartyRoot=Join-Path $root 'third-party-notices'
    $noticeBytes=@{
        'ExternalDependencyLicenses/qpdf.txt'=[byte[]]@(0x51,0x0D,0x0A)
        'ExternalDependencyLicenses/readme.txt'=[byte[]]@(0x52,0x0A)
        'THIRD-PARTY-NOTICES.TXT'=[byte[]]@(0xEF,0xBB,0xBF,0x41,0x0D,0x0A,0xC3,0xA9)
        'bare/THIRD-PARTY-NOTICES'=[byte[]]@(0x42,0x0A)
        'nested/tHiRd-PaRtY-NoTiCeS.md'=[byte[]]@(0x43,0x0D,0x0A,0x44)
        'existing/LICENSE.txt'=[byte[]]@(0x4C,0x0A)
        'existing/NOTICE'=[byte[]]@(0x4E,0x0A)
        'existing/COPYING.md'=[byte[]]@(0x43,0x0A)
        'existing/COPYRIGHT'=[byte[]]@(0x52,0x0A)
    }
    foreach($relative in $noticeBytes.Keys){
        $file=Join-Path $thirdPartyRoot $relative
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($file))
        [IO.File]::WriteAllBytes($file,$noticeBytes[$relative])
    }
    foreach($relative in @('not-THIRD-PARTY-NOTICES.TXT','THIRD-PARTY-NOTICESX.TXT','THIRD_PARTY_NOTICES.TXT','THIRD-PARTY.TXT',
        'THIRD-PARTY-NOTICES-directory/plain.txt','ExternalDependencyLicenses/native.dll',
        'ExternalDependencyLicenses-backup/qpdf.txt','nested/ExternalDependencyLicenses/skia.txt')){
        $file=Join-Path $thirdPartyRoot $relative
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($file))
        [IO.File]::WriteAllText($file,'unrelated sentinel')
    }
    $beforeNotices=Get-ReplayKitInventory $thirdPartyRoot|ConvertTo-Json -Depth 5 -Compress
    $selectedNotices=@(Get-ReplayKitNoticeFiles $thirdPartyRoot)
    $selectedRelative=@($selectedNotices|ForEach-Object{[IO.Path]::GetRelativePath($thirdPartyRoot,$_).Replace('\','/')})
    [string[]]$expectedNotices=@('ExternalDependencyLicenses/qpdf.txt','ExternalDependencyLicenses/readme.txt',
        'THIRD-PARTY-NOTICES.TXT','bare/THIRD-PARTY-NOTICES','existing/COPYING.md','existing/COPYRIGHT','existing/LICENSE.txt','existing/NOTICE','nested/tHiRd-PaRtY-NoTiCeS.md')
    Check (($selectedRelative -join ',') -ceq ($expectedNotices -join ',')) 'Notice discovery must include text files in the package-root ExternalDependencyLicenses folder and existing notice names.'
    foreach($file in $selectedNotices){
        $relative=[IO.Path]::GetRelativePath($thirdPartyRoot,$file).Replace('\','/')
        Check ([Convert]::ToHexString([IO.File]::ReadAllBytes($file)) -ceq [Convert]::ToHexString($noticeBytes[$relative])) 'Discovered notice bytes, including BOM and line endings, must remain exact.'
    }
    Check ((Get-ReplayKitInventory $thirdPartyRoot|ConvertTo-Json -Depth 5 -Compress) -ceq $beforeNotices) 'Notice discovery must not modify candidate or unrelated files.'
    $outsideNotice=Join-Path $root 'outside-notice.txt'
    [IO.File]::WriteAllText($outsideNotice,'outside sentinel')
    $noticeAlias=Join-Path $thirdPartyRoot 'THIRD-PARTY-NOTICES.link'
    [void][IO.File]::CreateSymbolicLink($noticeAlias,$outsideNotice)
    try {
        $noticeAliasError=$null
        try {Get-ReplayKitNoticeFiles $thirdPartyRoot|Out-Null} catch {$noticeAliasError=$_}
        Check ($null -ne $noticeAliasError -and $noticeAliasError.Exception.Message.StartsWith('Redirected path is not permitted:')) 'A third-party notice alias must fail confinement before discovery.'
        Check ([IO.File]::ReadAllText($outsideNotice) -ceq 'outside sentinel') 'Notice alias refusal must preserve the outside sentinel.'
    } finally {[IO.File]::Delete($noticeAlias)}

    # File fixtures exercise notice behavior; no fixture binary is executed.
    $noticePinSource=Join-Path $checkout 'tools/release/notices/copilot-cli-1.0.109'
    $noticeRid=Get-ReplayKitNativeRid
    $noticePlatform=@{'win-x64'='win32-x64';'win-arm64'='win32-arm64';'linux-x64'='linux-x64';'linux-arm64'='linux-arm64';'osx-x64'='darwin-x64';'osx-arm64'='darwin-arm64'}[$noticeRid]
    $noticeSuffix=if($noticeRid.StartsWith('win-')){'.exe'}else{''}
    $noticeRuntime=if($noticeRid.StartsWith('win-')){'copilot_runtime.dll'}elseif($noticeRid.StartsWith('osx-')){'libcopilot_runtime.dylib'}else{'libcopilot_runtime.so'}
    function New-NoticeFixture([switch]$WithoutCli) {
        $fixture=Join-Path $root ('notice-'+[Guid]::NewGuid().ToString('N'))
        $source=Join-Path $fixture 'checkout';$stage=Join-Path $fixture 'kit';$cache=Join-Path $fixture 'nuget'
        $pin=Join-Path $source 'tools/release/notices/copilot-cli-1.0.109'
        [void][IO.Directory]::CreateDirectory($pin);[void][IO.Directory]::CreateDirectory($stage)
        foreach($name in @('LICENSE.md','notice.json')) {[IO.File]::Copy((Join-Path $noticePinSource $name),(Join-Path $pin $name),$false)}
        $package=Join-Path $cache 'github.copilot.sdk/1.0.31'
        [void][IO.Directory]::CreateDirectory((Join-Path $package 'build'))
        $spec=Join-Path $package 'github.copilot.sdk.nuspec'
        [IO.File]::WriteAllText($spec,'<package><metadata><id>GitHub.Copilot.SDK</id><version>1.0.31</version></metadata></package>')
        $props=Join-Path $package 'build/GitHub.Copilot.SDK.props'
        [IO.File]::WriteAllText($props,'<Project><PropertyGroup><CopilotCliVersion>1.0.109</CopilotCliVersion></PropertyGroup></Project>')
        $bundle=Join-Path $source ('src/Constellate.Recorder.Ahp/obj/Release/net10.0/'+$noticeRid+'/copilot-cli/1.0.109/'+$noticePlatform)
        [void][IO.Directory]::CreateDirectory($bundle)
        [IO.File]::WriteAllText((Join-Path $bundle 'package.json'),'{"name":"@github/copilot","version":"1.0.109","license":"SEE LICENSE IN LICENSE.md"}')
        [IO.File]::WriteAllText((Join-Path $bundle '.copilot-runtime-complete'),('1.0.109'+[Environment]::NewLine))
        [IO.File]::Copy((Join-Path $pin 'LICENSE.md'),(Join-Path $bundle 'LICENSE.md'),$false)
        $prebuild=Join-Path $bundle ('prebuilds/'+$noticePlatform);[void][IO.Directory]::CreateDirectory($prebuild)
        [IO.File]::WriteAllText((Join-Path $prebuild ('copilot-runtime'+$noticeSuffix)),'opaque wrapper fixture; never executed')
        [IO.File]::WriteAllText((Join-Path $prebuild 'runtime.node'),'opaque runtime fixture; never executed')
        $sdkAsset='lib/net8.0/GitHub.Copilot.SDK.dll'
        $sdkSource=Join-Path $package $sdkAsset
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($sdkSource))
        [IO.File]::WriteAllText($sdkSource,'opaque SDK fixture; never executed')
        [void][IO.Directory]::CreateDirectory((Join-Path $stage 'app'))
        if(-not $WithoutCli){[IO.File]::Copy($sdkSource,(Join-Path $stage 'app/GitHub.Copilot.SDK.dll'),$false)}
        $runtimeTarget='.NETCoreApp,Version=v10.0/'+$noticeRid
        $sdkTarget=@{'GitHub.Copilot.SDK/1.0.31'=@{runtime=@{$sdkAsset=@{}}}}
        $native=Join-Path $stage ('app/runtimes/'+$noticeRid+'/native')
        [void][IO.Directory]::CreateDirectory($native)
        if(-not $WithoutCli) {
            foreach($name in @('copilot','copilot-runtime')) {[IO.File]::Copy((Join-Path $prebuild ('copilot-runtime'+$noticeSuffix)),(Join-Path $native ($name+$noticeSuffix)),$false)}
            foreach($name in @('runtime.node',$noticeRuntime)) {[IO.File]::Copy((Join-Path $prebuild 'runtime.node'),(Join-Path $native $name),$false)}
        }
        [IO.File]::WriteAllText((Join-Path $stage 'runtime.keep'),'runtime sentinel')
        [IO.File]::WriteAllText((Join-Path $source 'source.keep'),'source sentinel')
        return [pscustomobject]@{Root=$fixture;Source=$source;Stage=$stage;Pin=$pin;Package=$package;Props=$props;Spec=$spec;Bundle=$bundle;Native=$native;Deps=@{libraries=@{'GitHub.Copilot.SDK/1.0.31'=@{type='package'}};runtimeTarget=@{name=$runtimeTarget};targets=@{$runtimeTarget=$sdkTarget}};Assets=@{packageFolders=@{$cache=@{}}}}
    }
    function Invoke-NoticeFixture($Fixture) { Copy-ReplayKitCliNotice $Fixture.Source $Fixture.Stage $Fixture.Deps $Fixture.Assets $noticeRid }
    function Refuses-NoticeFixture($Fixture,[string]$ExpectedMessage) {
        $before=(Get-ReplayKitInventory $Fixture.Stage|ConvertTo-Json -Depth 5 -Compress)
        $errorRecord=$null
        try {Invoke-NoticeFixture $Fixture|Out-Null} catch {$errorRecord=$_}
        Check ($null -ne $errorRecord -and $errorRecord.Exception.Message.Contains($ExpectedMessage)) ('Notice refusal must preserve the intended failure: '+$ExpectedMessage)
        Check ((Get-ReplayKitInventory $Fixture.Stage|ConvertTo-Json -Depth 5 -Compress) -ceq $before) 'Notice refusal must not create/replace output or runtime files.'
        Check ([IO.File]::ReadAllText((Join-Path $Fixture.Source 'source.keep')) -ceq 'source sentinel') 'Notice refusal must preserve source sentinel.'
    }
    $noticeGood=New-NoticeFixture
    $copied=@(Invoke-NoticeFixture $noticeGood)
    $noticeFile=Get-ReplayKitFile $noticeGood.Stage 'notices/GitHub.Copilot.CLI/1.0.109/LICENSE.md'
    Check ($copied.Count -eq 1 -and $copied[0].Id -ceq 'GitHub.Copilot.CLI' -and $copied[0].Version -ceq '1.0.109' -and $copied[0].IntroducedBy -ceq 'GitHub.Copilot.SDK/1.0.31') 'CLI identity must be distinct from SDK package terms.'
    Check ([Convert]::ToHexString([IO.File]::ReadAllBytes($noticeFile)) -ceq [Convert]::ToHexString([IO.File]::ReadAllBytes((Join-Path $noticeGood.Pin 'LICENSE.md')))) 'Notice bytes must be preserved exactly.'
    Check ($copied[0].MatchedPublishedCoreFiles.Count -eq 4 -and $copied[0].PreservedNoticeFiles[0].Sha256 -ceq (Get-FileHash -LiteralPath $noticeFile).Hash -and $copied[0].NoticeReview.StartsWith('Unresolved:')) 'Matched content and notice hash must not imply clearance.'
    Check ([IO.File]::ReadAllText((Join-Path $noticeGood.Stage 'runtime.keep')) -ceq 'runtime sentinel') 'Successful notice copy must preserve runtime files.'
    Check ($copied[0].MatchedSdkAssembly.Path -ceq 'app/GitHub.Copilot.SDK.dll' -and $copied[0].MatchedSdkAssembly.Sha256 -ceq (Get-FileHash -LiteralPath (Join-Path $noticeGood.Stage 'app/GitHub.Copilot.SDK.dll')).Hash) 'Actual published SDK bytes must match the active restored asset.'
    Refuses-NoticeFixture $noticeGood 'Supplemental notice destination already exists'
    $case=New-NoticeFixture
    $case.Deps.libraries=@{'GitHub.Copilot.SDK/9.0.0'=@{type='package'}}
    Refuses-NoticeFixture $case 'No reviewed notice for the published SDK identity'
    $case=New-NoticeFixture
    [IO.File]::WriteAllText($case.Props,'<Project><PropertyGroup><CopilotCliVersion>1.0.110</CopilotCliVersion></PropertyGroup></Project>')
    Refuses-NoticeFixture $case 'No reviewed notice for the configured CLI version'
    $case=New-NoticeFixture
    [IO.File]::WriteAllText((Join-Path $case.Bundle 'package.json'),'{"name":"@github/copilot","version":"1.0.110","license":"SEE LICENSE IN LICENSE.md"}')
    Refuses-NoticeFixture $case 'Actual CLI bundle metadata differs'
    $case=New-NoticeFixture
    [IO.File]::WriteAllText((Join-Path $case.Native ('copilot'+$noticeSuffix)),'custom CLI; SDK defaults unchanged')
    Refuses-NoticeFixture $case 'Published CLI content does not match'
    $case=New-NoticeFixture
    [IO.File]::Delete((Join-Path $case.Native 'runtime.node'))
    Refuses-NoticeFixture $case 'Missing or unconfined file'
    $case=New-NoticeFixture
    [IO.File]::WriteAllText((Join-Path $case.Pin 'LICENSE.md'),'changed license')
    Refuses-NoticeFixture $case 'Exact reviewed CLI license bytes differ'
    $case=New-NoticeFixture
    [IO.File]::WriteAllText((Join-Path $case.Bundle 'LICENSE.md'),'different bundle license')
    Refuses-NoticeFixture $case 'Exact reviewed CLI license bytes differ'
    $case=New-NoticeFixture
    [IO.File]::Delete($case.Props)
    Refuses-NoticeFixture $case 'Missing or unconfined file'
    $case=New-NoticeFixture
    [IO.File]::WriteAllText($case.Spec,'<package><metadata><id>Other</id><version>1.0.31</version></metadata></package>')
    Refuses-NoticeFixture $case 'Restored SDK identity differs'
    $case=New-NoticeFixture
    [IO.File]::WriteAllText($case.Props,'<!DOCTYPE Project [<!ENTITY unsafe SYSTEM "file:///must-not-read">]><Project><PropertyGroup><CopilotCliVersion>&unsafe;</CopilotCliVersion></PropertyGroup></Project>')
    Refuses-NoticeFixture $case 'DTD is prohibited'
    $case=New-NoticeFixture
    [IO.File]::WriteAllText((Join-Path $case.Bundle '.copilot-runtime-complete'),'other')
    Refuses-NoticeFixture $case 'Actual CLI bundle is incomplete'
    $case=New-NoticeFixture
    [IO.File]::Delete((Join-Path $case.Stage 'app/GitHub.Copilot.SDK.dll'))
    Refuses-NoticeFixture $case 'Missing or unconfined file'
    $case=New-NoticeFixture
    [IO.File]::WriteAllText((Join-Path $case.Stage 'app/GitHub.Copilot.SDK.dll'),'different SDK with original library declaration')
    Refuses-NoticeFixture $case 'Published SDK assembly does not match'
    $case=New-NoticeFixture
    $case.Deps.targets[$case.Deps.runtimeTarget.name].Remove('GitHub.Copilot.SDK/1.0.31')
    Refuses-NoticeFixture $case 'Published SDK is missing from the active RID runtime target'
    $case=New-NoticeFixture
    $case.Deps.runtimeTarget.name='.NETCoreApp,Version=v10.0/other-rid'
    Refuses-NoticeFixture $case 'Published SDK is missing from the active RID runtime target'
    $case=New-NoticeFixture
    $case.Deps.targets[$case.Deps.runtimeTarget.name]['GitHub.Copilot.SDK/1.0.31'].runtime=@{}
    Refuses-NoticeFixture $case 'Active SDK runtime assembly declaration is missing or ambiguous'
    $case=New-NoticeFixture
    $case.Deps.libraries=@{};$case.Deps.targets=@{}
    foreach($name in @('copilot','copilot-runtime')) {[IO.File]::Delete((Join-Path $case.Native ($name+$noticeSuffix)))}
    [IO.File]::Delete((Join-Path $case.Native 'runtime.node'))
    [IO.File]::Delete((Join-Path $case.Stage 'app/GitHub.Copilot.SDK.dll'))
    Refuses-NoticeFixture $case 'Published CLI has no supported SDK identity'
    $case=New-NoticeFixture -WithoutCli
    $case.Deps.libraries=@{};$case.Deps.targets=@{}
    Check (@(Invoke-NoticeFixture $case).Count -eq 0 -and -not (Test-Path -LiteralPath (Join-Path $case.Stage 'notices'))) 'No shipped SDK/CLI must not invent CLI notice records.'
    $case=New-NoticeFixture
    $case.Deps.libraries=@{};$case.Deps.targets=@{}
    Refuses-NoticeFixture $case 'Published CLI has no supported SDK identity'
    $case=New-NoticeFixture
    $linkedSource=Join-Path $case.Pin 'LICENSE.md'
    [IO.File]::Delete($linkedSource)
    [void][IO.File]::CreateSymbolicLink($linkedSource,(Join-Path $noticePinSource 'LICENSE.md'))
    try {Refuses-NoticeFixture $case 'Redirected path is not permitted'} finally {[IO.File]::Delete($linkedSource)}
    $case=New-NoticeFixture
    $outside=Join-Path $case.Root 'outside';[void][IO.Directory]::CreateDirectory($outside)
    $destinationLink=Join-Path $case.Stage 'notices'
    [void][IO.Directory]::CreateSymbolicLink($destinationLink,$outside)
    try {
        Refuses {Invoke-NoticeFixture $case} 'Redirected notice destination must be refused.'
        Check (@([IO.Directory]::EnumerateFileSystemEntries($outside)).Count -eq 0) 'Notice redirect target must remain untouched.'
        Check ([IO.File]::ReadAllText((Join-Path $case.Stage 'runtime.keep')) -ceq 'runtime sentinel') 'Notice redirect refusal must preserve runtime sentinel.'
    } finally {[IO.Directory]::Delete($destinationLink)}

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

    $originalGitDirectory = $env:GIT_DIR
    try {
        $gitRedirect = Join-Path $root 'redirected.git'
        $env:GIT_DIR = $gitRedirect
        [IO.File]::WriteAllText($worker, '[Console]::Out.WriteLine(($env:GIT_DIR ?? "") + "|" + $env:GIT_CONFIG_NOSYSTEM + "|" + $env:GIT_CONFIG_GLOBAL)')
        $run = Invoke-ReplayKitProcess $shell @('-NoProfile','-File',$worker) $root ([TimeSpan]::FromSeconds(10)) -CleanGitEnvironment
        $emptyGitConfig = if ($IsWindows) { 'NUL' } else { '/dev/null' }
        Check ($run.Exit -eq 0 -and $run.Output.Trim() -ceq "|1|$emptyGitConfig" -and $env:GIT_DIR -ceq $gitRedirect) 'Clean Git launch must ignore inherited repository and config settings without changing its parent environment.'
    } finally { $env:GIT_DIR = $originalGitDirectory }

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
