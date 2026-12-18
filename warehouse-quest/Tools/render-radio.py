"""Render the bundled warehouse sound effects. Requires numpy."""
import argparse
import wave
from pathlib import Path

import numpy as np


def wav(path, samples, rate=22050):
    pcm = (np.clip(samples, -1, 1) * 32767).astype("<i2")
    with wave.open(str(path), "wb") as out:
        out.setparams((1, 2, rate, 0, "NONE", "not compressed"))
        out.writeframes(pcm.tobytes())


def effects(directory, rate, missing_only=False):
    rng = np.random.default_rng(41)
    for name, duration in {"reader": .28, "latch": .21, "rubber": .19, "paper": .34, "vent": 4, "scanner": .19}.items():
        t = np.arange(round(duration * rate)) / rate
        tone = lambda hz: np.sin(2 * np.pi * hz * t)
        noise = rng.standard_normal(len(t))
        if missing_only and (directory / (name+".wav")).exists():
            continue
        if name == "scanner":
            signal = (.38*tone(1840)+.065*tone(3680))*np.exp(-((t-.064)/.035)**4)
        elif name == "reader":
            pulse = lambda start, freq: np.where(t >= start, np.exp(-26 * np.maximum(t-start, 0)) * tone(freq), 0)
            signal = .45 * (pulse(0, 640) + pulse(.11, 910))
        elif name == "vent":
            # Circular filters and whole cycles make this stationary source loop without a seam.
            wind = sum(np.roll(noise, k) for k in range(32)) / 32
            signal = .14*tone(75) + .07*tone(150) + .31*wind*(.8+.15*tone(1))
        elif name == "rubber":
            signal = (.47*tone(139)*np.exp(-25*t) + .22*noise*np.exp(-75*t))
        elif name == "latch":
            signal = (.35*noise + .26*tone(885))*np.exp(-49*t) + .25*tone(245)*np.exp(-22*t)
        else:
            rustle = np.convolve(noise, np.ones(4)/4, mode="same")
            signal = rustle*(.62*np.exp(-((t-.067)/.041)**2)+.42*np.exp(-((t-.21)/.045)**2))
        if name != "vent":
            signal *= np.minimum(1,t/.003)*np.minimum(1,(duration-t)/.012)
        wav(directory / (name+".wav"), signal, rate)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--missing-only", action="store_true", help="Keep audio that has already been rendered")
    args = parser.parse_args()
    directory = Path(__file__).resolve().parents[1] / "Assets/Resources/Radio"
    effects(directory, 22050, args.missing_only)


if __name__ == "__main__":
    main()
