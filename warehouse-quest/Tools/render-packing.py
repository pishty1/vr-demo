"""Render seamless mono machinery beds for the relief shift, using only the standard library."""
from array import array
from math import exp, sin, tau
from pathlib import Path
from random import Random
import wave

rate = 22050
folder = Path(__file__).resolve().parents[1] / "Assets/Resources/Radio"


def bed(name, seconds, rolling):
    rng = Random(173 if rolling else 444)
    n = seconds * rate
    samples = [0.] * n
    low = mid = air = 0.
    # Warm up the filters with the same noise that precedes the loop seam.
    noise = [rng.uniform(-1, 1) for _ in range(n)]
    for i in range(-3000, n):
        low += .022 * (noise[i] - low)
        mid += .119 * (noise[i] - mid)
        air += .40 * (noise[i] - air)
        if i < 0:
            continue
        phase = tau * i / n
        if rolling:
            samples[i] = (.19 * (mid - low) + .03 * (air - mid)) * (.84 + .12 * sin(phase*11))
        else:
            # Two slowly beating motors behind a broad wash of circulating air.
            motor = .046*sin(phase*seconds*98) + .031*sin(phase*(seconds*98+3))
            motor += .022*sin(phase*seconds*196 + .21*sin(phase*3))
            samples[i] = motor + (.55*low + .11*mid + .014*air) * (.91 + .08*sin(phase*2))
    # Soft roller joints or distant pneumatic releases. Wrap the tails across the seam.
    count = 20 if rolling else 3
    for k in range(count):
        at = round(n*(k+rng.uniform(-.03,.03))/count)
        hz = rng.uniform(118,165)
        gain = rng.uniform(.58,1)
        for j in range(round(rate*(.23 if rolling else .8))):
            t = j/rate
            if rolling:
                sound = (.27*sin(tau*hz*t)+.12*sin(tau*hz*2.63*t)+.19*mid)*exp(-32*t)
            else:
                sound = (.105*(air-mid)+.12*mid)*exp(-6*t)
            samples[(at+j)%n] += sound*gain*min(1,t/(.006 if rolling else .09))
            r = rng.uniform(-1,1)
            mid += .14*(r-mid)
            air += .54*(r-air)
    assert max(map(abs,samples))<1
    with wave.open(str(folder/(name+".wav")), "wb") as out:
        out.setparams((1,2,rate,0,"NONE",""))
        out.writeframes(array('h',(round(x*32767) for x in samples)).tobytes())


bed("packing-motors",11,False)
bed("packing-rollers",6,True)

# Short paired clicks with a decaying tin resonance.
def lid():
    sound = array('h')
    rng = Random(52)
    for i in range(round(rate*.34)):
        v=0
        for delay,hz in ((0,482),(.071,647)):
            t=i/rate-delay
            if t>=0:
                v+=min(1,t/.002)*(.34*sin(tau*hz*t)*exp(-37*t)+.14*sin(tau*hz*2.48*t)*exp(-29*t)+rng.uniform(-.39,.39)*exp(-99*t))
        sound.append(round(v*28000))
    with wave.open(str(folder/"tin-click.wav"),"wb") as out:
        out.setparams((1,2,rate,0,"NONE",""))
        out.writeframes(sound.tobytes())

lid()

# Low gearing, a short measure of dry ingredients and a muffled desk bell.
for name, duration in (("drive",5),("scoop",.41),("bell",1.21)):
    rng=Random(558)
    sound=array('h')
    low=high=0.
    for i in range(round(rate*duration)):
        t=i/rate
        p=tau*t
        if name=="drive":
            v=(.089*sin(65*p)+.049*sin(130*p+.16*sin(2*p))+.018*sin(263*p))*(.87+.12*sin(2*p))
        elif name=="scoop":
            noise=rng.uniform(-1,1)
            low+=.062*(noise-low)
            high+=.28*(noise-high)
            v=(high-low)*.74*sin(p/(2*duration))**2*(.85+.15*sin(17*p))
        else:
            v=min(1,t/.006)*(.32*sin(622*p)*exp(-5*t)+.101*sin(1253*p)*exp(-10*t)+.07*sin(1750*p)*exp(-18*t))
        sound.append(round(v*28000))
    with wave.open(str(folder/f"mill-{name}.wav"),"wb") as out:
        out.setparams((1,2,rate,0,"NONE",""))
        out.writeframes(sound.tobytes())
