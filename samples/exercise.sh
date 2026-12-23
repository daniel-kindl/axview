#!/usr/bin/env bash
# Runs the built launcher on the samples and checks the exit codes and the files. Needs a display.
# usage: samples/exercise.sh [<output folder>]
set -euo pipefail

samples="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd -P)"
axview="$samples/../src/AxView/bin/Debug/net10.0/axview.dll"
output="${1:-$samples/../artifacts/exercise}"
broken="$samples/Library/Broken.cs"
log="$output/last.log"
trap 'rm -f "$broken"' EXIT

fail() {
  echo "FAIL $1"
  cat "$log"
  exit 1
}

# expect <exit code> <name> <file that must exist, or -> <arguments of axview>
expect() {
  local code="$1" name="$2" file="$3" actual=0
  shift 3
  if [ "$file" != - ]; then rm -f "$file"; fi
  dotnet "$axview" "$@" > "$log" 2>&1 || actual=$?
  if [ "$actual" != "$code" ]; then fail "$name: exit code $actual, not $code"; fi
  if [ "$file" != - ] && [ ! -s "$file" ]; then fail "$name: no $file"; fi
  echo "ok   $name"
}

[ -f "$axview" ] || { echo "Build AxView first: dotnet build"; exit 1; }
mkdir -p "$output"
dotnet build "$samples/App/Sample.App.csproj" -v quiet --nologo

app="$samples/App/Views/MainView.axaml"
library="$samples/Library/Views/CardView.axaml"
expect 0 "one view" "$output/main.png" "$app" --snapshot "$output/main.png"
expect 0 "report and tree" "$output/tree.json" \
  "$app" --snapshot "$output/main.png" --report "$output/report.json" --tree "$output/tree.json"
expect 0 "all views and the gallery" "$output/all/axview-gallery.png" "$app" --snapshot-all "$output/all"
expect 0 "a library without an app" "$output/card.png" "$library" --snapshot "$output/card.png"
expect 2 "an unknown option" - "$app" --unknown
echo 'class Broken {' > "$broken"
expect 4 "a code error" - "$library" --snapshot "$output/broken.png"
if [ -e "$output/broken.png" ]; then fail "a code error: it wrote a PNG"; fi
rm "$broken"
expect 0 "the repaired library" "$output/card.png" "$library" --snapshot "$output/card.png"
echo "The PNG files are in $output"
