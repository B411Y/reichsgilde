"""Knochen, Gewichte, Korrekturformen und Haltungen der linken Hand (reine Rechnung, ohne Blender).

Knochen: hand_l und je Finger _01, _02, _03, _04_leaf (heutige Namen). Achsen: Y längs, X Beugeachse (plus = Beugen zum Handteller),
Z zum Handteller. Winkel gelten ab dem gestreckten Finger; die Bauhaltung (form.BAU) ist die Ruhelage des Netzes.
"""

import numpy as np

from form import BAU, BAU_DAUMEN, FINGER, NAMEN, DAUMENRUHE, kette, fingerkette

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


# ------------------------------------------------------------------------------------------------------------- Gewichte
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
                a = .85 if s in (2, 6) else (.93 if s in (3, 5) else 1)
                setze(i, hand=1 - a, **{f + "1": a})
            elif ring in ("mitte1", "mg-"):
                setze(i, **{f + "1": 1})
            elif ring == "mg":
                setze(i, **{f + "1": .5, f + "2": .5})
            elif ring in ("mg+", "mitte2", "eg-"):
                setze(i, **{f + "2": 1})
            elif ring == "eg":
                setze(i, **{f + "2": .5, f + "3": .5})
            else:
                setze(i, **{f + "3": 1})
        elif ring:  # Daumen; die Innenseite liegt wegen der Falte weiter vorn
            innen = s in (3, 4, 5)
            if ring in ("gg-", "gg", "gg+"):
                a = {"gg-": (0, .22), "gg": (.5, .5), "gg+": (1, .8)}[ring][innen]
                b = {"gg-": .12, "gg": .06, "gg+": 0}[ring] if innen else 0
                setze(i, hand=b, D1=1 - a - b, D2=a)
            elif ring in ("mitte1", "eg-"):
                a = .95 if innen and ring == "mitte1" else 1
                setze(i, D1=1 - a, D2=a)
            elif ring == "eg":
                setze(i, D2=.5, D3=.5)
            else:
                setze(i, D3=1)
        elif "paar" in k:
            a, b = k["paar"]
            x = 1 / 3 if k.get("haut") else (.25 if k["dy"] > 0 else .125)
            setze(i, hand=1 - 2 * x, **{a + "1": x, b + "1": x})
        elif "dy" in k:
            oben = k["teil"] == "ruecken"
            a = {5: .66, -2: .36, -11: .06}[k["dy"]] if oben else {8: .86, -1: .5, -8.5: .14}[k["dy"]]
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
    return w / w.sum(1, keepdims=True)


# --------------------------------------------------------------------------------------------------------- Korrekturform
KORREKTUR_BEI = 100.0
STAERKE = [1.0, .95, .85, .4, .3, .4, .85, .95]  # je Seite; innen weniger, dort drückt sich die Haut zusammen


def anteil(grad):
    """Regler der Korrekturform (0 bis 1) aus dem Beugewinkel ab Bauhaltung."""
    f = lambda g: 1 / np.cos(np.radians(np.maximum(g, 0) / 2)) - 1
    return f(grad) / f(KORREKTUR_BEI)


def korrekturen(n):
    """Je Mittelgelenk eine Form, die den Halbwertsring auf seinem Abstand zum Gelenk hält."""
    aus = {}
    k = 1 / np.cos(np.radians(KORREKTUR_BEI / 2)) - 1
    for f in FINGER:
        ps, rs = fingerkette(f, BAU[f])
        x = rs[0][:, 0]
        d = np.zeros_like(n.v)
        for s, i in enumerate(n.ring[f, "mg"]):
            r = n.v[i] - ps[1]
            d[i] = (r - x * (x @ r)) * k * STAERKE[s]
        aus[f] = d
    return aus


class Figur:
    """Netz mit Knochen; haltung() verformt es wie das Spiel (lineare Mischung, Korrekturform vorher)."""

    def __init__(self, n, normalen=None):
        self.n, self.w = n, gewichte(n)
        self.k = korrekturen(n)
        self.ruhe = stellung()
        self.inv = np.linalg.inv(self.ruhe)
        self.nn = normalen

    def haltung(self, h=None, korrigiert=True, normalen=False):
        m = stellung(h) @ self.inv
        v = self.n.v.copy()
        if korrigiert:
            for f in FINGER:
                w = (h or {}).get(f, BAU[f])
                v += self.k[f] * anteil(w[1] - BAU[f][1])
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
    "Schlüsselgriff": dict(Z=(45, 70, 35, 0), M=(49, 73, 36, 0), R=(52, 75, 38, 0), K=(54, 76, 38, 0), D=(15, 5, 5, 11, 0)),
    "Spitzgriff": dict(Z=(62, 48, 10, 0), M=(46, 35, 20, 0), R=(39, 28, 17, 0), K=(23, 17, 11, 0), D=(15, 25, 5, 16, 0)),
    "Zeigen": dict(Z=(5, 8, 4, 0), M=(65, 88, 55, 0), R=(72, 92, 58, 0), K=(72, 88, 55, 0), D=(-2, 4, -3, 52, 20)),
    "Flach": dict(Z=(2, 4, 2, 4), M=(2, 4, 2, 0), R=(3, 5, 3, -4), K=(3, 6, 3, -7), D=(0, -16, 0, 0, 0)),
}
