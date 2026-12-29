"""Spielnetz der linken Hand: Kantenringe je Finger, Handteller in Reihen, Daumen als eigener Ringstapel, fünf Nägel.

Alle Punkte liegen auf der Oberfläche aus form.py. Rückgabe von baue(): Netz mit Punkten, Flächen (Vierecke und Dreiecke),
Beschreibung je Punkt (Finger, Ring, Seite, Ort u auf der Achse) und den Punktlisten für die Prüfungen.
"""

import numpy as np

from form import FINGER, GG, GLIED, DAUMEN, NAGEL, Hand

WINKEL = [0, 46, 90, 135, 180, 225, 270, 314]  # Seite 0 = Rücken, 2 = Daumenseite, 4 = innen, 6 = Kleinfingerseite
OBEN = (6, 6.5, 7, 7.5, 0, .5, 1, 1.5, 2)  # Seiten über den Rücken
KNOECHELRINGE = ("mg-", "mg", "mg+")
RUND = ("ballen", "beere", "kuppe", "spitze")
SATTEL = .5  # so weit liegt die Mitte der Schwimmhaut hinter den Fingerseiten (mm)
HAUTINNEN = dict(Z=15, M=13, R=10.5)  # Schwimmhaut auf der Handtellerseite: mm vor den Grundgelenken
RANDSPIEL = 2.7                                # die Kuppe steht so weit vor dem freien Nagelrand
RAND = [0, 1, 2, 3, 4, 3, 2, 1]                # Zuordnung zu (Rücken, Rückenkante, Seite, Innenkante, innen)


class Netz:
    def __init__(self):
        self.v, self.f, self.info = [], [], []
        self.nagel = {}   # Finger -> Punkte der Nagelplatte
        self.ring = {}    # (Finger, Name) -> acht Punkte
        self.naht = []

    def p(self, ort, **info):
        self.v.append(np.asarray(ort, float))
        self.info.append(info)
        return len(self.v) - 1

    def flaeche(self, *i):
        i = [k for n, k in enumerate(i) if k != i[n - 1]]
        if len(i) > 2:
            self.f.append(tuple(i))

    def band(self, a, b, zu=False):
        """Fläche zwischen zwei Punktreihen, auch mit verschiedener Anzahl."""
        if len(a) == 17 and len(b) == 14:  # Knöchelreihen: die drei Mittelspalten laufen aus
            j = 0
            for i in range(16):
                if i in (3, 7, 11):    # Finger -> Mitte
                    self.flaeche(a[i], a[i + 1], b[j])
                elif i in (4, 8, 12):  # Mitte -> nächster Finger
                    self.flaeche(a[i], b[j + 1], b[j])
                    self.flaeche(a[i], a[i + 1], b[j + 1])
                    j += 1
                else:
                    self.flaeche(a[i], a[i + 1], b[j + 1], b[j])
                    j += 1
            return
        if zu:
            a, b = list(a) + [a[0]], list(b) + [b[0]]
        if len(a) == len(b):
            for i in range(len(a) - 1):
                self.flaeche(a[i], a[i + 1], b[i + 1], b[i])
            return

        def lauf(r):
            q = np.array([self.v[k] for k in r])
            s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))]
            return s / s[-1]
        sa, sb = lauf(a), lauf(b)
        i = j = 0
        while i < len(a) - 1 or j < len(b) - 1:
            geht_a, geht_b = i < len(a) - 1, j < len(b) - 1
            if geht_a and geht_b and abs(sa[i + 1] - sb[j + 1]) < .5 * min(sa[i + 1] - sa[i], sb[j + 1] - sb[j]):
                self.flaeche(a[i], a[i + 1], b[j + 1], b[j])
                i, j = i + 1, j + 1
            elif geht_a and (not geht_b or sa[i + 1] < sb[j + 1]):
                self.flaeche(a[i], a[i + 1], b[j])
                i += 1
            else:
                self.flaeche(a[i], b[j + 1], b[j])
                j += 1


def ringorte(f):
    """Ort u je Ring für (Rücken, Rückenkante, Seite, Innenkante, innen)."""
    if f == "D":
        m, p, e = DAUMEN
        q, l = m + p, m + p + e + 4
        r = [("gg-", (m - 7, m - 7, m - 3, m + 4, m + 9, m + 9, m + 5, m - 5)), ("gg", (m, m, m + 2, m + 7.5, m + 12, m + 12, m + 8.5, m + 1.5)),
             ("gg+", (m + 7, m + 6.5, m + 7, m + 11, m + 15, m + 15, m + 12, m + 8)),
             ("mitte1", (m + 15.5,) * 3 + (m + 16.5, m + 18.5, m + 18.5, m + 17, m + 15.5)), ("eg-", (q - 6.5, q - 6.5, q - 7, q - 10, q - 10.5))]
        eg = [("eg", (q, q, q - 1, q - 4.5, q - 4.5)), ("eg+", (q + 6, q + 5.5, q + 4.5, q + 1, q + .5))]
    else:
        p, g, e = GLIED[f]
        q, l = p + g, p + g + e + 4
        seite = dict(Z=20.5, M=20.8, R=20.5, K=18.3)[f]  # erster freier Ring bei 45 bis 55 % des Grundglieds
        r = [("netz", (12, 13.5, seite, seite - (.8 if f == "K" else 2), 17 if f != "K" else 16.5)), ("mitte1", (.63 * p, .63 * p, .66 * p, .64 * p, .63 * p)),
             ("mg-", (p - 6.5, p - 6.3, p - 6, p - 7.3, p - 7.5)), ("mgv", (p - 3.1, p - 3, p - 3)), ("mg", (p, p, p - .5, p - 2.5, p - 2.5)),
             ("mgn", (p + 3.1, p + 3, p + 2.5)), ("mg+", (p + 6.2, p + 6, p + 5.5, p + 2.6, p + 2.4)),
             ("mitte2", (p + .53 * g, p + .53 * g, p + .5 * g, p + (g - 8.9) / 2, p + (g - 8.9) / 2)),
             ("eg-", (q - 5.5, q - 5.5, q - 6, q - 11, q - 11.3))]
        eg = [("eg", (q, q, q - 1.5, q - 7.5, q - 7.5)), ("eg+", (q + 3.8, q + 3.8, q + 3, q - 3, q - 3.5))]
    w = l - RANDSPIEL - NAGEL[f][1]  # Nagelwurzel
    k = [("wurzel", (w, w + .3, (w + q + 3) / 2 + 1, q + 4, q + 4)), ("ballen", (l - 8, l - 8.5, l - 8.5, l - 8.8, l - 8.8)),
         ("beere", (l - 5, l - 5, l - 5.2, l - 5.4, l - 5.4)), ("kuppe", (l - 3.0, l - 3.0, l - 2.7, l - 2.6, l - 2.5)), ("spitze", (l - .8,) * 5)]
    return r + eg + k, l


def _frei(h, rohr, s):
    """Erster Ort am Daumen, an dem diese Seite nicht mehr in der Haut zum Zeigefinger steckt."""
    for u in np.arange(DAUMEN[0] - 6, DAUMEN[0] + 20, 1.0):
        a, _ = rohr.achse(u)
        d = rohr.punkt(u, WINKEL[s]) - a
        if h.feld(a + d * 1.16, ("D",))[0] > 0:
            return u
    return u


def stapel(n, h, f):
    """Ringe eines Fingers ab dem ersten freien Ring, dazu Nagel und Kappe. Gibt den ersten Ring zurück."""
    rohr = h.rohr[f]
    ringe, l = ringorte(f)
    vorher = davor = rund = letzte = None

    def punkt(name, us, s):
        """Hautpunkt an Seite s; halbe Zahlen liegen mitten zwischen zwei Seiten."""
        a, b = int(s), int(np.ceil(s)) % 8
        u = (us[RAND[a]] + us[RAND[b]]) / 2
        w = WINKEL[a] if a == b else (WINKEL[a] + (WINKEL[b] or 360)) / 2
        return n.p(rohr.punkt(u, w), f=f, ring=name, s=s, u=u)
    frei = {s: _frei(h, rohr, s) for s in (3, 4, 5)} if f == "D" else {}
    for nr, (name, us) in enumerate(ringe):
        ids = []
        if len(us) == 3:  # Zusatzreihe nur über den Rücken und die Seiten
            reihe = [punkt(name, us, s) for s in OBEN]
            n.ring[f, name] = reihe
            n.band([rund[s] for s in OBEN] if rund else [davor[s] for s in OBEN], reihe)
            davor, rund = rund or davor, None
            letzte = reihe
            continue
        for s, phi in enumerate(WINKEL):
            u = us[s] if len(us) == 8 else us[RAND[s]]
            if s in frei:
                u = max(u, frei[s] - 2 + 3.2 * nr)  # erst dort, wo der Daumen aus der Falte frei wird
            q = rohr.punkt(u, phi)
            if name in ("netz", "mitte1", "gg-", "gg", "gg+") and not (f != "D" and s in (2, 3, 5, 6)):
                a, r = rohr.achse(u)
                try:
                    d = q - a
                    q2 = h.strahl(a, d, nur=(f,), weit=30)
                    if np.linalg.norm(q2 - q) < (12 if f == "D" else 7):
                        q = q2
                except ValueError:
                    pass
            ids.append(n.p(q, f=f, ring=name, s=s, u=u))
        if name in KNOECHELRINGE:  # am Rücken des Mittelgelenks doppelt so viele Seiten: runder Knöchel im Umriss
            rund = {s: ids[s] if isinstance(s, int) else punkt(name, us, s) for s in OBEN[4:] + (3, 4, 5) + OBEN[:4]}
            voll = list(rund.values())
        elif name in RUND:  # an der Kuppe innen doppelt so viele Seiten, damit der Umriss rund ist
            voll = ids[:2]
            for s in range(2, 6):
                voll += [ids[s], punkt(name, us, s + .5)]
            voll += ids[6:]
        else:
            voll = ids
        n.ring[f, name] = ids
        if vorher:
            innen = lambda r: r[2:-1]  # Seite über innen zur Seite
            if name in ("wurzel", "ballen", "beere", "kuppe"):
                n.band(innen(vorher), innen(voll))  # der Rücken gehört dem Nagel
            elif davor:
                n.band(letzte, [rund[s] for s in OBEN])
                n.band([letzte[-1]] + [davor[s] for s in (3, 4, 5)] + [letzte[0]], [rund[s] for s in (2, 3, 4, 5, 6)])
                n.flaeche(davor[2], davor[3], letzte[-1])
                n.flaeche(davor[5], davor[6], letzte[0])
                davor = None
            else:
                n.band(vorher, voll, zu=True)
        else:
            erster = ids
        vorher = voll
    kappe = n.p(rohr.punkt(l - 1e-3, 0), f=f, ring="kappe", s=0, u=l)
    for s in range(len(vorher)):
        n.flaeche(vorher[s], vorher[(s + 1) % len(vorher)], kappe)
    nagel(n, rohr, f, l)
    return erster


# Umriss der Nagelplatte, rechte Hälfte: (Breite, Anteil der Länge); hinten rund, vorn flacher Bogen
UMRISS = [(.46, .035), (.83, .15), (.985, .36), (1.0, .62), (.94, .86), (.56, .965)]


def nagel(n, rohr, f, l):
    """Gewölbte Platte in einem Falz: Hautwall (14 Punkte), Plattenrand (14), innerer Ring (14)."""
    b, lang = NAGEL[f]
    w = l - RANDSPIEL - lang
    hb = b / 2

    def haut(u, x):  # Höhe der Rückenhaut über der Achse
        prof, c = rohr.profil(u)
        x = min(abs(x) / prof[0], .97)
        return c + prof[1] * (1 - x ** 2.35) ** (1 / 2.35)

    z0, z1 = haut(w, 0), haut(w + .62 * lang, 0)

    def platte(t, x):
        """Längs fast gerade, vorn leicht fallend; quer als Bogen."""
        z = z0 + (z1 - z0) * min(t, .62) / .62 - .075 * lang * (max(0, t - .62) / .38) ** 1.7
        z += -.30 + .75 * min(t * 2.4, 1)
        q = x / hb
        return z - .235 * hb * q * q - .10 * hb * q ** 4 * (1 - .3 * t)

    def ort(t, x, z):
        a, r = rohr.achse(w + t * lang)
        return a + r @ np.array([x, 0, z])

    halb = [(0, 0)] + UMRISS + [(0, 1.0)]
    alle = halb + [(-x, t) for x, t in UMRISS[::-1]]
    wall, rand, innen = [], [], []
    for x, t in alle:
        x *= hb
        s = 0 if x == 0 else (1 if x > 0 else 7)
        vorn = min(max((t - .80) / .16, 0), 1)
        # Hautwall: hinten und seitlich etwas über der Platte, vorn darunter
        dx = np.sign(x) * (.75 * (1 - vorn) - .1 * vorn)
        dt = (-.75 / lang) * max(0, 1 - t / .2) - (.7 / lang) * vorn
        zs = (platte(t, x) + .38) * (1 - vorn) + (platte(t, x) - .75) * vorn
        if t == .86:  # hier wechselt der Wall von neben zu unter der Platte: etwas mehr Abstand, sonst schneidet die Haut den Nagel
            dx += np.sign(x) * .30
            zs -= .30
        wall.append(n.p(ort(t + dt, x + dx, zs), f=f, ring="falz", s=s, u=w + t * lang))
        rand.append(n.p(ort(t, x, platte(t, x) - .12 * (1 - vorn)), f=f, ring="nagel", s=s, u=w + t * lang))
        ti = .5 + (t - .5) * .62
        innen.append(n.p(ort(ti, x * .60, platte(ti, x * .60)), f=f, ring="nagel", s=s, u=w + ti * lang))
    n.nagel[f] = rand + innen
    eg, wu, ba, be, ku = (n.ring[f, k] for k in ("eg+", "wurzel", "ballen", "beere", "kuppe"))
    # Haut unter dem freien Rand
    for s, x in ((1, .72 * hb), (0, 0), (7, -.72 * hb)):
        n.v[ku[s]] = ort(1.0 + .5 / lang - (.05 if s else 0), x, platte(1, x) - 1.5)
    aussen = [eg[0], eg[1], eg[2], wu[2], ba[2], be[2], ku[2], ku[1], ku[0], ku[7], ku[6], be[6], ba[6], wu[6], eg[6], eg[7]]
    # Die Zählung am Wall: hinten Mitte, drei hinten/seitlich, Seite, vorn
    n.band(aussen, wall, zu=True)
    n.band(wall, rand, zu=True)
    n.band(rand, innen, zu=True)
    for i in range(7):  # Leiter über die Mitte
        a, b_, c, d = i, i + 1, 13 - i, (14 - i) % 14
        n.flaeche(innen[a], innen[b_], innen[c], innen[d])


def baue(hand=None):
    h = hand or Hand()
    n = Netz()
    erste = {f: stapel(n, h, f) for f in FINGER + "D"}
    netz = {f: erste[f] for f in FINGER}

    oben = lambda x, y, z=-4: h.strahl((x, y, z), (0, 0, 1))
    unten = lambda x, y, z=-4: h.strahl((x, y, z), (0, 0, -1))

    def ob(x, y, z=-4, **i):
        return n.p(oben(x, y, z), teil="ruecken", **i)

    def un(x, y, z=-4, **i):
        return n.p(unten(x, y, z), teil="teller", **i)

    # Knöchelreihen: drei Punkte je Finger; Reihenfolge von der Daumenseite zur Kleinfingerseite
    def knoechel(dy, art, breit):
        r = []
        for f in FINGER:
            gx, gy, gz = GG[f]
            for s, dx in (((1, breit), (0, 0), (7, -breit)) if art is ob else ((3, breit), (4, 0), (5, -breit))):
                y = gy + dy
                r.append(art(gx * (1 + min(dy, 0) * .0045) + dx, y, gz - 3, f=f, s=s, dy=dy))
        return r

    # Mitte jeder Schwimmhaut: Rückenseite, Vorderkante, Handtellerseite
    mitte = {}
    for f, g in ("ZM", "MR", "RK"):
        x, y, z = (np.array(GG[f], float) + GG[g]) / 2
        info = dict(paar=f + g, haut="schwimm")
        mitte[f] = [ob(x, y + 12, z - 5, **info), n.p(h.strahl((x, y + 5, z - 5.5), (0, 1, 0)), **info), un(x, y + HAUTINNEN[f], z - 6, **info)]

        # Sattel: Die Vorderkante liegt nie höher als die beiden Fingerseiten, sonst klappt die Haut um
        n.v[mitte[f][1]][1] = min(n.v[mitte[f][1]][1], (n.v[netz[f][6]][1] + n.v[netz[g][2]][1]) / 2 - SATTEL)
        if g == "K":  # sonst eine steile Stufe zum kurzen kleinen Finger; noch tiefer schneiden sich in der Faust die Fingeransätze
            n.v[mitte[f][1]][1] = n.v[netz[g][2]][1] + 2.8

    def mit_mitte(r, q):
        return r[:3] + [q[0]] + r[3:6] + [q[1]] + r[6:9] + [q[2]] + r[9:]

    ruecken = [mit_mitte([netz[f][s] for f in FINGER for s in (1, 0, 7)], [mitte[f][0] for f in "ZMR"])]
    teller = [mit_mitte([netz[f][s] for f in FINGER for s in (3, 4, 5)], [mitte[f][2] for f in "ZMR"])]
    for dy, b in ((5, 7.2), (-2, 7.0), (-11, 6.4)):
        r = knoechel(dy, ob, b)
        if dy > -5:  # Senke zwischen den Knöcheln
            q = [(np.array(GG[f], float) + GG[g]) / 2 for f, g in ("ZM", "MR", "RK")]
            q2 = [ob(x * (1 + min(dy, 0) * .0045), y + dy, z - 4, dy=dy, paar=p) for (x, y, z), p in zip(q, ("ZM", "MR", "RK"))]
            for k, i in enumerate(q2):  # weiche Senke statt Spalt
                n.v[i][2] = max(n.v[i][2], (n.v[r[3 * k + 2]][2] + n.v[r[3 * k + 3]][2]) / 2 - (3.2 if dy > 0 else 1.8))
            r = mit_mitte(r, q2)
        ruecken.append(r)
    for dy, b in ((8, 6.6), (-1, 6.6), (-8.5, 6.4)):
        teller.append(knoechel(dy, un, b))
    for r in (((21, 65), (14, 66), (7, 67), (-1, 67), (-10, 65), (-19, 62), (-27, 58), (-35, 54)),
              ((19, 54), (11, 55), (3, 55), (-6, 54), (-15, 52), (-24, 49), (-33, 46)),
              ((17, 43), (9, 44), (1, 44), (-7, 43), (-16, 41), (-24, 39), (-31, 37)),
              ((15, 32), (7, 32), (-1, 32), (-10, 31), (-18, 30), (-26, 28)),
              ((13, 21), (5, 21), (-4, 21), (-13, 20), (-22, 19))):
        ruecken.append([ob(x, y) for x, y in r])
    for r in (((22, 68), (13, 70), (3, 71), (-7, 70), (-17, 67), (-26, 63), (-35, 58)),
              ((17, 58), (9, 60), (0, 60), (-9, 59), (-18, 56), (-27, 53), (-35, 49)),
              ((12, 47), (4, 48), (-4, 48), (-13, 47), (-22, 45), (-31, 41)),
              ((9, 37), (2, 37), (-5, 37), (-14, 36), (-22, 35), (-30, 32)),
              ((9, 25), (1, 25), (-7, 25), (-16, 24), (-24, 23))):
        teller.append([un(x, y, -8) for x, y in r])

    # Außenkante beim kleinen Finger
    aussen = [netz["K"][6]]
    for y, z in ((84, -7), (75.5, -8), (68, -9), (56, -10), (47, -10), (38, -10), (29, -10), (20, -8)):
        aussen.append(n.p(h.strahl((-20, y, z), (-1, 0, -.05)), teil="aussen", y=y))
    # Zwischenpunkte auf der Rundung des Kleinfingerballens, sonst läuft eine lange Kante flach darüber
    for r, y in ((7, 28.5), (8, 19.5)):
        teller[r].append(n.p(h.strahl((-20, y, -8), (-1, 0, -.62)), teil="teller"))
    # Zeigefingerseite bis zur Falte zwischen Daumen und Zeigefinger
    innen = [netz["Z"][2], n.p(h.strahl((15, 97, -3), (1, 0, -.05), nur=("Z",)), teil="innen", y=97)]
    falte = n.p(h.strahl((22, 79, -5), (1, 0, -.12), nur=("Z",)), teil="innen", y=79)
    innen.append(falte)

    # Rand des Daumenlochs: Rücken, Handgelenk, Handteller
    rand_r = [ob(x, y, -7, loch="r") for x, y in ((31, 70), (28, 60), (26, 50), (24, 41), (22, 32), (20, 23))]
    rand_t = [un(x, y, -9, loch="t") for x, y in ((31, 75), (27, 65), (22, 54), (18, 43), (16, 33), (17, 23))]
    ecke = n.p(h.strahl((10, 18, -8), (1, 0, 0)), teil="ecke")
    ecke_m = n.p(h.strahl((12, 18, -8), (1, 0, -.42)), teil="ecke")
    ecke_t = n.p(h.strahl((12, 19, -8), (1, 0, -1.05)), teil="ecke")

    # Nahtring: 16 Punkte in einer Ebene
    ny = 3.0
    w = np.radians(np.arange(16) * 22.5)  # 0 = Daumenseite, dann über den Rücken
    naht = [n.p(h.strahl((0, ny, -4.5), (31 * np.cos(a), 0, 20.5 * np.sin(a))), teil="naht", i=i) for i, a in enumerate(w)]
    n.naht = naht
    hals = [n.p(h.strahl((0, 10.5, -5), (31 * np.cos(a), 0, 20.5 * np.sin(a))), teil="hals", i=i) for i, a in enumerate(w)]
    n.band(hals, naht, zu=True)

    # Schwimmhäute
    for f, g in ("ZM", "MR", "RK"):
        a, b = netz[f], netz[g]
        m = mitte[f]
        for i, (p, q) in enumerate(((7, 1), (6, 2), (5, 3))):
            if i < 2:
                p2, q2 = ((6, 2), (5, 3))[i]
                n.flaeche(a[p], m[i], m[i + 1], a[p2])
                n.flaeche(m[i], b[q], b[q2], m[i + 1])

    # Handrücken und Handteller in Reihen
    for reihen, rand in ((ruecken, rand_r), (teller, rand_t)):
        for i in range(3):
            a = [innen[i]] + reihen[i] + [aussen[i]]
            if i < 2:
                b = [innen[i + 1]] + reihen[i + 1] + [aussen[i + 1]]
                n.band(a, b)
            else:
                b = [rand[0]] + reihen[3] + [aussen[3]]
                n.band(a, b)
        for i in range(3, 8):
            n.band([rand[i - 3]] + reihen[i] + [aussen[i]], [rand[i - 2]] + reihen[i + 1] + [aussen[i + 1]])
    n.band([ecke, rand_r[5]] + ruecken[8] + [aussen[8]], hals[:9])
    n.band([ecke, ecke_m, ecke_t, rand_t[5]] + teller[8] + [aussen[8]], [hals[0]] + hals[:7:-1])

    # Daumenballen: Rand -> Zwischenring -> Ring am Grundgelenk
    loch = [ecke, ecke_m, ecke_t] + rand_t[::-1] + [falte] + rand_r  # Reihenfolge wie die Seiten des Daumens: 0 außen, 2 Handteller, 4 Falte, 6 Rücken
    zw = []
    for name, x, y in (("seite", 0, 29), ("t", 37, 26), ("t", 32.5, 34), ("t", 30, 49), ("faltet", 0, 0), ("falte", 0, 0),
                       ("r", 36.5, 71), ("r", 32, 58), ("r", 29.5, 43), ("r", 29, 30)):
        info = dict(teil="ballen", art=name)
        if name == "seite":
            q = h.strahl((26, y, -11), (1, 0, 0))
        elif name == "falte":  # tiefster Punkt zwischen Daumen und Zeigefinger
            q = h.strahl((33, 50, -10), (.36, 1, .02))
        elif name == "faltet":  # dieselbe Falte auf der Seite des Handtellers
            q = h.strahl((33, 54, -20), (.10, 1, -.04))
        else:
            q = (oben if name == "r" else unten)(x, y, -11 if name == "t" else -9)
        zw.append(n.p(q, **info))
    # Zwischenreihe in Ballen und Falte
    q = np.array([n.v[i] for i in zw])
    ziel = np.r_[np.linspace(0, 5, 10), np.linspace(5, 10, 8)[1:-1]]
    reihe = [n.p((n.v[k] + q[int(t) % 10] * (1 - t % 1) + q[(int(t) + 1) % 10] * (t % 1)) / 2, teil="ballen") for k, t in zip(loch, ziel)]
    n.band(loch, reihe, zu=True)
    n.band(reihe[:10], zw[:6])
    n.band(reihe[9:] + reihe[:1], zw[5:] + zw[:1])
    d = erste["D"]
    zu = [0, 1, 2, 3, 4, 5, 6, 6, 7, 7]  # welche Daumenseite zu welchem Punkt des Zwischenrings gehört
    for i in range(10):
        j = (i + 1) % 10
        n.flaeche(zw[i], zw[j], d[zu[j]], d[zu[i]])

    n.v = np.array(n.v)
    aufraeumen(n)
    richten(n, h)
    n.hand = h
    entspannen(n)
    n.f = teilen(n)
    # Ring etwas weiter als die Haut dort: verteilt die Weitung zur Hand auf zwei Reihen, sonst knickt der Umriss an der Naht
    n.v[n.naht] = n.v[n.naht] * (1.07, 1, 1.03) + (0, 0, .13)
    return n


def aufraeumen(n):
    """Unbenutzte Punkte (Rücken des Rings „ballen“ unter dem Nagel) entfernen."""
    benutzt = sorted({i for f in n.f for i in f})
    neu = {a: b for b, a in enumerate(benutzt)}
    n.v = n.v[benutzt]
    n.info = [n.info[i] for i in benutzt]
    n.f = [tuple(neu[i] for i in f) for f in n.f]
    n.ring = {k: [neu.get(i, -1) for i in r] for k, r in n.ring.items()}
    n.nagel = {k: [neu[i] for i in r] for k, r in n.nagel.items()}
    n.naht = [neu[i] for i in n.naht]


def dreiecke(f, v):
    """Vierecke an der kürzeren Diagonale teilen."""
    t = []
    for q in f:
        if len(q) == 3:
            t.append(q)
        elif np.linalg.norm(v[q[0]] - v[q[2]]) <= np.linalg.norm(v[q[1]] - v[q[3]]):
            t += [(q[0], q[1], q[2]), (q[0], q[2], q[3])]
        else:
            t += [(q[0], q[1], q[3]), (q[1], q[2], q[3])]
    return np.array(t)


def richten(n, h):
    """Alle Flächen einheitlich nach außen: Nachbarn laufen an der gemeinsamen Kante gegenläufig."""
    kante = {}
    for i, f in enumerate(n.f):
        for a, b in zip(f, f[1:] + f[:1]):
            kante.setdefault(frozenset((a, b)), []).append((i, (a, b)))
    gesehen, stapel_ = {0: False}, [0]
    while stapel_:
        i = stapel_.pop()
        f = n.f[i]
        for a, b in zip(f, f[1:] + f[:1]):
            for j, k in kante[frozenset((a, b))]:
                if j != i and j not in gesehen:
                    gesehen[j] = gesehen[i] ^ (k == (a, b))
                    stapel_.append(j)
    assert len(gesehen) == len(n.f), "Netz hängt nicht zusammen"
    n.f = [f[::-1] if gesehen[i] else f for i, f in enumerate(n.f)]
    t = dreiecke(n.f, n.v)
    v = n.v - n.v.mean(0)
    if np.einsum("ij,ij->i", v[t[:, 0]], np.cross(v[t[:, 1]], v[t[:, 2]])).sum() < 0:
        n.f = [f[::-1] for f in n.f]


def entspannen(n, runden=24):
    """Punkte an Daumenballen und Falte gleichmäßig verteilen: zum Mittel der Nachbarn, danach zurück auf die Haut."""
    los = [i for i, k in enumerate(n.info) if k.get("teil") == "ballen" or k.get("loch") or k.get("y") == 79
           or (k.get("teil") in ("ruecken", "teller", "aussen") and "dy" not in k and k.get("y", 0) < 60 and "paar" not in k)
           or (k.get("f") == "D" and k.get("ring") in ("gg-", "gg", "gg+") and k["s"] in (3, 4, 5, 6))]
    nb = {i: set() for i in los}
    for f in n.f:
        for a, b in zip(f, f[1:] + f[:1]):
            if a in nb:
                nb[a].add(b)
            if b in nb:
                nb[b].add(a)
    for lauf in range(runden):
        neu = np.array([n.v[i] * .55 + n.v[sorted(nb[i])].mean(0) * .45 for i in los])
        for _ in range(3):
            d = n.hand.feld(neu)
            neu -= np.clip(d, -3, 3)[:, None] * n.hand.normale(neu)
        n.v[los] = neu


def teilen(n):
    """Endgültige Dreiecke: Vierecke an der Diagonale teilen, die besser auf der Form liegt."""
    platte = {i for r in n.nagel.values() for i in r}
    t = []
    for q in n.f:
        if len(q) == 3:
            t.append(q)
            continue
        k = {n.info[i].get("f") for i in q if n.info[i].get("ring") not in (None, "netz")}
        nur = tuple(k) if len(k) == 1 and all(n.info[i].get("ring") not in (None, "netz") for i in q) else None
        m = [(n.v[q[0]] + n.v[q[2]]) / 2, (n.v[q[1]] + n.v[q[3]]) / 2]
        if platte & set(q):
            a, b = (np.linalg.norm(n.v[q[i]] - n.v[q[i + 2]]) for i in (0, 1))
        else:
            a, b = np.abs(n.hand.feld(np.array(m), nur))
            la, lb = (np.linalg.norm(n.v[q[i]] - n.v[q[i + 2]]) for i in (0, 1))
            a, b = a + .03 * la, b + .03 * lb
        t += [(q[0], q[1], q[2]), (q[0], q[2], q[3])] if a <= b else [(q[0], q[1], q[3]), (q[1], q[2], q[3])]
    return t


def normalen(v, t, nagel=()):
    """Weiche Normalen (nach Winkel gewichtet); Rückgabe je Punkt."""
    nn = np.zeros_like(v)
    a = [v[t[:, i]] for i in range(3)]
    fl = np.cross(a[1] - a[0], a[2] - a[0])
    fl /= np.maximum(np.linalg.norm(fl, axis=1), 1e-9)[:, None]
    for i in range(3):
        p, q = a[(i + 1) % 3] - a[i], a[(i + 2) % 3] - a[i]
        w = np.arccos(np.clip(np.einsum("ij,ij->i", p, q) / np.maximum(np.linalg.norm(p, axis=1) * np.linalg.norm(q, axis=1), 1e-9), -1, 1))
        np.add.at(nn, t[:, i], fl * w[:, None])
    return nn / np.maximum(np.linalg.norm(nn, axis=1), 1e-9)[:, None]


def ecknormalen(n, f=None):
    """Normalen je Flächenecke: Haut aus der Form, Nagelplatte und Falz mit harter Kante."""
    platte = {i: k for k, r in n.nagel.items() for i in r}
    t = dreiecke(n.f, n.v)
    haut = normalen(n.v, t[[not any(i in platte for i in q) for q in t]])
    form = np.zeros_like(n.v)
    gruppe = {}
    for i, k in enumerate(n.info):
        gruppe.setdefault(k.get("f") if k.get("ring") and k["ring"] not in ("netz", "gg-") else None, []).append(i)
    for k, r in gruppe.items():
        form[r] = n.hand.normale(n.v[r], None if k is None else (k,))
    gut = np.einsum("ij,ij->i", haut, form) > .75
    basis = np.where(gut[:, None], form * .6 + haut * .4, haut)
    basis /= np.maximum(np.linalg.norm(basis, axis=1), 1e-9)[:, None]
    nagel = normalen(n.v, t[[all(i in platte for i in q) for q in t]])
    aus = []
    for q in n.f:
        p = n.v[list(q)]
        fl = np.cross(p[1] - p[0], p[-1] - p[0]) if len(q) == 3 else np.cross(p[2] - p[0], p[3] - p[1])
        fl /= max(np.linalg.norm(fl), 1e-9)
        ist = [i in platte for i in q]
        aus.append([nagel[i] if all(ist) else (fl if i in platte else basis[i]) for i in q])
    return aus


def stumpf(n):
    """Stück Unterarm nur für die Bilder: setzt am Nahtring mit gleicher Richtung und gleichen Normalen an, damit keine Kante bleibt."""
    r = n.v[n.naht]
    hals = n.v[[i for i, k in enumerate(n.info) if k.get("teil") == "hals"]]
    richtung = (r - hals) / (hals[:, 1] - r[:, 1])[:, None]  # so läuft die Haut an der Naht, je mm nach hinten
    v, f = list(r), []
    tiefen = (3, 7, 12, 19, 28, 37, 46)
    for k, t in enumerate(tiefen):
        for p, d in zip(r, richtung):
            q = p + d * 5 * (1 - np.exp(-t / 5))
            m = 1 + .13 * (t / 46) ** 1.6
            v.append(np.array([q[0] * m, p[1] - t, (q[2] + 4) * m - 4]))
        for i in range(16):
            a, b = k * 16 + i, k * 16 + (i + 1) % 16
            f += [(b, b + 16, a + 16), (a, b, a + 16)]
    v = np.array(v)
    nn = normalen(v, np.array(f))
    hand = ecknormalen(n)
    for j, i in enumerate(n.naht):
        nn[j] = next(e[q.index(i)] for q, e in zip(n.f, hand) if i in q)
    return v, f, [[nn[i] for i in q] for q in f]
