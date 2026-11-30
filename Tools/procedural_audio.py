"""
Modul sintesis efek suara prosedural untuk FarmGame.

Kenapa modul ini ada
--------------------
Versi lama membuat semua SFX dari satu sinus murni + decay eksponensial. Hasilnya
terdengar seperti "beep" komputer. Modul ini menambahkan empat hal yang membuat
bunyi terasa dibuat manusia/benda:

1. Harmonik  - beberapa partial dengan detune kecil dan fase acak.
2. ADSR      - attack/decay/sustain/release, bukan hanya turun eksponensial.
3. Transient - lapisan noise pendek untuk "kontak" (tanah, kayu, batu).
4. Ruang     - reverb murah dari 3 tap delay.

Selain itu setiap suara punya beberapa VARIAN (default 3) dengan seed berbeda,
supaya pengulangan tidak terdengar identik. File ditulis sebagai:

    <nama>.wav, <nama>_2.wav, <nama>_3.wav

`Rendering/SoundPlayer.cs` mengelompokkan nama-nama itu dan memilih acak.

Semua keacakan memakai random.Random(seed) -> output deterministik. Regenerate
tidak akan mengubah bunyi yang sudah ada.

Cara pakai
----------
    python Tools/procedural_audio.py            # tulis ke Assets/SFX
    python Tools/procedural_audio.py folder/    # tulis ke folder lain

Menambah bunyi baru: tulis fungsi `_voice_nama(seed) -> list[float]` lalu
daftarkan di VOICES. Tidak perlu menyentuh kode C#.
"""

from __future__ import annotations

import math
import os
import random
import re
import struct
import sys
import wave
import zlib

RATE = 22050          # Hz, mono 16-bit (sama dengan aset lama)
VARIANTS = 3          # jumlah versi per suara
PEAK = 0.92           # level normalisasi, menyisakan ruang untuk pantulan reverb
TAU = math.tau


# --------------------------------------------------------------------------- dasar

def synth(duration: float, fn, rate: int = RATE, fade: float = 0.003) -> list[float]:
    """Bangun sampel dari fungsi waktu->nilai, dengan fade pendek anti-klik."""
    n = int(duration * rate)
    out: list[float] = []
    for i in range(n):
        t = i / rate
        v = fn(t)
        if t < fade:
            v *= t / fade
        elif t > duration - fade:
            v *= max(0.0, (duration - t) / fade)
        out.append(v)
    return out


def adsr(t: float, dur: float, attack: float = 0.004, decay: float = 0.05,
         sustain: float = 0.4, release: float = 0.08) -> float:
    """Envelope ADSR sederhana; parameter dijepit supaya aman untuk durasi pendek."""
    release = min(release, dur * 0.9)
    attack = min(attack, dur * 0.5)
    decay = min(decay, max(0.001, dur - attack - release))
    if t < attack:
        return t / attack if attack > 0 else 1.0
    if t < attack + decay:
        k = (t - attack) / decay
        return 1.0 + (sustain - 1.0) * k
    if t < dur - release:
        return sustain
    return sustain * max(0.0, (dur - t) / release) if release > 0 else 0.0


def note(freq: float, dur: float, seed: int = 0,
         partials=((1.0, 1.0), (2.0, 0.32), (3.0, 0.12)),
         attack: float = 0.004, decay: float = 0.05, sustain: float = 0.4,
         release: float = 0.08, glide: float = 0.0) -> list[float]:
    """
    Nada ber-harmonik. `partials` = (rasio frekuensi, amplitudo).
    Setiap partial di-detune sedikit dan diberi fase acak; `glide` menurunkan
    pitch secara eksponensial (untuk "pop"/pukulan).
    """
    rng = random.Random(seed)
    phases = [rng.uniform(0.0, TAU) for _ in partials]
    detunes = [1.0 + rng.uniform(-0.012, 0.012) for _ in partials]
    vibrato_freq = rng.uniform(4.8, 6.0)

    def fn(t: float) -> float:
        env = adsr(t, dur, attack, decay, sustain, release)
        if glide:
            f0 = freq * (1.0 - glide * math.exp(-22.0 * t))
        else:
            f0 = freq
        v = 0.0
        for (ratio, amp), ph, dt in zip(partials, phases, detunes):
            v += amp * math.sin(TAU * f0 * ratio * dt * t + ph)
        v *= 1.0 + 0.012 * math.sin(TAU * vibrato_freq * t)   # vibrato halus
        return v * env

    return synth(dur, fn)


def noise(dur: float, seed: int = 0, k: float = 8.0,
          lowpass: float = 0.0) -> list[float]:
    """
    Noise dengan decay eksponensial. `lowpass` 0..1 mengatur kecerahan:
    1.0 = nyaris putih, 0.1 = tanah/kain yang lembut.
    """
    rng = random.Random(seed)
    state = 0.0

    def fn(t: float) -> float:
        nonlocal state
        raw = rng.uniform(-1.0, 1.0)
        if lowpass:
            state += (raw - state) * lowpass
            raw = state
        return raw * math.exp(-k * t)

    return synth(dur, fn)


def thump(freq: float, dur: float, seed: int = 0, drop: float = 0.5) -> list[float]:
    """Pukulan rendah dengan pitch turun (kayu, batu, kick)."""
    return note(freq, dur, seed,
                partials=((1.0, 1.0), (2.0, 0.18)),
                attack=0.002, decay=0.05, sustain=0.12, release=0.06,
                glide=drop)


def bell(freq: float, dur: float, seed: int = 0) -> list[float]:
    """Nada logam dengan partial inharmonik (koin, bintang)."""
    return note(freq, dur, seed,
                partials=((1.0, 1.0), (1.51, 0.34), (2.01, 0.40),
                          (2.66, 0.16), (2.99, 0.10)),
                attack=0.002, decay=0.04, sustain=0.10, release=dur * 0.55)


# --------------------------------------------------------------------------- utilitas

def mix(*parts: list[float]) -> list[float]:
    """Tumpuk beberapa lapisan sampel."""
    n = max((len(p) for p in parts), default=0)
    out = [0.0] * n
    for part in parts:
        for i, s in enumerate(part):
            out[i] += s
    return out


def gain(samples: list[float], g: float) -> list[float]:
    return [s * g for s in samples]


def delay(samples: list[float], n: int) -> list[float]:
    """Geser sampel ke kanan sejauh n sampel (untuk arpeggio/ketukan beruntun)."""
    if n <= 0:
        return list(samples)
    return [0.0] * n + list(samples)


def normalize(samples: list[float], peak: float = PEAK) -> list[float]:
    """Normalisasi ke `peak` + soft-clip, supaya tumpukan lapisan tidak pecah."""
    m = max((abs(s) for s in samples), default=0.0)
    if m < 1e-6:
        return samples
    g = peak / m
    return [math.tanh(s * g * 1.05) / math.tanh(1.05) for s in samples]


def room(samples: list[float], seed: int = 0) -> list[float]:
    """Reverb murah: tiga pantulan dengan jarak/gain sedikit diacak per seed."""
    rng = random.Random(seed ^ 0x5F37)
    taps = [(0.024 * rng.uniform(0.9, 1.1), 0.18 * rng.uniform(0.85, 1.0)),
            (0.043 * rng.uniform(0.9, 1.1), 0.12 * rng.uniform(0.85, 1.0)),
            (0.071 * rng.uniform(0.9, 1.1), 0.08 * rng.uniform(0.85, 1.0))]
    tail = int(max(d for d, _ in taps) * RATE) + 1
    out = list(samples) + [0.0] * tail
    for d, g in taps:
        n = int(d * RATE)
        for i, s in enumerate(samples):
            out[i + n] += s * g
    return out


def write_wav(path: str, samples: list[float], rate: int = RATE) -> None:
    """Tulis sampel float -1..1 sebagai WAV mono 16-bit."""
    frames = bytearray()
    for s in samples:
        frames += struct.pack("<h", int(max(-1.0, min(1.0, s)) * 32000))
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(rate)
        w.writeframes(bytes(frames))


# --------------------------------------------------------------------------- voice
# Setiap voice adalah fungsi murni: seed -> daftar sampel. Seed mengubah detune,
# fase, timing, dan noise sehingga varian tidak terdengar identik.

def _voice_hoe(seed: int) -> list[float]:
    dirt = noise(0.16, seed, k=10.0, lowpass=0.30)
    hit = thump(165.0, 0.18, seed, drop=0.50)
    body = note(230.0, 0.10, seed, partials=((1.0, 1.0), (2.3, 0.20)),
                decay=0.05, sustain=0.15, release=0.05)
    return room(mix(gain(dirt, 0.85), gain(hit, 0.90), gain(body, 0.20)), seed)


def _voice_water(seed: int) -> list[float]:
    rng = random.Random(seed)
    pour = noise(0.30, seed, k=3.2, lowpass=0.12)
    bubbles = []
    for i in range(4):
        f = rng.uniform(380.0, 980.0)
        d = rng.uniform(0.05, 0.10)
        start = int(rng.uniform(0.0, 0.16) * RATE)
        bubbles.append(delay(
            note(f, d, seed + 31 * i, partials=((1.0, 1.0), (2.0, 0.22)),
                 decay=0.04, sustain=0.10, release=0.04),
            start))
    return room(mix(gain(pour, 0.55), *[gain(b, 0.45) for b in bubbles]), seed)


def _voice_plant(seed: int) -> list[float]:
    a = note(659.3, 0.12, seed, partials=((1.0, 1.0), (2.0, 0.30), (3.0, 0.12)),
             decay=0.06, sustain=0.15, release=0.05)
    b = delay(note(987.8, 0.16, seed + 7,
                   partials=((1.0, 1.0), (2.0, 0.25), (4.0, 0.10)),
                   decay=0.07, sustain=0.20, release=0.07), int(0.055 * RATE))
    rustle = noise(0.10, seed + 3, k=11.0, lowpass=0.40)
    return room(mix(gain(a, 0.60), gain(b, 0.50), gain(rustle, 0.25)), seed)


def _voice_harvest(seed: int) -> list[float]:
    a = note(784.0, 0.13, seed, partials=((1.0, 1.0), (2.0, 0.35), (3.0, 0.10)),
             decay=0.06, sustain=0.18, release=0.06)
    b = delay(bell(1046.5, 0.20, seed + 5), int(0.06 * RATE))
    return room(mix(gain(a, 0.60), gain(b, 0.55)), seed)


def _voice_coin(seed: int) -> list[float]:
    a = bell(1318.5, 0.22, seed)
    b = delay(bell(1760.0, 0.20, seed + 9), int(0.05 * RATE))
    return room(mix(gain(a, 0.65), gain(b, 0.45)), seed)


def _voice_wood(seed: int) -> list[float]:
    knock = noise(0.13, seed, k=13.0, lowpass=0.50)
    low = thump(150.0, 0.15, seed, drop=0.40)
    res = note(520.0, 0.09, seed + 2, partials=((1.0, 1.0), (2.1, 0.20)),
               decay=0.04, sustain=0.10, release=0.04)
    return room(mix(gain(knock, 0.80), gain(low, 0.85), gain(res, 0.25)), seed)


def _voice_stone(seed: int) -> list[float]:
    bright = noise(0.12, seed, k=16.0, lowpass=0.90)
    low = thump(105.0, 0.12, seed, drop=0.35)
    grit = delay(noise(0.06, seed + 5, k=20.0, lowpass=0.70), int(0.025 * RATE))
    return room(mix(gain(bright, 0.80), gain(low, 0.80), gain(grit, 0.40)), seed)


def _voice_door(seed: int) -> list[float]:
    creak = note(196.0, 0.24, seed, partials=((1.0, 1.0), (2.0, 0.15)),
                 attack=0.030, decay=0.08, sustain=0.45, release=0.10)
    low = note(147.0, 0.26, seed + 4, partials=((1.0, 1.0), (1.5, 0.12)),
               attack=0.025, decay=0.10, sustain=0.40, release=0.12)
    rub = noise(0.22, seed + 2, k=2.5, lowpass=0.08)
    return room(mix(gain(creak, 0.55), gain(low, 0.50), gain(rub, 0.35)), seed)


def _voice_eat(seed: int) -> list[float]:
    crunches = []
    for i in range(3):
        crunches.append(delay(
            noise(0.05, seed + i * 13, k=22.0, lowpass=0.55),
            int((0.03 + 0.05 * i) * RATE)))
    tone = note(330.0, 0.10, seed, partials=((1.0, 1.0), (2.0, 0.25)),
                decay=0.05, sustain=0.20, release=0.05)
    return room(mix(gain(tone, 0.35), *[gain(c, 0.65) for c in crunches]), seed)


def _voice_ui_open(seed: int) -> list[float]:
    a = note(523.3, 0.10, seed, partials=((1.0, 1.0), (4.0, 0.28), (7.0, 0.08)),
             attack=0.006, decay=0.05, sustain=0.20, release=0.06)
    b = delay(note(784.0, 0.12, seed + 3,
                   partials=((1.0, 1.0), (4.0, 0.22), (7.0, 0.06)),
                   attack=0.006, decay=0.05, sustain=0.20, release=0.07),
              int(0.045 * RATE))
    return room(mix(gain(a, 0.55), gain(b, 0.50)), seed)


def _voice_ui_close(seed: int) -> list[float]:
    a = note(392.0, 0.09, seed, partials=((1.0, 1.0), (3.0, 0.22)),
             attack=0.005, decay=0.04, sustain=0.18, release=0.05)
    b = delay(note(261.6, 0.13, seed + 3, partials=((1.0, 1.0), (3.0, 0.18)),
                   attack=0.005, decay=0.05, sustain=0.18, release=0.07),
              int(0.045 * RATE))
    return room(mix(gain(a, 0.55), gain(b, 0.55)), seed)


def _voice_select(seed: int) -> list[float]:
    a = note(880.0, 0.055, seed, partials=((1.0, 1.0), (2.0, 0.30), (3.0, 0.10)),
             attack=0.002, decay=0.02, sustain=0.10, release=0.03)
    b = delay(note(1760.0, 0.05, seed + 2, partials=((1.0, 1.0), (2.0, 0.15)),
                   attack=0.002, decay=0.02, sustain=0.08, release=0.03),
              int(0.020 * RATE))
    return room(mix(gain(a, 0.55), gain(b, 0.25)), seed)


def _voice_pop(seed: int) -> list[float]:
    drop = note(1200.0, 0.09, seed, partials=((1.0, 1.0), (2.0, 0.20)),
                attack=0.002, decay=0.03, sustain=0.15, release=0.04,
                glide=0.42)
    click = noise(0.03, seed + 6, k=26.0, lowpass=0.85)
    return room(mix(gain(drop, 0.80), gain(click, 0.35)), seed)


def _voice_good(seed: int) -> list[float]:
    a = note(784.0, 0.08, seed, partials=((1.0, 1.0), (2.0, 0.30), (3.0, 0.12)),
             attack=0.003, decay=0.04, sustain=0.18, release=0.05)
    b = delay(note(1174.7, 0.14, seed + 4,
                   partials=((1.0, 1.0), (2.0, 0.26), (3.0, 0.08)),
                   attack=0.003, decay=0.05, sustain=0.18, release=0.07),
              int(0.05 * RATE))
    return room(mix(gain(a, 0.55), gain(b, 0.55)), seed)


def _voice_wrong(seed: int) -> list[float]:
    a = note(233.1, 0.17, seed, partials=((1.0, 1.0), (1.005, 0.60),
                                          (2.0, 0.20)),
             attack=0.004, decay=0.06, sustain=0.35, release=0.08)
    b = delay(note(196.0, 0.20, seed + 5, partials=((1.0, 1.0), (2.0, 0.15)),
                   attack=0.004, decay=0.07, sustain=0.30, release=0.09),
              int(0.06 * RATE))
    rumble = noise(0.20, seed + 8, k=4.0, lowpass=0.10)
    return room(mix(gain(a, 0.50), gain(b, 0.45), gain(rumble, 0.20)), seed)


def _voice_win(seed: int) -> list[float]:
    freqs = (523.3, 659.3, 784.0, 1046.5)
    parts = []
    for i, f in enumerate(freqs):
        dur = 0.34 if i == len(freqs) - 1 else 0.14
        parts.append(delay(
            note(f, dur, seed + i * 11,
                 partials=((1.0, 1.0), (2.0, 0.28), (3.0, 0.10)),
                 attack=0.004, decay=0.06, sustain=0.25, release=dur * 0.5),
            int(i * 0.085 * RATE)))
    return room(mix(*[gain(p, 0.5) for p in parts]), seed)


def _voice_star(seed: int) -> list[float]:
    a = bell(1568.0, 0.24, seed)
    b = delay(bell(2093.0, 0.26, seed + 7), int(0.04 * RATE))
    sparkle = noise(0.06, seed + 2, k=20.0, lowpass=0.95)
    return room(mix(gain(a, 0.55), gain(b, 0.40), gain(sparkle, 0.12)), seed)


def _voice_combo(seed: int) -> list[float]:
    a = note(987.8, 0.07, seed, partials=((1.0, 1.0), (2.0, 0.35), (3.0, 0.15)),
             attack=0.002, decay=0.03, sustain=0.15, release=0.04)
    b = delay(note(1318.5, 0.11, seed + 3,
                   partials=((1.0, 1.0), (2.0, 0.30), (3.0, 0.10)),
                   attack=0.002, decay=0.04, sustain=0.16, release=0.05),
              int(0.035 * RATE))
    return room(mix(gain(a, 0.50), gain(b, 0.55)), seed)


VOICES = {
    # dunia
    "hoe": _voice_hoe,
    "water": _voice_water,
    "plant": _voice_plant,
    "harvest": _voice_harvest,
    "coin": _voice_coin,
    "wood": _voice_wood,
    "stone": _voice_stone,
    "door": _voice_door,
    "eat": _voice_eat,
    # UI
    "ui_open": _voice_ui_open,
    "ui_close": _voice_ui_close,
    "select": _voice_select,
    # minigame
    "pop": _voice_pop,
    "good": _voice_good,
    "wrong": _voice_wrong,
    "win": _voice_win,
    "star": _voice_star,
    "combo": _voice_combo,
}


# --------------------------------------------------------------------------- output

def _seed(name: str, variant: int) -> int:
    """Seed stabil per (nama, varian) agar hasil generate selalu sama."""
    return (zlib.crc32(name.encode("utf-8")) & 0x7FFFFFFF) + variant * 7919


def _human_gain(name: str, variant: int) -> float:
    """Variasi volume ±1 dB antar varian (telinga mendeteksi level yang sama persis)."""
    rng = random.Random(_seed(name, variant) ^ 0x1234)
    return 10 ** (rng.uniform(-1.0, 1.0) / 20.0)


def make_sfx(out_dir: str, names=None, variants: int = VARIANTS) -> list[str]:
    """
    Tulis seluruh voice (default: semua) ke `out_dir`.
    File lama dengan pola nama yang sama dibersihkan dulu, jadi tidak ada
    varian yatim saat daftar voice berubah.
    """
    os.makedirs(out_dir, exist_ok=True)
    selected = list(VOICES) if names is None else list(names)

    stale = re.compile(r"^(?:" + "|".join(map(re.escape, selected)) + r")(?:_\d+)?\.wav$")
    for f in os.listdir(out_dir):
        if stale.match(f):
            os.remove(os.path.join(out_dir, f))

    written: list[str] = []
    for name in selected:
        voice = VOICES[name]
        for v in range(1, variants + 1):
            samples = normalize(gain(voice(_seed(name, v)), _human_gain(name, v)))
            filename = f"{name}.wav" if v == 1 else f"{name}_{v}.wav"
            path = os.path.join(out_dir, filename)
            write_wav(path, samples)
            written.append(path)
    return written


def main(argv: list[str]) -> int:
    out_dir = argv[1] if len(argv) > 1 else os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets", "SFX")
    files = make_sfx(out_dir)
    total = sum(os.path.getsize(f) for f in files)
    print(f"SFX: {len(VOICES)} suara x {VARIANTS} varian = {len(files)} file")
    print(f"Folder: {out_dir}  ({total / 1024:.1f} KB)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main(sys.argv))
