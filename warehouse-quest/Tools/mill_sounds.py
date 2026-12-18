"""Generate original, quiet mono mechanical Foley for Millbrook. Python standard library."""
import math, random, struct, wave
from pathlib import Path

out = Path(__file__).resolve().parents[1] / 'Assets/Resources/Radio'
rate = 22050
rng = random.Random(19520602)
tau = 2 * math.pi

def render(name, seconds, impacts=(), bed=None):
    values = [0.0] * int(rate * seconds)
    if bed:
        slow = medium = 0
        for n in range(len(values)):
            t = n/rate
            noise = rng.uniform(-1,1)
            slow += .018*(noise-slow)
            medium += .14*(noise-medium)
            values[n] = bed(t, slow, medium)
        # Crossfade ends for a seamless machinery loop.
        tail = int(.22 * rate)
        for n in range(tail):
            blend = .5-.5*math.cos(math.pi*n/tail)
            values[n] = values[n]*blend + values[-tail+n]*(1-blend)
        values = values[:-tail]
    for start, gain, modes, grit in impacts:
        pos = int(start*rate)
        low = 0
        for n in range(min(len(values)-pos, rate)):
            t = n/rate
            low += .3*(rng.uniform(-1,1)-low)
            decay = sum(a*math.exp(-t/d)*math.sin(tau*f*t) for f,d,a in modes)
            values[pos+n] += gain*(1-math.exp(-t*1200))*(decay + grit*low*math.exp(-t*44))
    peak = max(map(abs,values))
    with wave.open(str(out / ('works-'+name+'.wav')), 'wb') as clip:
        clip.setparams((1,2,rate,0,'NONE',''))
        clip.writeframes(struct.pack('<%dh'%len(values), *(round(v*14700/peak) for v in values)))

wood = [(92,.083,1),(137,.057,.48),(277,.025,.32),(415,.011,.23)]
tin = [(389,.052,.53),(617,.083,.48),(917,.06,.29),(1478,.027,.11)]
render('lid',.66,[(0,.32,tin,.96),(.055,.74,wood,1),(.081,.45,tin,.53)])
render('stamp',.6,[(0,.53,wood,.91),(.113,.19,tin,.4),(.182,.21,wood,.77)])
render('case',.75,[(0,.7,wood,1),(.041,.29,wood,.85),(.128,.14,tin,.43)])
render('hearth',7.22,bed=lambda t,s,m: (s+.17*m+.034*math.sin(tau*65*t))*(.79+.09*math.sin(tau*2*t/7)+.08*math.sin(tau*5*t/7)))
render('wheels',6.22,[(i*.75+delta,scale,wood,.88) for i in range(8) for delta,scale in ((.03,.46),(.205,.27))],lambda t,s,m: .9*s+.135*m+.048*math.sin(tau*48*t))
