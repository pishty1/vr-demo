"""Create the offline supervisor voice. Generating uncached lines spends ElevenLabs credits."""
import argparse
import base64
import hashlib
import json
import os
from pathlib import Path
import subprocess
import tempfile
import urllib.error
import urllib.request
import wave

RADIO = Path(__file__).resolve().parents[1] / "Assets/Resources/Radio"
VOICE = "pFZP5JQG7iQjIQuC4Bku"  # Lily
URL = f"https://api.elevenlabs.io/v1/text-to-speech/{VOICE}/with-timestamps?output_format=mp3_44100_128"


def render(cue, args):
    name = cue["id"]
    text = cue["text"].replace("R-04", "R zero four").replace("B-17", "B seventeen")
    payload = json.dumps({"text": text, "model_id": "eleven_multilingual_v2",
                          "voice_settings": {"stability": .65, "similarity_boost": .8,
                                             "speed": 1.03}}).encode()
    key = hashlib.sha256(URL.encode()+payload).hexdigest()[:16]
    source = args.cache / f"{name}-{key}.json"
    if not source.exists():
        if not args.generate:
            raise SystemExit(f"No cached audio for {name}. Use --generate to spend credits.")
        request = urllib.request.Request(URL, payload, headers={
            "xi-api-key": os.environ["ELEVENLABS_API_KEY"], "Content-Type": "application/json"})
        try:
            with urllib.request.urlopen(request, timeout=65) as response:
                data = json.load(response)
        except urllib.error.HTTPError as e:
            raise SystemExit(f"{name}: ElevenLabs HTTP {e.code}") from None
        if not data.get("audio_base64"):
            raise ValueError(f"Empty generation for {name}")
        source.write_text(json.dumps(data))
    else:
        data = json.loads(source.read_text())
    path = args.output / (name+".wav")
    with tempfile.TemporaryDirectory() as tmp:
        tmpfile = Path(tmp)/path.name
        filters = ("silenceremove=start_periods=1:start_duration=0.01:start_threshold=-50dB:start_silence=0.045,"
                   "areverse,silenceremove=start_periods=1:start_duration=0.01:start_threshold=-50dB:start_silence=0.08,"
                   "areverse,loudnorm=I=-19:TP=-2:LRA=9")
        subprocess.run(["ffmpeg","-v","error","-i","pipe:0","-af",filters,"-ac","1","-ar","22050",str(tmpfile)],
                       input=base64.b64decode(data["audio_base64"]), check=True, env={"PATH": os.environ["PATH"]})
        with wave.open(str(tmpfile)) as stream:
            length = stream.getnframes()/stream.getframerate()
        if length < .25:
            raise ValueError(f"Empty audio for {name}")
        path.write_bytes(tmpfile.read_bytes())
        print(name,round(length,3),flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--cache",type=Path,required=True)
    parser.add_argument("--output",type=Path,default=RADIO)
    parser.add_argument("--generate",action="store_true")
    parser.add_argument("ids",nargs="*")
    args = parser.parse_args()
    args.cache.mkdir(parents=True,exist_ok=True)
    args.output.mkdir(parents=True,exist_ok=True)
    cues = json.loads((RADIO/"lines.json").read_text())["lines"]
    for cue in cues:
        if not args.ids or cue["id"] in args.ids:
            render(cue,args)


if __name__ == "__main__":
    main()
