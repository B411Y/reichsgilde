"""G-1, gemeinsame Lesehilfen für die Maßskripte (nur numpy, kein Blender, nur lesend).

GLB einlesen, Ecken verschweißen, ebene Schnitte, konvexe Hülle, Abstand Punkt zu Netz.
Alle Punkte kommen in Millimetern im Binderaum des Körpers zurück (x zur linken Körperseite, y hoch, z nach vorn).
"""
import json
import os
import struct
from pathlib import Path
import numpy as np

WURZEL = Path(__file__).resolve().parents[2]
FIGUREN = Path(os.environ.get("G1_FIGUREN") or WURZEL / "game/assets/modelle/figuren")   # G1_FIGUREN: Körper eines anderen Arbeitsstands
MASSE = Path(os.environ.get("G1_MASSE") or WURZEL / "game/daten")   # G1_MASSE: Maßsätze außerhalb des Spiels
TYP = {5120: "i1", 5121: "u1", 5123: "<u2", 5125: "<u4", 5126: "<f4"}
DIM = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}


class Glb:
    def __init__(self, pfad):
        self.pfad = Path(pfad)
        roh = self.pfad.read_bytes()
        n = struct.unpack_from("<I", roh, 12)[0]
        self.j = json.loads(roh[20:20 + n])
        self.b = roh[28 + n:]
        self.knoten = self.j["nodes"]

    def feld(self, i):
        a = self.j["accessors"][i]
        dim = DIM[a["type"]]

        def lese(ang, typ, n):
            v = self.j["bufferViews"][ang["bufferView"]]
            if "byteStride" in v:
                raise ValueError("verschränkte Puffer werden nicht gelesen")
            return np.frombuffer(self.b, typ, n, v.get("byteOffset", 0) + ang.get("byteOffset", 0)).copy()

        typ = TYP[a["componentType"]]
        x = lese(a, typ, a["count"] * dim).reshape(-1, dim) if "bufferView" in a else np.zeros((a["count"], dim), typ)
        if "sparse" in a:
            s = a["sparse"]
            ids = lese(s["indices"], TYP[s["indices"]["componentType"]], s["count"])
            x[ids] = lese(s["values"], typ, s["count"] * dim).reshape(-1, dim)
        return x

    def netze(self):
        """Name -> (Netz, Knoten); Endungen wie .001 aus Blender entfallen."""
        return {k["name"].split(".")[0]: (self.j["meshes"][k["mesh"]], k) for k in self.knoten if "mesh" in k}

    def gelenke(self):
        return [self.knoten[i]["name"] for i in self.j["skins"][0]["joints"]]

    def ruhe(self):
        """Weltlage je Knoten aus Eltern * TRS (Meter)."""
        aus = {}

        def geh(i, eltern):
            k = self.knoten[i]
            x, y, z, w = k.get("rotation", [0, 0, 0, 1])
            m = np.eye(4)
            m[:3, :3] = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                                  [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                                  [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]]) * np.array(k.get("scale", [1, 1, 1]))
            m[:3, 3] = k.get("translation", [0, 0, 0])
            aus[i] = eltern @ m
            for c in k.get("children", []):
                geh(c, aus[i])

        for i in self.j["scenes"][self.j.get("scene", 0)]["nodes"]:
            geh(i, np.eye(4))
        return aus

    def inverse(self):
        return self.feld(self.j["skins"][0]["inverseBindMatrices"]).reshape(-1, 4, 4).transpose(0, 2, 1).astype(float)


def verschweissen(v, f, *weitere, stufe=1e-3):
    """Doppelte Ecken an UV- und Normalennähten zusammenlegen (v in mm)."""
    _, erste, neu = np.unique(np.round(v / stufe).astype(np.int64), axis=0, return_index=True, return_inverse=True)
    f = neu.ravel()[f]
    f = f[(f[:, 0] != f[:, 1]) & (f[:, 1] != f[:, 2]) & (f[:, 2] != f[:, 0])]
    return (v[erste], f, *[w[erste] for w in weitere])


def schnitt(v, f, punkt, normale):
    """Strecken der Schnittlinie einer Ebene mit dem Netz, (n, 2, 3)."""
    d = (v - punkt) @ normale
    d = np.where(np.abs(d) < 1e-7, 1e-7, d)
    s = d[f] > 0
    wahl = f[(s.sum(1) == 1) | (s.sum(1) == 2)]
    if not len(wahl):
        return np.zeros((0, 2, 3))
    aus = []
    for a, b in ((0, 1), (1, 2), (2, 0)):
        da, db = d[wahl[:, a]], d[wahl[:, b]]
        t = np.where((da > 0) != (db > 0), da / np.where(da == db, 1, da - db), np.nan)
        aus.append(v[wahl[:, a]] + (v[wahl[:, b]] - v[wahl[:, a]]) * t[:, None])
    aus = np.stack(aus, 1)
    ok = ~np.isnan(aus[:, :, 0])
    return aus[ok].reshape(-1, 2, 3)


def ringe(strecken, stufe=0.02):
    """Strecken zu zusammenhängenden Linienzügen ordnen (Liste von Punktlisten, mm)."""
    if not len(strecken):
        return []
    p = strecken.reshape(-1, 3)
    _, erste, neu = np.unique(np.round(p / stufe).astype(np.int64), axis=0, return_index=True, return_inverse=True)
    kante = neu.reshape(-1, 2)
    kante = kante[kante[:, 0] != kante[:, 1]]
    nach = {}
    for a, b in kante:
        nach.setdefault(a, []).append(b)
        nach.setdefault(b, []).append(a)
    offen = set(nach)
    aus = []
    # offene Züge an ihren Enden beginnen
    for start in sorted(offen, key=lambda k: (len(nach[k]) != 1, k)):
        if start not in offen:
            continue
        zug = [start]
        offen.discard(start)
        while True:
            folge = [k for k in nach[zug[-1]] if k in offen]
            if not folge:
                break
            zug.append(folge[0])
            offen.discard(folge[0])
        aus.append(p[erste[zug]])
    return aus


def huelle(p):
    """Konvexe Hülle ebener Punkte (n, 2), gegen den Uhrzeigersinn."""
    p = np.unique(np.round(p, 4), axis=0)
    if len(p) < 3:
        return p

    def halb(q):
        h = []
        for x in q:
            while len(h) > 1 and (h[-1][0] - h[-2][0]) * (x[1] - h[-2][1]) - (h[-1][1] - h[-2][1]) * (x[0] - h[-2][0]) <= 0:
                h.pop()
            h.append(x)
        return h[:-1]
    return np.array(halb(p) + halb(p[::-1]))


def umfang(h):
    return float(np.linalg.norm(h - np.roll(h, -1, 0), axis=1).sum()) if len(h) > 2 else 0.0


def strahlen(h, mitte, anzahl):
    """Halbmesser der Hülle h je Richtung; Richtung 0 zeigt nach +2. Achse, dann zur +1. Achse (wie KleiderFeder.Grundrichtung)."""
    a = np.arange(anzahl) * 2 * np.pi / anzahl
    u = np.stack([np.sin(a), np.cos(a)], 1)
    p, q = h - mitte, np.roll(h, -1, 0) - mitte
    n = np.stack([(q - p)[:, 1], -(q - p)[:, 0]], 1)
    w = (n * p).sum(1)
    with np.errstate(divide="ignore", invalid="ignore"):
        t = w[None] / (u @ n.T)
    t[~(t > 0)] = np.inf
    return t.min(1)


def abstand(punkte, v, f, block=200):
    """Abstand, nächster Punkt und Seitenvorzeichen (Flächennormale) von Punkten zum Netz."""
    a, b, c = (v[f[:, i]] for i in range(3))
    ab, ac = b - a, c - a
    n = np.cross(ab, ac)
    n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
    d_aus, ort, seite, wahl = [], [], [], []
    for i in range(0, len(punkte), block):
        p = punkte[i:i + block, None]
        # Lot in die Dreiecksebene, sonst nächste Kante
        ap = p - a
        d00, d01, d11 = (ab * ab).sum(1), (ab * ac).sum(1), (ac * ac).sum(1)
        d20, d21 = (ap * ab).sum(2), (ap * ac).sum(2)
        nen = np.maximum(d00 * d11 - d01 * d01, 1e-12)
        s, t = (d11 * d20 - d01 * d21) / nen, (d00 * d21 - d01 * d20) / nen
        innen = (s >= 0) & (t >= 0) & (s + t <= 1)
        q = a + s[..., None] * ab + t[..., None] * ac
        best = np.where(innen, ((p - q) ** 2).sum(2), np.inf)
        for x, y in ((a, b), (b, c), (c, a)):
            e = y - x
            h = np.clip(((p - x) * e).sum(2) / np.maximum((e * e).sum(1), 1e-12), 0, 1)
            r = x + h[..., None] * e
            g = ((p - r) ** 2).sum(2)
            q = np.where((g < best)[..., None], r, q)
            best = np.minimum(best, g)
        k = best.argmin(1)
        z = np.arange(len(k))
        d_aus.append(np.sqrt(best[z, k]))
        ort.append(q[z, k])
        seite.append(np.sign((((p[:, 0] - q[z, k]) * n[k]).sum(1))))
        wahl.append(k)
    return np.concatenate(d_aus), np.concatenate(ort), np.concatenate(seite), np.concatenate(wahl)


def randringe(f):
    """Offene Ränder eines verschweißten Netzes als Eckenlisten."""
    zahl = {}
    for d in f:
        for a, b in ((d[0], d[1]), (d[1], d[2]), (d[2], d[0])):
            zahl[(min(a, b), max(a, b))] = zahl.get((min(a, b), max(a, b)), 0) + 1
    nach = {}
    for (a, b), n in zahl.items():
        if n == 1:
            nach.setdefault(a, []).append(b)
            nach.setdefault(b, []).append(a)
    offen, aus = set(nach), []
    while offen:
        zug = [min(offen)]
        offen.discard(zug[0])
        while True:
            folge = [k for k in nach[zug[-1]] if k in offen]
            if not folge:
                break
            zug.append(folge[0])
            offen.discard(folge[0])
        aus.append(np.array(zug))
    return aus
