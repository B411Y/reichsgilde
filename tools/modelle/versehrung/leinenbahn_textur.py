"""Leinenbahn (kachelt in u): obere Hälfte = überdeckte Windung mit Kontaktschatten vor der nächsten Kante, untere Hälfte = oberste, freie Windung.
Leinwandbindung mit ungleichen Fäden, Falten schräg zur Bahn, ausgefranste dunklere Webkante, matte Flecken; graubraun, kein Weiß.
python -I leinenbahn_textur.py <ziel.png>
"""
import sys
import numpy as np
from PIL import Image
rng = np.random.default_rng(1480)
B, H, F = 512, 128, 4
y, x = np.mgrid[0:H, 0:B]


def weich(n, m, kx, ky):
    """Kachelbares weiches Rauschen (u kachelt) aus wenigen Wellen."""
    r = np.zeros((n, m)); yy, xx = np.mgrid[0:n, 0:m]
    for _ in range(14):
        a, b = rng.integers(1, kx + 1), rng.uniform(-ky, ky)
        r += rng.normal() * np.sin(2 * np.pi * (a * xx / m + b * yy / n) + rng.uniform(0, 6.3))
    return r / 14 ** .5


def bahn(schatten):
    # Fäden leicht gewellt
    xf, yf = x, (y + np.round(0.9 * weich(H, B, 3, .5)).astype(int)) % H
    oben = ((xf // F) % 2) ^ ((yf // F) % 2)
    wx = np.sin(np.pi * ((xf % F) + .5) / F); wy = np.sin(np.pi * ((yf % F) + .5) / F)
    dk = rng.normal(0, .035, B // F)[xf // F]; ds = rng.normal(0, .035, H // F)[yf // F]
    hell = np.where(oben > 0, .80 + .17 * wy + dk, .80 + .17 * wx + ds) + rng.normal(0, .02, (H, B))
    # Zugfalten: schmale, schräge Rillen, zur Kante stärker
    for _ in range(34):
        u0, v0, l, st, br = rng.uniform(0, B), rng.choice([0, H]) + rng.uniform(-10, 34) * rng.choice([1, -1]), rng.uniform(24, 60), rng.uniform(-.9, .9) + .5, rng.uniform(1.6, 3.4)
        dx = (x - u0 + B / 2) % B - B / 2; dy = y - v0; c, d = np.cos(st), np.sin(st)
        laengs, quer = dx * d + dy * c, dx * c - dy * d
        hell *= 1 - np.exp(-(laengs / l) ** 2 * 2) * (.15 * np.exp(-(quer / br) ** 2) - .07 * np.exp(-((quer - 2 * br) / br) ** 2))
    hell *= 1 + .055 * weich(H, B, 4, 1.2)
    v = (y + .5) / H                      # 0 = Oberkante, 1 = Unterkante (liegt außen auf)
    rand = np.minimum(v, 1 - v) * H + .8 * weich(H, B, 40, .2)
    hell *= np.where(rand < 3.2, .70, np.where(rand < 5, .86, 1))   # Webkante
    if schatten:                          # oberhalb v = .40 liegt die nächste Windung
        hell *= 1 - .42 * np.exp(-np.clip(v - .40, 0, 1) / .055)
    ton = np.stack([np.full((H, B), .70), .635 + .006 * weich(H, B, 3, 1), .545 + .012 * weich(H, B, 3, 1)], -1)
    return ton * hell[..., None]


bild = np.concatenate([bahn(True), bahn(False)])
Image.fromarray((np.clip(bild, 0, .86) * 255).astype(np.uint8), 'RGB').save(sys.argv[1])
print(bild.mean((0, 1)))
