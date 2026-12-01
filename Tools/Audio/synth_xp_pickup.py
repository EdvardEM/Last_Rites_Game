"""Synthesize a short crystalline XP pickup blip (soul shard 'tink').
Usage: python Tools/Audio/synth_xp_pickup.py Assets/_Project/Audio/Xp_pickup.wav  (needs numpy)
"""
import sys
import wave
import numpy as np

SR = 44100
DUR = 0.26
t = np.arange(int(SR * DUR)) / SR

def tone(freq, amp, tau, chirp=0.0, chirp_time=0.012, phase=0.0):
    # Quick upward chirp at the start: pitch starts (1 - chirp) low and settles.
    glide = 1.0 - chirp * np.exp(-t / chirp_time)
    inst = freq * glide
    ph = 2 * np.pi * np.cumsum(inst) / SR + phase
    return amp * np.sin(ph) * np.exp(-t / tau)

f0 = 1760.0  # A6
sig = (
    tone(f0, 1.00, 0.070, chirp=0.18)          # body: bright blip with a tiny upward flick
    + tone(f0 * 1.5, 0.45, 0.045, chirp=0.18)  # fifth above: candy-like "bling"
    + tone(f0 * 2.0, 0.22, 0.030, chirp=0.10)  # octave sparkle
    + tone(f0 * 2.76, 0.16, 0.022)             # inharmonic bell partial: glassy / crystal
    + tone(f0 * 0.5, 0.18, 0.035, chirp=0.3)   # soft low pop under it (Megabonk-ish roundness)
)

# Tiny high click on the onset for articulation.
rng = np.random.default_rng(7)
noise = rng.standard_normal(t.size)
noise = noise - np.concatenate(([0.0], noise[:-1]))  # first difference = high-pass-ish
sig += 0.05 * noise * np.exp(-t / 0.0025)

# Gentle tremolo shimmer in the tail.
sig *= 1.0 + 0.08 * np.sin(2 * np.pi * 28 * t)

# Envelope: 1.5 ms attack, smooth fade at the end.
attack = np.clip(t / 0.0015, 0, 1)
fade = np.clip((DUR - t) / 0.04, 0, 1)
sig *= attack * fade

# Soft saturation + normalize to -3 dBFS.
sig = np.tanh(sig * 1.2)
sig *= (10 ** (-3 / 20)) / np.max(np.abs(sig))

pcm = (sig * 32767).astype(np.int16)
with wave.open(sys.argv[1], "wb") as w:
    w.setnchannels(1)
    w.setsampwidth(2)
    w.setframerate(SR)
    w.writeframes(pcm.tobytes())
print("wrote", sys.argv[1], f"{DUR:.2f}s peak {np.max(np.abs(pcm))}")
