"""Validate canonical admission without a model, host or desktop."""

import importlib.util
import json
from pathlib import Path
import sys
from tempfile import TemporaryDirectory
from types import SimpleNamespace
import unittest


MODULE = Path(__file__).with_name("stage_checkpoint_recording.py")
sys.dont_write_bytecode = True
SPEC = importlib.util.spec_from_file_location("stage_checkpoint_recording", MODULE)
STAGE = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(STAGE)


def export_row(seq, projection="applied", workspace="test-workspace"):
    event = {"Seq": seq, "Workspace": workspace, "How": "Observed", "SourceId": f"source-{seq}"}
    return json.dumps({"seq": seq, "receipt": f"receipt-{seq}", "projection": projection,
                       "exportState": "not-applicable", "late": False, "eventJson": json.dumps(event)}).encode()


class CanonicalAdmissionTests(unittest.TestCase):
    def test_keeps_applied_sequence_and_original_receipt(self):
        raw = b"\n".join((export_row(1), export_row(2, "raw-only"), export_row(7)))
        workspace, fence, selected = STAGE.load_events(raw)
        self.assertEqual("test-workspace", workspace)
        self.assertEqual(7, fence)
        self.assertEqual([(1, "receipt-1"), (7, "receipt-7")],
                         [(event["Seq"], row["receipt"]) for event, row in selected])

    def test_refuses_repeated_sequence(self):
        with self.assertRaisesRegex(ValueError, "sequences must be increasing"):
            STAGE.load_events(b"\n".join((export_row(1), export_row(1))))

    def test_refuses_mixed_workspace(self):
        with self.assertRaisesRegex(ValueError, "one canonical workspace"):
            STAGE.load_events(b"\n".join((export_row(1), export_row(2, "raw-only", "another-workspace"))))

    def test_refuses_repeated_receipt_across_projections(self):
        first = export_row(1)
        second = json.loads(export_row(2, "raw-only"))
        second["receipt"] = "receipt-1"
        with self.assertRaisesRegex(ValueError, "repeated canonical receipt"):
            STAGE.load_events(b"\n".join((first, json.dumps(second).encode())))

    def test_refuses_authored_event_as_live_source(self):
        row = json.loads(export_row(1))
        event = json.loads(row["eventJson"])
        event["How"] = "Authored"
        row["eventJson"] = json.dumps(event)
        with self.assertRaisesRegex(ValueError, "observed applied"):
            STAGE.load_events(json.dumps(row).encode())


class StagingInputTests(unittest.TestCase):
    def setUp(self):
        temp = TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        directory = Path(temp.name)
        self.human = directory / "human-action.json"
        self.proof = directory / "proof.jsonl"
        export = directory / "canonical.jsonl"
        receipt = directory / "staging-inputs.json"
        files = {name: directory / name for name in (
            "final-bindings.json", "check-results.json", "native-results.json", "human-action.json", "reopen-query.json"
        )}
        files.update({"canonicalExport": export, "directProof": self.proof})
        for key, path in files.items():
            path.write_text(key, encoding="utf-8")
        pins = {name: STAGE.digest(path.read_bytes()) for name, path in files.items()}
        STAGE.write_json(receipt, {"scope": "historical-rehearsal", "claudeCodeCli": "2.1.332", "relate": "1.0.1", "sha256": pins})
        self.args = SimpleNamespace(inputs=receipt, inputs_sha256=STAGE.digest(receipt.read_bytes()),
                                    run_directory=directory, proof=self.proof, canonical_export=export)

    def test_returns_the_bytes_that_were_pinned(self):
        _, _, inputs = STAGE.pinned_inputs(self.args)
        self.assertEqual(self.proof.read_bytes(), inputs["directProof"])

    def test_refuses_replaced_human_observation(self):
        self.human.write_bytes(b"altered observer record")
        with self.assertRaisesRegex(ValueError, "input changed: human-action.json"):
            STAGE.pinned_inputs(self.args)

    def test_refuses_changed_receipt(self):
        self.args.inputs.write_bytes(self.args.inputs.read_bytes() + b"\n")
        with self.assertRaisesRegex(ValueError, "receipt differs from its reviewed SHA-256"):
            STAGE.pinned_inputs(self.args)


if __name__ == "__main__":
    unittest.main()
