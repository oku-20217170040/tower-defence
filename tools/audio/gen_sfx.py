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


def main():
    rng = np.random.default_rng(1211)
    write("tower_fire_cannon", cannon(rng))
    write("explosion", explosion(rng))
    write("tower_upgrade", upgrade(rng))
    write("tower_sell", sell(rng))
    write("base_hit", base_hit(rng))


if __name__ == "__main__":
    main()
