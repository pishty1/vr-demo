"""Package only the sample induction and the customer pilot brief."""
import os
import tempfile
import sys
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile

root = Path(__file__).resolve().parent
site = "--site" in sys.argv
build = Path(sys.argv[2]) if site else root / "dist-pilot"
destination = Path(sys.argv[3]) if site else root
files = sorted(path for path in build.rglob("*") if path.is_file())
for path in files:
    relative = path.relative_to(build)
    if relative.parts[0] == "assets" and path.suffix in {".js", ".css"}:
        continue
    if site and str(relative) in {"site/warehouse.ply", "site/warehouse.spz"}:
        continue
    if str(relative) not in {"index.html", "pilot.html", "sw.js", "THIRD-PARTY-NOTICES.txt"}:
        raise SystemExit(f"Unexpected pilot asset: {relative}")

readme = """First Shift | Warehouse induction pilot

Open the sample
1. Extract the entire ZIP into one folder.
2. Open a terminal in that folder and run
     python3 -m http.server 4174 --bind 127.0.0.1
3. Open http://localhost:4174/ on that computer. Select Start induction.
   The pilot brief is at http://localhost:4174/pilot.html and can be printed.

Use a Quest
Serve the same folder at an HTTPS address, or connect a developer-enabled
Quest by USB, authorise USB debugging and run the following on the computer
with Android platform-tools installed
     adb reverse tcp:4174 tcp:4174
Open http://localhost:4174/ in Quest Browser and select Enter VR.
After Saved for offline use appears, bookmark the address and test reopening
it on the same headset before a disconnected demonstration.

Facilitator handover
Brief the fictional rules, practise at Bench A, then assess at Bench B.
Hold and release the trigger on the pedestrian gate. Grip the miniature cone,
aim at a floor circle and release to mark where you would stop. Trigger a
reporting station to visit it. Grip the ticket and release it over its tray.
Either controller works. A or X opens the task menu. On desktop, select a
location and confirm.
In the debrief, review first answers and assistance. Exit immersive mode
to download CSV or the full JSON record. Session records are kept in this
browser profile on this device. A linked retake keeps the original result.

This sample contains an authored fictional bay. A customer edition needs
the site's approved instructions, permitted capture and in-headset review.
"""
if site:
    readme = readme.replace("The pilot brief is at http://localhost:4174/pilot.html and can be printed.", "Check the site name and instruction review reference before the pilot.")
    readme = readme[:readme.index("Brief the fictional rules")] + """Brief the site's instructions, complete guided practice and then the assessment.
Follow the controls shown for each task. Review first choices and recorded help in
the debrief. Return to the browser to download CSV or the full JSON record.
Session records stay on the browser and device used by the learner.
"""
archive = destination / ("First-Shift-Site-Edition.zip" if site else "First-Shift-Warehouse-Pilot.zip")
with tempfile.NamedTemporaryFile(dir=destination, suffix=".zip", delete=False) as temporary:
    staged = Path(temporary.name)
try:
    with ZipFile(staged, "w", compression=ZIP_DEFLATED) as bundle:
        for path in files:
            bundle.write(path, path.relative_to(build))
        bundle.writestr("README.txt", readme)
    os.replace(staged, archive)
finally:
    staged.unlink(missing_ok=True)
print(f"{archive} ({archive.stat().st_size:,} bytes)")
