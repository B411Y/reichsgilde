#!/usr/bin/env python3
"""Schließt bei fünf Bärten die gezackte Oberkante auf der Oberlippe: Dort begann das Haar unter dem oberen Rand der gemalten Hautschicht (27.12.2026).

Weg wie bei bart_oberlippe.py: feine Strähnen in kleinen Büscheln, im Verlauf der sechs nächsten alten. Sie wurzeln nur, wo die Haut gemalt ist und noch kein Haar darüber liegt, zur Nase hin dünner,
und reichen ein Stück über die alten Haare. Schreibt baerte/vorschau/<bart>_oberkante.gz. Aufruf: python3 bart_oberkante.py     (numpy, scipy, Pillow)
"""
import gzip, os, struct
import numpy as np
from PIL import Image
from scipy import ndimage
from scipy.spatial import cKDTree

F = os.path.abspath(os.path.join(os.path.dirname(__file__), "../../game/assets/modelle/figuren"))
JE, DICHTE = 900, 7.0                                                   # Hautpunkte je Dreieck, Strähnen je mm²
TEILE = ("haupt", "kinn", "schnauzer", "wange", "kotelette", "uebergang")
FORMEN = (("kurzbart9", "zwerg_m/z_m1", "kurzbart9_", "vorschau/kurzbart9.png"), # gilt auch für den 41d: gleiche Oberlippe, die Datei wäre Byte für Byte gleich
          ("bartzopf", "zwerg_m/z_m1", None, "vorschau/bartzopf.png"), ("gabelbart", "zwerg_m/z_m1", None, "vorschau/gabelbart.png"), ("mensch_kurzbart", "m/m_m1", None, "z_m1/decal_textur_kurz9.png"))


def roh(pfad): return gzip.decompress(open(os.path.join(F, pfad), "rb").read())


def weich(a, b, x):
    u = np.clip((x - a) / (b - a), 0, 1); return u * u * (3 - 2 * u)


def straehnen(bart, muster):
    if muster:
        for teil in TEILE:
            if not os.path.exists(os.path.join(F, f"baerte/z_m1/{muster}{teil}.tfx.gz")): continue
            r = roh(f"baerte/z_m1/{muster}{teil}.tfx.gz"); n, s = struct.unpack_from("<ii", r, 4)
            yield np.frombuffer(r, "<f4", n * s * 4, 160).reshape(n, s, 4)[..., :3].astype(float)
        return
    r, i, teil = roh(f"baerte/vorschau/{bart}.gz"), 0, 0
    while i < len(r) and teil < 6:                                      # danach kommen die frei hängenden Zöpfe
        n, s = struct.unpack_from("<ii", r, i); yield np.frombuffer(r, "<f4", n * s * 3, i + 8).reshape(n, s, 3).astype(float); i += 8 + n * s * 12; teil += 1


u16 = np.linspace(0, 1, 16)
for bart, kopf, muster, schicht in FORMEN:
    zufall = np.random.default_rng(43)
    b = roh(f"frisuren/{kopf}.bin.gz"); nv, nt = struct.unpack("<ii", b[:8])
    v = np.frombuffer(b, "<f4", nv * 3, 20).reshape(-1, 3).astype(float); t = np.frombuffer(b, "<i4", nt * 3, 20 + nv * 12).reshape(-1, 3); uv = np.frombuffer(b, "<f4", nv * 2, 20 + nv * 12 + nt * 12).reshape(-1, 2)
    m = v[t].mean(1); t = t[(np.abs(m[:, 0]) < .036) & (m[:, 1] < 0) & (m[:, 1] > -.045) & (m[:, 2] > .080)]
    w = zufall.dirichlet((1, 1, 1), JE)
    haut = np.einsum("tkc,sk->tsc", v[t], w).reshape(-1, 3); ort = np.einsum("tkc,sk->tsc", uv[t], w).reshape(-1, 2)
    norm = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); flaeche = np.linalg.norm(norm, axis=1); norm /= flaeche[:, None] + 1e-12
    if norm[:, 2].mean() < 0: norm = -norm
    norm = np.repeat(norm, JE, 0); flaeche = np.repeat(flaeche, JE) / 2 / JE * 1e6; baum = cKDTree(haut)      # mm² je Hautpunkt
    alt = [np.stack([p[:, (np.linspace(0, p.shape[1] - 1, 16)).round().astype(int)]]).reshape(-1, 16, 3) for p in straehnen(bart, muster)]
    alt = np.concatenate(alt); alt = alt[(np.abs(alt[:, 0, 0]) < .034) & (alt[:, 0, 1] > -.032) & (alt[:, 0, 2] > .080)]; wurzelbaum = cKDTree(alt[:, 0])
    def lesen(name, k):
        a = np.asarray(Image.open(os.path.join(F, "baerte", name)).convert("RGB"))[..., k].astype(float) / 255; n = a.shape[0]
        return ndimage.map_coordinates(ndimage.gaussian_filter(a, 1), [ort[:, 1] * n - .5, ort[:, 0] * n - .5], order=1, mode="nearest")
    gemalt = lesen(schicht, 0) * (1 - lesen("z_m1/lippenabstand.png", 2))
    # Oberkante des alten Haars je Spalte: höchste sichtbare Stelle (ab einem Fünftel der Länge), gegen einzelne Ausreißer als oberes Zehntel
    spalten = np.arange(-.033, .0331, .001); sicht = alt[:, 3:].reshape(-1, 3)
    kante = np.array([np.percentile(sicht[np.abs(sicht[:, 0] - x) < .002, 1], 90) if (np.abs(sicht[:, 0] - x) < .002).sum() > 20 else np.nan for x in spalten])
    gut = ~np.isnan(kante); kante = ndimage.gaussian_filter1d(np.interp(spalten, spalten[gut], kante[gut]), 2)
    hoch = haut[:, 1] - np.interp(haut[:, 0], spalten, kante)
    g = flaeche * weich(.15, .55, gemalt) * weich(-.0035, -.0010, hoch) * (hoch < .009) * (np.abs(haut[:, 0]) < .031) * weich(.031, .026, np.abs(haut[:, 0])) * (norm[:, 1] > -.45) * (haut[:, 1] > -.030)
    zahl = int(min(2600, DICHTE * g.sum()))
    nr = zufall.choice(len(haut), zahl, replace=False, p=g / g.sum()); wurzel = haut[nr]; frei = np.maximum(hoch[nr], 0)
    fuehrer = wurzel[:max(1, zahl // 15)]; dreh = zufall.normal(0, .13, len(fuehrer)); _, gruppe = cKDTree(fuehrer).query(wurzel)
    neu = np.zeros((zahl, 16, 3)); u = u16[:, None]
    for i, q in enumerate(wurzel):
        ab, nah = wurzelbaum.query(q, k=6); a = 1 / (ab + .001); a /= a.sum()
        zug = np.einsum("k,kc->c", a, alt[nah, 8] - alt[nah, 0]); zug /= np.linalg.norm(zug)                  # Richtung nahe der Wurzel, lange Bärte biegen später ab
        d = dreh[gruppe[i]] + zufall.normal(0, .07); c, s = np.cos(d), np.sin(d)
        zug = np.array([c * zug[0] - s * zug[1], s * zug[0] + c * zug[1], zug[2]])
        neu[i] = q + zug * (.0035 + frei[i]) * zufall.uniform(.8, 1.35) * u
    spitze = neu[:len(fuehrer), -1][gruppe] + .5 * (wurzel - fuehrer[gruppe]); zu = spitze - neu[:, -1]
    zu *= np.minimum(1, .0012 / (np.linalg.norm(zu, axis=1) + 1e-9))[:, None]; neu += .6 * zu[:, None] * u * u
    # Höhe über der Haut: am Ende knapp über dem alten Haar, damit dessen Kante darunter verschwindet
    _, k = baum.query(sicht); dick = ((sicht - haut[k]) * norm[k]).sum(1); dicke = float(np.clip(np.percentile(dick[sicht[:, 1] > np.interp(sicht[:, 0], spalten, kante) - .004], 80), .001, .0035))
    for i in range(zahl):
        p = neu[i]; h = .0002 + zufall.uniform(.5, 1.15) * dicke * weich(0, .7, u16)
        for _ in range(3):
            _, k = baum.query(p); p += ndimage.gaussian_filter1d(norm[k] * (h - ((p - haut[k]) * norm[k]).sum(1))[:, None], 1.5, axis=0, mode="nearest")
        for _ in range(4): p[1:-1] = (p[:-2] + 2 * p[1:-1] + p[2:]) / 4
        p[0] = wurzel[i]
    with open(os.path.join(F, f"baerte/vorschau/{bart}_oberkante.gz"), "wb") as aus:
        with gzip.GzipFile(fileobj=aus, mode="wb", mtime=0, filename="") as z: z.write(struct.pack("<ii", zahl, 16) + neu.astype("<f4").tobytes())
    print(bart, zahl, "Strähnen, Fläche", round(g.sum()), "mm², Kante Mitte", round(kante[33] * 1000, 1), "Dicke", round(dicke * 1000, 1), "Wurzeln y", (np.percentile(wurzel[:, 1], (2, 50, 98)) * 1000).round(1))
