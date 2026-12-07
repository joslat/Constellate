#!/usr/bin/env bash
# The environment report a CI job keeps as env.txt (docs/cross-platform/diagnostics.md): the commit, the system, the CPU,
# .NET and the Relate binary the job uses, with its SHA-256 against the pin and its own version. Never fails the job: a
# question it cannot answer is written as such. Usage: write-env-report.sh <relate binary or empty>
set -u
relate="${1:-}"
section() { printf '\n== %s\n' "$1"; }
run() { "$@" 2>&1 || printf '(%s exited %s)\n' "$*" "$?"; }

section "commit"
run git rev-parse HEAD
run git log -1 --format='%cI %s'
section "workflow"
printf 'run %s attempt %s · %s · %s\n' "${GITHUB_RUN_ID:-local}" "${GITHUB_RUN_ATTEMPT:-}" "${GITHUB_WORKFLOW:-}" "${GITHUB_JOB:-}"
printf 'runner %s %s · image %s %s\n' "${RUNNER_OS:-}" "${RUNNER_ARCH:-}" "${ImageOS:-}" "${ImageVersion:-}"
section "system"
if command -v sw_vers >/dev/null 2>&1; then run sw_vers; fi
run uname -a
section "CPU and memory"
if [ "$(uname -s)" = "Darwin" ]; then
  run sysctl -n machdep.cpu.brand_string
  printf 'cores %s · memory %s bytes · translated (Rosetta) %s\n' "$(sysctl -n hw.ncpu 2>/dev/null)" "$(sysctl -n hw.memsize 2>/dev/null)" \
    "$(sysctl -n sysctl.proc_translated 2>/dev/null || echo 0)"
  if /usr/bin/arch -x86_64 /usr/bin/true 2>/dev/null; then echo "Rosetta: available"; else echo "Rosetta: not available"; fi
else
  run grep -m1 'model name' /proc/cpuinfo
  printf 'cores %s\n' "$(getconf _NPROCESSORS_ONLN 2>/dev/null)"
fi
section "disk"
run df -h .
section "dotnet --info"
run dotnet --info
section "Relate"
if [ -z "$relate" ] || [ ! -f "$relate" ]; then
  printf 'not found: %s\n' "${relate:-(no path given)}"
else
  printf 'path    %s\n' "$relate"
  if command -v shasum >/dev/null 2>&1; then hash="$(shasum -a 256 "$relate" | cut -d' ' -f1)"; else hash="$(sha256sum "$relate" | cut -d' ' -f1)"; fi
  hash="${hash#\\}" # sha256sum marks a path that holds a backslash with a leading one
  printf 'sha256  %s\n' "$hash"
  asset="$(basename "$relate")"
  if grep -q "\"$asset\".*\"$hash\"" tools/relate/releases.json 2>/dev/null; then echo "pin     matches tools/relate/releases.json"
  else echo "pin     does NOT match tools/relate/releases.json for $asset"; fi
  printf 'file    %s\n' "$(file -b "$relate" 2>&1)"
  printf 'mode    %s\n' "$(ls -l "$relate" | cut -d' ' -f1)"
  if command -v xattr >/dev/null 2>&1; then printf 'xattr   %s\n' "$(xattr "$relate" 2>&1 | tr '\n' ' ')"; fi
  printf 'version '; run "$relate" --version
fi
section "pinned (tools/relate/releases.json)"
run cat tools/relate/releases.json
section "PATH"
printf '%s\n' "${PATH:-}" | tr ':' '\n'
