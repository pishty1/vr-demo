#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
project="$PWD"
version=$(awk '/^m_EditorVersion:/ {print $2}' ProjectSettings/ProjectVersion.txt)
editor="/Applications/Unity/Hub/Editor/$version"
android="$editor/PlaybackEngines/AndroidPlayer"
export JAVA_HOME="$android/OpenJDK"
build_tools="$android/SDK/build-tools/36.0.0"
package=studio.firstshift.warehouse
alias_name=firstshift-warehouse
keystore="$HOME/Library/Application Support/First Shift/Signing/warehouse-release.p12"
fingerprint=$(cat Tools/meta-release-cert.sha256)
if [[ ! -r "$keystore" ]]; then
    echo "Restore the First Shift Warehouse release keystore to $keystore." >&2
    exit 1
fi

out="$project/../output/quest"
mkdir -p "$out" Logs
stage=$(mktemp -d "$out/.first-shift-meta.XXXXXXXX")
trap 'rm -rf "$stage"' EXIT
export FIRST_SHIFT_META_STAGE="$stage/player.apk"
"$editor/Unity.app/Contents/MacOS/Unity" -batchmode -nographics -quit \
    -projectPath "$project" -buildTarget Android -executeMethod WarehouseBuild.BuildMetaCandidate \
    -logFile "$project/Logs/meta-release.log"

apk="$stage/release.apk"
/usr/bin/security find-generic-password -s "$package.release-signing" -a "$alias_name" -w \
    "$HOME/Library/Keychains/login.keychain-db" |
    "$build_tools/apksigner" sign --ks "$keystore" --ks-key-alias "$alias_name" --ks-pass stdin \
    --min-sdk-version 24 --v2-signing-enabled true --v3-signing-enabled true \
    --v4-signing-enabled false --out "$apk" "$FIRST_SHIFT_META_STAGE"
"$build_tools/apksigner" verify --verbose --print-certs "$apk" > "$stage/signature.txt"
grep -Fx "Number of signers: 1" "$stage/signature.txt"
grep -Fx "Signer #1 certificate SHA-256 digest: $fingerprint" "$stage/signature.txt"
# The verifier selects v3 for the headset's API level. Check the v2 block independently.
"$build_tools/apksigner" verify --verbose --min-sdk-version 24 --max-sdk-version 27 "$apk" > "$stage/v2.txt"
grep -Fx "Verified using v2 scheme (APK Signature Scheme v2): true" "$stage/v2.txt"
"$build_tools/zipalign" -c -P 16 4 "$apk"
"$build_tools/aapt" dump badging "$apk" > "$stage/package.txt"
grep -F "package: name='$package'" "$stage/package.txt"
grep -Fx "targetSdkVersion:'34'" "$stage/package.txt"
grep -Fx "native-code: 'arm64-v8a'" "$stage/package.txt"
if grep -Eq '^application-debuggable|android.permission.INTERNET|oculus.permission.EYE_TRACKING' "$stage/package.txt"; then
    echo "Unexpected debug or permission setting in the pilot build." >&2
    exit 1
fi
"$android/SDK/cmdline-tools/16.0/bin/apkanalyzer" manifest print "$apk" > "$stage/manifest.xml"
python3 - "$stage/manifest.xml" <<'PY'
import sys
import xml.etree.ElementTree as ET

ns = {"android": "http://schemas.android.com/apk/res/android"}
android = "{" + ns["android"] + "}"
manifest = ET.parse(sys.argv[1])
main = "action[@android:name='android.intent.action.MAIN']"
vr = "category[@android:name='com.oculus.intent.category.VR']"
launchers = [a for a in manifest.findall("./application/activity")
             if any(f.find(main, ns) is not None and f.find(vr, ns) is not None
                    for f in a.findall("intent-filter"))]
if not launchers:
    sys.exit("The signed APK has no MAIN/VR launch activity.")
for launcher in launchers:
    name = launcher.get(android + "name")
    orientation = launcher.get(android + "screenOrientation")
    # apkanalyzer can print the Android enum value 0 for landscape.
    if orientation not in {"0", "landscape"}:
        sys.exit(f"{name} has screenOrientation={orientation!r}; Meta requires fixed landscape.")
    print(f"VR launcher {name} uses fixed landscape.")
PY
release="$out/First-Shift-Warehouse-Meta.apk"
mv -f "$apk" "$release"
shasum -a 256 "$release"
