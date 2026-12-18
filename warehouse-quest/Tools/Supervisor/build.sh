#!/bin/bash
set -eu
cd "$(dirname "$0")"
app="../../../output/mac/First Shift Supervisor.app"
mkdir -p "$app/Contents/MacOS"
swiftc -O -parse-as-library -target arm64-apple-macos13.0 QuestLink.swift TeamHub.swift ShiftReplay.swift SimulatorView.swift Supervisor.swift -o "$app/Contents/MacOS/FirstShiftSupervisor"
cat > "$app/Contents/Info.plist" <<'PLIST'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleIdentifier</key><string>studio.firstshift.warehouse.supervisor</string>
<key>CFBundleName</key><string>First Shift Supervisor</string>
<key>CFBundleExecutable</key><string>FirstShiftSupervisor</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>CFBundleVersion</key><string>1</string>
<key>CFBundleShortVersionString</key><string>1.0</string>
<key>LSMinimumSystemVersion</key><string>13.0</string>
<key>NSHighResolutionCapable</key><true/>
</dict></plist>
PLIST
codesign --force --sign - "$app"
