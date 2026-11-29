# Schema-only JSON string framing of an opaque task ID

29 November 2026. The bounded default-off experiment is locally ACCEPTED: source ce2b780,
integration b480ad7, focused57 and full702 component tests passed, both independent final
reviews accepted with no required findings. See ../reviews/2026-11-29-c9-task-json-framing.md.
The original scope was frozen as CB767773E9EF7CC696113FC026CFD681CAECBF869E26CCBCEE8B6DF638041515.
The requirements and original tests-first authority below remain the accepted scope.

M15 failed at its first read_handover argument: the known21-unit ID lost its five-unit prefix
at the decoded native boundary. Source sends the full ID unchanged and already has an explicit
opaque/preserve-prefix policy. No source wiring defect or upstream origin was identified.
This is an input-clarity experiment, not a confirmed upstream fix. Model benefit remains
unproven. Cost reconciliation is required before any further paid/native attempt; none is released.
Use one explicit default-off qualifier flag, --task-id-json, accepted only as the last10th
argument after the exact existing streaming/actual/private/cost syntax. Consume it locally;
do not add a vendor input protocol or --input-format flag. An internal schema-only bool
selects ordinary print stdin containing exactly one serialized JSON string, without BOM or
newline. The canonical TaskId, Host handover, ordinal receiver equality and permissions stay
unchanged. Never repair, prepend, normalize, alias, retry or fall back on a returned ID.

Pair the selected input with a policy that decodes that JSON string exactly once and uses
the canonical value as the task argument. It must not retain copy-the-entire-wire wording.
Keep the default raw policy byte-identical by factoring only the common continuation tail.
Strict UTF-8 validation must fail closed on malformed UTF-16 before serializer replacement;
valid Unicode, quotes, backslashes and nonblank edge whitespace must preserve the value.

Keep ordinary manifest output unchanged. In the selected mode, StdinDigest hashes actual
wire bytes and StdinTaskIdOnly=false (raw equality is no longer true). Add only selected
TaskInput metadata: WireEncoding=json-string-scalar-v1, WireDigest, CanonicalTaskDigest,
CanonicalUtf16Length, CanonicalTaskIdOnlyAfterOneDecode=true, StrictUtf8=true and Decode=exactly-once.
The whole manifest hash binds the choice; before any future model release, the actual
inspector must validate this honest distinction. Do not silently retain the old raw equality.

Five bounded files proposed:
- StandardCliLaunch.cs: selected schema bit, strict validation, wire text and paired policy.
- ClaudeHandoffOptions.cs: byte-identical default plus shared continuation tail/JSON policy.
- ClaudeFileSchemaQualification.cs: closed parser, controlled seam and selected manifest.
- ControlledHandoffFileChild.cs: tiny authored schema-only decoder; defaults unchanged.
  Existing child insists on raw stdin, so this is needed for an honest composed local cohort.
- New ClaudeFileSchemaTaskWireTests.cs: meaningful wire and unchanged-equality checks.

Reviewed24cases/7methods, prospective100inputs/702fullcases/250methods:
5real-child round trips (ASCII, astral Unicode, quotes/backslashes, edge whitespace, CRLF/tabs);
5raw/default path isolation cases;2unpaired-surrogate fail-closed controls;6controlled fixture
refusals (wrong ID, null, object, array, number and raw/unquoted wire);1composed enabled-manifest/helper/
Host/Relate cohort plus default absence;1strict parser/malformed opt-in before key lookup;
4protocol rejection rows (known M15 suffix, same-length altered ID, literal-quoted ID and double-encoded ID). Assert selected policy and unchanged restrictions.

Tests first with minimal ignored seams, meaningful missing-feature RED, then affected/current
component checks and two independent correctness/design reviews. Root owns all execution.
These tests establish local transport only; model decoding/compliance remains unproven.
Native model and production07/full qualification08 require their actual gates and reconciled
allowance. No mock result, alias acceptance or model-effectiveness claim closes a gate.
Both scope reviews accept the bounded design. Correctness coverage refinement is recorded above:
actual SAME child must decode exactly once for valid round trips; parent-only Serialize/Deserialize
is insufficient. The two malformed UTF-16 cases may be refused by earlier validation; label that
control honestly and do not claim a new encoder boundary was reached unless observed. Do not add
a general injection framework or contract change to manufacture this proof. No model efficacy claim.

Five-file feasibility is confirmed: the existing authored child may use one schema-only
private-config probe marker, decode its actual stdin once, compare ordinally to the authored
expected task, and exit before NativeSession/MCP/helper work. Emit only a bounded fixed
success witness plus digests/counts computed from that SAME decoded value/wire; no raw echo.
Tests must observe that original child and its wait/drains. The separate fixed21-unit composed
cohort keeps full helper/Host/Relate proof; transport-only probes claim none of those. The
qualifier selects ordinary JSON mode but never the probe. No new worker/entrypoint/framework.

Both scope reviews accept this bounded package. Root authorizes only tests-first minimum
ignored compile seams and the24authored cases on a fresh branch fromcc954a9. Root must run
meaningful RED before implementation. All paid/native work remains held for cost reconciliation.
