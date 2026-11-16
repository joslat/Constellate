# B7: workspace initialization and connector configuration

Active within the unfinished live phase. B5/C2/C13 and the backend gate are verified; C7 quota
availability is not a dependency. Follow execution-rules.md. B7 remains open until its remaining
integration requirements have evidence; this first source slice does not close full initialization.

## First source slice

B owns Mind.Host source and tests in its mind-host worktree. Add `init --workspace PATH` and a
small plan/apply implementation using bounded filesystem operations. Root owns checked-in root
configuration, launch wiring, App/Store integration and README changes. Do not edit those folders
from B or touch the user's actual repository configuration while implementing the library/tests.

- Resolve the repository's home checkout through Git's common directory; working data belongs
  under its `.relate/`, while each linked worktree retains its own `.mind/` and instructions.
  Use structured Git arguments and bounded read-only discovery; init must not reset Git state.
- Preflight every managed target before applying changes. Refuse malformed/duplicate/conflicting
  configuration, redirected paths and concurrent changes. Preserve original bytes and unrelated
  values/instructions. A second identical init is a byte-identical no-op. Partial application or
  cancellation must retain recoverable evidence without silently losing newer user edits; do not
  claim a multi-file transaction or stronger filesystem guarantees than the implementation proves.
- Generate `.relate/.gitignore` with `*`; leave the root `.gitignore` alone. Generate/merge
  `.mind/.gitignore` using the pinned export policy `.cypherlite/` and `*.lock`. Do not put a
  README or invented Decision/Revision/User Interaction into the Markdown store.
- Add one clearly managed instruction block to AGENTS.md; preserve everything else. Preserve an
  existing CLAUDE.md import of AGENTS.md and add the import only when absent. No story-specific
  assumption, approval, credentials or private path belongs in these files.
- Merge only the owned `mcpServers.constellate` entry in workspace `.mcp.json`. Preserve unrelated
  entries. An existing conflicting entry is a conflict, not permission to replace it. Use portable
  stdio fields and the four actual Mind tool names; no approval or source-write tool is added.

The portable nonsecret launch definition uses `dotnet`, a literal `${CONSTELLATE_MIND_HOST_DLL}`
argument, then `bridge --connection-env CONSTELLATE_MIND_CONNECTION`. The trusted launcher supplies
the DLL path and private descriptor environment only to its child. Do not expand/store those values
during init. Native Copilot supports braced environment references in command/arguments/environment;
do not copy editor-only `${input:...}` or `${command:...}` fields into this portable file.
See [the official MCP reference](https://code.visualstudio.com/docs/agents/reference/mcp-configuration#environment-variable-references).

Add the minimal `bridge --connection-env NAME` entry form, retaining the existing direct
`bridge --connection PATH` interface. Read only the bounded variable name's descriptor path, then
reuse the existing descriptor/loopback/bearer/one-registration checks. Missing handoff fails closed.
No current-session lookup, shared workspace grant, registration, credential creation, model call,
agent launch or user-rule approval is introduced. Configuration is not attachment or a delivery.

## Hook and harness boundary

C2 proves helper compatibility; it is not the C9 production hook adapter. Do not manufacture active
hook entries pointing at missing executables or invent a disable flag. Preserve all existing hook
and harness settings. Provide a small merge seam only where needed; C9 supplies real Copilot hook
requirements later. Additional harness configuration belongs with its ordered adapter work. The
eventual init command must cover the design's full configuration list when those adapters exist;
these requirements remain tracked, not cut.

## Tests and acceptance for this slice

Use meaningful fresh-repository and linked-worktree tests; identical second init; byte/value
preservation; malformed/duplicate/conflicting config; redirection/traversal; cancellation and
concurrent edits; recoverable partial application; no decision or grant creation; missing env
handoff; and generated bridge invocation against an authenticated test host with cross-session
rejection. Inspect actual generated JSON and run the existing Host suite. No Copilot, model, native
UI or global/user-profile configuration is needed. Record exact commands, outputs and omissions.
Freeze the owned diff for independent correctness/design reviews; the owner fixes findings.

## Remaining full initialization requirements

The audit found no operational A API to load/rebuild the working store from `.mind`; a directory
alone is not restoration. App startup also creates fresh run storage instead of reopening the
design's stable workspace store. Root must coordinate those A/D changes and their real Relate,
restart/clone and imported-word/provenance/hand-edit-as-proposal evidence. No new approval may be
invented during import. These remain required before full B7 design acceptance. Actual clean-clone
harness attachment, production hooks and the complete live story also retain their own gates.

No domain contract amendment is required for this filesystem/configuration slice. A later store
integration amendment must be recorded and independently reviewed before downstream use.
