#!/usr/bin/env python3
"""Malt die Hautschicht der Halblingsbärte aus ihren Strähnen (Nutzerregel 05.12.2026: jeder Bart mit Hautschicht).

Die Ansätze des Zwergenkopfs reichen nicht bis an den hinteren Rand der Koteletten und beim Kurzbart zu weit auf die Wangen. Rot = Deckung, Grün = Hell-Dunkel je Strähne, Blau = Bartfläche,
wie bei baerte/z_m1/decal_textur.png. Aufruf: python3 bart_ansatz.py     (numpy, scipy, Pillow)
"""
import gzip, os, struct
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage
from scipy.spatial import cKDTree

F = os.path.abspath(os.path.join(os.path.dirname(__file__), "../../game/assets/modelle/figuren"))
N, FEIN = 1024, 2


def roh(pfad): return gzip.decompress(open(os.path.join(F, pfad + ".gz"), "rb").read())


zufall = np.random.default_rng(27)
b = roh("frisuren/halbling_m/h_m1.bin"); nv, nt = struct.unpack("<ii", b[:8])
v = np.frombuffer(b, "<f4", nv * 3, 20).reshape(-1, 3); t = np.frombuffer(b, "<i4", nt * 3, 20 + nv * 12).reshape(-1, 3)
uv = np.frombuffer(b, "<f4", nv * 2, 20 + nv * 12 + nt * 12).reshape(-1, 2)
w = zufall.dirichlet((1, 1, 1), 60)
haut = (v[t].transpose(0, 2, 1) @ w.T).transpose(0, 2, 1).reshape(-1, 3); ort = (uv[t].transpose(0, 2, 1) @ w.T).transpose(0, 2, 1).reshape(-1, 2)
baum = cKDTree(haut)

for bart in ("halbling_koteletten", "halbling_kurzbart"):
    b, i, straehnen = roh("baerte/vorschau/" + bart), 0, []
    while i < len(b):
        n, s = struct.unpack_from("<ii", b, i); straehnen += list(np.frombuffer(b, "<f4", n * s * 3, i + 8).reshape(n, s, 3)); i += 8 + n * s * 12

    M = N * FEIN
    rot, gruen = Image.new("L", (M, M)), Image.new("L", (M, M), 128); dr, dg = ImageDraw.Draw(rot), ImageDraw.Draw(gruen)
    for p in straehnen:
        lauf = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))])
        for k in range(6):
            ziel = np.linspace(0, zufall.uniform(.004, .009), 8)
            q = np.stack([np.interp(ziel, lauf, p[:, a]) for a in range(3)], 1) + (zufall.normal(0, .0011, 3) if k else 0)
            u = ort[baum.query(q)[1]]
            if np.abs(np.diff(u, axis=0)).max() > .02: continue        # über eine Naht hinweg
            u = ndimage.gaussian_filter1d(u, 1.5, axis=0, mode="nearest") * M
            linie = [tuple(x) for x in u]
            dr.line(linie, fill=255, width=3); dg.line(linie, fill=int(zufall.uniform(70, 255)), width=3)
    klein = lambda bild: np.asarray(bild.resize((N, N), Image.LANCZOS)).astype(float) / 255
    r, g = klein(rot), klein(gruen)
    flaeche = ndimage.gaussian_filter(ndimage.grey_closing(r, 9), 3)
    r = np.maximum(r, .55 * np.clip(flaeche * 1.6, 0, 1))              # Grund zwischen den Strähnen
    bild = np.clip(np.stack([r, g, np.clip(flaeche * 1.3, 0, 1)], -1) * 255 + .5, 0, 255).astype(np.uint8)
    Image.fromarray(bild).save(os.path.join(F, "baerte/vorschau/" + bart + ".png"), optimize=True)
