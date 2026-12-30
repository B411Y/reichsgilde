"""Knochen, Gewichte, Korrekturformen und Haltungen der linken Hand (reine Rechnung, ohne Blender).

Knochen: hand_l und je Finger _01, _02, _03, _04_leaf (heutige Namen). Achsen: Y längs, X Beugeachse (plus = Beugen zum Handteller),
Z zum Handteller. Winkel gelten ab dem gestreckten Finger; die Bauhaltung (form.BAU) ist die Ruhelage des Netzes.
"""

import hashlib
import json
import os

import numpy as np

from form import BAU, BAU_DAUMEN, DAUMEN, FINGER, GLIED, NAMEN, DAUMENRUHE, kette, fingerkette

KNOCHEN = ["hand_l"] + [f"{NAMEN[f]}_0{i}{'_leaf' if i == 4 else ''}_l" for f in "DZMRK" for i in (1, 2, 3, 4)]
NR = {k: i for i, k in enumerate(KNOCHEN)}


def nr(f, i):
    """Knochennummer: Finger, Glied 1 bis 3; 0 = Hand."""
    return 0 if i == 0 else 1 + "DZMRK".index(f) * 4 + i - 1


def knochenlage(r):
    """Aus (quer, längs, Rücken) wird die Knochenlage (Beugeachse, längs, Handteller)."""
    return np.column_stack([-r[:, 0], r[:, 1], -r[:, 2]])


def stellung(haltung=None):
    """Je Knochen Ort und Lage. haltung: Finger -> Winkel; fehlt einer, gilt die Bauhaltung."""
    m = [np.eye(4)]
    for f in "DZMRK":
        w = (haltung or {}).get(f, BAU_DAUMEN if f == "D" else BAU[f])
        ps, rs = kette(f, w)
        for i in range(4):
            t = np.eye(4)
            t[:3, :3] = knochenlage(rs[min(i, 2)])
            t[:3, 3] = ps[i]
            m.append(t)
    return np.array(m)


# Überblenden wie im Spiel: je Knochen eine Drehung gegen die Ruhelage, dazwischen auf dem kürzesten Weg (Slerp).
def eltern(i):
    return 0 if i == 0 or (i - 1) % 4 == 0 else i - 1


def quat(m):
    """Drehung (w, x, y, z) aus einer 3x3-Matrix, w nie negativ."""
    k = np.array([[m[0, 0] - m[1, 1] - m[2, 2], 0, 0, 0], [m[0, 1] + m[1, 0], m[1, 1] - m[0, 0] - m[2, 2], 0, 0],
                  [m[0, 2] + m[2, 0], m[1, 2] + m[2, 1], m[2, 2] - m[0, 0] - m[1, 1], 0],
                  [m[2, 1] - m[1, 2], m[0, 2] - m[2, 0], m[1, 0] - m[0, 1], m[0, 0] + m[1, 1] + m[2, 2]]]) / 3
    x, y, z, w = np.linalg.eigh(k)[1][:, -1]
    q = np.array([w, x, y, z])
    return q if w >= 0 else -q


def matrix(q):
    w, x, y, z = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def lokal(st):
    """Je Knochen die Lage gegen seinen Vorgänger."""
    return np.array([st[i] if i == 0 else np.linalg.inv(st[eltern(i)]) @ st[i] for i in range(len(st))])


def drehungen(h):
    """Haltung (Winkel) -> je Knochen die Drehung gegen die Ruhelage, so wie sie in Datei und Spiel steht."""
    a, b = lokal(stellung()), lokal(stellung(h))
    return np.array([quat(x[:3, :3].T @ y[:3, :3]) for x, y in zip(a, b)])


def blende(p, q, t):
    """Zwischenbild zweier Haltungen (Slerp je Knochen)."""
    c = (p * q).sum(1)
    q = np.where(c[:, None] < 0, -q, q)
    a = np.arccos(np.clip(np.abs(c), 0, 1))[:, None]
    s = np.sin(a)
    klein = s < 1e-6
    s = np.where(klein, 1, s)
    r = np.where(klein, p * (1 - t) + q * t, (np.sin((1 - t) * a) * p + np.sin(t * a) * q) / s)
    return r / np.linalg.norm(r, axis=1)[:, None]


def stellung_aus(q):
    """Knochenlagen aus Drehungen."""
    a, m = lokal(stellung()), []
    for i in range(len(a)):
        t = a[i].copy()
        t[:3, :3] = t[:3, :3] @ matrix(q[i])
        m.append(t if i == 0 else m[eltern(i)] @ t)
    return np.array(m)


# ------------------------------------------------------------------------------------------------------------- Gewichte
SPITZE = ("ballen", "beere", "kuppe", "spitze", "kappe", "falz", "nagel")
# Übergang je Gelenk für Rücken, Seiten, Innenseite: (Mitte, halbe Breite) in mm ab dem Gelenk. Innen breit, damit die Haut beim
# Beugen in eine Falte läuft und nicht durch sich selbst.
BEUGE = dict(mg=[(0, 6.2), (0, 7), (-.5, 10.5)], eg=[(0, 5), (-1, 6), (-5, 8)], deg=[(0, 6), (-1.5, 7.5), (-4.5, 10)])
GRUND = dict(netz=(1, .72, .9), innen=(.66, .45, .25), haut=.4)  # Grundgelenk: Fingeransatz (Rücken, Seiten, innen), Handteller, Schwimmhaut


def uebergang(d, mitte, breite):
    t = np.clip((d - mitte) / (2 * breite) + .5, 0, 1)
    return float(.5 * t + .5 * t * t * (3 - 2 * t))


def gewichte(n):
    w = np.zeros((len(n.v), len(KNOCHEN)))
    frei = []
    nachbar = dict(Z="M", M="R", R="K")

    def setze(i, **k):
        for b, x in k.items():
            w[i, 0 if b == "hand" else nr(b[0], int(b[1]))] = x

    for i, k in enumerate(n.info):
        f, ring, s = k.get("f"), k.get("ring"), k.get("s")
        if ring and f != "D":
            if ring == "netz":
                a = GRUND["netz"][0 if s in (0, 1, 7) else (1 if s in (2, 6) else 2)]
                setze(i, hand=1 - a, **{f + "1": a})
            else:
                p, q = GLIED[f][0], GLIED[f][0] + GLIED[f][1]
                u, z = k["u"], 0 if s in (0, .5, 1, 7, 7.5) else (1 if s in (1.5, 2, 6, 6.5) else 2)
                a = uebergang(u - p, *BEUGE["mg"][z])
                b = 0 if ring in ("mitte1", "mg-") else (1 if ring in SPITZE or u > q + 6 else uebergang(u - q, *BEUGE["eg"][z]))
                setze(i, **{f + "1": 1 - a, f + "2": a * (1 - b), f + "3": a * b})
        elif ring:  # Daumen; die Innenseite liegt wegen der Falte weiter vorn
            innen = s in (3, 4, 5)
            if ring in ("gg-", "gg", "gg+"):
                a = {"gg-": (0, .22), "gg": (.5, .5), "gg+": (1, .8)}[ring][innen]
                b = {"gg-": .12, "gg": .06, "gg+": 0}[ring] if innen else 0
                setze(i, hand=b, D1=1 - a - b, D2=a)
            elif ring == "mitte1":
                a = .95 if innen else 1
                setze(i, D1=1 - a, D2=a)
            else:
                b = 1 if ring in SPITZE else uebergang(k["u"] - DAUMEN[0] - DAUMEN[1], *BEUGE["deg"][0 if s in (0, 1, 7) else (1 if s in (2, 6) else 2)])
                setze(i, D2=1 - b, D3=b)
        elif "paar" in k:
            a, b = k["paar"]
            x = GRUND["haut"] if k.get("haut") else (.25 if k["dy"] > 0 else .125)
            setze(i, hand=1 - 2 * x, **{a + "1": x, b + "1": x})
        elif "dy" in k:
            oben = k["teil"] == "ruecken"
            a = {5: .66, -2: .36, -11: .06}[k["dy"]] if oben else GRUND["innen"][{8: 0, -1: 1, -8.5: 2}[k["dy"]]]
            setze(i, hand=1 - a, **{f + "1": a})
        elif k.get("teil") == "aussen":
            a = {84: .72, 75.5: .38, 68: .1}.get(k["y"], 0)
            setze(i, hand=1 - a, K1=a)
        elif k.get("teil") == "innen" and k["y"] == 97:
            setze(i, hand=.3, Z1=.7)
        elif k.get("teil") in ("ballen", "ecke") or k.get("loch") or k.get("teil") == "innen" or (k.get("teil") in ("teller", "ruecken") and n.v[i][0] > -6 and n.v[i][1] > 28):
            frei.append(i)
        else:
            setze(i, hand=1)
    # Daumenballen: Gewichte laufen gleichmäßig vom Daumen in die Hand aus
    nb = {i: set() for i in frei}
    for t in n.f:
        for a in t:
            if a in nb:
                nb[a] |= set(t) - {a}
    w[frei, 0] = 1
    for _ in range(300):
        w[frei] = np.array([w[sorted(nb[i])].mean(0) for i in frei])
    for i in frei:  # Zeigefinger zieht nicht am Ballen, Daumenglied 2 nicht am Handteller
        w[i, nr("Z", 1)] *= .5 if n.info[i].get("teil") == "innen" else 0
        if n.info[i].get("teil") != "ballen":
            w[i, nr("D", 1)] += w[i, nr("D", 2)]
            w[i, nr("D", 2)] = 0
        elif w[i, nr("D", 1)] > .3:
            w[i, nr("D", 1)] = min(1 - w[i, nr("D", 2)], w[i, nr("D", 1)] * 1.12)
        w[i, 0] = 0
        w[i, 0] = max(0, 1 - w[i].sum())
    w[w < .02] = 0
    for i in range(len(w)):
        if (w[i] > 0).sum() > 4:
            w[i, np.argsort(w[i])[:-4]] = 0
    w = falte_glaetten(n, w / w.sum(1, keepdims=True))
    for i, k in enumerate(n.info):  # die Haut neben dem Zeigefingeransatz geht beim Beugen mit, sonst klappt die Falte zum Daumen ganz zu
        if k.get("teil") == "innen" and k["y"] == 79:
            w[i] *= 1 - MITGEHEN / (1 - w[i, nr("Z", 1)])
            w[i, nr("Z", 1)] += MITGEHEN
    return w / w.sum(1, keepdims=True)


MITGEHEN = .32
UEBUNG = [  # Daumenstellungen, für die Falte und Ballen glatt bleiben sollen: Beugen, Abspreizen, Mitdrehen, GG, EG
    (0, 0, 0, 12, 12), (3, 23, -8, 50, 65), (-2, 5, -6, 52, 20), (4, 30, 6, 25, 35), (15, 3, 5, 11, 0), (14, 24, 5, 25, 0),
    (0, -16, 0, 0, 0), (-28, 0, -4, 0, 0), (14, 4, 5, 55, 30), (0, 34, 4, 0, 0)]


def rahmen(v, f):
    """Je Punkt eine Lage aus Normale und einer Kante (für das Glätten mit erhaltenen Einzelheiten)."""
    nn = np.zeros_like(v)
    a = v[f]
    k = np.cross(a[:, 1] - a[:, 0], a[:, 2] - a[:, 0])
    for i in range(3):
        np.add.at(nn, f[:, i], k)
    nn /= np.linalg.norm(nn, axis=1)[:, None] + 1e-12
    kante = np.zeros(len(v), int)
    for q in f:
        kante[q] = np.roll(q, 1)
    t = v[kante] - v
    t -= nn * (t * nn).sum(1)[:, None]
    t /= np.linalg.norm(t, axis=1)[:, None] + 1e-12
    return np.stack([t, np.cross(nn, t), nn], 2)


def falte_glaetten(n, w, runden=3, weich=30):
    """Gewichte an Daumenfalte und Ballen aus geglätteten Zielstellungen zurückrechnen.

    Je Übungsstellung wird das verformte Netz geglättet und die Einzelheit der Ruheform wieder aufgesetzt; dann sucht jeder Punkt
    die Mischung aus Hand, Daumenglied 1, Daumenglied 2 und Zeigefinger, die diese Ziele am besten trifft.
    """
    f = np.array(n.f)
    zahl = len(n.v)
    nb = np.zeros((zahl, zahl), bool)
    for a, b in ((0, 1), (1, 2), (2, 0)):
        nb[f[:, a], f[:, b]] = nb[f[:, b], f[:, a]] = True
    m = nb / np.maximum(nb.sum(1), 1)[:, None]
    los = np.array([i for i, k in enumerate(n.info) if k.get("teil") in ("ballen", "ecke") or k.get("loch") or k.get("y") == 79
                    or (k.get("f") == "D" and k.get("ring") in ("gg-", "gg", "gg+"))
                    or (k.get("f") == "D" and k.get("ring") == "mitte1" and k["s"] in (3, 4, 5, 6))
                    or (k.get("teil") in ("ruecken", "teller") and "dy" not in k and "paar" not in k and n.v[i][0] > -6 and n.v[i][1] > 20)])
    glatt = np.linalg.matrix_power(.5 * np.eye(zahl) + .5 * m, weich)
    v0 = glatt @ n.v
    einzel = np.einsum("ikl,ik->il", rahmen(v0, f), n.v - v0)
    inv = np.linalg.inv(stellung())
    ms = [stellung(dict(D=d)) @ inv for d in UEBUNG]
    kn = [0, nr("D", 1), nr("D", 2)]
    for _ in range(runden):
        ziel = []
        for t in ms:
            mm = np.einsum("ij,jkl->ikl", w, t)
            p = np.einsum("ikl,il->ik", mm[:, :3, :3], n.v) + mm[:, :3, 3]
            g = glatt @ p
            ziel.append(g + np.einsum("ikl,il->ik", rahmen(g, f), einzel))
        neu = w.copy()
        for i in los:
            rest = w[i, [j for j in range(w.shape[1]) if j not in kn]].sum()
            fest = w[i].copy()
            fest[kn] = 0
            orte = np.array([[t[b, :3, :3] @ n.v[i] + t[b, :3, 3] for b in kn] for t in ms])  # Stellung x Knochen x 3
            z = np.array([q[i] for q in ziel]) - np.array([sum((fest[b] * (t[b, :3, :3] @ n.v[i] + t[b, :3, 3]) for b in np.nonzero(fest)[0]),
                                                               np.zeros(3)) for t in ms])
            best = None
            for menge in ((0,), (1,), (2,), (0, 1), (0, 2), (1, 2), (0, 1, 2)):
                o = orte[:, menge].transpose(0, 2, 1).reshape(-1, len(menge))
                b = z.reshape(-1)
                a = np.zeros((len(menge) + 1,) * 2)
                a[:-1, :-1] = o.T @ o + 1e-6 * np.eye(len(menge))
                a[-1, :-1] = a[:-1, -1] = 1
                x = np.linalg.solve(a, np.r_[o.T @ b, 1 - rest])[:-1]
                if x.min() < -1e-9:
                    continue
                e = ((o @ x - b) ** 2).sum()
                if best is None or e < best[0] - 1e-9:
                    best = (e, menge, x)
            neu[i] = fest
            for j, x in zip(best[1], best[2]):
                neu[i, kn[j]] = x
        w = neu
    for i in los:  # zum Handgelenk hin läuft der Daumen weich aus
        w[i, 1:4] *= np.clip((n.v[i][1] - 6) / 34, 0, 1)
        w[i, 0] = 0
        w[i, 0] = 1 - w[i].sum()
    w[w < .02] = 0
    return w / w.sum(1, keepdims=True)


# --------------------------------------------------------------------------------------------------------- Korrekturform
KORREKTUR_BEI = 100.0
STAERKE = [1.0, .95, .6, 0, 0, 0, .6, .95]  # je Seite des Rückens


def anteil(grad):
    """Regler der Korrekturform (0 bis 1) aus dem Beugewinkel ab Bauhaltung."""
    f = lambda g: 1 / np.cos(np.radians(np.maximum(g, 0) / 2)) - 1
    return f(grad) / f(KORREKTUR_BEI)


# Seitliches Ausweichen des Grundglieds bei 100 Grad (mm, plus = zur Daumenseite), je Seite des Querschnitts
FLANKE = dict(Z={5: -1.8, 5.5: -2, 6: -1.5, 6.5: -.6}, M={1.5: .6, 2: 1.5, 2.5: 2, 3: 1.8, 5: -1.4, 5.5: -1.6, 6: -1.2, 6.5: -.5},
              R={1.5: .5, 2: 1.2, 2.5: 1.6, 3: 1.4, 5: -.8, 5.5: -.9, 6: -.6}, K={2: .7, 2.5: .9, 3: .8})


def korrekturen(n, w):
    """Je Mittelgelenk eine Form: außen bleibt der Knöchel dick, innen legt sich die Haut an der Beugeebene an.

    Außen hält sie die Reihen um das Gelenk auf ihrem Abstand. Innen darf bei 100 Grad kein Punkt über die Ebene hinaus, die
    zwischen den beiden Gliedern liegt; was darüber stünde, wird zum Knochen hin gedrückt (wie Fleisch, das sich staucht).
    """
    aus = {}
    inv = np.linalg.inv(stellung())
    for f in FINGER:
        ps, rs = fingerkette(f, BAU[f])
        x = rs[0][:, 0]
        d = np.zeros_like(n.v)
        h = {g: tuple(BAU[g]) + (0,) for g in FINGER}
        h[f] = (BAU[f][0], BAU[f][1] + KORREKTUR_BEI, BAU[f][2], BAU[f][3], 0)
        st = stellung(h)
        m = np.einsum("ij,jkl->ikl", w, st @ inv)
        eins, zwei = st[nr(f, 1)], st[nr(f, 2)]
        halb = eins[:3, 1] + zwei[:3, 1]
        halb /= np.linalg.norm(halb)
        for i, k in enumerate(n.info):
            if k.get("f") != f or k.get("ring") not in ("mitte1", "mg-", "mgv", "mg", "mgn", "mg+", "mitte2", "eg-", "eg"):
                continue
            s, lage = k["s"], k["u"] - GLIED[f][0]
            if k["ring"] == "mitte1" and (seite := FLANKE[f].get(s)):  # Fleisch weicht beim Beugen zur Seite aus und schließt die Lücke zum Nachbarn
                d[i] = rs[0][:, 0] * seite
                continue
            if k["ring"] in ("mgv", "mg", "mgn", "mg-", "mg+") and (s <= 2 or s >= 6):
                g = m[i, :3, :3] @ n.v[i] + m[i, :3, 3] - zwei[:3, 3]
                quer = lambda v: v - eins[:3, 0] * (eins[:3, 0] @ v)
                soll = np.linalg.norm((n.v[i] - ps[1]) - x * (x @ (n.v[i] - ps[1])))
                ist = np.linalg.norm(quer(g))
                d[i] = np.linalg.solve(m[i, :3, :3], quer(g) * (soll / ist - 1) * np.interp(s, range(9), STAERKE + STAERKE[:1]))
            elif k["ring"] == "mg":  # Grund der Beugefalte
                tief = -(eins[:3, 2] + zwei[:3, 2])
                laengs = halb @ (m[i, :3, :3] @ n.v[i] + m[i, :3, 3] - zwei[:3, 3])
                d[i] = np.linalg.solve(m[i, :3, :3], tief / np.linalg.norm(tief) * (2.2 if s == 4 else 1.6) - halb * laengs)
            elif s in (2, 3, 4, 5, 6):
                q = m[i, :3, :3] @ n.v[i] + m[i, :3, 3]
                seite = 1 if lage > -2.5 else -1
                knochen = zwei if seite > 0 else eins
                rand = seite * (halb @ (q - zwei[:3, 3])) - (.35 + .05 * abs(lage + 2.5))
                if rand < 0:
                    ein = -knochen[:3, 2]
                    d[i] = np.linalg.solve(m[i, :3, :3], ein * min(-rand / max(seite * (halb @ ein), .2), 7))
        aus[f] = d
    return aus


def regler(f, h):
    """Wie stark die Korrekturform wirkt: beim Finger nach dem Mittelgelenk, beim Daumen nach seinem mittleren Gelenk (Grundgelenk)."""
    if f == "D":
        return max(0.0, anteil((h or {}).get(f, BAU_DAUMEN)[3] - BAU_DAUMEN[3]))
    return anteil((h or {}).get(f, BAU[f])[1] - BAU[f][1])


def regler_aus(q):
    """Dasselbe allein aus der Knochendrehung: (1 / w - 1) am Mittelgelenk, beim Daumen am Grundgelenk; so rechnen auch Datei und Spiel."""
    x = {f: q[nr(f, 2)] for f in "DZMRK"}
    voll = 1 / np.cos(np.radians(KORREKTUR_BEI / 2)) - 1
    return {f: float((1 / abs(d[0]) - 1) / voll) if d[0] * d[1] > 0 else 0.0 for f, d in x.items()}


def kennung(n):
    """Prüfwert des Netzes: Gehört gewichte.json noch zu dieser Form?"""
    return hashlib.sha1(np.round(n.v, 2).tobytes() + np.array(n.f, np.int32).tobytes()).hexdigest()[:12]


def geladen(n, streng=True):
    """Gewichte aus gewichte.json (falte.py); passen sie nicht zum Netz, die unbearbeiteten."""
    ort = os.path.join(os.path.dirname(os.path.abspath(__file__)), "gewichte.json")
    if os.path.exists(ort):
        d = json.load(open(ort))
        if d["kennung"] == kennung(n) or (not streng and len(d["w"]) == len(n.v)):
            w = np.zeros((len(n.v), len(KNOCHEN)))
            for i, z in enumerate(d["w"]):
                for j, x in z.items():
                    w[i, int(j)] = x
            n.daumenform = np.zeros_like(n.v)
            for i, x in d["daumenform"].items():
                n.daumenform[int(i)] = x
            return w / w.sum(1, keepdims=True)
    print("ACHTUNG: gewichte.json passt nicht zum Netz, bitte falte.py laufen lassen")
    return gewichte(n)


class Figur:
    """Netz mit Knochen; haltung() verformt es wie das Spiel (lineare Mischung, Korrekturform vorher)."""

    def __init__(self, n, normalen=None, fertig=True):
        self.n, self.w = n, (geladen(n) if fertig else gewichte(n))
        self.k = korrekturen(n, self.w) | {"D": getattr(self.n, "daumenform", np.zeros_like(n.v))}
        self.ruhe = stellung()
        self.inv = np.linalg.inv(self.ruhe)
        self.nn = normalen

    def lage(self, q, normalen=False):
        """Haut aus Knochendrehungen, wie das Spiel sie überblendet."""
        return self.verforme(stellung_aus(q), regler_aus(q), normalen)

    def haltung(self, h=None, korrigiert=True, normalen=False):
        return self.verforme(stellung(h), {f: regler(f, h) if korrigiert else 0 for f in self.k}, normalen)

    def verforme(self, st, stark, normalen=False):
        m = st @ self.inv
        v = self.n.v.copy()
        for f in self.k:
            v += self.k[f] * stark[f]
        mm = np.einsum("ij,jkl->ikl", self.w, m)
        p = np.einsum("ikl,il->ik", mm[:, :3, :3], v) + mm[:, :3, 3]
        if not normalen:
            return p
        nn = []
        for q, e in zip(self.n.f, self.nn):
            z = [mm[i, :3, :3] @ x for i, x in zip(q, e)]
            nn.append([x / max(np.linalg.norm(x), 1e-9) for x in z])
        return p, nn


def daumenwinkel(w):
    """Winkel zwischen Daumen- und Mittelfinger-Mittelhand."""
    _, rs = kette("D", w)
    return float(np.degrees(np.arccos(np.clip(rs[0][1, 1], -1, 1))))


# ----------------------------------------------------------------------------------------------------------- Haltungen
# Finger: GG, MG, EG, Spreizung (plus = zur Daumenseite). Daumen: Beugen, Abspreizen, Mitdrehen (plus = einwärts), GG, EG.
START = {
    "Ruhe": dict(Z=(18, 25, 14, 2), M=(22, 30, 18, 0), R=(26, 34, 21, -1), K=(30, 36, 22, -2), D=(0, 0, 0, 12, 12)),
    "Faust": dict(Z=(80, 100, 60, 0), M=(85, 100, 65, 0), R=(85, 100, 65, 0), K=(85, 95, 62, 0), D=(3, 27, -10, 50, 65)),
    "Stab 40 mm": dict(Z=(49, 66, 40, 0), M=(56, 66, 44, 0), R=(51, 68, 37, 0), K=(45, 50, 41, 0), D=(4, 33, 6, 30, 18)),
    "Schlüsselgriff": dict(Z=(55, 62, 32, 0), M=(58, 66, 36, 0), R=(61, 68, 38, 0), K=(63, 70, 38, 0), D=(13, 9, 5, 11, 0)),
    "Spitzgriff": dict(Z=(62, 48, 10, 0), M=(46, 35, 20, 0), R=(39, 28, 17, 0), K=(23, 17, 11, 0), D=(15, 25, 5, 16, 0)),
    "Zeigen": dict(Z=(5, 8, 4, 0), M=(65, 88, 55, 0), R=(72, 92, 58, 0), K=(72, 88, 55, 0), D=(-2, 4, -3, 52, 20)),
    "Flach": dict(Z=(2, 4, 2, 4), M=(2, 4, 2, 0), R=(3, 5, 3, -4), K=(3, 6, 3, -7), D=(0, -16, 0, 0, 0)),
}
