<#
.SYNOPSIS
  Runs a test project (the App tests by default) on Linux in Docker, the way CI's ubuntu-latest job does, without spending
  GitHub Actions minutes.

.DESCRIPTION
  1. Takes this checkout's working tree as Git would commit it: tracked and untracked files that Git does not ignore (never
     bin/ or obj/), with Git's line endings and executable bits, through a temporary index that leaves the real one alone.
     It is unpacked on the container's own file system (Linux semantics, not a Windows mount) and committed there once, so
     the copy is a Git checkout, as CI's is.
  2. Uses mcr.microsoft.com/dotnet/sdk:10.0 (Ubuntu 24.04, as ubuntu-latest; an SDK of global.json's feature band; pwsh
     included) and installs what ubuntu-latest has and the tests need: fontconfig and fonts-dejavu-core, whose DejaVu Sans is
     Linux's default sans-serif there, and Git from the git-core PPA, as the runner has it (Ubuntu's own Git 2.43 has no
     --no-lazy-fetch, which the product's Git reads pass).
  3. Acquires the pinned Relate with tools/relate/Get-Relate.ps1 (its SHA256 checked), as CI does, and sets
     CONSTELLATE_RELATE_BINARY.
  4. Runs the build and the tests as a user that is not root (runner, uid 1001), as GitHub's runner does: root ignores file
     modes, which some tests check. The container has an init process (docker run --init) that reaps orphaned processes, as
     the runner's system does; without one, a stopped process's grandchildren stay as zombies that look alive.
  5. Restores and builds the solution (Release), then runs dotnet test on one project with CI's flags: -m:1,
     --blame-hang-timeout (so a hang names its test), --blame-hang-dump-type none, a TRX logger, and a console logger at
     normal verbosity; with -Filter, only the tests it selects.
  6. Writes summary.md with tools/ci/Write-RunSummary.ps1 and keeps the TRX files, the console log, env.txt (system, SDK,
     default fonts) and exit-code.txt in -OutputDirectory.
  The container is removed at the end unless -Keep is given. NuGet packages and the Relate download are kept in the Docker
  volume named by -CacheVolume between runs; remove it with "docker volume rm <name>". The script returns dotnet test's
  exit code.

.EXAMPLE
  ./tools/ci/Test-Linux.ps1 -OutputDirectory D:\Constellate-scratch\linux\app
.EXAMPLE
  ./tools/ci/Test-Linux.ps1 -Filter 'FullyQualifiedName~TimelineRoomTests|FullyQualifiedName~ChatResumeTests'
.EXAMPLE
  ./tools/ci/Test-Linux.ps1 -Project tests/Constellate.Store.Relate.Tests -HangTimeout 10m
#>
[CmdletBinding()]
param(
    [string] $Project = 'tests/Constellate.App.Tests',
    [string] $Filter,
    [string] $OutputDirectory,
    [string] $Image = 'mcr.microsoft.com/dotnet/sdk:10.0',
    [string] $HangTimeout = '5m',
    [string] $Configuration = 'Release',
    [string] $CacheVolume = 'constellate-linux-test-cache',
    [string] $Name,
    [switch] $Keep
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = (& git -C $PSScriptRoot rev-parse --show-toplevel).Trim()
if ($LASTEXITCODE -ne 0) { throw 'This script runs from inside a Git checkout of Constellate.' }
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
if (-not $OutputDirectory) { $OutputDirectory = Join-Path ([IO.Path]::GetTempPath()) "constellate-linux-tests\$stamp" }
if (-not $Name) { $Name = "constellate-linux-tests-$stamp" }
$projectName = Split-Path -Leaf $Project.TrimEnd('/', '\')
$OutputDirectory = [IO.Path]::GetFullPath($OutputDirectory)
$inbox = Join-Path $OutputDirectory 'in'
New-Item -ItemType Directory -Force -Path $inbox | Out-Null

# The working tree as one commit, through a temporary index: the real index and HEAD are not touched.
$index = Join-Path $inbox 'index'
$previousIndex = $env:GIT_INDEX_FILE
try {
    $env:GIT_INDEX_FILE = $index
    & git -C $root read-tree HEAD; if ($LASTEXITCODE -ne 0) { throw 'git read-tree failed.' }
    & git -C $root add -A; if ($LASTEXITCODE -ne 0) { throw 'git add failed.' }
    $tree = (& git -C $root write-tree).Trim(); if ($LASTEXITCODE -ne 0) { throw 'git write-tree failed.' }
}
finally {
    if ($null -eq $previousIndex) { Remove-Item Env:GIT_INDEX_FILE -ErrorAction SilentlyContinue } else { $env:GIT_INDEX_FILE = $previousIndex }
    Remove-Item -LiteralPath $index -Force -ErrorAction SilentlyContinue
}
& git -C $root -c core.autocrlf=false archive --format=tar -o (Join-Path $inbox 'source.tar') $tree
if ($LASTEXITCODE -ne 0) { throw 'git archive failed.' }
$head = (& git -C $root rev-parse --short HEAD).Trim()

# What runs inside, as root first (packages, the user), then as runner. Written with LF line endings.
$container = @'
#!/usr/bin/env bash
set -euo pipefail
export DEBIAN_FRONTEND=noninteractive
apt-get update -qq >/dev/null
apt-get install -y -qq --no-install-recommends fontconfig fonts-dejavu-core software-properties-common gnupg >/dev/null
# Git from the git-core PPA, as ubuntu-latest has it: Ubuntu's own 2.43 has no --no-lazy-fetch, which the product's Git reads pass.
add-apt-repository -y ppa:git-core/ppa >/dev/null
apt-get install -y -qq --no-install-recommends git >/dev/null
id runner >/dev/null 2>&1 || useradd -m -u 1001 runner
mkdir -p /work /results /cache/nuget /cache/relate
tar -xf /in/source.tar -C /work
chown -R runner:runner /work /results /cache
set +e
runuser -u runner -- env PROJECT="$PROJECT" FILTER="$FILTER" HANG="$HANG" CONFIGURATION="$CONFIGURATION" PROJECT_NAME="$PROJECT_NAME" \
  HEAD_COMMIT="$HEAD_COMMIT" IMAGE="$IMAGE" bash /in/runner.sh
code=$?
set -e
cp -r /results/. /out/
exit $code
'@
$runner = @'
#!/usr/bin/env bash
set -uo pipefail
export HOME=/home/runner DOTNET_NOLOGO=true DOTNET_CLI_TELEMETRY_OPTOUT=true NUGET_PACKAGES=/cache/nuget
cd /work
git init -q && git add -A && git -c user.name=snapshot -c user.email=snapshot@example.invalid commit -q -m "working tree of $HEAD_COMMIT"
{
  echo "system: $(uname -srm); $(. /etc/os-release && echo "$PRETTY_NAME")"
  echo "user: $(id)"
  echo "dotnet: $(dotnet --version); runtimes: $(dotnet --list-runtimes | tr '\n' ';')"
  echo "git: $(git --version)"
  echo "sans-serif: $(fc-match sans-serif)"
  echo "monospace: $(fc-match monospace)"
  echo "source: working tree of $HEAD_COMMIT"
} > /results/env.txt
cat /results/env.txt
# The pinned Relate, as CI acquires it, kept in the cache volume between runs (Get-Relate.ps1 checks its SHA256 either way).
mkdir -p tools/relate/bin
cp /cache/relate/* tools/relate/bin/ 2>/dev/null || true
relate=$(pwsh -NoProfile -File tools/relate/Get-Relate.ps1 | tail -n 1) || { echo "Relate was not acquired."; exit 90; }
cp "$relate" /cache/relate/
export CONSTELLATE_RELATE_BINARY="$relate"
dotnet restore Constellate.slnx || exit 91
dotnet build Constellate.slnx --configuration "$CONFIGURATION" --no-restore || exit 92
args=(test "$PROJECT" --configuration "$CONFIGURATION" --no-build -m:1 --blame-hang-timeout "$HANG" --blame-hang-dump-type none
  --logger "trx;LogFilePrefix=linux" --logger "console;verbosity=normal" --results-directory "/results/$PROJECT_NAME/TestResults")
if [ -n "$FILTER" ]; then args+=(--filter "$FILTER"); fi
dotnet "${args[@]}" 2>&1 | tee /results/console.log
code=${PIPESTATUS[0]}
echo "$PROJECT_NAME $code" > /results/exit-code.txt
pwsh -NoProfile -File tools/ci/Write-RunSummary.ps1 -Title "Linux in Docker ($IMAGE)" -ResultsDirectory "/results/$PROJECT_NAME/TestResults" \
  -ExpectedProject "$PROJECT_NAME" -ExitCodes /results/exit-code.txt -OutputPath /results/summary.md >/dev/null || true
exit $code
'@
[IO.File]::WriteAllText((Join-Path $inbox 'container.sh'), ($container -replace "`r`n", "`n"))
[IO.File]::WriteAllText((Join-Path $inbox 'runner.sh'), ($runner -replace "`r`n", "`n"))

Write-Output "Linux tests: $projectName$(if ($Filter) { " ($Filter)" }) on the working tree of $head in $Image, container $Name"
Write-Output "Output: $OutputDirectory"
# --init: a real init as PID 1 reaps orphaned grandchildren (an MCP bridge whose client was stopped), as the runner's does.
$dockerArgs = @('run', '--init', '--name', $Name, '-v', "${inbox}:/in:ro", '-v', "${OutputDirectory}:/out", '-v', "${CacheVolume}:/cache",
    '-e', "PROJECT=$Project", '-e', "FILTER=$Filter", '-e', "HANG=$HangTimeout", '-e', "CONFIGURATION=$Configuration",
    '-e', "PROJECT_NAME=$projectName", '-e', "HEAD_COMMIT=$head", '-e', "IMAGE=$Image", $Image, 'bash', '/in/container.sh')
# Docker and dotnet write progress to standard error: it is output here, not a failure of this script.
$ErrorActionPreference = 'Continue'
try {
    & docker @dockerArgs 2>&1 | ForEach-Object { "$_" } | Tee-Object -FilePath (Join-Path $OutputDirectory 'docker.log')
    $code = $LASTEXITCODE
}
finally {
    if (-not $Keep) {
        & docker rm -f $Name 2>&1 | Out-Null
        Remove-Item -LiteralPath (Join-Path $inbox 'source.tar') -Force -ErrorAction SilentlyContinue
    }
}
$summary = Join-Path $OutputDirectory 'summary.md'
if (Test-Path -LiteralPath $summary) { Write-Output (Get-Content -LiteralPath $summary -TotalCount 1) }
Write-Output "dotnet test exit code: $code"
exit $code
