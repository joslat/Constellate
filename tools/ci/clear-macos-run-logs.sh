#!/usr/bin/env bash
# Empties the app's log folder (~/Library/Logs/Constellate) right before a smoke test, so the folder then holds the smoke
# run's log alone. What was there (a test's child should leave nothing: tests start the app with CONSTELLATE_LOG=off) is moved
# into <folder>, which the run summary lists to read and never judges (docs/cross-platform/diagnostics.md). Never fails the job.
# Usage: clear-macos-run-logs.sh <folder>
set -u
kept="${1:?usage: clear-macos-run-logs.sh <folder>}"
logs="$HOME/Library/Logs/Constellate"
mkdir -p "$kept"
if compgen -G "$logs/*" >/dev/null; then
  echo "Moved aside before the smoke test (to read in the summary):"
  ls -la "$logs"
  mv "$logs"/* "$kept/" || echo "(could not move every file)"
else
  echo "No run log in $logs before the smoke test."
fi
exit 0
