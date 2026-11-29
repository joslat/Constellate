# Proposed schema-only JSON string framing of an opaque task ID

29 November 2026. Proposal only; no implementation, build, test, native preparation or paid
attempt admitted. Sourcecc954a9 remains clean. M15 failed at its first read_handover argument:
the known21-unit ID lost its five-unit prefix at the decoded native boundary. Source sends
the full ID unchanged and already has an explicit opaque/preserve-prefix policy. No source
wiring defect or upstream origin was identified. This is an input-clarity experiment, not
a confirmed bug fix. Cost reconciliation remains required before any further paid attempt.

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

Tentative20cases/7methods, prospective100inputs/698fullcases/250methods:
5real-child round trips (ASCII, astral Unicode, quotes/backslashes, edge whitespace, CRLF/tabs);
5raw/default path isolation cases;2unpaired-surrogate fail-closed cases;5controlled fixture
refusals (shortened/wrong ID, null, object, array, number);1composed enabled-manifest/helper/
Host/Relate cohort plus default absence;1strict parser/malformed opt-in before key lookup;
1protocol rejection of the known M15 suffix. Assert selected policy and unchanged restrictions.

Tests first with minimal ignored seams, meaningful missing-feature RED, then affected/current
component checks and two independent correctness/design reviews. Root owns all execution.
These tests establish local transport only; model decoding/compliance remains unproven.
Native model and production07/full qualification08 require their actual gates and reconciled
allowance. No mock result, alias acceptance or model-effectiveness claim closes a gate.