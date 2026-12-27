#!/usr/bin/env python3
"""Füllt den Schnurrbart zwischen Nase und Lippenrand mit eigenen Strähnen (27.12.2026: keine kahle Kante über der Lippenmitte, zur Lippe weich auslaufend).

Der erste Teil von baerte/vorschau/schnurrbart.gz bleibt, wie er ist (bart_sitz.py); dieses Skript hängt einen zweiten Teil an oder ersetzt ihn. Die neuen Haare folgen den sechs nächsten alten,
schließen sich zu kleinen Büscheln und enden verschieden weit vor dem Lippenrand. Danach bart_ansatz.py für die Hautschicht laufen lassen. Aufruf: python3 bart_oberlippe.py     (numpy, scipy)
"""
import gzip, os, struct
import numpy as np
from scipy import ndimage
from scipy.spatial import cKDTree

F = os.path.abspath(os.path.join(os.path.dirname(__file__), "../../game/assets/modelle/figuren"))
DATEI = os.path.join(F, "baerte/vorschau/schnurrbart.gz")
X = (0, .006, .009, .012, .016, .020, .026)                             # Abstand von der Mitte
OBEN = (-.0150, -.0145, -.0140, -.0160, -.0190, -.0225, -.0280)         # Oberkante der Wurzeln
UNTEN = (-.0225, -.0222, -.0225, -.0235, -.0250, -.0265, -.0290)        # Unterkante der Wurzeln
LIPPE = (-.0245, -.0247, -.0250, -.0260, -.0275, -.0290, -.0315)        # hier enden die alten Haare, knapp über dem Lippenrot
ANZAHL, BUESCHEL = 2600, 170
zufall = np.random.default_rng(41)

b = gzip.decompress(open(os.path.join(F, "frisuren/m/m_m1.bin.gz"), "rb").read()); nv, nt = struct.unpack("<ii", b[:8])
v = np.frombuffer(b, "<f4", nv * 3, 20).reshape(-1, 3).astype(float); t = np.frombuffer(b, "<i4", nt * 3, 20 + nv * 12).reshape(-1, 3)
m = v[t].mean(1); t = t[(np.abs(m[:, 0]) < .035) & (m[:, 1] < 0) & (m[:, 1] > -.045) & (m[:, 2] > .085)]
JE = 1200
w = zufall.dirichlet((1, 1, 1), JE)
haut = np.einsum("tkc,sk->tsc", v[t], w).reshape(-1, 3)
norm = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); flaeche = np.linalg.norm(norm, axis=1); norm /= flaeche[:, None] + 1e-12
if norm[:, 2].mean() < 0: norm = -norm
norm = np.repeat(norm, JE, 0); flaeche = np.repeat(flaeche, JE); baum = cKDTree(haut)

r = gzip.decompress(open(DATEI, "rb").read()); n, s = struct.unpack_from("<ii", r)
alt = np.frombuffer(r, "<f4", n * s * 3, 8).reshape(n, s, 3).astype(float); teil1 = r[:8 + n * s * 12]; wurzelbaum = cKDTree(alt[:, 0])


def weich(a, b, x):
    u = np.clip((x - a) / (b - a), 0, 1); return u * u * (3 - 2 * u)


seite = np.abs(haut[:, 0]); oben, unten = np.interp(seite, X, OBEN), np.interp(seite, X, UNTEN)
# Zur Nase hin dünner; die Nasenunterseite (Fläche zeigt nach unten) bleibt frei
g = flaeche * (seite < .023) * weich(0, .0030, oben - haut[:, 1]) * weich(-.0008, .0010, haut[:, 1] - unten) * (norm[:, 1] > -.45) * weich(.024, .017, seite)
nr = zufall.choice(len(haut), ANZAHL, replace=False, p=g / g.sum()); wurzel = haut[nr]
u = np.linspace(0, 1, 16)[:, None]
fuehrer = wurzel[:BUESCHEL]; dreh = zufall.normal(0, .13, BUESCHEL)
_, gruppe = cKDTree(fuehrer).query(wurzel)
neu = np.zeros((ANZAHL, 16, 3))
for i, q in enumerate(wurzel):
    ab, nah = wurzelbaum.query(q, k=6); a = 1 / (ab + .001); a /= a.sum()
    zug = np.einsum("k,kc->c", a, alt[nah, -1] - alt[nah, 0]); lang = np.linalg.norm(zug); zug /= lang
    d = dreh[gruppe[i]] + zufall.normal(0, .07); c, si = np.cos(d), np.sin(d)
    zug = np.array([c * zug[0] - si * zug[1], si * zug[0] + c * zug[1], zug[2]])
    lang = max(lang, .0055) * zufall.uniform(.65, 1.25)
    ziel = np.interp(abs(q[0] + zug[0] * lang), X, LIPPE) + zufall.uniform(-.0007, .0016)       # Spitzen enden verschieden weit vor dem Lippenrand
    if q[1] + zug[1] * lang < ziel: lang = max(.0015, (q[1] - ziel) / -zug[1])
    neu[i] = q + zug * lang * u
spitze = neu[:BUESCHEL, -1][gruppe] + .5 * (wurzel - fuehrer[gruppe])
zu = spitze - neu[:, -1]; zu *= np.minimum(1, .0012 / (np.linalg.norm(zu, axis=1) + 1e-9))[:, None]
neu += .6 * zu[:, None] * u * u
for i in range(ANZAHL):
    p = neu[i]; h = .0002 + zufall.uniform(.0007, .0022) * weich(0, .7, u[:, 0])
    for _ in range(3):
        _, k = baum.query(p); hoch = ((p - haut[k]) * norm[k]).sum(1)
        p += ndimage.gaussian_filter1d(norm[k] * (h - hoch)[:, None], 1.5, axis=0, mode="nearest")
    for _ in range(4): p[1:-1] = (p[:-2] + 2 * p[1:-1] + p[2:]) / 4
    p[0] = wurzel[i]
with open(DATEI, "wb") as aus:
    with gzip.GzipFile(fileobj=aus, mode="wb", mtime=0, filename="") as z: z.write(teil1 + struct.pack("<ii", ANZAHL, 16) + neu.astype("<f4").tobytes())
print(n, "alte und", ANZAHL, "neue Strähnen, Spitzen Mitte", np.percentile(neu[np.abs(wurzel[:, 0]) < .006, -1, 1] * 1000, (0, 10, 50, 100)).round(1), "Wurzeln", wurzel.min(0).round(4), wurzel.max(0).round(4))
