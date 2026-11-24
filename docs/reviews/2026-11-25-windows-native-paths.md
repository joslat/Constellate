# Windows native-path and exact-metadata follow-up

25 November2026. Follow-up to [the preserved926ed56 clean qualification](2026-11-24-windows-access-repair.md).
Development branch is based on documentation checkpointeeeb8ad; frozen failed checkout926ed56
and every original qualification archive remain unchanged. No full retry has started.

## Observed App failure and D5

Full clean926ed56 ran2870 linked cases in11 suites:2867passed/3failed/0unexecuted, test exit1.
Only three SelectedWorkspace export assertions fail (Pending/Pending/Conflict instead ofSucceeded).
Host379 and Store320 pass. Source stayed clean; all9 reviewed source/project hashes match.

Focused diagnostic run `app-path-red-ea4e99c617e64afe80270a0d2a53d828` reproduces0passed/3failed,
exit1 (1m5s), with original functional assertions and default long App roots. All three report
ApplyAccess/Io with no ACL-comparison difference. Existing generated notes308–312characters long
return native GetFileSecurityW error123/needed0 using ordinary spelling; the SAME files using
extended spelling return expected size-query error122/needed64. Short226-character notes work
in both spellings. Only numeric errors, lengths and fixed phase/category facts are printed.
No source paths, raw descriptors or SIDs enter the diagnostic output.

This establishes D5 at the native boundary: the new raw helper omitted the path handling formerly
supplied by .NET's filesystem-security layer. Both independent reviewers confirm the evidence.
The original App test source was restored byte-for-byte to frozen926ed56 before GREEN testing;
no fixture shortening or diagnostic accommodation remains in the App source diff.

## Independent exact-read regression and D6

A long local file/directory/carrier matrix covers ordinary and already-extended spellings and
positively asserts actual legacy/modern controls on both parent and file. Initial BCL carrier
comparison was an invalid oracle because CommonAcl merges/sorts derived IO/effective owner ACEs;
those4 failures are retained as test-development evidence, not path RED. The corrected independent
oracle uses GetNamedSecurityInfoW on an explicitly extended known-local name, bounds the returned
raw descriptor and LocalFree's it in finally. It preserves exact ordered native ACL bytes.
BCL source/file snapshots, parent/input unchanged assertions and duplicate CREATE_NEW protection
remain independent checks.

Corrected evidence `long-native-red-02138f7d46494b57a12cce4e1fbc2696` has3passed/2failed, exit1.
Both failures are legacy FILE reads, including already-extended spelling: controls32772/count1,
SID and mask match, but helper GetFileSecurity reports ACEflags0 while independent stored view
reports Inherited16. This is distinct D6, a legacy compatibility read view rather than an ACL
comparison allowance or a path-format RED. Both reviewers approve replacing that reader with
an exact metadata-handle read; no inherited flags may be normalized away.

A prior missing deferred-lambda platform guard is retained as compile-only evidence
`long-native-red-8a14c8d927eb4045806460ee1b5980e3`. The first App diagnostic build-only output
lock is also retained; per-command sequential build/no node reuse/no shared compilation succeeds.
No global compiler, antivirus, registry, Git or security setting is changed.

## Bounded candidate

Only Shared/WindowsInheritanceCarrier.cs changes production behavior:

- Derive extended drive/UNC spelling only for immediate native path arguments. Keep original
  full/real-path/reparse validation, source IDs, stored paths, intents, digests and comparisons.
  Preserve already-accepted extended/device forms without double prefixing.
- Read actual DACL bytes using a READ_CONTROL-only handle, share7, OPEN_EXISTING and directory
  backup semantics as applicable. GetSecurityInfo requests DACL/SE_FILE_OBJECT only, checks its
  returned status and nonnull descriptor, bounds managed copying to20..8192bytes, LocalFree's
  once in finally and disposes SafeFileHandle. It grants no writer/owner/SACL privileges.
- Native modern setter, legacy nonpropagating setter and metadata CREATE_NEW retain their exact
  policy/API choice, rights/share/create flags. ACL admission, exact controls/order, complete-owned-
  target freeze, private recovery, original publisher handle and newer-user-edit guards are unchanged.

Primary references:
[Windows path forms](https://learn.microsoft.com/en-us/windows/win32/fileio/maximum-file-path-limitation),
[.NET10 filesystem-security wrapper](https://raw.githubusercontent.com/dotnet/runtime/v10.0.14/src/libraries/System.IO.FileSystem.AccessControl/src/System/Security/AccessControl/FileSystemSecurity.cs),
[GetSecurityInfo](https://learn.microsoft.com/en-us/windows/win32/api/aclapi/nf-aclapi-getsecurityinfo),
[GetNamedSecurityInfoW](https://learn.microsoft.com/en-us/windows/win32/api/aclapi/nf-aclapi-getnamedsecurityinfow).

## Current verification

| Scope | Passed | Failed | Skipped | Exit | Duration |
|---|---:|---:|---:|---:|---|
| Native metadata/path regressions | 6 | 0 | 0 | 0 | 496ms |
| Original3 App failures, unchanged source | 3 | 0 | 0 | 0 | 1m58s |
| Affected Host | 125 | 0 | 0 | 0 | 21s |
| Affected Store | 66 | 0 | 0 | 0 | 4m52s |
| Complete Host | 379 | 0 | 0 | 0 | 1m26s |
| Complete Store | 325 | 0 | 0 | 0 | 9m3s |
| Complete App | 513 | 0 | 0 | 0 | 17m8s |

Scopes overlap and are reported separately, never added as a whole-solution total. Native proof
is retained at `long-native-green-6c331465d2734c8e9bd76560fa7bc2ee`; original App proof at
`app-path-green-25952016ce1b4329b89da6207cbf6fa9`. The App source exactly matches926ed56 and
all original downstream assertions execute, including same-source publication, exact sentence /
provenance, reopened recovery and stable approval receipt. D5 is closed in that focused actual-
App scope; D6 is closed by independent native exact-read/legacy-flag evidence. UNC conversion is
tested lexically; actual network-share execution is not reported.

The completed broader sequential run is `path-components-62c301fd1657427e9048850ca6686c54`, stopping on
any failure. All5 terminal stages above have complete unique result/test/definition/execution
linkage and zero failed/error/timeout/abort/unexecuted counters, independently reconciled by
coordinator and both reviewers. Commands, original stdout/stderr/exits and TRX remain separate.
Each successful stage verifies10 source/test/project SHA256 pins unchanged. Actual NoProfile
Windows10/ShellElevated=false and short TEMP/TMP are recorded. App source still exactly matches frozen926ed56; all10 source/test/project pins remain unchanged
through the terminal run. No owned test/Relate process remains.

Both concrete source reviews and tracker hosted-history label review have no required findings.
Both final independent correctness/design evidence, document and10pin reviews approve the bounded repair for commit and clean qualification, with no required findings. No second
clean full qualification, current-source Linux/macOS, native GUI, new-person acceptance, formal
freeze, notice closure or final release has run at this checkpoint. The original926ed56 failed
full run and both earlier Windows qualification archives remain preserved.

### Final commands and source binding

Full component commands below retain the original configured runtime concurrency/timeouts;
per-command MSBuild node/shared-compiler options avoid the retained diagnostic build output lock.

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release -m:1 -nr:false -p:UseSharedCompilation=false --blame-hang-timeout 5m --blame-hang-dump-type none --logger 'trx;LogFileName=host-full.trx' --results-directory <path-components-evidence>
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release -m:1 -nr:false -p:UseSharedCompilation=false --blame-hang-timeout 5m --blame-hang-dump-type none --logger 'trx;LogFileName=store-full.trx' --results-directory <path-components-evidence>
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release -m:1 -nr:false -p:UseSharedCompilation=false --blame-hang-timeout 5m --blame-hang-dump-type none --logger 'trx;LogFileName=app-full.trx' --results-directory <path-components-evidence>
```

Coordinator verifies all5 original exits0, every outcome/definition/test/execution identity and
linkage, zero errors/timeouts/aborted/unexecuted and10 unchanged hashes. Final audit is preserved
as `verified-components.json`. No broader full-solution total is inferred by adding overlaps.

| Source/test/project path | SHA256 |
|---|---|
| `src/Shared/WindowsInheritanceCarrier.cs` | `9528D2BA06C7A239AE78C4C2D67CA89F5C8DABD36A07C55DE97B3BE41E7C6DFF` |
| `src/Constellate.Mind.Host/Constellate.Mind.Host.csproj` | `CD82EEE9FA35071AFDBEB42FF53922CCD8E840B706720371DCFD550573B5C48B` |
| `src/Constellate.Mind.Host/WorkspaceInitialization.cs` | `0092D548B7AED26722B9AD0CE282DA8357432CF4AB26557D8162F5A1768CC262` |
| `src/Constellate.Store.Relate/Constellate.Store.Relate.csproj` | `BEA74004A83820610188AC11592DCA5AE75430F39F03B7A644D324E559AD201B` |
| `src/Constellate.Store.Relate/MindExport.cs` | `0C36D23CDF97BE57969C4965388D21321A0460A1E8670B5F552EFCE5D38FA580` |
| `src/Constellate.Store.Relate/MindPublicationAccess.cs` | `480210B7B525E6D22668DF80071401C4DA5F8D21E19E1FCE0AFBE2CE47678FCA` |
| `tests/Constellate.Mind.Host.Tests/WorkspaceInitializationTests.cs` | `C06547A2C28CE3D92421D469BBF1E3446E54F3CB2EF04C062C858C321E8A5E2F` |
| `tests/Constellate.Store.Relate.Tests/WindowsPublicationTests.cs` | `3C3B68AF3857A13E61019FE0C68AE89ADF131860741518F7789608187E0F6DDB` |
| `tests/Constellate.Store.Relate.Tests/WindowsMetadataTests.cs` | `5B9B0265791BDD0DCAFE133701C8DDDA351E0357DE361835497CF325B6A493EB` |
| `tests/Constellate.App.Tests/SelectedWorkspaceTests.cs` | `5894F184997A79BAF33BB98E7A31DFFE5BD7CEB496D11FEEDA169DEE1F541223` |

Both final reviewers performed only read-only source/evidence work, never authored code or ran tests/probes. Their approval is bounded to this repair and current components. Next: reviewed commit, separate clean short checkout, fresh normal-shell short-temp Git/symlink prerequisites, then the original full qualification command once. All earlier frozen failures remain intact.
