"""Hand an einen Körper ansetzen: alte Hand abschneiden, Arm auf den Handring führen, Handknochen in die Armmitte.

    python3 ansetzen.py <hand.glb> <körper.glb> <Ziel.glb> <haende.json> [Buendchen=0.682 [<kleid.glb> <Ziel_kleid.glb>]]      (numpy, Pillow)

Der Körper verliert die Hand vollständig; die neue liegt nur einmal in hand.glb und wird im Spiel gesetzt (Handansatz.cs). In
haende.json stehen je Körper Maßstab, Stärke und die Hautfarbe an den 16 Punkten des Handrings, damit die Farbe ohne Sprung in den Arm
übergeht. Die Kleiderdatei trägt dieselbe alte Hand noch einmal und wird mitgeschnitten; ihren Ausweis schreibt danach kleiderausweis.py.
Alles in Metern im Binderaum (x links, y hoch, z vorn). Die Hand sitzt links, rechts wird alles gespiegelt.
"""

import io
import json
import os
import sys

HIER = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HIER, os.path.join(HIER, "..", "koepfe")]
sys.dont_write_bytecode = True

import numpy as np

import skelett as S
from glb_bilder import Glb

ZONE = .055     # so weit läuft der Arm auf den Handring zu
GEWICHT = .035  # so weit teilen sich Unterarm und Hand die Haut, auf beiden Seiten der Naht gleich
ANTEIL = dict(z=.132, h=.132)  # Handlänge je Körperhöhe bei Zwergen und Halblingen, sonst .121 (HA-9)
MANN = .7       # Stärke von Adern, Sehnen, Falten und Relief der Männerhand (HA-8)
FRAU = .2       # Stärke von Adern, Sehnen, Falten und Relief der Frauenhand
RELIEF = .035   # so weit vor der Naht läuft das Relief des Arms aus (die Hand beginnt glatt)
KEGEL = 2.2     # Zunahme des Rings zum Arm hin je Meter
FINGER = ("hand", "thumb", "index", "middle", "ring", "pinky")


def weich(t):
    t = np.clip(t, 0, 1)
    return t * t * (3 - 2 * t)


def handanteil(y):
    """Gewicht der Hand; y = Abstand vom Handring in Metern, plus zu den Fingern."""
    return weich((y + GEWICHT) / (2 * GEWICHT))


def lagen(j):
    """Weltlage je Knoten (Ruhe)."""
    vor = {c: i for i, n in enumerate(j["nodes"]) for c in n.get("children", [])}

    def eigen(n):
        m = np.eye(4)
        q = n.get("rotation", [0, 0, 0, 1])
        m[:3, :3] = S.matrix((q[3], *q[:3])) * np.array(n.get("scale", [1, 1, 1]))
        m[:3, 3] = n.get("translation", [0, 0, 0])
        return m

    def welt(i):
        return (welt(vor[i]) if i in vor else np.eye(4)) @ eigen(j["nodes"][i])
    return [welt(i) for i in range(len(j["nodes"]))], vor


def srgb_lin(a):
    return np.where(a <= .04045, a / 12.92, ((a + .055) / 1.055) ** 2.4)


def lin_srgb(a):
    a = np.maximum(a, 0)
    return np.where(a <= .0031308, a * 12.92, 1.055 * a ** (1 / 2.4) - .055)


def lese(g, i):
    """Werte eines Zugriffs, auch dünn besetzte (Achselformen)."""
    a = g.j["accessors"][i]
    if "sparse" not in a:
        return g.zugriff(i).astype(float)
    x = np.zeros((a["count"], dict(VEC3=3, VEC4=4, VEC2=2)[a["type"]]))
    if "bufferView" in a:
        x[:] = g.zugriff(i)
    s = a["sparse"]
    teil = lambda t, typ, form: np.frombuffer(g.bin, typ, s["count"] * form, g.j["bufferViews"][t["bufferView"]].get("byteOffset", 0) + t.get("byteOffset", 0))
    nr = teil(s["indices"], {5121: "u1", 5123: "<u2", 5125: "<u4"}[s["indices"]["componentType"]], 1)
    x[nr] = teil(s["values"], "<f4", x.shape[1]).reshape(-1, x.shape[1])
    return x


def setze(g, i, x):
    """Zugriff neu schreiben; dünn besetzte werden voll."""
    a = g.j["accessors"][i]
    a.pop("sparse", None)
    a.setdefault("bufferView", 0)
    g.zugriff_neu(i, x)


def umfang(p, f, ort, r, y):
    """Umfang und Maße des Arms im Schnitt senkrecht zur Hand, y Meter vor (minus) dem Handring."""
    q = (p - ort) @ r
    nah = np.linalg.norm(q, axis=1) < .4
    lang, pkt = 0, []
    for t in f[nah[f].all(1)]:
        e, s = q[t], []
        for i in range(3):
            a, b = e[i], e[(i + 1) % 3]
            if (a[1] - y) * (b[1] - y) < 0:
                s.append(a + (b - a) * (a[1] - y) / (a[1] - b[1]))
        if len(s) == 2:
            lang += np.linalg.norm(s[0] - s[1])
            pkt += s
    return lang * 1000, np.ptp(np.array(pkt), 0)[[0, 2]] * 1000


class Haut:
    """Hautfläche mit allen Eckenwerten; neue Ecken entstehen auf Kanten zwischen zweien."""

    def __init__(self, g, prim):
        self.g, self.prim = g, prim
        self.zug = {(None, k): i for k, i in prim["attributes"].items()}
        for t, z in enumerate(prim.get("targets", [])):
            self.zug |= {(t, k): i for k, i in z.items()}
        self.a = {k: lese(g, i) for k, i in self.zug.items()}
        self.f = g.zugriff(prim["indices"]).reshape(-1, 3).astype(int)
        nr = self.a.pop((None, "JOINTS_0")).astype(int)
        w = self.a.pop((None, "WEIGHTS_0"))
        self.w = np.zeros((len(w), len(g.j["skins"][0]["joints"])))
        np.add.at(self.w, (np.arange(len(w))[:, None], nr), w)
        self.neu = {}

    @property
    def p(self):
        return self.a[None, "POSITION"]

    def teile(self, a, b, t):
        """Neue Ecke auf der Kante a-b (Anteil t von b)."""
        k = (a, b, round(t, 9))
        if k not in self.neu:
            self.neu[k] = len(self.w)
            for n, x in self.a.items():
                self.a[n] = np.vstack([x, x[a] * (1 - t) + x[b] * t])
            self.w = np.vstack([self.w, self.w[a] * (1 - t) + self.w[b] * t])
        return self.neu[k]

    def schneide(self, d):
        """Alles mit d > 0 weg, die Schnittlinie wird sauber neu angelegt."""
        aus = []
        d = np.where(np.abs(d) < 1e-6, 0, d)
        for q in self.f:
            e = d[q]
            if (e <= 0).all():
                aus.append(q)
                continue
            if (e >= 0).all():
                continue
            r = []
            for i in range(3):
                a, b = q[i], q[(i + 1) % 3]
                if d[a] <= 0:
                    r.append(a)
                if d[a] * d[b] < 0:
                    lo, hi = min(a, b), max(a, b)
                    r.append(self.teile(lo, hi, d[lo] / (d[lo] - d[hi])))
            aus += [(r[0], r[i], r[i + 1]) for i in range(1, len(r) - 1)]
        self.f = np.array(aus)

    def raeume(self):
        """Unbenutzte Ecken entfernen."""
        b, neu = np.unique(self.f, return_inverse=True)
        self.f = neu.reshape(-1, 3)
        self.a = {k: x[b] for k, x in self.a.items()}
        self.w = self.w[b]

    def wenden(self, ab):
        """Umgeklappte Splitter am Ärmelende (|x| > ab; von hinten zu sehen, im Spiel ein Schlitz): Spitze über die lange Kante zurückschieben."""
        n, p = self.a[None, "NORMAL"], self.p

        def flach(t):
            k = np.cross(p[t[1]] - p[t[0]], p[t[2]] - p[t[0]])
            return n[t].mean(0) @ k / np.linalg.norm(k) if np.linalg.norm(k) > 1e-9 else 1
        for t in [t for t in self.f if np.abs(p[t][:, 0]).min() > ab and flach(t) < 0]:
            i = max(range(3), key=lambda i: np.linalg.norm(p[t[i - 1]] - p[t[i - 2]]))  # Spitze gegenüber der längsten Kante
            a, b, c = t[i], t[(i + 1) % 3], t[(i + 2) % 3]
            kante = (p[c] - p[b]) / np.linalg.norm(p[c] - p[b])
            fuss = p[b] + kante * ((p[a] - p[b]) @ kante)
            zwillinge = np.linalg.norm(p - p[a], axis=1) < 1e-6
            um = [x for x in self.f if zwillinge[x].any()]
            alt, vorher = p[zwillinge].copy(), min(map(flach, um))
            p[zwillinge] = fuss + (fuss - p[a]) / max(np.linalg.norm(fuss - p[a]), 1e-9) * .0003
            print("  Splitter bei", p[a].round(3), "kleinster Kosinus", round(vorher, 2), "zu", round(min(map(flach, um)), 2))
            if min(map(flach, um)) <= vorher:
                p[zwillinge] = alt

    def zurueck(self):
        g = self.g
        for k in ((None, "NORMAL"), (None, "TANGENT")):
            if k in self.a:
                x = self.a[k]
                x[:, :3] /= np.maximum(np.linalg.norm(x[:, :3], axis=1), 1e-9)[:, None]
                if k[1] == "TANGENT":
                    x[:, 3] = np.where(x[:, 3] < 0, -1, 1)
        for k, x in self.a.items():
            setze(g, self.zug[k], x)
        o = np.argsort(-self.w, axis=1)[:, :4]
        w = np.take_along_axis(self.w, o, 1)
        g.zugriff_neu(self.zug[None, "JOINTS_0"], np.where(w > 0, o, 0))
        g.zugriff_neu(self.zug[None, "WEIGHTS_0"], w / w.sum(1, keepdims=True))
        g.zugriff_neu(self.prim["indices"], self.f)


def ringradius(ring, richtung):
    """Abstand vom Mittelpunkt zur Kante des Handrings (16-Eck) in Richtung (x, z)."""
    a, b = ring, np.roll(ring, -1, 0)
    e = b - a
    kreuz = lambda u, w: u[..., 0] * w[..., 1] - u[..., 1] * w[..., 0]
    nenner = kreuz(richtung[:, None], e[None])
    with np.errstate(divide="ignore", invalid="ignore"):
        r = kreuz(a, e)[None] / nenner
        s = kreuz(a[None], richtung[:, None]) / nenner
    gut = (s >= -1e-9) & (s <= 1 + 1e-9) & (r > 0)
    return np.where(gut, r, np.inf).min(1)


def kanten_rand(f, ort):
    """Randkanten des verschweißten Netzes als Eckpaare (a, b) samt Dreieck; Nähte der Abwicklung zählen nicht als Rand."""
    z = {}
    for d, q in enumerate(f):
        for i in range(3):
            a, b = q[i], q[(i + 1) % 3]
            z.setdefault(frozenset((ort[a], ort[b])), []).append((a, b, d))
    return [x[0] for k, x in z.items() if len(x) == 1 and len(k) == 2]


def orte(p, stufe=2e-5):
    return np.unique(np.round(p / stufe).astype(np.int64), axis=0, return_inverse=True)[1].ravel()


def setze_seite(haut, lage, ring, ringnormalen, knochen, unterarm, gerade=None):
    """Eine Seite: lage = Handraum im Körper (4x4, Meter, ohne Maßstab), ring = 16 Punkte (x, z) im Handraum, Ebene y = 0,
    unterarm = Länge des Unterarms in Metern, gerade = Mittellinie des Arms (für das Kleid die der Haut, sonst selbst gemessen).

    Rückgabe: Mitte des Rings im Körper, mittlere Hautfarbe-UV je Ringpunkt.
    """
    r, zelle = lage[:3, :3], lage[:3, 3]
    zone = ZONE * min(1, max(.5, unterarm / .2))  # kurzer Arm: kürzer angleichen, sonst wird er hinter der Naht dünner
    q = (haut.p - zelle) @ r
    nahe = np.linalg.norm(q, axis=1) < .45

    def schnittmitte(y):
        s = []
        for t in haut.f[nahe[haut.f].all(1)]:
            e = q[t]
            for i in range(3):
                a, b = e[i], e[(i + 1) % 3]
                if (a[1] - y) * (b[1] - y) < 0:
                    s.append(a + (b - a) * (a[1] - y) / (a[1] - b[1]))
        s = np.array(s)
        return (s.min(0) + s.max(0))[[0, 2]] / 2, np.ptp(s, axis=0)[[0, 2]]
    if gerade is None:
        ys = np.array([-.15, -.13, -.11, -.09, -.07]) * min(1, unterarm / .2)  # kurzer Arm: nicht hinter den Ellbogen greifen
        ab = np.array([schnittmitte(y)[0] for y in ys])
        gerade = np.array([np.polyfit(ys, ab[:, i], 1) for i in (0, 1)])
    linie = lambda y: np.stack([gerade[0, 0] * y + gerade[0, 1], gerade[1, 0] * y + gerade[1, 1]], -1)
    vorher = {round(-1000 * y): (schnittmitte(y)[1] * 1000).round(1).tolist() for y in (-.02, -.04, -.06)}

    knapp = nahe & (np.abs(q[:, 1]) < .0008)  # sonst bleiben hauchdünne Dreiecke neben dem Schnitt
    haut.a[None, "POSITION"][knapp] -= np.outer(q[knapp, 1], r[:, 1])
    q[knapp, 1] = 0
    haut.schneide(np.where(nahe, q[:, 1], -1))
    haut.raeume()
    q = (haut.p - zelle) @ r
    nahe = np.linalg.norm(q, axis=1) < .45

    # Ringecken auf der Schnittlinie anlegen
    mitte = linie(0.0)
    winkel = np.arctan2(ring[:, 1], ring[:, 0])
    ecken = {}
    for _ in range(8):  # ein Dreieck kann mehrere Ringecken tragen, je Runde kommt eine dazu
        rand = [(a, b, d) for a, b, d in kanten_rand(haut.f, orte(haut.p)) if nahe[a] and nahe[b] and abs(q[a, 1]) < 1e-5 and abs(q[b, 1]) < 1e-5]
        fertig, weg, dazu = set(), set(), []
        for a, b, d in rand:
            pa, pb = q[a][[0, 2]] - mitte, q[b][[0, 2]] - mitte
            for k in range(16):
                ri = np.array([np.cos(winkel[k]), np.sin(winkel[k])])
                ka, kb = pa[0] * ri[1] - pa[1] * ri[0], pb[0] * ri[1] - pb[1] * ri[0]
                if ka * kb >= 0 or (pa + pb) @ ri <= 0 or d in fertig or min(abs(ka), abs(kb)) < 2e-5:
                    continue
                m = haut.teile(a, b, ka / (ka - kb))
                c = next(x for x in haut.f[d] if x not in (a, b))
                weg.add(d)
                fertig.add(d)
                dazu += [(a, m, c), (m, b, c)]
        if not dazu:
            break
        haut.f = np.vstack([np.delete(haut.f, sorted(weg), 0), dazu])
        q = (haut.p - zelle) @ r
        nahe = np.linalg.norm(q, axis=1) < .45

    # Randecken auf die nächste Ringecke legen; doppelte fallen zusammen
    rand = {i for a, b, d in kanten_rand(haut.f, orte(haut.p)) for i in (a, b) if nahe[i] and abs(q[i, 1]) < 1e-5}
    ortn = orte(haut.p)
    am = sorted(i for i in range(len(haut.p)) if ortn[i] in {ortn[x] for x in rand})
    w = np.array([np.arctan2(*(q[i][[0, 2]] - mitte)[::-1]) for i in am])
    ab = np.abs((w[:, None] - winkel[None] + np.pi) % (2 * np.pi) - np.pi)
    zu = ab.argmin(1)
    assert set(zu) == set(range(16)), sorted(set(range(16)) - set(zu))
    ecke = dict(zip(am, zu))
    besser = {}
    for i, k, x in zip(am, zu, ab.min(1)):
        besser.setdefault(k, []).append((x, i))
    ersatz = np.arange(len(haut.p))
    uv = haut.a[None, "TEXCOORD_0"]
    webe = haut.a.get((None, "TEXCOORD_3"), np.zeros((len(uv), 2)))  # Webmaß des Kleids: hat eigene Nähte, dort bleiben die Ecken getrennt
    for k, l in besser.items():
        l.sort()
        for x, i in l[1:]:  # gleiche Stelle im Hautbild: dieselbe Ecke, sonst bleibt sie als Nahtzwilling
            for _, b in l:
                if b != i and ersatz[b] == b and np.linalg.norm(uv[b] - uv[i]) < .012 and np.linalg.norm(webe[b] - webe[i]) < .05:
                    ersatz[i] = b
                    break
    haut.f = ersatz[haut.f]
    f = haut.f
    haut.f = f[(f[:, 0] != f[:, 1]) & (f[:, 1] != f[:, 2]) & (f[:, 0] != f[:, 2])]

    # Arm auf den Ring führen
    s = -q[:, 1]
    m = linie(q[:, 1])
    d = q[:, [0, 2]] - m
    lang = np.maximum(np.linalg.norm(d, axis=1), 1e-9)
    t = np.where(nahe & (s < zone) & (s > -1e-4), 1 - weich(s / zone), 0)
    i = np.nonzero(t)[0]
    ziel = m[i] + d[i] / lang[i][:, None] * (ringradius(ring, d[i] / lang[i][:, None]) * (1 + KEGEL * s[i]))[:, None]
    q[i] = np.column_stack([q[i, 0] * (1 - t[i]) + ziel[:, 0] * t[i], q[i, 1], q[i, 2] * (1 - t[i]) + ziel[:, 1] * t[i]])
    for i, k in ecke.items():
        q[i] = (mitte[0] + ring[k, 0], 0, mitte[1] + ring[k, 1])
    haut.a[None, "POSITION"] = np.where(nahe[:, None], q @ r.T + zelle, haut.p)
    for (z, n), x in haut.a.items():  # Achselformen wirken am Handgelenk nicht
        if z is not None and n in ("POSITION", "NORMAL", "TANGENT"):
            x *= (1 - np.where(nahe, weich((zone * 2 - s) / zone), 0))[:, None]
    # flache Dreiecke, die beim Zusammenlegen entstanden sind
    p = haut.p
    ortn = orte(p)
    f = ortn[haut.f]
    haut.f = haut.f[(f[:, 0] != f[:, 1]) & (f[:, 1] != f[:, 2]) & (f[:, 0] != f[:, 2])]

    # Normalen: nah am Ring aus der neuen Form, an der Naht genau die der Hand
    v = p[haut.f]
    fn = np.cross(v[:, 1] - v[:, 0], v[:, 2] - v[:, 0])
    summe = np.zeros((ortn.max() + 1, 3))
    for i in range(3):
        np.add.at(summe, ortn[haut.f[:, i]], fn)
    neu = summe[ortn]
    neu /= np.maximum(np.linalg.norm(neu, axis=1), 1e-12)[:, None]
    n = haut.a[None, "NORMAL"]
    k = np.where(nahe, weich((zone + .01 - s) / .03), 0)[:, None]
    n = n * (1 - k) + neu * k
    band = np.where(nahe & (s < .012), 1 - weich(s / .012), 0)[:, None]
    wi = np.arctan2(q[:, 2] - m[:, 1], q[:, 0] - m[:, 0])
    # Ringnormale in Richtung wi: zwischen den beiden Nachbarecken
    reihe = np.argsort(winkel)
    rn = np.stack([np.interp(wi, winkel[reihe], ringnormalen[reihe, c], period=2 * np.pi) for c in range(3)], 1)
    n = n * (1 - band) + (rn @ r.T) * band
    haut.a[None, "NORMAL"] = n / np.maximum(np.linalg.norm(n, axis=1), 1e-9)[:, None]
    for i, kk in ecke.items():
        haut.a[None, "NORMAL"][i] = r @ ringnormalen[kk]

    # Gewichte: Hand und Unterarm teilen sich die Naht, alte Fingeranteile gehen an den Unterarm
    arm, hand, alte = knochen
    weg = haut.w[:, alte].sum(1) * nahe
    haut.w[np.ix_(nahe, alte)] = 0
    haut.w[:, arm] += weg
    # Reste fremder Knochen (kleine Völker, unter 1 %) laufen zum Ring hin aus: Die Hand kennt sie nicht, die Naht klaffte sonst gebeugt
    fremd = np.setdiff1d(np.arange(haut.w.shape[1]), (arm, hand))
    rest = haut.w[:, fremd] * np.where(nahe & (s > -1e-4), 1 - weich(s / zone), 0)[:, None]
    haut.w[:, fremd] -= rest
    haut.w[:, arm] += rest.sum(1)
    ha = np.where(nahe, handanteil(-s), 0)
    haut.w *= (1 - ha)[:, None]
    haut.w[:, hand] += ha

    farben = [[uv[i] for i in ecke if ecke[i] == k and ersatz[i] == i] for k in range(16)]
    haut.raeume()
    return zelle + r @ np.array([mitte[0], 0, mitte[1]]), farben, vorher, gerade


def naht_malen(haut, seiten, farbe, relief):
    """Haut des Arms vor der Naht: Relief läuft aus, die Farbe geht auf den letzten 12 mm in die der Hand am Ring über.

    farbe, relief: Bilder als Zahlen (0 bis 1, Farbe linear), werden geändert. seiten: je Seite Drehung, Ringmitte, Ringpunkte (x, z), 16 Farben."""
    uv, p = haut.a[None, "TEXCOORD_0"], haut.p
    for bild, breite, ziel in ((farbe, .012, None), (relief, RELIEF, np.array([.5, .5, 1.]))):
        hoch, quer = bild.shape[:2]
        voll = np.zeros((hoch, quer))
        neu = np.zeros_like(bild)
        for r, mitte, ring, toene in seiten:
            q = (p - mitte) @ r
            w = np.unwrap(np.arctan2(ring[:, 1], ring[:, 0]))
            t3 = np.concatenate([toene] * 3)
            w3 = np.concatenate([w - 2 * np.pi, w, w + 2 * np.pi])
            nah = (np.linalg.norm(q, axis=1) < .3) & (q[:, 1] > -breite - .03)
            for t in haut.f[nah[haut.f].all(1)]:
                u = uv[t] % 1 * (quer, hoch) - .5
                lo, hi = np.floor(u.min(0) - 2).astype(int), np.ceil(u.max(0) + 2).astype(int) + 1
                if (hi - lo).max() > 600:
                    continue
                x, y = np.meshgrid(np.arange(lo[0], hi[0]), np.arange(lo[1], hi[1]))
                m = np.column_stack([u[1] - u[0], u[2] - u[0]])
                if abs(np.linalg.det(m)) < 1e-9:
                    continue
                b = (np.stack([x - u[0, 0], y - u[0, 1]], -1)) @ np.linalg.inv(m).T
                b = np.dstack([1 - b.sum(-1), b])
                rand = 2 / max(np.sqrt(abs(np.linalg.det(m))), 1)  # zwei Bildpunkte über den Rand, gegen Farbsäume beim Verkleinern
                ok = (b > -rand).all(-1) & (x >= 0) & (y >= 0) & (x < quer) & (y < hoch)
                ort = b[ok] @ q[t]
                a = weich(1 + ort[:, 1] / breite)
                yy, xx = y[ok], x[ok]
                besser = a > voll[yy, xx]
                yy, xx, a, ort = yy[besser], xx[besser], a[besser], ort[besser]
                voll[yy, xx] = a
                if ziel is not None:
                    neu[yy, xx] = ziel
                else:
                    winkel = np.arctan2(ort[:, 2], ort[:, 0])
                    neu[yy, xx] = np.column_stack([np.interp(winkel, w3, t3[:, c]) for c in range(3)])
        # Reste der alten Hand neben der Schnittkante: Zielwert ein Stück weiterziehen
        for _ in range(6):
            for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
                v = np.roll(voll, (dy, dx), (0, 1))
                frei = (voll == 0) & (v > .97)
                voll[frei] = v[frei]
                neu[frei] = np.roll(neu, (dy, dx), (0, 1))[frei]
        bild += (neu - bild) * voll[..., None]


def main():
    from PIL import Image  # erst hier: das Python von Blender hat kein Pillow

    from ausgeben import breite_gelenke, form_zu
    a = sys.argv[1:]
    schnitt = float(a[4]) if len(a) > 4 else .682
    g = Glb(a[1])
    j = g.j
    name = os.path.splitext(os.path.basename(a[1]))[0]
    hand = Glb(a[0])
    ha = hand.j["meshes"][0]["primitives"][0]["attributes"]
    ov, on, ou, o2 = (hand.zugriff(ha[k]).astype(float) for k in ("POSITION", "NORMAL", "TEXCOORD_0", "TEXCOORD_1"))
    ringecken = [np.nonzero((o2[:, 1] == 0) & (np.abs((o2[:, 0] * 16 - k + 8) % 16 - 8) < 1e-3))[0] for k in range(16)]
    ton = srgb_lin(np.asarray(Image.open(a[0].replace("hand.glb", "hand_ton.png")).convert("RGB"), float) / 255)
    welt, vor = lagen(j)
    knoten = {n.get("name"): i for i, n in enumerate(j["nodes"])}
    gelenke = [j["nodes"][i]["name"] for i in j["skins"][0]["joints"]]
    netz = next(n for n in j["nodes"] if "mesh" in n and j["meshes"][n["mesh"]]["name"].endswith("_N7D"))
    prim = j["meshes"][netz["mesh"]]["primitives"][0]
    haut = Haut(g, prim)
    hoehe, breit = GROESSEN[name]
    mass = ANTEIL.get(name[0], .121) * hoehe / .190
    hm = hand.j["meshes"][0]
    zusatz = lambda k: lese(hand, hm["primitives"][0]["targets"][hm["extras"]["targetNames"].index(k)]["POSITION"])
    ov = ov + zusatz(form_zu(breit)) * (breit - 1)
    gelenk = S.stellung()
    gelenk[:, :3, 3] += breite_gelenke(gelenk, form_zu(breit)) * (breit - 1)
    # Handraum aus dem Handknochen: x Daumenseite, y Finger, z Handrücken (Knochen: x innen, y längs, z Daumen)
    um = np.array([[0, 0, -1.], [0, 1, 0], [1, 0, 0]])  # Spalten = Handachsen im Knochenraum
    spiegel = np.diag([-1., 1, 1])

    def seitenlage(seite):
        """Handraum links oder rechts; Nullpunkt auf der Knochenachse in der Ebene der Bündchenkante."""
        lage = np.eye(4)
        lage[:3, :3] = welt[knoten["hand_l"]][:3, :3] @ um
        lage[:3, :3] /= np.linalg.norm(lage[:3, :3], axis=0)
        if seite == "r":
            lage[:3, :3] = spiegel @ lage[:3, :3]  # links gespiegelt, darum mit umgekehrtem Umlaufsinn
        ort = welt[knoten["hand_" + seite]][:3, 3]
        lage[:3, 3] = ort + lage[:3, 1] * (schnitt * (1 if seite == "l" else -1) - ort[0]) / lage[0, 1]
        return lage

    # Handring auf den Umfang bringen, den der Arm dort bisher hatte: Die Hand darf größer werden, das Handgelenk nicht
    lang = lambda x: np.linalg.norm(x - np.roll(x, 1, 0), axis=1).sum() * mass * 1000
    arm = np.mean([umfang(haut.p, haut.f, x[:3, 3], x[:3, :3], -.002)[0] for x in map(seitenlage, "lr")])
    ringe = [lang(np.array([z[k[0]] for k in ringecken])) for z in (ov, ov + zusatz("gelenk"))]
    weite = round(float(1 + (arm - ringe[0]) / (ringe[1] - ringe[0])), 4)
    print(name, f"Arm am Bündchen {arm:.0f} mm, Handring ohne Ausgleich {ringe[0]:.0f} mm, Weite {weite}")
    ov = ov + zusatz("gelenk") * (weite - 1)
    form = np.array([ov[k[0]] for k in ringecken]) * mass
    yr = form[:, 1].mean()
    kreis = form[:, [0, 2]]
    versatz = (kreis.min(0) + kreis.max(0)) / 2
    normalen = np.array([on[k[0]] for k in ringecken])
    bild = np.asarray(Image.open(io.BytesIO(g.bild_bytes(j["textures"][j["materials"][prim["material"]]["pbrMetallicRoughness"]["baseColorTexture"]["index"]]["source"]))).convert("RGB"), float) / 255
    bild = srgb_lin(bild)
    stoff = j["materials"][prim["material"]]
    nr_farbe, nr_relief = (j["textures"][t["index"]]["source"] for t in (stoff["pbrMetallicRoughness"]["baseColorTexture"], stoff["normalTexture"]))
    relief = np.asarray(Image.open(io.BytesIO(g.bild_bytes(nr_relief))).convert("RGB"), float) / 255
    seiten, aermel = [], []

    def farbe(uv, bild=bild, r=5):
        x, y = int(uv[0] % 1 * bild.shape[1]), int(uv[1] % 1 * bild.shape[0])
        return np.median(bild[max(y - r, 0):y + r + 1, max(x - r, 0):x + r + 1].reshape(-1, 3), 0)

    eintrag = dict(massstab=round(mass, 4), breite=breit, gelenk=weite, staerke=MANN if name.split("_")[1][0] == "m" else FRAU)
    neu = [m.copy() for m in welt]
    drehung = {}
    for seite in "lr":
        lage = seitenlage(seite)  # Höhe und Tiefe rückt setze_seite in die Armmitte
        ort = lage[:3, 3].copy()
        nr = [gelenke.index(f"{k}_{seite}") for k in ("lowerarm", "hand")]
        alte = [i for i, x in enumerate(gelenke) if x.endswith("_" + seite) and x.split("_")[0] in FINGER]
        unterarm = np.linalg.norm(welt[knoten["hand_" + seite]][:3, 3] - welt[knoten["lowerarm_" + seite]][:3, 3])
        print(name, seite, f"Unterarm {unterarm * 1000:.0f} mm")
        mitte, uvs, vorher, gerade = setze_seite(haut, lage, kreis - versatz, normalen, (*nr, alte), unterarm)
        aermel.append((lage, kreis - versatz, normalen, unterarm, gerade))
        seiten.append((lage[:3, :3], mitte, kreis - versatz, np.array([np.mean([farbe(u) for u in x], 0) for x in uvs])))
        eintrag["ring_" + seite] = [(np.mean([farbe(u) for u in x], 0) / np.mean([farbe(ou[i], ton, 2) for i in k], 0)).round(4).tolist() for x, k in zip(uvs, ringecken)]
        print(name, seite, "Ringmitte rückt um", ((mitte - ort) * 1000).round(1), "mm; Arm vorher Breite x Höhe bei 20/40/60 mm:", vorher)
        # Nullpunkt der Hand
        null = mitte - lage[:3, :3] @ np.array([versatz[0], yr, versatz[1]])
        k = knoten["hand_" + seite]
        neu[k][:3, 3] = null
        for i, x in enumerate(S.KNOCHEN[1:], 1):
            b = knoten[x[:-1] + seite]
            m = gelenk[i].copy()
            m[:3, 3] *= mass / 1000
            alt = welt[knoten[x]][:3, :3]
            soll = lage[:3, :3] @ m[:3, :3] if seite == "l" else None
            if seite == "l":
                neu[b][:3, :3] = soll
                drehung[x] = soll
            else:  # gespiegelte Lage, Achsen gezählt wie bisher auf der rechten Seite
                c = np.round(alt.T @ spiegel @ welt[b][:3, :3])
                assert np.allclose(np.abs(c).sum(0), 1), (x, c)
                neu[b][:3, :3] = spiegel @ drehung[x] @ c
            neu[b][:3, 3] = null + lage[:3, :3] @ m[:3, 3]
    naht_malen(haut, seiten, bild, relief)
    haut.zurueck()

    alt = {i: dict(n) for i, n in enumerate(j["nodes"])}
    lage_neu = {n["name"]: neu[i] for i, n in enumerate(j["nodes"]) if not np.allclose(neu[i], welt[i], atol=1e-9)}
    ruhelage(g, lage_neu)
    if len(a) > 5:
        kleid(a[5], a[6], aermel, lage_neu)
    fing = {i for i, n in enumerate(j["nodes"]) if n.get("name", "").endswith(("_l", "_r")) and n["name"].split("_")[0] in FINGER[1:]}
    for an in j["animations"]:
        raus = [c for c in an["channels"] if c["target"]["node"] in fing]
        an["channels"] = [c for c in an["channels"] if c["target"]["node"] not in fing]
        for c in an["channels"]:
            i = c["target"]["node"]
            if c["target"]["path"] == "translation" and j["nodes"][i].get("name") in ("hand_l", "hand_r"):
                o = an["samplers"][c["sampler"]]["output"]
                x = g.zugriff(o).astype(float) + np.array(j["nodes"][i]["translation"]) - np.array(alt[i].get("translation", [0, 0, 0]))
                g.zugriff_neu(o, x)
        print(name, an["name"], "Fingerspuren entfernt:", len(raus))
    packe(g)
    ersatz = {}
    for nr, x in ((nr_farbe, lin_srgb(bild)), (nr_relief, relief)):
        aus = io.BytesIO()
        Image.fromarray(np.round(x.clip(0, 1) * 255).astype(np.uint8)).save(aus, "PNG", optimize=True)
        ersatz[nr] = (aus.getvalue(), "image/png")
    g.schreiben(a[2], ersatz)
    daten = json.load(open(a[3])) if os.path.exists(a[3]) else {}
    eintrag["ton"] = np.exp(np.log(np.array(eintrag["ring_l"] + eintrag["ring_r"])).mean(0)).round(4).tolist()
    daten.setdefault("koerper", {})[name] = eintrag
    json.dump(daten, open(a[3], "w"), ensure_ascii=False, indent=1)
    print(name, "Maßstab", round(mass, 3), "Hand", round(mass * 190), "mm, Dreiecke Haut", len(haut.f), "Datei", os.path.getsize(a[2]))


def ruhelage(g, neu):
    """Knochen umstellen (neu = Lage im Körper je Name): Ruhelage und Bindung, die Haut bleibt liegen."""
    j = g.j
    welt, vor = lagen(j)
    ziel = [neu.get(n.get("name"), welt[i]) for i, n in enumerate(j["nodes"])]
    inv = g.zugriff(j["skins"][0]["inverseBindMatrices"]).reshape(-1, 4, 4).transpose(0, 2, 1).astype(float).copy()
    for i, n in enumerate(j["nodes"]):
        if n.get("name") not in neu:
            continue
        e = np.linalg.inv(ziel[vor[i]]) @ ziel[i]
        gr = np.linalg.norm(e[:3, :3], axis=0)
        q = S.quat(e[:3, :3] / gr)
        n["translation"], n["rotation"] = [float(x) for x in e[:3, 3]], [float(x) for x in (*q[1:], q[0])]
        if "scale" in n:
            n["scale"] = [float(x) for x in gr]
    for k, i in enumerate(j["skins"][0]["joints"]):
        if j["nodes"][i].get("name") in neu:
            inv[k] = np.linalg.inv(ziel[i]) @ welt[i] @ inv[k]
    g.zugriff_neu(j["skins"][0]["inverseBindMatrices"], inv.transpose(0, 2, 1))


def kleid(ein, aus, aermel, neu):
    """Dieselbe alte Hand aus der Kleiderdatei schneiden: Das Oberteil ist die angehobene Haut und trägt sie noch einmal. Der Ärmel endet genau auf dem Handring."""
    g = Glb(ein)
    j = g.j
    oben = next(m for m in j["meshes"] if m["name"] == "Oberteil")
    prim = max(oben["primitives"], key=lambda p: np.abs(lese(g, p["attributes"]["POSITION"])[:, 0]).max())
    haut = Haut(g, prim)
    namen = [j["nodes"][i]["name"] for i in j["skins"][0]["joints"]]
    vorher = len(haut.f)
    for seite, (lage, ring, normalen, unterarm, gerade) in zip("lr", aermel):
        nr = [namen.index(f"{k}_{seite}") for k in ("lowerarm", "hand")]
        alte = [i for i, x in enumerate(namen) if x.endswith("_" + seite) and x.split("_")[0] in FINGER]
        setze_seite(haut, lage, ring, normalen, (*nr, alte), unterarm, gerade)
    haut.wenden(np.abs(haut.p[:, 0]).max() - .09)
    haut.zurueck()
    ruhelage(g, neu)
    packe(g)
    g.schreiben(aus, {})
    print(os.path.basename(aus), "Dreiecke Oberteil", vorher, "zu", len(haut.f), "Datei", os.path.getsize(aus))


def packe(g):
    """Unbenutzte Puffer, Zugriffe und Spuren entfernen."""
    j = g.j
    for an in j.get("animations", []):
        nr = sorted({c["sampler"] for c in an["channels"]})
        an["samplers"] = [an["samplers"][i] for i in nr]
        for c in an["channels"]:
            c["sampler"] = nr.index(c["sampler"])
    zug = {s["inverseBindMatrices"] for s in j.get("skins", [])}
    for m in j.get("meshes", []):
        for p in m["primitives"]:
            zug |= {p["indices"], *p["attributes"].values()} | {i for t in p.get("targets", []) for i in t.values()}
    zug |= {s[k] for an in j.get("animations", []) for s in an["samplers"] for k in ("input", "output")}
    neu = {a: i for i, a in enumerate(sorted(zug))}
    j["accessors"] = [j["accessors"][a] for a in sorted(zug)]
    for s in j.get("skins", []):
        s["inverseBindMatrices"] = neu[s["inverseBindMatrices"]]
    for m in j.get("meshes", []):
        for p in m["primitives"]:
            p["indices"] = neu[p["indices"]]
            for t in [p["attributes"], *p.get("targets", [])]:
                for k in t:
                    t[k] = neu[t[k]]
    for an in j.get("animations", []):
        for s in an["samplers"]:
            s["input"], s["output"] = neu[s["input"]], neu[s["output"]]
    traeger = [x for x in j["accessors"] if "bufferView" in x] + j.get("images", [])
    traeger += [x["sparse"][k] for x in j["accessors"] if "sparse" in x for k in ("indices", "values")]
    sicht = sorted({x["bufferView"] for x in traeger})
    neu = {a: i for i, a in enumerate(sicht)}
    j["bufferViews"] = [j["bufferViews"][a] for a in sicht]
    for x in traeger:
        x["bufferView"] = neu[x["bufferView"]]


GROESSEN = dict(m_m1=(1.804, 1.0), m_w1=(1.663, .95), e_m1=(1.980, .91), e_w1=(1.881, .87),
                z_m1=(1.325, 1.12), z_w1=(1.283, 1.08), h_m1=(1.100, 1.06), h_w1=(1.046, 1.01))  # Körperhöhe in m und Breitenform, Bauplan a.3

if __name__ == "__main__":
    main()
