# B7: Windows inherited permission preservation

Status: required actual-repository permission regression OPEN. This remains within the B7
configuration package; full `.mind` restoration/stable App startup waits for its resolution.

## Accepted evidence and actual configuration

Corrected CI43972294710 atbe3c6b1 completes success, attempt1. Root verifies decoded logs for
Windows133667286510, macOS133667287084 and Linux133667287094: each has11 suites,1,373 passed,
0 failed/skipped, build/freshness pass. The earlier21-failure macOS run remains retained.

Actual command:
`dotnet src/Constellate.Mind.Host/bin/Release/net10.0/Constellate.Mind.Host.dll init --workspace C:\git\joslat\Constellate`.

The first sandbox call exits1/init_failed before any managed write. A read-only exact sanitized
Git discovery returns128/dubiousownership. Owner comparison is false in the sandbox and true
under the normal process identity. Under that verified owner identity the same initializer exits0
with configured_unbound twice. No global Git setting is changed. All five managed SHA-256 values
are unchanged between successful calls; only one private recovery run exists. CLAUDE stays
byte-identical, and AGENTS preserves its original9035-byte prefix/hash. MCP has only literal
nonsecret environment handoff and four approved tools; `.mind` has only its ignore policy.
Both independent reviewers accept these actual generated contents. No session, grant, rule,
approval, Relate store, SDK/model run or native UI is created by init.

## Newly observed permission boundary

After replacement the sandbox cannot read AGENTS, although it could read it before init and the
normal owner still can. Read-only ACL structure under the normal identity:

| File | Inheritance protected | Inherited rules | Explicit rules |
|---|---|---:|---:|
| AGENTS.md after replacement | false | 1 | 0 |
| Unchanged CLAUDE.md | false | 7 | 0 |
| Newly created .mcp.json | false | 7 | 0 |
| Ordinary existing Host source peer | false | 7 | 0 |

The exact pre-init AGENTS ACL was not snapshotted, so it is not fabricated from those peer
values. Actual before/after readability and the post-init counts are observed. Private staging
inheritance surviving Windows replacement is the diagnostic lead; a controlled regression must
establish the source cause. Prior tests established explicit-DACL preservation, not this inherited
target case. Actual contents review is not an ACL-preservation acceptance claim.

## Bounded repair

The owner is activated in the mind-host worktree for a meaningful Windows inherited-parent ACL
RED, the smallest safe publication correction, affected/full Host checks and both frozen-source
rechecks. Preserve existing target access/inheritance, private displaced recovery and newer user
edits. Do not weaken Git/sandbox trust, alter global security settings or mutate actual Root ACLs
as part of the worker repair. Root will restore its affected file only after a proven narrowly
scoped method is reviewed. No private backup/probe/transcript is read by the reviewers.

Generated Root configuration remains frozen. The progress fingerprint now includes its MCP,
CLAUDE and `.mind` ignore inputs so later material configuration changes cannot leave the
dashboard falsely current. No product tests are added for that small manifest-path change;
the existing generator freshness/validation checks verify it.

## Controlled reproduction and handle proof

Owner original47667 terminates exit1:1 failed/0 passed,1.06seconds. An owned unprotected target
with inherited grants changes its access descriptor after real initialization; setup succeeds.
This is behavioral RED for the permission boundary, not another Git ownership failure.

The retained metadata-only BCL handle is then empirically compatible with actual File.Replace's
replacement sharing behavior. A targeted run terminates0:4/0/0,1.66seconds, covering the inherited
target, prior protected-DACL success/error paths and a data race. Original/observed displaced
access descriptors are retained privately before backup protection, null DACLs reject, and ACL
restoration is through the original publication object handle rather than the live target path.
Required later atomic-C bytes/DACL and ACL-change conflict cases, affected/full Host checks and
both final source reviews still remain. No actual Root ACL is altered by this proof.

Both independent reviewers separately close the small Root progress-manifest change with no
required findings. They verify exactly three public configuration paths are added, `.relate`
is excluded, recorded suite totals sum1,373 and current status keeps inherited permissions/full
B7 open. The earlier actual generated-content closures stand. These reviews execute no product
tests, generator, runtime or ACL change. Root's own Stamp/Check and whitespace checks pass.
