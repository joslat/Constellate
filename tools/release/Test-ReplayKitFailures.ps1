#Requires -Version 7.4
[CmdletBinding()]
param([string]$KitDirectory, [string]$ManifestSha256)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'ReplayKit.Common.ps1')
$checkout = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$root = Join-Path $checkout ('.relate/replay-kit-tests/' + [Guid]::NewGuid().ToString('N'))
[void](Assert-ReplayKitRealPath $root)
[void][IO.Directory]::CreateDirectory($root)
[void](Assert-ReplayKitRealPath $root)
$pwsh = (Get-Process -Id $PID).Path
$builder = Join-Path $PSScriptRoot 'Build-ReplayKit.ps1'
$verifier = Join-Path $PSScriptRoot 'Test-ReplayKit.ps1'
$checks = [Collections.Generic.List[string]]::new()
function Require([bool]$Condition, [string]$Name) {
    if (-not $Condition) { throw "Failed: $Name" }
    $checks.Add($Name)
}
function Refused([string]$Script, [string[]]$Parameters, [string]$Message) {
    $run = Invoke-ReplayKitProcess $pwsh (@('-NoProfile','-File',$Script) + $Parameters) $root ([TimeSpan]::FromMinutes(3)) -ResolveTrustedTool
    Require ($run.Exit -ne 0 -and $run.Error.Contains($Message)) $Message
    return $run
}
# Exercise the exact source-inventory ordering function without invoking a publish.
$tokens = $null; $parseErrors = $null
$ast = [Management.Automation.Language.Parser]::ParseFile($builder, [ref]$tokens, [ref]$parseErrors)
if ($parseErrors.Count) { throw 'Builder parse errors.' }
$ordinalFunction = $ast.Find({param($node) $node -is [Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -ceq 'Ordinal-Paths'}, $true)
if ($null -eq $ordinalFunction) { throw 'Missing source inventory ordering function.' }
. ([scriptblock]::Create($ordinalFunction.Extent.Text))
$paths = @(Ordinal-Paths @('foo.cs','Foo.cs','foo.cs'))
Require ($paths.Count -eq 2 -and $paths[0] -ceq 'Foo.cs' -and $paths[1] -ceq 'foo.cs') 'Source identity preserves distinct case paths and ordinal order'
$existing = Join-Path $root 'existing'
[void][IO.Directory]::CreateDirectory($existing)
$sentinel = Join-Path $existing 'sentinel.txt'
[IO.File]::WriteAllText($sentinel, 'keep-exactly')
$hash = (Get-FileHash -LiteralPath $sentinel).Hash
[void](Refused $builder @('-OutputDirectory',$existing,'-AllowDirtySource') 'Choose a new output directory')
Require ((Get-FileHash -LiteralPath $sentinel).Hash -ceq $hash) 'Existing destination sentinel unchanged'
$unsupported = Join-Path $root 'unsupported'
[void](Refused $builder @('-RuntimeIdentifier','unsupported-rid','-OutputDirectory',$unsupported,'-AllowDirtySource') 'Choose a pinned RID')
Require (-not (Test-Path -LiteralPath $unsupported)) 'Unsupported RID creates no output'

# Use the actual pinned SDK before changing PATH. The generated fixture has a native
# apphost and its companion runtime files, so the same failure paths run on Windows
# and Unix without a shell-script substitute or a platform skip.
$originalDotnet = (Get-Command dotnet -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
$fixture = Join-Path $root 'publish-failure-fixture'
$shim = Join-Path $root 'shim'
[void][IO.Directory]::CreateDirectory($fixture)
$fixtureProject = Join-Path $fixture 'PublishFailureFixture.csproj'
[IO.File]::WriteAllText($fixtureProject, @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <AssemblyName>dotnet</AssemblyName>
    <UseAppHost>true</UseAppHost>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
  </PropertyGroup>
  <ItemGroup><Compile Include="Program.cs" /></ItemGroup>
</Project>
'@)
$fixtureSource = @'
const string fixtureRoot = __FIXTURE_ROOT__;
const string checkout = __CHECKOUT__;
if (args.Length == 1 && args[0] == "--version")
{
    Console.WriteLine("fixture-sdk");
    return 0;
}
if (args.Length == 0 || args[0] != "publish") return 44;
if (Environment.GetEnvironmentVariable("CONSTELLATE_FIXTURE_BREAK_LOG") == "1")
{
    try
    {
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var outputIndex = Array.IndexOf(args, "--output");
        if (outputIndex < 0 || outputIndex + 1 >= args.Length) return 43;
        var app = Path.GetFullPath(args[outputIndex + 1]);
        var stage = Path.GetDirectoryName(app)!;
        const string prefix = "blocked-log-kit.partial-";
        var name = Path.GetFileName(stage);
        if (!string.Equals(Environment.CurrentDirectory, checkout, comparison) ||
            !string.Equals(Path.GetDirectoryName(stage), fixtureRoot, comparison) ||
            !string.Equals(Path.GetFileName(app), "app", StringComparison.Ordinal) ||
            !name.StartsWith(prefix, StringComparison.Ordinal) ||
            !Guid.TryParseExact(name[prefix.Length..], "N", out var nonce) || nonce == Guid.Empty ||
            !File.Exists(Path.Combine(stage, ".incomplete"))) return 43;
        var log = Path.Combine(checkout, ".relate", "replay-kit-builds", nonce.ToString("N"));
        // Refuse redirected ancestry and nonempty logs. Only the builder's fresh,
        // validated nonce directory may become this fixture's obstruction file.
        foreach (var path in new[] { stage, log })
            for (var directory = new DirectoryInfo(path); directory is not null; directory = directory.Parent)
                if ((directory.Attributes & FileAttributes.ReparsePoint) != 0) return 43;
        Directory.Delete(log, recursive: false);
        File.WriteAllText(log, "block-diagnostics");
    }
    catch (IOException) { return 43; }
    catch (UnauthorizedAccessException) { return 43; }
}
Console.WriteLine("controlled-publish-failure");
Console.Error.WriteLine("controlled-publish-stderr");
return 42;
'@
$fixtureSource = $fixtureSource.Replace('__FIXTURE_ROOT__', ($root | ConvertTo-Json -Compress)).Replace('__CHECKOUT__', ($checkout | ConvertTo-Json -Compress))
[IO.File]::WriteAllText((Join-Path $fixture 'Program.cs'), $fixtureSource)
$fixtureBuild = Invoke-ReplayKitProcess $originalDotnet @('publish',$fixtureProject,'-c','Release','--self-contained','false','--output',$shim,'--nologo','-m:1','-nr:false','-p:UseSharedCompilation=false','-p:ImportDirectoryBuildProps=false','-p:ImportDirectoryBuildTargets=false') $fixture ([TimeSpan]::FromMinutes(3)) -ResolveTrustedTool
[IO.File]::WriteAllText((Join-Path $root 'fixture-build.stdout.log'), $fixtureBuild.Output)
[IO.File]::WriteAllText((Join-Path $root 'fixture-build.stderr.log'), $fixtureBuild.Error)
if ($fixtureBuild.Exit -ne 0) { throw 'Native publish-failure fixture build failed; original logs are retained.' }
$fakeDotnet = Get-ReplayKitFile $shim ('dotnet' + $(if ($IsWindows) { '.exe' } else { '' }))
foreach ($companion in @('dotnet.dll','dotnet.deps.json','dotnet.runtimeconfig.json')) { [void](Get-ReplayKitFile $shim $companion) }
$fixtureIdentity = Invoke-ReplayKitProcess $fakeDotnet @('--version') $root ([TimeSpan]::FromSeconds(30))
Require ($fixtureIdentity.Exit -eq 0 -and $fixtureIdentity.Output.Trim() -ceq 'fixture-sdk') 'Native publish fixture apphost runs with retained companions'
$output = Join-Path $root 'failed-kit'
$buildLogs = Join-Path $checkout '.relate/replay-kit-builds'
[void][IO.Directory]::CreateDirectory($buildLogs)
$beforeLogs = @([IO.Directory]::GetDirectories($buildLogs))
$previousPath = $env:PATH
try {
    $env:PATH = $shim + [IO.Path]::PathSeparator + $previousPath
    [void](Refused $builder @('-OutputDirectory',$output,'-AllowDirtySource') 'Publish failed with original exit 42;')
}
finally { $env:PATH = $previousPath }
Require (-not (Test-Path -LiteralPath $output)) 'Failed publish is never promoted'
$partials = @(Get-ChildItem -LiteralPath $root -Directory | Where-Object Name -like 'failed-kit.partial-*')
Require ($partials.Count -eq 1 -and (Test-Path -LiteralPath (Join-Path $partials[0].FullName '.incomplete'))) 'Incomplete staging retains its marker'
$logs = @([IO.Directory]::GetDirectories((Join-Path $checkout '.relate/replay-kit-builds')) | Where-Object { $_ -notin $beforeLogs })
Require ($logs.Count -eq 1) 'One owned publish log directory retained'
Require (([IO.File]::ReadAllText((Join-Path $logs[0] 'publish.exit'))) -ceq '42') 'Original publish exit retained'
Require (([IO.File]::ReadAllText((Join-Path $logs[0] 'publish.stdout.log'))).Contains('controlled-publish-failure')) 'Original publish stdout retained'
Require (([IO.File]::ReadAllText((Join-Path $logs[0] 'publish.stderr.log'))).Contains('controlled-publish-stderr')) 'Original publish stderr retained'
$previousBreakLog = $env:CONSTELLATE_FIXTURE_BREAK_LOG
try {
    $env:PATH = $shim + [IO.Path]::PathSeparator + $previousPath
    $env:CONSTELLATE_FIXTURE_BREAK_LOG = '1'
    $blocked = Join-Path $root 'blocked-log-kit'
    $failure = Refused $builder @('-OutputDirectory',$blocked,'-AllowDirtySource') 'Publish failed with original exit 42;'
    Require (-not $failure.Error.Contains('failed.txt')) 'Supplemental diagnostic failure cannot replace primary log error'
    Require (-not $failure.Error.Contains('Exception calling "WriteAllText"')) 'Original publish exit remains primary when log writes fail'
    Require (-not (Test-Path -LiteralPath $blocked)) 'Diagnostic failure cannot promote output'
}
finally { $env:PATH = $previousPath; $env:CONSTELLATE_FIXTURE_BREAK_LOG = $previousBreakLog }

if ($KitDirectory) {
    if ($ManifestSha256 -cnotmatch '^[A-Fa-f0-9]{64}$') { throw 'Provide the original manifest SHA256 with the kit.' }
    $kit = Assert-ReplayKitRealPath ([IO.Path]::GetFullPath($KitDirectory))
    $manifest = Get-ReplayKitFile $kit 'kit.manifest.json'
    [void](Refused $verifier @('-KitDirectory',$kit,'-ManifestSha256',('0'*64)) 'Kit manifest does not match')
    # Test a modified real artifact, never mutate the original qualified kit.
    $copy = Join-Path $root 'tampered-kit'
    Copy-Item -LiteralPath $kit -Destination $copy -Recurse
    $runFile = Join-Path $copy 'RUN.md'
    [IO.File]::AppendAllText($runFile, 'tampered')
    [void](Refused $verifier @('-KitDirectory',$copy,'-ManifestSha256',$ManifestSha256) 'Kit payload path/order/size/hash differs.')
    Require ((Get-FileHash -LiteralPath $manifest).Hash -ceq $ManifestSha256.ToUpperInvariant()) 'Original manifest unchanged'
    # A valid caller hash cannot authorize a traversal entry in a rewritten manifest.
    Copy-Item -LiteralPath (Join-Path $kit 'RUN.md') -Destination $runFile -Force
    $copyManifest = Join-Path $copy 'kit.manifest.json'
    $data = Get-Content -LiteralPath $copyManifest -Raw | ConvertFrom-Json -AsHashtable
    $data.Files[0].Path = '../outside'
    [IO.File]::WriteAllText($copyManifest, ($data | ConvertTo-Json -Depth 20))
    $rewrittenHash = (Get-FileHash -LiteralPath $copyManifest).Hash
    [void](Refused $verifier @('-KitDirectory',$copy,'-ManifestSha256',$rewrittenHash) 'Ambiguous relative file path.')
}
[pscustomobject]@{Passed=$true; Checks=$checks.Count; Names=@($checks); EvidenceDirectory=$root; NativePublishFailureFixtureExecuted=$true} | ConvertTo-Json -Depth 4
