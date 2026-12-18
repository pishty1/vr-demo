#!/bin/bash
set -eu
cd "$(dirname "$0")"
device="${1:?Pass the paired iPhone identifier from xcrun devicectl list devices}"
xcodebuild -project RoomScanner.xcodeproj -scheme RoomScanner -destination "id=$device" \
  -allowProvisioningUpdates -allowProvisioningDeviceRegistration -derivedDataPath build build
xcrun devicectl device install app --device "$device" build/Build/Products/Debug-iphoneos/RoomScanner.app
