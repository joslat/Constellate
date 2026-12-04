"""Stage private replay inputs from an accepted Windows checkpoint run."""

import argparse
from hashlib import sha256
import json
from pathlib import Path
import re
import sys


ROOT = Path(__file__).resolve().parents[2]
TASK = "resume-import"
RULE = "import.checkpoint"
ROLES = {"Importer", "Control", "Proposer", "Fixer"}
SOURCE_FILES = {
    "Importer": ("ImportBatch.cs", "importer-r1.cs.txt"),
    "Control": ("SummaryExport.cs", "summary-export.cs.txt"),
    "Fixer": ("ImportBatch.cs", "importer-r2.cs.txt"),
}


def require(condition, message):
    if not condition:
        raise ValueError(message)


def digest(data):
    return sha256(data).hexdigest().upper()


def write_json(path, value):
    path.write_bytes((json.dumps(value, ensure_ascii=False, indent=2) + "\n").encode())


def pinned_inputs(args):
    raw = args.inputs.read_bytes()
    require(digest(raw) == args.inputs_sha256.upper(), "Staging input receipt differs from its reviewed SHA-256.")
    receipt = json.loads(raw)
    require(receipt["scope"] in {"historical-rehearsal", "frozen-live-run"} and
            all(re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+", receipt[name]) for name in ("claudeCodeCli", "relate")),
            "Expected a staging scope and the recorded Claude and Relate versions.")
    paths = {name: args.run_directory / name for name in (
        "final-bindings.json", "check-results.json", "native-results.json", "human-action.json", "reopen-query.json"
    )}
    paths.update({"canonicalExport": args.canonical_export, "directProof": args.proof})
    require(paths.keys() == receipt["sha256"].keys(), "Expected pins for the export, proof and all acceptance sidecars.")
    inputs = {}
    for name, path in paths.items():
        value = path.read_bytes()
        require(digest(value) == receipt["sha256"][name].upper(), f"Reviewed staging input changed: {name}.")
        inputs[name] = value
    return raw, receipt, inputs


def load_events(raw):
    last_seq = 0
    receipt_ids = set()
    source_ids = set()
    observed_workspace = None
    selected = []
    for row in map(json.loads, (line for line in raw.splitlines() if line.strip())):
        event = json.loads(row["eventJson"])
        seq = row["seq"]
        require(type(seq) is int and last_seq < seq and seq == event["Seq"],
                "Canonical event sequences must be increasing and match the export.")
        last_seq = seq
        workspace, source, receipt = event["Workspace"], event["SourceId"], row["receipt"]
        if observed_workspace is None:
            observed_workspace = workspace
        require(workspace and workspace == observed_workspace, "Expected one canonical workspace.")
        require(source and receipt and source not in source_ids and receipt not in receipt_ids,
                "Missing or repeated canonical receipt or source identity.")
        source_ids.add(source)
        receipt_ids.add(receipt)
        require(row["projection"] in {"applied", "raw-only"}, "Unrecognized event disposition.")
        if row["projection"] == "raw-only":
            continue
        require(event["How"] == "Observed" and type(row["late"]) is bool and
                row["exportState"] in {"not-applicable", "pending", "succeeded", "conflict"},
                "Expected observed applied checkpoint events with export and late metadata.")
        selected.append((event, row))
    require(selected, "Canonical export contains no applied events.")
    return observed_workspace, last_seq, selected


def accepted_inputs(directory, inputs):
    binding_bytes = inputs["final-bindings.json"]
    binding = json.loads(binding_bytes)
    revision = binding["source_revision"]
    require(binding["accepted"] is True and re.fullmatch(r"[0-9a-f]{40}", revision),
            "Expected a coordinator-accepted run and full launch revision.")
    hashes = binding["hashes"]
    require({"run.json", "trace.json", "correctness-review.json", "visual-review.json"} <= hashes.keys(),
            "Acceptance binding is missing the run, trace or independent review records.")
    run = None
    for name, expected in hashes.items():
        require(name == Path(name).name and name not in {".", ".."} and not any(c in name for c in "/\\:"),
                "Acceptance attachment names must remain in the run directory.")
        contents = inputs[name] if name in inputs else (directory / name).read_bytes()
        require(digest(contents) == expected.upper(), "An acceptance attachment changed.")
        if name == "run.json":
            run = json.loads(contents)
    require(run["source_revision"] == revision and run["accepted"] is True and
            run["human_approval_actual"] is True and run["no_mocks_verified"] is True and
            run["actual_recovery_rows"] == [23, 24], "Run acceptance differs from the checkpoint case.")
    checks = json.loads(inputs["check-results.json"])
    owner = checks["original_owner_terminal"]
    require(checks["no_control_rewrite"] is True and checks["all_four_bridges_disposed"] is True and
            owner["ExitCode"] == 0 and all(owner[key] is True for key in
            ("OriginalHasExited", "OriginalWaitCompleted", "StdoutDrainCompleted", "StderrDrainCompleted")),
            "Missing observed Control stability, bridge disposal or original owner closure.")
    native = json.loads(inputs["native-results.json"])
    require(native["source_revision"] == revision and native["task_only_evidence"]["user_payload"] == TASK and
            native["task_only_evidence"]["policy_does_not_include_rule_text"] is True,
            "Expected source-bound task-only Fixer evidence.")
    roles = native["roles"]
    require(len(roles) == 4 and {role["role"] for role in roles} == ROLES and
            all(role["result"] == "success" and role["bridge_disposed"] is True for role in roles),
            "Expected four successful native roles with observed closure.")
    models = {role["model"] for role in roles}
    require(len(models) == 1 and all(models), "Expected one reported model for the four native roles.")
    return revision, digest(binding_bytes), {role["role"]: role["canonical_session_id"] for role in roles}, models.pop()


def verify_checkpoint(selected, human, proof, native_sessions):
    events = [event for event, _ in selected]
    starts = [event for event in events if event["Kind"] == "SessionStarted"]
    require(len(starts) == 4 and {event["Payload"]["role"]: event["Session"] for event in starts} == native_sessions and
            len(set(native_sessions.values())) == 4 and all(event["Harness"] == "ClaudeCode" for event in starts),
            "Canonical starts differ from the four native Claude roles.")
    ends = [event for event in events if event["Kind"] == "SessionEnded"]
    require(len(ends) == 4 and {event["Session"] for event in ends} == set(native_sessions.values()) and
            all(event["Payload"]["exitCode"] == 0 for event in ends), "Expected a successful end for each role.")

    approvals = [(event, row) for event, row in selected if event["Kind"] == "InputAnswered"]
    require(len(approvals) == 1 and human["automation_typed_or_submitted"] is False,
            "Expected exactly one approved composer action with an independent observation.")
    approval, disposition = approvals[0]
    payload = approval["Payload"]
    revision, interaction = payload["Revision"], payload["Interaction"]
    captures = [(event, row) for event, row in selected if event["Seq"] == human["canonical_source_event"]]
    require(len(captures) == 1, "The observed composer turn is absent from the applied events.")
    capture, receipt = captures[0]
    require(capture["Kind"] == "TurnEnded" and capture["Seq"] < approval["Seq"] and
            receipt["receipt"] == human["receipt_id"] and capture["Payload"]["Interaction"] == interaction and
            interaction["id"] == human["interaction_id"] and interaction["author"] == "you" and
            revision["id"] == human["revision_id"] and revision["basis"] == "user-stated" and
            revision["state"] == "approved" and disposition["exportState"] == "succeeded" and
            payload["Decision"]["key"] == RULE and bool(interaction["text"]) and
            revision["text"] == interaction["text"] == human["exact_words"] == proof["approvedInstruction"],
            "Approved rule differs from the observed composer turn, export or direct Relate proof.")

    fixer = next(event for event in starts if event["Session"] == native_sessions["Fixer"])
    deliveries = [event for event in events if event["Kind"] == "ToolReturned" and event["Session"] == fixer["Session"] and
                  event["Payload"]["key"] == RULE and event["Payload"]["Revision"]["id"] == revision["id"]]
    require(fixer["Payload"]["Task"]["id"] == TASK and len(deliveries) == 1 and
            approval["Seq"] < fixer["Seq"] < deliveries[0]["Seq"] and
            deliveries[0]["Payload"]["tool"] == "read_decision" and
            deliveries[0]["Payload"]["basis"] == proof["deliveryBasis"] == "tool returned",
            "Expected the fresh Fixer to receive the approved revision through its tool.")

    file_events = [event for event in events if event["Kind"] == "FileWritten"]
    require(len(file_events) == 3, "Expected exactly three observed source versions.")
    files = {}
    for role, (name, _) in SOURCE_FILES.items():
        matching = [event for event in file_events if event["Session"] == native_sessions[role] and
                    event["Payload"]["Artifact"]["path"] == name]
        require(len(matching) == 1, "An observed source version is missing or ambiguous.")
        files[role] = matching[0]
    require(deliveries[0]["Seq"] < files["Fixer"]["Seq"], "The corrected file predates the approved rule receipt.")
    checks = [event for event in events if event["Kind"] == "CheckRecorded"]
    require(len(checks) == 2, "Expected exactly two recovery checks.")
    for event, role, passed, rows, missing in zip(checks, ("Importer", "Fixer"), (False, True), (23, 24), ([17], [])):
        check = event["Payload"]["Check"]
        require(event["Seq"] > files[role]["Seq"] and check["passed"] is passed and check["faultRow"] == 17 and
                check["boundary"] == "before" and check["rowCount"] == rows and check["missing"] == missing and
                event["Payload"]["Artifact"]["id"] == files[role]["Payload"]["Artifact"]["id"],
                "Recovery check differs from its recorded source, fault boundary or result.")
    require(checks[0]["Seq"] < approval["Seq"] and proof["rowsBefore"] == 23 and proof["missingBefore"] == [17] and
            proof["rowsAfter"] == 24 and proof["missingAfter"] == [] and proof["correctedRecipient"] == "Fixer" and
            proof["correctedFile"] == "ImportBatch.cs" and proof["controlRule"] == "summary.format" and
            proof["controlFile"] == "SummaryExport.cs" and proof["earlierRuleRecipients"] == ["Importer", "Proposer"] and
            proof["approvedBy"] == interaction["author"], "Direct Relate proof differs from the checkpoint case.")
    return {role: event["Payload"]["Artifact"] for role, event in files.items()}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("inputs", "canonical-export", "proof", "run-directory", "importer", "control", "fixer", "output"):
        parser.add_argument(f"--{name}", required=True, type=Path)
    parser.add_argument("--inputs-sha256", required=True, help="SHA-256 of the independently reviewed staging inputs receipt.")
    args = parser.parse_args()

    private = ROOT / ".relate"
    output = args.output.resolve()
    require(private.resolve() == private and output != private and output.is_relative_to(private),
            "Choose a fresh output directory under this checkout's private .relate directory.")
    inputs_raw, inputs_receipt, inputs = pinned_inputs(args)
    raw = inputs["canonicalExport"]
    workspace, fence, selected = load_events(raw)
    revision, acceptance_hash, sessions, model = accepted_inputs(args.run_directory, inputs)
    reopen = json.loads(inputs["reopen-query.json"])
    require(reopen["same_workspace"] is True and reopen["event_fence"] == fence and
            reopen["approved_words_unchanged"] is True and reopen["passing_path_unchanged"] is True and
            reopen["reseed_or_replay_used"] is False and reopen["new_model_or_start"] is False,
            "Expected a matching same-workspace reopen observation.")
    sources = verify_checkpoint(selected, json.loads(inputs["human-action.json"]), json.loads(inputs["directProof"]), sessions)
    payloads = []
    for role, path in zip(SOURCE_FILES, (args.importer, args.control, args.fixer), strict=True):
        artifact, name = sources[role], SOURCE_FILES[role][1]
        source_bytes = path.read_bytes()
        sha = digest(source_bytes)
        require(artifact["digest"] == "sha256:" + sha.lower(), f"The {role} source bytes differ from their recorded digest.")
        payloads.append(({"file": f"source-evidence/{name}", "sha256": sha, "artifactId": artifact["id"]}, source_bytes))

    output.mkdir(parents=True, exist_ok=False)
    (output / "source-evidence").mkdir()
    for artifact, contents in payloads:
        (output / artifact["file"]).write_bytes(contents)
    serialized = []
    for event, row in selected:
        receipt = {"Id": row["receipt"], "Workspace": workspace, "SourceId": event["SourceId"], "Seq": event["Seq"], "State": "committed"}
        metadata = {"Projection": row["projection"], "Export": row["exportState"], "Late": row["late"]}
        serialized.append(f'{{"Event":{row["eventJson"]},"Receipt":{json.dumps(receipt)},"Metadata":{json.dumps(metadata)}}}')
    contents = ("[\n" + ",\n".join(serialized) + "\n]\n").encode()
    (output / "events.json").write_bytes(contents)
    manifest = {
        "schemaVersion": 1, "eventsFile": "events.json", "eventsSha256": digest(contents),
        "workspace": {"id": workspace, "name": "Checkpoint Lab",
                      "tasks": [{"id": TASK, "goal": "Resume the checkpoint import safely"}],
                      "harnesses": [{"harness": "ClaudeCode", "name": "Claude Code"}]},
        "source": {"commit": revision, "launchCommit": revision, "originalEventsSha256": digest(raw),
                   "acceptanceProofSha256": acceptance_hash, "selectedSeq": [event["Seq"] for event, _ in selected],
                   "versions": {"claudeCodeCli": inputs_receipt["claudeCodeCli"], "reportedModel": model,
                                "relate": inputs_receipt["relate"], "platform": "Windows native"},
                   "limitations": [f"Private staging for replay and content review. Input scope: {inputs_receipt['scope']}.",
                                   "The applied events retain their observed order and original receipts. Raw-only records stay private.",
                                   "The replay presents stored observations and has no live authority."]},
        "artifacts": [artifact for artifact, _ in payloads],
    }
    (output / "staging-inputs.json").write_bytes(inputs_raw)
    write_json(output / "manifest.json", manifest)
    print(json.dumps({"sourceRevision": revision, "eventFence": fence, "selectedEvents": len(selected),
                      "stagingInputsSha256": digest(inputs_raw),
                      "manifestSha256": digest((output / "manifest.json").read_bytes())}, indent=2))


if __name__ == "__main__":
    try:
        main()
    except (OSError, AttributeError, KeyError, TypeError, ValueError) as error:
        sys.exit(f"Checkpoint staging failed: {error}")
