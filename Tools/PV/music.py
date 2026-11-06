"""Original score and ambience for the PV, synthesised from scratch.

96 BPM in 4/4: one bar is exactly 2.5 s (60 frames), so shots can cut on bar lines.
The theme is stated on piano, then handed to a local instrument in each of the seven lands.
"""
import os

import numpy as np
from scipy import signal as sg

SR = 48000
BAR = 2.5
BEAT = BAR / 4
TOTAL = 42.2 * BAR
rng = np.random.default_rng(2026)


def T(bar, beat=0.0):
    return (bar + beat / 4.0) * BAR


def mtof(m):
    return 440.0 * 2 ** ((m - 69) / 12.0)


def _sos(kind, fc, order=2):
    return sg.butter(order, np.asarray(fc) / (SR / 2), kind, output="sos")


def lp(x, fc, order=2):
    return sg.sosfilt(_sos("low", min(fc, SR * 0.45), order), x)


def hp(x, fc, order=2):
    return sg.sosfilt(_sos("high", fc, order), x)


def bp(x, lo, hi, order=2):
    return sg.sosfilt(_sos("band", [lo, min(hi, SR * 0.45)], order), x)


def tgrid(n):
    return np.arange(n) / SR


def adsr(n, a, d, s, r):
    na, nd, nr = int(a * SR), int(d * SR), int(r * SR)
    e = np.full(n, float(s))
    na = min(na, n)
    e[:na] = np.linspace(0, 1, na, endpoint=False) ** 1.4
    nd = min(nd, n - na)
    if nd > 0:
        e[na:na + nd] = np.linspace(1, s, nd)
    nr = min(nr, n)
    if nr > 0:
        e[-nr:] *= np.linspace(1, 0, nr) ** 1.6
    return e


class Mix:
    def __init__(self, seconds):
        self.n = int(seconds * SR)
        self.buses = {}

    def put(self, bus, x, t, pan=0.0, gain=1.0):
        b = self.buses.setdefault(bus, np.zeros((self.n, 2)))
        i = int(t * SR)
        if i < 0:
            x = x[-i:]
            i = 0
        m = min(len(x), self.n - i)
        if m <= 0:
            return
        th = (pan + 1) * np.pi / 4
        b[i:i + m, 0] += x[:m] * np.cos(th) * gain
        b[i:i + m, 1] += x[:m] * np.sin(th) * gain


# ------------------------------------------------------------------ instruments
def piano(m, dur, vel=0.7):
    f = mtof(m)
    n = int((dur + 1.6) * SR)
    t = tgrid(n)
    B = 0.00032 * (1 + max(0, (m - 60)) / 30)
    out = np.zeros(n)
    parts = min(14, int(15000 / f))
    for k in range(1, parts + 1):
        fk = k * f * np.sqrt(1 + B * k * k)
        amp = (0.25 + 0.75 * vel) ** (1 + k * 0.2) / k ** 1.05
        tau = (2.4 - (m - 40) * 0.022) / (1 + 0.42 * k)
        env = 0.72 * np.exp(-t / tau) + 0.28 * np.exp(-t / (tau * 3.6))
        ph = rng.uniform(0, 6.28)
        out += amp * env * (np.sin(2 * np.pi * fk * t + ph) + 0.55 * np.sin(2 * np.pi * fk * 1.00045 * t + ph * 1.3))
    ham = lp(rng.normal(size=n), 2600) * np.exp(-t / 0.005) * 0.3 * vel
    out = (out + ham) * 0.34
    rel = int(0.32 * SR)
    stop = int(dur * SR)
    e = np.ones(n)
    if stop + rel < n:
        e[stop:stop + rel] = np.linspace(1, 0, rel) ** 1.5
        e[stop + rel:] = 0
    return out * e * np.minimum(1, t / 0.0015)


def _saws(f, n, voices, spread, vib, depth, delay=0.2):
    t = tgrid(n)
    v = np.minimum(1, t / max(delay, 1e-3))
    out = np.zeros(n)
    for i in range(voices):
        det = 1 + spread * (i - (voices - 1) / 2) / max(voices - 1, 1) + rng.normal() * spread * 0.1
        vb = 1 + depth * v * np.sin(2 * np.pi * (vib + rng.normal() * 0.3) * t + rng.uniform(0, 6.28))
        fc = f(t) if callable(f) else f
        ph = np.cumsum(fc * det * vb) / SR + rng.random()
        out += 2 * (ph % 1) - 1
    return out / np.sqrt(voices)


def strings(m, dur, vel=0.6, att=0.28, rel=0.7, section=True):
    f = mtof(m)
    n = int((dur + rel) * SR)
    x = _saws(f, n, 7 if section else 3, 0.009, 5.3, 0.003)
    x = lp(x, 900 + 2600 * vel + f * 1.2)
    x = hp(x, 90)
    return x * adsr(n, att, 0.1, 0.92, rel) * (0.2 + 0.5 * vel) * 0.32


def horn(m, dur, vel=0.6, att=0.1, rel=0.3):
    f = mtof(m)
    n = int((dur + rel) * SR)
    x = _saws(f, n, 4, 0.004, 4.6, 0.0014, 0.3)
    t = tgrid(n)
    x = sg.sosfilt(_sos("low", 700 + 1500 * vel, 2), x) + 0.15 * lp(x, 2400)
    return x * adsr(n, att, 0.1, 0.85, rel) * 0.24 * (0.4 + vel)


def formant(x, peaks):
    return sum(bp(x, f * (1 - w), f * (1 + w)) * g for f, w, g in peaks)


def bowed(m, dur, vel=0.7, slide=0.05, vib=(5.8, 0.008), peaks=((320, 0.3, 1.0), (1100, 0.28, 0.8), (2600, 0.25, 0.4)), start=None, att=0.05, rel=0.14):
    """Single bowed line: cello, erhu."""
    f = mtof(m)
    n = int((dur + rel) * SR)
    f0 = mtof(start) if start is not None else f

    def curve(t):
        return f + (f0 - f) * np.exp(-t / max(slide, 1e-3))
    x = _saws(curve, n, 2, 0.0015, vib[0], vib[1], 0.14)
    return formant(x, peaks) * adsr(n, att, 0.1, 0.9, rel) * vel * 0.55


def blown(m, dur, vel=0.6, breath=0.1, vib=(5.2, 0.006), start=None, scoop=0.07, h2=0.2, h3=0.06, att=0.06, rel=0.12, band=0.07):
    """Flute family: suling, shakuhachi, ney."""
    f = mtof(m)
    n = int((dur + rel) * SR)
    t = tgrid(n)
    f0 = mtof(start) if start is not None else f
    fc = f + (f0 - f) * np.exp(-t / scoop)
    v = 1 + vib[1] * np.minimum(1, t / 0.3) * np.sin(2 * np.pi * vib[0] * t)
    ph = np.cumsum(fc * v) / SR * 2 * np.pi
    tone = np.sin(ph) + h2 * np.sin(2 * ph + 0.4) + h3 * np.sin(3 * ph + 1.0)
    nz = bp(rng.normal(size=n), f * (1 - band), f * (1 + band) * 2.2)
    return (tone * 0.55 + nz * breath * 3) * adsr(n, att, 0.08, 0.9, rel) * vel * 0.6


def pluck(m, dur, vel=0.7, damp=0.5, bright=0.6, body=None, ring=None, buzz=0.0):
    """Karplus-Strong string, processed one period at a time."""
    f = mtof(m)
    n = int((dur + (ring or 0.5)) * SR)
    D = int(SR / f)
    ratio = (SR / f) / D
    n2 = int(n / ratio) + D + 2
    y = np.zeros(n2)
    burst = rng.uniform(-1, 1, D)
    burst = lp(burst, 500 + 9000 * bright)
    y[:D] = burst - burst.mean()
    g = 0.5 * (1 + (0.9985 - 0.0055 * damp) ** 1)
    s = 0.5 * (0.5 + 0.5 * damp)
    decay = 0.99985 - 0.0024 * damp
    i = D
    while i + D <= n2:
        a = y[i - D:i]
        y[i:i + D] = (a * (1 - s) + np.roll(a, 1) * s) * decay
        i += D
    x = np.interp(np.arange(n) * 1.0 / ratio, np.arange(n2), y)
    if buzz > 0:
        x = x + buzz * np.tanh(x * 6) * bp(np.abs(x) * 2, 900, 6000)
    if body:
        x = x * 0.5 + formant(x, body) * 1.1
    e = np.ones(n)
    r = int(0.06 * SR)
    e[-r:] = np.linspace(1, 0, r)
    return x * e * vel


def metal(f, dur, vel=0.7, ratios=(1, 2.76, 5.4, 8.9), amps=(1, 0.5, 0.25, 0.1), taus=(1.6, 0.8, 0.4, 0.15), beat=2.6):
    n = int(dur * SR)
    t = tgrid(n)
    out = np.zeros(n)
    for r, a, tau in zip(ratios, amps, taus):
        out += a * np.exp(-t / tau) * (np.sin(2 * np.pi * f * r * t) + 0.7 * np.sin(2 * np.pi * (f * r + beat) * t))
    return out * vel * 0.22 * np.minimum(1, t / 0.001)


def temple_bell(f, dur=7.0, vel=1.0):
    n = int(dur * SR)
    t = tgrid(n)
    ratios = (0.5, 1.0, 1.183, 1.506, 2.0, 2.514, 2.662, 3.011, 4.166, 5.433)
    out = np.zeros(n)
    for i, r in enumerate(ratios):
        tau = 3.6 / (1 + i * 0.5)
        a = 1.0 / (1 + i * 0.32)
        out += a * np.exp(-t / tau) * (np.sin(2 * np.pi * f * r * t + i) + 0.8 * np.sin(2 * np.pi * (f * r * 1.0009) * t + i * 2))
    strike = lp(rng.normal(size=n), 900) * np.exp(-t / 0.012) * 0.6
    return (out + strike) * vel * 0.14 * np.minimum(1, t / 0.004)


def gong(f, dur=4.0, vel=0.8):
    n = int(dur * SR)
    t = tgrid(n)
    out = np.zeros(n)
    for r, a, tau in ((1, 1, 1.8), (1.52, 0.5, 1.4), (2.01, 0.4, 1.0), (2.7, 0.3, 0.8), (3.6, 0.2, 0.5)):
        out += a * np.exp(-t / tau) * np.sin(2 * np.pi * f * r * t * (1 + 0.012 * np.exp(-t / 0.5)))
    return out * vel * 0.18 * np.minimum(1, t / 0.012)


def membrane(f, tau, vel=0.8, drop=1.5, tone=1.0, noise_amt=0.3, nb=(300, 3000)):
    n = int((tau * 6 + 0.05) * SR)
    t = tgrid(n)
    ph = 2 * np.pi * np.cumsum(f * (1 + drop * np.exp(-t / 0.018))) / SR
    x = tone * np.sin(ph) * np.exp(-t / tau)
    x = x + noise_amt * bp(rng.normal(size=n), *nb) * np.exp(-t / (tau * 0.35))
    return x * vel * 0.5


def hat(vel=0.4, tau=0.03):
    n = int(tau * 8 * SR)
    t = tgrid(n)
    return hp(rng.normal(size=n), 6500) * np.exp(-t / tau) * vel * 0.2


def timp(f, vel=0.8):
    return membrane(f, 0.5, vel, drop=0.25, noise_amt=0.1, nb=(80, 500))


def wood(f=900, vel=0.5):
    n = int(0.12 * SR)
    t = tgrid(n)
    return np.sin(2 * np.pi * f * t) * np.exp(-t / 0.018) * vel * 0.32


# ------------------------------------------------------------------ harmony and theme
CH = {
    "D": (38, [57, 62, 64, 66, 69, 74]), "A/C#": (37, [52, 57, 61, 64, 69, 71]), "Bm": (35, [54, 59, 62, 66, 69, 71]),
    "G": (31, [50, 55, 59, 62, 67, 69]), "D/F#": (42, [50, 57, 62, 66, 69, 74]), "Em7": (40, [52, 59, 62, 67, 71, 74]),
    "Asus": (33, [52, 57, 62, 64, 69, 71]), "A": (33, [52, 57, 61, 64, 69, 73]),
    "E": (40, [59, 64, 66, 68, 71, 76]), "B/D#": (39, [54, 59, 63, 66, 71, 73]), "C#m": (37, [56, 61, 64, 68, 71, 73]),
    "A2": (33, [52, 57, 61, 64, 69, 71]), "F#m7": (42, [54, 61, 64, 69, 73, 76]), "Esus": (40, [59, 64, 66, 69, 71, 76]),
}
THEME1 = [[(0, 1, 69), (1, 1, 74), (2, 1.5, 76), (3.5, 0.5, 78)], [(0, 2, 76), (2, 1, 73), (3, 1, 69)],
          [(0, 1, 71), (1, 1, 74), (2, 1.5, 78), (3.5, 0.5, 76)], [(0, 3, 74), (3, 0.5, 71), (3.5, 0.5, 69)]]
THEME2 = [[(0, 1, 67), (1, 1, 71), (2, 1.5, 74), (3.5, 0.5, 76)], [(0, 2, 78), (2, 1, 76), (3, 1, 74)],
          [(0, 1, 76), (1, 1, 79), (2, 1, 78), (3, 1, 76)], [(0, 2, 76), (2, 2, 73)]]


def arp(mx, bar, name, vel=0.5, pattern=(0, 1, 2, 3, 4, 3, 2, 1), pan=0.0, bus="piano", beats=4, octave=0):
    bass, tones = CH[name]
    mx.put(bus, piano(bass + 12 + octave, BEAT * 3, vel * 0.9), T(bar), pan - 0.1)
    step = BEAT / 2
    for i, p in enumerate(pattern):
        if i * 0.5 >= beats:
            break
        mx.put(bus, piano(tones[p] + octave, BEAT * 2.2, vel * rng.uniform(0.62, 0.8)), T(bar) + i * step + rng.normal() * 0.004, pan + (p - 2.5) * 0.08)


def pad(mx, bar, name, bars=1, vel=0.45, bus="strings", top=5, att=0.35):
    bass, tones = CH[name]
    mx.put(bus, strings(bass + 12, BAR * bars, vel * 0.9, att=att), T(bar), -0.25)
    for i, m in enumerate(tones[:top]):
        mx.put(bus, strings(m, BAR * bars, vel, att=att), T(bar), -0.4 + i * 0.2, 0.7)


def line(mx, bar, phrase, fn, shift=0, bus="lead", pan=0.0, gain=1.0, **kw):
    for b, notes in enumerate(phrase):
        for beat, dur, m in notes:
            mx.put(bus, fn(m + shift, dur * BEAT * 1.02, **kw), T(bar + b, beat), pan, gain)


def melody_piano(mx, bar, phrase, shift=0, vel=0.72):
    for b, notes in enumerate(phrase):
        for beat, dur, m in notes:
            mx.put("piano", piano(m + shift, dur * BEAT * 1.1, vel), T(bar + b, beat) + rng.normal() * 0.005, 0.12)


def score(mx):
    # --- sky: the piano alone
    for i, m in enumerate((81, 78, 76, 74, 76, 78, 81, 85)):
        mx.put("piano", piano(m, BEAT * 3, 0.42 - i * 0.012), T(0.2) + i * BEAT * 0.8, 0.25 - i * 0.05)
    mx.put("piano", piano(50, BAR * 2, 0.4), T(0, 0.4), -0.2)
    mx.put("piano", piano(57, BAR * 2, 0.36), T(0, 0.8), -0.1)
    arp(mx, 2, "G", 0.42, pattern=(1, 2, 3, 4, 5, 4, 3, 2))
    arp(mx, 3, "Asus", 0.46, pattern=(1, 2, 3, 4, 5, 4, 3, 2))
    pad(mx, 2, "G", 2, 0.26, att=1.2, top=3)
    # --- the kampung and the road: the theme, twice
    prog = ["D", "A/C#", "Bm", "G", "G", "D/F#", "Em7", "Asus"]
    for i, c in enumerate(prog):
        if c == "Asus":
            arp(mx, 4 + i, c, 0.5 + 0.02 * i, beats=2)
            arp(mx, 4 + i + 0.5, "A", 0.5 + 0.02 * i, beats=2)
            pad(mx, 4 + i, c, 0.5, 0.22 + 0.025 * i, att=0.5)
            pad(mx, 4 + i + 0.5, "A", 0.5, 0.22 + 0.025 * i, att=0.3)
            continue
        arp(mx, 4 + i, c, 0.5 + 0.02 * i)
        pad(mx, 4 + i, c, 1, 0.22 + 0.025 * i, att=0.5)
    melody_piano(mx, 4, THEME1)
    melody_piano(mx, 8, THEME2, vel=0.74)
    line(mx, 8, THEME2, blown, shift=12, pan=-0.2, gain=0.48, vel=0.5, breath=0.06)
    # --- the die wakes
    arp(mx, 12, "D", 0.56, pattern=(2, 3, 4, 5, 4, 5, 4, 3), octave=12)
    arp(mx, 13, "A", 0.58, pattern=(2, 3, 4, 5, 4, 5, 4, 3), octave=12)
    pad(mx, 12, "D", 1, 0.5)
    pad(mx, 13, "A", 1, 0.56)
    line(mx, 12, THEME1[:2], strings, shift=12, bus="strings", gain=1.1, vel=0.7, att=0.12)
    for i in range(16):
        mx.put("harp", pluck(74 + (0, 2, 4, 7, 9, 12, 14, 16)[i % 8], 1.5, 0.3, damp=0.2, bright=0.5), T(13) + i * BAR / 16, -0.5 + i * 0.06)
    # --- the fear grows
    for b, (root, ch) in enumerate(((35, [47, 54, 59, 62]), (31, [46, 50, 55, 58]), (30, [46, 49, 52, 58]))):
        bar = 14 + b
        for m in ch:
            n = strings(m, BAR, 0.46, att=0.2)
            trem = 0.72 + 0.28 * np.sign(np.sin(2 * np.pi * 7.5 * tgrid(len(n))))
            mx.put("strings", n * lp(trem, 60), T(bar), rng.uniform(-0.4, 0.4), 1.15)
        mx.put("strings", strings(root, BAR, 0.6, att=0.1), T(bar), -0.2, 1.2)
        for beat in (0, 1.5, 3):
            mx.put("perc", timp(mtof(root + 12 if root < 36 else root), 0.56 + b * 0.1), T(bar, beat), -0.1)
        for beat in range(8):
            mx.put("piano", piano(root + 24, BEAT * 0.5, 0.36 + b * 0.03), T(bar, beat / 2), -0.3)
    cello = [(14, 0, 2, 59), (14, 2, 1, 62), (14, 3, 1, 66), (15, 0, 2, 67), (15, 2, 1, 66), (15, 3, 1, 62), (16, 0, 1.5, 58), (16, 1.5, 0.5, 61), (16, 2, 2, 66)]
    for bar, beat, dur, m in cello:
        mx.put("lead", bowed(m - 12, dur * BEAT * 1.04, 0.8, start=m - 13), T(bar, beat), -0.15, 0.85)
    # --- the choice
    pad(mx, 17, "G", 1, 0.6, att=0.4)
    pad(mx, 18, "A", 1, 0.74, att=0.3)
    arp(mx, 17, "G", 0.56)
    arp(mx, 18, "A", 0.6)
    for i, m in enumerate((69, 71, 73, 74, 76, 78, 79, 81)):
        mx.put("strings", strings(m, BEAT * 0.6, 0.6 + i * 0.03, att=0.04, rel=0.2), T(18, 2) + i * BEAT / 4, 0.2, 1.1)
    mx.put("perc", timp(mtof(45), 0.8), T(18, 3.5), 0)

    # --- 1 China: erhu over pipa
    pad(mx, 19, "D", 1, 0.3)
    pad(mx, 20, "Bm", 1, 0.3)
    mx.put("perc", gong(220, 3.0, 0.5), T(19), 0.3)
    erhu = dict(vib=(6.4, 0.012), peaks=((780, 0.25, 1.0), (1500, 0.2, 0.6), (3100, 0.2, 0.4)), slide=0.05)
    for bar, beat, dur, m, st in ((19, 0, 1, 69, 67), (19, 1, 1, 74, 71), (19, 2, 1.5, 76, 74), (19, 3.5, 0.5, 78, None), (20, 0, 1, 76, 78), (20, 1, 0.5, 74, None), (20, 1.5, 0.5, 71, None), (20, 2, 2, 69, 71)):
        mx.put("lead", bowed(m, dur * BEAT * 1.05, 0.95, start=st, **erhu), T(bar, beat), 0.1)
    for i in range(32):
        m = ((74, 81, 78, 81, 74, 78, 76, 78) if i < 16 else (71, 78, 74, 78, 71, 74, 73, 74))[i % 8]
        mx.put("harp", pluck(m, 0.4, 0.34, damp=0.8, bright=0.75), T(19) + i * BEAT / 4, -0.4, 0.8)
    for b in (19, 20):
        for beat in (0.5, 1.5, 2.5, 3, 3.5):
            mx.put("perc", wood(1050, 0.5), T(b, beat), 0.45)

    # --- 2 Las Vegas: muted horn and a walking bass
    pad(mx, 21, "G", 1, 0.2, top=3)
    pad(mx, 22, "A", 1, 0.22, top=3)
    walk = (43, 47, 50, 52, 45, 49, 52, 55)
    for i, m in enumerate(walk):
        mx.put("bass", pluck(m, 0.6, 0.8, damp=0.9, bright=0.3), T(21) + i * BEAT, -0.05)
    tr = dict(vib=(5.6, 0.004), peaks=((1200, 0.18, 1.0), (2600, 0.16, 0.7)), slide=0.02)
    for bar, beat, dur, m in ((21, 0, 0.66, 74), (21, 0.66, 0.34, 77), (21, 1, 1, 78), (21, 2.66, 1.34, 81), (22, 0, 1, 81), (22, 1, 0.66, 79), (22, 1.66, 0.34, 77), (22, 2, 1, 76)):
        mx.put("lead", bowed(m, dur * BEAT, 0.74, att=0.02, **tr), T(bar, beat), 0.15)
    for b in (21, 22):
        for beat in (0, 1, 1.66, 2, 3, 3.66):
            mx.put("perc", hat(0.5 if beat in (1, 3) else 0.32, 0.05), T(b, beat), 0.3)
    for beat, c in ((1.66, [55, 59, 62, 65]), (3.0, [57, 61, 64, 67])):
        for m in c:
            mx.put("piano", piano(m + 12, BEAT * 0.5, 0.42), T(21 if beat < 2 else 22, beat), -0.2)
    for i in range(3):
        mx.put("harp", metal(1568, 0.7, 0.5, beat=0), T(22, 3 + i * 0.33), 0.3)

    # --- 3 Japan: koto, shakuhachi and the bell
    mx.put("perc", temple_bell(110, 6.0, 0.6), T(23), 0.0)
    In = (62, 67, 69, 70, 74, 75, 74, 70)
    for i in range(16):
        mx.put("harp", pluck(In[i % 8] + (12 if 8 <= i < 12 else 0), 0.9, 0.46, damp=0.42, bright=0.85), T(23) + i * BEAT / 2, -0.35 + (i % 8) * 0.08)
    shk = dict(breath=0.22, vib=(4.2, 0.01), scoop=0.14, h2=0.1, h3=0.1, band=0.1)
    for bar, beat, dur, m, st in ((23, 0.5, 1.5, 81, 80), (23, 2, 2, 82, 81), (24, 0, 1.5, 81, 82), (24, 1.5, 2.5, 74, 75)):
        mx.put("lead", blown(m - 12, dur * BEAT, 0.9, start=st - 12, **shk), T(bar, beat), 0.15, 0.9)

    # --- 4 Malaysia: gamelan and rebana
    mx.put("perc", gong(92, 4.0, 0.8), T(25), 0)
    a = (69, 71, 74, 76, 74, 71, 69, 66)
    for i in range(32):
        m = a[i % 8] + (5 if i >= 16 and i % 8 < 4 else 0)
        mx.put("harp", metal(mtof(m + 12), 0.8, 0.5), T(25) + i * BEAT / 4, -0.4 + (i % 2) * 0.8, 0.8)
    for b in (25, 26):
        for beat, drum in ((0, 0), (0.75, 1), (1.5, 0), (2, 1), (2.75, 1), (3.5, 0)):
            x = membrane(120, 0.1, 0.9, drop=0.5, noise_amt=0.15) if drum == 0 else membrane(380, 0.04, 0.5, drop=0.3, noise_amt=0.6, nb=(800, 5000))
            mx.put("perc", x, T(b, beat), 0.2 if drum else -0.1)
    su = dict(breath=0.14, vib=(5.0, 0.008), scoop=0.05, h2=0.3)
    for bar, beat, dur, m in ((25, 0, 1.5, 78), (25, 1.5, 0.5, 76), (25, 2, 2, 74), (26, 0, 1, 71), (26, 1, 1, 74), (26, 2, 2, 69)):
        mx.put("lead", blown(m + 12, dur * BEAT, 0.62, **su), T(bar, beat), -0.1, 0.9)

    # --- 5 India: tanpura, sitar and tabla
    for i in range(8):
        mx.put("harp", pluck((50, 57, 62, 50)[i % 4], 1.4, 0.34, damp=0.25, bright=0.5, buzz=0.5), T(27) + i * BEAT, -0.2 + 0.1 * (i % 4))
    for bar, beat, dur, m in ((27, 0, 0.5, 69), (27, 0.5, 0.5, 74), (27, 1, 1, 76), (27, 2, 0.5, 78), (27, 2.5, 0.5, 79), (27, 3, 1, 81), (28, 0, 1, 79), (28, 1, 0.5, 78), (28, 1.5, 0.5, 76), (28, 2, 2, 74)):
        mx.put("lead", pluck(m, dur * BEAT + 0.5, 0.9, damp=0.28, bright=0.9, buzz=0.7), T(bar, beat), 0.15)
    bols = [(1, 0), (0, 0.5), (0, 1), (0, 1.5), (1, 2), (0, 2.25), (0, 2.5), (1, 3), (0, 3.5), (0, 3.75)]
    for b in (27, 28):
        for k, beat in bols:
            x = membrane(92, 0.14, 0.9, drop=0.8, noise_amt=0.1) if k else membrane(520, 0.035, 0.5, drop=0.12, noise_amt=0.3, nb=(1000, 6000))
            mx.put("perc", x, T(b, beat), 0.25 if not k else 0)

    # --- 6 Arabia: oud, ney and darbuka
    mx.put("strings", strings(50, BAR * 2, 0.34, att=0.3), T(29), 0)
    mx.put("strings", strings(57, BAR * 2, 0.3, att=0.3), T(29), 0.1)
    oud_body = ((180, 0.4, 1.0), (620, 0.3, 0.6))
    hij = [(29, 0, 62), (29, 0.5, 63), (29, 1, 66), (29, 1.5, 67), (29, 2, 69), (29, 3, 70), (29, 3.5, 69), (30, 0, 67), (30, 0.5, 66), (30, 1, 63), (30, 1.5, 66), (30, 2, 62)]
    for bar, beat, m in hij:
        mx.put("lead", pluck(m, 0.7, 1.0, damp=0.62, bright=0.55, body=oud_body), T(bar, beat), -0.2)
    ney = dict(breath=0.3, vib=(4.6, 0.01), scoop=0.1, h2=0.12, h3=0.14, band=0.12)
    for bar, beat, dur, m, st in ((29, 2, 2, 81, 79), (30, 0, 1, 82, 81), (30, 1, 1, 81, 82), (30, 2, 2, 78, 79)):
        mx.put("lead", blown(m, dur * BEAT, 0.7, start=st, **ney), T(bar, beat), 0.25, 0.75)
    for b in (29, 30):
        for k, beat in ((1, 0), (0, 0.5), (0, 1.5), (1, 2), (0, 2.5), (0, 3), (0, 3.5)):
            x = membrane(105, 0.13, 0.95, drop=0.5, noise_amt=0.12) if k else membrane(640, 0.03, 0.6, drop=0.1, noise_amt=0.7, nb=(1500, 7000))
            mx.put("perc", x, T(b, beat), 0.12)

    # --- 7 Russia: balalaika tremolo, gathering speed
    pad(mx, 31, "Bm", 1, 0.5, top=4)
    mx.put("strings", strings(35, BAR, 0.74, att=0.15), T(32), 0, 1.2)
    for m in (47, 51, 54, 57, 59):
        mx.put("strings", strings(m, BAR, 0.74, att=0.2), T(32), rng.uniform(-0.4, 0.4), 0.8)
    mx.put("harp", metal(1046, 1.2, 0.8, beat=2), T(31), 0.4, 0.8)
    mx.put("harp", metal(1046, 1.2, 0.7, beat=2), T(31, 0.5), 0.4, 0.8)
    phrase = [(31, 0, 1, 71), (31, 1, 1, 74), (31, 2, 1, 78), (31, 3, 1, 76), (32, 0, 1, 75), (32, 1, 1, 73), (32, 2, 1, 71), (32, 3, 1, 69)]
    for bar, beat, dur, m in phrase:
        t0 = T(bar, beat)
        rate = 11 if bar == 31 else 15
        for i in range(int(dur * BEAT * rate)):
            mx.put("lead", pluck(m, 0.16, 0.7, damp=0.72, bright=0.72), t0 + i / rate, -0.1, 0.9)
    for i in range(8):
        mx.put("perc", timp(mtof(47), 0.5 + i * 0.05), T(32, i / 2), 0)

    # --- dawn: everything, a step higher
    prog2 = ["E", "B/D#", "C#m", "A2"]
    mx.put("perc", gong(180, 6, 1.0), T(33), 0)
    mx.put("perc", timp(mtof(52), 1.0), T(33), 0)
    for i, c in enumerate(prog2):
        arp(mx, 33 + i, c, 0.72, pattern=(1, 2, 3, 4, 5, 4, 3, 2))
        pad(mx, 33 + i, c, 1, 0.82, top=6, att=0.14)
        b, t_ = CH[c]
        for m in (b + 24, t_[1] + 12 if t_[1] < 60 else t_[1]):
            mx.put("brass", horn(m, BAR, 0.72), T(33 + i), -0.3)
        for k in range(32):
            mx.put("harp", pluck(t_[k % 6] + 12, 1.2, 0.3, damp=0.3, bright=0.5), T(33 + i) + k * BAR / 32, -0.6 + (k % 6) * 0.2, 0.7)
    line(mx, 33, THEME1, strings, shift=14, bus="strings", gain=1.5, vel=0.86, att=0.08)
    line(mx, 33, THEME1, strings, shift=2, bus="strings", gain=1.1, vel=0.8, att=0.08)
    line(mx, 33, THEME1, blown, shift=14, pan=-0.25, gain=0.5, vel=0.7, breath=0.05)
    melody_piano(mx, 33, THEME1, shift=14, vel=0.86)
    for i, beat in enumerate((0, 2, 0, 2, 0, 2, 0)):
        mx.put("perc", timp(mtof(52), 0.7), T(33 + i // 2, beat), 0)
    # --- title: the last chord, unhurried
    mx.put("perc", temple_bell(164.8, 9.0, 1.0), T(37), 0)
    arp(mx, 37, "A2", 0.46, pattern=(1, 2, 3, 4, 5, 4, 3, 2))
    arp(mx, 38, "E", 0.44, pattern=(1, 2, 3, 4, 5, 4, 3, 2))
    arp(mx, 39, "F#m7", 0.4, pattern=(1, 2, 3, 4, 5, 4, 3, 2))
    pad(mx, 37, "A2", 1, 0.34, att=0.5)
    pad(mx, 38, "E", 1, 0.32, att=0.5)
    pad(mx, 39, "F#m7", 1, 0.3, att=0.5)
    pad(mx, 40, "E", 1.6, 0.26, att=0.5)
    for b, n_ in ((37, [(0, 3, 76), (3, 1, 73)]), (38, [(0, 3, 71), (3, 1, 68)]), (39, [(0, 2, 69), (2, 2, 71)])):
        for beat, dur, m in n_:
            mx.put("piano", piano(m + 12, dur * BEAT, 0.5), T(b, beat), 0.15)
    for m in (40, 52, 59, 64, 66, 68, 71, 76, 83):
        mx.put("piano", piano(m, BAR * 2.4, 0.48), T(40) + (m - 40) * 0.006, (m - 60) * 0.015)


# ------------------------------------------------------------------ ambience and effects
def noise_lp(n, fc, order=2):
    return lp(rng.normal(size=n), fc, order)


def wind(seconds, fc=420, depth=0.7, rate=0.17):
    n = int(seconds * SR)
    t = tgrid(n)
    x = noise_lp(n, fc)
    g = 0.55 + 0.45 * depth * np.sin(2 * np.pi * rate * t + rng.uniform(0, 6)) * np.sin(2 * np.pi * rate * 0.37 * t + 1)
    return x * g * 0.5


def cicadas(seconds):
    n = int(seconds * SR)
    t = tgrid(n)
    c = np.sin(2 * np.pi * 5200 * t) * (0.5 + 0.5 * np.sign(np.sin(2 * np.pi * 54 * t)))
    return bp(c + rng.normal(size=n) * 0.3, 4300, 6600) * (0.6 + 0.4 * np.sin(2 * np.pi * 0.21 * t)) * 0.06


def bird(f=3200):
    n = int(0.16 * SR)
    t = tgrid(n)
    fc = f * (1 + 0.25 * np.sin(2 * np.pi * 14 * t))
    return np.sin(2 * np.pi * np.cumsum(fc) / SR) * np.sin(np.pi * t / t[-1]) ** 2 * 0.1


def fade(x, a, b):
    e = np.ones(len(x))
    na, nb = int(a * SR), int(b * SR)
    e[:na] = np.linspace(0, 1, na)
    e[-nb:] = np.linspace(1, 0, nb)
    return x * e


def ambience(mx):
    dur = 25.0
    mx.put("amb", fade(wind(dur, 500), 2.5, 3), 0.0, -0.2, 0.42)
    mx.put("amb", fade(wind(dur, 700), 2.5, 3), 0.3, 0.3, 0.3)
    mx.put("amb", fade(cicadas(26), 4, 3), T(3), 0.3, 0.5)
    for i in range(18):
        t0 = rng.uniform(1, T(10))
        for k in range(int(rng.integers(2, 5))):
            mx.put("amb", bird(rng.uniform(2600, 4200)), t0 + k * 0.17, rng.uniform(-0.7, 0.7), 0.42)
    # footsteps on wet ground
    for i in range(12):
        x = membrane(95, 0.05, 0.3, drop=0.2, noise_amt=0.8, nb=(200, 1600))
        mx.put("amb", x, T(7) + i * BEAT, -0.1 + (i % 2) * 0.2, 0.34)
    # drops and the die's first shimmer
    for i in range(9):
        n = int(0.14 * SR)
        t = tgrid(n)
        f = 1100 * (1 + 2.0 * t / 0.14)
        d = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.03) * 0.14
        mx.put("amb", d, T(10) + i * 0.55 + rng.uniform(0, 0.2), rng.uniform(-0.5, 0.5), 0.8)
    for k in range(12):
        mx.put("fx", metal(2093 * 2 ** (k / 12 * 0.4), 1.4, 0.26, beat=4), T(10.8) + k * 0.1, -0.4 + k * 0.08)
    # a low weather front under the fear
    n = int(8.5 * SR)
    mx.put("amb", fade(noise_lp(n, 70, 2) * 3.4, 1.4, 1.5), T(14), 0, 0.7)
    # the seven places
    mx.put("amb", fade(bp(rng.normal(size=int(5.2 * SR)), 300, 1500) * 0.05, 0.3, 0.5), T(19), 0, 1.0)
    for i in range(26):
        n = int(0.05 * SR)
        mx.put("fx", hp(rng.normal(size=n), 1200) * np.exp(-tgrid(n) / 0.008) * 0.1, T(20, 2) + rng.uniform(0, 1.9), rng.uniform(-0.8, 0.8), 1.0)
    mx.put("amb", fade(wind(5.2, 360), 0.4, 0.5), T(21), 0, 0.3)
    mx.put("amb", fade(wind(5.2, 900), 0.4, 0.5), T(23), 0, 0.2)
    mx.put("amb", fade(cicadas(5.2), 0.4, 0.5), T(25), 0.2, 0.34)
    mx.put("amb", fade(wind(5.2, 300), 0.4, 0.5), T(29), 0, 0.3)
    mx.put("amb", fade(wind(5.2, 1100, depth=1.0, rate=0.5), 0.4, 0.5), T(31), 0, 0.46)
    # wind on the summit, then the die lands
    mx.put("amb", fade(wind(10.5, 800, depth=0.9), 1.0, 2), T(33), 0, 0.3)
    for t0, g in ((-1.42, 0.6), (-0.98, 0.5), (-0.64, 0.4), (-0.4, 0.3), (-0.24, 0.22), (-0.12, 0.14)):
        mx.put("fx", membrane(1300, 0.018, g, drop=0.1, noise_amt=0.3, nb=(1500, 6000)), T(37) + t0 - 0.02, 0.05, 1.0)
        mx.put("fx", membrane(320, 0.03, g * 0.7, drop=0.2, noise_amt=0.1), T(37) + t0 - 0.02, 0.05, 1.0)


def reverb(seconds, lowpass=4200, seed=1):
    r = np.random.default_rng(seed)
    n = int(seconds * SR)
    t = tgrid(n)
    ir = np.zeros((n, 2))
    for c in range(2):
        x = r.normal(size=n) * np.exp(-t / (seconds / 6.9))
        x = lp(x, lowpass)
        x[:int(0.018 * SR)] *= np.linspace(0, 1, int(0.018 * SR))
        ir[:, c] = x
        for d, g in ((0.011, 0.5), (0.023, 0.4), (0.037, 0.32), (0.053, 0.25)):
            ir[int((d + c * 0.003) * SR), c] += g * 8
    return ir / np.sqrt((ir ** 2).sum(0))


def render(path=None):
    mx = Mix(TOTAL)
    score(mx)
    ambience(mx)
    hall = reverb(2.9, 3800, 1)
    room = reverb(1.2, 5200, 2)
    sends = {"piano": (hall, 0.3), "strings": (hall, 0.55), "brass": (hall, 0.5), "lead": (hall, 0.32), "harp": (hall, 0.4), "perc": (room, 0.26), "bass": (room, 0.12), "fx": (hall, 0.4), "amb": (room, 0.1)}
    gains = {"piano": 0.9, "strings": 0.86, "brass": 0.8, "lead": 0.88, "harp": 0.72, "perc": 0.82, "bass": 0.9, "fx": 0.7, "amb": 0.62}
    out = np.zeros((mx.n, 2))
    lift = np.ones(mx.n)
    a_, b_ = int(T(19) * SR), int(T(33) * SR)
    lift[a_:b_] = 1.4
    lift = sg.sosfilt(_sos("low", 3), lift)
    for k, b in mx.buses.items():
        ir, wet = sends[k]
        dry = b * gains[k] * lift[:, None]
        w = np.stack([sg.fftconvolve(dry[:, 0], ir[:, 0])[:mx.n], sg.fftconvolve(dry[:, 1], ir[:, 1])[:mx.n]], 1)
        out += dry + w * wet * 3.2
    out = out * 1.0
    # gentle mastering: tame lows, soft-clip, normalise
    out = sg.sosfilt(_sos("high", 28), out, axis=0)
    out = out - 0.35 * sg.sosfilt(_sos("low", 150), out, axis=0)
    out = out + 0.3 * sg.sosfilt(_sos("high", 3200), out, axis=0)
    peak = np.abs(out).max()
    out = out / peak * 1.5
    out = np.tanh(out) / np.tanh(1.5)
    out = out * 0.89
    t = tgrid(mx.n)
    tail = np.clip((TOTAL - t) / 2.0, 0, 1)
    head = np.clip(t / 0.05, 0, 1)
    out = out * (tail * head)[:, None]
    pcm = (out * 32767).astype(np.int16)
    if path:
        np.save(path, pcm)
    return pcm, mx


if __name__ == "__main__":
    import sys
    import time
    import wave
    t0 = time.time()
    out = sys.argv[1] if len(sys.argv) > 1 else "score"
    pcm, mx = render(out + ".npy")
    with wave.open(out + ".wav", "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    print("seconds", pcm.shape[0] / SR, "render", round(time.time() - t0, 1), "peak", np.abs(pcm).max() / 32768)
    for bar in range(0, 41, 3):
        a, b = int(T(bar) * SR), int(T(bar + 3) * SR)
        r = np.sqrt((pcm[a:b].astype(np.float64) ** 2).mean()) / 32768
        print("bar %2d rms %.1f dBFS" % (bar, 20 * np.log10(r + 1e-9)))
