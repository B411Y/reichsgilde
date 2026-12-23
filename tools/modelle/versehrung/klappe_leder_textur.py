"""Leder der Augenklappe, 256x128: links die Schale (Scheibe mit Naht am Rand), rechts der Riemen (u längs, v quer). python -I klappe_leder_textur.py <ziel.png>"""
import sys
import numpy as np
from PIL import Image
rng = np.random.default_rng(1480)
n = 128; y, x = np.mgrid[0:n, 0:n]


def rauschen(k):
    r = np.zeros((n, n))
    for _ in range(24):
        a, b = rng.integers(-k, k + 1, 2); r += rng.normal() * np.sin(2 * np.pi * (a * x + b * y) / n + rng.uniform(0, 6.3))
    return r / 24 ** .5


narben = 1 + .05 * rauschen(5) + .06 * np.where(rauschen(22) > .75, -1, .25) + rng.normal(0, .015, (n, n))
r = np.hypot(x - 63.5, y - 63.5) / 63.5; w = np.arctan2(y - 63.5, x - 63.5)
schale = narben * (1.06 - .20 * r ** 2)
schale = np.where(np.abs(r - .80) < .055, schale * .72, schale)                       # Nahtrille
stich = (np.abs(r - .80) < .030) & ((w / (2 * np.pi) * 34) % 1 < .62); schale = np.where(stich, 1.75, schale)
schale = np.where(r > .93, schale * 1.18, schale)                                     # helle, abgegriffene Kante
v = (y + .5) / n; riemen = narben * (1.0 - .18 * np.abs(2 * v - 1)); riemen = np.where((v < .10) | (v > .90), riemen * 1.20, riemen)
bild = np.concatenate([schale, riemen], 1)[..., None] * np.array([.235, .150, .092])
Image.fromarray((np.clip(bild ** (1 / 1.0), 0, 1) * 255).astype(np.uint8), 'RGB').save(sys.argv[1]); print(bild.mean((0, 1)))
