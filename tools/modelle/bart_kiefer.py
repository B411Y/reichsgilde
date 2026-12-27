#!/usr/bin/env python3
"""Schließt den Kurzbart 9 an der Kieferkante: Zwischen der Unterkante der Koteletten und dem Hauptteil stand dort kein Haar (Nutzer, 27.12.2026: keine Lücke).

Schreibt baerte/vorschau/kurzbart9_kiefer.gz (zusätzliche Strähnen der Ruheform: Anzahl, Punkte je Strähne, XYZ in Metern) und baerte/vorschau/kurzbart9.png
(Hautschicht z_m1/decal_textur_kurz9.png, an derselben Stelle ergänzt). Aufruf: python3 bart_kiefer.py     (numpy, scipy, Pillow)
"""
import gzip, os, struct
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage
from scipy.spatial import cKDTree

F = os.path.abspath(os.path.join(os.path.dirname(__file__), "../../game/assets/modelle/figuren"))
OBEN = ((.028, .040, .052, .062, .070), (-.034, -.036, -.040, -.046, -.054))          # Tiefe z, Höhe y: hier steht schon Haar
UNTEN = ((.028, .036, .045, .055, .063, .070), (-.043, -.050, -.057, -.065, -.071, -.075))      # Kieferkante
ANZAHL = 1100
zufall = np.random.default_rng(31)
lesen = lambda pfad: gzip.decompress(open(os.path.join(F, pfad), "rb").read())

b = lesen("frisuren/zwerg_m/z_m1.bin.gz"); nv, nt = struct.unpack("<ii", b[:8])
v = np.frombuffer(b, "<f4", nv * 3, 20).reshape(-1, 3).astype(float); t = np.frombuffer(b, "<i4", nt * 3, 20 + nv * 12).reshape(-1, 3)
uv = np.frombuffer(b, "<f4", nv * 2, 20 + nv * 12 + nt * 12).reshape(-1, 2)
w = zufall.dirichlet((1, 1, 1), 250)
haut = np.einsum("tkc,sk->tsc", v[t], w).reshape(-1, 3); ort = np.einsum("tkc,sk->tsc", uv[t], w).reshape(-1, 2)
norm = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); flaeche = np.linalg.norm(norm, axis=1); norm /= flaeche[:, None] + 1e-12
norm = np.repeat(norm, 250, 0); flaeche = np.repeat(flaeche, 250)
norm[norm[:, 0] * haut[:, 0] < 0] *= -1                                                 # am Kiefer zeigt außen von der Kopfmitte weg
baum = cKDTree(haut)


def weich(a, b, x):
    u = np.clip((x - a) / (b - a), 0, 1); return u * u * (3 - 2 * u)


alle = []
for teil in ("haupt", "kotelette"):
    r = lesen(f"baerte/z_m1/kurzbart9_{teil}.tfx.gz"); n, s = struct.unpack_from("<ii", r, 4)
    alle.append(np.frombuffer(r, "<f4", n * s * 4, 160).reshape(n, s, 4)[..., :3].astype(float))
alt = np.concatenate(alle); alt = alt[(np.abs(alt[:, 0, 0]) > .03) & (alt[:, 0, 1] > -.050) & (alt[:, 0, 2] < .078)]            # weiter unten laufen die Haare unter dem Kinn nach hinten

# Wurzeln: gleichmäßig auf der Haut zwischen Koteletten und Kieferkante, zur Kante hin dünner
oben, unten = np.interp(haut[:, 2], *OBEN), np.interp(haut[:, 2], *UNTEN)
g = flaeche * (np.abs(haut[:, 0]) > .025) * (haut[:, 2] > .029) * (haut[:, 2] < .070) * (haut[:, 1] < oben) * weich(-.001, .006, haut[:, 1] - unten)
nr = zufall.choice(len(haut), ANZAHL, replace=False, p=g / g.sum()); wurzel = haut[nr]
neu = np.zeros((ANZAHL, 16, 3))
for i, q in enumerate(wurzel):
    seite = alt[alt[:, 0, 0] * q[0] > 0]
    ab, nah = cKDTree(seite[:, 0]).query(q, k=6)
    a = 1 / (ab + .002) * zufall.uniform(.3, 1, 6); a /= a.sum()
    form = np.einsum("k,ksc->sc", a, seite[nah] - seite[nah][:, :1])
    frei = np.clip((q[1] - np.interp(q[2], *UNTEN)) / .012, 0, 1)                      # an der Kante kurz, zum Bart hin voll
    lang = np.linalg.norm(np.diff(form, axis=0), axis=1).sum()
    form *= min(1, (.007 + .010 * frei) * zufall.uniform(.7, 1.25) / max(lang, 1e-4)) if q[2] < .058 else min(1, .024 * zufall.uniform(.7, 1.1) / max(lang, 1e-4))
    zug = form[-1] / (np.linalg.norm(form[-1]) + 1e-9)                                 # gerader Verlauf, sonst wirkt die Kante krümelig
    form = .35 * form + .65 * zug * np.linalg.norm(form[-1]) * np.linspace(0, 1, 16)[:, None]
    p = q + form
    h = .0006 + zufall.uniform(.0008, .0026) * weich(0, .5, np.linspace(0, 1, 16))
    for _ in range(3):
        _, k = baum.query(p); hoch = ((p - haut[k]) * norm[k]).sum(1)
        schub = ndimage.gaussian_filter1d(norm[k] * (np.clip(hoch, h, h + .0015) - hoch)[:, None], 2, axis=0, mode="nearest")
        p += schub
    for _ in range(6): p[1:-1] = (p[:-2] + 2 * p[1:-1] + p[2:]) / 4
    p[0] = q; neu[i] = p
with open(os.path.join(F, "baerte/vorschau/kurzbart9_kiefer.gz"), "wb") as aus:
    with gzip.GzipFile(fileobj=aus, mode="wb", mtime=0, filename="") as z: z.write(struct.pack("<ii", ANZAHL, 16) + neu.astype("<f4").tobytes())

bild = np.asarray(Image.open(os.path.join(F, "baerte/z_m1/decal_textur_kurz9.png")).convert("RGB")).astype(float) / 255
N = bild.shape[0]; M = 2 * N
rot, gruen = Image.new("L", (M, M)), Image.new("L", (M, M), 128); dr, dg = ImageDraw.Draw(rot), ImageDraw.Draw(gruen)
for p in neu:
    lauf = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))])
    for k in range(5):
        ziel = np.linspace(0, zufall.uniform(.004, .009), 8)
        q = np.stack([np.interp(ziel, lauf, p[:, c]) for c in range(3)], 1) + (zufall.normal(0, .0009, 3) if k else 0)
        u = ort[baum.query(q)[1]]
        if np.abs(np.diff(u, axis=0)).max() > .02: continue
        linie = [tuple(x) for x in ndimage.gaussian_filter1d(u, 1.5, axis=0, mode="nearest") * M]
        dr.line(linie, fill=255, width=3); dg.line(linie, fill=int(zufall.uniform(70, 255)), width=3)
klein = lambda x: np.asarray(x.resize((N, N), Image.LANCZOS)).astype(float) / 255
r, gr = klein(rot), klein(gruen)
flaeche = ndimage.gaussian_filter(ndimage.grey_closing(r, 9), 3)
r = np.maximum(r, .6 * np.clip(flaeche * 1.6, 0, 1)); mehr = np.clip((r - bild[..., 0]) / .25, 0, 1)
bild = np.stack([np.maximum(bild[..., 0], r), bild[..., 1] * (1 - mehr) + gr * mehr, np.maximum(bild[..., 2], np.clip(flaeche * 1.3, 0, 1))], -1)
Image.fromarray(np.clip(bild * 255 + .5, 0, 255).astype(np.uint8)).save(os.path.join(F, "baerte/vorschau/kurzbart9.png"), optimize=True)
print(ANZAHL, "Strähnen, Wurzeln z", wurzel[:, 2].min().round(3), wurzel[:, 2].max().round(3), "y", wurzel[:, 1].min().round(3), wurzel[:, 1].max().round(3))
