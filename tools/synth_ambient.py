# Telifsiz, tamamen sentezlenmiş ambiyans döngüleri (22.05 kHz mono 16-bit WAV)
import sys, wave
import numpy as np
from scipy import signal

SR = 22050
L = 24            # döngü uzunluğu (sn)
F = 2             # dikişsiz döngü için çapraz geçiş (sn)
N = (L + F) * SR
rng = np.random.default_rng(42)
OUT = sys.argv[1]


def lp(x, hz, order=2):
    b, a = signal.butter(order, hz / (SR / 2), 'low')
    return signal.lfilter(b, a, x)


def hp(x, hz, order=2):
    b, a = signal.butter(order, hz / (SR / 2), 'high')
    return signal.lfilter(b, a, x)


def bp(x, lo, hi, order=2):
    b, a = signal.butter(order, [lo / (SR / 2), hi / (SR / 2)], 'band')
    return signal.lfilter(b, a, x)


def brown(n):
    w = rng.standard_normal(n)
    b = np.cumsum(w)
    b = hp(b, 20)
    return b / (np.abs(b).max() + 1e-9)


def pink(n):
    w = rng.standard_normal(n)
    b = [0.049922035, -0.095993537, 0.050612699, -0.004408786]
    a = [1, -2.494956002, 2.017265875, -0.522189400]
    p = signal.lfilter(b, a, w)
    return p / (np.abs(p).max() + 1e-9)


def slow_lfo(n, rate, depth, phase=0.0):
    t = np.arange(n) / SR
    return 1 - depth + depth * (0.5 + 0.5 * np.sin(2 * np.pi * rate * t + phase))


def smooth_noise(n, hz):
    # yavaş rastgele zarf (0..1)
    k = max(2, int(n / SR * hz))
    pts = rng.random(k + 3)
    x = np.interp(np.linspace(0, k, n), np.arange(k + 3), pts)
    return lp(x, max(0.05, hz), 1)


def place(buf, ev, at):
    end = min(len(buf), at + len(ev))
    buf[at:end] += ev[:end - at]


def loopify(x):
    head = x[:F * SR].copy()
    tail = x[L * SR:L * SR + F * SR]
    fade = np.linspace(0, 1, F * SR)
    out = x[:L * SR].copy()
    out[:F * SR] = head * fade + tail * (1 - fade)
    return out


def normalize(x, rms_db=-21.0, peak=0.89):
    rms = np.sqrt(np.mean(x ** 2)) + 1e-9
    x = x * (10 ** (rms_db / 20) / rms)
    m = np.abs(x).max()
    if m > peak:
        x = x * (peak / m)
    return x


def save(name, x):
    x = normalize(loopify(x))
    pcm = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    with wave.open(f"{OUT}/{name}", "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    print(name, len(pcm) / SR, "s")


def reverb(x, taps=((0.031, .5), (0.047, .4), (0.071, .3), (0.113, .22), (0.167, .15), (0.241, .1))):
    y = x.copy()
    for d, g in taps:
        s = int(d * SR)
        y[s:] += x[:-s] * g
    return y


# 1) Yumuşak yağmur: pembe gürültü yatağı + tek tek damlalar
def rain():
    bed = lp(pink(N), 2400) * 0.7 + lp(brown(N), 600) * 0.6
    bed *= slow_lfo(N, 0.07, 0.15)
    drops = np.zeros(N)
    for _ in range(int(L * 55)):
        dur = int(SR * rng.uniform(0.004, 0.02))
        e = rng.standard_normal(dur) * np.exp(-np.linspace(0, 7, dur))
        f = rng.uniform(1800, 6000)
        e = bp(e, f * 0.7, min(f * 1.3, SR / 2 - 100))
        place(drops, e * rng.uniform(0.05, 0.35), rng.integers(0, N - dur))
    save("ambient_rain.wav", bed + lp(drops, 5000) * 0.9)


# 2) Orman deresi: akan su + kabarcıklı "şırıltı"
def stream():
    bed = bp(pink(N), 300, 2600) * 0.8 * (0.75 + 0.25 * smooth_noise(N, 0.5))
    bed += lp(brown(N), 250) * 0.3
    bub = np.zeros(N)
    t_all = 0
    while t_all < N - SR:
        dur = int(SR * rng.uniform(0.02, 0.07))
        tt = np.arange(dur) / SR
        f0 = rng.uniform(500, 1400)
        f = f0 * (1 + rng.uniform(0.3, 1.2) * tt / tt[-1])  # yükselen kabarcık sesi
        ph = 2 * np.pi * np.cumsum(f) / SR
        e = np.sin(ph) * np.sin(np.pi * tt / tt[-1]) ** 2
        place(bub, e * rng.uniform(0.04, 0.16), t_all)
        t_all += int(SR * rng.exponential(0.07))
    save("ambient_stream.wav", bed + lp(bub, 3000))


# 3) Gece ormanı: hafif rüzgâr + cırcır böcekleri + uzakta baykuş
def night():
    bed = lp(brown(N), 500) * 0.55 * (0.7 + 0.3 * smooth_noise(N, 0.15))
    crick = np.zeros(N)
    for c in range(3):  # üç ayrı cırcır böceği
        f = rng.uniform(4200, 5200)
        period = rng.uniform(0.55, 0.9)
        pos = rng.uniform(0, period) * SR
        gain = rng.uniform(0.025, 0.05)
        while pos < N - SR:
            pulses = rng.integers(3, 5)
            for p in range(pulses):
                dur = int(SR * 0.016)
                tt = np.arange(dur) / SR
                e = np.sin(2 * np.pi * f * tt) * np.sin(np.pi * tt / tt[-1])
                place(crick, e * gain, int(pos + p * SR * 0.028))
            pos += period * SR * rng.uniform(0.9, 1.1)
        crick *= 1  # her böcek ayrı ses seviyesinde
    owl = np.zeros(N)
    for at in (5.0, 16.5):  # uzakta iki kez "hu-huu"
        for k, (start, dur, f) in enumerate(((0, 0.28, 410), (0.42, 0.55, 380))):
            n = int(dur * SR); tt = np.arange(n) / SR
            env = np.sin(np.pi * tt / tt[-1]) ** 1.5
            fm = f * (1 + 0.015 * np.sin(2 * np.pi * 6 * tt)) * (1 - 0.05 * tt / dur)
            e = (np.sin(2 * np.pi * np.cumsum(fm) / SR) + 0.25 * np.sin(4 * np.pi * np.cumsum(fm) / SR)) * env
            place(owl, e * 0.09, int((at + start) * SR))
    owl = reverb(lp(owl, 1200))
    save("ambient_night.wav", bed + lp(crick, 7000) + owl)


# 4) Rüzgâr: süpürülen bant geçiren filtreyle esen rüzgâr
def wind():
    src = pink(N) * 0.6 + brown(N) * 0.6
    out = np.zeros(N)
    blk = 1024
    zi = None
    centers = 250 + 650 * smooth_noise(N, 0.12)
    gust = 0.45 + 0.55 * smooth_noise(N, 0.18)
    for i in range(0, N, blk):
        c = centers[i]
        b, a = signal.butter(2, [max(60, c * 0.55) / (SR / 2), (c * 1.6) / (SR / 2)], 'band')
        if zi is None:
            zi = signal.lfilter_zi(b, a) * 0
        seg, zi = signal.lfilter(b, a, src[i:i + blk], zi=zi)
        out[i:i + blk] = seg
    save("ambient_wind.wav", out * gust + lp(brown(N), 120) * 0.25)


# 5) Peri çanları: masalsı pentatonik çan sesleri + yumuşak ses yatağı
def chimes():
    pad = np.zeros(N)
    t = np.arange(N) / SR
    for f, g in ((220.0, .05), (329.63, .035), (440.0, .025)):
        pad += g * np.sin(2 * np.pi * f * t + rng.uniform(0, 6)) * (0.6 + 0.4 * smooth_noise(N, 0.1))
    bells = np.zeros(N)
    scale = [523.25, 587.33, 659.25, 783.99, 880.0, 1046.5, 1174.66, 1318.5]
    pos = int(0.5 * SR)
    while pos < N - 3 * SR:
        f = rng.choice(scale)
        dur = int(SR * 2.6)
        tt = np.arange(dur) / SR
        env = np.exp(-tt * 1.8) * (1 - np.exp(-tt * 300))
        e = (np.sin(2 * np.pi * f * tt) + 0.4 * np.sin(2 * np.pi * f * 2.76 * tt) * np.exp(-tt * 3)
             + 0.2 * np.sin(2 * np.pi * f * 5.4 * tt) * np.exp(-tt * 6)) * env
        place(bells, e * rng.uniform(0.05, 0.11), pos)
        pos += int(SR * rng.uniform(0.6, 2.2))
    bells = reverb(bells, ((0.09, .45), (0.17, .35), (0.26, .25), (0.37, .18), (0.51, .12), (0.68, .08)))
    shimmer = hp(pink(N), 6000) * 0.04 * smooth_noise(N, 0.3)
    save("ambient_chimes.wav", pad + bells + shimmer)


rain(); stream(); night(); wind(); chimes()
