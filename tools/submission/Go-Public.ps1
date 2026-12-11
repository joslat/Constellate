<#
.SYNOPSIS
  Task S0 of the submission plan (strategy/submission-plan.json, private) as one script: make the repository public, switch Pages on, start the
  hand-started workflows, release the downloads and check the result as a stranger.

.DESCRIPTION
  With no switch it changes nothing. It prints every step in order, what each one would run, and where things
  stand now (visibility, Pages, the last run of each workflow, the tag). Publishing is the owner's decision: a
  step runs only with -Go, and only the steps named in -Step.

    pwsh tools/submission/Go-Public.ps1                                     # the plan and the state, nothing changes
    pwsh tools/submission/Go-Public.ps1 -Go -Step preflight                 # the local checks only
    pwsh tools/submission/Go-Public.ps1 -Go -Step visibility,pages          # public, then Pages from main:/docs
    pwsh tools/submission/Go-Public.ps1 -Go -Step workflows                 # Keyless checks and CI on 3 systems, macOS app, app window
    pwsh tools/submission/Go-Public.ps1 -Go -Step watch                     # waits for those runs and prints how they ended
    pwsh tools/submission/Go-Public.ps1 -Go -Step release -Tag v0.1.0       # tags main and starts the release workflow
    pwsh tools/submission/Go-Public.ps1 -Go -Step online,stranger           # the numbers check online, then logged-out requests
    pwsh tools/submission/Go-Public.ps1 -Go -Step all                       # every step in order, stopping at the first failure

  The workflows start only once the repository is public: hosted runners are free for public repositories, and the
  owner asked that no Actions minutes are spent on runs that cannot pass (7 December).
#>
param(
  [switch]$Go,
  [ValidateSet('preflight', 'visibility', 'pages', 'workflows', 'watch', 'release', 'online', 'stranger', 'all')]
  [string[]]$Step = @(),
  [string]$Repo = 'joslat/Constellate',
  [string]$Tag = 'v0.1.0',
  [switch]$AcceptOpenNotices,
  [switch]$SkipCheck
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$owner, $name = $Repo -split '/'
$site = "https://$owner.github.io/$name/"
$order = 'preflight', 'visibility', 'pages', 'workflows', 'watch', 'release', 'online', 'stranger'
# The hand-started workflows S0, M2 and S5 need, with the inputs each takes.
$workflows = @(
  @{ File = 'keyless-checks.yml'; Inputs = @('system=all'); Why = 'S0: the keyless checks on Linux, Windows and macOS' },
  @{ File = 'ci.yml'; Inputs = @('system=all'); Why = 'S0: every test project on three systems' },
  @{ File = 'macos-app.yml'; Inputs = @(); Why = 'M2: the desktop app built, tested and bundled on macOS' },
  @{ File = 'app-window.yml'; Inputs = @(); Why = 'S5: a picture of the app''s window on macOS and Linux' }
)

function Say([string]$t) { "{0:HH:mm:ss} {1}" -f (Get-Date), $t }
function Fail([string]$t) { throw "Stopped: $t" }
$ghExe = (Get-Command gh -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
function Gh { $out = & $ghExe @args 2>&1; [pscustomobject]@{ Ok = ($LASTEXITCODE -eq 0); Text = ($out -join "`n") } }
function Get-Visibility { $r = Gh repo view $Repo --json visibility --jq .visibility; if ($r.Ok) { $r.Text.Trim() } else { 'unknown' } }
function Get-Pages { $r = Gh api "repos/$Repo/pages"; if ($r.Ok) { $r.Text | ConvertFrom-Json } else { $null } }
function Test-Anonymous([string]$Url) {
  try { $r = Invoke-WebRequest -Uri $Url -MaximumRedirection 5 -TimeoutSec 30 -SkipHttpErrorCheck -Headers @{ 'Cache-Control' = 'no-cache' }; [int]$r.StatusCode }
  catch { 0 }
}

function Show-State {
  Say 'Where things stand (nothing is changed)'
  "  repository   $Repo is $(Get-Visibility)"
  $p = Get-Pages
  "  Pages        $(if ($p) { "on: $($p.source.branch):$($p.source.path), $($p.status), $($p.html_url)$(if ($p.cname) { ", custom domain $($p.cname)" })" } else { 'off' })"
  foreach ($w in $workflows + @(@{ File = 'release.yml' })) {
    $r = Gh run list --repo $Repo --workflow $w.File --limit 1 --json status,conclusion,createdAt,headSha --jq '.[0] | "\(.status) \(.conclusion) \(.createdAt) \(.headSha[0:7])"'
    "  {0,-18} last run: {1}" -f $w.File, $(if ($r.Ok -and $r.Text.Trim()) { $r.Text.Trim() } else { 'none' })
  }
  $t = git -C $root tag --list $Tag
  "  tag          $Tag $(if ($t) { 'exists here' } else { 'not made yet' })"
  ''
  Say 'The steps, in order (run one with -Go -Step <name>)'
  '  preflight   main is clean and equal to GitHub''s main; nothing private is tracked; the numbers check passes offline'
  "  visibility  gh repo edit $Repo --visibility public"
  "  pages       Pages from main:/docs, then wait for the first build ($site)"
  foreach ($w in $workflows) { "  workflows   gh workflow run $($w.File) --ref main $(($w.Inputs | ForEach-Object { "-f $_" }) -join ' ')   ($($w.Why))" }
  '  watch       wait for those runs, print how each ended, and the failed steps of any that failed'
  "  release     tag main as $Tag, push the tag, gh workflow run release.yml -f tag=$Tag$(if ($AcceptOpenNotices) { ' -f accept-open-notices=true' })"
  '  online      tools/submission/Test-Submission.ps1 -Online'
  "  stranger    logged-out requests: the repository, the README, $site, the explorer"
}

function Step-Preflight {
  Say 'preflight'
  if (-not (Gh auth status).Ok) { Fail 'gh is not signed in' }
  Push-Location $root
  try {
    if ((git rev-parse --abbrev-ref HEAD) -ne 'main') { Fail 'this checkout is not on main' }
    if (@(git status --short --untracked-files=no).Count) { Fail 'main has uncommitted changes' }
    git fetch --quiet origin
    $local = git rev-parse main; $remote = git rev-parse origin/main
    if ($local -ne $remote) { Fail "main ($($local.Substring(0, 7))) is not GitHub's main ($($remote.Substring(0, 7))): push first" }
    "  main is GitHub's main at $($local.Substring(0, 7))"
    $private = @(git ls-files | Where-Object { $_ -match '(^|/)\.relate/|references\.local\.md$|\.env$|\.pfx$|\.pem$|\.key$|(^|/)secrets?\.' })
    if ($private.Count) { Fail "tracked files that must stay private: $($private -join ', ')" }
    '  nothing private is tracked (.relate/, references.local.md, keys, .env)'
    if ($SkipCheck) { '  the numbers check was skipped (-SkipCheck)' }
    else {
      if (-not $env:CONSTELLATE_RELATE_BINARY) { $env:CONSTELLATE_RELATE_BINARY = Join-Path $root 'tools\relate\bin\relate-windows-amd64.exe' }
      $out = pwsh -NoProfile -File (Join-Path $root 'tools\submission\Test-Submission.ps1') 2>&1
      $code = $LASTEXITCODE
      $out | Select-Object -Last 3 | ForEach-Object { "  $_" }
      if ($code -ne 0) { Fail 'the numbers check failed offline' }
    }
  } finally { Pop-Location }
}

function Step-Visibility {
  Say 'visibility'
  if ((Get-Visibility) -eq 'PUBLIC') { '  already public'; return }
  $r = Gh repo edit $Repo --visibility public --accept-visibility-change-consequences
  if (-not $r.Ok) { Fail "gh repo edit: $($r.Text)" }
  "  $Repo is $(Get-Visibility)"
}

function Step-Pages {
  Say 'pages'
  if ((Get-Visibility) -ne 'PUBLIC') { Fail 'the repository is not public yet: run the visibility step first' }
  $p = Get-Pages
  if (-not $p) {
    $r = Gh api -X POST "repos/$Repo/pages" -f build_type=legacy -f 'source[branch]=main' -f 'source[path]=/docs'
    if (-not $r.Ok) { Fail "switching Pages on: $($r.Text)" }
    '  Pages switched on from main:/docs'
  } elseif ($p.source.branch -ne 'main' -or $p.source.path -ne '/docs') {
    $r = Gh api -X PUT "repos/$Repo/pages" -f build_type=legacy -f 'source[branch]=main' -f 'source[path]=/docs'
    if (-not $r.Ok) { Fail "setting the Pages source: $($r.Text)" }
    '  Pages source set to main:/docs'
  } else { '  Pages already on from main:/docs' }
  $until = (Get-Date).AddMinutes(10)
  do {
    Start-Sleep 15
    $b = Gh api "repos/$Repo/pages/builds/latest" --jq '.status'
    "  build: $($b.Text.Trim())"
  } while ((Get-Date) -lt $until -and $b.Text.Trim() -notin 'built', 'errored')
  if ($b.Text.Trim() -ne 'built') { Fail "the Pages build ended as '$($b.Text.Trim())'" }
  "  $site answers $(Test-Anonymous $site)"
}

function Step-Workflows {
  Say 'workflows'
  if ((Get-Visibility) -ne 'PUBLIC') { Fail 'the repository is not public: the runs would spend paid minutes' }
  foreach ($w in $workflows) {
    $a = @('workflow', 'run', $w.File, '--repo', $Repo, '--ref', 'main'); foreach ($i in $w.Inputs) { $a += @('-f', $i) }
    $r = Gh @a
    if (-not $r.Ok) { Fail "starting $($w.File): $($r.Text)" }
    "  started $($w.File)   $($w.Why)"
    Start-Sleep 2
  }
}

function Step-Watch {
  Say 'watch'
  $files = @($workflows | ForEach-Object { $_.File }) + 'release.yml'
  $until = (Get-Date).AddMinutes(90); $bad = 0
  foreach ($f in $files) {
    do {
      $r = Gh run list --repo $Repo --workflow $f --limit 1 --json databaseId,status,conclusion,url
      $run = if ($r.Ok -and $r.Text.Trim() -ne '[]') { ($r.Text | ConvertFrom-Json)[0] } else { $null }
      if (-not $run) { "  {0,-18} no run" -f $f; break }
      if ($run.status -ne 'completed') { Start-Sleep 30 }
    } while ($run.status -ne 'completed' -and (Get-Date) -lt $until)
    if (-not $run) { continue }
    "  {0,-18} {1} {2}  {3}" -f $f, $run.status, $run.conclusion, $run.url
    if ($run.status -eq 'completed' -and $run.conclusion -ne 'success') {
      $bad++
      (Gh run view $run.databaseId --repo $Repo --log-failed).Text -split "`n" | Select-Object -Last 15 | ForEach-Object { "      $_" }
    }
  }
  if ($bad) { Fail "$bad workflow run(s) did not succeed" }
}

function Step-Release {
  Say "release $Tag"
  if ((Get-Visibility) -ne 'PUBLIC') { Fail 'the repository is not public: the release would spend paid minutes' }
  Push-Location $root
  try {
    # Item 4 of the notice review leaves the open list in the commit that is tagged for the first release, as the owner
    # agreed on 8 December (docs/reviews/2026-12-08-release-notices.md, "Closing an item"). Rehearsed on 9 December
    # from a throwaway commit: the Windows download said ReleaseReady True and its check PASSED; the helpers' checks
    # passed in a Linux container (161 passed, 0 failed).
    $notices = Join-Path $root 'tools\release\ReplayKit.Notices.ps1'
    $sentence = "    'Frozen release qualification and redistribution review are pending.'"
    $text = [IO.File]::ReadAllText($notices)
    if ($text.Contains($sentence) -and -not $AcceptOpenNotices) {
      if (git tag --list $Tag) { Fail "$Tag exists but its commit still lists item 4 as open: delete the tag or pass -AcceptOpenNotices" }
      $enc = [Text.UTF8Encoding]::new($false)
      [IO.File]::WriteAllText($notices, $text.Replace("$sentence`r`n", '').Replace("$sentence`n", ''), $enc)
      $review = Join-Path $root 'docs\reviews\2026-12-08-release-notices.md'
      $r = [IO.File]::ReadAllText($review)
      $mark = "Item 4 is closed in the commit that is tagged for the first release:"
      if (-not $r.Contains($mark)) { Fail 'the review''s "Closing an item" section has changed: close item 4 by hand' }
      $r = $r.Replace($mark, "Decided by the owner on 8 December 2026 (""agree"" to the recommendation: close it with the release run), and closed in the commit tagged ``$Tag`` on $(Get-Date -Format 'd MMMM yyyy'), after the Windows download's check passed again from that commit.`n`n$mark")
      [IO.File]::WriteAllText($review, $r, $enc)
      . (Join-Path $root 'tools\release\ReplayKit.Notices.ps1')
      if (@(Get-ReplayKitOpenNotices -ReplayOnly).Count) { Fail 'the open notices are not empty after closing item 4' }
      git add -- tools/release/ReplayKit.Notices.ps1 docs/reviews/2026-12-08-release-notices.md
      git commit --quiet -m "Release ${Tag}: item 4 of the notice review closed in the commit that is tagged, as the owner decided on 8 December`n`nCo-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
      if ($LASTEXITCODE) { Fail 'committing the closed notice item failed' }
      "  item 4 closed in $(git rev-parse --short HEAD)"
      if (-not $SkipCheck) {
        $out = Join-Path ([IO.Path]::GetTempPath()) "constellate-release-$Tag"; $chk = "$out-check"
        Remove-Item -Recurse -Force $out, $chk -ErrorAction SilentlyContinue
        $b = pwsh -NoProfile -File (Join-Path $root 'tools\release\New-Bundle.ps1') -RuntimeIdentifier win-x64 -OutputDirectory $out 2>&1
        if (-not ($b -match 'ReleaseReady\s*:\s*True')) { $b | Select-Object -Last 8 | ForEach-Object { "    $_" }; Fail 'the Windows download is not ReleaseReady: nothing pushed' }
        $c = pwsh -NoProfile -File (Join-Path $root 'tools\release\Test-Bundle.ps1') -Archive (Join-Path $out 'Constellate-win-x64.zip') -Directory $chk 2>&1
        "  $(@($c)[-1])"
        if (-not ("$c" -match 'PASSED')) { Fail 'the Windows download''s check did not pass: nothing pushed' }
      }
      git push --quiet origin main
      if ($LASTEXITCODE) { Fail 'pushing main failed' }
      '  pushed main'
    }
    if (-not (git tag --list $Tag)) {
      git tag -a $Tag -m "Constellate $Tag, the downloads for the Relate by Neo4j hackathon" main
      "  tagged main as $Tag"
    }
    git push --quiet origin $Tag
    "  pushed $Tag"
  } finally { Pop-Location }
  $a = @('workflow', 'run', 'release.yml', '--repo', $Repo, '--ref', 'main', '-f', "tag=$Tag")
  if ($AcceptOpenNotices) { $a += @('-f', 'accept-open-notices=true') }
  $r = Gh @a
  if (-not $r.Ok) { Fail "starting release.yml: $($r.Text)" }
  '  started release.yml; run the watch step to wait for it'
}

function Step-Online {
  Say 'online'
  if (-not $env:CONSTELLATE_RELATE_BINARY) { $env:CONSTELLATE_RELATE_BINARY = Join-Path $root 'tools\relate\bin\relate-windows-amd64.exe' }
  $out = pwsh -NoProfile -File (Join-Path $root 'tools\submission\Test-Submission.ps1') -Online 2>&1
  $code = $LASTEXITCODE
  $out | Select-Object -Last 4 | ForEach-Object { "  $_" }
  if ($code -ne 0) { Fail 'the numbers check failed online' }
}

function Step-Stranger {
  Say 'stranger (no sign-in, no cookies)'
  $urls = "https://github.com/$Repo", "https://raw.githubusercontent.com/$Repo/main/README.md", $site, "${site}explore/", "${site}explore/?repo=relate"
  $bad = 0
  foreach ($u in $urls) { $c = Test-Anonymous $u; if ($c -ne 200) { $bad++ }; "  {0}  {1}" -f $c, $u }
  if ($bad) { Fail "$bad address(es) did not answer 200 to a stranger" }
}

if (-not $Go) {
  Show-State
  ''
  'Nothing was changed. Publishing is the owner''s decision: run with -Go -Step <names> after their go.'
  return
}
if (-not $Step.Count) { Fail 'name the steps to run with -Step (or -Step all)' }
$run = if ($Step -contains 'all') { $order } else { $order | Where-Object { $Step -contains $_ } }
foreach ($s in $run) { & "Step-$s" }
Say "done: $($run -join ', ')"
