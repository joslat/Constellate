<#
.SYNOPSIS
  Task S0b of the submission plan (strategy/submission-plan.json, private): move the docs site's links from the GitHub Pages address to
  getconstellate.dev, once the owner's Cloudflare records are in.

.DESCRIPTION
  With no switch it changes nothing: it checks the domain's DNS and HTTPS, shows Pages' custom-domain state, and
  lists every link it would rewrite, file by file, with the new text.

    pwsh tools/submission/Switch-Domain.ps1                       # the checks and the list, nothing changes
    pwsh tools/submission/Switch-Domain.ps1 -SetPagesDomain       # Pages' custom domain, then HTTPS enforced when the certificate is issued
    pwsh tools/submission/Switch-Domain.ps1 -Apply                # rewrites the links (stops if the domain does not answer over HTTPS)
    pwsh tools/submission/Switch-Domain.ps1 -Apply -Extra D:\RelateHackathon\constellate-video   # also the video kit's text files

  -Apply leaves the commit to the operator: stamp progress, run the numbers check, commit, push. Review records under
  docs/reviews keep the address they were written with: they record what was true on their day.
#>
param(
  [switch]$SetPagesDomain,
  [switch]$Apply,
  [switch]$Force,
  [string[]]$Extra = @(),
  [string]$Repo = 'joslat/Constellate',
  [string]$Domain = 'getconstellate.dev'
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$owner, $name = $Repo -split '/'
$old = "$owner.github.io/$name"
$pattern = '(https?://)?' + [regex]::Escape($old)
$githubA = '185.199.108.153', '185.199.109.153', '185.199.110.153', '185.199.111.153'
$keep = '^docs/reviews/|^\.relate/|^docs/execution-plan\.md$|^docs/submission-plan\.json$'
function Say([string]$t) { "{0:HH:mm:ss} {1}" -f (Get-Date), $t }
function Get-Status([string]$Url, [int]$Redirects = 5) {
  try {
    $r = Invoke-WebRequest -Uri $Url -MaximumRedirection $Redirects -TimeoutSec 30 -SkipHttpErrorCheck -ErrorAction Stop
    [pscustomobject]@{ Code = [int]$r.StatusCode; Location = "$($r.Headers.Location)" }
  } catch { [pscustomobject]@{ Code = 0; Location = $_.Exception.Message } }
}
# A line that speaks of the switch itself (task S0b) keeps the old address: it says what is replaced.
function New-Line([string]$t) { if ($t -match 'S0b') { $t } else { New-Text $t } }
function New-Text([string]$t) { [regex]::Replace($t, $pattern, { param($m) if ($m.Groups[1].Success) { "https://$Domain" } else { $Domain } }) }

# 1. The domain: DNS at GitHub, HTTPS answering.
Say "the domain $Domain"
$a = @(try { Resolve-DnsName $Domain -Type A -DnsOnly -ErrorAction Stop | Where-Object Type -eq 'A' | ForEach-Object IPAddress } catch { })
$dnsOk = $a.Count -gt 0 -and @($a | Where-Object { $_ -notin $githubA }).Count -eq 0
"  A records: $(if ($a.Count) { $a -join ', ' } else { 'none' }) $(if ($dnsOk) { '(GitHub Pages)' } else { '(not GitHub Pages yet)' })"
$www = @(try { Resolve-DnsName "www.$Domain" -Type CNAME -DnsOnly -ErrorAction Stop | Where-Object Type -eq 'CNAME' | ForEach-Object NameHost } catch { })
"  www: $(if ($www.Count) { $www -join ', ' } else { 'no CNAME' })"
$https = Get-Status "https://$Domain/"
"  https://$Domain/ answers $($https.Code)"

# 2. Pages' custom domain and HTTPS.
$pages = try { gh api "repos/$Repo/pages" 2>$null | ConvertFrom-Json } catch { $null }
if ($pages) { "  Pages: custom domain $(if ($pages.cname) { $pages.cname } else { 'none' }), certificate $(if ($pages.https_certificate) { $pages.https_certificate.state } else { 'none' }), HTTPS enforced $($pages.https_enforced)" }
else { '  Pages: off or not visible (S0 comes first)' }

if ($SetPagesDomain) {
  if (-not $pages) { throw 'Pages is off: run tools/submission/Go-Public.ps1 -Go -Step visibility,pages first' }
  if (-not $dnsOk -and -not $Force) { throw "the A records of $Domain do not point at GitHub Pages yet (add them in Cloudflare, DNS only, or pass -Force)" }
  if ($pages.cname -ne $Domain) {
    gh api -X PUT "repos/$Repo/pages" -f "cname=$Domain" | Out-Null
    if ($LASTEXITCODE) { throw 'setting the custom domain failed' }
    "  Pages custom domain set to $Domain"
  }
  $until = (Get-Date).AddMinutes(30)
  do {
    Start-Sleep 30
    $pages = gh api "repos/$Repo/pages" | ConvertFrom-Json
    "  certificate: $(if ($pages.https_certificate) { $pages.https_certificate.state } else { 'not requested yet' })"
  } while ((Get-Date) -lt $until -and "$($pages.https_certificate.state)" -ne 'approved')
  if ("$($pages.https_certificate.state)" -eq 'approved' -and -not $pages.https_enforced) {
    gh api -X PUT "repos/$Repo/pages" -F https_enforced=true | Out-Null
    '  HTTPS enforced'
  } elseif ("$($pages.https_certificate.state)" -ne 'approved') { '  the certificate is not issued yet: run -SetPagesDomain again later (it can take up to an hour)' }
  git -C $root fetch --quiet origin
  if (git -C $root ls-tree --name-only origin/main docs/CNAME) { '  GitHub committed docs/CNAME: pull main before the next commit (git pull --ff-only)' }
  $https = Get-Status "https://$Domain/"
  "  https://$Domain/ answers $($https.Code)"
}

# 3. The links.
Say "links to $old"
$hits = [ordered]@{}
Push-Location $root
try {
  foreach ($f in @(git grep -l -E ([regex]::Escape($old)) 2>$null)) {
    if ($f -match $keep) { "  kept as written (a record of its day): $f"; continue }
    $hits[(Join-Path $root $f)] = $f
  }
} finally { Pop-Location }
foreach ($dir in $Extra) {
  Get-ChildItem -LiteralPath $dir -Recurse -File -Include *.md, *.html, *.txt, *.json, *.srt, *.vtt -ErrorAction SilentlyContinue |
    Where-Object { (Get-Content -LiteralPath $_.FullName -Raw -ErrorAction SilentlyContinue) -match [regex]::Escape($old) } |
    ForEach-Object { $hits[$_.FullName] = $_.FullName }
}
$count = 0
foreach ($path in $hits.Keys) {
  $lines = Get-Content -LiteralPath $path
  for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match 'S0b') { "  {0}:{1}  kept: the line speaks of the switch itself" -f $hits[$path], ($i + 1); continue }
    foreach ($m in [regex]::Matches($lines[$i], $pattern + '[^\s)"''<>`\]]*')) { $count++; "  {0}:{1}  {2}  ->  {3}" -f $hits[$path], ($i + 1), $m.Value, (New-Text $m.Value) }
  }
}
"  $count link(s) in $($hits.Count) file(s)"

if (-not $Apply) { ''; 'Nothing was changed. Run with -Apply once https://' + $Domain + '/ answers 200.'; return }
if ($https.Code -ne 200 -and -not $Force) { throw "https://$Domain/ answers $($https.Code), not 200: the links stay as they are (pass -Force to rewrite anyway)" }
$enc = [Text.UTF8Encoding]::new($false)
foreach ($path in $hits.Keys) {
  $t = [IO.File]::ReadAllText($path)
  $n = ($t -split '(?<=\n)' | ForEach-Object { New-Line $_ }) -join ''
  if ($n -ne $t) { [IO.File]::WriteAllText($path, $n, $enc); "  rewritten: $($hits[$path])" }
}
# 4. The old address still reaches the site (GitHub redirects a project site to its custom domain).
foreach ($u in "https://$old/", "https://$old/explore/?repo=relate") {
  $r = Get-Status $u 0
  "  {0} answers {1}{2}" -f $u, $r.Code, $(if ($r.Location) { " -> $($r.Location)" })
}
'Next: pwsh tools/progress/Update-Progress.ps1 -Stamp; the numbers check; commit; push.'
