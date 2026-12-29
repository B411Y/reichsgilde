"""Haltung „Beten“ (Geistlicher im ahtnischen Dom) am Elbenkörper einstellen: Handflächen aneinander, Finger gestreckt, geschlossen, Finger auf Finger.

    python3.13 beten.py              (Python aus dem Blender-Ordner, braucht nur numpy)

Schreibt „Beten“ in haltungen.json und nennt Handgelenk und Fingerrichtung für Stadtansicht.Domahtnisch.cs. Danach ausgeben.py (nur die Haltungen).
Beide Hände sind Spiegelbilder, die Berührungsebene ist x = 0. Der Handballen ist dicker als die Finger: Darum steht der Handrücken KIPP Grad
schräg und die Finger sind so weit überstreckt, dass ihre Beugeseite auf derselben Ebene liegt wie der Ballen. Je Finger werden nacheinander
das Grundgelenk (Haut berührt die Ebene) und die Spreizung (Haut berührt den Nachbarn) durch Halbieren gesucht.
"""

import json
import os
import sys

HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HIER)
sys.dont_write_bytecode = True

import numpy as np

import skelett as S
import zweihand as Z

KOERPER = "e_m1"
KIPP = 14.0
ENDGELENK = -5.0  # Grenze aus dem Bauplan (c.3), Mittelgelenk ganz gestreckt
DAUMEN = (0.0, -20.0, -1.0, 0.2, 5.5)  # neben dem Zeigefinger, kleinster vorstehender Ballen
HOEHE, VOR = 1.385, 0.140  # Handgelenk im Raum der Figur, wie im Spiel
NEIGUNG = np.array([0.927, 0.3745]) / np.hypot(0.927, 0.3745)  # so lehnen die Finger nach vorn (oben, vorn)


class Dom(Z.Skelett):
    """Skelett mit den Händen in der Lage des Geistlichen (Rechnung wie DomBetendeArme, Achsen)."""

    def __init__(self):
        super().__init__(KOERPER, os.path.join(Z.FIG, "koerper", KOERPER + ".glb"))
        k = np.radians(KIPP)
        self.finger = np.array([-np.sin(k), np.cos(k) * NEIGUNG[0], np.cos(k) * NEIGUNG[1]])
        self.setze(0.0)

    def setze(self, x):
        self.fest = {}
        for seite, s in (("l", 1), ("r", -1)):
            y = self.finger * (s, 1, 1)
            quer = np.array([-1.0, 0, 0]) - y * -y[0]
            quer /= np.linalg.norm(quer)
            m = np.eye(4)
            m[:3, :3], m[:3, 3] = np.column_stack([quer, y, np.cross(quer, y)]), (s * x, HOEHE, VOR)
            self.fest["hand_" + seite] = m
            self.fest["lowerarm_" + seite] = m @ np.linalg.inv(self.ruhe["hand_" + seite]) @ self.ruhe["lowerarm_" + seite]  # bewegt nur den Handring

    def welt(self, name, spur=None, bild=None, merk=None):
        return self.fest[name] if name in getattr(self, "fest", {}) else super().welt(name, spur, bild, merk)


def drehungen(h):
    return [[*q[1:], q[0]] for q in S.drehungen(h)[1:]]


class Suche:
    def __init__(self):
        self.sk, self.h = Dom(), Z.Haende(KOERPER)
        h, w = self.h, self.h.w
        self.ecken, self.glied = {}, {}
        anteil = {}
        for f in "DZMRK":
            ix = [i for i, k in enumerate(Z.KNOCHEN) if k.startswith(S.NAMEN[f])]
            anteil[f] = w[:, ix].sum(1)
            k0, k1 = ((np.linalg.inv(h.lage(self.sk, "l")) @ self.sk.ruhe[f"{Z.KNOCHEN[i]}_l"][:, 3])[:3] for i in ix[:2])
            laengs = (h.grund - k0) @ (k1 - k0) / ((k1 - k0) @ (k1 - k0))
            self.ecken[f] = np.where((anteil[f] > .93) & ((laengs > .62) | (w[:, ix[0]] < .3)))[0]  # erst hinter der Schwimmhaut
            self.glied[f] = [np.where((anteil[f] > .93) & (w[:, [ix[g]] if g < 2 else ix[2:]].sum(1) > .5))[0] for g in range(3)]
        self.ballen = np.where((anteil["D"] < .75) & (np.max([anteil[f] for f in "ZMRK"], 0) < .5))[0]
        self.stellung = dict(Z=(-6.6, 0, ENDGELENK, -4.6), M=(-7.7, 0, ENDGELENK, 0), R=(-7.2, 0, ENDGELENK, 3), K=(-6.1, 0, ENDGELENK, 6), D=DAUMEN)

    def haut(self, seite="l"):
        return self.h.haut(self.sk, seite, None, finger=drehungen(self.stellung))

    def abstand(self, v, a, b):
        """Kleinster Abstand zweier Finger (m), negativ: steckt drin."""
        t = v[self.h.f]
        n = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0])
        je_ecke = np.zeros_like(v)
        for i in range(3):
            np.add.at(je_ecke, self.h.f[:, i], n)

        def punkte(f):
            wahl = np.isin(self.h.f, self.ecken[f]).all(1)
            p, q = np.vstack([v[self.ecken[f]], t[wahl].mean(1)]), np.vstack([je_ecke[self.ecken[f]], n[wahl]])
            return p, q / np.linalg.norm(q, axis=1)[:, None]
        aus, pa, pb = 9.0, punkte(a), punkte(b)
        for (p, _), (q, n) in ((pa, pb), (pb, pa)):
            d = ((p[:, None] - q[None]) ** 2).sum(2)
            i = d.argmin(1)
            weit, tief = np.sqrt(d.min(1)), ((p - q[i]) * n[i]).sum(1)
            aus = min(aus, np.where(tief < 0, np.maximum(tief, -weit), weit).min())
        return aus

    def finger(self, f, nachbar, ebene):
        def frei(gg, spreiz):
            self.stellung[f] = (gg, 0.0, ENDGELENK, spreiz)
            return self.haut()
        gg, s = self.stellung[f][0], self.stellung[f][3]
        for _ in range(2):
            gg = halbieren(lambda x: min(frei(x, s)[g, 0].min() for g in self.glied[f]) > ebene, -25, 12)
            if nachbar:
                z = -1 if f == "Z" else 1
                s = z * halbieren(lambda y: self.abstand(frei(gg, z * y), f, nachbar) > 0, -9, 12)
        self.stellung[f] = (round(gg - .005, 2), 0.0, ENDGELENK, round(s, 2))


def halbieren(frei, lo, hi):
    """Größter Wert, bei dem noch frei ist."""
    for _ in range(12):
        m = (lo + hi) / 2
        lo, hi = (m, hi) if frei(m) else (lo, m)
    return lo


if __name__ == "__main__":
    s = Suche()
    ebene = s.haut()[s.ballen, 0].min()
    for f, nachbar in (("M", None), ("Z", "M"), ("R", "M"), ("K", "R")):
        s.finger(f, nachbar, ebene)
        v = s.haut()
        print(f, s.stellung[f], "Luft zur Ebene je Glied (mm)", [round(float(v[g, 0].min() - ebene) * 1000, 1) for g in s.glied[f]], flush=True)
    x = round(float(-s.haut()[:, 0].min()) + 5e-5, 5)
    s.sk.setze(x)
    l, r = s.haut("l"), s.haut("r")
    anzahl, tiefe = Z.ineinander(s.h, l, r)
    print("Finger untereinander (mm)", [round(float(s.abstand(l, a, b)) * 1000, 2) for a, b in ("ZM", "MR", "RK")],
          "Haut in sich selbst:", int((Z.umlauf(l, l[s.h.flaechen("l", True)]) > 1.6).sum()), "Punkte")
    print("DomHandgelenk", (x, HOEHE, VOR), "DomFinger", [round(float(a), 4) for a in s.sk.finger])
    print(f"Hände ineinander: {anzahl} Punkte, {tiefe * 1000:.2f} mm; Breite beider Hände an den Mittelfingerknöcheln {2000 * l[s.glied['M'][0], 0].max():.0f} mm")
    pfad = os.path.join(HIER, "haltungen.json")
    d = json.load(open(pfad, encoding="utf-8"))
    d["haltungen"]["Beten"] = {f: [float(a) for a in (*s.stellung[f], 0.0)[:5]] for f in "ZMRKD"}
    json.dump(d, open(pfad, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
