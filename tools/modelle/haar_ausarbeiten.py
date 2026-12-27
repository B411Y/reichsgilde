#!/usr/bin/env python3
"""Arbeitet die Kopffrisuren nach (Nutzer 26.12.2026: Haar im Porträt glaubwürdig).

Je Frisur entstehen aus dem Stand vor der Überarbeitung (Commit QUELLE)
  <form>.tfx.gz  Strähnen in unregelmäßigen Büscheln, freie Spitzen verschieden lang, Säume an Topfschnitt und Pagenkopf nach innen gebogen,
                 Schläfenhaar langer Frisuren hinter das Ohr gekämmt. Anzahl und Flechten bleiben gleich, an breiten
                 Scheiteln rückt ein Teil der Wurzeln (VERLEGT) in die Lücke.
  <form>.png     Rot Deckung mit weich auslaufendem Haaransatz, Grün Fasern entlang des Wuchses, Blau der gemalte Haarschatten auf der Haut.
Danach steht auf der Ausgabe die Auswahl „editor_lod“ für m04 (daten/haar_physik.json).

Aufruf:  python3 haar_ausarbeiten.py [form …]     (numpy, scipy)
         --ziel <ordner>  statt ins Spiel in einen anderen Ordner schreiben
"""
import argparse, base64, gzip, io, json, os, struct, subprocess, sys, zlib
import numpy as np
from scipy import ndimage
from scipy.spatial import cKDTree

QUELLE = "59cc4b5b5"
WURZEL = os.path.abspath(os.path.join(os.path.dirname(__file__), "../.."))
FRISUREN = "game/assets/modelle/figuren/frisuren/"
N = 384                                                     # Kante der Ansatztextur
SCHLAEFE = "m04 f03 f10 zm05 zw07 em03 em05 em06 em07 em09 ew01 ew02 ew05 ew06 ew08 ew10".split()   # Schläfenhaar fiel als einzelne steife Strähne neben den Hals
SAUM = {"m01": .62, "m02": .35, "zm09": .3}                 # wie weit sich der Saum an den Kopf legt
GLATT = "m04 f03 em02 em03 em06 em07 em09 ew01 ew02 ew05 ew06 ew08 zm05".split()   # glattes langes Haar bekommt eine weiche Welle

FLACH = {"m01": .7, "m02": .8, "zm09": .8}                  # Der Topfschnitt stand 12 mm ab wie eine Haube
VERLEGT = .20                                              # Anteil der Strähnen, der vom dichten Wirbel nach vorn zieht
SCHEITEL = [f for f in GLATT if f != "ew06"] + "m07 f10 zw07 em05 ew04 ew10".split()     # ohne echte Ponys (m02, m09, ew06). Haar am Scheitel lag in kleinen Schlaufen und ließ Löcher

FUELLEN = {f: .16 for f in "em04 em07 em08 em10 ew03 ew08 ew09 zw06 zw08".split()} | {f: .22 for f in "hm01 hm03 hm05 hm08 hw10".split()}
                                                           # Anteil der Strähnen, der in den breiten Scheitel bzw. auf den vorderen Oberkopf zieht (Nutzer 27.12.2026)
LOCKEN = set("hm01 hm03 hm05 hm08 hw10".split())            # einzelne Strähnen standen oben ab

GEBUNDEN = {"em07", "ew08"}                                # straff nach hinten gebunden, dort liegt das Haar schon dicht
GESCHOREN = {"m05", "zm07"}                                # Schur: Strähnen unverändert, nur die Textur neu; die Tonsur m08 baut tonsur.py


def git(pfad):
    return subprocess.run(["git", "-C", WURZEL, "show", f"{QUELLE}:{pfad}"], check=True, capture_output=True).stdout


def weich(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def png_lesen(roh):
    assert struct.unpack(">II", roh[16:24]) == (N, N)
    i, teile = 8, b""
    while i < len(roh):
        n = struct.unpack(">I", roh[i:i + 4])[0]
        if roh[i + 4:i + 8] == b"IDAT": teile += roh[i + 8:i + 8 + n]
        i += n + 12
    z = np.frombuffer(zlib.decompress(teile), np.uint8).reshape(N, N * 3 + 1)
    assert not z[:, 0].any()                                # ohne Zeilenfilter, wie der Test HaarDecalTests es liest
    return z[:, 1:].reshape(N, N, 3).astype(float) / 255


def png_schreiben(pfad, bild):
    b = np.clip(bild * 255 + .5, 0, 255).astype(np.uint8).reshape(N, N * 3)
    roh = np.concatenate([np.zeros((N, 1), np.uint8), b], 1).tobytes()
    def block(art, d): return struct.pack(">I", len(d)) + art + d + struct.pack(">I", zlib.crc32(art + d))
    open(pfad, "wb").write(b"\x89PNG\r\n\x1a\n" + block(b"IHDR", struct.pack(">IIBBBBB", N, N, 8, 2, 0, 0, 0)) + block(b"IDAT", zlib.compress(roh, 9)) + block(b"IEND", b""))


class Kopf:
    """Skalpnetz eines Kopfs: Dreiecke mit Position, Normale und UV, dazu je Texel der Ort auf der Haut."""
    def __init__(self, roh):
        nv, nt = struct.unpack("<ii", roh[:8])
        self.v = np.frombuffer(roh, "<f4", nv * 3, 20).reshape(-1, 3).astype(float)
        self.t = np.frombuffer(roh, "<i4", nt * 3, 20 + nv * 12).reshape(-1, 3)
        self.uv = np.frombuffer(roh, "<f4", nv * 2, 20 + nv * 12 + nt * 12).reshape(-1, 2).astype(float)
        a, b, c = (self.v[self.t[:, i]] for i in range(3))
        flaeche = np.cross(b - a, c - a)
        norm = np.zeros_like(self.v)
        for i in range(3): np.add.at(norm, self.t[:, i], flaeche)
        # Nahtpunkte liegen doppelt: gleiche Orte teilen ihre Normale
        _, gleich = np.unique(np.round(self.v, 5), axis=0, return_inverse=True)
        summe = np.zeros((gleich.max() + 1, 3)); np.add.at(summe, gleich.ravel(), norm); norm = summe[gleich.ravel()]
        norm /= np.linalg.norm(norm, axis=1, keepdims=True) + 1e-12
        if (norm * (self.v - [0, .03, .01])).sum(1).mean() < 0: norm = -norm
        self.n = norm
        self.ort = np.full((N, N, 3), np.nan); self.norm = np.zeros((N, N, 3)); self.jac = np.zeros((N, N, 2, 3))
        for d in self.t:
            u = self.uv[d] * N - .5
            det = np.linalg.det(np.array([u[1] - u[0], u[2] - u[0]]))
            if abs(det) < 1e-9: continue
            x0, y0 = np.floor(u.min(0)).astype(int) - 1; x1, y1 = np.ceil(u.max(0)).astype(int) + 1
            x, y = np.meshgrid(np.arange(max(x0, 0), min(x1, N - 1) + 1), np.arange(max(y0, 0), min(y1, N - 1) + 1))
            q = np.stack([x, y], -1) - u[0]
            h = (q[..., 0] * (u[2] - u[0])[1] - q[..., 1] * (u[2] - u[0])[0]) / det
            k = ((u[1] - u[0])[0] * q[..., 1] - (u[1] - u[0])[1] * q[..., 0]) / det
            innen = np.minimum(np.minimum(h, k), 1 - h - k)
            m = innen >= -.02
            m &= np.isnan(self.ort[y, x, 0]) | (innen >= 0)
            if not m.any(): continue
            e = np.stack([self.v[d[1]] - self.v[d[0]], self.v[d[2]] - self.v[d[0]]])     # 2 x 3
            f = np.stack([u[1] - u[0], u[2] - u[0]])                                      # 2 x 2
            self.jac[y[m], x[m]] = (np.linalg.pinv(e) @ f).T                              # Bewegung auf der Haut -> Texel
            w = np.stack([1 - h - k, h, k], -1)[m]
            self.ort[y[m], x[m]] = w @ self.v[d]
            self.norm[y[m], x[m]] = w @ self.n[d]
        self.auf = ~np.isnan(self.ort[..., 0])
        self.punkte, self.punktnorm = self.ort[self.auf], self.norm[self.auf]
        self.baum = cKDTree(self.punkte)

    def hoehe(self, p):
        """Abstand über der Haut und Richtung nach außen."""
        d, i = self.baum.query(p.reshape(-1, 3))
        n = self.punktnorm[i]
        h = ((p.reshape(-1, 3) - self.punkte[i]) * n).sum(1)
        return h.reshape(p.shape[:-1]), n.reshape(p.shape), d.reshape(p.shape[:-1])


def sitzt(uv, koepfe):
    """Liegt jede Wurzel auf jedem dieser Köpfe in einem Hautdreieck? Sonst lehnt HaarAnpassung.Einpassen die ganze Frisur ab."""
    gut = np.ones(len(uv), bool)
    for kopf in koepfe:
        a, b, c = (kopf.uv[kopf.t[:, i]] for i in range(3))
        f, g = b - a, c - a; det = f[:, 0] * g[:, 1] - f[:, 1] * g[:, 0]
        ok = np.abs(det) > 1e-12; a, f, g, det = a[ok], f[ok], g[ok], det[ok]
        for i in np.where(gut)[0]:
            q = uv[i] - a
            h = (q[:, 0] * g[:, 1] - q[:, 1] * g[:, 0]) / det; k = (f[:, 0] * q[:, 1] - f[:, 1] * q[:, 0]) / det
            gut[i] = np.minimum(np.minimum(h, k), 1 - h - k).max() > .001
    return gut


def neu_abtasten(p, anteil):
    """Kürzt jede Strähne auf ihren Anteil der Länge; 32 Punkte bleiben, die ersten beiden unbewegt."""
    n = len(p)
    seg = np.linalg.norm(np.diff(p, axis=1), axis=2)
    lang = np.concatenate([np.zeros((n, 1)), np.cumsum(seg, 1)], 1)
    aus = p.copy()
    for i in np.where(anteil < .999)[0]:
        ziel = lang[i] * (1 - (1 - anteil[i]) * weich(0, 1, lang[i] / lang[i, -1]))
        for a in range(3): aus[i, :, a] = np.interp(ziel, lang[i], p[i, :, a])
    return aus


def bueschel(p, zufall, zahl):
    """Teilt die Strähnen nach Wurzel und Verlauf in Büschel."""
    merk = np.concatenate([p[:, 0] * 1.4, p[:, 10], p[:, 20], p[:, 31] * 1.2], 1)
    mitte = merk[zufall.choice(len(p), zahl, replace=False)]
    for _ in range(12):
        nr = cKDTree(mitte).query(merk)[1]
        for a in range(merk.shape[1]):
            s = np.bincount(nr, merk[:, a], zahl); c = np.bincount(nr, minlength=zahl)
            mitte[:, a] = np.where(c > 0, s / np.maximum(c, 1), mitte[:, a])
    return nr


def oberkopf(p, alt, frei, wurzeln, maske, kopf, zufall, wellig, offen, gruppe):
    """Deckt den vorderen Oberkopf dicht: Alle Strähnen dort laufen in einem Feld vom Scheitel zur Seite und nach hinten, so kreuzt sich nichts.
    Ein Teil der sehr dicht stehenden Strähnen am Wirbel bekommt dafür neue Wurzeln am Scheitel und vorn. Die Zahl der Strähnen bleibt gleich."""
    weg = np.linalg.norm(np.diff(p, axis=1), axis=2).sum(1)
    w = p[:, 0]
    grenze = min(.12, .62 * np.percentile(weg[frei], 70))
    lange = np.where(frei & (weg > grenze))[0]
    vorn = frei & (w[:, 1] > .062) & (w[:, 2] > -.004)
    # Verlegt wird, was am Wirbel mehrfach übereinander liegt
    voll = np.where(vorn & (weg > grenze) & (w[:, 2] < .045))[0]
    um = zufall.choice(voll, min(int(len(p) * VERLEGT), len(voll) // 2), replace=False)
    # Neue Wurzeln: die eine Hälfte am Scheitel entlang, die andere gleichmäßig über den vorderen Oberkopf
    ort = np.nan_to_num(kopf.ort, nan=-9.)
    flaeche = 1 / np.maximum(np.linalg.norm(np.cross(kopf.jac[..., 0, :], kopf.jac[..., 1, :]), axis=-1), 1e-3)
    platz = kopf.auf & ndimage.binary_erosion(maske > .5, iterations=1) & (ort[..., 1] > .07) & (ort[..., 2] > .0)
    scheitel = platz & (np.abs(ort[..., 0]) < .007)
    for ziel, bereich in ((um[::2], scheitel), (um[1::2], platz & (ort[..., 2] > .025))):
        yy, xx = np.where(bereich); g = flaeche[yy, xx]
        nr = zufall.choice(len(yy), len(ziel), p=g / g.sum())
        d = zufall.uniform(-.45, .45, (len(ziel), 2))
        for _ in range(50):
            schlecht = np.where(~sitzt((np.stack([xx[nr], yy[nr]], 1) + .5 + d) / N, gruppe))[0]
            if not len(schlecht): break
            nr[schlecht] = zufall.choice(len(yy), len(schlecht), p=g / g.sum()); d[schlecht] = zufall.uniform(-.45, .45, (len(schlecht), 2))
        else: raise SystemExit("Wurzeln finden keinen Platz auf der Kopfhaut")
        ruck = np.einsum("nij,nj->ni", np.linalg.pinv(kopf.jac[yy[nr], xx[nr]]), d)
        h0, _, _ = kopf.hoehe(p[ziel, 0])
        p[ziel, 0] = ort[yy[nr], xx[nr]] + ruck + kopf.norm[yy[nr], xx[nr]] * h0[:, None]
        wurzeln[ziel] = (np.stack([xx[nr], yy[nr]], 1) + .5 + d) / N
    # Wo lange Strähnen seitlich herabhängen, geht jede Bahn in einen alten Verlauf über
    alle = p[lange]; kk = np.tile(np.arange(32), (len(lange), 1))
    rand = np.where((alle[..., 1] < .070) & (kk > 5) & (kk < 26)); rand = (rand[0], rand[1])
    baum = cKDTree(alle[rand])
    wahl = np.where(vorn)[0]
    seite = np.sign(p[wahl, 0, 0]); seite[np.abs(p[wahl, 0, 0]) < .0015] = zufall.choice([-1., 1.], (np.abs(p[wahl, 0, 0]) < .0015).sum())
    ende = zufall.uniform(.034, .058, len(wahl))
    q = p[wahl, 0].copy(); bahn = [q.copy()]; fertig = np.zeros(len(wahl), int); schritt = .004
    for k in range(1, 48):
        _, i = kopf.baum.query(q); n = kopf.punktnorm[i]
        ab = weich(.055, -.005, q[:, 2]); zur = (.30 + .75 * weich(.0, .085, q[:, 2])) * (.5 if offen else 1)     # offenes Haar fällt auch vor das Ohr
        v = np.stack([seite, .16 - .85 * ab, -zur], 1)
        v -= n * (v * n).sum(1, keepdims=True); v /= np.linalg.norm(v, axis=1, keepdims=True) + 1e-9
        q = q + v * schritt
        _, i = kopf.baum.query(q); q = q - kopf.punktnorm[i] * ((q - kopf.punkte[i]) * kopf.punktnorm[i]).sum(1, keepdims=True)
        laeuft = fertig == 0
        fertig[laeuft & (q[:, 1] < ende)] = k
        bahn.append(q.copy())
    fertig[fertig == 0] = 47
    bahn = np.stack(bahn, 1)
    hoch = zufall.uniform(.0018, .0062, len(wahl)); kurzes = weg[wahl] <= grenze
    if wellig: hoch = zufall.uniform(.0030, .0125, len(wahl))        # Locken behalten ihr Volumen
    hoch[kurzes] = zufall.uniform(.0014, .0032, kurzes.sum())
    for m, i in enumerate(wahl):
        b = bahn[m, :fertig[m] + 1]
        s = np.arange(len(b)) * schritt
        _, j = kopf.baum.query(b); n = kopf.punktnorm[j]
        for _ in range(4): n[1:-1] = (n[:-2] + n[1:-1] + n[2:]) / 3
        b = b + n * (.0008 + (hoch[m] - .0008) * weich(0, .022, s))[:, None]
        b[0] = p[i, 0]
        if kurzes[m]:
            b = b[:max(8, int(len(b) * zufall.uniform(.75, 1)))]
        else:
            _, nah = baum.query(b[-1], k=8, distance_upper_bound=.03)
            nah = nah[nah < len(rand[0])]
            if len(nah):
                c = zufall.choice(nah); schweif = alle[rand[0][c], rand[1][c]:]
                t = np.arange(len(schweif)) / max(len(schweif) - 1, 1)
                b = np.concatenate([b[:-1], schweif + (b[-1] - schweif[0]) * (.12 + .88 * (1 - weich(0, .45, t)))[:, None]])
        for _ in range(5): b[1:-1] = (b[:-2] + 2 * b[1:-1] + b[2:]) / 4
        lauf = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(b, axis=0), axis=1))])
        neu = np.stack([np.interp(np.linspace(0, lauf[-1], 32), lauf, b[:, a]) for a in range(3)], 1)
        if wellig:
            n = kopf.hoehe(neu[None])[1][0]
            quer = np.cross(np.gradient(neu, axis=0), n); quer /= np.linalg.norm(quer, axis=1, keepdims=True) + 1e-9
            s = np.linspace(0, lauf[-1], 32); ph = 110 * neu[0, 2] + 60 * neu[0, 0] + zufall.normal(0, .5)
            kraft = weich(.012, .04, s) * (1 - weich(.11, .15, s)) * min(1, hoch[m] / .006)
            neu += (quer * .0034 * np.sin(s * 190 + ph)[:, None] + n * .0016 * np.sin(s * 190 + ph + 1.4)[:, None]) * kraft[:, None]
        p[i] = neu
        # Der zweite Punkt gehört noch zur Wurzel und bleibt später unbewegt
        alt[i, :2] = p[i, :2]
    return wahl


def fuellen(form, p, alt, frei, wurzeln, maske, kopf, zufall, gruppe):
    """Schließt kahle Stellen am Oberkopf: Strähnen, die sehr dicht stehen, wachsen neu, wo kaum Haar liegt, und folgen dort dem Verlauf ihrer Nachbarn.
    So bleibt die Frisur, wie sie ist. Die Zahl der Strähnen bleibt gleich."""
    lang = np.linalg.norm(np.diff(p, axis=1), axis=2).sum(1)
    ort = np.nan_to_num(kopf.ort, nan=-9.)
    platz = kopf.auf & ndimage.binary_erosion(maske > .5, iterations=2) & (ort[..., 1] > .062) & (ort[..., 2] > -.045)
    yy, xx = np.where(platz); stelle = ort[yy, xx]
    flaeche = 1 / np.maximum(np.linalg.norm(np.cross(kopf.jac[yy, xx, 0], kopf.jac[yy, xx, 1]), axis=-1), 1e-3)
    lange = frei & (lang > .6 * np.median(lang[frei]))
    dicht = cKDTree(p[:, 0]).query_ball_point(p[:, 0], .006, return_length=True).astype(float)
    weg = np.where(lange & (p[:, 0, 1] > .02))[0]
    um = zufall.choice(weg, int(len(p) * FUELLEN[form]), replace=False, p=dicht[weg] ** 2 / (dicht[weg] ** 2).sum())
    bleibt = lange.copy(); bleibt[um] = False
    for runde in np.array_split(um, 4):
        da = np.where(bleibt)[0]
        punkte = p[da][:, 1:24].reshape(-1, 3)
        h, _, _ = kopf.hoehe(punkte)
        deckung = cKDTree(punkte[h < .014]).query_ball_point(stelle, .004, return_length=True)
        g = flaeche * np.exp(-deckung / max(np.percentile(deckung, 25), 4)); g /= g.sum()
        nr = zufall.choice(len(yy), len(runde), p=g); d = zufall.uniform(-.45, .45, (len(runde), 2))
        for _ in range(50):
            schlecht = np.where(~sitzt((np.stack([xx[nr], yy[nr]], 1) + .5 + d) / N, gruppe))[0]
            if not len(schlecht): break
            nr[schlecht] = zufall.choice(len(yy), len(schlecht), p=g); d[schlecht] = zufall.uniform(-.45, .45, (len(schlecht), 2))
        else: raise SystemExit("Wurzeln finden keinen Platz auf der Kopfhaut")
        h0, _, _ = kopf.hoehe(p[runde, 0])
        neu = stelle[nr] + np.einsum("nij,nj->ni", np.linalg.pinv(kopf.jac[yy[nr], xx[nr]]), d) + kopf.norm[yy[nr], xx[nr]] * h0[:, None]
        # Nachbar derselben Seite; mitten auf dem Scheitel entscheidet der Zufall, einmal je Wurzel
        seiten = np.where(np.abs(neu[:, 0]) < .001, zufall.choice([-1, 1], len(neu)), np.sign(neu[:, 0]))
        for seite in (-1, 1):
            hier = np.where(seiten == seite)[0]
            vorbild = da[p[da, 0, 0] * seite > .001]
            if not len(hier): continue
            _, nah = cKDTree(p[vorbild, 0]).query(neu[hier], k=6)
            q = p[vorbild[nah[np.arange(len(hier)), zufall.integers(0, 6, len(hier))]]]
            u = np.linspace(0, 1, 32)[None, :, None]
            bahn = q + (neu[hier] - q[:, 0])[:, None] * (1 - weich(.05, .7, u))
            h, n, ab = kopf.hoehe(bahn)
            boden = .0008 + .0022 * weich(0, .15, u[..., 0]) * zufall.uniform(.6, 1.5, (len(hier), 1))
            bahn += n * np.where(ab < .03, np.maximum(boden - h, 0), 0)[..., None]
            for _ in range(3): bahn[:, 1:-1] = (bahn[:, :-2] + 2 * bahn[:, 1:-1] + bahn[:, 2:]) / 4
            bahn[:, 0] = neu[hier]
            p[runde[hier]] = bahn
        wurzeln[runde] = (np.stack([xx[nr], yy[nr]], 1) + .5 + d) / N
        alt[runde, :2] = p[runde, :2]
        bleibt[runde] = True


def straehnen(form, p, fest, kopf, wurzeln, maske, gruppe):
    zufall = np.random.default_rng(zlib.crc32(form.encode()))
    alt = p.copy()
    u = np.linspace(0, 1, 32)
    frei = np.arange(len(p)) < fest
    if form == "f08": frei[1664:] = False
    if form == "zw07": frei &= ~((np.arange(len(p)) >= 4816) & (np.arange(len(p)) < 5440))
    if form == "em03": frei &= ~((np.arange(len(p)) >= 3536) & (np.arange(len(p)) < 4160))

    if form in SCHLAEFE:
        # Schläfenhaar, das vor dem Ohr und dem Hals herabhängt, schließt sich dem nächsten Haar an, das hinter das Ohr fällt.
        tief = p[..., 1] < -.035
        vorn = frei & ((tief & (p[..., 2] > .0)).sum(1) >= 3)
        hinten = frei & ~vorn & (tief & (p[..., 2] < -.025)).any(1)
        for seite in (-1, 1):
            a = np.where(vorn & (p[:, 0, 0] * seite > 0))[0]; b = np.where(hinten & (p[:, 0, 0] * seite >= 0))[0]
            if len(a) == 0 or len(b) == 0: continue
            b = b[np.argsort(-p[b, 0, 2])[:max(60, len(b) // 3)]]          # nur Haar nahe am Ohr
            _, nah = cKDTree(p[b, 0]).query(p[a, 0], k=12)
            wahl = b[nah[np.arange(len(a)), zufall.integers(0, 12, len(a))]]
            for i, w in zip(a, wahl):
                # im Bogen über dem Ohr nach hinten, ab dort der Verlauf des Nachbarn
                q = p[w]
                m = int(np.argmax(q[:, 1] < zufall.uniform(-.004, .016)))
                if m < 2: continue
                s = np.linspace(0, 1, 14)[:-1, None]
                lenk = p[i, 1] + (q[m] - p[i, 1]) * zufall.uniform(.4, .6) + [0, zufall.uniform(.004, .014), 0]
                weg = np.concatenate([p[i, :1], p[i, 1] * (1 - s) ** 2 + 2 * lenk * s * (1 - s) + q[m] * s * s, q[m:] + zufall.normal(0, .002, 3)])
                lauf = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(weg, axis=0), axis=1))])
                neu = np.stack([np.interp(np.linspace(0, lauf[-1], 32), lauf, weg[:, k]) for k in range(3)], 1)
                neu[1:-1] = (neu[:-2] + 2 * neu[1:-1] + neu[2:]) / 4
                neu[:2] = alt[i, :2]
                p[i] = neu

    if form in SCHEITEL:
        weg = np.linalg.norm(np.diff(p, axis=1), axis=2).sum(1)
        lange = np.where(frei & (weg > .09))[0]
        def anlegen(q, soll):
            # Die Haut kommt als Punktwolke; ohne Glätten zittern die Strähnen im Zentimetertakt
            for _ in range(3):
                h, n, d = kopf.hoehe(q)
                q = q + n * np.where(d < .03, soll - h, 0)[..., None]
                for _ in range(6): q[:, 1:-1] = (q[:, :-2] + 2 * q[:, 1:-1] + q[:, 2:]) / 4
            return q
        # Vom Ansatz bis zum zehnten Punkt in einem Zug über den Schädel, ohne Schlaufe
        t = np.linspace(0, 1, 10)[None, :, None]
        h, _, _ = kopf.hoehe(p[lange][:, [1, 10]])
        soll = np.maximum(h[:, :1], .001) * (1 - t[..., 0]) + np.clip(h[:, 1:], .0025, .009) * t[..., 0] ** .7
        a, b = p[lange, 1:2], p[lange, 10:11]
        zug = anlegen(a * (1 - t) + b * t, soll)
        ein = weich(1, .6, t)                               # am Ende in den alten Verlauf über
        p[lange, 1:11] = zug * ein + p[lange, 1:11] * (1 - ein)
        p[:, :2] = alt[:, :2]
        if form not in GEBUNDEN: oberkopf(p, alt, frei, wurzeln, maske, kopf, zufall, form not in GLATT, form not in SCHLAEFE, gruppe)
        p[:, :2] = alt[:, :2]

    if form in FUELLEN: fuellen(form, p, alt, frei, wurzeln, maske, kopf, zufall, gruppe)
    if form in LOCKEN:
        # Was höher steht als das Haar ringsum, legt sich dazu
        for runde in range(2):          # die zweite Runde nur vorn: dort stand bei hm03 noch ein ganzer Schopf
            h, n, d = kopf.hoehe(p)
            oben = weich(.06, .08, p[..., 1]) * (weich(.075, .095, p[..., 2]) if runde else 1)
            zu = np.maximum(h - .013, 0) * .75 * oben * (d < .05)
            p[frei] -= (n * zu[..., None])[frei]

    if form in FLACH:
        h, n, d = kopf.hoehe(p)
        zu = np.maximum(h - .003, 0) * (1 - FLACH[form]) * weich(.03, .3, u)[None] * (d < .03)
        p[frei] -= (n * zu[..., None])[frei]

    if form in SAUM:
        h, n, _ = kopf.hoehe(p)
        zu = np.maximum(h - .004, 0) * SAUM[form] * weich(.45, 1, u)[None]
        p[frei] -= (n * zu[..., None])[frei]

    # Büschel: zur Spitze hin zusammenlaufend, jedes anders stark
    nr = np.full(len(p), -1)
    f = np.where(frei)[0]
    zahl = max(24, len(f) // 15)
    nr[f] = bueschel(p[f], zufall, zahl)
    mitte = np.zeros((zahl, 32, 3)); c = np.bincount(nr[f], minlength=zahl)
    np.add.at(mitte, nr[f], p[f]); mitte /= np.maximum(c, 1)[:, None, None]
    # Eine Spitze ist frei, wenn um sie herum vor allem andere Spitzen liegen (nicht im Knoten oder unter einem Kranz)
    spitze = np.zeros(len(p), bool)
    baum = cKDTree(p[:, ::2].reshape(-1, 3))
    for i, nachbarn in zip(f, baum.query_ball_point(p[f, 31], .009)):
        j = np.array(nachbarn) % 16
        spitze[i] = (len(j) == 0 or (j >= 12).mean() > .55) and p[i, 31, 1] < p[i, 20, 1]
    je = np.array([spitze[nr == k].mean() if (nr == k).any() else 0 for k in range(zahl)])
    lose = je[nr[f]] > .5
    kraft = zufall.uniform(.35, .8, zahl)[nr[f]] * zufall.uniform(.65, 1.1, len(f)) * np.where(lose, 1, .35)
    lang = np.linalg.norm(np.diff(p[f], axis=1), axis=2).sum(1)
    kraft *= np.clip(lang / .09, .25, 1)                    # kurzes Haar bleibt eine Bürste
    p[f] += (mitte[nr[f]] - p[f]) * (kraft[:, None] * weich(.12, 1, u)[None])[..., None]

    if form in GLATT:
        # weiche Welle, im Büschel gemeinsam
        phase, hub, takt = zufall.uniform(0, 6.283, zahl)[nr[f]], zufall.uniform(.0015, .0045, zahl)[nr[f]], zufall.uniform(24, 38, zahl)[nr[f]]
        s = lang[:, None] * u[None]
        w = np.sin(s * takt[:, None] + phase[:, None]) * hub[:, None] * weich(.25, .8, u)[None]
        quer = np.cross(p[f, 31] - p[f, 14], [0, 0, 1.]); quer /= np.linalg.norm(quer, axis=1, keepdims=True) + 1e-9
        p[f] += quer[:, None] * w[..., None] * (lang > .16)[:, None, None]

    kurz = zufall.random(zahl) ** 1.4 * np.clip(.022 / np.maximum(np.bincount(nr[f], lang, zahl) / np.maximum(c, 1), .02), .07, .28) * np.clip(np.bincount(nr[f], lang, zahl) / np.maximum(c, 1) / .06, .2, 1)
    anteil = np.ones(len(p))
    anteil[f] = np.where(lose, 1 - kurz[nr[f]] - np.clip(np.abs(zufall.normal(0, .022, len(f))), 0, .07), 1)
    p = neu_abtasten(p, anteil)
    if form in GEBUNDEN: hinters_ohr(p, frei, kopf, zufall)

    # nie unter die Haut, wo die Strähne vorher darüber lag
    h, n, d = kopf.hoehe(p)
    h0, _, _ = kopf.hoehe(alt)
    fehlt = np.where(d < .03, np.minimum(np.maximum(h0, .0012), .0025) - h, 0) * weich(0, .12, u)[None]
    p += n * np.maximum(fehlt, 0)[..., None]
    p[:, :2] = alt[:, :2]
    p[~frei] = alt[~frei]
    return p, nr


def ohr_umriss(kopf, seite):
    """Ohransatz in der Seitenansicht (z, y): Mitte und Radius je Winkel (Grad: 0 vorn, 90 oben, 180 hinten). Das Skalpnetz schließt ihn mit einem Fächer um einen Punkt."""
    innen = np.where(kopf.v[:, 0] * seite > .04)[0]
    grad = np.bincount(kopf.t.ravel(), minlength=len(kopf.v)); m = innen[np.argmax(grad[innen])]
    ring = np.unique(kopf.t[(kopf.t == m).any(1)]); ring = ring[ring != m]
    mitte = kopf.v[ring][:, [2, 1]]; mitte = (mitte.min(0) + mitte.max(0)) / 2
    ab = kopf.v[ring][:, [2, 1]] - mitte
    w = np.degrees(np.arctan2(ab[:, 1], ab[:, 0])); o = np.argsort(w); r = np.linalg.norm(ab, axis=1)
    winkel = np.arange(360.) - 90
    radius = np.interp(winkel, np.concatenate([w[o] - 360, w[o], w[o] + 360]), np.tile(r[o], 3))
    radius = ndimage.gaussian_filter1d(ndimage.maximum_filter1d(radius, 21, mode="wrap"), 8, mode="wrap")
    return mitte, radius


def hinters_ohr(p, frei, kopf, zufall):
    """Gebundenes Haar läuft über den Ohransatz und dahinter herab, nie durch die Muschel."""
    def lage(q, mitte):
        ab = q[..., [2, 1]] - mitte
        return (np.degrees(np.arctan2(ab[..., 1], ab[..., 0])) + 90) % 360 - 90, np.linalg.norm(ab, axis=-1)
    zahl = 0
    for seite in (-1, 1):
        mitte, radius = ohr_umriss(kopf, seite)
        rand = lambda w: radius[np.clip(np.round(w + 90).astype(int), 0, 359)]
        for i in np.where(frei)[0]:
            fein = np.stack([np.interp(np.linspace(0, 31, 125), np.arange(32), p[i, :, k]) for k in range(3)], 1)
            w, r = lage(fein, mitte); neben = fein[:, 0] * seite > .035
            luft = .0025 + .009 * zufall.random() ** 1.4
            drin = np.where(neben & (r < rand(w) + luft))[0]
            drin = drin[drin >= 6]
            if not len(drin): continue
            a, b = drin[0], min(drin[-1] + 6, 124)
            von = max(w[a], zufall.uniform(78, 98)); bis = max(w[b] if w[b] > 90 else 215, von + 5)
            if w[a] < von: a = max(a - 32, 5)                       # von vorn: in flachem Zug auf die Oberkante zu
            bogen = np.linspace(von, bis, max(4, int((bis - von) / 6)))
            weit = rand(bogen) + luft
            neu = np.zeros((len(bogen), 3)); neu[:, 0] = np.linspace(fein[a, 0], fein[b, 0], len(bogen))
            neu[:, 2] = mitte[0] + weit * np.cos(np.radians(bogen)); neu[:, 1] = mitte[1] + weit * np.sin(np.radians(bogen))
            for _ in range(3):
                h, n, _ = kopf.hoehe(neu[None])
                neu[:, 0] += np.clip((.0018 - h[0]) * n[0, :, 0], -.004, .004)
            weg = np.concatenate([fein[:a + 1], neu, fein[b + 1:]])
            lauf = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(weg, axis=0), axis=1))]); s = np.linspace(0, lauf[-1], 125)
            weg = np.stack([np.interp(s, lauf, weg[:, k]) for k in range(3)], 1)
            for _ in range(20): weg[1:-1] = (weg[:-2] + 2 * weg[1:-1] + weg[2:]) / 4
            for _ in range(4):
                # Glätten zieht den Bogen nach innen: wieder auf den Rand setzen
                w, r = lage(weg, mitte); zu = (weg[:, 0] * seite > .035) & (w > 40) & (r < rand(w) + luft); zu[:5] = False
                f = np.where(zu, (rand(w) + luft) / np.maximum(r, 1e-6), 1)
                weg[:, 2] = mitte[0] + (weg[:, 2] - mitte[0]) * f; weg[:, 1] = mitte[1] + (weg[:, 1] - mitte[1]) * f
                weg[1:-1] = (weg[:-2] + 2 * weg[1:-1] + weg[2:]) / 4
            p[i, 2:] = weg[np.round(np.linspace(0, 124, 32)).astype(int)][2:]
            zahl += 1
        # Nahe am Ohr liegt das Haar flach an, sonst stößt es durch die Muschel
        h, n, _ = kopf.hoehe(p); w, r = lage(p, mitte)
        nah = weich(.016, .008, r - rand(w)) * (p[..., 0] * seite > .035) * weich(0, 5, np.arange(32))[None]
        p[frei] -= (n * (np.maximum(h - .0028, 0) * nah)[..., None])[frei]
    print("über das Ohr gelegt", zahl, flush=True)


def ansatz(alt, kopf, wurzeln, p, form):
    zufall = np.random.default_rng(zlib.crc32(form.encode()) ^ 77)
    rot = alt[..., 0]
    # Wuchsrichtung in Texeln: aus dem ersten Stück jeder Strähne über die Haut in die Textur, danach geglättet
    xy = np.clip((wurzeln * N - .5).round().astype(int), 0, N - 1)
    ri = p[:, 4] - p[:, 0]
    fluss = np.einsum("nij,nj->ni", kopf.jac[xy[:, 1], xy[:, 0]], ri)
    fluss /= np.linalg.norm(fluss, axis=1, keepdims=True) + 1e-9
    feld = np.zeros((N, N, 2)); gewicht = np.zeros((N, N))
    np.add.at(feld, (xy[:, 1], xy[:, 0]), fluss); np.add.at(gewicht, (xy[:, 1], xy[:, 0]), 1)
    summe = 0
    for s, g in ((3, 1), (9, .1), (30, .002)):
        summe = summe + g * np.stack([ndimage.gaussian_filter(feld[..., a], s) for a in (0, 1)], -1)
    fluss = summe / (np.linalg.norm(summe, axis=-1, keepdims=True) + 1e-12)
    y, x = np.mgrid[:N, :N].astype(float)

    def ziehen(bild, schritte, vor=True, rueck=True):
        """Verwischt ein Rauschen entlang des Wuchses: daraus werden Fasern."""
        aus, zahl = bild.copy(), 1
        for sinn in ([1] if vor else []) + ([-1] if rueck else []):
            px, py = x.copy(), y.copy()
            for _ in range(schritte):
                fx = ndimage.map_coordinates(fluss[..., 0], [py, px], order=1, mode="nearest"); fy = ndimage.map_coordinates(fluss[..., 1], [py, px], order=1, mode="nearest")
                px += fx * sinn; py += fy * sinn
                aus += ndimage.map_coordinates(bild, [py, px], order=1, mode="nearest"); zahl += 1
        return aus / zahl

    def rauschen(s):
        r = ndimage.gaussian_filter(zufall.normal(size=(N, N)), s, mode="wrap"); return r / r.std()
    fein, grob = ziehen(rauschen(.45), 9), ziehen(rauschen(2.2), 16)
    fein /= fein.std(); grob /= grob.std()
    gruen = np.clip(.46 + .15 * fein + .17 * grob, 0, 1)

    # Haaransatz: Die harte Kante der alten Maske läuft in einzelnen kurzen Haaren aus.
    deckt = (rot > .5).astype(float)
    abstand = ndimage.distance_transform_edt(deckt < .5)
    mm = np.linalg.norm(np.linalg.pinv(np.where(kopf.auf[..., None, None], kopf.jac, 1.)), axis=(-2, -1)) / 2 ** .5 * 1000
    abstand = abstand * np.clip(mm, .3, 3)                                            # in Millimetern
    abstand += 2.4 * ndimage.gaussian_filter(rauschen(5), 1) * (abstand > 0)          # keine gerade Linie
    haare = np.clip(.5 + .75 * ziehen(rauschen(.5), 7) / .19 * .5, 0, 1)
    weit = 11.
    saum = np.exp(-np.maximum(abstand, 0) / (weit * .42)) * (.35 + .65 * haare) * (1 - weich(weit * .8, weit * 1.9, abstand))
    innen = ndimage.distance_transform_edt(deckt > .5) * np.clip(mm, .3, 3)
    # Auch innen beginnt das Haar locker: über gut einen Zentimeter schimmert die Haut zwischen den Haaren durch, sonst liest man den Rand einer Kappe.
    innen = np.maximum(innen + 1.8 * rauschen(5), 0)
    dicht = 1 - (1 - weich(0, 10, innen)) * (.12 + .62 * (1 - haare))
    neu = np.where(deckt > .5, rot * dicht, np.maximum(rot, .62 * saum))
    # Von jeder Wurzel läuft ein gemaltes Haar ein Stück mit; die Deckung an der Wurzel selbst (Pflicht, siehe unten) stünde sonst als dunkler Punkt da
    punkte = np.zeros((N, N)); punkte[xy[:, 1], xy[:, 0]] = 1
    neu = np.maximum(neu, np.clip(ziehen(ndimage.gaussian_filter(punkte, .55), 9, vor=False) * 9, 0, .55) * ndimage.binary_dilation(kopf.auf, iterations=2))
    # Um die Wurzeln schließt sich die Deckung und läuft nach außen über gut einen Zentimeter in feinen Haaren aus; so sieht man weder Zacken noch eine Kante.
    fern = ndimage.distance_transform_edt(punkte < .5) * np.clip(mm, .3, 3)
    nah = np.exp(-(np.maximum(ndimage.gaussian_filter(np.minimum(fern, 40), 1) + .7 * rauschen(3), 0) / 6.5) ** 3) * (.99 - .20 * (1 - haare) * weich(3, 7, fern))      # dicht um jede Wurzel, damit ihr Punkt darin aufgeht
    fern = ndimage.gaussian_filter(np.minimum(fern, 40), 2.4) + .9 * rauschen(5)
    hauch = np.exp(-(np.maximum(fern - 3.5, 0) / 8) ** 1.2)
    neu = np.maximum(neu, nah * ndimage.binary_dilation(kopf.auf, iterations=2) * (1 if form not in GESCHOREN else 0))
    neu = np.maximum(neu, hauch * (.92 - (1 - hauch) * .55 * (1 - haare) - .16 * (1 - haare)) * ndimage.binary_dilation(kopf.auf, iterations=2) * (1 if form not in GESCHOREN else 0))
    if form == "m01":
        # Topfschnitt: Unter der Kante sind Schläfen und Nacken kurz geschoren, die Stoppeln laufen zum Ohr hin aus
        seite = np.nan_to_num(np.maximum(weich(.046, .060, np.abs(kopf.ort[..., 0])), weich(.02, -.01, kopf.ort[..., 2])))
        neu = np.maximum(neu, .46 * np.exp(-np.maximum(abstand, 0) / 15) * (.6 + .4 * haare) * ndimage.gaussian_filter(seite, 2) * (abstand < 45))
    if form == "m08": # Tonsur: der geschorene Kreis bleibt frei, nur ein Hauch Übergang
        neu = np.where(deckt > .5, neu, np.maximum(rot, .4 * saum))
    neu[~ndimage.binary_dilation(kopf.auf, iterations=3)] = rot[~ndimage.binary_dilation(kopf.auf, iterations=3)]
    # Jede Wurzel sitzt auf voller Deckung (HaarDecalTests); die vier Nachbartexel gehören dazu.
    q = np.floor(wurzeln * N - .5).astype(int)
    for dx in (0, 1):
        for dy in (0, 1): neu[np.clip(q[:, 1] + dy, 0, N - 1), np.clip(q[:, 0] + dx, 0, N - 1)] = 1
    # Am Rand ist das Haar fein und heller als im Schatten der Frisur
    dichte = ndimage.gaussian_filter(neu, 3)
    gruen = np.clip(gruen + .34 * (1 - weich(.55, .97, dichte)), 0, 1)
    return neu, gruen


def schatten(kopf, p):
    """Wie viel Himmel das Haar der Haut nimmt: weicher gemalter Schatten unter Pony, Schläfenhaar und im Nacken."""
    zelle = .004
    unten = np.minimum(p.reshape(-1, 3).min(0), kopf.v.min(0)) - .02
    mass = np.ceil((np.maximum(p.reshape(-1, 3).max(0), kopf.v.max(0)) + .02 - unten) / zelle).astype(int)
    a, b = p[:, :-1], p[:, 1:]
    lang = np.linalg.norm(b - a, axis=2)
    gitter = np.zeros(mass)
    for t in (.17, .5, .83):
        i = ((a + (b - a) * t - unten) / zelle).astype(int)
        np.add.at(gitter, tuple(i.reshape(-1, 3).T), (lang / 3).ravel())
    # Bandfläche je Rauminhalt: etwa 1,1 mm breites Band
    dichte = ndimage.gaussian_filter(gitter * .0011 / zelle ** 3, .7)
    ort, norm = kopf.punkte, kopf.punktnorm
    i = np.arange(72) + .5
    hoch, dreh = np.sqrt(i / 72), i * 2.399963
    kugel = np.stack([np.sqrt(1 - hoch ** 2) * np.cos(dreh), np.sqrt(1 - hoch ** 2) * np.sin(dreh), hoch], 1)       # kosinusgewichtet
    hilf = np.where(np.abs(norm[:, 1:2]) < .9, [[0, 1., 0]], [[1., 0, 0]])
    t1 = np.cross(norm, hilf); t1 /= np.linalg.norm(t1, axis=1, keepdims=True) + 1e-9
    t2 = np.cross(norm, t1)
    summe, gesamt = np.zeros(len(ort)), np.zeros(len(ort))
    for k in kugel:
        r = t1 * k[0] + t2 * k[1] + norm * k[2]
        g = .35 + np.maximum(0, r @ np.array([0, .5, .87]))                            # Licht kommt eher von oben vorn
        dicke = np.zeros(len(ort))
        for s in np.arange(.003, .062, .0045):
            q = ((ort + r * s - unten) / zelle).astype(int)
            ok = ((q >= 0) & (q < mass)).all(1)
            q = np.clip(q, 0, mass - 1)
            dicke += dichte[q[:, 0], q[:, 1], q[:, 2]] * ok * .0045
        summe += g * np.exp(-1.1 * dicke); gesamt += g
    bild = np.zeros((N, N)); bild[kopf.auf] = 1 - summe / gesamt
    maske = ndimage.gaussian_filter(kopf.auf.astype(float), 1.6)
    bild = ndimage.gaussian_filter(bild, 1.6) / np.maximum(maske, 1e-3) * (maske > .02)
    return np.clip(bild, 0, 1)


def runden(p):
    """Auf 0,03 mm genau; damit packt gzip die Strähnen ein Drittel kleiner. Die Wurzelpunkte bleiben, wie sie sind."""
    fein = p.copy(); fein[:, 2:, :3] = np.round(p[:, 2:, :3] * 32768) / 32768
    kurz = (np.linalg.norm(np.diff(p[..., :3], axis=1), axis=2).min(1) < .0001)       # Stoppeln brauchen mehr, sonst fallen Punkte zusammen
    fein[kurz] = p[kurz]
    return fein


def stufen(bild):
    """64 Stufen je Kanal und keine Fasern, wo kein Haar liegt: ein Drittel der Dateigröße."""
    bild = np.round(np.clip(bild, 0, 1) * 63) / 63
    bild[..., 1][bild[..., 0] < .01] = .5
    return bild


def main():
    w = argparse.ArgumentParser(); w.add_argument("formen", nargs="*"); w.add_argument("--ziel")
    w = w.parse_args()
    katalog = json.loads(git("game/daten/haar_frisuren.json")); physik = json.loads(git("game/daten/haar_physik.json"))
    koepfe = {}
    for gruppe, formen in katalog["formen"].items():
        for form in formen:
            if w.formen and form not in w.formen: continue
            if form == "m08" and not w.formen: continue      # Tonsur: malt und kämmt tonsur.py
            name, eintrag = next((k, e) for k, e in katalog["koepfe"].items() if form in e["unterkante"])
            ordner = eintrag["ordner"].replace("res://", "game/")
            for k, x in katalog["koepfe"].items():
                if form in x["unterkante"] and k not in koepfe: koepfe[k] = Kopf(gzip.decompress(git(x["ordner"].replace("res://", "game/") + x["skalp"] + ".gz")))
            kopf, alle = koepfe[name], [koepfe[k] for k, x in katalog["koepfe"].items() if form in x["unterkante"]]
            tfx = bytearray(gzip.decompress(git(ordner + form + ".tfx.gz")))
            n = struct.unpack_from("<i", tfx, 4)[0]
            roh = np.frombuffer(tfx, "<f4", n * 128, 160).reshape(n, 32, 4).copy()
            wurzeln = np.frombuffer(tfx, "<f4", n * 2, 160 + n * 512).reshape(n, 2).astype(float)
            vorlage = png_lesen(git(ordner + form + ".png"))
            if form in GESCHOREN: p, nr = roh[..., :3].astype(float), np.array([-1])
            else: p, nr = straehnen(form, roh[..., :3].astype(float), physik["formen"][form].get("ab_leitstraehne", n), kopf, wurzeln, vorlage[..., 0], alle)
            unten = min(e["unterkante"][form] for e in katalog["koepfe"].values() if form in e["unterkante"])
            p[..., 1] = np.maximum(p[..., 1], roh[..., 1].min() + np.linspace(0, .0004, 32))
            roh[..., :3] = p
            tfx[160:160 + n * 512] = runden(roh.astype("<f4")).tobytes()
            tfx[160 + n * 512:160 + n * 520] = wurzeln.astype("<f4").tobytes()
            rot, gruen = ansatz(vorlage, kopf, wurzeln, p, form)
            blau = schatten(kopf, p)
            if form in SCHEITEL:
                # Zurückgekämmtes Haar liegt an der Stirn an und wirft dort kaum Schatten; ein dunkler Saum zeichnete den Rand nach
                ort = np.nan_to_num(kopf.ort)
                blau = blau * (1 - .6 * ndimage.gaussian_filter(weich(.030, .055, ort[..., 2]) * weich(.050, .070, ort[..., 1]), 2))
            ziel = w.ziel or os.path.join(WURZEL, ordner)
            os.makedirs(ziel, exist_ok=True)
            png_schreiben(os.path.join(ziel, form + ".png"), stufen(np.stack([rot, gruen, blau], -1)))
            if form in GESCHOREN: continue
            puffer = io.BytesIO()
            with gzip.GzipFile(fileobj=puffer, mode="wb", mtime=0, compresslevel=9) as g: g.write(bytes(tfx))
            open(os.path.join(ziel, form + ".tfx.gz"), "wb").write(puffer.getvalue())
            print(form, name, "Strähnen", n, "Büschel", nr.max() + 1, "tiefster Punkt", round(p[..., 1].min(), 4), "Unterkante", unten, flush=True)
            if form == "m04":
                # Editorstufe: 1.568 Bänder, je Zelle der Kopfhaut gleichmäßig statt mit Lücken am Scheitel
                bits = np.zeros(n, bool); ordnung = []
                rest = cKDTree(p[:, [0, 6, 14]].reshape(n, -1)); weit = np.full(n, np.inf); i = 0
                for _ in range(1568):
                    ordnung.append(i); bits[i] = True
                    weit = np.minimum(weit, np.linalg.norm(rest.data - rest.data[i], axis=1)); weit[bits] = -1
                    i = int(weit.argmax())
                print("editor_lod", base64.b64encode(np.packbits(bits, bitorder="little").tobytes()).decode())


if __name__ == "__main__":
    main()
