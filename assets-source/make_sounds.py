"""Make the game's own background and machine sounds from mathematics. No recordings are used.

Usage: python make_sounds.py <output folder>
Needs numpy. Every "_loop" file ends exactly where it begins, so it can repeat without a click.
"""
import sys
import wave
from pathlib import Path

import numpy as np

RATE = 44100
rng = np.random.default_rng(1983)


def times(seconds):
    return np.arange(int(seconds * RATE)) / RATE


def noise(seconds, shape):
    """Noise with the given loudness for each frequency. It repeats without a seam."""
    n = int(seconds * RATE)
    f = np.fft.rfftfreq(n, 1 / RATE)
    a = np.fft.irfft(shape(np.maximum(f, 1)) * np.exp(2j * np.pi * rng.random(f.size)), n)
    return a / a.std()


def band(low, high, slope=0.0):
    """Lets through sounds between two pitches, with soft edges. A slope of 1 falls like water and wind do."""
    return lambda f: (f / low) ** -slope / (1 + (low / f) ** 4) / (1 + (f / high) ** 4)


def swell(seconds, slowest, fastest):
    """A slow random movement between 0 and 1 that repeats without a seam."""
    a = noise(seconds, lambda f: (f >= slowest) * (f <= fastest) * 1.0) if fastest > 1 else slow(seconds, slowest, fastest)
    return np.clip(0.5 + a / 5, 0, 1)


def slow(seconds, slowest, fastest):
    t = times(seconds)
    steps = np.arange(max(1, round(slowest * seconds)), max(2, round(fastest * seconds)) + 1)
    a = sum(rng.random() * np.sin(2 * np.pi * (k * t / seconds + rng.random())) for k in steps)
    return a / a.std()


def add(into, sound, at, gain=1.0):
    """Adds a short sound at a time in seconds. Past the end it continues from the beginning."""
    i = (int(at * RATE) + np.arange(sound.size)) % into.size
    np.add.at(into, i, sound * gain)


def fade(a, start=0.01, end=0.05):
    s, e = int(start * RATE), int(end * RATE)
    a = a.copy()
    a[:s] *= np.linspace(0, 1, s)
    a[-e:] *= np.linspace(1, 0, e)
    return a


def lagoon():
    s = 24
    out = noise(s, band(120, 900, 0.7)) * (0.25 + swell(s, 0.1, 0.5)) * 0.5
    out += noise(s, band(900, 4500, 0.8)) * swell(s, 0.15, 0.7) ** 3 * 0.5
    # Small waves turning over at the stones.
    for at in np.arange(0, s, 0.42) + rng.random(int(np.ceil(s / 0.42))) * 0.4:
        for _ in range(rng.integers(1, 4)):
            t = times(rng.uniform(0.04, 0.11))
            pitch = rng.uniform(280, 750)
            drop = np.sin(2 * np.pi * (pitch * t + pitch * rng.uniform(2, 5) * t ** 2)) * np.exp(-t * 38)
            add(out, fade(drop, 0.003, 0.01), at + rng.random() * 0.15, rng.uniform(0.05, 0.28))
    return out


def wind():
    s = 30
    gust = swell(s, 0.05, 0.3)
    return noise(s, band(60, 350, 0.8)) * (0.2 + gust) * 0.6 + noise(s, band(300, 1100, 0.8)) * gust ** 2 * 0.4 \
        + noise(s, band(2200, 7000, 0.4)) * gust ** 3 * swell(s, 2, 9) * 0.5  # stiff palm leaves


def whistle(notes, breath=0.02):
    """A bird call. Each note: length, first pitch, last pitch, bend, gap after it."""
    parts = []
    for length, first, last, bend, gap in notes:
        t = times(length)
        x = t / length
        pitch = first + (last - first) * x + bend * np.sin(np.pi * x)
        phase = 2 * np.pi * np.cumsum(pitch) / RATE
        tone = np.sin(phase) + 0.18 * np.sin(2 * phase) + 0.05 * np.sin(3 * phase)
        parts += [tone * np.sin(np.pi * x) ** 0.6 + rng.normal(0, breath, t.size) * np.sin(np.pi * x), np.zeros(int(gap * RATE))]
    return np.concatenate(parts)


def crow(length=0.32, pitch=520):
    t = times(length)
    x = t / length
    phase = 2 * np.pi * np.cumsum(pitch * (1 + 0.18 * np.sin(np.pi * x) - 0.12 * x) + rng.normal(0, 60, t.size)) / RATE
    rough = sum(np.sin(k * phase) / k ** 0.6 for k in range(1, 14)) * (0.65 + 0.35 * np.sin(2 * np.pi * 75 * t))
    f = np.fft.rfftfreq(t.size, 1 / RATE)
    throat = np.exp(-((f - 1500) / 600) ** 2) + 0.4 * np.exp(-((f - 2900) / 700) ** 2) + 0.08
    return np.fft.irfft(np.fft.rfft(rough) * throat, t.size) * np.minimum(1, x * 14) * (1 - x) ** 0.5


def night():
    """Crickets and a few frogs."""
    s = 24
    t = times(s)
    out = noise(s, band(3500, 7000)) * 0.02
    for pitch, rate, pulses, gain in [(4300, 2.0, 3, 0.20), (4750, 1.625, 4, 0.13), (3900, 2.5, 2, 0.10), (5400, 0, 0, 0.05)]:
        pitch = round(pitch * s) / s
        tone = np.sin(2 * np.pi * pitch * t)
        beat = 0.5 - 0.5 * np.cos(2 * np.pi * 32 * t)
        window = ((t * rate) % 1 < pulses / 32 * rate) if rate else 1.0
        out += tone * beat ** 2 * window * gain * (0.6 + 0.4 * slow(s, 0.05, 0.2) / 3)
    for at in rng.uniform(0, s, 16):
        u = times(0.16)
        frog = np.sin(2 * np.pi * (rng.uniform(420, 640) * u)) * (0.5 + 0.5 * np.sign(np.sin(2 * np.pi * 48 * u))) * np.sin(np.pi * u / 0.16)
        for k in range(rng.integers(1, 4)):
            add(out, frog, at + k * 0.24, 0.10)
    return out


def engine(strokes, s, rattle, low):
    """A diesel engine: one knock for each stroke of a cylinder, coloured by the body around it."""
    out = np.zeros(int(s * RATE))
    count = round(strokes * s)
    u = times(0.09)
    for k in range(count):
        # The four cylinders are never quite alike.
        push = (1.0, 0.82, 0.93, 0.76)[k % 4] * rng.uniform(0.9, 1.1)
        knock = np.sin(2 * np.pi * low * u) * np.exp(-u * 34) + 0.35 * np.sin(2 * np.pi * low * 2.7 * u) * np.exp(-u * 60)
        knock = knock + rng.normal(0, 1, u.size) * np.exp(-u * 160) * rattle
        add(out, fade(knock, 0.001, 0.01), k / count * s, push)
    return out + noise(s, band(90, 700, 1)) * 0.12


def static():
    s = 12
    out = noise(s, band(400, 2800, 0.3)) * (0.35 + 0.25 * swell(s, 0.2, 2))
    for at in rng.uniform(0, s, 60):
        u = times(0.012)
        add(out, rng.normal(0, 1, u.size) * np.exp(-u * 400), at, rng.uniform(0.3, 1.2))
    t = times(s)
    return out + 0.05 * np.sin(2 * np.pi * 1000 * t) * swell(s, 0.1, 0.4) ** 3


def pencil():
    parts = []
    for _ in range(9):
        n = noise(rng.uniform(0.07, 0.19), band(1800, 6500, 0.5))
        x = np.linspace(0, 1, n.size)
        parts += [n * np.sin(np.pi * x) ** 0.8 * (0.7 + 0.3 * np.sin(2 * np.pi * 90 * x)), np.zeros(int(rng.uniform(0.02, 0.09) * RATE))]
    return np.concatenate(parts)


def sea():
    """Waves that break on rocks, one after the other."""
    s = 30
    out = noise(s, band(60, 700, 0.9)) * 0.35
    hiss, rumble = noise(s, band(500, 6500, 0.7)), noise(s, band(70, 420, 0.6))
    t = times(s)
    for k in range(5):
        since = (t - k * 6 - rng.uniform(0, 1.6)) % s
        out += rumble * np.exp(-((since - 1.6) / 0.9) ** 2) * 0.9
        out += hiss * np.where(since < 2, np.exp(-((since - 2) / 0.6) ** 2), np.exp(-(since - 2) / 1.7)) * 0.7
    return out


def fire():
    s = 16
    out = noise(s, band(50, 260, 0.8)) * (0.3 + swell(s, 0.3, 2)) * 0.6 + noise(s, band(700, 5000, 0.8)) * 0.10
    for at in rng.random(330) * s:
        t = times(rng.uniform(0.003, 0.03))
        add(out, rng.standard_normal(t.size) * np.exp(-t * rng.uniform(150, 700)), at, rng.random() ** 3 * 4)
    return out


def crowd():
    """Many men shouting far away. It is made from tones and holds no words of any language."""
    s = 20
    n = int(s * RATE)
    out = np.zeros(n)
    for _ in range(46):
        at = rng.random() * s
        for _ in range(rng.integers(2, 6)):
            t = times(rng.uniform(0.14, 0.5))
            pitch = rng.uniform(130, 250) * (1 + 0.25 * np.sin(np.pi * t / t[-1]))
            beat = 2 * np.pi * np.cumsum(pitch) / RATE
            first, second = rng.uniform(450, 800), rng.uniform(1000, 1700)
            call = sum(np.sin(k * beat) / k * (np.exp(-((k * 180 - first) / 200) ** 2) + 0.5 * np.exp(-((k * 180 - second) / 260) ** 2)) * 3 for k in range(1, 12))
            add(out, fade(call, 0.03, 0.09), at, rng.uniform(0.2, 1))
            at += t[-1] + rng.uniform(0.02, 0.25)
    # Distance takes the high sounds away, and walls send the rest back many times.
    f = np.fft.rfftfreq(n, 1 / RATE)
    room = np.zeros(n)
    tail = times(1.6)
    room[:tail.size] = rng.standard_normal(tail.size) * np.exp(-tail * 3.2) * 0.05
    room[0] = 1
    out = np.fft.irfft(np.fft.rfft(out) * np.fft.rfft(room) / (1 + (f / 900) ** 2) * (f > 90), n)
    return out / out.std() + noise(s, band(120, 700, 0.8)) * 0.25


def knock():
    out = np.zeros(int(0.95 * RATE))
    for at, gain in ((0.02, 0.8), (0.26, 0.7), (0.50, 1.0)):
        t = times(0.16)
        add(out, sum(np.sin(2 * np.pi * p * t) * np.exp(-t * d) * g for p, d, g in ((165, 38, 1), (330, 60, 0.6), (610, 95, 0.35))) + rng.standard_normal(t.size) * np.exp(-t * 420) * 0.5, at, gain)
    return out


def tick(pitch):
    u = times(0.05)
    return np.sin(2 * np.pi * pitch * u) * np.exp(-u * 120)


def save(folder, name, a, peak):
    a = a - a.mean()
    a = np.tanh(a / np.abs(a).max() * 1.2) / np.tanh(1.2) * peak
    if not name.endswith("_loop"):
        a = fade(a, 0.002, min(0.05, a.size / RATE / 3))
    with wave.open(str(folder / f"{name}.wav"), "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(RATE)
        f.writeframes((a * 32767).astype("<i2").tobytes())


if __name__ == "__main__":
    out = Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)
    save(out, "lagoon_loop", lagoon(), 0.7)
    save(out, "wind_loop", wind(), 0.7)
    save(out, "night_loop", night(), 0.6)
    save(out, "bus_idle_loop", engine(26, 4, 0.5, 62), 0.7)
    save(out, "bus_drive_loop", engine(62, 4, 0.7, 88), 0.7)
    save(out, "generator_loop", engine(18, 4, 0.8, 95), 0.6)
    save(out, "radio_loop", static(), 0.5)
    save(out, "pencil", pencil(), 0.5)
    save(out, "ui_move", tick(900), 0.3)
    # A rising two-note call, a chattering call and a short falling one.
    save(out, "bird_0", whistle([(0.22, 900, 980, 40, 0.05), (0.42, 1050, 1500, 90, 0.35), (0.22, 940, 1030, 40, 0.05), (0.45, 1100, 1620, 90, 0.1)]), 0.5)
    save(out, "bird_1", whistle([(0.07, 2500 + 250 * (k % 3), 3000 - 180 * (k % 2), 300, 0.045) for k in range(9)]), 0.4)
    save(out, "bird_2", whistle([(0.13, 2900, 2300, 150, 0.06), (0.10, 2500, 2700, 100, 0.05), (0.24, 2600, 1900, 200, 0.1)]), 0.4)
    save(out, "crow_0", np.concatenate([crow(), np.zeros(9000), crow(0.36, 500), np.zeros(9000), crow(0.3, 490)]), 0.5)
    save(out, "crow_1", np.concatenate([crow(0.4, 470), np.zeros(14000), crow(0.42, 455)]), 0.5)
    # Added for Mission 2, at the end, so that the sounds above stay exactly as they were.
    save(out, "sea_loop", sea(), 0.7)
    save(out, "fire_loop", fire(), 0.7)
    save(out, "crowd_loop", crowd(), 0.6)
    save(out, "knock", knock(), 0.7)
