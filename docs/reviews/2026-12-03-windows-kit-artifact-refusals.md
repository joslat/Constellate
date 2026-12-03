# Windows kit artifact and confinement checks

The first retained native Windows kit came from `3f0c1a5` and contains
669 payload files. The release tools at `849f9bc` match the kit source
revision. The relocated manifest SHA-256 is
`2808D50C22B16C27B0037C0ACDDE60D248753F6442A23FD2B1F9EA1B88C97443`.

```powershell
pwsh -NoProfile -File tools/release/Test-ReplayKitFailures.ps1 -KitDirectory $kit -ManifestSha256 $manifestSha256
```

The stage exited 0 with **21 passed checks** and empty stderr. The
native fixture preserved publish exit 42 and its diagnostics on failure,
including when a file obstructed the supplemental log directory.
The builder preserved an existing output sentinel and declined to
promote failed output. The verifier rejected a mismatched manifest
hash, a changed payload and a relative path with parent-directory
segments. All 670 original files, including the manifest, retained
their sizes and SHA-256 digests. The exact result receipt SHA-256 is
`D10CA8299F4102DA83A82CB3338B9EF7B8E40DD1B0617372368683F9DA346C04`.
Private receipts are in `.relate/release-artifact-refusal-20261203`.

## Refresh on the Memory keyboard candidate

The same command passed **21 of 21** checks on the relocated, clean
`cb9845c` Windows kit, with exit 0 and empty stderr. The release scripts
at `7ce7bf7` match both `cb9845c` and the earlier `849f9bc` verifier.
The suite ran the native publish-failure fixture, retained the original
exit and diagnostics, and refused the wrong manifest hash, changed
payload and parent-directory entry. All 670 original paths, sizes and
SHA-256 digests matched before and after the run.

The manifest SHA-256 is
`1FBCE288D95E0268C993F9C3DA9020E34F72D12B9D0F8F732F16021CFD50AAD1`.
The result receipt SHA-256 is
`A45099A5D36A7B94809C00C95852FF79AC78C9A1F851A85CE5FBEB5DDEA404C8`.
Private receipts are in `.relate/d9-memory-focus-20261203/05-artifact-refusals`.
The Windows link evidence below retains its original scope.

## Windows link capability

Two disposable junction checks exercised the current Windows
confinement code. The real replay verifier refused the junction used
as a kit root before reading through it. The inventory helper refused
a junction below its root. The original kit manifest and the separate
target sentinel remained intact.

The same shell refused both file and directory symbolic-link creation
with “A required privilege is not held by the client”. These are
separate cases required by the full native suite. Full confinement
remains pending an eligible Windows session. The probe changed no
Windows settings. Its receipt is in
`.relate/release-link-preflight-20261203`, with SHA-256
`CC2CCD1A572370B6E18E695189E2B0CAE0DDF3A6CCFCAB719C2E2902779538F7`.

This work verifies the artifact-failure stage and both junction
refusals within their scope. Both independent reviewers accepted
the exact artifact binding and scope. Full native qualification, the
human walkthrough, the frozen recording and final distribution remain open.
The original 29 November disk-capacity failure and bounded completion
remain documented separately.
[Earlier Windows qualification](2026-11-29-git-app-windows-verification.md)
