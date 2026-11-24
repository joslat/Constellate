# H11 native qualification handoff and portability

24 November 2026. The user requested continued goal work and asked whether the code/architecture
review was complete. The broad review and required fixes remain closed in their inspected scope;
platform/release acceptance is separate. This increment stays inside H11 tooling, with no production
C#, contracts, package declarations or reference-project changes.

## Changes and targeted validation

- Trusted OS temp directories now resolve normal aliases before prospective physical-child exclusion
  checks. The original alias regression fails, then passes; helper33/0 on Linux. An alias resolving
  inside an excluded source/kit root is refused before creating children. Payload/source aliases
  remain strict. This removes a known Mac portability obstacle without claiming native Mac execution.
- The publish-failure fixture now uses a generated .NET10 apphost with its DLL/deps/runtimeconfig,
  compiled by the real SDK before PATH interception. Windows no longer omits exit42/log-obstruction
  tests. Actual Linux artifact/failure21/0 against the prior qualified kit; Windows remains unrun.
- `Invoke-ReplayKitQualification.ps1` provides one command for a clean native checkout. Optional
  full tests first acquire/verify/bind Relate, then restore/build/test and reconcile current TRX
  evidence. Tooling stages compose the existing helper/builder/relocated verifier/failure tests.
  Source identity, distinct requested/started/completed test states and original stage failures
  remain explicit. Prior Relate binding is restored. Dirty source is allowed only for tooling-only
  qualification; a dirty full-suite attempt is refused before evidence creation.
- Qualification13/0 validates the actual result reader with complete and malformed synthetic TRX,
  including duplicate/unlinked/partial/skipped/failed/unsafe XML cases. Actual copied entrypoints run
  against an owned scratch repository whose ignored output root is redirected; both refuse before
  writing and leave the target unchanged. An initial test-array construction mistake was corrected;
  it is not a product regression or native-platform witness.

Independent correctness/design review closes the targeted source findings: trusted temp scope,
native fixture ownership, first-PATH-tool selection, prospective evidence/binary checks before writes,
Relate-before-tests, primary stage-error preservation, individual test result attribution and source
binding. Final clean end-to-end evidence is recorded in the execution tracker after it completes.

The first tool-only end-to-end candidate exits0 with helper33/artifact21, both relocated21/22 replay
routes, passing24/exact provenance/stale1/2/original-child absence/unchanged payload. It honestly records
dirty source and solution tests not requested. It is not the clean full-suite branch's acceptance.

## Clean full command result

Implementation commit `25fde4fcd45e7cff5993667227777522ad845505` runs the complete command on native
Linux with SourceClean=true and original exit0. All eleven fresh suites reconcile **2,864 executed/
passed,0 failed,0 not-executed** with individual definition/result linkage. Restore/build/Relate stages
pass; helper33, native failure/artifact21 and qualification-evidence13 all pass. Both relocated replay
routes retain authored21/recorded22,passing24,exact full provenance and original-child closure. All612
payload files stay unchanged. All305 recorded build inputs match the committed source bytes.

Manifest SHA256: `A0B90BC665C339A454AABF6125A1E131EA48E9E6C87706D23D46A08194D9E416`.
Evidence root: `.relate/native-qualification/353d2b3b0655435aa43133f7bb8c6c1a/`.
The coordinator checked final counters, stage exits, source/input/manifest identity and clean status
mechanically after the independent source reviews, following execution rule5's proportionality policy.
No new production C# was changed or architecture acceptance widened by this tooling increment.

The dashboard's stale B/G3 and F/D7 pending-summary wording is corrected to the already recorded
acceptance (1ad292a and95e3c08), with current Linux counts kept distinct from historical Windows facts.
This is record reconciliation, not newly performed model/native/manual acceptance.

## Native execution and discovery

Run from a clean checkout of the intended revision:

```powershell
pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1 -RunSolutionTests
```

See [the tooling instructions](../../tools/release/README.md) for prerequisites and the retained result.
No model key or harness login is needed for this deterministic qualification workflow.

Current GitHub runner/Actions discovery was attempted read-only with existing authentication.
Both API requests return Forbidden; an unauthenticated connectivity check fails at CONNECT403 before
an HTTP response. Current network policy permits Git destinations but omits `api.github.com`.
An additive draft requirement for that one hostname is saved, preserving the package-manager presets
and existing custom rules. Saving the draft does not change the running policy, authorize credentials,
prove API access or start CI. No token values were inspected or requested and no hosted workflow ran.
The user can review/save the setting and publish the environment configuration; retry API discovery
only after a meaningful runtime change. Existing GH variable presence does not establish API permission.

Native Windows availability is an outstanding user-input/runner prerequisite; the user was offered
local PowerShell execution or an accessible runner while independent work continued. Native macOS
was already unavailable in the delivery record. Full B7/H11/platform/human usability/notices/freeze/
release gates remain intact; no historical native incident cause is inferred from Linux passes.
