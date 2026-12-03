# Relate 1.0.1 source dependency notices

The candidate `f66ddf251ce63f7304a9cc2ddb15300afc3d6226` preserves
an [indexed Relate notice archive](../../tools/release/notices/relate-1.0.1/source-dependency-notices.zip)
beside the existing release license. The archive is 949,690 bytes,
with SHA256
`242EAC31EF180FDF2B77718B21738F58A48FE4BAEB09C802A50CD6FA26EFE8CE`.
Its index binds all 420 notice paths and hashes to source versions.

The public source archive identifies tag commit
`ef436ce10a54a43c8f84905bc45a8d053d99a0d8`. Its tagged Cargo lock
SHA256 is
`DD3C9A344D151CA2DFE2684D63C0B2C409418D02D614D790F2EED5C1A7C006EB`.
All five Constellate executable pins match the upstream checksum file.
[Official release assets](https://github.com/relatedb/relate/releases/expanded_assets/v1.0.1)

With Cargo 1.97.1, `cargo tree --locked -p relate-cli --target <triple>
--edges normal --format '{p}|{l}' --prefix none` and the same command
with `--edges normal,build` each exited 0 for every listed target. The
locked source resolutions used the tagged CLI manifest and default
features. The upstream release workflow used Rust 1.88.0 and
`cargo build -p relate-cli --release --target <triple>`. No Relate
binary was rebuilt for this audit.

| Rust target | Normal package versions | Normal and build package versions | Registry versions in the latter |
|---|---:|---:|---:|
| `x86_64-pc-windows-msvc` | 220 | 227 | 200 |
| `x86_64-unknown-linux-gnu` | 216 | 224 | 197 |
| `aarch64-unknown-linux-gnu` | 215 | 223 | 196 |
| `x86_64-apple-darwin` | 215 | 223 | 196 |
| `aarch64-apple-darwin` | 214 | 222 | 195 |

The union comprises 210 registry crate versions. Their original archives
all match the tagged lockfile, and 414 files came directly from those
archives. The four packages without notice files identify the exact Git
commits for six additional files. Each downloaded file matches its
upstream Git blob. All 210 packages now have at least one retained file.
The archive keeps per-target membership, the declared license expression
and the original notice bytes. The collectors never execute crate code.
[clipboard-win source](https://github.com/DoumanAsh/clipboard-win/tree/3b27cf2bfd1adcfa6e0264eb51c1025ddaf0f342)
[FlatBuffers source](https://github.com/google/flatbuffers/tree/a2cd1ea3b6d3fee220106b5fed3f7ce8da9eb757)
[rstar source](https://github.com/georust/rstar/tree/c8c5bf9e41468281d030869d409e3f67f1aaf5b7)
[Thrift source](https://github.com/apache/thrift/tree/60655d2de79e973b89fab52af82f9628d4843b0f)

A direct read of the pinned Windows PE found embedded source paths for
75 distinct crate versions. All 75 appear in its normal source graph.
The two independent reviews reproduced the archive, package checksums
and executable comparison. Source graphs can include build tooling and
unlinked code. The other native binaries were outside the direct
inspection, and exact binary link maps remain unavailable.

| Verification | Observed result |
|---|---|
| `Build-ReplayKit.ps1 -RuntimeIdentifier win-x64 -OutputDirectory <kit>` | Clean source, exit 0, 668 payload files, manifest SHA256 `4871F2EE27F5C0359ACC1C5D7BBAA942FEA8F88E1F5C07D68581B5980D5D4D84`. |
| `Test-ReplayKit.ps1 -KitDirectory <relocated-kit> -ManifestSha256 <hash>` | Authored 21 and recorded 22 replays exited 0 outside Git with 24 rows, exact approval, expected stale recipients and original-child closure. The kit bytes stayed unchanged. |
| `Test-ReplayKitRelateNotice.ps1 -KitDirectory <relocated-kit> -ManifestSha256 <hash>` | Five passed, zero failed. The caller-pinned manifest, binary, notice inventory, root license and source archive agreed. |
| `Test-ReplayKitCliNotice.ps1 -KitDirectory <relocated-kit>` | 18 passed, zero failed. |
| Five targeted refusal cases | Exit 1 for the earlier kit without source evidence, wrong manifest hash, changed notice archive, false complete-binary claim and inconsistent binary declaration. Each reached the intended check. |

The acquisition ledger, exact crate archives, independent recheck
inputs, collectors, original build and relocation reports, and refusal
records stay under `.relate/rc-kit-relate-closure-20261203`. This is
source notice preservation and Windows qualification evidence. The kit
reports `ReleaseReady=false`. The full redistribution review and actual
release gates remain open. No GUI, model or other native target ran.
