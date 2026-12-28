"""Haltungen am echten Netz einstellen: Winkel aus dem Bauplan (skelett.START) werden so lange verschoben, bis die Haut berührt.

    python3.13 haltungen.py <ausgabe.json> [Namen, die neu gesucht werden]        (Python aus dem Blender-Ordner, braucht nur numpy)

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
TISCH = -34.8  # Tischebene der flachen Hand (z), so tief wie die beiden Handballen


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
        self.haut_je = {}  # (Finger, Glied) -> Dreiecke, für Punkte auch mitten auf der Fläche
        for (f, g), ids in self.glied.items():
            m = set(ids)
            self.haut_je[f, g] = np.array([q for q in n.f if sum(i in m for i in q) >= 2 and all(info[i].get("f") == f for i in q)])
        flach = [q for q in n.f if all(info[i].get("teil") in ("teller", "ballen", "innen", "ecke") for i in q)]
        self.innenhand = np.array(flach)
        self.rohr = {f: Rohr(f) for f in FINGER + "D"}
        self.hand = n.hand

    def beere(self, f):
        return [i for i, k in enumerate(self.n.info) if k.get("f") == f and k.get("ring") in ("ballen", "kuppe") and k["s"] in (3, 4, 5)]

    def haut(self, h):
        return self.fig.haltung(h)

    def punkte(self, v, f, glieder):
        t = v[np.concatenate([self.haut_je[f, g] for g in glieder])]
        return np.concatenate([v[[i for g in glieder for i in self.glied[f, g]]], t.mean(1), (t[:, 0] + t[:, 1]) / 2])

    def abstand(self, v, h, a, b, ga=(1, 2, 3), gb=(1, 2, 3)):
        """Kleinster Abstand zweier Finger (negativ = steckt drin), von beiden Seiten geprüft."""
        pa, pb = self.punkte(v, a, ga), self.punkte(v, b, gb)
        ra, rb = self.rohr[a].setze(h[a]), self.rohr[b].setze(h[b])
        return min(teilfeld(rb, pa, gb).min(), teilfeld(ra, pb, ga).min())

    def teller(self, v, f, g=(2, 3)):
        return self.hand.teller(v[[i for k in g for i in self.glied[f, k]]])

    def handpunkte(self, v):
        """Punkte auf Handteller, Ballen und Daumenhaut (Ecken, Kantenmitten, Flächenmitten)."""
        t = v[self.innenhand]
        return np.concatenate([t.mean(1), t.reshape(-1, 3), (t + np.roll(t, 1, 1)).reshape(-1, 3) / 2])

    def an_haut(self, v, h, f):
        """Endglied gegen den Handteller, auch gegen den vom Daumen mitbewegten Ballen."""
        q = self.handpunkte(v)
        return min(self.teller(v, f, (3,)).min(), teilfeld(self.rohr[f].setze(h[f]), q, (3,)).min())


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


def schliessen(k, h, folge, ziel, breite=(8, 8, 10, 4, 6), schon="", nah=True):
    """Finger nacheinander: Ziel erfüllen und am schon gesetzten Nachbarn anliegen."""
    fertig = list(schon)
    for f in folge:
        start = np.r_[h[f], np.zeros(5 - len(h[f]))]
        nb = [x for x in fertig if abs(FINGER.index(x) - FINGER.index(f)) == 1]

        def kosten(w):
            h[f] = tuple(w)
            v = k.haut(h)
            c = ziel(v, f, w)
            for x in nb:
                c += 1.2 * strafe(k.abstand(v, h, f, x, (1, 2, 3), (1, 2, 3)), -.2 if nah else 99, -.9)
            return c + (np.array([.05, .025, .02]) * np.abs(w - start)[:3]).sum() + .06 * np.abs(w[3:]).sum()
        w, c = suche(kosten, start, breite, fingergrenze(f))
        h[f] = tuple(float(round(x, 1)) for x in w)
        fertig.append(f)
        print(f"   {f} {h[f]} Rest {c:.2f}", flush=True)


def daumen(k, h, ziel, breite=(14, 22, 10, 25, 30), gegner=FINGER, runden=34, n=26, ab=-20):
    start = np.array(h["D"][:5], float)

    def kosten(w):
        h["D"] = tuple(w)
        v = k.haut(h)
        c = ziel(v, w)
        for x in gegner:
            d = k.abstand(v, h, "D", x, (2, 3), (1, 2, 3))
            c += 6 * max(0, -.9 - d)
        c += 4 * max(0, -.8 - k.hand.teller(v[k.glied["D", 3]]).min())
        return c + 4 * max(0, daumenwinkel(w) - 54) + .025 * np.abs(w - start).sum()
    w, c = suche(kosten, np.maximum(start, [-99, ab, -99, -99, -99]), breite, [DGRENZE[0], (ab, 38), *DGRENZE[2:]], runden=runden, n=n)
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


def rechne(n, nur=None, alt=None):
    """nur: Namen der Haltungen, die neu gesucht werden; die übrigen kommen aus alt."""
    k = Kontakt(n)
    alle = {x: {f: tuple(map(float, w)) for f, w in h.items()} for x, h in START.items()}
    if alt:
        alle.update({x: {f: tuple(w) for f, w in h.items()} for x, h in alt["haltungen"].items() if x not in nur})
    zus = {"Stab 40 mm": alt["stab"], "kuppen": alt.get("kuppen", {})} if alt else {}
    for name, schritt in SCHRITTE.items():
        if not nur or name in nur:
            print(name, flush=True)
            schritt(n, k, alle, zus)
    return alle, zus


SCHRITTE = {}


def schritt(name):
    def merke(f):
        SCHRITTE[name] = f
        return f
    return merke


@schritt("Ruhe")
def ruhe(n, k, alle, zus):
    h = alle["Ruhe"]
    print("   Luft", [round(k.abstand(k.haut(h), h, a, b), 1) for a, b in ("ZM", "MR", "RK")])


@schritt("Flach")
def flach(n, k, alle, zus):
    """Handballen und alle fünf Kuppen liegen auf einem Tisch."""
    h = alle["Flach"]
    liegt = lambda v, f: 2 * strafe(k.punkte(v, f, (3,))[:, 2].min() - TISCH, 0, -.4) + 3 * max(0, TISCH - .4 - k.punkte(v, f, (2,) if f == "D" else (1, 2))[:, 2].min())
    schliessen(k, h, "MZRK", lambda v, f, w: liegt(v, f) + .15 * abs(w[2] - .67 * w[1]), (12, 12, 8, 1, 1), nah=False)
    daumen(k, h, lambda v, w: liegt(v, "D") + 3 * max(0, TISCH - .4 - k.handpunkte(v)[:, 2].min()), (20, 24, 11, 30, 20))


@schritt("Faust")
def faust(n, k, alle, zus):
    h = alle["Faust"]

    def an_teller(v, f, w):
        return 1.5 * strafe(k.an_haut(v, h, f), -.2, -.7)
    h["D"] = (4.5, 23.9, -6.7, 48.4, 69.1)
    schliessen(k, h, "M", an_teller, (7, 6, 20, 0, 7))
    schliessen(k, h, "RK", an_teller, (7, 6, 14, 3, 7), "M")
    h["R"] = (*h["R"][:3], 0.0, h["R"][4])  # gebeugt ist keine Spreizung mehr möglich

    # Zeigefinger und Daumen gemeinsam: Der Daumen legt sich außen auf Zeige- und Mittelfinger, die Kuppe findet darunter Platz.
    s0 = np.array([78, 96, 58, 0, 3, 5, 26, -6, 46, 66], float)

    def beide(w):
        h["Z"], h["D"] = tuple(w[:5]), tuple(w[5:])
        v = k.haut(h)
        c = 3 * strafe(k.an_haut(v, h, "Z"), 0, -.7) + 1.2 * strafe(k.abstand(v, h, "Z", "M"), -.1, -.8)
        c += strafe(k.abstand(v, h, "D", "M", (3,), (2,)), .2, -.6) + strafe(k.abstand(v, h, "D", "Z", (2, 3), (2,)), .2, -.6)
        for x in "ZMR":
            c += 6 * max(0, -.6 - k.abstand(v, h, "D", x, (2, 3), (1, 2, 3)))
        c += 4 * max(0, -.6 - k.hand.teller(v[k.glied["D", 3]]).min()) + 4 * max(0, daumenwinkel(w[5:]) - 54)
        return c + .015 * np.abs(w - s0).sum()
    grenze = [(76, 80)] + fingergrenze("Z")[1:] + DGRENZE  # Grundgelenk der Faust in einer Reihe mit den Nachbarn
    w, c = suche(beide, s0, (2, 14, 22, 5, 6, 18, 14, 12, 35, 35), grenze, runden=110, n=48, saat=3)
    # Feinschliff: gleiche Suche ganz eng, jetzt ohne Selbstschnitt an der Daumenfalte
    from schnitte import Schnitte
    sch = Schnitte(n.f, n.info)

    def sauber(w):
        c = beide(w)
        return c + 5 * len(sch.sorten(k.haut(h))[0])
    w, c = suche(sauber, np.array(w), (1, 2, 3, 1.5, 2, 3, 4, 3, 5, 5), grenze, runden=12, n=20, saat=5)
    h["Z"], h["D"] = tuple(float(round(x, 1)) for x in w[:5]), tuple(float(round(x, 1)) for x in w[5:])
    print("   Z", h["Z"], "D", h["D"], f"Rest {c:.2f} Winkel {daumenwinkel(w[5:]):.0f}", flush=True)


@schritt("Zeigen")
def zeigen(n, k, alle, zus):
    h = alle["Zeigen"]
    for f, g in (("M", 0), ("R", 1), ("K", 2)):  # lockerer als in der Faust, zum kleinen Finger hin etwas mehr
        x = alle["Faust"][f]
        h[f] = (x[0] - 9 - 2 * g, x[1] - 10 - g, x[2] - 9 - g, 0.0 if f == "M" else x[3], x[4])
    schliessen(k, h, "MRK", lambda v, f, w: 0, (3, 3, 3, 1, 3))
    schliessen(k, h, "Z", lambda v, f, w: 0, (0, 0, 0, 0, 0))
    daumen(k, h, lambda v, w: strafe(k.abstand(v, h, "D", "M", (3,), (2,))), ab=8)


@schritt("Stab 40 mm")
def stab(n, k, alle, zus):
    h = alle["Stab 40 mm"]
    beste = None
    for y0, a0 in ((78, 8), (80, 10), (84, 10)):
        h = {f: tuple(map(float, w)) for f, w in START["Stab 40 mm"].items()}
        h["D"] = (6.0, 32.0, 6.0, 20.0, 20.0)
        v = k.haut(h)
        # Stab liegt im Handteller an: nur Höhe und Neigung suchen
        lage = lambda s: strafe(stabfeld(k.handpunkte(v), (y0, s[0], a0, s[1])).min(), 0, -.5) + .02 * abs(s[1])
        (z0, b0), _ = suche(lage, (-42, 0), (16, 8), [(-60, -28), (-8, 8)], runden=20)
        st = (y0, z0, a0, b0)

        def an_stab(v, f, w):
            return sum(strafe(stabfeld(k.punkte(v, f, (g,)), st).min(), .2, -.6) for g in (1, 2, 3))
        schliessen(k, h, "MZRK", an_stab, (14, 16, 18, 4, 6))

        def dstab(v, w):
            return 2 * strafe(stabfeld(k.punkte(v, "D", (3,)), st).min(), 0, -.6) \
                + strafe(stabfeld(k.punkte(v, "D", (2,)), st).min(), 1.5, -.6) + 5 * max(0, -.6 - stabfeld(k.handpunkte(v), st).min())
        daumen(k, h, dstab)
        v = k.haut(h)
        note = sum(an_stab(v, f, h[f]) for f in FINGER) + dstab(v, h["D"]) + .03 * sum(
            np.abs(np.array(h[f][:3]) - START["Stab 40 mm"][f][:3]).sum() for f in FINGER) + max(0, daumenwinkel(h["D"]) - 54) * 3
        print(f"   Stab {np.round(st, 1)} Note {note:.2f}", flush=True)
        if beste is None or note < beste[0]:
            beste = (note, h, st)
    alle["Stab 40 mm"] = beste[1]
    zus["Stab 40 mm"] = [float(round(x, 2)) for x in beste[2]]


@schritt("Schlüsselgriff")
def schluessel(n, k, alle, zus):
    h = alle["Schlüsselgriff"]
    schliessen(k, h, "MZRK", lambda v, f, w: 0, (6, 8, 8, 3, 6))
    bd = k.beere("D")
    seite = [i for i, x in enumerate(n.info) if x.get("f") == "Z" and x.get("s") == 2 and x.get("ring") in ("mg+", "mitte2", "eg-")]
    rd = lambda v: v[bd].mean(0)

    def an_seite(v, w):
        m = np.linalg.norm(rd(v) - v[seite].mean(0))
        return 2 * strafe(k.abstand(v, h, "D", "Z", (3,), (2,))) + .25 * max(0, m - 3)
    daumen(k, h, an_seite, ab=8)


@schritt("Spitzgriff")
def spitz(n, k, alle, zus):
    beere_auf_beere(k, alle["Spitzgriff"], "Z")


@schritt("Kuppen")
def kuppen(n, k, alle, zus):
    """Daumen wandert zu den Kuppen von Zeige-, Mittel- und Ringfinger (für den Film und als Probe der Gegenstellung)."""
    ruhe = {f: tuple(map(float, w)) for f, w in START["Ruhe"].items()}
    zus["kuppen"] = {"Kuppe Zeige": dict(alle["Spitzgriff"])}
    for f, name, d, w, mit in (("M", "Mittel", (13, 27, 5, 25, 10), (66, 48, 22), dict(R=(45, 40, 22))),
                               ("R", "Ring", (15, 27, 6, 40, 20), (72, 56, 28), dict(M=(50, 40, 22), K=(52, 42, 24)))):
        h = dict(ruhe) | {x: (*q, 0.0, 0.0) for x, q in mit.items()}
        h["D"], h[f] = tuple(map(float, d)), (*map(float, w), 0.0, 0.0)
        beere_auf_beere(k, h, f, spreiz=5)
        zus["kuppen"]["Kuppe " + name] = h


def beere_auf_beere(k, h, f, spreiz=0):
    bd, bz = k.beere("D"), k.beere(f)
    s0 = np.r_[h["D"], h[f][:3], 0, 0]
    andere = [x for x in FINGER if x != f and abs(FINGER.index(x) - FINGER.index(f)) == 1]

    def beeren(w):
        h["D"], h[f] = tuple(w[:5]), tuple(w[5:])
        v = k.haut(h)
        d = np.linalg.norm(v[bd].mean(0) - v[bz].mean(0))
        c = 2 * strafe(k.abstand(v, h, "D", f, (3,), (3,)), -.3, -.8) + .5 * max(0, d - 2)
        c += 5 * max(0, -.8 - k.abstand(v, h, "D", f, (2, 3), (1, 2))) + 2 * max(0, daumenwinkel(w[:5]) - 54.5)
        for x in andere:
            c += 5 * max(0, -.8 - k.abstand(v, h, "D", x, (2, 3), (1, 2, 3))) + 5 * max(0, -.8 - k.abstand(v, h, f, x))
        c += .3 * max(0, w[3] - 50)  # Daumengrundgelenk nicht bis an die Grenze, dort faltet sich die Haut am Ballen
        return c + .01 * np.abs(w - s0).sum()
    w, c = suche(beeren, s0, (14, 22, 10, 30, 35, 14, 20, 25, spreiz, spreiz),
                 DGRENZE + [(-25, 90), (0, 100), (0, 80), GRENZE[f], (-6, 6)], runden=70, n=40)
    h["D"], h[f] = tuple(round(float(x), 1) for x in w[:5]), tuple(round(float(x), 1) for x in w[5:])
    print("   ", f, h["D"], h[f], f"Rest {c:.2f} Winkel {daumenwinkel(w[:5]):.0f}", flush=True)


if __name__ == "__main__":
    ziel = next(a for a in sys.argv[1:] if a.endswith(".json"))
    nur = sys.argv[sys.argv.index(ziel) + 1:]
    alt = json.load(open(ziel)) if nur else None
    alle, zus = rechne(netz.baue(Hand()), nur, alt)
    json.dump(dict(haltungen=alle, stab=zus["Stab 40 mm"], kuppen=zus.get("kuppen", {})), open(ziel, "w"), ensure_ascii=False, indent=1)
