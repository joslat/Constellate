# Release-readiness inventory, 19 November 2026

Scope: read-only inventory after Presence was accepted and pushed at
`20c9b9933c6f0a84d6d79c63deb6cebe7f5e592f`. This is not a feature-freeze or release acceptance.

## Evidence and next package

Root, app_file_approval and lifecycle_design_review inspected remaining task dependencies,
replay entry points and retained incidents. contract_event_review is auditing the accepted
first-live evidence for safe curation. The App worktree's thirteen accepted Presence hashes
still match freeze `2F90A3CEEBD65834122606A31EEA91B4DDAA98B05770634B8D20EC004A66CAA3`.
No worktree branch, source, runtime or account was changed by the inventory.

There are fifteen unfinished/deferred milestones: ten planned, three blocked and two deferred.
The smallest eligible next package is [H3-A](../tracks/H-release-readiness.md). Its C8/D6
prerequisites are accepted. The shipped replay currently always loads authored events even
though Host already supports recorded dispositions. H3-A joins safe first-live curation to an
explicit public recorded-input route without a new model/account run. Keep the fresh frozen-build
recording as H3's separate remaining obligation.

## Available runners and limitations

Root's `Get-Command` inventory found .NET, Git, gh, WSL, Docker CLI, ffmpeg, tar and Python.
`dotnet --list-sdks` includes the pinned SDK10.0.400. The current user's WSL registry has zero
distro children; executable presence alone proves no usable distro.

An initial sandbox Docker read was denied. The same narrow read under the normal owner ran:

```powershell
docker version --format '{{json .Server}}'
docker image ls --format '{{.Repository}}:{{.Tag}} {{.ID}}'
```

The existing daemon reports Docker29.5.2, Linux/amd64, kernel6.18.58.1-microsoft-standard-WSL2.
Existing images do not include a .NET SDK image. No daemon/service/container/VM/UI was started,
no image was pulled, and no Linux test ran. A Linux runner is potentially available; qualification
must still use actual Linux binaries/runtime/filesystem. No macOS runner has been established.

## Release prerequisites and retained incidents

Full portable B7 remains required before H6. Reuse B10's Windows R8 assertion map; do not rebuild
the twelve journeys. Current integrated native OS qualification and incident dispositions remain.

| Retained incident | What remains unknown |
|---|---|
| Hosted Windows initializer refusal at CI44097583475/ba9afa7 | Missing paired descriptors and pre-clone refusal cause; later final-state containment does not prove uninterrupted File.Replace confidentiality. |
| Native Relate readback access violation at CI43829509124/43869560195 | Exit0xC0000005 remains failure despite complete-looking JSON; later quiet runs do not prove a fix. |
| Separate readback cancellation, original10141 | No captured stdout and unproved cause; keep separate from the access violation. |
| Native Git cancellations,91238/24286/68007 | Four workers/later greens do not establish a reliability repair; preserve the five-second pre-start budget and original observations. |

See [B7](../tracks/B-stable-reopen-acceptance.md),
[initializer evidence](2026-11-17-nested-initializer.md),
[native readback](2026-11-16-relate-native-readback.md) and
[process repeatability](2026-11-18-native-process-repeatability.md).

Run a complete current solution workload when the release candidate is fixed, retaining all
expected suites, original exits and source hashes. Do not sum scoped green runs into that result.
On a recurrence, retain the first failure and classify the measured boundary before a narrow
reviewed repair. A quiet complete run needs an explicit risk disposition, not a historical-cause claim.

A9→H4 snapshot, H5 packages/checksums/notices, B7→H6 fresh-environment proof, H7 video/assets and
H8 README/release/submission remain open. Whole H requires evidence that a new person ran the
documented command. Actions is optional infrastructure; native platform acceptance is not.

## Verification boundary

This inventory ran only source/status/hash/tool/daemon reads. No new build, test, recovery check,
harness, account/provider request, native/manual UI, snapshot/package or clean-person run occurred.
Correctness/privacy curation and both implementation audits are pending for H3-A. Fixed dates
and submission/publication boundaries remain unchanged.
