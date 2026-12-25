#!/usr/bin/env python3
"""Rechnet die Tischplatte unter dem Würfelbrett: vier dunkle Eichenbohlen mit gemalter Maserung, dazu die Normale.

Aufruf: python3 tools/oberflaeche/wuerfeltisch.py game/assets/texturen/wuerfel
Braucht numpy und Pillow. Keine Quelle, keine Bild-KI: alles aus eigenem Rauschen. Das Bild (4096 × 2048, Normale halb so groß) kachelt in beide Richtungen und zeigt
14 × 7 Einheiten der Würfelbühne (1,40 × 0,70 m), die Bohlen laufen waagerecht. Zeichnung wie am Würfelbrett: Jahresringe als wellige
Linien, Poren als dunkle Striche daran entlang, weiche Pinselflächen, dunkle Fugen mit abgegriffener heller Kante.
"""
import sys
import numpy as np
from PIL import Image

W, H = 4096, 2048
EINHEIT = W / 14  # Bildpunkte je Einheit (10 cm)
BOHLEN = [0.27, 0.225, 0.265, 0.24]  # Anteil an der Höhe

x = (np.arange(W, dtype=np.float32) + 0.5) / W
y = (np.arange(H, dtype=np.float32) + 0.5) / H


def rauschen(nx, ny, saat):
    """Weiches Rauschen von 0 bis 1 mit nx × ny Feldern über das ganze Bild, kachelt."""
    g = np.random.default_rng(saat).random((ny, nx), dtype=np.float32)
    px, py = x * nx, y * ny
    xi, yi = np.floor(px).astype(int), np.floor(py).astype(int)
    fx, fy = px - xi, py - yi
    fx, fy = fx * fx * (3 - 2 * fx), (fy * fy * (3 - 2 * fy))[:, None]
    oben = g[yi % ny][:, xi % nx] * (1 - fx) + g[yi % ny][:, (xi + 1) % nx] * fx
    unten = g[(yi + 1) % ny][:, xi % nx] * (1 - fx) + g[(yi + 1) % ny][:, (xi + 1) % nx] * fx
    return oben * (1 - fy) + unten * fy


def stufe(a, b, w):
    t = np.clip((w - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def pinsel(w, stufen):
    """Weiche Farbstufen wie von einem breiten Pinsel."""
    s = w * stufen
    i = np.floor(s)
    return (i + stufe(0.25, 0.75, s - i)) / stufen


# ── Bohlen ──
grenzen = np.concatenate([[0], np.cumsum(BOHLEN)]).astype(np.float32)
nummer = np.clip(np.searchsorted(grenzen, y, side="right") - 1, 0, len(BOHLEN) - 1)
rand = np.minimum(y - grenzen[nummer], grenzen[nummer + 1] - y) * H / EINHEIT  # Einheiten bis zur Fuge
rand = rand[:, None] + 0.012 * (rauschen(40, 64, 1) - 0.5)
quer = ((y - (grenzen[nummer] + grenzen[nummer + 1]) / 2) * H / EINHEIT)[:, None]  # Einheiten von der Mitte der Bohle
je = lambda werte: np.array(werte, dtype=np.float32)[nummer][:, None]

# ── Jahresringe: wellige Linien, in zwei Bohlen um das Herz gebogen; Äste drücken sie auseinander ──
welle = 1.5 * (rauschen(5, 9, 2) - 0.5) + 0.62 * (rauschen(13, 24, 3) - 0.5) + 0.17 * (rauschen(46, 70, 4) - 0.5) + 0.05 * (rauschen(150, 190, 5) - 0.5)
herz = np.sqrt((quer - 0.35 * (rauschen(3, 4, 6) - 0.5)) ** 2 + 0.16) - 0.4
ring = np.where(je([0, 1, 0, 1]) > 0, herz * je([0, 7.5, 0, 6.5]), quer * je([8.5, 0, 7.0, 0])) + welle * je([1.5, 1.9, 1.7, 1.6])
ast = np.zeros((H, W), dtype=np.float32)
for ax, bohle, versatz, breit, hoch in [(0.17, 0, 0.2, 0.62, 0.2), (0.71, 2, -0.3, 0.5, 0.17), (0.46, 3, 0.25, 0.4, 0.14)]:
    dx = (x - ax + 0.5) % 1 - 0.5
    dy = y - (grenzen[bohle] + grenzen[bohle + 1]) / 2 - versatz * BOHLEN[bohle] / 2
    form = np.exp(-((dx * W / EINHEIT / breit) ** 2)[None, :] - ((dy * H / EINHEIT / hoch) ** 2)[:, None])
    ast += form * (nummer == bohle)[:, None]
ring = ring + 4.2 * ast
phase = ring - np.floor(ring)
staerke = 0.35 + 0.65 * rauschen(30, 60, 7)
linie = np.exp(-(np.minimum(phase, 1 - phase) / je([0.05, 0.035, 0.05, 0.035])) ** 2) * staerke
fruehholz = np.exp(-phase / 0.22)  # nach der Linie liegen die Poren dicht, dann laufen sie aus
strich = rauschen(430, 1500, 8) * 0.6 + rauschen(900, 2048, 9) * 0.4
pore = stufe(0.64, 0.71, strich + 0.24 * (fruehholz - 0.5) + 0.07 * (rauschen(20, 30, 10) - 0.5))

# ── Farbe ──
zug = pinsel(0.55 * rauschen(9, 90, 11) + 0.45 * rauschen(22, 210, 12), 6)
fleck = rauschen(7, 6, 13)
ton = 0.24 + 0.52 * zug + 0.20 * (1 - fruehholz) + 0.34 * (fleck - 0.5) + je([0.04, -0.10, 0.08, -0.02])
dunkel, hell = np.array([0.155, 0.098, 0.058]), np.array([0.40, 0.272, 0.165])
bild = dunkel + (hell - dunkel) * np.clip(ton, 0, 1)[..., None]
bild *= (1 - 0.42 * linie - 0.45 * pore * (1 - linie))[..., None]
bild *= (1 - 0.5 * stufe(0.45, 0.95, ast))[..., None]
fein = rauschen(700, 2048, 14)
bild *= (0.95 + 0.10 * fein)[..., None]
bild *= (0.86 + 0.14 * stufe(0.05, 0.42, rand))[..., None]  # zur Fuge hin gemalter Schatten
kante = stufe(0.035, 0.06, rand) * (1 - stufe(0.06, 0.13, rand)) * (0.4 + 0.6 * rauschen(26, 40, 15))
bild += (kante * 0.085)[..., None] * np.array([1.0, 0.78, 0.55])  # abgegriffene Kante
offen = 1 - stufe(0.012, 0.042, rand)
bild = bild * (1 - offen)[..., None] + np.array([0.028, 0.018, 0.012]) * offen[..., None]

# ── Höhe und Normale (OpenGL-Format) ──
hoehe = 0.035 * stufe(0.0, 0.09, rand) - 0.0042 * linie - 0.0040 * pore + 0.010 * (rauschen(5, 26, 16) - 0.5) - 0.006 * ast
gx = (np.roll(hoehe, -1, 1) - np.roll(hoehe, 1, 1)) * EINHEIT / 2
gy = (np.roll(hoehe, -1, 0) - np.roll(hoehe, 1, 0)) * EINHEIT / 2
n = np.stack([-gx, gy, np.ones_like(gx)], -1)
n /= np.linalg.norm(n, axis=-1, keepdims=True)

ziel = sys.argv[1]
Image.fromarray((np.clip(bild, 0, 1) * 255 + 0.5).astype(np.uint8)).save(f"{ziel}/tisch_farbe.webp", quality=88, method=6)
Image.fromarray(((n * 0.5 + 0.5) * 255 + 0.5).astype(np.uint8)).resize((W // 2, H // 2), Image.LANCZOS).save(f"{ziel}/tisch_normale.webp", quality=90, method=6)
