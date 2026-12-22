"""
Frontline ses efekti ureticisi (11 Aralik 2026).

Eksik olaylar icin kisa, KOD ile uretilmis (sentez) wav'lar: topcu atisi,
patlama, yukseltme, satis, us vurulmasi. Disaridan ornek/kayit KULLANILMAZ,
bu yuzden telif sorunu yoktur (bkz. Assets/Audio/LICENSES.md, CC0).

Kullanim (proje kokunden):
    python tools/audio/gen_sfx.py

Cikti: Assets/Resources/Audio/<ad>.wav  (AudioManager.Resources.Load ile okur).
Deterministiktir: ayni script ayni dosyalari uretir (sabit seed).
Gereksinim: numpy.
"""
import os
import wave

import numpy as np

SR = 22050
OUT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Resources", "Audio")


def t_axis(seconds):
    return np.arange(int(SR * seconds)) / SR


def lowpass(x, k):
    """Basit hareketli ortalama alcak geciren (k ornek)."""
    if k <= 1:
        return x
    kernel = np.ones(k) / k
    return np.convolve(x, kernel, mode="same")


def sweep(seconds, f0, f1):
    """Ustel frekans taramali sinus (f0 -> f1)."""
    t = t_axis(seconds)
    k = np.log(f1 / f0) / seconds
    phase = 2 * np.pi * f0 * (np.exp(k * t) - 1) / k
    return np.sin(phase)


def env_exp(seconds, decay):
    t = t_axis(seconds)
    return np.exp(-t * decay)


def noise(seconds, rng):
    return rng.uniform(-1.0, 1.0, int(SR * seconds))


def ping(seconds, freq, decay, harmonics=(1.0, 0.4, 0.15)):
    t = t_axis(seconds)
    s = np.zeros_like(t)
    for i, a in enumerate(harmonics, start=1):
        s += a * np.sin(2 * np.pi * freq * i * t)
    return s * np.exp(-t * decay)


def place(buf, clip, start_seconds):
    i = int(SR * start_seconds)
    end = min(len(buf), i + len(clip))
    buf[i:end] += clip[: end - i]


def finish(x, peak=0.8, fade_ms=8):
    x = x - np.mean(x)
    m = np.max(np.abs(x)) or 1.0
    x = x / m * peak
    n = int(SR * fade_ms / 1000)
    x[:n] *= np.linspace(0, 1, n)
    x[-n:] *= np.linspace(1, 0, n)
    return x


def write(name, x):
    os.makedirs(OUT, exist_ok=True)
    path = os.path.normpath(os.path.join(OUT, name + ".wav"))
    data = (np.clip(x, -1, 1) * 32767).astype("<i2")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())
    print("yazildi:", path, "%.2f sn" % (len(x) / SR))


def cannon(rng):
    d = 0.5
    thump = sweep(d, 150, 42) * env_exp(d, 9)
    crack = lowpass(noise(d, rng), 6) * env_exp(d, 40)
    return finish(thump * 0.9 + crack * 0.6)


def explosion(rng):
    d = 1.0
    rumble = lowpass(noise(d, rng), 40) * env_exp(d, 4.5)
    sub = sweep(d, 70, 28) * env_exp(d, 3.5)
    crack = lowpass(noise(d, rng), 5) * env_exp(d, 30)
    return finish(rumble * 1.0 + sub * 0.9 + crack * 0.5)


def upgrade(rng):
    d = 0.6
    buf = np.zeros(int(SR * d))
    for i, f in enumerate([523.25, 659.25, 783.99, 1046.5]):  # C5 E5 G5 C6
        place(buf, ping(0.3, f, 9), i * 0.075)
    return finish(buf)


def sell(rng):
    d = 0.35
    buf = np.zeros(int(SR * d))
    place(buf, ping(0.2, 1318.5, 14), 0.0)
    place(buf, ping(0.25, 1760.0, 12), 0.07)
    return finish(buf, peak=0.7)


def base_hit(rng):
    d = 0.6
    thud = sweep(d, 110, 38) * env_exp(d, 7)
    crack = lowpass(noise(d, rng), 4) * env_exp(d, 28)
    buzz = (np.sin(2 * np.pi * 96 * t_axis(d)) + np.sin(2 * np.pi * 101 * t_axis(d))) * env_exp(d, 8)
    return finish(thud * 0.9 + crack * 0.6 + buzz * 0.25)


# ------------------------------------------------------------ koy sesleri

def pluck(freq, seconds, rng, damp=0.996, bright=0.5):
    """Karplus-Strong telli calgi (baglama tinisi)."""
    n = int(SR * seconds)
    p = max(2, int(round(SR / freq)))
    line = lowpass(rng.uniform(-1, 1, p), 1 if bright > 0.7 else 2).copy()
    out = np.empty(n)
    for start in range(0, n, p):
        m = min(p, n - start)
        out[start:start + m] = line[:m]
        line = damp * 0.5 * (line + np.roll(line, 1))
    return out


def arrow(rng):
    d = 0.16
    twang = pluck(330, d, rng, 0.97) * env_exp(d, 26)
    whoosh = (noise(d, rng) - lowpass(noise(d, rng), 8)) * env_exp(d, 34)
    return finish(twang * 0.8 + whoosh * 0.25, peak=0.42)


def mirror(rng):
    d = 0.5
    zap = sweep(d, 2400, 700) * env_exp(d, 11)
    return finish(zap * 0.5 + ping(d, 1864.7, 9) * 0.5 + lowpass(noise(d, rng), 3) * env_exp(d, 22) * 0.3, peak=0.55)


def smoke(rng):
    d = 0.6
    t = t_axis(d)
    return finish(lowpass(noise(d, rng), 14) * np.sin(np.pi * t / d) ** 2, peak=0.4, fade_ms=20)


def bug_death(rng):
    d = 0.16
    pop = sweep(d, 620, 150) * env_exp(d, 24)
    crunch = lowpass(noise(d, rng), 3) * env_exp(d, 45)
    return finish(pop * 0.6 + crunch * 0.7, peak=0.45)


def click(rng):
    d = 0.09
    return finish(sweep(d, 900, 420) * env_exp(d, 60) + lowpass(noise(d, rng), 5) * env_exp(d, 90) * 0.5, peak=0.5, fade_ms=3)


def build(rng):
    d = 0.55
    buf = np.zeros(int(SR * d))
    for k, at in enumerate((0.0, 0.14, 0.28)):   # uc cekic vurusu
        hit = sweep(0.2, 260 + 40 * k, 120) * env_exp(0.2, 26) + lowpass(noise(0.2, rng), 4) * env_exp(0.2, 55) * 0.7
        place(buf, hit, at)
    return finish(buf, peak=0.65)


def bell(rng):
    """Dalga geliyor: koy cani, iki vurus."""
    d = 1.6
    buf = np.zeros(int(SR * d))
    for at in (0.0, 0.42):
        t = t_axis(d - at)
        s = sum(a * np.sin(2 * np.pi * 440 * r * t) * np.exp(-t * k)
                for r, a, k in ((0.5, .5, 1.8), (1, 1, 2.6), (1.19, .6, 3.4), (1.5, .4, 4), (2, .5, 5), (2.74, .3, 7)))
        place(buf, s, at)
    return finish(buf, peak=0.6, fade_ms=20)


# Huseyni/ussak rengi: la uzerinde dogal minor, inici ezgi (kendi bestemiz).
NOTE = {"E3": 164.81, "G3": 196.0, "A3": 220.0, "B3": 246.94, "C4": 261.63, "D4": 293.66,
        "E4": 329.63, "F4": 349.23, "G4": 392.0, "A4": 440.0, "D3": 146.83, "A2": 110.0, "G2": 98.0, "E2": 82.41, "D2": 73.42}


def jingle(rng, notes, step):
    buf = np.zeros(int(SR * (step * len(notes) + 1.0)))
    for i, n in enumerate(notes):
        place(buf, pluck(NOTE[n], 1.0, rng) + 0.5 * pluck(NOTE[n] * 2, 1.0, rng), i * step)
    return finish(buf, peak=0.75, fade_ms=30)


def music(rng):
    """Baglama + bas + darbuka; 16 olcu, dikissiz doner (kuyruk basa sarilir)."""
    beat = 60.0 / 104
    bars = 16
    total = int(SR * beat * 4 * bars)
    buf = np.zeros(total)

    def add(clip, beats, gain):
        i = int(SR * beats * beat)
        idx = (i + np.arange(len(clip))) % total
        np.add.at(buf, idx, clip * gain)

    a = [("A3", 0, 1), ("C4", 1, .5), ("D4", 1.5, .5), ("E4", 2, 1.5), ("D4", 3.5, .5),
         ("E4", 4, .5), ("G4", 4.5, .5), ("F4", 5, .5), ("E4", 5.5, .5), ("D4", 6, 2)]
    a2 = [("C4", 0, .5), ("D4", .5, .5), ("E4", 1, .5), ("D4", 1.5, .5), ("C4", 2, 1), ("B3", 3, 1),
          ("C4", 4, .5), ("B3", 4.5, .5), ("G3", 5, 1), ("A3", 6, 2)]
    b = [("A4", 0, 1.5), ("G4", 1.5, .5), ("F4", 2, .5), ("E4", 2.5, .5), ("F4", 3, 1),
         ("G4", 4, 1), ("F4", 5, .5), ("E4", 5.5, .5), ("D4", 6, 2)]
    for part, at in ((a, 0), (a2, 8), (a, 16), (a2, 24), (b, 32), (a2, 40), (b, 48), (a2, 56)):
        for n, t, ln in part:
            f = NOTE[n]
            add(pluck(f, 1.6, rng) + 0.35 * pluck(f * 1.003, 1.6, rng), at + t, 0.42)
            if ln >= 1.5:                      # uzun seste tezene tekrari
                add(pluck(f, 0.9, rng), at + t + 1, 0.22)
    chords = ["A2", "D3", "G2", "A2", "A2", "D3", "G2", "A2", "D3", "G2", "G2", "A2", "D3", "G2", "G2", "A2"]
    for i, r in enumerate(chords):
        for t in (0, 1.5, 3):
            add(pluck(NOTE[r], 1.4, rng, 0.994), i * 4 + t, 0.40)
    dum = sweep(0.32, 130, 62) * env_exp(0.32, 13)
    tek = (noise(0.09, rng) - lowpass(noise(0.09, rng), 5)) * env_exp(0.09, 55)
    for i in range(bars):                      # duyek: dum tek - tek dum - tek -
        for t in (0, 2):
            add(dum, i * 4 + t, 0.55)
        for t, g in ((.5, .14), (1.5, .14), (3, .16), (3.5, .06)):
            add(tek, i * 4 + t, g)
    buf = 0.5 * (buf + np.roll(buf, 1))        # donguyu bozmayan yumusatma
    buf = np.tanh(buf / np.std(buf) * 0.32)    # tepeleri ez, genel sesi ac
    return buf / np.max(np.abs(buf)) * 0.7


# ------------------------------------------------------------ doga ve dev bocek

def thunder(rng):
    d = 2.4
    crack = lowpass(noise(d, rng), 3) * env_exp(d, 22)
    roll = lowpass(noise(d, rng), 70) * env_exp(d, 1.7) * (0.6 + 0.4 * np.sin(2 * np.pi * 5 * t_axis(d)))
    sub = sweep(d, 64, 26) * env_exp(d, 2.2)
    return finish(crack * 0.8 + roll * 2.2 + sub * 0.5, peak=0.85, fade_ms=40)


def collapse(rng):
    d = 1.1
    buf = lowpass(noise(d, rng), 28) * env_exp(d, 4) * 1.4
    for i in range(9):   # yuvarlanan tas ve kiris tiklamalari
        k = lowpass(noise(0.12, rng), 7) * env_exp(0.12, 38)
        place(buf, k * rng.uniform(0.4, 0.9), 0.04 + i * 0.085 + rng.uniform(0, 0.04))
    return finish(buf, peak=0.75)


def horn(rng):
    d = 1.7
    t = t_axis(d)
    f = 92 * (1 + 0.012 * np.sin(2 * np.pi * 5 * t))
    phase = 2 * np.pi * np.cumsum(f) / SR
    tone = sum(np.sin(phase * h) / h for h in range(1, 9))
    env = np.minimum(1, t / 0.12) * np.minimum(1, (d - t) / 0.5)
    return finish(lowpass(tone * env, 6) + lowpass(noise(d, rng), 60) * env * 0.5, peak=0.8, fade_ms=30)


def loopable(x, fade=0.6):
    n = int(SR * fade)
    k = np.linspace(0, 1, n)
    y = x[:-n].copy()
    y[:n] = y[:n] * np.sqrt(k) + x[-n:] * np.sqrt(1 - k)
    y -= y.mean()
    return y


def rain(rng):
    x = noise(6.6, rng) - lowpass(noise(6.6, rng), 3)
    y = loopable(lowpass(x, 3) + lowpass(noise(6.6, rng), 24) * 0.8)
    return y / np.max(np.abs(y)) * 0.55


def wind(rng):
    d = 8.6
    t = t_axis(d)
    y = loopable(lowpass(noise(d, rng), 34) * (0.55 + 0.45 * np.sin(2 * np.pi * t / 4.0) ** 2) + lowpass(noise(d, rng), 9) * 0.10)
    return y / np.max(np.abs(y)) * 0.6


def main():
    rng = np.random.default_rng(1211)
    write("tower_fire_cannon", cannon(rng))
    write("explosion", explosion(rng))
    write("tower_upgrade", upgrade(rng))
    write("tower_sell", sell(rng))
    write("base_hit", base_hit(rng))
    write("tower_fire_mg", arrow(rng))
    write("tower_fire_sniper", mirror(rng))
    write("tower_fire_timewarp", smoke(rng))
    write("unit_death", bug_death(rng))
    write("ui_click", click(rng))
    write("tower_build", build(rng))
    write("wave_start", bell(rng))
    write("victory", jingle(rng, ["A3", "C4", "E4", "A4", "G4", "A4"], 0.17))
    write("defeat", jingle(rng, ["E4", "D4", "C4", "B3", "A3"], 0.30))
    write("music_loop", music(rng))
    write("thunder", thunder(rng))
    write("collapse", collapse(rng))
    write("horn", horn(rng))
    write("rain_loop", rain(rng))
    write("wind_loop", wind(rng))


if __name__ == "__main__":
    main()
