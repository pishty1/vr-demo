#!/bin/bash
set -eu
folder=$(awk '/^SIM_TEST_FEED / {print $2;exit}' "$1")
test -f "$folder/relay-host"
cd "$(dirname "$0")"
swiftc -module-cache-path "$folder/modules" -parse-as-library QuestLink.swift ShiftReplay.swift TeamHub.swift SupervisorChecks.swift -o "$folder/verify"
"$folder/verify" "$folder"
