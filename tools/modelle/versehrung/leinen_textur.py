"""Leinenbindung 128x128 (kachelbar), graubraun, ohne Weiß. python -I leinen_textur.py <ziel.png>"""
import sys
import numpy as np
from PIL import Image
rng = np.random.default_rng(1480)
n, faden = 128, 4
y, x = np.mgrid[0:n, 0:n]
kette = (x // faden) % 2; schuss = (y // faden) % 2
oben = (kette ^ schuss).astype(float)  # Leinwandbindung: Kette und Schuss wechseln
# Fadenwölbung quer zum Faden, leichte Unregelmäßigkeit je Faden (kachelbar über ganze Fäden)
wx = np.sin(np.pi * ((x % faden) + 0.5) / faden); wy = np.sin(np.pi * ((y % faden) + 0.5) / faden)
dicke_k = rng.normal(0, 0.06, n // faden)[x // faden]; dicke_s = rng.normal(0, 0.06, n // faden)[y // faden]
hell = np.where(oben > 0, 0.80 + 0.18 * wy + dicke_k, 0.80 + 0.18 * wx + dicke_s)
hell += rng.normal(0, 0.025, (n, n))
basis = np.array([0.66, 0.61, 0.52])
bild = np.clip(basis[None, None, :] * hell[..., None] * 255, 0, 255).astype(np.uint8)
Image.fromarray(bild, 'RGB').save(sys.argv[1])
print(bild.mean((0, 1)))
