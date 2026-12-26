#!/usr/bin/env python3
"""Rechnet die Tischplatte unter dem Würfelbrett: vier dunkle Eichenbohlen mit gemalter Maserung, dazu die Normale.

Aufruf: python3 tools/oberflaeche/wuerfeltisch.py game/assets/texturen/wuerfel
Braucht numpy und Pillow. Keine Quelle, keine Bild-KI: alles aus eigenem Rauschen. Das Bild (4096 × 2048, Normale halb so groß) kachelt in beide Richtungen und zeigt
14 × 7 Einheiten der Würfelbühne (1,40 × 0,70 m), die Bohlen laufen waagerecht. Zeichnung wie am Würfelbrett: Jahresringe als wellige
Linien, Poren als dunkle Striche daran entlang, weiche Pinselflächen, dunkle Fugen mit abgegriffener heller Kante.
Dazu sparsame Spuren vom Gebrauch (Nutzer, WU-27): der dunkle Rand eines Bechers, einige Kerben, feine Kratzer; nichts Rundes und Dunkles, das wie ein Würfelauge oder ein
Loch aussähe. Sie liegen dort, wo neben Stadtplan und Brett Holz im Licht zu sehen ist (Orte in Bühneneinheiten, x nach rechts, z zum Betrachter, Brettmitte ist 0).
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

# ── Spuren vom Gebrauch ──
tiefe = np.zeros((H, W), dtype=np.float32)


def fenster(x0, z0, x1, z1):
    """Ausschnitt des Bildes zu einem Rechteck des Tisches und die Orte seiner Bildpunkte; die Tischplatte (32 × 16) beginnt bei −16, −8."""
    links, oben = int(((x0 + 16) % 14) * EINHEIT), int(((z0 + 8) % 7) * EINHEIT)
    b, h = int((x1 - x0) * EINHEIT), int((z1 - z0) * EINHEIT)
    xs = x0 + (np.arange(b, dtype=np.float32) + 0.5) / EINHEIT
    zs = z0 + (np.arange(h, dtype=np.float32) + 0.5) / EINHEIT
    zeilen, spalten = (oben + np.arange(h)) % H, (links + np.arange(b)) % W
    return np.ix_(zeilen, spalten), xs[None, :], zs[:, None]


def becherrand(mx, mz, radius):
    """Dunkler Rand, den ein nasser Becher hinterlassen hat: ungleich stark, mit einer Lücke, innen läuft er aus."""
    ort, xs, zs = fenster(mx - radius - 0.2, mz - radius - 0.2, mx + radius + 0.2, mz + radius + 0.2)
    winkel = np.arctan2(zs - mz, xs - mx)
    r = np.hypot(xs - mx, zs - mz) + 0.006 * np.sin(2 * winkel + 0.7) + 0.004 * np.sin(5 * winkel)
    stark = np.clip(0.62 + 0.30 * np.cos(winkel - 2.3) + 0.16 * np.cos(3 * winkel + 1.0) + 0.10 * np.cos(7 * winkel), 0, 1) * stufe(0.10, 0.42, np.abs(np.angle(np.exp(1j * (winkel - 0.35)))))
    saum = np.exp(-(((r - radius) / 0.017) ** 2)) + 0.45 * np.exp(-np.maximum(radius - r, 0) / 0.05) * (r < radius)
    fleck = np.clip(saum, 0, 1) * stark * (0.75 + 0.5 * rauschen(230, 260, 21)[ort])
    bild[ort] = bild[ort] * (1 - 0.62 * np.clip(fleck, 0, 1))[..., None] * np.array([1.0, 0.985, 0.97])
    tiefe[ort] -= 0.0008 * fleck  # das Holz ist dort leicht aufgequollen und stumpf


def strich(x0, z0, x1, z1, bogen, breit, tief, dunkel_, hell_):
    """Kratzer (schmal, hell) oder Kerbe (breit, innen dunkel, mit heller Kante): ein Bogen von Punkt zu Punkt, zu den Enden hin flacher und schmaler."""
    luft = 0.12
    ort, xs, zs = fenster(min(x0, x1) - luft, min(z0, z1) - luft, max(x0, x1) + luft, max(z0, z1) + luft)
    laenge = np.hypot(x1 - x0, z1 - z0)
    ex, ez = (x1 - x0) / laenge, (z1 - z0) / laenge
    t = ((xs - x0) * ex + (zs - z0) * ez) / laenge
    ab = (xs - x0) * -ez + (zs - z0) * ex - bogen * 4 * t * (1 - t)
    druck = np.clip(np.sin(np.pi * np.clip(t, 0, 1)), 0, 1) ** 0.6
    b = breit * (0.35 + 0.65 * druck) + 1e-4
    rille = np.exp(-((ab / b) ** 2)) * druck
    kante = np.exp(-(((ab - 1.5 * b) / (0.7 * b)) ** 2)) * druck
    bild[ort] = bild[ort] * (1 - dunkel_ * rille)[..., None] + (hell_ * (rille if dunkel_ == 0 else kante) * (0.6 + 0.8 * rauschen(260, 300, 22)[ort]))[..., None] * np.array([1.0, 0.78, 0.55])
    tiefe[ort] -= tief * rille


becherrand(-3.12, 0.70, 0.36)
for k in [(-3.02, 1.74, -2.74, 1.88, 0.012), (-2.60, 1.70, -2.45, 1.80, -0.005), (3.02, -1.72, 3.22, -1.60, 0.008), (3.16, -1.82, 3.27, -1.70, -0.004)]:
    strich(*k, breit=0.011, tief=0.012, dunkel_=0.62, hell_=0.10)
for k in [(-3.75, -1.72, -3.05, -1.52, 0.03), (-3.62, -1.95, -3.12, -1.90, -0.02), (-3.70, 1.42, -3.18, 1.62, 0.02), (-2.35, 1.72, -1.72, 1.90, 0.03), (2.45, -2.30, 3.25, -2.12, -0.04),
          (2.62, -1.95, 2.98, -2.08, 0.01), (-1.35, -2.62, -0.62, -2.50, 0.03), (0.95, -2.42, 1.62, -2.60, -0.03), (3.05, 1.12, 3.52, 1.35, 0.02)]:
    strich(*k, breit=0.0042, tief=0.003, dunkel_=0, hell_=0.085)

# ── Höhe und Normale (OpenGL-Format) ──
hoehe = 0.035 * stufe(0.0, 0.09, rand) - 0.0042 * linie - 0.0040 * pore + 0.010 * (rauschen(5, 26, 16) - 0.5) - 0.006 * ast + tiefe
gx = (np.roll(hoehe, -1, 1) - np.roll(hoehe, 1, 1)) * EINHEIT / 2
gy = (np.roll(hoehe, -1, 0) - np.roll(hoehe, 1, 0)) * EINHEIT / 2
n = np.stack([-gx, gy, np.ones_like(gx)], -1)
n /= np.linalg.norm(n, axis=-1, keepdims=True)

ziel = sys.argv[1]
Image.fromarray((np.clip(bild, 0, 1) * 255 + 0.5).astype(np.uint8)).save(f"{ziel}/tisch_farbe.webp", quality=88, method=6)
Image.fromarray(((n * 0.5 + 0.5) * 255 + 0.5).astype(np.uint8)).resize((W // 2, H // 2), Image.LANCZOS).save(f"{ziel}/tisch_normale.webp", quality=90, method=6)
