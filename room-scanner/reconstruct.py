#!/usr/bin/env python3
"""Reconstruct an exported Room Scanner capture locally with Brush on Apple silicon."""
import argparse
import hashlib
import json
import math
from pathlib import Path
import shutil
import subprocess
import tempfile
import zipfile

ROOT = Path(__file__).resolve().parent
PACKAGE = "brush-app-aarch64-apple-darwin"
RELEASE = f"https://github.com/ArthurBrussee/brush/releases/download/v0.3.0/{PACKAGE}.tar.xz"
SHA256 = "65b2631398c839be3c1d4d7160fe2326389dec87830aac0710985e6690a1048c"


def brush():
    tools = ROOT / ".tools"
    binary = tools / PACKAGE / "brush_app"
    if not binary.is_file():
        tools.mkdir(exist_ok=True)
        with tempfile.TemporaryDirectory(dir=tools) as stage:
            archive = Path(stage) / "brush.tar.xz"
            subprocess.run(["curl", "-fLsS", "--retry", "2", RELEASE, "-o", archive], check=True)
            if hashlib.sha256(archive.read_bytes()).hexdigest() != SHA256:
                raise ValueError("Brush download checksum mismatch")
            subprocess.run(["tar", "-xf", archive, "-C", stage], check=True)
            shutil.move(str(Path(stage) / PACKAGE), tools)
    return binary


def dataset(source, temp):
    if source.is_file():
        with zipfile.ZipFile(source) as archive:
            for item in archive.infolist():
                path = Path(item.filename)
                if path.is_absolute() or ".." in path.parts:
                    raise ValueError("Invalid path in capture ZIP")
            archive.extractall(temp)
        source = temp
    manifests = list(source.rglob("transforms.json"))
    if len(manifests) != 1:
        raise ValueError("Select one exported capture containing transforms.json")
    folder = manifests[0].parent
    frames = json.loads(manifests[0].read_text())["frames"]
    if len(frames) < 3:
        raise ValueError("Capture views from at least three different positions")
    for f in frames:
        image = (folder / f["file_path"]).resolve()
        if not image.is_relative_to(folder.resolve()) or not image.is_file():
            raise ValueError("Missing or invalid capture image")
        pose = f["transform_matrix"]
        if len(pose) != 4 or any(len(row) != 4 or not all(map(math.isfinite, row)) for row in pose):
            raise ValueError("Invalid camera pose")
        if any(not math.isfinite(f[k]) or f[k] <= 0 for k in ("w", "h", "fl_x", "fl_y")):
            raise ValueError("Invalid camera calibration")
    return folder, len(frames)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("capture", type=Path, help="AirDropped ZIP or capture directory")
    parser.add_argument("--steps", type=int, default=12000)
    args = parser.parse_args()
    if args.steps < 1:
        parser.error("steps must be positive")
    runs = ROOT / "runs"
    runs.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory() as temp:
        folder, n = dataset(args.capture.resolve(), Path(temp))
        run = Path(tempfile.mkdtemp(prefix=args.capture.stem+"-", dir=runs))
        print(f"Training from {n} views. Output directory: {run}", flush=True)
        subprocess.run([brush(), folder, "--total-steps", str(args.steps),
                        "--export-every", str(args.steps), "--max-resolution", "1280",
                        "--max-splats", "180000", "--sh-degree", "1",
                        "--export-path", run, "--export-name", "room.ply"], check=True)
        output = run / "room.ply"
        with output.open("rb") as f:
            header = f.read(8192).partition(b"end_header")[0].splitlines()
        fields = {line.split()[-1] for line in header if line.startswith(b"property ")}
        if not {b"opacity", b"scale_0", b"rot_0", b"f_dc_0"} <= fields:
            raise ValueError("The exported PLY lacks Gaussian properties")
        print(f"Open this file in Captured room setup:\n{output}")


if __name__ == "__main__":
    try:
        main()
    except (OSError, ValueError, KeyError, zipfile.BadZipFile, subprocess.CalledProcessError) as error:
        raise SystemExit(f"Reconstruction failed: {error}")
