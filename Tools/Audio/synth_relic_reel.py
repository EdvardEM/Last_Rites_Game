"""Synthesize the relic chest reel sounds.
Usage: python Tools/Audio/synth_relic_reel.py Assets/_Project/Audio  (needs numpy)
Writes Relic_tick.wav (short metallic reel click) and Relic_reveal.wav (gothic bell arpeggio + shimmer).
"""
import sys
import os
import wave
import numpy as np

SR = 44100


def write(path, sig):
    sig = np.tanh(sig * 1.1)
    sig *= (10 ** (-3 / 20)) / np.max(np.abs(sig))
    pcm = (sig * 32767).astype(np.int16)
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    print("wrote", path, f"{len(sig) / SR:.2f}s")


def bell(t, freq, amp, tau, partials=((1.0, 1.0), (2.0, 0.35), (2.76, 0.25), (5.4, 0.08))):
    out = np.zeros_like(t)
    for ratio, a in partials:
        out += a * np.sin(2 * np.pi * freq * ratio * t) * np.exp(-t / (tau / ratio ** 0.6))
    return amp * out


def tick():
    dur = 0.05
    t = np.arange(int(SR * dur)) / SR
    rng = np.random.default_rng(3)
    noise = rng.standard_normal(t.size)
    noise = noise - np.concatenate(([0.0], noise[:-1]))
    click = 0.5 * noise * np.exp(-t / 0.002)
    ring = bell(t, 2400.0, 0.8, 0.012, ((1.0, 1.0), (1.51, 0.5), (2.43, 0.3)))
    body = 0.4 * np.sin(2 * np.pi * 600 * t) * np.exp(-t / 0.006)
    sig = click + ring + body
    sig *= np.clip((dur - t) / 0.01, 0, 1)
    return sig


def reveal():
    dur = 1.6
    t = np.arange(int(SR * dur)) / SR
    sig = np.zeros_like(t)
    # A minor add9 arpeggio, rising: A4 E5 A5 B5 C6 E6.
    notes = [440.0, 659.26, 880.0, 987.77, 1046.5, 1318.5]
    for i, f in enumerate(notes):
        start = int(SR * i * 0.055)
        tt = t[: t.size - start]
        sig[start:] += bell(tt, f, 0.55 if i < 5 else 0.75, 0.55)
    # Low toll under it.
    sig += bell(t, 110.0, 0.5, 0.9, ((1.0, 1.0), (2.0, 0.5), (3.0, 0.2)))
    # Shimmer: twinkling high partials in the tail.
    rng = np.random.default_rng(11)
    for _ in range(18):
        start = int(SR * rng.uniform(0.25, 1.1))
        f = rng.uniform(3500, 6500)
        tt = t[: t.size - start]
        sig[start:] += 0.06 * np.sin(2 * np.pi * f * tt) * np.exp(-tt / 0.08)
    sig *= np.clip(t / 0.002, 0, 1) * np.clip((dur - t) / 0.3, 0, 1)
    return sig


if __name__ == "__main__":
    out = sys.argv[1]
    write(os.path.join(out, "Relic_tick.wav"), tick())
    write(os.path.join(out, "Relic_reveal.wav"), reveal())
