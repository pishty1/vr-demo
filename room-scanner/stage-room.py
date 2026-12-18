#!/usr/bin/env python3
"""Stage an aligned splat in the existing Quest demo."""
import argparse
import hashlib
import json
import math
import os
from pathlib import Path
import shutil
import tempfile
from urllib.parse import unquote

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("splat", type=Path)
parser.add_argument("alignment", type=Path, help="room.json from Captured room setup")
args = parser.parse_args()
config = json.loads(args.alignment.read_text())
if unquote(config.get("scan") or "") != "./scan/" + args.splat.name:
    parser.error("Select the same PLY filename used to fit this room")
for key in ("position", "rotationDegrees", "waitingSpot", "doorSpot"):
    values = config.get(key)
    if not isinstance(values, list) or len(values) != 3 or not all(math.isfinite(v) for v in values):
        parser.error(f"Invalid {key} in room configuration")
if not math.isfinite(config["scale"]) or config["scale"] <= 0:
    parser.error("Invalid room scale")

public = Path(__file__).resolve().parents[1] / "stop-demo" / "public"
scan = public / "scan"
scan.mkdir(exist_ok=True)
with tempfile.NamedTemporaryFile(dir=scan,delete=False) as staged:
    tmp = Path(staged.name)
    try:
        with args.splat.open("rb") as src:
            header = src.read(8192).partition(b"end_header")[0].splitlines()
            fields = {line.split()[-1] for line in header if line.startswith(b"property ")}
            if not {b"rot_0", b"scale_0", b"opacity", b"f_dc_0"} <= fields:
                parser.error("Select a trained Gaussian PLY")
            src.seek(0)
            shutil.copyfileobj(src, staged)
        staged.flush()
        with tmp.open("rb") as f:
            digest = hashlib.file_digest(f, "sha256").hexdigest()
        target = scan / f"room-{digest[:16]}.ply"
        os.replace(tmp, target)
    finally:
        tmp.unlink(missing_ok=True)
config["scan"] = "./scan/" + target.name
with tempfile.NamedTemporaryFile(mode="w", dir=public, delete=False) as output:
    json.dump(config, output, indent=2)
    output.write("\n")
os.replace(output.name, public / "room.json")
print("Room staged. Connect the Quest and run stop-demo/launch-quest.sh --room.")
