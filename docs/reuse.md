# Reuse disclosure

The main window design and the App's shared-memory route use the official
Relate product mark as the store identifier. On 4 December the published
PNG matched the tracked `src/Constellate.App/Assets/RelateMark.png`
byte for byte, with SHA-256
`7B869E5BEC5A32A158E0D0F19D565A1B9BB3C9C7C72E4E50E3D02041FA29ED99`.
The desktop executable and title bar use an original Constellate mark.
[Main window design](main-window-design.html) · [Official product mark](https://relatedb.ai/apple-touch-icon.png) · [Contest rules, section 8](https://relate.devpost.com/rules)
The DemoBrain `src/DemoBrain.App/MainWindow.axaml` workbench chevron and
`strategy/demobrain/img/workbench/today-live.jpg` header were inspected as
read-only references. The artwork and interaction were implemented in Constellate.

Build-start session, 15 November 2026. No file or source implementation was copied or closely
adapted from a reference project. Constellate's skeleton, test code and contract drafts were written
fresh from its design. The sole copied file is demo/seed.cypher, copied byte for byte from this
repository's lab/09-agentmemory-on-relate/seed.cypher as requested; it is not a reference-project import.

## Read-only reference consultation

| Project / files consulted | Licence or status | What was learned; what changed |
|---|---|---|
| AgentMemory: AGENTS.md, Directory.Build.props, global.json, AgentMemory.slnx, .github/workflows/ci.yml | MIT under its root LICENSE and LICENSING.md map | Shared build settings, SDK pin and restore/build/test ordering; a fresh net10.0-only skeleton and three-OS CI were written, with warnings as errors also in tests. |
| AgentMemory: src/AgentMemory.Neo4j/Infrastructure/{Neo4jDriverFactory,Neo4jSessionFactory,Neo4jTransactionRunner,SchemaBootstrapper,MigrationRunner}.cs and Schema/Migrations/0005_fact_merge_key.cypher | MIT | Driver/session ownership, transaction boundaries and idempotent schema structure; no storage implementation was imported or built. |
| AgentMemory: src/AgentMemory.McpServer/Tools/ConversationTools.cs, tools/AgentMemory.McpHost/Coding/CodingToolDefinitions.cs, docs/coding-contract.md | MIT | Explicit tool schemas and documented receipts/errors; Constellate's draft follows its own six operations and leaves wire choices OPEN. |
| DemoBrain: docs/TRACE-FORMAT.md, src/DemoBrain.Engine/Model/VisualizationEvents.cs, src/DemoBrain.Engine/Scenarios/ScenarioScript.cs, src/DemoBrain.Tracing/TraceReplay.cs, and JSON-line write locations in TraceStore.cs | Private reference; no root licence file | A data-only event stream and replay approach; no source copied, no dependency added, no private file included. Constellate keeps its own SceneEvent shape and must not silently discard bad events. |
| DemoBrain (agent-memory-dotnet/demobrain): src/DemoBrain.AgentMemory/Settings.cs (SettingDefinition, SettingsCatalog, SettingsStore) and src/DemoBrain.App/SettingsDrawer.axaml(.cs), 7 December 2026 | Private reference; no root licence file | The pattern of DemoBrain's settings catalog: each setting defined once (key, group, title, one line of help, kind, optional environment variable, when it applies), with the panel, the saved file and the help built from that one list; an environment variable wins and the panel says so; a filter box; Defaults. Constellate's `AppSettings.cs` and `SettingsPanel.cs` were written fresh with Constellate's names and settings; no code, markup or file was taken. Also learned on 7 December from `src/DemoBrain.App/MainWindow.axaml` (around line 259, the drawer's placement and transitions), `SettingsDrawer.axaml.cs` (`Show`) and `MainWindow.axaml.cs` (its Ctrl+, key): the drawer's opening and closing and its button. It slides in from the right over the inspector, translateX from off its width to 0 with a cubic ease-in-out over 0.28 s and opacity over 0.2 s, out of reach of the pointer while closed, and a key opens it. `SettingsPanel.Show` and `MainWindow.Settings.cs` were written fresh: Constellate's panel is 430 pixels wide, leaves the tree when the slide ends, comes and goes at once with Less motion, opens with Ctrl+, or Cmd+, on macOS (through the window platform's command key) and closes with Escape, the focus moving into the panel and back to the gear. The window's remembered place was written fresh from the owner's description; no place-remembering code was found in the DemoBrain checkout read. |

The existing lab test used AgentMemory 2.3.1 and Neo4j.Driver 6.3.0 from NuGet unchanged. The new
replay acceptance test references Neo4j.Driver 6.3.0; test infrastructure uses xunit 2.9.3,
xunit.runner.visualstudio 3.1.4 and Microsoft.NET.Test.Sdk 17.14.1. No reference-project path appears
in a project file. AgentEval is only named in the future track E brief; no package or code from it
was added today. Relate 1.0.1's Windows binary was downloaded for the preflight and checksum-verified;
the binary and its test databases are local ignored files.

No reference repository was written to, built, run or had its Git state changed. The design wins
over reference patterns: one served Relate database, Constellate's ledger vocabulary, exact composer
words, no agent approval tool, no models in the ledger write path, and authored data labelled as such.

## Taken

None. No reference file is proposed for import. Any later copied or closely adapted file needs an
entry naming its project, source path, licence and changes in the same change.

## 18 November: memory foundation package/API consultation (in progress)

The selected published packages are AgentMemory.Neo4j, AgentMemory.Core and transitive
AgentMemory.Abstractions 2.3.1. Root reads their cached NuGet manifests: each declares MIT and
repository commit e3af52ecb0d01647474aa562f823787427b895a0. They are package dependencies,
not reference-project paths. The umbrella package/extraction stack is not selected.

The owner consults the reference README.md, docs/getting-started.md and docs/schema.md read-only,
plus published 2.3.1 XML/API and embedded Cypher metadata for supported durable Message/Conversation
fields and the public transaction-runner seam. No package assembly is executed during this
inventory. The fresh adapter borrows Constellate's existing driver; no reference file is copied.
It uses explicit transactions instead of the reference's driver ownership/automatic retry pattern.
Relevant read-only files are src/AgentMemory.Neo4j/Infrastructure/{ServiceCollectionExtensions,
Neo4jOptions,Neo4jDriverFactory,INeo4jDriverFactory,Neo4jSessionFactory,INeo4jSessionFactory,
Neo4jTransactionRunner,INeo4jTransactionRunner,SchemaBootstrapper,MigrationRunner}.cs;
Repositories/{Neo4jMessageRepository,Neo4jConversationRepository,Neo4jRecordMapper}.cs; and
Queries/{MessageQueries,ConversationQueries}.cs (all under the ordinary MIT area).
README.md, docs/getting-started.md, docs/schema.md, LICENSE/LICENSING.md and public model/options/
service/repository interfaces supplied registration, field and ownership facts. Published package
XML/embedded queries remain the authority for the pinned 2.3.1 API. Constellate's runner/profile/
provenance/provider code is fresh. Runtime acceptance is recorded in the memory foundation review.
No reference project is written to, built, run or has its Git state changed.

The design wins: one Relate store/Host writer, exact immutable Interaction provenance, memory as
a rebuildable index, no extraction/approval by a model. Existing local Ollama bge-m3 supplies
embeddings; availability probes on public rule/query text are not general recall-quality evidence.

## 16 November: read-only contract analysis

The tool-contract reviewer also read AgentMemory's coding-service client sources:
Client/CodingTurnHook.cs, CodingHookHttp.cs, CodingHookContext.cs and CodingSessionStartHook.cs,
plus CodingApi.cs, CodingRememberRequest.cs, the CodingWriteJob definition, coding sample templates
and docs/coding-contract.md. These MIT source files were inspected to identify the helper's actual
profile/recall/remember field and status expectations. Findings are proposals in
docs/contract-decisions-v1.md, not copied source or a verified compatibility implementation.
No reference project was written to, built, run or had Git state changed.

The same reviewer subsequently inspected CodingAnchors.cs and Client/CodingHookAnchors.cs to
verify optional recall anchors and their bounds; this remained read-only source inspection.

## 16 November: implemented package and protocol use

- Neo4j.Driver 6.3.0 and official ModelContextProtocol.AspNetCore 2.4.0 are package dependencies;
  Constellate's ledger/dispatcher code is fresh. The fixed checkpoint queries originate in this
  repository's design/lab, not an imported reference implementation.
- The published AgentMemory.McpHost 2.3.1 package (MIT AND Apache-2.0 package licence) is downloaded
  unchanged as test infrastructure and executed in isolated helper tests. Coding hook client,
  renderer/config/session normalization and native hook samples were consulted read-only; no
  reference checkout was built/run/copied. Measured compatibility and limits are documented in
  src/Constellate.Recorder.Hooks/AgentMemoryCompatibility.md.
- VS Code local endpoint discovery, state protocol and browser client documentation/implementation
  were read-only references for a fresh BCL C# read client. Official AHP lifecycle/subscription
  specifications supplied protocol names. No VS Code file was imported or executed.
- DemoBrain's custom-control, replay and headless-test patterns were inspected for the fresh
  Avalonia app. No private reference code or asset was copied.

Third-party font asset: JetBrainsMono-Regular.ttf v2.304 was downloaded from official JetBrains
upstream, with SIL Open Font License 1.1 in src/Constellate.App/Assets/Fonts/OFL.txt. The font is
embedded unchanged; licence words are retained, with one trailing-space formatting cleanup.
Avalonia 12.1.6 and its Inter font package are NuGet dependencies. No reference-project file is
proposed under Taken, and no project references an external source folder.

## 16 November: Copilot quota diagnostics

GitHub.Copilot.SDK 1.0.31 is used unchanged from NuGet in track F (MIT package licence).
Its package pins Copilot CLI/runtime 1.0.109 and acquires/checksums the native RID archive during
build. The bundled CLI has its own GitHub Copilot CLI licence; redistribution requires the
unmodified runtime as part of an application with material additional functionality and retention
of its licence/notices. Final packaging must retain those runtime and third-party notices; the
CLI is not re-licensed by Constellate's source licence. No runtime binary is committed to Git.

SDK XML/props and GitHub's official usage/billing guide supplied the quota API/sentinel fields.
No source implementation was copied. AgentMemory's coding-clients.md, coding-contract.md and
CodingMemory sample inventory were consulted read only for capability/provenance distinctions;
they supplied no quota implementation. The SDK's missing-field defaults are explicitly unverified
diagnostics and cannot drive gauges; see src/Constellate.Budget/QuotaReader.md.

## 16 November: AgentEval behavior checks

AgentEval 1.0.0-rc.2 is an unchanged NuGet dependency (MIT package licence), including its Core and
Abstractions packages. The read-only reference consultation inspected the moved Abstractions
contracts and trace/tool assertion sources to locate the published assertion surface; no file was
copied or reference checkout built/run. Fresh Constellate adapters assert an observed read_decision
before an exact artifact version and compare actual control bytes. They do not infer model use,
transport acknowledgement or absence of intermediate edits. See
src/Constellate.Checks/BehaviorChecks.md. No external project path or second database was added.

The same unchanged GitHub.Copilot.SDK 1.0.31 package and pinned CLI 1.0.109 now support C's owned
empty-session lifecycle. Its sources/DTO documentation informed fresh isolation, observation and
cleanup code; no SDK source was copied. The separate SDK/CLI licensing and final notice-retention
requirements above apply to C as well. The first isolated headless probe created/deleted one empty
session without a prompt or tools; strict binding failed safely and remains unproven.

## 17 November: first-party historical writer acceptance fixture

The test-only fixture at `tests/Constellate.Store.Relate.Tests/Fixtures/LegacyStoreV1/` imports
nine unchanged assets from this repository's commit `5f71a04ea415439351cad322caf0199ceabd524e`.
This is Constellate's own Apache-2.0 source; the original `LICENSE` Git blob is
`261eeb9e9f8b2b4b0d119366dda99c6fd7d35c64`. No external reference-project file is copied.

| Original source path | Fixture file | Changes |
|---|---|---|
| `src/Constellate.Store.Relate/RelateMindStore.cs` | `RelateMindStore.cs` | None |
| `src/Constellate.Store.Relate/LedgerProjection.cs` | `LedgerProjection.cs` | None |
| `src/Constellate.Store.Relate/LedgerCommands.cs` | `LedgerCommands.cs` | None |
| `src/Constellate.Store.Relate/LedgerReads.cs` | `LedgerReads.cs` | None |
| `src/Constellate.Store.Relate/MindExport.cs` | `MindExport.cs` | None |
| `src/Constellate.Store.Relate/RelateProcess.cs` | `RelateProcess.cs` | None |
| `src/Constellate.Store.Relate/WorkspaceBootstrap.cs` | `WorkspaceBootstrap.cs` | None |
| `src/Constellate.Contracts/schema.cypher` | `schema-v1.cypher` | Filename only; bytes unchanged |
| `tools/relate/releases.json` | `releases-v1.json` | Filename only; bytes unchanged |

The fixture's `provenance.json` records original Git blobs, SHA-256, byte lengths and embedded
resource names. All nine historical assets retain their exact original blobs. The new test-only
project compiles the seven source files with a fixed whitelist, a unique assembly name and an
external alias; schema/release resources retain their original logical names. The outer test
project excludes the nested source tree from its compile glob. Exact-path attributes preserve
historical bytes across checkouts. No source is rewritten, stubbed or loaded by a runtime compiler.

The test exercises the actual old writer's positive v1 write, current migration, then the same
old writer's refusal and unchanged stored facts. It uses current compatible Contracts/Mind and
the existing Neo4j.Driver 6.3.0 dependency. This proves historical implementation behavior on
current dependencies, rather than execution of an identical historical release binary. No
network source fetch, external source path or reference-project execution is introduced.

## Published memory bootstrap recovery audit (25 November 2026)

Read-only consultation of AgentMemory.Neo4j 2.3.1, MIT, exact package repository provenance
`e3af52ecb0d01647474aa562f823787427b895a0`: infrastructure SchemaBootstrapper, MigrationRunner,
Neo4jOptions and registration; base schema/migration and canonical/owner/period backfill queries.
Both independent reviewers audit the existing configured bootstrap's replay behavior. No source
file or implementation is copied, adapted, built, executed or changed in the reference project.
Constellate's bounded startup helper and native protocol regression are written fresh against
published interfaces and its own existing fixture/proxy pattern. The package remains unchanged;
there is no external project/path dependency or extension activation. The audit covers additive
DDL AND guarded migrations/backfills, not a claim of DDL-only bootstrap. A package/options change
requires a new audit before retaining the exact-Outdated single retry.

## 25 November: unchanged Copilot CLI root notice

The 2,955-byte GitHub Copilot CLI 1.0.109 root LICENSE.md is preserved unchanged under
tools/release/notices/copilot-cli-1.0.109. It is the separate GitHub Copilot CLI License,
not SDK MIT metadata or Constellate's Apache-2.0 license. SHA256:
B9680937E10425BF19862908856C16ED274E6B81A1368BD62BE7A757EAB21628.

Source: the exact SDK 1.0.31-acquired CLI 1.0.109 runtime archive, with original CLI package
metadata and SDK props/targets retained in H12's reviewed private evidence. The adjacent
notice.json records the upstream versioned release URL pattern and exact notice pin. No
implementation, binary or reference-project file is copied. No wording/line-ending change
is made. Current upstream main has different section 8 wording and is not substituted.

New replay-kit tooling copies that notice only when published CLI core content matches the
actual versioned SDK build-cache metadata and expected license. It records the CLI separately
from SDK package declarations. This repairs root notice omission; nested notices, service
terms, eligibility and redistribution conditions remain unresolved. No whole-payload rights
or release approval is inferred. Original qualified kits are retained unchanged.

## 3 December Relate 1.0.1 root notice

The qualification builder preserves the [tagged Relate Apache-2.0 license](https://github.com/relatedb/relate/blob/v1.0.1/LICENSE)
with its original Relate Authors attribution. Source Git blob
`6250afdda4cf757d3de0abb0d56e1530e8cce489`, 11,348 bytes, SHA256
`AC87D12E27D69F09130A7B4178E48E995AB131E4B476AA188E58FFAC7ED7FAB3`.
The copy under `tools/release/notices/relate-1.0.1/LICENSE` is byte-identical.
The kit records the notice beside the platform-specific executable identity and includes
the license in its manifest inventory. The tagged source has no `NOTICE` or
`THIRDPARTY-NOTICES.md` at its root. The binary dependency notices introduced by later
[Relate releases](https://github.com/relatedb/relate/releases) do not establish notices
for this earlier pin. That review stays open.

The kit also preserves [an archive of source dependency notices](../tools/release/notices/relate-1.0.1/source-dependency-notices.zip).
It contains 420 original notice files for the 210 registry crate versions
in the five target-specific resolutions of the tagged CLI. Its inventory
records the normal and build-only dependencies, exact Cargo archive
checksums, declared license expressions, and the archived notice hashes.
Six files absent from four crates come from the Git commits recorded
inside those packages. The tagged Cargo lock SHA256 is
`DD3C9A344D151CA2DFE2684D63C0B2C409418D02D614D790F2EED5C1A7C006EB`.
The five pinned binaries contain embedded paths for 83 distinct registry
crate versions. Each matches a retained notice and the normal dependency
graph for its target. Exact static link maps and full redistribution review
remain open. [Binary and loader review](reviews/2026-12-03-relate-binary-host-requirements.md)

## 3 December embedded font notices

The builder exposes the existing JetBrains Mono 2.304 OFL notice as a kit file.
The earlier Windows qualification build contained the tracked regular font and its
existing OFL text byte-for-byte in the App assembly.

The bundled `Avalonia.Fonts.Inter` 12.1.6 assembly includes an Inter 3.019 regular
face matching the [exact Avalonia source](https://github.com/AvaloniaUI/Avalonia/blob/cf8e564674700348947e93ab19105f27afe859a9/src/Avalonia.Fonts.Inter/Assets/Inter-Regular.ttf),
Git blob `8d4eebf20665d5ae746c622a2bd42274b54d2bf1`. Its embedded font metadata
reports OFL 1.1. The builder pins that Avalonia assembly and preserves the
[Inter v3.19 license](https://github.com/rsms/inter/blob/v3.19/LICENSE.txt), Git blob
`ff80f8c615684e796c37ab5ff82a9b31d7390d6e`, SHA256
`4D7D9C95E7D7F2F0EBF76D5E0B344826B74E903A34028EE18AB54BB639E45906`.
The notice inventory records both typefaces separately from the Avalonia package declaration.
It also lists the Lato OFL file already present in the published QuestPDF assets.

## 3 December QuestPDF dependency notices

The replay kit preserves `ExternalDependencyLicenses/*.txt` from the pinned
QuestPDF `2026.2.4` NuGet archive. It keeps all twelve dependency notices and
their accompanying `readme.txt` byte for byte in the package-relative notice
directory. The archive SHA256 is
`8E0057524F806123CCAEE412BC1490CBCA8539973B04C65EB90CAAEF8EFCC525`.
The files stay in the built kit and appear in both its package notice
inventory and payload manifest. The broader per-target native review remains
open. [Pinned QuestPDF package](https://www.nuget.org/packages/QuestPDF/2026.2.4)

### 4 December QuestPDF Windows runtime notices

The QuestPDF 2026.2.4 Windows x64 payload includes four DLLs that match
signed MSYS2 archive members byte for byte. The builder preserves the
publisher's files alongside the existing QuestPDF notices. It checks the
six native QuestPDF payload hashes before copying the notices for these
four DLLs.

| MSYS2 package version | DLLs in the kit | Publisher files |
| --- | --- | --- |
| GCC libraries 15.2.0-8 | `libgcc_s_seh-1.dll`, `libstdc++-6.dll` | `COPYING.LIB`, `COPYING.RUNTIME`, `COPYING3`, `README` |
| winpthreads 13.0.0.r338.gc1c6b0ff3-1 | `libwinpthread-1.dll` | `COPYING` |
| zlib 1.3.1-1 | `zlib1.dll` | `LICENSE` |

The kit inventory records the versions, archive hashes, signing key and
DLL hashes. The Windows profile (`tools/release/notices/questpdf-2026.2.4/win-x64/runtime-notices.json`)
ties each notice to its archive and published component. The complete
native dependency and redistribution reviews remain open.

### 8 December QuestPDF left out of the downloads

The owner decided on 8 December 2026 that QuestPDF stays out of the downloads
([release notices, item 3](reviews/2026-12-08-release-notices.md#3-questpdf-native-components-and-their-bundled-assets)).
No download carries QuestPDF, its native libraries, the MinGW runtime DLLs or
the Lato fonts since then, so none of the notices in the two sections above is
copied. The six MSYS2 publisher files and the Windows profile left
`tools/release/notices/questpdf-2026.2.4/`, which no tool reads any more; they
are in the history, for example at commit `3fa1f33`.

## 3 December Windows x64 Copilot search notices

The replay kit copies nine unchanged notices associated with two
verified Windows x64 binaries from Copilot CLI 1.0.109. The
[notice pins](../tools/release/notices/copilot-cli-1.0.109/win-x64/search-notices.json)
give the exact shipped executable hashes, notice lengths and hashes.

| Component | Notice origin and files |
|---|---|
| tgrep 1.2.7 | Tagged source at `70c3b0a7cd2c3becae0d613fc08df6b74a483731`, root MIT `LICENSE` and vendored ignore's `COPYING`, `LICENSE-MIT` and `UNLICENSE`. [Tagged source](https://github.com/microsoft/tgrep/tree/70c3b0a7cd2c3becae0d613fc08df6b74a483731) |
| ripgrep 15.0.0 | Published Windows x64 MSVC archive, `COPYING`, `LICENSE-MIT` and `UNLICENSE`. The GNU archive contains the same notice bytes. [Official release assets](https://github.com/BurntSushi/ripgrep/releases/expanded_assets/15.0.0) |
| PCRE2 10.45 | The upstream release archive's `COPYING` and `LICENCE.md`. The pinned Copilot ripgrep reports this version with JIT. [Official release](https://github.com/PCRE2Project/pcre2/releases/tag/pcre2-10.45) |

The copied files retain their upstream bytes and versioned paths in the
notice inventory. The tgrep comparison found equal PE contents after
excluding the checksum field, certificate directory entry and final
certificate data. The bundled ripgrep differs from both public Windows
executables under the same comparison. Its exact downstream build and
complete embedded dependency notice sets remain open. Only notice files
are copied into Git.

## 3 December Linux x64 Copilot search notices

The Linux x64 profile copies `COPYING`, `LICENSE-MIT` and `UNLICENSE` byte
for byte from ripgrep's published 15.0.0 Linux x64 musl archive. They retain
the upstream public-domain and MIT notices. The archive files have different
line endings from the Windows release files, so the Linux profile pins its
own copies. The profile uses the same four tagged tgrep notices and two
PCRE2 10.45 notices listed above. Only these three new notice files are
copied into Git. [Linux profile](../tools/release/notices/copilot-cli-1.0.109/linux-x64/search-notices.json) ·
[Official ripgrep release assets](https://github.com/BurntSushi/ripgrep/releases/expanded_assets/15.0.0)

## 4 December macOS Copilot search notices

The two Mac profiles reuse the four tagged tgrep notices and three
ripgrep notices above. Both published ripgrep macOS archives have the
same three notice bytes as the Linux profile. The PCRE2 10.46 release
archive contains `COPYING` and `LICENCE.md` with the same bytes as the
existing 10.45 notices. The Mac kit records 10.46 and uses its own
versioned destination. The profiles pin the executables supplied by the
existing SDK download. This change adds no third-party binaries or notice
copies to Git. [Mac search notice verification](reviews/2026-12-03-copilot-search-notices.md#4-december-macos-search-helper-notice-pins) ·
[PCRE2 10.46 release](https://github.com/PCRE2Project/pcre2/releases/tag/pcre2-10.46)

## 4 December Avalonia package notice

The replay kit preserves the unmodified upstream Avalonia MIT
`licence.md` from tag `12.1.6`, commit
`cf8e564674700348947e93ab19105f27afe859a9`. The 1,096-byte file has Git
blob ID `41951805ac6a5cdb91373db7725fbaa9c004d912` and SHA-256
`213814D306090074D234D760239FF0F67EB9B8D20EEFB4D5631BB39DBE0B769B`.
[Upstream license](https://github.com/AvaloniaUI/Avalonia/blob/cf8e564674700348947e93ab19105f27afe859a9/licence.md) · [Avalonia release](https://github.com/AvaloniaUI/Avalonia/releases/tag/12.1.6)

The builder associates that single copy with each listed
`Avalonia*/12.1.6` dependency after checking the literal MIT declaration
and repository commit in its restored NuGet metadata. The separately
versioned ANGLE package and embedded Inter fonts retain their own notices.

## 4 December managed Copilot SDK notice

Both replay-kit profiles preserve the publisher's unchanged MIT
`LICENSE` from Copilot SDK tag `v1.0.31`, public commit
`15de061c7c871e34698a74e353e9afbf0250a1a3`. Its Git blob is
`28a50fa22639e32febe14e4ffc7a732b0ba8c90a` and its SHA-256 is
`2510B446BC1F0CF9702453075D20CD88631E20E5642658EDB7325D9C1EB534F7`.
[Publisher license](https://github.com/microsoft/copilot-sdk/blob/15de061c7c871e34698a74e353e9afbf0250a1a3/LICENSE) · [NuGet package](https://www.nuget.org/packages/GitHub.Copilot.SDK/1.0.31)

The builder checks the package's published project URL and MIT
declaration, then compares the deployed .NET 10 assembly to the restored
NuGet file. The package names the `github/copilot-agent-runtime` commit
`6bbff9d354a12fec60642daefce48628722b4ae6` as its build repository. The
notice inventory records it separately from the public license commit.
Build-source equivalence and the downloaded Copilot CLI's separate
redistribution review remain open.

## 4 December Neo4j driver and MCP C# SDK notices

The kit preserves four upstream files byte for byte, bound to the
published packages and their tagged source commits.

| Packages | Source commit | Preserved files |
| --- | --- | --- |
| `Neo4j.Driver` 6.3.0 | `f8a4020c589489a92c969856d6a624619080d276` | `LICENSE` and `NOTICE`. [Neo4j driver source](https://github.com/neo4j/neo4j-dotnet-driver/tree/f8a4020c589489a92c969856d6a624619080d276) |
| `ModelContextProtocol`, `ModelContextProtocol.Core` and `ModelContextProtocol.AspNetCore` 2.4.0 | `4cbf42ef107763f0bc75c358af8cb2dfe47a769a` | `LICENSE` and `THIRD-PARTY-NOTICES.txt`. [MCP C# SDK source](https://github.com/modelcontextprotocol/csharp-sdk/tree/4cbf42ef107763f0bc75c358af8cb2dfe47a769a) |

Each restored NuGet manifest declares Apache-2.0 and the exact commit
above. `Neo4j.Driver` reports the repository's address in `projectUrl` and
leaves the repository URL attribute absent. The MCP packages report both
their project website and source URL. The builder verifies those fields
and the deployed .NET 10 DLL against the restored package. It records each
matched assembly and one shared copy of the two MCP notice files. Final
redistribution review remains open.

## 4 December .NET Extensions notices

Six `Microsoft.Extensions` packages reuse the `.NET Foundation` MIT
`LICENSE` and `THIRD-PARTY-NOTICES.TXT` from their exact NuGet build
commits. The two files have the same Git blobs at both commits, so the
kit carries one byte-exact copy of each and records each version's source
separately. The license blob is `793ac5e0f2032449e529d1d11a44d95630321efb`.
The third-party notice blob is `ac67471b6e5d8e36d2bcc8ad29182442b3d42af7`.

| Version | Packages | NuGet build source |
| --- | --- | --- |
| 10.10.0 | `Microsoft.Extensions.AI`, `Microsoft.Extensions.AI.Evaluation`, `Microsoft.Extensions.AI.Evaluation.Quality`, `Microsoft.Extensions.Compliance.Abstractions`, `Microsoft.Extensions.VectorData.Abstractions` | `02107c65bab30aad9e35b5133ed643eaa77bccd8`. [Build source](https://github.com/dotnet/extensions/tree/02107c65bab30aad9e35b5133ed643eaa77bccd8) |
| 10.11.0 | `Microsoft.Extensions.AI.Abstractions` | `25f07afa51034e37b334210642d7dc5f191c142d`. [Build source](https://github.com/dotnet/extensions/tree/25f07afa51034e37b334210642d7dc5f191c142d) |

The public `v10.10.0` tag points to `294665a5ec4eceaa245388cfb70883ea01881081`
and contains the same two notice blobs. The inventory uses the commit
reported by NuGet. The builder verifies each deployed .NET 10 assembly
against its restored package. Final redistribution review remains open.

## 4 December additional managed package notices

The kits preserve the following notices from the exact Git commits named
by the restored NuGet packages. Humanizer's Bytes and Inflections notices
accompany its root license. YamlDotNet's libyaml notice keeps its upstream
CRLF bytes. The inventory binds each staged assembly to the runtime asset
selected by the app's `.deps.json`, including `Humanizer.dll` for
`Humanizer.Core`.

| NuGet package | Upstream files |
| --- | --- |
| `FuzzySharp` 2.0.2 | `LICENSE`. [Source](https://github.com/JakeBayer/FuzzySharp/blob/53b71acd66e53a4ff9f4229348de48295f99c0a5/LICENSE) |
| `Google.Protobuf` 3.30.2 | `LICENSE`. [Source](https://github.com/protocolbuffers/protobuf/blob/43e1626812c1b543e56a7bec59dc09eb18248bd2/LICENSE) |
| `Humanizer.Core` 2.14.1 | `LICENSE`, `src/Humanizer/Bytes/LICENSE` and `src/Humanizer/Inflections/LICENSE`. [Source](https://github.com/Humanizr/Humanizer/tree/3ebc38de585fc641a04b0e78ed69468453b0f8a1) |
| `MicroCom.Runtime` 0.11.6 | `LICENSE`. [Source](https://github.com/kekekeks/MicroCom/blob/76785efcafd91b5902fd19dd11145f6dd655b7b4/LICENSE) |
| `Tmds.DBus.Protocol` 0.94.1 | `COPYING`. [Source](https://github.com/tmds/Tmds.DBus/blob/b4a7fed0b878f74cb54f7cca84d2889af4e596ba/COPYING) |
| `YamlDotNet` 16.3.0 | `LICENSE.txt` and `LICENSE-libyaml`. [Source](https://github.com/aaubry/YamlDotNet/tree/ae480660f4fb26f3eb0b41c1d1fcf21c0e9d9e73) |

The restored packages declare MIT except `Google.Protobuf`, which declares
BSD-3-Clause. The builder checks that declaration and the package's
repository commit before staging its notice files. Final redistribution
review remains open.

## 4 December Agent Framework, PDFsharp and MigraDoc notices

The three Microsoft Agent Framework 1.27.0 packages and the two
PDFsharp/MigraDoc 6.2.4 packages declare MIT and omit the repository commit
in their NuGet manifests. The kit compares the deployed assemblies to the
restored package assets and records the literal product versions read
from the assemblies. Both publishers' notices remain byte-exact.

| Packages | Assembly build commit | Notice source |
| --- | --- | --- |
| `Microsoft.Agents.AI`, `Microsoft.Agents.AI.Abstractions` and `Microsoft.Agents.AI.Workflows` 1.27.0 | `4d1674b78951d6fd127ada532660514637f906e9` | The matching `dotnet-1.27.0` tag's MIT `LICENSE`. [Source](https://github.com/microsoft/agent-framework/blob/4d1674b78951d6fd127ada532660514637f906e9/LICENSE) |
| `PDFsharp` and `PDFsharp-MigraDoc` 6.2.4 | `362d80539100d2d5bba04d58dd13ae14e12cd780` | The publisher's `v6.2.4` tag at `9c3863a71b12067ff36e68a92c1a1f260114e2d1`. It provides the root MIT license and the BigGustave notice. [Release source](https://github.com/empira/PDFsharp/tree/9c3863a71b12067ff36e68a92c1a1f260114e2d1) |

The PDFsharp public tag and reported assembly build commit differ. The
inventory preserves the public release notices and keeps their provenance
separate from the observed assembly build. Twelve portable PDBs matched
their package archives and corresponding assemblies. All 916 recorded
repository document entries match the public tag byte for byte. The
other 49 entries are generated build files. Full build equivalence and
final redistribution still require review.

## 4 December AgentMemory payload and notice

The published `AgentMemory.Abstractions`, `AgentMemory.Core` and
`AgentMemory.Neo4j` 2.3.1 packages supply three assemblies to each rehearsal
kit. Neo4j also supplies 19 migration files through its NuGet content
assets. The assembly and migration bytes match the archives, and all 19
migrations match source commit `e3af52ecb0d01647474aa562f823787427b895a0`.
The publisher's signed `AgentMemory.McpHost` 2.3.1 NuGet package carries
`licenses/MIT/LICENSE` and copies of all 22 files. The release builder
checks their hashes against the runtime payload and supplies the package's
MIT notice once for the three library dependencies. The archive is a
packaging input. The kit receives only the applicable notice from it.
[Payload verification](tracks/H-release-candidate.md#agentmemory-notice-preflight) · [Publisher licence map](https://github.com/joslat/agent-memory-dotnet/blob/e3af52ecb0d01647474aa562f823787427b895a0/LICENSING.md)

## Relate's WebAssembly build in the explorer

The constellation page (`docs/explore/`) loads `@relate/relate-wasm` 1.5.0 (Apache-2.0, published by the Relate
project) from a pinned jsDelivr address when a visitor presses Run. The package is not copied into this repository.
The spike that established how it can be used is in `docs/reviews/2026-12-05-relate-wasm-spike.md`.

## 5 December: outside repositories' agent-instruction files (data)

`demo/outside/relate.rl`, `goose.rl` and `browser-use.rl`, and `docs/explore/data/outside-relate.json`,
`outside-goose.json` and `outside-browser-use.json`, hold the text of the agent-instruction files of three
public repositories, read from bare clones with `git log`, `git ls-tree` and `git cat-file` only by
`tools/buildgraph/Build-OutsideGraph.ps1`. No code of those repositories was copied, built or run.

| Project / files | Commit | Licence | What changed |
|---|---|---|---|
| relatedb/relate: `AGENTS.md`, `CLAUDE.md` in every commit | `bd56080d070f730d76c90dc3d85ba3daef1478b1` | Apache-2.0 | Split at headings into rules; each rule's text kept verbatim as a `Revision`. Subjects cut to prefix and pull-request number. |
| block/goose: `AGENTS.md`, `CLAUDE.md`, `.cursorrules`, `.github/copilot-instructions.md`, commits since 1 September 2025 and the earlier commits the graph needs | `fa09753f35bfbfc42686c79b2f7e59268ceb9e56` | Apache-2.0 | As above; two file names in a folder named `authors` replaced by a hash. |
| browser-use/browser-use: `AGENTS.md`, `CLAUDE.md`, same scope as goose | `f109c3840bbbc707277928d5ffc0b3d3626f261b` | MIT | As above. Its MIT copyright and permission notice is reproduced in full in `THIRD-PARTY-NOTICES.md`. |

The attribution each licence asks for is in `THIRD-PARTY-NOTICES.md` at the root.

## 7 December: the owner's two macOS files (M1)

The owner left two files in `docs/cross-platform/` of the main checkout, written for the owner earlier by Claude:
`MacSupport.cs` and `macos-build.yml`. They are the owner's own, carry no third-party licence, and are not
committed (they stay untracked where the owner put them). Neither was pasted in; each idea below was written fresh
for this code base and its design.

| Owner's file | Taken | Where, and what changed |
|---|---|---|
| `MacSupport.cs`, `FixPathForGuiLaunch` | Asking the login shell (`$SHELL -ilc`) once for its PATH, then adding `/opt/homebrew/bin`, `/usr/local/bin`, `~/.local/bin`, `~/.npm-global/bin`, `~/.dotnet/tools` | `MacPlatform` in `src/Shared/Platform/UnixPlatform.cs`, behind the `PlatformHost` seam and tested on Windows. The shell's output is read with a real deadline (the original read to the end before its timeout could apply), the process's own PATH comes first (rule 5), relative entries are dropped, and the tree is stopped on timeout. |
| `MacSupport.cs`, `RunSmokeTestIfRequested` | `--smoke-test <folder>`, a picture the app renders itself with `RenderTargetBitmap`, `diagnostics.txt`, `result.txt` with `OK` or `FAIL`, exit 0 or 1 | `src/Constellate.App/SmokeTest.cs`: it opens the keyless replay of `demo/recordings/first-live-claude`, waits for the first screen rather than a fixed time, fails a one-colour picture and an opening window that says the recording is unavailable, and names the Relate binary it found. |
| `macos-build.yml` | Self-contained publish per chip, the `.app` and its `Info.plist`, ad hoc signing unless Developer ID secrets exist, the smoke test through `open -n`, a DMG with a READ ME FIRST, optional notarisation | Merged with the existing `.github/workflows/macos-app.yml` (two jobs), started by hand only. The bundle is built by `tools/macos/New-MacBundle.ps1` from `tools/macos/Info.plist`; Relate is fetched with `tools/relate/Get-Relate.ps1` into `Contents/Resources/relate` and is not re-signed, because the app checks its pinned SHA-256. No push or tag trigger and no release step. |

## 7 December: fonts in the architecture picture and its film

`docs/images/architecture/build_architecture.py` subsets two typefaces under the SIL Open Font License 1.1 and puts
them in the picture and in its film. Subsetting makes a Modified Version under the licence; neither font declares a
Reserved Font Name, and the subsets are named `Constellate Inter` and `Constellate Mono` in the files' CSS. Each
subset keeps the font's copyright and licence name records.

| Font | Source | Licence | Where it is used, and what changed |
|---|---|---|---|
| Inter 4.001, regular (400) and semibold (600); Copyright 2016 The Inter Project Authors ([rsms/inter](https://github.com/rsms/inter)) | The Latin woff2 files `inter-latin-400-normal.woff2` and `inter-latin-600-normal.woff2` in the video kit's fonts folder (name table: `Version 4.001;git-66647c0bb`) | OFL 1.1 | Subsets of only the characters the picture and the captions use: embedded as base64 in `docs/images/architecture/architecture.svg` (with a notice comment) and so drawn in `architecture.png`; written as `docs/images/brand/intro/arch-v2/assets/fonts/inter-400.woff2` and `inter-600.woff2`, and the same in `arch-v2-short/assets/fonts/`, each beside `OFL.txt`, and so drawn in the two rendered films (`constellate-architecture-v2.mp4` and `constellate-architecture-v2-short.mp4`, in the video kit) |
| JetBrains Mono 2.304, regular; Copyright 2020 The JetBrains Mono Project Authors ([JetBrains/JetBrainsMono](https://github.com/JetBrains/JetBrainsMono)) | This repository's `src/Constellate.App/Assets/Fonts/JetBrainsMono-Regular.ttf` (disclosed above, with its `OFL.txt`) | OFL 1.1 | The same subsetting, with its ligatures left out so that a command line keeps its characters: embedded in `architecture.svg`; written as `docs/images/brand/intro/arch-v2/assets/fonts/jetbrains-mono-400.woff2` and the same in `arch-v2-short/assets/fonts/` |

The notice for both is in `THIRD-PARTY-NOTICES.md` at the root.

## 8 December: Relate's smiling mark and Relate's colours on getconstellate.dev

| What | Source | Licence or status | Where it is used, and what changed |
|---|---|---|---|
| `docs/images/brand/relate/relate-face.svg`, Relate's coloured arch with eyes, a smile and two sparkles | <https://relatedb.ai/>, taken on 8 December 2026 at the owner's request into the video kit (`D:\Constellate\video\brand\relate\`) | Neo4j's mark; nominative use to say what Constellate is built on, as the contest rules (section 8) allow: "only to identify the Product", not modified | Copied byte for byte (SHA-256 `3a3f4381…5be107`); shown whole through `<img>`, with clear space, on each part Relate powers on the site's Architecture and Built on Relate pages, never inside or touching the Constellate logo. Since 8 December also embedded whole, as an image, in the architecture pictures for the film and the site (`images/architecture/architecture-constellate*.svg` and `.png`, by `build_architecture.py --relate`). [`images/brand/relate/SOURCE.md`](images/brand/relate/SOURCE.md) |
| Relate's colours: `#8FE3E8`, `#8FCB62`, `#002B43`, and `#0A6190`, `#145439` in the light scheme | The stylesheet of relatedb.ai on the same day (the kit's `base.css`, its `--brand` and `--success` in each theme, and its favicon's navy) | Colour values; no file taken | Written into `docs/assets/site.css` as Relate's tokens, used only on what Relate powers, always beside Relate's mark or name |
