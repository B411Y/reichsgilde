#!/usr/bin/env python3
"""Baut die Mönchstonsur m08: geschlossener Haarkranz rund um den Kopf, oben eine runde, klar begrenzte geschorene Platte,
Stirnhaar kurz und gerade geschnitten (römische Tonsur, wie auf Tafelbildern um 1400).

Aufruf:  python3 tools/modelle/tonsur.py [--ziel Ordner]
Schreibt m08.tfx.gz, m08.tfxbone.gz und m08.png (Büste, Editor) und karten/m08.karte.gz (Stadt, Räume). Braucht NumPy und SciPy.
Der natürliche Haaransatz kommt aus dem Kurzhaarschnitt m05.
"""
import argparse
import gzip
import os
import struct

import numpy as np
from scipy import ndimage
from scipy.spatial import cKDTree

from haar_ausarbeiten import N, WURZEL, Kopf, ansatz, png_lesen, png_schreiben, runden, schatten, sitzt, stufen, weich

FRISUREN = os.path.join(WURZEL, "game/assets/modelle/figuren/frisuren")
MITTE = np.array([0, .045, .010])
ABSTAND = .0027             # mittlerer Abstand der Wurzeln


def platte(p):
    """Abstand vom Rand der geschorenen Platte, innen positiv: von oben gesehen ein Kreis mit 11,4 cm Durchmesser um den Scheitel."""
    innen = .057 - np.hypot(p[..., 0], p[..., 2] - .010)
    return np.where(p[..., 1] > .075, innen, np.minimum(innen, -.02))


def saum(winkel):
    """Schnittkante des Kranzes: gerade über der Stirn, über das Ohr, rund in den Nacken (Grad ab Stirnmitte -> Höhe)."""
    return np.interp(np.abs(winkel), [0, 34, 52, 72, 95, 125, 180], [.0690, .0690, .0600, .0445, .0390, .0240, .0080])


def winkel(p):
    return np.degrees(np.arctan2(p[..., 0], p[..., 2] - MITTE[2]))


def packen(pfad, daten):
    with open(pfad, "wb") as f, gzip.GzipFile(filename="", mode="wb", fileobj=f, compresslevel=9, mtime=0) as g: g.write(daten)


def kaemmen(kopf, start, zufall):
    """Führt jede Strähne von der Wurzel über die Haut nach unten bis zur Schnittkante."""
    n, schritt, zahl = len(start), .001, 95
    weg = np.zeros((n, zahl, 3)); weg[:, 0] = start
    norm = np.zeros((n, zahl, 3))
    ort = start.copy(); wind = zufall.normal(0, .10, n)
    for j in range(zahl):
        d, i = kopf.baum.query(ort, k=6)
        g = 1 / (d + .0008); g /= g.sum(1)[:, None]
        nn = (kopf.punktnorm[i] * g[..., None]).sum(1); nn /= np.linalg.norm(nn, axis=1, keepdims=True)
        fuss = (kopf.punkte[i] * g[..., None]).sum(1)
        ort = ort - ((ort - fuss) * nn).sum(1)[:, None] * nn
        weg[:, j], norm[:, j] = ort, nn
        aussen = ort - MITTE; aussen[:, 1] = 0; aussen /= np.linalg.norm(aussen, axis=1, keepdims=True) + 1e-9
        ri = np.array([0, -1., 0]) + aussen * .9 + np.stack([aussen[:, 2], 0 * wind, -aussen[:, 0]], 1) * wind[:, None]
        ri -= (ri * nn).sum(1)[:, None] * nn
        # Wo der Schädel unter der Schnittkante zurückweicht (Stirnfransen, Nacken), hängt das Haar senkrecht weiter
        ort = ort + ri / (np.linalg.norm(ri, axis=1, keepdims=True) + 1e-9) * schritt
    return weg, norm


def straehnen(kopf, wurzeln_ort, zufall):
    weg, norm = kaemmen(kopf, wurzeln_ort, zufall)
    n = len(weg)
    ziel = saum(winkel(weg)) + (zufall.normal(0, .0011, n) - np.abs(zufall.normal(0, .0012, n)))[:, None] * -1
    unter = weg[..., 1] <= ziel
    ende = np.where(unter.any(1), unter.argmax(1), weg.shape[1] - 1).astype(float)
    kurz = zufall.uniform(5.5, 8.5, n)
    ende = np.maximum(ende, kurz)                             # unter der Schnittkante liegen nur Stoppeln
    p = np.zeros((n, 32, 3))
    lage = zufall.uniform(.45, 1, n)
    for i in range(n):
        s = np.linspace(0, ende[i], 32)
        a = np.arange(weg.shape[1])
        q = np.stack([np.interp(s, a, weg[i, :, k]) for k in range(3)], 1); m = np.stack([np.interp(s, a, norm[i, :, k]) for k in range(3)], 1)
        # Haar von weiter oben liegt außen: der Kranz bekommt Fülle, die Kante der Platte steht als sauberer Schnitt
        hoch = np.minimum(.0011 * s ** .55 + .00004 * s, .0092) * lage[i]
        hoch *= 1 - .20 * weich(.8, 1, s / ende[i]) * (ende[i] > 15)
        p[i] = q + m * hoch[:, None]
    return p


def wurzeln_setzen(kopf, kranz, zufall):
    auf = kopf.auf & kranz
    orte, y_x = kopf.ort[auf], np.argwhere(auf)
    uv = (y_x[:, ::-1] + .5) / N
    folge = zufall.permutation(len(orte)); baum = cKDTree(orte)
    frei = np.ones(len(orte), bool); wahl = []
    for i in folge:
        if not frei[i]: continue
        wahl.append(i); frei[baum.query_ball_point(orte[i], ABSTAND * .78)] = False
    return uv[wahl], orte[wahl]


def karten(kopf):
    """Stadtfassung: geschlossener Ring aus 28 Kappenkarten, darüber 28 Deckkarten und 56 schmale Strähnenkarten."""
    grad = np.linspace(180, -180, 29)                         # Nahtstelle hinten, wie die übrigen Karten
    def linie(w, unten, dick, zahl):
        """Von der Platte zur Schnittkante auf dem Meridian w."""
        d = kopf.punkte - MITTE
        r = np.stack([np.sin(np.radians(w)), 0, np.cos(np.radians(w))])
        quer = np.abs(d @ np.array([r[2], 0, -r[0]])); nah = (quer < .0035) & (d @ r > .012)
        q = kopf.punkte[nah]; m = kopf.punktnorm[nah]
        h = platte(q); y = np.linspace(0, 1, zahl)
        oben = q[np.abs(h).argmin()][1]
        aus = []
        for t in y:
            z = oben + (saum(w) + unten - oben) * t
            nahe = np.exp(-((q[:, 1] - z) / .003) ** 2) + 1e-9
            aus.append((q * nahe[:, None]).sum(0) / nahe.sum() + (m * nahe[:, None]).sum(0) / nahe.sum() * (dick * (.35 + .65 * min(t * 5, 1))))
        return np.array(aus)
    teile = []
    kanten = [linie(w, 0, .0045, 11) for w in grad]; kanten[-1] = kanten[0]
    for i in range(28): teile.append((128 | 11, np.stack([kanten[i], kanten[i + 1]], 1)))
    zufall = np.random.default_rng(5)
    for i in range(28):
        w = 180 - (i + .5) * 360 / 28
        teile.append((8, np.stack([linie(w + 8, -.002, .0064, 8), linie(w - 8, -.002, .0064, 8)], 1)))
    for i in range(56):
        w = 180 - (i + zufall.uniform(.2, .8)) * 360 / 56; b = zufall.uniform(3, 4.5); u = -zufall.uniform(.001, .005)
        a = np.stack([linie(w + b, u, .0076, 8), linie(w - b * .8, u, .0076, 8)], 1)
        mitte = a.mean(1, keepdims=True); eng = np.linspace(1, .55, 8)[:, None, None]
        teile.append((8, mitte + (a - mitte) * eng))
    roh = struct.pack("<i", len(teile))
    for typ, p in teile: roh += bytes([typ]) + np.round(p * 32000).astype("<i2").tobytes()
    return roh


def main():
    w = argparse.ArgumentParser(); w.add_argument("--ziel"); ziel = w.parse_args().ziel
    def lies(name): return gzip.decompress(open(os.path.join(FRISUREN, name), "rb").read())
    alle = [Kopf(lies(f"m/m_m{i}.bin.gz")) for i in (1, 2, 3, 4)]
    kopf, zufall = alle[0], np.random.default_rng(1400)
    haaransatz = png_lesen(open(os.path.join(FRISUREN, "m/m05.png"), "rb").read())[..., 0] > .5
    hoch = np.where(kopf.auf, platte(np.nan_to_num(kopf.ort)), 1)
    # Wurzeln nur auf sicherer Haut: die Naht der Textur und der ausgefranste Rand des Haaransatzes fallen weg
    kranz = ndimage.binary_erosion(haaransatz & kopf.auf, iterations=2) & (hoch < 0)
    uv, ort = wurzeln_setzen(kopf, kranz, zufall)
    gut = sitzt(uv, alle); uv, ort = uv[gut], ort[gut]
    p = straehnen(kopf, ort, zufall)
    n = len(p)
    assert n <= 8192 and np.isfinite(p).all()
    # Wurzel genau auf die Haut, wie sie das Spiel aus den Hautkoordinaten rechnet
    p[:, 0] = ort
    vier = np.concatenate([p, np.ones((n, 32, 1))], 2); vier[:, :2, 3] = 0
    alt = lies("m/m08.tfx.gz")
    kopfzeile = bytearray(alt[:160]); struct.pack_into("<i", kopfzeile, 4, n); struct.pack_into("<i", kopfzeile, 16, 160 + n * 512)
    tfx = bytes(kopfzeile) + runden(vier.astype("<f4")).tobytes() + uv.astype("<f4").tobytes()
    knochen = lies("m/m08.tfxbone.gz")[:20] + struct.pack("<i", n) + b"".join(struct.pack("<iif6i", i, 0, 1, 0, 0, 0, 0, 0, 0) for i in range(n))

    maske = np.stack([(haaransatz & (hoch < 0)).astype(float)] * 3, -1)
    rot, gruen = ansatz(maske, kopf, uv, p, "m08")
    mm = np.linalg.norm(np.linalg.pinv(np.where(kopf.auf[..., None, None], kopf.jac, 1.)), axis=(-2, -1)) / 2 ** .5 * 1000
    rand = weich(-12, -6, hoch * 1000) * haaransatz * kopf.auf             # am Plattenrand steht das Haar sofort dicht
    rot = np.maximum(rot, .96 * rand * (hoch < 0))
    kahl = haaransatz & (hoch >= 0)
    stoppeln = .075 * np.clip(.5 + ndimage.gaussian_filter(zufall.normal(size=(N, N)), .7) * 2.4, 0, 1)
    rot = np.where(kahl, np.maximum(stoppeln, .9 * (1 - weich(0, 1.3, hoch * 1000))), rot)
    blau = schatten(kopf, p)
    blau = np.where(kahl, blau * (1 - .6 * weich(0, 4, hoch * 1000)), blau)     # nur ein schmaler Schatten auf der Platte
    ziel_m, ziel_k = (ziel, ziel) if ziel else (os.path.join(FRISUREN, "m"), os.path.join(FRISUREN, "karten"))
    os.makedirs(ziel_m, exist_ok=True)
    png_schreiben(os.path.join(ziel_m, "m08.png"), stufen(np.stack([rot, gruen, blau], -1)))
    packen(os.path.join(ziel_m, "m08.tfx.gz"), tfx); packen(os.path.join(ziel_m, "m08.tfxbone.gz"), knochen)
    packen(os.path.join(ziel_k, "m08.karte.gz"), karten(kopf))
    lang = np.linalg.norm(np.diff(p, axis=1), axis=2).sum(1) * 1000
    print("Strähnen", n, "Länge mm", np.percentile(lang, [2, 50, 98]).round(), "tiefster Punkt", p[..., 1].min().round(4))


if __name__ == "__main__":
    main()
