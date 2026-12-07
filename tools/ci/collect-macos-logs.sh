#!/usr/bin/env bash
# Collects what macOS and the app wrote about the app's runs into <folder> (docs/cross-platform/diagnostics.md):
#   constellate/     the app's run logs, ~/Library/Logs/Constellate/*
#   crash-reports/   ~/Library/Logs/DiagnosticReports (and /Library/Logs/DiagnosticReports) files naming Constellate or relate
#   unified.log      `log show --last 20m` for the app's and Relate's processes
# Waits up to 30 s for an app that wrote its smoke result to write its stop line and exit. Never fails the job.
# Usage: collect-macos-logs.sh <folder>
set -u
out="${1:?usage: collect-macos-logs.sh <folder>}"
mkdir -p "$out/constellate" "$out/crash-reports"

for _ in $(seq 1 30); do
  pgrep -f "Constellate.App" >/dev/null 2>&1 || break
  sleep 1
done
if pgrep -fl "Constellate.App" >/dev/null 2>&1; then
  echo "Still running after 30 s (its log may lack its stop line):"; pgrep -fl "Constellate.App"
fi

if compgen -G "$HOME/Library/Logs/Constellate/*" >/dev/null; then
  cp -p "$HOME"/Library/Logs/Constellate/* "$out/constellate/"
else
  echo "No run log in ~/Library/Logs/Constellate."
fi

for folder in "$HOME/Library/Logs/DiagnosticReports" /Library/Logs/DiagnosticReports; do
  [ -d "$folder" ] || continue
  find "$folder" -maxdepth 2 -type f \( -iname '*Constellate*' -o -iname '*relate*' \) -exec cp -p {} "$out/crash-reports/" \; 2>/dev/null
done

if command -v log >/dev/null 2>&1; then
  log show --last 20m --style syslog \
    --predicate 'process CONTAINS "Constellate" OR process CONTAINS "relate"' > "$out/unified.log" 2>&1 \
    || echo "(log show exited $?)" >> "$out/unified.log"
else
  echo "log is not available on this system" > "$out/unified.log"
fi

echo "---- collected ----"
ls -la "$out" "$out/constellate" "$out/crash-reports"
printf 'unified.log: %s lines\n' "$(wc -l < "$out/unified.log" | tr -d ' ')"
for report in "$out"/crash-reports/*; do
  [ -f "$report" ] || continue
  echo "---- $(basename "$report") (first 60 lines) ----"
  head -60 "$report"
done
exit 0
