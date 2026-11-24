# Native Windows access-preservation repair

24 November 2026. Active local investigation on `codex/windows-access-preservation`, based on
main handover `8013a32bc20733013799faee2be726bd826e6939`. This is not acceptance of H11.

Current status: complete native Host379/0/0 and Store320/0/0 pass, with9 unchanged reviewed
source/project hashes. Both independent final correctness and design/evidence reviews approve
the bounded repair for commit and clean qualification. No new full qualification result yet.

## Preserved baseline

The original checkout was inspected without changing it. Both clean `3eb4a7a` failed runs and
archives remain intact: first 2631/233/0, controlled retry 2846/18/0 across eleven suites.
Recorded archive hashes were checked before new work. Current source changes after `3eb4a7a`
and through the handover are documentation only. Cloud implementation is paused; local owns work.

## Focused native RED

Windows 10.0.19045 x64, non-elevated PowerShell 7.6.9, short checkout and TEMP/TMP. Disposable
Git initialization/deletion and symlink creation/deletion passed in the same test shell.
Pinned Relate acquisition exited 0. Commands were run sequentially with fresh TRX and original logs
under ignored `.relate/windows-access/red-8d1bcf565d684aada1e189cc890d8fde/`.

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --filter 'FullyQualifiedName~DefaultInheritedInitReportsOnlyFixedComparisonFactsOnFailure' --blame-hang-timeout 5m --blame-hang-dump-type none --logger 'trx;LogFileName=host-red.trx' --results-directory <evidence>
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --filter 'FullyQualifiedName~PublicationFromAnOwnedUnprotectedLegacyCheckoutRetainsApprovalAndAccess' --blame-hang-timeout 5m --blame-hang-dump-type none --logger 'trx;LogFileName=store-red.trx' --results-directory <evidence>
```

Host exits 1: 0 passed, 1 failed. The private displaced snapshot comparison reports control
32772/36868, inherited ACE count 4/0, and differing ordered SIDs/masks. This is a comparison of
captured original/displaced descriptors, not solely a final publisher-restoration observation.
Store exits 1: 1 passed, 2 failed in three theory cases. The no-parent-change case reports
control 32772/33796 and ACE count 5/9 during stage access application. The BeforeRename case
fails before its controlled parent-edit callback is reached. Root causes were unconfirmed at this baseline; isolation is recorded below.

Independent correctness and design reviewers have inspected the source read only. Their preliminary
constraints retain strict comparisons, publisher-handle identity, original/displaced recovery bytes,
newer-user-edit guards, parent rechecks, private raw access evidence and primary-error preservation.
No completed implementation review is claimed. Native boundary isolation is next.

## Scope and remaining verification

At baseline no production or test source had changed. Do not change global security/Git/antivirus settings,
weaken access equality, or restore ACLs through a path that may name a later user replacement.
After a demonstrated bounded fix: affected families, complete Host/Store components, independent
final correctness/design reviews, clean reviewed commit, then full native qualification.
Full solution, helper/kit/replay, other OS, native GUI and new-person acceptance have not run here.

## Confirmed native mechanisms and candidate scope

Two synthetic native probes exit0 at ignored evidence roots `probe-bbfdea296d294c44bc5414214458f857`
and `probe-72a980f8dbcd4f698dcb45b6766cdbf9` under `.relate/windows-access/`.

- Host: native File.Replace into the private backup parent changes the raw displaced legacy
  descriptor from32772 to36868, loses inherited markers and changes the managed SID/mask order.
  A matched inheritance carrier preserves the exact original descriptor. Actual original/publisher
  identities remain attached to backup/target and the retained handle. Handle-based publisher
  restoration itself preserves the ACL plus the already-supported AutoInherited marker addition.
  An inherit-only carrier with one current-user effective ACE also preserves the backup descriptor.
- Store: applying the legacy five-ACE policy through the existing modern setter produces nine ACEs.
  Unprotect-then-set still produces nine, so that candidate was discarded. Native empty-object
  creation and the documented SetFileSecurityW filesystem setter preserve the five-ACE descriptor
  exactly. The latter is intentionally nonpropagating, so newly generated entries need native
  creation-policy templates rather than retaining unrelated private-stage inheritance.

These observations establish the two demonstrated native boundaries, not a universal Windows
inheritance algorithm or a cause for every older failed assertion. API references:
[SetFileSecurityW](https://learn.microsoft.com/en-us/windows/win32/api/securitybaseapi/nf-securitybaseapi-setfilesecurityw),
[ReplaceFileW](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-replacefilew),
[automatic inheritance](https://learn.microsoft.com/en-us/windows/win32/secauthz/automatic-propagation-of-inheritable-aces).
SetFileSecurityW is documented but marked obsolete in favor of SetNamedSecurityInfo; its bounded use
here addresses the measured reinheritance defect and always retains strict readback verification.
It is restricted to owned unpublished objects, never a later user's public target.

The candidate uses a compile-linked Windows-only helper, no new project, package, public contract
or write authority. Host keeps its existing recovery filenames: capture the actual backup privately,
contain it, then retain that same object in the established root slot. The original publisher handle
continues to protect later atomic user saves. Cleanup records fixed secondary facts while retaining
primary failures. Store keeps existing intent topology/recovery and exact source/parent/backup guards.

Interim candidates remain retained, not accepted: `candidate-0a07e29ed2ac4c4288ca2af87802bd40`
failed Host before backup capture and its shell then failed recording the exit due to a reserved
PowerShell variable; Store did not run. Corrected runner `candidate-0a0e88edbb90498b82806cfaf63788d2`
records Host0/1 and Store0/3. A synthetic follow-up isolates managed CommonAcl reordering of the
new carrier's explicit ACEs (`probe-ca17ba46643e4e4e8a88b5a41d50a92f` and
`probe-675afcec53994f2ab8a4b542c9a70d52`). Raw native carrier application/readback preserves the
checked parent's inheritance order without changing any original/backup admission comparator.
The latest candidate passes focused verification below; no component/full qualification pass is claimed.

## Focused candidate verification and safety follow-up

The latest native focused Host run is 5 passed / 0 failed / 0 skipped, exit 0, at
`focused-7be1f45a20594843a463016feaf33691`. It includes representative startup, two private
backup cases, post-replacement retention collision, and actual native replacement followed by
an injected primary error plus raw-backup-snapshot collision. Primary error identity, actual
backup protection/retention and unchanged preexisting recovery slots are checked.

Store focused run `store-focus-a36f44975c114524abb8bb39fa630707` is 5 passed / 0 failed /
0 skipped, exit 0: three legacy unprotected-source cases and two newly generated logical
revision-file inheritance cases (allow and deny). Canonical revision identities distinguish
new logical notes from engine-owned private markdown views.

Modern policy application still uses SetSecurityInfo to retain its existing AutoInherited
control marker. Every populated owned stage node is first protected against inheritance with
strict raw-control and ordered-ACL readback, then final logical policies are applied top-down.
This prevents modern parent propagation into ignored private engine descendants. Legacy
policies use the measured nonpropagating filesystem setter. New-file policy comes from empty
native creation templates. Carrier projection removes only byte-identical noncallback
CommonAce allow/deny copies after projection, keeping first position; no original, source,
backup, or admission comparison is normalized.

Additional regressions check exact native projection bytes and a retained-stage private-engine
sentinel across repeated recovery. First safety build failed for a missing Xunit import;
then one native metadata case passed while the sentinel test reached its final check and
incorrectly expected parameters.json, which the writer had already correctly removed before
intent creation. The assertion now checks the owned private recovery directory instead.
Both interim attempts and the current rerun are retained. No full qualification yet.

Initial safety run `safety-a90aaba39bb742bb8135faeda5c8672f` passes 2/2, exit0.
The temporary global first-chance observer and staged-count callback were then removed.
Affected Host at `affected-6b009d6a8a214df19b562f077aab4588` passes125/0/0, exit0,
including diagnostics, initializer and clean-clone journey; Store affected is still active.
Design review identifies a further owned-wrapper containment gap: modern destination-parent
application could propagate to an unprotected private sibling of stage under owned/target.
The stage-only sentinel test does not exercise this. Extend it to a modern destination parent
and sibling, establish the native outcome, then freeze/verify the full owned target subtree
before its parent application. Final review/component acceptance remains open.

Affected Store settles58passed/3failed/0skipped, exit1, in61 cases (5m46s). All three
failures are successful legacy root/concept/configuration publication requiring a mandatory
AutoInherited addition while the actual controls remain exactly the original controls.
Both independent reviewers approve accepting exact original controls OR the already supported
one-way marker addition on successful owned publication, with exact complete ordered ACL bytes.
Controlled source-edit cases retain their mandatory measured marker change, Conflict outcome,
receipt/recovery and unchanged later-user-policy checks. Production admission is unchanged.

Extended modern-parent/private-sibling regression `sibling-red-ab4dca4cfb5d4c97a1989b156ae7bd26`
reproduces0passed/1failed, exit1 (`retained_private_inheritance_not_frozen`). Both actual
destination parent and .mind root are confirmed modern; sibling and engine sentinels begin
private/unprotected. A stronger follow-up orders the effective-access assertion first and
checks both controlled BeforeRename boundaries, to establish actual propagation rather than
only a missing protection flag before changing production. Original results are retained.

Stronger RED `sibling-red-ad55b5726d44444182a78d7898984d04` settles0/1, exit1:
`retained_private_access_broadened`, after both controlled BeforeRename attempts. This proves
actual broader effective access on the synthetic initially private sibling, not only absence
of a flag. The fix real-path-checks the validated literal owned target parent and protects /
verifies its entire descendant set (including stage and retained siblings) before the first
modern parent setter. Unreadable or redirected entries fail rather than being skipped. It
does not alter outer private envelope, source, backup or public-user paths. The narrow legacy
success oracle correction is applied independently; controlled source branches are unchanged.
Green follow-up `sibling-green-f840439c844b4b8f8ca29ea67dfe7d4f` is active with five cases;
nine source/test/project SHA256 pins are recorded there before further runtime verification.

## Final source candidate and component verification

`sibling-green-f840439c844b4b8f8ca29ea67dfe7d4f` is terminal5passed/0failed/0skipped,
exit0 (46s). It covers modern destination-parent/root, private engine AND outside-stage sibling
sentinels through two retained-intent attempts, exact native carrier bytes/unchanged parent input,
and all three successful legacy root/concept/configuration cases. Both independent correctness
and design reviewers inspect the concrete D4/oracle delta and report no remaining required source
findings. They perform no edits or runtime probes; final component evidence review stays open.

Final sequential run `components-2818662324514cbd912d73ca1dd4d134` runs Store affected families,
then complete Host, then complete Store, stopping on failure. Commands, logs, TRX and explicit
exits are preserved separately; each successful stage verifies all nine recorded source/test /
project SHA256 pins unchanged. Environment sidecar records native Windows, short TEMP/TMP and
actual non-elevated shell state. No clean full qualification has started.

Final affected Store is terminal61passed/0failed/0skipped, exit0 (6m10s) in the components
root above. All61 individual outcomes/unique test identities agree with counters; no errors,
timeouts, aborted or unexecuted cases. All9 reviewed pins remain unchanged. Together with
affected Host125/0 this clears affected families, including source-setter conflicts and the
new complete-wrapper safety case. Complete Host now runs, then complete Store; no complete
component verdict or full qualification is yet claimed.

Complete Host in the same components root settles379passed/0failed/0skipped, exit0 (1m37s).
All9 source/test/project pins remain unchanged. Design reviewer independently reconciles379
unique passing outcomes and reads the actual normal-shell environment sidecar. Complete Store
has started; final component acceptance and clean qualification are still pending.

## Complete native component results

Final components root above is terminal, all original exits0:

| Scope | Passed | Failed | Skipped | Duration |
|---|---:|---:|---:|---|
| Affected Host (prior final Host source) | 125 | 0 | 0 | 39s |
| Final affected Store | 61 | 0 | 0 | 6m10s |
| Complete Host | 379 | 0 | 0 | 1m37s |
| Complete Store | 320 | 0 | 0 | 8m59s |

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --filter 'FullyQualifiedName~WindowsPublicationTests|FullyQualifiedName~WindowsMetadataTests|FullyQualifiedName~PublicationPreservesExistingConceptDirectoryAccess' --blame-hang-timeout 5m --blame-hang-dump-type none --logger 'trx;LogFileName=store-affected.trx' --results-directory <components-evidence>
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --blame-hang-timeout 5m --blame-hang-dump-type none --logger 'trx;LogFileName=host-full.trx' --results-directory <components-evidence>
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --blame-hang-timeout 5m --blame-hang-dump-type none --logger 'trx;LogFileName=store-full.trx' --results-directory <components-evidence>
```

Coordinator independently reconciles every final outcome/definition/count and unique identity,
with zero errors, timeouts, aborted or unexecuted cases. `verified-components.json` preserves the
summary; all9 pins below remain unchanged before/after the sequential run. No current owned
test/Relate process remains. Correctness reviewer independently reconciles the same evidence and
approves the bounded repair for commit/clean qualification with no remaining required findings.
Design final evidence review also approves with no remaining required findings. Neither reviewer writes code or runs tests/probes.

### Reviewed source/test/project SHA256 pins

| Path | SHA256 |
|---|---|
| `src/Shared/WindowsInheritanceCarrier.cs` | `25EDEEDF82994D3A120D7C3A0E43A6F22E1A72C7244463FFEEC33C16B64201DE` |
| `src/Constellate.Mind.Host/Constellate.Mind.Host.csproj` | `CD82EEE9FA35071AFDBEB42FF53922CCD8E840B706720371DCFD550573B5C48B` |
| `src/Constellate.Mind.Host/WorkspaceInitialization.cs` | `0092D548B7AED26722B9AD0CE282DA8357432CF4AB26557D8162F5A1768CC262` |
| `src/Constellate.Store.Relate/Constellate.Store.Relate.csproj` | `BEA74004A83820610188AC11592DCA5AE75430F39F03B7A644D324E559AD201B` |
| `src/Constellate.Store.Relate/MindExport.cs` | `0C36D23CDF97BE57969C4965388D21321A0460A1E8670B5F552EFCE5D38FA580` |
| `src/Constellate.Store.Relate/MindPublicationAccess.cs` | `480210B7B525E6D22668DF80071401C4DA5F8D21E19E1FCE0AFBE2CE47678FCA` |
| `tests/Constellate.Mind.Host.Tests/WorkspaceInitializationTests.cs` | `C06547A2C28CE3D92421D469BBF1E3446E54F3CB2EF04C062C858C321E8A5E2F` |
| `tests/Constellate.Store.Relate.Tests/WindowsPublicationTests.cs` | `3C3B68AF3857A13E61019FE0C68AE89ADF131860741518F7789608187E0F6DDB` |
| `tests/Constellate.Store.Relate.Tests/WindowsMetadataTests.cs` | `478135EBA7A109D7D8850BA8FB1C5994E4E0AD7B82C9BA48E66C187C8D4257CC` |

Not run at this checkpoint: new clean full solution qualification, qualification/helper/kit/replay/failure stages, current-source Linux/macOS bodies, native GUI, new-person/clean-machine acceptance, formal freeze, notices closure or final release. Both original failed Windows runs and every interim attempt are preserved.

Both final independent reviews are closed with no required findings. Design also independently
reconciles execution identities and original failed-run archive hashes; correctness verifies
primary-error, publisher identity, recovery and later-user-edit guarantees. The shared helper
adds no public contract/project layer and unsupported shapes fail closed. Only the mechanical
final evidence/tracker update follows their approval; the9 code/test/project pins stay unchanged.
Next: reviewed commit, independent clean short checkout, repeat normal-shell short-temp Git/link
prerequisites, then the original full qualification command once. The live tracker stays in the
development checkout so it can update without altering the frozen qualification source.
