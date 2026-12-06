# Public source preflight and judge replay

3 December 2026. Candidate `2d442a4c50f1e15318e1d732609537d430f3832e`.
This is a local qualification check before the frozen recording and public
submission steps. The exact approved public content still needs a review.

## README verification on Windows

`git archive` exported all 1,084 tracked files. Its tar SHA-256 was
`DB3C0E246377EF6CA829FF845F1939958FF85969B674CF8523D8041AC083CFA3`.
The archive contained no `.git` directory or local `.relate` state. Both
README commands ran from a fresh extraction on this Windows SDK host with
provider credential variables cleared in the run process. The first command
downloaded Relate 1.0.1 and passed its pinned Windows SHA-256 check:
`08F3E1BA00737C4600B73605AD8FA576B5EEE7706BB03DD33E05D9276836AE4A`.

```powershell
pwsh -File ./demo/replay.ps1 -Verify -Moment Passing
pwsh -File ./demo/replay.ps1 -Recording ./demo/recordings/first-live-claude/manifest.json -Verify -Moment Passing
```

| Route | Applied | Result | Earlier-rule roles |
|---|---:|---|---|
| Authored design preview | 21 | 24 rows, none missing, exact sentence | Implementer |
| Curated live recording | 22 | 24 rows, none missing, exact sentence | Importer and Proposer |

Both commands exited 0 with empty stderr, no UI initialization, and their
owned Relate children absent after exit. The host had .NET and an existing
package cache. An anonymous public clone, the default desktop launch, a
fresh person's install and further native platforms still need their own
checks. No model ran.

## Direct Relate proof from the README replays

After the two source replays shut down, each of their closed stores was
cloned to a separate `.rl` and queried with the downloaded pinned Relate.
Run these commands from the extracted source root with `$recordedDataPath`
set to the recorded replay's reported `DataPath` and a fresh destination.

```powershell
$relate = './tools/relate/bin/relate-windows-amd64.exe'
& $relate clone $recordedDataPath './checkpoint-proof.rl'
& $relate query (Get-Content './demo/checkpoint-proof.cypher' -Raw) --database './checkpoint-proof.rl' --read-only --jsonl --no-agent-mode --timeout 15s
```

Both clones and queries exited 0. The authored preview returned zero
rows, as expected for the direct proof. The curated recording returned
one row that matched the relocated kit's query output byte for byte. It
reported 23 of 24 rows with row 17 missing before the fix, 24 of 24
afterward, the exact approved sentence, the earlier Importer and Proposer
deliveries, the Fixer delivery, and the separate Control. Both snapshot
hashes and both five-file source store inventories stayed unchanged.

| Snapshot | SHA-256 |
|---|---|
| Authored preview | `E59BA9EB6879FD00C9B6AE3C99EFB4976846751535808207210A0908900D6A71` |
| Curated recording | `9160A101D329DE787E3B4675EFB87DD42EFE247F4AF28FFBE329FE087BC5D58B` |

The query SHA-256 was `023A18CDA69DAAD9064F1E97CD27D40793F0EA773FA6E91947EB842DC761028B`.
The independent review accepted this Windows rehearsal route. The final
H4 snapshot and H6 fresh-person replay remain open. Receipts are under
`.relate/public-release-audit-20261203/04-source-proof`.

## Repository and credential review

The existing GitHub repository is private. The public surface inventory
found 30 remote branch tips, with 13 outside the proposed main's ancestry.
The remote reported no tags, pull requests, pull refs or note refs. The
candidate has 818 reachable commits. The candidate and all remote branch
tips together have 831. One commit repeats its parent's tree, so the Git
patch scanner reported 830 commits with changes.

Gitleaks 8.30.1 ran locally against the complete selected Git history and
a fresh extraction of the candidate archive, with redacted output and
decoding enabled. Both scans returned exit 1 with the same three alerts.
Review identified a C# file-sharing expression, a documented source
SHA-256, and a fixed authentication pair for a temporary lab fixture.
The lab's client uses that pair against loopback. Review whether to include
the fixture in the public copy. The tested scopes yielded no confirmed
production credential.
[Gitleaks scanner documentation](https://github.com/gitleaks/gitleaks#usage)

The filename inventory found no tracked local runtime folder, private
recording filename, database, or captured video in the candidate. The
only flagged archive is the pinned Relate dependency notice ZIP. It matched
its recorded SHA-256 and contains 421 entries.
Nine tracked files matched the Windows profile-path pattern and 95 matched
the developer checkout-path pattern. The candidate history also contains
two distinct non-noreply author or committer addresses. These are separate
publication decisions from credential scanning.

Select and review the exact public history and content before publication.
The existing remote's extra branch histories would be visible if the whole
repository became public. The public README also needs the live provider,
model, and key-entry instructions from the runbook, plus the final snapshot
and replay links. Complete that after the frozen recording and scope review.
[Submission runbook](../tracks/H-demo-and-submission.md#submission-readiness-on-4-december)

Raw receipts, the scanner asset verification and the private inventory are
under `.relate/public-release-audit-20261203`. Independent reviews checked
the replay and history scopes. Visibility, the `relate` topic, final
redistribution review and submission remain open.

## Refresh on the current Windows rehearsal source

The fresh 1,095-file archive of `17e39c1723fcb9f01d1027a38bcc53d8b8af3a63`
has SHA-256 `FB48D22A1AED90EAAD1F0097CD38E716D56F9406ACC97A5549E6AD98E6C96243`.
On the same Windows SDK host both README commands again exited 0 with
empty stderr, the pinned Relate binary and no model keys in the process.
The authored preview applied 21 events and the curated recorded replay 22.
Both reached 24 rows and the exact approval sentence. The recorded result
kept the Importer and Proposer as the earlier-rule recipients. Both owned
Relate children were absent after exit.

The direct query again returned zero rows for the authored clone and one
byte-matching checkpoint proof row for the curated clone. The two
snapshot hashes and source store inventories stayed unchanged. The
recorded snapshot SHA-256 for this local rehearsal is
`18274700EE0F7858A7C6546B55085893B8A8E251347BF38FEDB8EB4F7162187D`.

The current read-only remote inventory has 30 branch tips and zero tags.
Thirteen tips remain outside the candidate's ancestry. The candidate has
825 reachable commits and the union has 838. The redacted history scan
checked 837 commits with changes. The history and extracted source scans
both returned exit 1 with the same three alerts documented above. The
findings match after normalizing the extraction path, and their three
source files are byte-for-byte unchanged in Git. No production credential
was confirmed in the scanned scopes. This check used the existing private
remote and fresh local archive. Exact public scope, final snapshot and
fresh-person replay remain open. Receipts are under
`.relate/public-release-current-20261203`.

## Refresh after the Windows keyboard and retention checks

The 1,095-file archive of `d39254d9f57f2649a1e2a2cea5afac4b53993911`
has SHA-256 `20D89FD30FB39FF133BCF59A4C4EF3C9956C9927E26F8DBCBEF1AA2AAD1147D7`.
The first clean extraction failed at the authored command before the App
started. CSC reported a locked compile output for `Constellate.Contracts`
and the command exited 1. The recorded command was never reached. The
lock owner is unverified and the first receipt is retained.

A second clean extraction of the byte-identical archive on the same
Windows SDK host passed both README routes with equivalent named
arguments, exit 0, empty stderr and no UI. The authored preview applied
21 events. The curated recorded replay applied 22. Both verified 24
rows, no missing rows and the exact approval sentence. The recorded
route kept Importer and Proposer separate from Control. Relate had
exited after both commands.

The read-only Relate queries returned zero authored proof rows and one
recorded proof row. The recorded output matched the current package
byte for byte. Both independent reviewers checked the replay, input
hashes and proof scope. The recorded local rehearsal snapshot SHA-256
is `6C2D62EBACDAC81D071368DAFF411D34248C4FB0E53C441BCFEAA447FEA09E0D`.
Both source store inventories and both snapshot hashes stayed unchanged.

The inventory again found 30 remote heads, 13 outside candidate ancestry,
and zero tags. The candidate has 830 reachable commits and the union has
843. The redacted Git scan examined 842 commits with changes. Both scans
exited 1 and matched the
same three reviewed alerts. The three matching source files are unchanged.
No production credential was confirmed in these scopes. The existing
Windows SDK host was used. The fresh-person check, final H4 snapshot and
public history decision remain open. Private receipts are under
`.relate/public-release-keyboard-20261203`.

## Verified walkthrough from a fresh tracked archive

The 1,104-file archive of `8288c4d29c6d5234f87a611caef2909b18c1bb7c`
has SHA-256 `5575EC973F9A68C9F39F1AD11426267B2539B70186FFA14657EF0EF6F9913D8B`.
The new extraction started without Git metadata, private history or a
prepared viewer. The run used the PowerShell setup and clone/query
blocks from the tracked walkthrough. It used the extraction directory,
the documented console replay flag and the actual reported store path.
The isolated Windows build passed with zero warnings and errors.

The recorded route applied 22 events and the authored route applied 21.
Both exited 0 without UI or model execution and stopped their owned
Relate child. The read-only snapshot query returned one row matching
the previously verified recorded values. The snapshot SHA-256 remained
`9D16464A7CC4A1DBC230FF948C162428C31FE3BE60C98E0ED7E1DABBF5A4B9D5`
before and after the query.

The same archive's redacted Gitleaks tree scan returned the three
previously reviewed locations. The history scan of the seven commits
since `d39254d` returned zero new alerts. The scanner reused the verified
8.30.1 binary. The fresh-person run, final publishable history and
frozen snapshot retain their separate gates. Private receipts are in
`.relate/public-walkthrough-20261203`.

## Source publication boundary on the lifecycle candidate

The 1,107-file `ae4e8df10fcb5c40baf07f4cf8fa91bc8582572f` archive has
SHA-256 `75B2E32C20176CC2AF756ACD8834810F2E14743A6064E0C9F2378825E6F3DBAC`.
Its extracted file inventory matched the pinned Git tree. The archive
contained no local runtime folder, Git metadata, machine reference file,
Relate database or captured video. The reused, digest-verified Gitleaks
8.30.1 scanner returned exit 0 with no alerts over the five commits since
`8288c4d`. Its redacted exact-tree scan returned exit 1 with the three
previously reviewed alerts at the same source locations. The new native
Timeline image is the separately reviewed fixture capture from the live
lifecycle check. Raw traces and the source workspace stayed private.
[Lifecycle evidence](2026-12-03-live-workspace-lifecycle.md)

```powershell
pwsh -NoProfile -File .relate/public-scope-20261203/Verify-PublicCandidate.ps1
```

The command exited 0 after comparing the tree alerts with the reviewed
baseline. The raw redacted scanner logs, archive and SHA-256 receipts are
in `.relate/public-scope-20261203`. No new fresh-person replay, remote
inventory, publication or package-rights decision ran in this check.

The official contest rules require a runnable public GitHub repository with
the GitHub topic `relate`, access through judging and the winner announcement, setup steps,
a demo, and tool disclosures. They do not require exposing the development
repository's private branch history. A separate public repository with an
approved source snapshot would keep the unrelated branch histories out of
the submission. This is a proposed publication boundary. Confirm the selected
source tree, reusable code and asset rights, judge setup and provenance after
the frozen run. The source credential review supplies evidence only for that
source scope. Both independent reviews retain the separate publication,
fresh-person and distribution gates.
[Devpost official rules, sections 3 and 4](https://relate.devpost.com/rules)

## Rehearsed a standalone public source history

A fresh local clone opened a Git bundle with one parentless commit,
`7d57e36f437501e772fca2f0cd3dc8e12f89d06a`. Its tree was exactly
`95165ac03d15b081ab27772cb038d2c8c5c49e04` from the reviewed private
checkout at `edfe1554aa3fd4f8435a12eb27e793fdce27cea9`. Product, tests,
fixture, public demo and build inputs matched the qualified Windows
source at `48220c1`. The clone verified all 1,135 tracked blob bytes and
all 1,211 objects. The bundle contained just the proposed main ref, and the
clone resolved every object with its own copy. Git integrity checks passed.

```powershell
python .relate/publication-boundary-20261203-verified/rehearse_public_source.py
```

The redacted scans of the complete source tree and single-commit history
matched the same three reviewed locations, with identical source blobs and
zero new alerts. The bundle SHA-256 is
`E2945E95CCC7EB3B99AF56CDD40382B77D89767357CB97F2A7DD3C6AB20B2F84`.
The raw Git, scanner and inventory receipts are in
`.relate/publication-boundary-20261203-verified`. The earlier attempt is
also retained. Git could not resolve its alternate object path because
the Windows writer added CRLF to that file. The verified run used LF.

## 4 December keyless source launcher check

The original README command failed on Windows when the process inherited
a `CopilotCliBinaryPath` pointing to a missing local file. The build
attempted to register that override in the Budget and Recorder projects
despite `CopilotSkipCliDownload=true`. The keyless source launcher now
clears that MSBuild property for its own build. The Windows walkthrough's
separate build command uses the same setting.

```powershell
pwsh -File ./demo/replay.ps1 -Recording ./demo/recordings/first-live-claude/manifest.json -Verify -Moment Passing
pwsh -File ./demo/replay.ps1 -Verify -Moment Passing
```

Both commands passed on Windows and Linux with the updated launcher in
fresh source exports. The recorded route used a missing inherited path and
the authored route used an existing one. They returned 22 and 21 events
respectively and 24 passing rows, retained the exact approved sentence,
and confirmed that both owned Relate children exited. Neither build staged
a Copilot CLI. The terminal-only version of the updated Windows walkthrough
also passed with the stale path, returning the 22 recorded events.

The Windows receipts are under `.relate/judge-source-launch-20261204` and
the Linux receipts are under `.relate/native-linux-0449c16-20261204`.
Two independent reviews checked the launcher and release scope. These were
keyless source runs. The release repository, frozen recording and actual
fresh-person walkthrough retain their own acceptance gates.

This rehearses the separate public source repository option locally.
Use the selected frozen source and reviewed final additions when the
publication decision is made. Asset and dependency distribution rights,
the H4 snapshot, the H6 fresh-person run and public repository access
remain separate release gates.

## Native Linux source replay without the Copilot CLI download

On a fresh Linux x64 checkout of `b9d7e19`, the ordinary source
replay commands built under `.relate/replay-build` with SDK 10.0.403.
The normal `bin/Release` output was unused. The replay build acquired
and verified pinned Relate 1.0.1. The build logs and resulting artifacts
contain no Copilot CLI download or executable. Both commands completed
without model execution.

```powershell
pwsh -NoProfile -File ./demo/replay.ps1 -Verify -Moment Passing
pwsh -NoProfile -File ./demo/replay.ps1 -Recording ./demo/recordings/first-live-claude/manifest.json -Verify -Moment Passing
```

| Source route | Exit | Applied events | Passing rows | Relate child |
|---|---|---|---|---|
| Authored design preview | 0 | 21 | 24 | Exited |
| Curated live recording | 0 | 22 | 24 | Exited |

Both reports attested that the UI was uninitialized and returned the
exact approved sentence. The recorded report preserved the Importer and
Proposer as stale recipients. The initial validator compared the Fixer's
opaque session identifier to the role name and stopped after both original
commands succeeded. The corrected validator retained their stdout and
matched the exact Fixer session from the recording.

The validator cloned the closed recorded store and ran the tracked
`demo/checkpoint-proof.cypher` query against the clone in read-only
mode. Its single row links the first 23 rows and missing row 17 to the
passing 24 rows, the Fixer delivery, the separate Control and the exact
approved sentence. The proof SHA-256 is
`4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE`.
The clone's SHA-256 stayed unchanged during the query. All receipts and
both validator logs are under `.relate/source-replay-keyless-20261203`.
Both reviewers accepted the exact source-replay evidence. The final
snapshot, binary packaging and fresh-person release check remain open.

## 4 December standalone judge clone with empty NuGet caches

A local bundle of current source `6a1c079` yielded a standalone clone in
a path with spaces. It had one parentless commit `a799f96`, the exact
source tree, 1,240 verified tracked files and 1,331 reachable objects.
Strict Git integrity verification passed. The bundle SHA-256 is
`FBDEECBA8AECE959E21BC5BE28904B6F9476A82BA71CE5C7765B49070EE9A79D`.
Redacted source-tree and bundle-history scans reproduced the three
reviewed alerts on unchanged blobs. They found zero new alerts.

Both README commands exited 0 on Windows SDK 10.0.403 with empty stderr
and the downloaded Relate 1.0.1 binary matching its pin. The clone started
with empty dedicated NuGet package and HTTP caches. All 11 project
restore manifests declared the new cache. The fresh cache contained 77
referenced package/version archives from NuGet.org across 70 package IDs.
Their raw SHA-512 records and NuGet content hashes matched their respective
cache and restore records. The host also advertised a Visual Studio
fallback directory. [NuGet package extraction](https://github.com/NuGet/NuGet.Client/blob/dev/src/NuGet.Core/NuGet.Packaging/PackageExtractor.cs)

| Source route | Events | Relate proof rows |
| --- | ---: | ---: |
| Curated recording | 22 | 1, byte-for-byte the prior proof |
| Authored design preview | 21 | 0 |

Both reported 24 passing rows and the exact approved sentence. Both owned
Relate children exited. The direct queries left the two `.rl` files
byte-identical. The recorded snapshot SHA-256 is
`FA9D3221E1F2E0B6151E10FD9D7BEC4E80084E41EB53B097C67E6220EDDFECBC`.
The recorded query reports 23 rows with row 17 missing before the fix and
24 rows with none missing afterward. No model or desktop window opened.

The README, walkthrough, overview and progress page resolved all 122
checked local links. Both independent reviews accepted the source and replay
scope. Receipts and the local bundle are in
`.relate/judge-source-current-20261204`. The human H6 trial, exact final
source and artifact selection, public access and publication remain open.

## 4 December profile and media publication review

The clean `65b6349` source has 1,240 tracked files. Gitleaks 8.30.1 scanned
the eight commits after the verified standalone `6a1c079` rehearsal with
redaction enabled. It exited 0 and reported zero new findings. The three
previously reviewed locations are in the same Git blobs.

The text inventory found nine files containing the current Windows
profile path, all byte-identical to the earlier candidate. Their exact
paths and line numbers are retained privately for the final source
review. The five email-like file matches are a GitHub SSH remote form,
a test fixture and three upstream notice files. The notice text belongs
to the publisher's disclosure. The tracked-tree check found no `.relate`
runtime directory, local reference file, `.rl` database or recorded video.

The metadata check decoded 80 tracked raster assets and matched their
bytes to Git. It read 78 PNGs, one animated GIF and an ICO. The decoder
reported zero recognized text metadata fields or EXIF tags. Windows OCR
recognized text in 74 PNGs and all 19 composited GIF frames. The configured
profile-path, checkout-path and email markers returned zero matches.
Visual inspection covered the four PNG graphics with no recognized text.

```powershell
python .relate/public-source-review-20261204/Inspect-PublicSurface.py
powershell -NoProfile -File .relate/public-source-review-20261204/Read-TrackedImageText.ps1
python .relate/public-source-review-20261204/Extract-GifFrames.py
powershell -NoProfile -File .relate/public-source-review-20261204/Read-TrackedImageText.ps1 -GifFrames
```

Two independent reviewers checked the redacted evidence and its scope.
The scan, image and location receipts are under
`.relate/public-source-review-20261204`. They describe this tracked
source. The private j11 recording and captures stay in the acceptance
workspace. Review the final public source set and any new media after
the frozen run.

## 4 December portable-profile source rehearsal

`f029577` replaced 17 Windows home-directory path occurrences in nine
tracked notes. Six PowerShell examples resolve their paths through the
environment. A test executed only those path expressions with a profile
containing spaces. All six returned a single path. Historical diagnostics
and quoted command records use a documented `<user-profile>` placeholder.
The private source still preserves the original versions.

The exact tree `725cb661160109616b6852eb1f268842dd612ee7` was rehearsed as
a local bundle with one parentless commit, `f7d1060`. All 1,242 checkout
files matched their Git blobs. The 1,335 reachable objects excluded all
nine superseded note blobs and both original private commits. A second
scan read all 1,242 files and found no Windows profile paths. The 80 media
files matched the earlier metadata and OCR inventory byte for byte.
Redacted Gitleaks tree and history scans reproduced the three existing
locations on unchanged blobs and found zero new alerts. The bundle
SHA-256 is `58B16FD167DCBE457829E4426B3D30925F645B6F3F5D2D33A8D36D207FFB2626`.

| Check | Observed result |
| --- | --- |
| `python .relate/public-profile-preflight-20261204/Build-JudgeBundle.py` | Exit 0. The exact tracked tree survived a fresh clone with spaces in its path. Git integrity, object reachability and prior-note absence passed. |
| `python .relate/public-profile-preflight-20261204/Verify-JudgeLinks.py` | Exit 0. The README, walkthrough, overview and progress tracker resolved all 122 checked local links. |
| `pwsh -NoProfile -File .relate/public-profile-preflight-20261204/Verify-JudgeSource.ps1` | Exit 0 on Windows SDK 10.0.403. Both README replays passed from the fresh clone with empty NuGet caches. The recorded route applied 22 events and returned one direct Relate proof row. The authored route applied 21 events. Both returned 24 rows and exact approval provenance. Both owned Relate processes exited. |
| `pwsh -NoProfile -File .relate/public-profile-preflight-20261204/Verify-RestoredPackages.ps1` | Exit 0. Eleven asset manifests used the fresh cache, and the verifier matched 77 NuGet.org archives to their restore metadata and cache hashes. |

Two independent reviewers accepted the profile substitutions and the
standalone tree evidence. The correctness reviewer also scanned all
checkout files directly. That scan closed a scope gap in the initial
private verifier, which now scans all file bytes without exclusions for
the profile pattern. Receipts are under
`.relate/public-profile-preflight-20261204`. No model or desktop window
ran. Final source selection, the fresh-person trial, public access and
submission remain open.

## 4 December current standalone judge source rehearsal

The clean `d88f7de` source tree `15d4a5e9a376a0ba161485b1e2edcfe7560f1144`
was rehearsed locally as the parentless commit `ed158e5`. The fresh
Windows clone in a path with spaces matched all 1,244 tracked files and
contained exactly 1,337 reachable objects, with no remote or object
alternate. The nine superseded private note blobs were absent. All 80
previously reviewed raster assets had identical Git blobs. Both redacted
scans reproduced the three unchanged findings and found zero new ones.
The private bundle SHA-256 is
`ECFCF7D6BF211634C9AD879C34184A0C563EAD19F748634772DC36DDE7FA7627`.

| Check | Observed result |
| --- | --- |
| `python .relate/judge-source-current-d88f7de-20261204/Build-JudgeBundle.py` | Exit 0. Bundle integrity, exact checkout, object reachability and prior-note absence passed. |
| `python .relate/judge-source-current-d88f7de-20261204/Verify-JudgeLinks.py` | All 166 local targets from the README and five judge-facing pages resolve. The check also resolved 56 linked headings and HTML anchors. The standalone tracker passed `Update-Progress.ps1 -Check`. |
| `pwsh -NoProfile -File .relate/judge-source-current-d88f7de-20261204/Verify-JudgeSource.ps1` | Both README commands exited 0 with fresh build outputs on Windows SDK 10.0.403 and the installed NuGet cache. The launcher acquired the pinned Relate binary and closed both owned Relate children. The recorded and authored routes returned 22 and 21 events respectively, 24 passing rows and the exact approval wording. |
| Read-only queries on each closed replay snapshot | The recorded query returned the same proof row as `f029577`, byte for byte. The authored query returned zero rows. Both snapshots kept their hashes. |

The recorded Windows proof output SHA-256 is
`7B813CA04F84981656BECEF21E0E99B84A1307600DCC960C1072291B552EE823`.
Package references and the SDK pin match the earlier empty-cache
rehearsal. The empty-cache result belongs to `f029577`. The local bundle
and receipts are under `.relate/judge-source-current-d88f7de-20261204`.
Both independent reviews accepted the local rehearsal. No model or desktop
window ran. Final source selection, inspection of the final live and
release assets, H6 and public delivery remain open.

## 4 December cold judge rehearsal after the Windows repairs

The clean `b42b243` source tree `77cc772ce2eacba96638339502bb8bd3319695e8`
survived a fresh Windows clone in a path with spaces. The bundle contains
one parentless rehearsal commit, `8f42d567`, with 1,250 tracked files and
1,343 reachable objects. Git integrity passed. The clone had no remote
or object alternate, and all nine superseded private note blobs were absent.
The private bundle SHA-256 is
`C5B81FBD584CF5F5AA1C2ADB8F27C34439952CA43E72A7D06403D2C13FE766AA`.

| Check | Observed result |
| --- | --- |
| `python Build-JudgeBundle.py` | Exit 0. Both redacted scans reproduced three unchanged findings and returned zero new alerts. The 80 previously reviewed raster assets kept their Git blobs. Metadata inspection, OCR for the configured profile, checkout and email markers, and visual inspection passed for the added authored replay transport PNG. |
| `python Verify-JudgeLinks.py` | Exit 0. All 169 local targets and 58 linked headings or anchors resolved across the README and five judge-facing pages. The cloned progress snapshot passed its check. |
| `pwsh -NoProfile -File Verify-JudgeSource.ps1` | Exit 0 on Windows SDK 10.0.403 and pinned Relate 1.0.1. Both README routes restored from initially empty private package and HTTP caches. The recorded route applied 22 events and the authored route applied 21. Both reached 24 passing rows and closed their owned Relate processes. |
| Read-only queries on both replay snapshots | The recorded query returned one proof row. Its JSON text matched the repaired Windows package after normalizing the trailing line ending. The authored query returned zero proof rows. Both snapshots kept their hashes. |
| `pwsh -NoProfile -File Verify-RestoredPackages.ps1` | Exit 0. All 11 restore manifests referenced the fresh private package root. An audit matched 77 NuGet.org archives to their manifest hashes and cache metadata. One fallback directory remained configured. |

Commands and receipts are under `D:/Constellate/runs/Constellate-Judge-Source-b42b243-20261204`.
Both independent reviewers accepted the local rehearsal. It ran with zero
model calls and no desktop window. Final source and media selection, the
fresh-person trial, publication and submission remain open.

## 4 December source preflight after the long-path repair

The `1031a28` tree `59fc5084b1a9bf38d95773221aea63ce8781af7e` verified
from a standalone Windows clone in a path containing spaces. Its single
parentless rehearsal commit, `18da37b`, contains 1,251 tracked files and
1,344 reachable objects. Git integrity passed. The original private
source commit and nine superseded note blobs are absent. The clone has
no remote or object alternate. The local bundle SHA-256 is
`EA65FA8ECCEBB9E77BCA2EE3E5959E61EF39F6F6AFA454A8A815FF78CB426427`.

- `python Build-JudgeBundle.py` exited 0. Both redacted scans reproduced
  the same three findings on unchanged Git blobs and found zero new
  alerts. All 81 reviewed media files matched byte for byte.
- `python Verify-JudgeLinks.py` exited 0. All 500 local references,
  including 259 links to headings or anchors, resolved across twelve
  documents. The expanded scope includes the takeover, freeze guide,
  release and submission tracks, and source-recovery notes.
- `pwsh -NoProfile -File tools/progress/Update-Progress.ps1 -Check`
  passed inside the standalone clone.

The commands and receipts are under `D:/Constellate/runs/Constellate-Judge-Source-1031a28-20261204`.
Both independent reviewers accepted the static rehearsal.
The cold replay and cache verifier were staged against this exact clone.
The next completed cold run used `d72f677`.
The final source selection, fresh-person trial and publication remain open.

## 4 December cold replay with the repository shortcut

The standalone `d72f677` clone restores source tree
`eaa6c845b3c6b7208914a7918ab4e4f2d5713d78` from one parentless rehearsal
commit, `9af4f8f2`. Integrity passed for 1,253 files and 1,346 reachable
objects. The checkout has no remote or alternate store. The local bundle
SHA-256 is `2ED4645937BEE9BB0E2F1E117A56B8194B6B1926F880E9AC9E63C982E41E5214`.

The redacted scans reproduced three unchanged findings and zero new
ones. All 81 reviewed media files retained their hashes. The twelve
operator and judge documents resolved 507 local links, including 265
heading or anchor references. The cloned progress snapshot passed.

| Verification on Windows SDK 10.0.403 | Recorded events applied | Passing rows | Direct Relate proof rows |
| --- | ---: | ---: | ---: |
| `Open-Constellate-Replay.cmd -VerifyOnly` from source | 22 | 24 | 1 |
| README recorded replay | 22 | 24 | 1 |
| README authored replay | 21 | 24 | 0 |

The shortcut ran first with empty private NuGet package and HTTP caches.
The two recorded proof files matched byte for byte, with SHA-256
`7B813CA04F84981656BECEF21E0E99B84A1307600DCC960C1072291B552EE823`.
Their proof row matched the earlier Windows reference after trimming the
trailing line ending. The three cloned snapshots kept their hashes during
the read-only queries. All owned Relate children exited. Eleven restore
manifests declared the private cache, and the verifier matched all 77
restored NuGet.org archives against the cache and manifests. One fallback
directory remained configured.

```powershell
$trial = 'D:/Constellate/runs/Constellate-Judge-Source-d72f677-20261204'
python (Join-Path $trial 'Build-JudgeBundle.py')
python (Join-Path $trial 'Verify-JudgeLinks.py')
pwsh -NoProfile -File (Join-Path $trial 'Verify-JudgeSource.ps1')
pwsh -NoProfile -File (Join-Path $trial 'Verify-RestoredPackages.ps1')
```

All four checks returned exit 0. Both independent reviewers accepted the
source and result bindings within this Windows rehearsal. No desktop
window or model was used. Final source selection, H6 fresh-person
acceptance and publication remain open.

## 4 December cold judge rehearsal on the Conversation source

The local `3cc6986` bundle restored one parentless commit from the
exact candidate tree. The clone had 1,269 tracked paths, no Git remote
or alternate object store, and no local runtime data or video. The two
redacted credential scans found the same three previously reviewed
locations on unchanged blobs. All 553 local links and their 294
fragment references resolved, and the cloned progress page passed its
verification.

The 81 previously reviewed raster assets matched their Git blobs. The
11 new walkthrough images decoded and passed visual review. Windows OCR
recognized text in all 11 and found none of the configured profile-path,
checkout-path, or email markers. The native Relate product mark matched
the organizer's PNG byte for byte. The executable uses the separate
Constellate mark. [Reuse disclosure](../reuse.md)

| Replay from the standalone clone | Events | Passing rows | Direct proof rows |
| --- | ---: | ---: | ---: |
| Repository replay shortcut | 22 | 24 | 1 |
| README recorded replay | 22 | 24 | 1 |
| README authored preview | 21 | 24 | 0 |

The shortcut built from initially empty private NuGet package and HTTP
caches. All 11 restore manifests named that package root and the auditor
verified 77 NuGet.org archives by SHA-512. One fallback directory was
listed. All owned Relate processes closed. The recorded proof row from
the shortcut and README matched byte for byte, with SHA-256
`7B813CA04F84981656BECEF21E0E99B84A1307600DCC960C1072291B552EE823`.
All three proof snapshots kept their hashes.

The source bundle has SHA-256
`6804E607603DAEDB5D8FA4F73E6139E3F5D3E0D9E89E137A80DA28E2246663E7`.
Commands and receipts are under
`D:/Constellate/runs/Constellate-Judge-Source-3cc6986-20261204`. This local rehearsal used
no desktop or model. The final source choice, H6 participant trial,
public GitHub destination and submission remain open.

## 4 December cold judge rehearsal on the aligned walkthrough

The exact `fede3cf` tree restored as one parentless commit in a fresh
Windows clone with spaces in its path. The verifier matched all 1,270
tracked files to their Git objects and verified the bundle without a
remote, an alternate object store or prepared local kit. Redacted scans
of the tree and standalone history returned the same three previously
reviewed locations on unchanged blobs.

All 563 local links and 304 heading or anchor references resolved across
the twelve checked documents. The progress snapshot verified in the
clone. The 92 previously reviewed raster assets matched their exact
blobs. Windows OCR recognized the new Inspector walkthrough image with
no matches for the configured local-path and email patterns.

| Source route | Events | Passing rows | Direct Relate proof rows |
| --- | ---: | ---: | ---: |
| Repository shortcut invoked from outside the clone | 22 | 24 | 1 |
| README recorded replay | 22 | 24 | 1 |
| README authored preview | 21 | 24 | 0 |

The shortcut took its source fallback against initially empty private
NuGet package and HTTP caches on the Windows SDK 10.0.403 host. All 11
restore manifests identified that cache. Their 77 referenced NuGet.org
archives verified by SHA-512. One fallback directory was listed. Both
recorded routes produced byte-identical direct proof at SHA-256
`7B813CA04F84981656BECEF21E0E99B84A1307600DCC960C1072291B552EE823`.
With LF line endings the row matches the Windows and Linux kit proof.
All three Relate children closed, and each read-only proof query
preserved its snapshot hash.

The local source bundle has SHA-256
`6933A34329FE2FB36A3E3675F823ACFD91299123EF3B10D09270896071C78901`.
The commands and receipts are in `D:/Constellate/runs/Constellate-Judge-Source-fede3cf-20261204`.

```powershell
$rehearsal = 'D:/Constellate/runs/Constellate-Judge-Source-fede3cf-20261204'
Get-Content -LiteralPath (Join-Path $rehearsal 'verification.json')
Get-Content -LiteralPath (Join-Path $rehearsal 'judge-replay-verification.json')
Get-Content -LiteralPath (Join-Path $rehearsal 'cold-cache-verification.json')
```

Two independent reviewers accepted the bounded source, replay and
document checks. The rehearsal ran headlessly without model calls. The
final source selection, H6 fresh-person replay and public submission
remain open.

## 4 December current source and publication boundary

The `dca945f` tree restored into a fresh Windows checkout as one
parentless commit, `6ea53fe`. All 1,279 tracked files matched their
Git blobs. The checkout held exactly the 1,380 reachable objects and
had no Git remote or alternate object store. The private source
commit, nine earlier profile-path note blobs, local runtime folders,
databases and captured video were absent. The bundle SHA-256 is
`64E31F0CFE498D781865D6AB02648D4411688988B9A193DF522A25149EBFC202`.

The 8.30.1 Gitleaks redacted tree and single-commit history scans
returned the same three previously reviewed locations on unchanged
blobs. They found zero new alerts. All 638 local links and 368
heading or anchor targets resolved across 13 checked documents. The
restored progress tracker verified. The previous 92 reviewed raster
files remained byte-identical. The one updated Timeline screenshot
showed the controlled source fixture. Windows OCR recognized its
text and found no configured profile-path, checkout-path or email
markers.

A read-only GitHub metadata check reported that the existing
repository is private and its default branch is `main`. Paginated
branch inventory found 30 branches. All 30 tips resolved to local
Git objects, and 13 were outside `dca945f` ancestry. The
`relate` topic was absent. A separate destination for the selected
standalone source keeps those private branch histories outside the
submission. The publishing destination still needs selection.

The exact `e662b83` Windows kit's dependency notice inventory
records a preserved notice in 49 of 52 package rows. The three
AgentMemory 2.3.1 rows are still open. The kit also lists 24
bundled component rows and has `ReleaseReady=false`.
[AgentMemory decision and inspected payload](../tracks/H-release-candidate.md#agentmemory-notice-preflight)

| Private receipt | SHA-256 |
| --- | --- |
| Standalone source verification | `B743C0C5D4941C2E366A73ECD95C9353617E261204EE26841CD993851A07122F` |
| Read-only GitHub branch inventory | `4645000306D57AFA0BE51AAD73B154AC82392708A9C07AC8F1AE6CF6878007B1` |
| Current document links and anchors | `D90319E140FB06B989A03B4991DBAC4F92243399A319FE2A94B6C40946273F6C` |
| Updated screenshot OCR | `5283608572EC069F8D6D16C1B48B8A606C1BFE36C9ED1385001B4D863A56D1D0` |
| Exact Windows notice summary | `216EAD11F09DD1007AD086F6DD45BE3593762AD000984FBC37EE21C1D1217BAD` |

```powershell
$rehearsal = 'D:/Constellate/runs/Constellate-Judge-Source-dca945f-20261204'
python "$rehearsal/Build-JudgeBundle.py"
python "$rehearsal/Verify-CurrentDocumentation.py"
powershell -NoProfile -File "$rehearsal/Read-ChangedImageText.ps1"
```

These commands ran against the clean `dca945f` candidate and exited 0.
The branch query was read-only. Its first pagination invocation used
an unsupported CLI flag. The retry checked every returned tip. The
current local audit used zero models. The earlier cold replay remains
bound to `fede3cf`. Two independent reviews accepted the bounded
source, scanner, document, image and notice evidence. Formal freeze, the final public source choice,
H5 rights review, H6 fresh-person replay and public submission remain
open.
