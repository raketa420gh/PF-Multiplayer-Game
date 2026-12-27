"""The ring of a pitchfork's three tines, a layer for the pitchfork_* recipes: py -I tine_ring.py -> D:/DaD_Sounds/_sources/pitchfork_tines.

Each tine is a clamped-free steel rod (37 cm, tapered from 16 mm): its bending modes stand at 1 : 6.27 : 17.5 : 34.4 : 56.8 : 84.9 to the first.
hit_*: one knock that all three answer; rattle_*: the loose head ticking two to four times."""
import os
import numpy as np, soundfile as sf

SR, OUT = 44100, 'D:/DaD_Sounds/_sources/pitchfork_tines'
RATIOS = np.array([6.27, 17.55, 34.39, 56.84, 84.91])
FIRST = 0.5596 / 0.37 ** 2 * 5050 * 0.0125 / 4 * 1.25  # taper stiffens the first mode


def knock(rng, seconds=0.9, hard=1.0):
    t = np.arange(int(SR * seconds)) / SR
    out = np.zeros_like(t)
    for tine in range(3):
        base, level, late = FIRST * rng.uniform(0.94, 1.07), 10 ** (rng.uniform(-6, 0) / 20), rng.uniform(0, 0.002)
        for n, ratio in enumerate(RATIOS):
            f = base * ratio * rng.uniform(0.99, 1.01)
            if f > 16000:
                continue
            decay = 0.16 / (1 + n * 0.75) * rng.uniform(0.8, 1.25)
            gain = level * [0.8, 1.0, 0.75, 0.45, 0.25][n] * hard ** n * rng.uniform(0.6, 1.2)
            # Two planes of bending a hair apart: the ring beats.
            for split in (1.0, 1 + rng.uniform(0.004, 0.012)):
                out += gain * np.sin(2 * np.pi * f * split * np.maximum(t - late, 0) + rng.uniform(0, 6.28) * 0.2) * np.exp(-np.maximum(t - late, 0) / decay) * (t > late)
    return out * np.minimum(t / 0.0004, 1)


os.makedirs(OUT, exist_ok=True)
for i in range(12):
    rng = np.random.default_rng(500 + i)
    x = knock(rng)
    sf.write(f'{OUT}/hit_{i + 1:02d}.wav', x / np.abs(x).max() * 0.8, SR)
    y, at = np.zeros(int(SR * 1.0)), 0.0
    for k in range(rng.integers(2, 5)):
        z = knock(rng, 0.4, 0.8) * 0.65 ** k
        a = int(at * SR)
        y[a:a + len(z)] += z[:len(y) - a]
        at += rng.uniform(0.035, 0.085)
    sf.write(f'{OUT}/rattle_{i + 1:02d}.wav', y / np.abs(y).max() * 0.8, SR)
