"""Baut das helle Bruchsteinband k2 (Poly Haven rock_wall, CC0) in der Art von tools/modelle/neubau/trimsheet.py.
Aufruf: python -I bau_k2.py <repo> <quelle_rock_wall> <ausgabe> [zeile_ab] [ziel_r,g,b]
Schreibt: band-Streifen (alt/neu) und die drei Blaetter trim_k2_{albedo,normal,orm}.png (Band eingesetzt, Rest unveraendert).
"""
import os
import sys

import numpy as np
from PIL import Image

N = 2048
BAND = (0.85, 0.95)                      # BAENDER_AUSSEN["bruchstein"]
repo, quelle, aus = sys.argv[1:4]
ab = int(sys.argv[4]) if len(sys.argv) > 4 else 380
ziel = tuple(float(x) for x in sys.argv[5].split(",")) if len(sys.argv) > 5 else (0.62, 0.58, 0.52)
EIGEN = 0.45
os.makedirs(aus, exist_ok=True)


def s2l(c): return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
def l2s(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)


def lade(n):
    f = np.asarray(Image.open(os.path.join(quelle, f"rock_wall_{n}_2k.jpg")).convert("RGB"), dtype=np.float32) / 255
    return f.reshape(1024, 2, 1024, 2, 3).mean(axis=(1, 3))          # wie skaliere(): Flaechenmittel auf 1024


farbe, normale, arm = lade("diff"), lade("nor_gl"), lade("arm")


def streifen(f, hoehe, ab):
    zeilen = (ab + np.arange(hoehe)) % 1024
    spalten = np.arange(N) % 1024
    return f[zeilen][:, spalten].copy()


def faerbe(farbe, ziel_srgb, kontrast=1.0, eigenfarbe=EIGEN):
    lin = s2l(farbe)
    mittel = lin.reshape(-1, 3).mean(axis=0)
    hell = lin @ np.array([0.2126, 0.7152, 0.0722], dtype=np.float32)
    rel = (hell / max(float(hell.mean()), 1e-4)) ** kontrast
    z = s2l(np.array(ziel_srgb, dtype=np.float32))
    grau = z[None, None, :] * rel[..., None]
    bunt = z[None, None, :] * (lin / np.maximum(mittel, 1e-4)[None, None, :]) ** kontrast
    return l2s(grau * (1 - eigenfarbe) + bunt * eigenfarbe)


a, e = int(round(BAND[0] * N)), int(round(BAND[1] * N))
h = e - a
neu_f = faerbe(streifen(farbe, h, ab), ziel)
neu_n = streifen(normale, h, ab)
neu_a = streifen(arm, h, ab)

pfad = os.path.join(repo, "game", "assets", "texturen", "neubau")
for art, band in (("albedo", neu_f), ("normal", neu_n), ("orm", None)):
    bild = np.asarray(Image.open(os.path.join(pfad, f"trim_{art}.png")).convert("RGBA" if art == "albedo" else "RGB"), dtype=np.float32) / 255
    if art == "albedo":
        bild[a:e, :, :3] = band; bild[a:e, :, 3] = 1.0
    elif art == "normal":
        bild[a:e] = band
    else:
        bild[a:e, :, 0] = neu_a[..., 0]; bild[a:e, :, 1] = neu_a[..., 1]; bild[a:e, :, 2] = 0.0
    out = Image.fromarray((np.clip(bild, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA" if art == "albedo" else "RGB")
    out.save(os.path.join(aus, f"trim_k2_{art}.png"), optimize=True)

L = (neu_f @ np.array([0.2126, 0.7152, 0.0722]))
print("neu mittlere Helligkeit (sRGB-Luma)", round(float(L.mean()), 3), "mittlere Farbe", neu_f.reshape(-1, 3).mean(0).round(3))
nahtfehler = float(np.abs(neu_f[:, 0] - neu_f[:, -1]).mean())
print("Nahtfehler Spalte 0 vs 2047 (zum Vergleich: Nachbarspalten)", round(nahtfehler, 4), round(float(np.abs(neu_f[:, 100] - neu_f[:, 101]).mean()), 4))
Image.fromarray((neu_f * 255 + 0.5).astype(np.uint8)).save(os.path.join(aus, "band_neu.png"))
