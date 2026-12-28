#!/usr/bin/env bash
# Runs the built launcher on the samples and checks the exit codes and the files. Needs a display.
# usage: samples/exercise.sh [<output folder>]
set -euo pipefail

samples="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd -P)"
axview="$samples/../src/AxView/bin/Debug/net10.0/axview.dll"
output="${1:-$samples/../artifacts/exercise}"
broken="$samples/Library/Broken.cs"
log="$output/last.log"
errors="$output/last-errors.log"
trap 'rm -f "$broken"' EXIT
rm -f "$broken"

fail() {
  echo "FAIL $1"
  cat "$log" "$errors"
  exit 1
}

# expect <exit code> <name> <files in the output folder that the run must write> <arguments of axview>
expect() {
  local code="$1" name="$2" files="$3" actual=0 file
  shift 3
  for file in $files; do rm -f "$output/$file"; done
  dotnet "$axview" "$@" > "$log" 2> "$errors" || actual=$?
  if [ "$actual" != "$code" ]; then fail "$name: exit code $actual, not $code"; fi
  for file in $files; do
    if [ ! -s "$output/$file" ]; then fail "$name: no $file"; fi
  done
  echo "ok   $name"
}

[ -f "$axview" ] || { echo "Build AxView first: dotnet build"; exit 1; }
mkdir -p "$output"
dotnet build "$samples/App/Sample.App.csproj" -v quiet --nologo
# AxView does not search an obj folder. Thus the other commands use the build with Avalonia 12.
dotnet build "$samples/App/Sample.App.csproj" -v quiet --nologo -p:AvaloniaVersion=11.3.23 --artifacts-path "$output/obj/avalonia11"

app="$samples/App/Views/MainView.axaml"
library="$samples/Library/Views/CardView.axaml"
all="all/Views/MainView.png all/Views/FormView.png all/axview-gallery.png all/summary.txt"
expect 0 "one view" main.png "$app" --snapshot "$output/main.png"
expect 0 "report and tree" "main.png report.json tree.json" \
  "$app" --snapshot "$output/main.png" --report "$output/report.json" --tree "$output/tree.json"
expect 0 "all views and the gallery" "$all" "$app" --snapshot-all "$output/all"
expect 0 "one view on Avalonia 11" main11.png \
  "$app" --output "$output/obj/avalonia11/bin/Sample.App/debug" --snapshot "$output/main11.png"
expect 0 "a library without an app" card.png "$library" --snapshot "$output/card.png"
expect 0 "a layout check of a good view" checked.png "$app" --snapshot "$output/checked.png" --check
expect 6 "a layout check of a view that is too wide" narrow.png \
  "$samples/App/Views/FormView.axaml" --snapshot "$output/narrow.png" --size 200x300 --check
grep -q "^axview: check: OutsideView" "$errors" || fail "a layout check: no problem on the standard error"
expect 0 "the same view again" same.png "$app" --snapshot "$output/same.png" --compare "$output/main.png"
expect 7 "a view that does not look like the saved picture" "changed.png changed.diff.png" \
  "$app" --snapshot "$output/changed.png" --size 500x300 --compare "$output/main.png"
grep -q "^axview: diff: .* pixels are different, in " "$errors" || fail "a changed view: no difference on the standard error"
expect 0 "all views again" all2/summary.txt "$app" --snapshot-all "$output/all2" --compare "$output/all"
expect 0 "two sizes in two themes" "looks.Phone-Light.png looks.Phone-Dark.png looks.300x200-Light.png looks.300x200-Dark.png" \
  "$app" --snapshot "$output/looks.png" --size Phone,300x200 --theme Light,Dark
expect 0 "all views in two themes" "themes/Light/Views/MainView.png themes/Light/summary.txt themes/Dark/Views/MainView.png themes/Dark/summary.txt" \
  "$app" --snapshot-all "$output/themes" --theme Light,Dark
expect 0 "one view in three languages" "language.en.png language.cs.png language.ar.png language.cs.json language.ar.json" \
  "$samples/App/Views/LanguageView.axaml" --snapshot "$output/language.png" --culture en,cs,ar --tree "$output/language.json"
for text in 'V\u00EDtejte' '1\u00A0234,50'; do
  grep -qF "$text" "$output/language.cs.json" || fail "one view in three languages: no Czech $text"
done

# An agent talks to "axview --mcp" with one JSON message on each line. The server must write nothing else to its standard output.
start_mcp() {
  coproc MCP { exec dotnet "$axview" --mcp 2> "$errors"; }
  mcp_process="$MCP_PID"
  send '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"exercise","version":"1"}}}'
  receive "the MCP server: start"
  send '{"jsonrpc":"2.0","method":"notifications/initialized"}'
}
send() { echo "$1" >&"${MCP[1]}"; }
receive() {
  IFS= read -r -t 120 answer <&"${MCP[0]}" || fail "$1: no answer"
  echo "${answer:0:2000}" > "$log"
  case "$answer" in '{"'*) ;; *) fail "$1: a line that is not JSON" ;; esac
}
mcp_host_runs() { pgrep -f "AxView.Host.dll .*axview-mcp-" > /dev/null; }
stop_mcp() {
  eval "exec ${MCP[1]}>&-"
  timeout 20 tail --pid="$mcp_process" -f /dev/null || fail "$1: the server does not end"
  if mcp_host_runs; then fail "$1: the host still runs"; fi
}
render() { send '{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"'"$1"'","arguments":{"file":"'"$2"'"'"$3"'}}}'; }

start_mcp
send '{"jsonrpc":"2.0","id":2,"method":"tools/list"}'
receive "the MCP tools"
for name in render_view get_visual_tree; do grep -q "\"$name\"" <<< "$answer" || fail "the MCP tools: no $name"; done
render render_view "$app" ',"size":"500x300","element":"Primary","state":"PointerOver"'
receive "an MCP picture"
grep -q '"type":"image"' <<< "$answer" || fail "an MCP picture: no image"
render get_visual_tree "$app" ""
receive "an MCP tree"
grep -q 'TextBlock' <<< "$answer" || fail "an MCP tree: no TextBlock"
render render_view "$samples/App/Views/Missing.axaml" ""
receive "an MCP picture of a missing file"
grep -q '"isError":true' <<< "$answer" || fail "an MCP picture of a missing file: no error"
echo "ok   an MCP session"
render render_view "$app" ""
for ((i = 0; i < 600; i++)); do
  if mcp_host_runs; then break; fi
  sleep 0.1
done
mcp_host_runs || fail "an MCP session that ends in a render: the host did not start"
stop_mcp "an MCP session that ends in a render"
echo "ok   an MCP session that ends in a render"

expect 2 "an unknown option" "" "$app" --unknown
rm -f "$output/broken.png"
echo 'class Broken {' > "$broken"
expect 4 "a code error" "" "$library" --snapshot "$output/broken.png"
if [ -e "$output/broken.png" ]; then fail "a code error: it wrote a PNG"; fi
echo '// Repaired' > "$broken"
expect 0 "the repaired library" card.png "$library" --snapshot "$output/card.png"
echo "The PNG files are in $output"
