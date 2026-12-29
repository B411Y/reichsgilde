"""Zwei Baukastenhände an einem Körper messen: Wie tief stecken sie ineinander, über den ganzen Clip einer Bewegungsdatei?

    python3 zweihand.py <koerper> <Haltung links> <Haltung rechts> [bewegungen.glb] [Bilder je Sekunde]      (numpy)

Gerechnet wie Handansatz.cs im Spiel: dieselbe hand.glb, rechts gespiegelt, Größe, Breite, Handgelenk und Beugeformen aus haende.json,
Knochen aus Körper- und Bewegungsdatei. Drin ist ein Punkt, wenn ihn die geschlossene Haut der anderen Hand umschließt (Umlaufzahl).
"""

import json
import os
import sys
from multiprocessing import get_context

import numpy as np

HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HIER)
sys.dont_write_bytecode = True
SPIEL = os.path.join(HIER, "..", "..", "..", "game")
FIG = os.path.join(SPIEL, "assets", "modelle", "figuren")
FINGER = ("thumb", "index", "middle", "ring", "pinky")
KNOCHEN = ["lowerarm", "hand"] + [f"{f}_{g}" for f in FINGER for g in ("01", "02", "03", "04_leaf")]
FORM = dict(gg_thumb="thumb_02", mg_index="index_02", mg_middle="middle_02", mg_ring="ring_02", mg_pinky="pinky_02")
VOLL = 1 / np.cos(np.radians(50)) - 1
SPIEGEL = np.array([1, -1, -1, 1.0])  # Drehung (x, y, z, w) der linken Hand -> rechte


def glb(pfad):
    import struct
    b = open(pfad, "rb").read()
    n = struct.unpack_from("<I", b, 12)[0]
    j, bi = json.loads(b[20:20 + n]), b[28 + n:]

    def feld(i):
        a = j["accessors"][i]
        v = j["bufferViews"][a["bufferView"]]
        t = {5126: "f4", 5125: "u4", 5123: "u2", 5121: "u1"}[a["componentType"]]
        k = dict(SCALAR=1, VEC2=2, VEC3=3, VEC4=4, MAT4=16)[a["type"]]
        w = np.dtype(t).itemsize * k
        s = v.get("byteStride") or w
        roh = np.frombuffer(bi, "u1", (a["count"] - 1) * s + w, v.get("byteOffset", 0) + a.get("byteOffset", 0))
        return np.lib.stride_tricks.as_strided(roh, (a["count"], w), (s, 1)).copy().view("<" + t).reshape(-1, k)
    return j, feld


def matrix(q):
    """Drehungen (…, xyzw) -> 3x3."""
    x, y, z, w = np.moveaxis(np.asarray(q, float) / np.linalg.norm(q, axis=-1, keepdims=True), -1, 0)
    return np.stack([1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w), 2 * (x * y + z * w), 1 - 2 * (x * x + z * z),
                     2 * (y * z - x * w), 2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)], -1).reshape(*np.shape(q)[:-1], 3, 3)


def quat(m):
    w, x, y, z = _quat(m)
    return np.array([x, y, z, w])


def _quat(m):
    from skelett import quat as q
    return q(m)


class Skelett:
    """Knochen eines Körpers in Ruhe und im Clip, Weltlagen als 4x4 je Bild."""

    def __init__(self, koerper, bewegungen=None):
        self.j, _ = glb(os.path.join(FIG, "koerper", koerper + ".glb"))
        self.n = self.j["nodes"]
        self.nr = {n["name"]: i for i, n in enumerate(self.n) if "name" in n}
        self.eltern = {k: i for i, n in enumerate(self.n) for k in n.get("children", [])}
        self.bj, self.bf = glb(bewegungen or os.path.join(FIG, "bewegungen", koerper + ".glb"))
        self.ruhe = {k: self.welt(k) for k in self.nr}

    def spuren(self, clip):
        an = next(a for a in self.bj["animations"] if a["name"] == clip)
        aus = {}
        for c in an["channels"]:
            s = an["samplers"][c["sampler"]]
            aus[self.bj["nodes"][c["target"]["node"]]["name"], c["target"]["path"]] = self.bf(s["output"]).astype(float)
            zeit = self.bf(s["input"])[:, 0]
        return zeit, aus

    def lokal(self, name, spur=None, bild=None):
        n = self.n[self.nr[name]]
        h = lambda p, v: np.array(spur[name, p][bild] if spur and (name, p) in spur else n.get(p, v), float)
        m = np.eye(4)
        m[:3, :3] = matrix(h("rotation", (0, 0, 0, 1))) * h("scale", (1, 1, 1))
        m[:3, 3] = h("translation", (0, 0, 0))
        return m

    def welt(self, name, spur=None, bild=None, merk=None):
        merk = {} if merk is None else merk
        if name not in merk:
            e = self.eltern.get(self.nr[name])
            merk[name] = (np.eye(4) if e is None else self.welt(self.n[e]["name"], spur, bild, merk)) @ self.lokal(name, spur, bild)
        return merk[name]


class Haende:
    def __init__(self, koerper, daten=None):
        self.daten = daten or json.load(open(os.path.join(SPIEL, "daten", "haende.json"), encoding="utf-8"))
        self.wert = self.daten["koerper"][koerper]
        j, f = glb(os.path.join(FIG, "haende", "hand.glb"))
        p = j["meshes"][0]["primitives"][0]
        ecken = f(p["attributes"]["POSITION"]).astype(float)
        _, erste, zu = np.unique(np.round(ecken, 7), axis=0, return_index=True, return_inverse=True)  # Bildnähte zu
        self.v, self.f = ecken[erste], zu.ravel()[f(p["indices"])[:, 0].astype(int)].reshape(-1, 3)
        self.formen = {n: f(t["POSITION"]).astype(float)[erste] for n, t in zip(j["meshes"][0]["extras"]["targetNames"], p["targets"])}
        a, w = f(p["attributes"]["JOINTS_0"])[erste].astype(int), f(p["attributes"]["WEIGHTS_0"])[erste].astype(float)
        namen = [j["nodes"][k]["name"][:-2] for k in j["skins"][0]["joints"]]
        self.w = np.zeros((len(self.v), len(KNOCHEN)))
        for s in range(4):
            np.add.at(self.w, (np.arange(len(a)), [KNOCHEN.index(namen[k]) for k in a[:, s]]), w[:, s])
        self.grund = self.v + self.formen["schmal" if self.wert["breite"] < 1 else "breit"] * (self.wert["breite"] - 1) + self.formen["gelenk"] * (self.wert["gelenk"] - 1)
        # offener Ring am Handgelenk: für die Umlaufzahl mit einem Fächer geschlossen
        kante = {}
        for q in self.f:
            for x, y in zip(q, np.roll(q, -1)):
                kante[x, y] = 1
        rand = {y: x for x, y in kante if (y, x) not in kante}
        self.rand = [next(iter(rand))]
        while rand[self.rand[-1]] != self.rand[0]:
            self.rand.append(rand[self.rand[-1]])

    def haut(self, sk, seite, haltung, spur=None, bild=None, finger=None):
        """Hautpunkte einer Hand im Raum des Körpers."""
        q = np.array(finger if finger is not None else self.daten["haltungen"][haltung], float)
        q = q if seite == "l" else q * SPIEGEL
        d = {f"{k}_{seite}": x for k, x in zip(KNOCHEN[2:], q)}
        v = self.grund.copy()
        for form, k in FORM.items():
            x = q[KNOCHEN.index(k) - 2]
            v += self.formen[form] * ((1 / max(abs(x[3]), .3) - 1) / VOLL if x[3] * x[0] > 0 else 0)
        v = v if seite == "l" else v * (-1, 1, 1)
        merk, bind, lage = {}, [], self.lage(sk, seite)
        for k in KNOCHEN:
            n = f"{k}_{seite}"
            m = sk.welt(n, spur, bild, merk)
            if n in d:
                r = sk.lokal(n)
                r[:3, :3] = r[:3, :3] @ matrix(d[n])
                m = merk[n] = sk.welt(sk.n[sk.eltern[sk.nr[n]]]["name"], spur, bild, merk) @ r
            bind.append(m @ np.linalg.inv(sk.ruhe[n]) @ lage)
        return np.einsum("ik,kab,ib->ia", self.w, np.array(bind)[:, :3], np.column_stack([v, np.ones(len(v))]))

    def lage(self, sk, seite):
        """Raum von hand.glb -> Ruhelage am Körper."""
        achsen = np.array([[0, 0, -1], [0, 1, 0], [1, 0, 0]], float)
        l = sk.ruhe["hand_l"][:3, :3]
        l = l / np.linalg.norm(l, axis=0)
        if seite == "r":
            achsen, l = achsen * [[1, 1, -1], [1, 1, 1], [-1, 1, 1]], np.diag([-1, 1, 1]) @ l @ np.diag([-1, 1, 1])
        m = np.eye(4)
        m[:3, :3] = l @ achsen * self.wert["massstab"]
        m[:3, 3] = sk.ruhe["hand_" + seite][:3, 3]
        return m

    def flaechen(self, seite, mit_deckel=False):
        f = self.f if seite == "l" else self.f[:, ::-1]
        if not mit_deckel:
            return f
        r = np.array(self.rand)
        d = np.column_stack([np.full(len(r) - 2, r[0]), r[1:-1], r[2:]])
        return np.vstack([f, d if seite == "l" else d[:, ::-1]])


def umlauf(p, t):
    """Wie oft die Fläche t (n, 3, 3) jeden Punkt umschließt: 1 innen, 0 außen."""
    aus = np.empty(len(p))
    p, t = p.astype("f4"), t.astype("f4")
    for i in range(0, len(p), 200):
        x, y, z = np.moveaxis(t[None] - p[i:i + 200, None, None], (2, 3), (0, 1))  # je Ecke (Achse, Punkt, Dreieck)
        nx, ny, nz = (np.sqrt(a[0] * a[0] + a[1] * a[1] + a[2] * a[2]) for a in (x, y, z))
        punkt = lambda a, b: a[0] * b[0] + a[1] * b[1] + a[2] * b[2]
        oben = x[0] * (y[1] * z[2] - y[2] * z[1]) + x[1] * (y[2] * z[0] - y[0] * z[2]) + x[2] * (y[0] * z[1] - y[1] * z[0])
        aus[i:i + 200] = np.arctan2(oben, nx * ny * nz + punkt(x, y) * nz + punkt(y, z) * nx + punkt(z, x) * ny).sum(1) / (2 * np.pi)
    return aus


def zur_flaeche(p, t):
    """Kürzester Abstand jedes Punkts zur Fläche."""
    a, b, c = t[:, 0], t[:, 1], t[:, 2]
    aus = np.full(len(p), 9.0)
    n = np.cross(b - a, c - a)
    n /= np.maximum(np.linalg.norm(n, axis=1), 1e-15)[:, None]
    for i in range(0, len(p), 400):
        q = p[i:i + 400, None]
        d = ((q - a) * n).sum(2)
        fuss = q - d[..., None] * n
        innen = np.all([(np.cross(y - x, fuss - x) * n).sum(2) >= 0 for x, y in ((a, b), (b, c), (c, a))], axis=0)
        k = np.where(innen, np.abs(d), 9.0)
        for x, y in ((a, b), (b, c), (c, a)):
            s = np.clip(((q - x) * (y - x)).sum(2) / np.maximum(((y - x) ** 2).sum(1), 1e-15), 0, 1)
            k = np.minimum(k, np.linalg.norm(q - x - s[..., None] * (y - x), axis=2))
        aus[i:i + 400] = k.min(1)
    return aus


def proben(v, f):
    """Ecken, Kantenmitten und Flächenmitten."""
    t = v[f]
    return np.vstack([v, t.mean(1), (t[:, 0] + t[:, 1]) / 2, (t[:, 1] + t[:, 2]) / 2, (t[:, 2] + t[:, 0]) / 2])


def drin(p, v, f):
    """(Anzahl der Punkte in der geschlossenen Fläche, größte Tiefe in Metern)."""
    kasten = np.all((p > v.min(0)) & (p < v.max(0)), axis=1)
    p = p[kasten]
    if not len(p):
        return 0, 0.0
    p = p[umlauf(p, v[f]) > .5]
    return len(p), float(zur_flaeche(p, v[f]).max()) if len(p) else 0.0


def ineinander(h, l, r):
    """Beide Richtungen: Punkte der rechten in der linken Hand und umgekehrt."""
    a, b = drin(proben(r, h.f), l, h.flaechen("l", True)), drin(proben(l, h.f), r, h.flaechen("r", True))
    return a[0] + b[0], max(a[1], b[1])


def messen(b):
    return b, *ineinander(h, h.haut(sk, "l", links, spur, b), h.haut(sk, "r", rechts, spur, b))


if __name__ == "__main__":
    koerper, links, rechts = sys.argv[1:4]
    sk = Skelett(koerper, sys.argv[4] if len(sys.argv) > 4 else None)
    h = Haende(koerper)
    jede = float(sys.argv[5]) if len(sys.argv) > 5 else 4
    for clip in ("Stehen", "Sitzen"):
        zeit, spur = sk.spuren(clip)
        schritt = max(1, round(1 / (zeit[1] - zeit[0]) / jede))
        with get_context("fork").Pool(3) as p:  # OPENBLAS_NUM_THREADS=1 setzen, sonst bremsen sich die drei gegenseitig
            m = p.map(messen, range(0, len(zeit), schritt), 1)
        t = np.array([x[2] for x in m]) * 1000
        print(f"{koerper} {clip}: {len(m)} Bilder über {zeit[-1]:.0f} s, steckt höchstens {t.max():.2f} mm (bei {zeit[m[t.argmax()][0]]:.1f} s, {m[t.argmax()][1]} Punkte), "
              f"in {np.mean(t > 1) * 100:.0f} % der Bilder tiefer als 1 mm")
