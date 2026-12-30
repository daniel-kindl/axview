#!/usr/bin/env bash
# Runs the full check: restore and build, then the tests and the format check at the same time.
# The full logs are in artifacts/check.
# usage: ./check.sh
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")"
logs="$PWD/artifacts/check"
mkdir -p "$logs"

# run <name> <command>: prints one line for a good result, and the end of the log for a failure.
run() {
  local name="$1" start="$SECONDS"
  shift
  if "$@" > "$logs/$name.log" 2>&1; then
    echo "ok   $name ($((SECONDS - start)) s)"
    return
  fi
  echo "FAIL $name ($((SECONDS - start)) s): $*"
  # A failed test is in the middle of the log, a build or format error at the end.
  grep -E -A 12 '^ +Failed ' "$logs/$name.log" | head -n 80 || tail -n 40 "$logs/$name.log"
  echo "The full log is $logs/$name.log"
  return 1
}

run restore dotnet restore --locked-mode
run build dotnet build --no-restore

run format dotnet format --no-restore --verify-no-changes --severity info &
format_process=$!
result=0
run test dotnet test --no-build || result=1
wait "$format_process" || result=1
exit "$result"
