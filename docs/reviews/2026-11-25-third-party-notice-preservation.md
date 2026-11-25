# H14: conventional third-party notice preservation

25 November 2026. H14 Windows source and artifact acceptance passed. Clean reviewed
`8a9a1b2` finished all 12 qualification stages with 2,896 tests passed and none failed or
unexecuted. Both final independent reviews accept with no required findings. The complete
archive and all retained originals were rehashed. The eight additional notice associations
are present in both actual 642-file kits. The reviewed scope includes one production Hooks
read-sharing flag; see [the bounded repair](2026-11-25-published-read-repair.md).

This is native Windows engineering qualification. Actual model/native GUI/human acceptance,
new Linux/macOS execution, rights, feature freeze and final release remain open.

## Confirmed cause and bounded change

The original case-insensitive anchored basename policy recognizes license/notice/copying/
copyright but misses THIRD-PARTY-NOTICES. A read-only original reproduction checks actual
runtime10.0.15nuspec identities and exact78041/56748-byte notices, proves neither hash exists
in the immutable634-file H13 kit, and records0passed/2failed, exit1. All original evidence
and source/cache/runtime bytes remain retained.

The initial notice-preservation change alters only that regex alternation to include third-party-notices. Existing
suffix/case rules, recursive confined inventory, copying,1MB limit, package/version paths,
manifest hashing and unresolved-review semantics are reused. No new resolver, package or
product C# change in that initial notice patch, contract amendment, runtime rewrite, README edit or reference-project action. The later reviewed one-flag Hooks amendment above is separately accounted for.

## Regression and native component evidence

The new helper regression fails against original helperA04AF7C92E614E9ECCF2BF4501E5355C3F2CB36BEBDE5F0A1DFB34C44491B76A
at the intended discovery assertion, exit1. Its original source snapshot/stdout/stderr/exit
are retained. The fixture requires exact root/bare/nested/mixedcase notice paths, preserves
four existing notice types, excludes five unrelated filename/directory near misses, checks
all selected raw bytes includingBOM/CRLF, and verifies unchanged inventory plus alias refusal
and outside sentinel. No assertion is weakened or arbitrary wait introduced.

| Native Windows command | Result |
|---|---|
| pwsh -NoProfile -File tools/release/Test-ReplayKitHelpers.ps1 |113passed/0failed,exit0,empty stderr|
| pwsh -NoProfile -File tools/release/Test-ReplayKitQualification.ps1 |13passed/0failed,exit0,empty stderr|

Fresh same-shell non-elevated Windows Git-init/delete, symlink-create/read/delete and durable
flush/rename/readback pass in short source/temp locations. Process-local temp/home/cache are
reapplied. WSL/UNC/Docker/UI are not invoked. New Linux/Mac checks are not run.

Current helperSHA256:8FC0453DF58AAFDF1E7AA38EE7B52A0AD8B7A2328C6FEB9D590B49E2CB74946D

Current helper-testSHA256:5FAA5627CDFE95F6817C80B38C545E59E7FC988191088625464C02FFAAC3BB0C

## Historical candidate accounting, now confirmed against both actual kits

A read-only old/new actual collector comparison covers all52declared H13 package/version
roots. Secure nuspec parsing validates actual IDs/versions. Every old selection remains.
Eight new path associations total543262bytes and six distinct hashes; all are below the
unchanged1MB guard and absent byhash from the H13 kit. Both associations remain for identical
Skia/HarfBuzz text and identical NETCore/Tensors text; no supplying owner is elected byhash.
These are restored-package candidate associations, not proof every declared package supplied
an independent runtime file or that full redistribution conditions are met.

| Actual package | Version | Relative notice | Bytes | SHA256 |
|---|---|---|---:|---|
| AgentEval | 1.0.0-rc.2 | THIRD-PARTY-NOTICES.md | 37392 | 70B5EF973C3CB318D6E2595C48960C0DE42C61E73CAC01077E1D3C614E262A56 |
| HarfBuzzSharp.NativeAssets.Win32 | 8.3.1.3 | THIRD-PARTY-NOTICES.txt | 139775 | 21504C46C4C58AA64C1055BD2DCBC5F9A136B4B8C412ED3CC6740E22C5B127F5 |
| Microsoft.ML.Tokenizers | 2.0.0 | THIRD-PARTY-NOTICES.TXT | 11307 | EC84CC3EAE77024FC512828ED05B257AF93E61C32EB8C732CEFBA16DAC4DE5EA |
| OpenTelemetry.Api | 1.18.0 | THIRD-PARTY-NOTICES.TXT | 2183 | 3E8336CB4AB3AD8ECD2433C871648DF7DA03A2A7D62311896B25A0226A309FD3 |
| Microsoft.AspNetCore.App.Runtime.win-x64 | 10.0.15 | THIRD-PARTY-NOTICES.TXT | 56748 | 307D014F65D8482314F1400DDEAE7A0CBABB96C2207BCC77F6233CC10588E5D9 |
| Microsoft.NETCore.App.Runtime.win-x64 | 10.0.15 | THIRD-PARTY-NOTICES.TXT | 78041 | 6D15E10A101C6BFFF2AB4429ED061BF76C456FC4B23AD6B03E0D0F8377148A21 |
| SkiaSharp.NativeAssets.Win32 | 3.119.4 | THIRD-PARTY-NOTICES.txt | 139775 | 21504C46C4C58AA64C1055BD2DCBC5F9A136B4B8C412ED3CC6740E22C5B127F5 |
| System.Numerics.Tensors | 10.0.12 | THIRD-PARTY-NOTICES.TXT | 78041 | 6D15E10A101C6BFFF2AB4429ED061BF76C456FC4B23AD6B03E0D0F8377148A21 |

All eight notice texts and eight nuspec snapshots were copied privately and rehashed;
originals remain unchanged. The prequalification expectation of 642 payload files is now
confirmed by both actual inventories. Every additional path, size and hash matches; prior
files, dependency associations, replay witnesses and native failure evidence are preserved.
`ReleaseReady` remains false.

## Reviews and remaining gates

Planning, source/component and final artifact correctness/design reviews all accepted with
no required findings. Normal reviewed publication and a guarded original-checkout update
follow this record refresh. No new Linux/macOS, native GUI/model/human, rights, feature-freeze
or whole-release acceptance is implied. WSL remains unused.

## Historical source/component checkpoint

Correctness and design independently accept the one-stem production change, explicit-path/
near-miss/raw-byte/alias regressions, intended unchanged-source RED and nativeWindows113/13
exit0/emptystderr evidence. Both verify exact source snapshots and all8notice+8nuspec copies,
8path associations/6hashes/543262bytes; duplicate candidate associations and unresolved states
remain. No required source/component findings. Reviewers edit/run/probe nothing and do not
invokeWSL/UNC/Docker/UI. Actual all8new kit bindings, complete delta/replays/native failures,
archive and final artifact reviews remain required. Expected642is not a result.

The accepted source can now be committed and qualified from a separate clean equally short
Windows checkout with repeated fresh normal-shell prerequisites. Frozen source is not edited;
all continuing progress changes belong to the authoring checkout. Original full command runs
once, with every original failed/successful evidence root retained.

## Historical first qualification observation (d9f980b; later failed and preserved)

Reviewed source commitd9f980b936dd3baec26df6fb417c9e48f057ba3a is cloned independently into
another equally short source. All9reviewed source/test pins match, original tracker check is
current and source is clean. Pinned Relate bytes are verified before copying to ignored output.
Source bundle SHA256:DB844FDC47AE7EAC819A626F17FA3ECBE8F97295D6B4F05931CF930D34BB577C.

The actual fresh non-elevated NoProfile shell reapplies shortD:temp/home/cache. Git-init/delete
and symlink-create/read/delete pass in temp and source, along with durable write/flush/rename/
readback. Invocation1 marker10:18:28UTC binds original full command to exactd9f980b. SDK,
Relate and restore exit0; build and all later stages remain pending as observed10:22:14UTC.
No source edits/retry, WSL/UNC/Docker/UI or new Linux/Mac acceptance. Expected2888/642is not
an observed total. Exact49files/700541bytes of prior RED/component/candidate/notice metadata
are copied into coordinator evidence and rehashed; all originals remain retained.

The same original run completes build exit0 in3m55.80s,0warnings/errors. At10:26:03UTC
CheckpointLab is the first terminal suite61passed/0failed/0unexecuted; App is running.
Remaining ten suite results and every later kit/replay/failure stage are pending. No new
full count, kit, archive or platform acceptance is inferred, and frozen source is unchanged.

## Clean integrated qualification and final artifact acceptance

Clean detached8a9a1b253e14128dd514c90c45a09ec4484d8888 ran the original full command once:
`pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1 -RunSolutionTests`.
Native Windows x64, non-elevated NoProfile, freshshortTEMP/Git/symlink/durableprobes passed.
All12stages exit0;11suites/2,896passed/0failed/0unexecuted. Separate113helper/13qualification/
21nativefailurechecks pass. Both no-window replay routes preserve24rows, exactwords, staleholders
andoriginalchildabsence. ActualApp515/Hook301 integrated; no new historical rootcause inference.

Independent audit reconciles allunique linked testdefinitions/executions/results/counters,
22unchanged reviewedpins/rawsourceclean, both642fileinventories,310buildinputs/7publicinputs.
The accepted634file baseline is also fullyrehashed. Exactly8newnoticepaths/0removed;
all52dependency packageassociations and prior notices preserved. Equalhashpathassociations
are notcollapsed. Bothkits pass the unchanged six-assertion CLI1.0.109notice regression,
including exact2955bytes/SHA B9680937E10425BF19862908856C16ED274E6B81A1368BD62BE7A757EAB21628.
Libraries/runtimeTarget and unresolvedrights are unchanged. Runtime/project/public source
comparison permits exactlythe reviewed Hooksoneflag, allother suchsourceunchanged.

The privatecomparison initially assumed objectentries for dependencyPreservedNoticeFiles;
the unchanged publishedschema is stringpatharrays, withsize/hash inmanifest. Originalfailed
script/log/exit retained; v2 requiresunique stringpaths, exactassociations and rehashedmanifest
rows. Itpasses without changing anyqualifiedartifact or repeatingqualification.

QualificationJSON SHA256:5A1289B7C338F65C127A307EEA2FDE72146FE3CA5DC436FA7DE881FB82934C6B.
Kitmanifest SHA256:501EA1AF918B9C968E90E1F95C8C13E1224DA24CF4709BB10260AA4414EC1A15.
Privateevidence:D:/cq/c13/evidence/qualification-8a9a1b2-windows.
The archive contains 2,216 source files plus the identical inventory (2,217 entries),
839,132,392 bytes. Every archived file and original was rehashed, with no missing entries,
mismatches or reparse entries. Originals remain retained.

Archive: `D:/cq/c13/evidence/windows-qualification-8a9a1b2-e01be8b4.zip`

Archive SHA256: `7D558C0EBE642FAF2A095120AF518659C8E339CFE6B1C25AA4D6B500451DD721`

Final correctness review independently reconciled all 11 linked TRXs, 12 exits, source and
inventory bindings, both notice regressions, baseline delta and private-auditor disposition.
Final design review independently decompressed and hashed all 2,216 archived files and all
2,216 local source files, checked the identical inventory and actual replay/failure witnesses.
Both accept with no required source/artifact findings. Stale current-record wording was
refreshed as requested; that mechanical closure needs no further code/test/review round.
No new model/GUI/human/other-OS/rights/freeze/final-release acceptance is claimed.
