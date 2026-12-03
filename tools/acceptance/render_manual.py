from pathlib import Path
import argparse
import hashlib
import json

parser = argparse.ArgumentParser()
parser.add_argument('--case', default='docs/acceptance/joint-workflow.case.json')
parser.add_argument('--run', default='docs/acceptance/joint-workflow.trace-template.json')
parser.add_argument('--output')
parser.add_argument('--check', action='store_true')
args = parser.parse_args()
root = Path(__file__).resolve().parents[2]


def resolve(value):
    path = Path(value)
    return path if path.is_absolute() else root / path


case_bytes = resolve(args.case).read_bytes()
case = json.loads(case_bytes)
run_path = resolve(args.run)
run = json.loads(run_path.read_text(encoding='utf-8-sig'))
if run['case_id'] != case['case_id'] or run['case_sha256'] != hashlib.sha256(case_bytes).hexdigest().upper():
    raise SystemExit('Case/run identity or hash mismatch')
expected_steps = [step['id'] for step in case['steps']]
if [step['step_id'] for step in run['steps']] != expected_steps or len(set(expected_steps)) != len(expected_steps):
    raise SystemExit('Step identity mismatch')

# This is an evidence viewer, not a verifier of ledger receipts or a release sign-off.
# Until an independent evidence gate exists, it cannot emit an accepted run.
if run.get('accepted'):
    raise SystemExit('Accepted output requires a separate evidence acceptance gate; this viewer cannot certify it')
if run.get('is_template'):
    template_fields = {'schema_version', 'is_template', 'case_id', 'case_sha256', 'run_id', 'status',
                       'started_at_utc', 'finished_at_utc', 'source_revision', 'app_binary_sha256',
                       'relate_binary_sha256', 'provider', 'requested_model', 'reported_model',
                       'copilot_credit_usage_observed', 'human_approval_actual', 'no_mocks_verified',
                       'accepted', 'prerequisites_pending', 'steps', 'events', 'screenshots',
                       'artifacts', 'issues', 'visual_reviews', 'human_usability_review'}
    step_fields = {'step_id', 'status', 'observed', 'events', 'screenshots', 'issues'}
    if set(run) != template_fields or any(set(step) != step_fields for step in run['steps']):
        raise SystemExit('Template has unexpected or missing fields')
    actual_fields = ('run_id', 'started_at_utc', 'finished_at_utc', 'source_revision',
                     'app_binary_sha256', 'relate_binary_sha256', 'provider', 'requested_model',
                     'reported_model', 'copilot_credit_usage_observed', 'human_usability_review')
    arrays = ('events', 'screenshots', 'artifacts', 'issues', 'visual_reviews')
    if (run.get('status') != 'not_started' or run.get('human_approval_actual') or run.get('no_mocks_verified')
            or any(run.get(key) is not None for key in actual_fields)
            or any(run.get(key) for key in arrays)
            or any(step.get('status') != 'not_run' or step.get('observed') is not None
                   or any(step.get(key) for key in ('events', 'screenshots', 'issues')) for step in run['steps'])):
        raise SystemExit('Template cannot claim actual evidence')
canonical_template = root / 'docs/acceptance/joint-workflow.trace-template.json'
canonical_case = root / 'docs/acceptance/joint-workflow.case.json'
canonical_page = root / 'docs/acceptance/index.html'
is_canonical_template = (run.get('is_template') and run_path.resolve() == canonical_template.resolve()
                         and resolve(args.case).resolve() == canonical_case.resolve())
if is_canonical_template:
    output = resolve(args.output or canonical_page)
else:
    if not args.output:
        raise SystemExit('Custom or actual traces require an explicit private --output outside the checkout')
    output = resolve(args.output)
    if output.resolve().is_relative_to(root.resolve()):
        raise SystemExit('Actual trace output must stay private outside the checkout')

show_project_record = bool(is_canonical_template and output.resolve() == canonical_page.resolve())
data = json.dumps({'case': case, 'run': run, 'showProjectRecord': show_project_record}, ensure_ascii=False)
# The HTML parser recognizes </script> before JSON parsing. Emit literal JSON escapes.
data = data.replace('<', r'\u003c').replace('>', r'\u003e').replace('&', r'\u0026')
template = Path(__file__).with_name('manual.template.html').read_text(encoding='utf-8')
if template.count('__ACCEPTANCE_DATA__') != 1:
    raise SystemExit('Template marker mismatch')
rendered = template.replace('__ACCEPTANCE_DATA__', data)
if args.check:
    if not output.is_file() or output.read_text(encoding='utf-8') != rendered:
        raise SystemExit('Acceptance page is stale')
    print('Acceptance page current; case/trace identity verified. Evidence acceptance is not certified.')
else:
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(rendered, encoding='utf-8', newline='\n')
    print(str(output))
