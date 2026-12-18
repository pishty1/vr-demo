#!/bin/bash
set -eu
cd "$(dirname "$0")"
demo_entry=/
if [[ "${1:-}" == "--room" ]]; then demo_entry=/room.html; fi
adb_tool="${ADB:-$(command -v adb || true)}"
if [[ -z "$adb_tool" ]]; then
  for candidate in /Applications/Unity/Hub/Editor/*/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb; do
    if [[ -x "$candidate" ]]; then adb_tool="$candidate"; break; fi
  done
fi
[[ -x "$adb_tool" ]] || { echo 'Set ADB to the Android platform-tools adb executable.'; exit 1; }
"$adb_tool" get-state >/dev/null
if [[ ! -x node_modules/.bin/vite ]]; then npm ci; fi
npm run build
if curl -fsS http://localhost:4173/room.json | cmp -s - public/room.json && curl -fsS http://localhost:4173/sw.js | cmp -s - dist/sw.js; then
  echo 'Using the running demo server.'
else
  npm start &
  server_pid=$!
  trap 'kill "$server_pid" 2>/dev/null || true' EXIT
  for i in {1..30}; do curl -fsS http://localhost:4173/sw.js 2>/dev/null | cmp -s - dist/sw.js && break; sleep .3; done
  curl -fsS http://localhost:4173/sw.js | cmp -s - dist/sw.js || { echo 'Demo could not start on port 4173.'; exit 1; }
fi
"$adb_tool" reverse tcp:4173 tcp:4173
"$adb_tool" shell am start -a android.intent.action.VIEW -d "http://localhost:4173${demo_entry}" -p com.oculus.browser
if [[ -n "${server_pid:-}" ]]; then wait "$server_pid"; fi
