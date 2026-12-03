"""Finite evidence-viewer safety regressions; these are not native app acceptance."""
from copy import deepcopy
from hashlib import sha256
from html.parser import HTMLParser
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[2]
RENDERER = Path(__file__).with_name('render_manual.py')
CASE = json.loads((ROOT / 'docs/acceptance/joint-workflow.case.json').read_text(encoding='utf-8'))
RUN = json.loads((ROOT / 'docs/acceptance/joint-workflow.trace-template.json').read_text(encoding='utf-8'))


class Scripts(HTMLParser):
    def __init__(self):
        super().__init__()
        self.scripts = []
        self.current = None

    def handle_starttag(self, tag, attrs):
        if tag == 'script':
            self.current = []
            self.scripts.append((dict(attrs), self.current))

    def handle_endtag(self, tag):
        if tag == 'script':
            self.current = None

    def handle_data(self, data):
        if self.current is not None:
            self.current.append(data)


class ManualSafetyTests(unittest.TestCase):
    def render(self, directory, case, run, output=True):
        base = Path(directory)
        case_path, run_path = base / 'case.json', base / 'run.json'
        case_bytes = json.dumps(case, ensure_ascii=False).encode('utf-8')
        case_path.write_bytes(case_bytes)
        run = deepcopy(run)
        run['case_sha256'] = sha256(case_bytes).hexdigest().upper()
        run_path.write_text(json.dumps(run), encoding='utf-8')
        command = [sys.executable, str(RENDERER), '--case', str(case_path), '--run', str(run_path)]
        if output:
            command += ['--output', str(base / 'manual.html')]
        return subprocess.run(command, capture_output=True, text=True), base / 'manual.html'

    def test_hostile_model_text_roundtrips_without_new_script_elements(self):
        case = deepcopy(CASE)
        hostile = '</script><script>globalThis.injected=true</script><img src=x onerror=alert(1)> & <> cafÃ©'
        case['goal'] = hostile
        with tempfile.TemporaryDirectory() as directory:
            result, output = self.render(directory, case, RUN)
            self.assertEqual(0, result.returncode, result.stderr)
            parser = Scripts()
            parser.feed(output.read_text(encoding='utf-8'))
            self.assertEqual(2, len(parser.scripts))
            data = json.loads(''.join(parser.scripts[0][1]))
            self.assertEqual(hostile, data['case']['goal'])
            self.assertFalse(data['showProjectRecord'])
            self.assertNotIn(hostile, output.read_text(encoding='utf-8'))

    def test_template_rejects_actual_claims(self):
        changes = [{'human_approval_actual': True}, {'status': 'passed'}, {'no_mocks_verified': True},
                   {'source_revision': 'abc'}, {'events': [{'kind': 'made-up'}]},
                   {'artifacts': [{'path': 'anything'}]}, {'private_payload': 'must not be embedded'}]
        step_claim = deepcopy(RUN)
        step_claim['steps'][0]['status'] = 'passed'
        for run in [dict(deepcopy(RUN), **change) for change in changes] + [step_claim]:
            with self.subTest(run=run), tempfile.TemporaryDirectory() as directory:
                result, output = self.render(directory, CASE, run)
                self.assertNotEqual(0, result.returncode)
                self.assertFalse(output.exists())

    def test_self_reported_pass_cannot_certify_acceptance(self):
        run = deepcopy(RUN)
        run.update(is_template=False, status='passed', accepted=True, human_approval_actual=True,
                   no_mocks_verified=True, screenshots=[{'path': 'arbitrary.png'}])
        for step in run['steps']:
            step['status'] = 'passed'
        with tempfile.TemporaryDirectory() as directory:
            result, output = self.render(directory, CASE, run)
            self.assertNotEqual(0, result.returncode)
            self.assertIn('separate evidence acceptance gate', result.stderr)
            self.assertFalse(output.exists())

    def test_actual_trace_requires_private_explicit_output(self):
        run = dict(deepcopy(RUN), is_template=False)
        tracked_page = ROOT / 'docs/acceptance/index.html'
        before = tracked_page.read_bytes()
        with tempfile.TemporaryDirectory() as directory:
            result, _ = self.render(directory, CASE, run, output=False)
            self.assertNotEqual(0, result.returncode)
            self.assertIn('explicit private', result.stderr)
            self.assertEqual(before, tracked_page.read_bytes())
            result, output = self.render(directory, CASE, run)
            self.assertEqual(0, result.returncode, result.stderr)
            self.assertTrue(output.exists())

    def test_custom_trace_cannot_publish_by_claiming_to_be_a_template(self):
        tracked_page = ROOT / 'docs/acceptance/index.html'
        before = tracked_page.read_bytes()
        with tempfile.TemporaryDirectory() as directory:
            result, output = self.render(directory, CASE, RUN, output=False)
            self.assertNotEqual(0, result.returncode)
            self.assertIn('explicit private', result.stderr)
            self.assertEqual(before, tracked_page.read_bytes())
            self.assertFalse(output.exists())

    def test_actual_trace_refuses_checkout_output(self):
        with tempfile.TemporaryDirectory() as directory:
            run_path = Path(directory) / 'actual.json'
            run_path.write_text(json.dumps(dict(RUN, is_template=False)), encoding='utf-8')
            result = subprocess.run([sys.executable, str(RENDERER), '--run', str(run_path),
                                     '--output', 'docs/acceptance/forbidden-actual.html'],
                                    capture_output=True, text=True)
            self.assertNotEqual(0, result.returncode)
            self.assertIn('stay private outside', result.stderr)


if __name__ == '__main__':
    unittest.main()
