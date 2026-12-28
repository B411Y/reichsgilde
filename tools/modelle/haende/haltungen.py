"""Haltungen am echten Netz einstellen: Winkel aus dem Bauplan (skelett.START) werden so lange verschoben, bis die Haut berührt.

    python3.13 haltungen.py <ausgabe.json>        (Python aus dem Blender-Ordner, braucht nur numpy)

Regel aus dem Plan: Kontakt schlägt Zahl. Gerechnet wird mit den Hautpunkten des verformten Netzes gegen die Rohrform der anderen
Finger, gegen den Handteller und gegen den Stab. Die Grenzen je Gelenk (Bauplan c.3) werden nie verlassen.
"""

import json
import sys

import numpy as np

import netz
from form import FINGER, GLIED, Hand, Rohr
from skelett import START, Figur, daumenwinkel

GRENZE = dict(Z=(-10, 10), M=(-10, 10), R=(-15, 5), K=(-25, 5))  # Spreizung
STAB_R = 20.0


def suche(f, start, breite, grenzen, runden=26, n=22, saat=1):
    """Kleine Zufallssuche (Differential Evolution) um den Startwert."""
    g = np.random.default_rng(saat)
    start, breite = np.array(start, float), np.array(breite, float)
    lo = np.maximum(start - breite, [a for a, _ in grenzen])
    hi = np.minimum(start + breite, [b for _, b in grenzen])
    u = np.vstack([np.clip(start, lo, hi), lo + g.random((n - 1, len(start))) * (hi - lo)])
    w = np.array([f(x) for x in u])
    for _ in range(runden):
        for i in range(n):
            a, b = u[g.integers(n, size=2)]
            v = np.where(g.random(len(start)) < .85, .5 * u[w.argmin()] + .5 * u[i] + .7 * (a - b), u[i])
            v = np.clip(v, lo, hi)
            q = f(v)
            if q < w[i]:
                u[i], w[i] = v, q
    return u[w.argmin()], w.min()


class Kontakt:
    def __init__(self, n):
        self.n, self.fig = n, Figur(n)
        info = n.info
        self.glied = {}  # (Finger, Glied 1..3) -> Hautpunkte, ohne Wurzelring
        for f in FINGER + "D":
            fuge = np.cumsum(GLIED[f] if f != "D" else (46, 31, 23))
            for g in (1, 2, 3):
                a = 0 if g == 1 else fuge[g - 2]
                b = 999 if g == 3 else fuge[g - 1]
                self.glied[f, g] = [i for i, k in enumerate(info) if k.get("f") == f and "u" in k and a + 1 <= k["u"] < b
                                    and k.get("ring") not in ("netz", "gg-", "gg", "gg+")]
        self.rohr = {f: Rohr(f) for f in FINGER + "D"}
        self.hand = n.hand

    def beere(self, f):
        return [i for i, k in enumerate(self.n.info) if k.get("f") == f and k.get("ring") in ("ballen", "kuppe") and k["s"] in (3, 4, 5)]

    def haut(self, h):
        return self.fig.haltung(h)

    def abstand(self, v, h, a, b, ga=(1, 2, 3), gb=(1, 2, 3)):
        """Kleinster Abstand zweier Finger (negativ = steckt drin), von beiden Seiten geprüft."""
        ia = [i for g in ga for i in self.glied[a, g]]
        ib = [i for g in gb for i in self.glied[b, g]]
        ra, rb = self.rohr[a].setze(h[a]), self.rohr[b].setze(h[b])
        return min(teilfeld(rb, v[ia], gb).min(), teilfeld(ra, v[ib], ga).min())

    def teller(self, v, f, g=(2, 3)):
        return self.hand.teller(v[[i for k in g for i in self.glied[f, k]]])


def teilfeld(r, q, glieder):
    if tuple(glieder) == (1, 2, 3) or r.f == "D" and tuple(glieder) == (2, 3):
        return r.feld(q)
    p, alt = r.ps, None
    aus = np.full(len(q), 1e9)
    for g in glieder:  # nur ein Glied: alle anderen weit wegschieben
        ps = [x + 1e4 if i != g - 1 else x for i, x in enumerate(p[:3])] + [p[3]]
        r.ps = ps
        aus = np.minimum(aus, r.feld(q))
    r.ps = p
    return aus


def strafe(d, soll=-.3, tief=-.8):
    """Null bei leichter Berührung, steigt mit Lücke und stark mit Durchdringung."""
    return max(0, d - soll) + 6 * max(0, tief - d)


def fingergrenze(f, dreh=6):
    return [(-25, 90), (0, 100), (-5, 80), GRENZE[f], (-dreh, dreh)]


DGRENZE = [(-33, 15), (-20, 38), (-11, 6), (-10, 60), (-15, 85)]


def schliessen(k, h, folge, ziel, breite=(8, 8, 10, 4, 6)):
    """Finger nacheinander: Ziel erfüllen und am schon gesetzten Nachbarn anliegen."""
    fertig = []
    for f in folge:
        start = np.r_[h[f], np.zeros(5 - len(h[f]))]
        nb = [x for x in fertig if abs(FINGER.index(x) - FINGER.index(f)) == 1]

        def kosten(w):
            h[f] = tuple(w)
            v = k.haut(h)
            c = ziel(v, f, w)
            for x in nb:
                c += 1.2 * strafe(k.abstand(v, h, f, x, (1, 2, 3), (1, 2, 3)), -.2, -.9)
            return c + (np.array([.05, .025, .02]) * np.abs(w - start)[:3]).sum() + .06 * np.abs(w[3:]).sum()
        w, c = suche(kosten, start, breite, fingergrenze(f))
        h[f] = tuple(float(round(x, 1)) for x in w)
        fertig.append(f)
        print(f"   {f} {h[f]} Rest {c:.2f}", flush=True)


def daumen(k, h, ziel, breite=(14, 22, 10, 25, 30), gegner=FINGER, runden=34):
    start = np.array(h["D"][:5], float)

    def kosten(w):
        h["D"] = tuple(w)
        v = k.haut(h)
        c = ziel(v, w)
        for x in gegner:
            d = k.abstand(v, h, "D", x, (2, 3), (1, 2, 3))
            c += 6 * max(0, -.9 - d)
        c += 4 * max(0, -.8 - k.hand.teller(v[k.glied["D", 3]]).min())
        return c + 2 * max(0, daumenwinkel(w) - 55) + .012 * np.abs(w - start).sum()
    w, c = suche(kosten, start, breite, DGRENZE, runden=runden, n=26)
    h["D"] = tuple(float(round(x, 1)) for x in w)
    print(f"   D {h['D']} Rest {c:.2f} Winkel {daumenwinkel(w):.0f}", flush=True)


def stabfeld(q, stab):
    """stab: y, z der Achse bei x = -10, Schräge in der Handebene, Schräge zur Hand (Grad)."""
    p, d = stabachse(stab)
    r = q - p
    return np.linalg.norm(r - np.outer(r @ d, d), axis=1) - STAB_R


def stabachse(stab):
    y, z, a, b = stab
    d = np.array([1, np.tan(np.radians(a)), np.tan(np.radians(b))])
    return np.array([-10, y, z]), d / np.linalg.norm(d)


def rechne(n):
    k = Kontakt(n)
    alle = {x: {f: tuple(map(float, w)) for f, w in h.items()} for x, h in START.items()}
    zus = {}

    print("Ruhe", flush=True)
    h = alle["Ruhe"]
    print("   Luft", [round(k.abstand(k.haut(h), h, a, b), 1) for a, b in ("ZM", "MR", "RK")])

    print("Faust", flush=True)
    h = alle["Faust"]

    def an_teller(v, f, w):
        return 1.5 * strafe(k.teller(v, f, (3,)).min(), -.2, -.8)
    schliessen(k, h, "MZRK", an_teller, (7, 6, 14, 3, 7))

    def auf_zwei(v, w):
        return (strafe(k.abstand(v, h, "D", "M", (3,), (2,))) + strafe(k.abstand(v, h, "D", "Z", (2, 3), (2,))))
    daumen(k, h, auf_zwei)

    print("Zeigen", flush=True)
    h = alle["Zeigen"]
    for f in "MRK":
        h[f] = alle["Faust"][f]
    schliessen(k, h, "Z", lambda v, f, w: 0, (0, 0, 0, 0, 0))
    daumen(k, h, lambda v, w: strafe(k.abstand(v, h, "D", "M", (3,), (2,))))

    print("Stab 40 mm", flush=True)
    h = alle["Stab 40 mm"]
    ri = [i for i, x in enumerate(n.info) if x.get("teil") == "teller"]
    beste = None
    for y0, a0 in ((62, 4), (67, 6), (72, 8)):
        h = {f: tuple(map(float, w)) for f, w in START["Stab 40 mm"].items()}
        v = k.haut(h)
        # Stab liegt im Handteller an: nur Höhe und Neigung suchen
        lage = lambda s: strafe(stabfeld(v[ri], (y0, s[0], a0, s[1])).min(), -.2, -.6) - .02 * s[0] * 0 + .02 * abs(s[1])
        (z0, b0), _ = suche(lage, (-42, 0), (16, 8), [(-60, -28), (-8, 8)], runden=20)
        st = (y0, z0, a0, b0)
        rest = {}

        def an_stab(v, f, w):
            c = sum(strafe(stabfeld(v[k.glied[f, g]], st).min(), .2, -.6) for g in (1, 2, 3))
            rest[f] = c
            return c
        schliessen(k, h, "MZRK", an_stab, (14, 16, 18, 4, 6))
        d = [0]

        def dstab(v, w):
            return 2 * strafe(stabfeld(v[k.glied["D", 3]], st).min(), 0, -.6) + strafe(stabfeld(v[k.glied["D", 2]], st).min(), 1.5, -.6)
        daumen(k, h, dstab)
        v = k.haut(h)
        note = sum(an_stab(v, f, h[f]) for f in FINGER) + dstab(v, h["D"]) + .03 * sum(
            np.abs(np.array(h[f][:3]) - START["Stab 40 mm"][f][:3]).sum() for f in FINGER) + max(0, daumenwinkel(h["D"]) - 55) * 3
        print(f"   Stab {np.round(st, 1)} Note {note:.2f}", flush=True)
        if beste is None or note < beste[0]:
            beste = (note, h, st)
    alle["Stab 40 mm"] = beste[1]
    zus["Stab 40 mm"] = [float(round(x, 2)) for x in beste[2]]

    print("Schlüsselgriff", flush=True)
    h = alle["Schlüsselgriff"]
    schliessen(k, h, "MZRK", lambda v, f, w: 0, (6, 8, 8, 3, 6))
    bd = k.beere("D")
    seite = [i for i, x in enumerate(n.info) if x.get("f") == "Z" and x.get("s") == 2 and x.get("ring") in ("mg+", "mitte2", "eg-")]
    rd = lambda v: v[bd].mean(0)

    def an_seite(v, w):
        m = np.linalg.norm(rd(v) - v[seite].mean(0))
        return 2 * strafe(k.abstand(v, h, "D", "Z", (3,), (2,))) + .25 * max(0, m - 3)
    daumen(k, h, an_seite)

    print("Spitzgriff", flush=True)
    h = alle["Spitzgriff"]
    bz = k.beere("Z")
    s0 = np.r_[h["D"], h["Z"][:3]]

    def beeren(w):
        h["D"], h["Z"] = tuple(w[:5]), (*w[5:], 0.0, 0.0)
        v = k.haut(h)
        d = np.linalg.norm(v[bd].mean(0) - v[bz].mean(0))
        dm = k.abstand(v, h, "D", "M", (2, 3), (1, 2, 3))
        return (2 * strafe(k.abstand(v, h, "D", "Z", (3,), (3,)), -.3, -.8) + .5 * max(0, d - 2) + 5 * max(0, -.8 - k.abstand(v, h, "D", "Z", (2, 3), (1, 2)))
                + 5 * max(0, -.8 - dm) + 2 * max(0, daumenwinkel(w[:5]) - 55) + .01 * np.abs(w - s0).sum())
    w, c = suche(beeren, s0, (14, 22, 10, 30, 35, 14, 16, 25), DGRENZE + [(-25, 90), (0, 100), (0, 80)], runden=70, n=36)
    h["D"], h["Z"] = tuple(round(float(x), 1) for x in w[:5]), tuple(round(float(x), 1) for x in w[5:]) + (0.0, 0.0)
    print("   ", h["D"], h["Z"], f"Rest {c:.2f}", flush=True)
    return alle, zus


if __name__ == "__main__":
    alle, zus = rechne(netz.baue(Hand()))
    json.dump(dict(haltungen=alle, stab=zus["Stab 40 mm"]), open(sys.argv[-1], "w"), ensure_ascii=False, indent=1)
