"""Raumfiguren (N2-12, Weg 2, Teil 1): überträgt Haltungen der alten Passantenfigur auf einen Stufe-20-Körper und misst den Sitz.

    python raumbewegungen.py AUSGABEORDNER [--kleid=STAMM]

Liest assets/modelle/figuren/probe/passant_probe.glb (Clips „Sitzen“ und „Stehen“) und koerper/m_m1.glb, ändert beide nicht. Schreibt neu
    m_m1.glb           Zielskelett ohne Netze mit beiden Clips (im Spiel figuren/bewegungen/m_m1.glb)
    raumsitz_m_m1.json Sitzmaße und Saumlage der Sitzhaltung (im Spiel daten/raumsitz_m_m1.json)
    m_m1_raum.json/.bin  mit --kleid: Ausgabe der Kleiderprobe plus beide Haltungen, für g1_bilder_laufzeit.py und die Kontaktmessung
STAMM ist die Ausgabe von game/scripts/Kleiderprobe.cs ohne Endung (--arten=0). Vorhandene Dateien werden nicht überschrieben.
Danach haende/fingerspuren.py laufen lassen: Die Finger stellt im Spiel allein die gemeinsame Hand (Handansatz.cs).

Gerechnet wird direkt auf den glTF-Daten (numpy, ohne Blender), deshalb gibt es keine Umrechnung der Knochenachsen:
  1. Drehung jedes Quellknochens relativ zu seiner Ruhe in Modellachsen, auf die Ruhe des Ziels angewandt. Hände und Finger zeigen im
     Stehen wie in der Quelle (Ruhe beider Skelette aufeinander gedreht), im Sitzen liegen sie flach auf den Schenkeln. Keine Quelllänge wird übernommen.
  2. Becken: im Sitzen so hoch, dass das Gesäß 1 cm über der Sitzfläche liegt und die Sohlen am Boden stehen, sonst wie in der Quelle.
  3. Beine und Arme mit zwei Gelenken auf Knöchel und Handgelenk gestellt, Knie- und Ellbogenachse aus der Quelle.
"""
import json
import os
import struct
import sys
from pathlib import Path
import numpy as np

sys.dont_write_bytecode = True
D = Path(__file__).resolve().parent
sys.path.insert(0, str(D))
GAME = D.parents[1] / "game"
FIG = GAME / "assets/modelle/figuren"
ID = os.environ.get("RAUM_KOERPER", "m_m1")  # raumhaltung/basis.py rechnet mit m_w1
SITZFLAECHE, LUFT, KANTE = .44, .01, .175      # FigurenBaukasten.Sitzflaeche, SitzLuft und Vorderkante der Stubenbank
TYP = {5121: "u1", 5123: "<u2", 5125: "<u4", 5126: "<f4"}
BREIT = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}
X = np.array([1., 0, 0])
OBEN = np.array([0, 1., 0])


def unit(v):
    return v / np.linalg.norm(v)


def matrix(q):
    x, y, z, w = unit(np.asarray(q, float))
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def quat(m):
    k = np.array([[m[0, 0] - m[1, 1] - m[2, 2], 0, 0, 0], [m[0, 1] + m[1, 0], m[1, 1] - m[0, 0] - m[2, 2], 0, 0],
                  [m[0, 2] + m[2, 0], m[1, 2] + m[2, 1], m[2, 2] - m[0, 0] - m[1, 1], 0],
                  [m[2, 1] - m[1, 2], m[0, 2] - m[2, 0], m[1, 0] - m[0, 1], np.trace(m)]])
    return np.linalg.eigh(k)[1][:, -1]


def um(achse, winkel):
    return matrix([*(unit(achse) * np.sin(winkel / 2)), np.cos(winkel / 2)])


def nach(a, b):
    """Kleinste Drehung von Richtung a nach b."""
    a, b = unit(a), unit(b)
    q = np.array([*np.cross(a, b), 1 + a @ b])
    return matrix(q)


def rahmen(d, h):
    d = unit(d)
    h = unit(h - d * (h @ d))
    return np.stack([d, h, np.cross(d, h)], 1)


class Glb:
    def __init__(self, pfad):
        roh = Path(pfad).read_bytes()
        n = struct.unpack("<I", roh[12:16])[0]
        self.j, self.b = json.loads(roh[20:20 + n]), roh[28 + n:]
        self.n = self.j["nodes"]
        self.id = {k["name"]: i for i, k in enumerate(self.n)}
        self.eltern = {c: i for i, k in enumerate(self.n) for c in k.get("children", [])}
        self.spuren = {}
        self.T = [np.array(k.get("translation", [0, 0, 0]), float) for k in self.n]
        self.R = [matrix(k.get("rotation", [0, 0, 0, 1])) for k in self.n]

    def feld(self, i):
        a = self.j["accessors"][i]
        v = self.j["bufferViews"][a["bufferView"]]
        k, t = BREIT[a["type"]], np.dtype(TYP[a["componentType"]])
        ab, schritt = v.get("byteOffset", 0) + a.get("byteOffset", 0), v.get("byteStride", 0) or k * t.itemsize
        r = np.lib.stride_tricks.as_strided(np.frombuffer(self.b, t, offset=ab), (a["count"], k), (schritt, t.itemsize)).astype(float)
        return r / np.iinfo(t).max if a.get("normalized") else r

    def lage(self, clip=None, t=0.):
        """Weltdrehung und Ort je Knoten (Skalierungen der Dateien sind 1)."""
        T, R = list(self.T), list(self.R)
        if clip:
            a = next(x for x in self.j["animations"] if x["name"] == clip)
            for c in a["channels"]:
                art, k = c["target"]["path"], c["target"]["node"]
                if art == "scale":
                    continue
                s = a["samplers"][c["sampler"]]
                x, y = self.spuren.setdefault((s["input"], s["output"]), (self.feld(s["input"])[:, 0], self.feld(s["output"])))
                i = int(np.clip(np.searchsorted(x, t + 1e-6, "right") - 1, 0, len(x) - 1))
                j = min(i + 1, len(x) - 1)
                f = 0. if i == j or s.get("interpolation") == "STEP" else float(np.clip((t - x[i]) / (x[j] - x[i]), 0, 1))
                b = y[j] * (-1 if art == "rotation" and y[i] @ y[j] < 0 else 1)
                w = y[i] * (1 - f) + b * f
                if art == "rotation":
                    R[k] = matrix(w)
                else:
                    T[k] = w
        G, O = {}, {}

        def rechne(i):
            if i in G:
                return
            e = self.eltern.get(i)
            if e is None:
                G[i], O[i] = R[i], T[i]
            else:
                rechne(e)
                G[i], O[i] = G[e] @ R[i], O[e] + G[e] @ T[i]
        for i in range(len(self.n)):
            rechne(i)
        return {k: G[i] for k, i in self.id.items()}, {k: O[i] for k, i in self.id.items()}


Q, Z = Glb(FIG / "probe/passant_probe.glb"), Glb(FIG / f"koerper/{ID}.glb")
QR, QO = Q.lage()
ZR, ZO = Z.lage()
GELENKE = [Z.n[i]["name"] for i in Z.j["skins"][0]["joints"]]
ELTERN = {k: Z.n[Z.eltern[Z.id[k]]]["name"] for k in GELENKE}
FOLGE = sorted(GELENKE, key=lambda k: (lambda f: f(f, k))(lambda f, n: 0 if n not in ELTERN else 1 + f(f, ELTERN[n])))
RUMPF = {"pelvis": "Hips", "spine_01": "Spine", "spine_02": "Chest", "spine_03": "UpperChest", "neck_01": "Neck", "Head": "Head"}
FINGER = {"index": "Index", "middle": "Middle", "ring": "Ring", "pinky": "Little"}
SEITEN = {"l": "Left", "r": "Right"}


def handrahmen(R, O, hand, mitte, zeige, klein):
    return rahmen(O[mitte] - O[hand], O[zeige] - O[klein])


HAND = {s: handrahmen(QR, QO, S + "Hand", S + "MiddleProximal", S + "IndexProximal", S + "LittleProximal")
        @ handrahmen(ZR, ZO, f"hand_{s}", f"middle_01_{s}", f"index_01_{s}", f"pinky_01_{s}").T for s, S in SEITEN.items()}


def zweigelenk(a, ziel, l1, l2, beuge):
    """Mittelgelenk zwischen a und ziel; beuge = Richtung, in die es ausweicht. Zu ferne Ziele werden herangezogen."""
    d = ziel - a
    n = min(np.linalg.norm(d), (l1 + l2) * .9995)
    d = unit(d)
    ab = (l1 * l1 - l2 * l2 + n * n) / (2 * n)
    q = unit(beuge - d * (beuge @ d))
    return a + d * ab + q * np.sqrt(max(0, l1 * l1 - ab * ab)), a + d * n


class Pose:
    """Weltdrehung und Ort je Gelenk des Ziels."""

    def __init__(self):
        self.G, self.O = {}, {}

    def setze(self, k, G, ort=None):
        e = ELTERN[k]
        self.G[k] = G
        self.O[k] = ort if ort is not None else (self.O[e] + self.G[e] @ Z.T[Z.id[k]] if e in self.O else ZO[k])

    def folge(self, k):
        e = ELTERN[k]
        self.setze(k, self.G[e] @ Z.R[Z.id[k]] if e in self.G else ZR[k])


def gestellt(clip, t, becken, haende):
    """becken = Versatz des Beckens, haende = Versatz des Handgelenks je Seite (Kontakt mit dem Schoß)."""
    R, O = Q.lage(clip, t)
    dreh = {k: R[k] @ QR[k].T for k in QR}
    p = Pose()
    p.setze("root", ZR["root"])
    b = O["Hips"] - QO["Hips"]
    p.setze("pelvis", dreh["Hips"] @ ZR["pelvis"], ZO["pelvis"] * [1, 1, 0] + [0, 0, QO["Hips"][2]] + b + becken)
    for k in ("spine_01", "spine_02", "spine_03", "neck_01", "Head"):
        p.setze(k, dreh[RUMPF[k]] @ ZR[k])
    p.folge("Kiefer")
    for s, S in SEITEN.items():
        # Bein: Knöchel über der Sohle der Quelle, Fuß flach (nur seitlich gedreht)
        n = {x: f"{x}_{s}" for x in ("thigh", "calf", "foot", "ball", "clavicle", "upperarm", "lowerarm", "hand")}
        h = p.O["pelvis"] + p.G["pelvis"] @ Z.T[Z.id[n["thigh"]]]
        ziel = np.array([O[S + "Foot"][0], ZO[n["foot"]][1], O[S + "Foot"][2]])
        l1, l2 = np.linalg.norm(Z.T[Z.id[n["calf"]]]), np.linalg.norm(Z.T[Z.id[n["foot"]]])
        vor = O[S + "LowerLeg"] - (O[S + "UpperLeg"] + O[S + "Foot"]) / 2
        knie, knoechel = zweigelenk(h, ziel, l1, l2, vor)
        achse = np.cross(knie - h, knoechel - knie)
        achse = unit(achse if np.linalg.norm(achse) > 1e-3 else X)
        achse = achse * np.sign(achse[0])
        for k, von, bis, c in ((n["thigh"], h, knie, n["calf"]), (n["calf"], knie, knoechel, n["foot"])):
            p.setze(k, rahmen(bis - von, achse) @ rahmen(ZO[c] - ZO[k], X).T @ ZR[k], von)
        fuss = O[S + "Toes"] - O[S + "Foot"]
        ruhe = ZO[n["ball"]] - ZO[n["foot"]]
        gier = np.arctan2(fuss[0], fuss[2]) - np.arctan2(ruhe[0], ruhe[2])
        p.setze(n["foot"], um(OBEN, gier) @ ZR[n["foot"]])
        p.folge(n["ball"])
        # Arm: Handgelenk relativ zur Schulter im Verhältnis der Armlängen, dazu der gemessene Handversatz
        p.setze(n["clavicle"], dreh[S + "Shoulder"] @ ZR[n["clavicle"]])
        h = p.O[n["clavicle"]] + p.G[n["clavicle"]] @ Z.T[Z.id[n["upperarm"]]]
        l1, l2 = np.linalg.norm(Z.T[Z.id[n["lowerarm"]]]), np.linalg.norm(Z.T[Z.id[n["hand"]]])
        if clip == "Sitzen":        # Hand ruht: Lage auf dem Schoß gegenüber dem Oberschenkel, nicht gegenüber der Schulter
            ziel = p.O[n["thigh"]] + (p.O[n["calf"]] - p.O[n["thigh"]]) * HANDANTEIL
        else:
            alt = np.linalg.norm(Q.T[Q.id[S + "LowerArm"]]) + np.linalg.norm(Q.T[Q.id[S + "Hand"]])
            ziel = h + (O[S + "Hand"] - O[S + "UpperArm"]) * (l1 + l2) / alt
        ziel = ziel + haende.get(s, 0)
        pol = O[S + "LowerArm"] - (O[S + "UpperArm"] + O[S + "Hand"]) / 2
        if clip == "Sitzen":        # Ellbogen nach außen: Der Unterarm zeigt nach innen, das Handgelenk knickt weniger
            pol = pol + [np.sign(ZO[n["hand"]][0]) * ELLBOGENAUSSEN, 0, 0]
        ell, gelenk = zweigelenk(h, ziel, l1, l2, pol)
        beuge = np.cross(ell - h, gelenk - ell)
        ruhe = np.array([0, -1., 0]) * np.sign(ZO[n["hand"]][0])        # T-Haltung: der Unterarm beugt nach vorn
        ober = rahmen(ell - h, beuge) @ rahmen(ZO[n["lowerarm"]] - ZO[n["upperarm"]], ruhe).T @ ZR[n["upperarm"]]
        unter = rahmen(gelenk - ell, beuge) @ rahmen(ZO[n["hand"]] - ZO[n["lowerarm"]], ruhe).T @ ZR[n["lowerarm"]]
        aussen = np.sign(ZO[n["hand"]][0])
        flach = um(X, HANDNEIGUNG) @ um(OBEN, -aussen * (np.pi / 2 + HANDEINWAERTS))
        hand = flach @ ZR[n["hand"]] if clip == "Sitzen" else dreh[S + "Hand"] @ HAND[s] @ ZR[n["hand"]]
        # Die Hälfte der Handdrehung um die Unterarmachse übernimmt der Unterarm, sonst schnürt das Netz am Handgelenk ein.
        rest = unter @ Z.R[Z.id[n["hand"]]]
        a = unit(gelenk - ell)
        q = quat(hand @ rest.T)
        winkel = 2 * np.arctan2(q[:3] @ a, q[3])
        winkel = (winkel + np.pi) % (2 * np.pi) - np.pi
        p.verdrehung = max(abs(np.degrees(winkel)), getattr(p, "verdrehung", 0))
        p.setze(n["upperarm"], ober, h)
        p.setze(n["lowerarm"], um(a, winkel * .5) @ unter, ell)
        p.setze(n["hand"], hand, gelenk)
        if clip == "Sitzen":        # flache Hand auf dem breiteren Schenkel, die Finger senken sich leicht über die Rundung
            for f in FINGER:
                for i in (1, 2, 3):
                    p.setze(f"{f}_0{i}_{s}", flach @ um([0, 0, -aussen], FINGERBEUGE * i) @ ZR[f"{f}_0{i}_{s}"])
            continue
        # Finger zeigen wie in der Quelle, das Endglied krümmt sich 0,7-mal so weit wie das mittlere.
        for f, F in [*FINGER.items(), ("thumb", "Thumb")]:
            glieder = ("Metacarpal", "Proximal") if f == "thumb" else ("Proximal", "Intermediate")
            for i, g in enumerate(glieder, 1):
                k, q0 = f"{f}_0{i}_{s}", S + F + g
                grund = HAND[s] @ ZR[k]
                p.setze(k, dreh[q0] @ nach(grund[:, 1], QR[q0][:, 1]) @ grund)
            m = quat(p.G[f"{f}_01_{s}"].T @ p.G[f"{f}_02_{s}"])
            m = m * np.sign(m[3])
            p.setze(f"{f}_03_{s}", p.G[f"{f}_02_{s}"] @ matrix(unit(np.array([*(m[:3] * .7), 1]))))
    for k in FOLGE:
        if k not in p.G:
            p.folge(k)
    return p


# ── Netz des Körpers, nur zum Messen ───────────────────────────────────────────────────────────────────────────────────
def koerpernetz():
    k = next(k for k in Z.n if "mesh" in k and k["name"].endswith("Koerper"))
    v, j, w = [], [], []
    for f in Z.j["meshes"][k["mesh"]]["primitives"]:
        a = f["attributes"]
        v.append(Z.feld(a["POSITION"]))
        j.append(np.hstack([Z.feld(a[n]) for n in ("JOINTS_0", "JOINTS_1") if n in a]))
        w.append(np.hstack([Z.feld(a[n]) for n in ("WEIGHTS_0", "WEIGHTS_1") if n in a]))
    return np.concatenate(v), np.concatenate(j).astype(int), np.concatenate(w)


NV, NJ, NW = koerpernetz()
HAUPT = np.array(GELENKE)[NJ[np.arange(len(NJ)), NW.argmax(1)]]


def verformt(p):
    m = np.stack([p.G[k] @ ZR[k].T for k in GELENKE])
    o = np.stack([p.O[k] for k in GELENKE]) - (m @ np.stack([ZO[k] for k in GELENKE])[..., None])[..., 0]
    M, U = (m[NJ] * NW[..., None, None]).sum(1), (o[NJ] * NW[..., None]).sum(1)
    return (M @ NV[..., None])[..., 0] + U


def gesaess(v):
    """Unterseite von Gesäß und Oberschenkel über der Bank (Median der 20 tiefsten Punkte, einzelne Falten zählen nicht)."""
    ueber = np.isin(HAUPT, ["pelvis", "thigh_l", "thigh_r"]) & (v[:, 2] < KANTE) & (v[:, 2] > -.2)
    return float(np.median(np.sort(v[ueber, 1])[:20]))


# ── Rock ───────────────────────────────────────────────────────────────────────────────────────────────────────────────
MASS = json.loads("\n".join(z for z in (GAME / f"daten/kleidmass_{ID}.json").read_text(encoding="utf8").splitlines() if not z.strip().startswith("//")))
WINKEL = np.arange(8) * np.pi / 4


def rock(O):
    """KleiderFeder.Form für gestreckte Beine."""
    becken = O["pelvis"]
    bund = becken + [MASS["RockQuer"][0], MASS["BundUeber"], MASS["BundVor"]]
    aus = np.zeros((8, 4, 3))
    for g in range(4):
        t = g / 3
        y = bund[1] + (MASS["SaumHoehe"] + .32 * (becken[1] - MASS["SaumBecken"]) - bund[1]) * t

        def schnitt(s):
            h, k, f = (O[f"{x}_{s}"] for x in ("thigh", "calf", "foot"))
            a, b = (h, k) if y >= k[1] else (k, f)
            return a + (b - a) * np.clip((a[1] - y) / max(.01, a[1] - b[1]), 0, 1)
        li, re = schnitt("l"), schnitt("r")
        m, rz = (li + re) / 2, MASS["RockTiefe"][g]
        if g == 0:
            m = bund.copy()
        else:
            m[0] = bund[0] + (m[0] - bund[0]) * t * .6 + MASS["RockQuer"][g]
            m[2] += MASS["RockVor"][g]
            rz += abs(li[2] - re[2]) / 2 * MASS["Schrittweite"]
        for b, a in enumerate(WINKEL):
            hub = 0 if g == 0 else np.clip((li[2] - re[2]) * np.sin(a) * np.cos(a) * .12, -.024, .024)
            aus[b, g] = m[0] + MASS["RockBreite"][g] * np.sin(a), y + hub, m[2] + rz * np.cos(a)
    return aus


def rock_sitz(p):
    """Acht Bahnen über Hüfte und Oberschenkel, unten auf der Bank. Neigung je Reihe um X, damit Falten und Licht mitdrehen."""
    ruhe = rock(ZO)
    aus = np.zeros((8, 4, 3))
    q = p.G["spine_01"] @ ZR["spine_01"].T
    neigung = np.zeros(4)
    neigung[0] = np.arctan2(q[2, 1], q[1, 1])
    aus[:, 0] = p.O["spine_01"] + (ruhe[:, 0] - ZO["spine_01"] - [0, BUNDTIEFER, 0]) @ um(X, neigung[0]).T
    huefte = (p.O["thigh_l"] + p.O["thigh_r"]) / 2
    knie = (p.O["calf_l"] + p.O["calf_r"]) / 2
    d = unit((knie - huefte) * [0, 1, 1])
    phi = np.arctan2(d[2], -d[1])                         # 0 = Bein hängt, 90 Grad = waagerecht nach vorn
    neigung[1], neigung[2], neigung[3] = -phi * .5, -phi, -phi
    for b, a in enumerate(WINKEL):
        c, quer = np.cos(a), np.sin(a)
        f = SITZROCK["vorn" if c > 0 else "hinten"]
        c = abs(c)
        aus[b, 1] = huefte + X * quer * SITZROCK["Huefte"] + np.array([0, *f["Huefte"]]) * c
        voll = min(1, c * 1.415)                         # auf beiden Schenkeln gleich hoch, nicht als Bogen
        for g in (2, 3):
            ab = f["Anteil"][g - 2] * c + SEITE[g - 2] * (1 - c)
            li, re = (p.O[f"thigh_{s}"] + (p.O[f"calf_{s}"] - p.O[f"thigh_{s}"]) * ab for s in "lr")
            hoch = um(X, -phi) @ np.array([0, 0, 1.])
            h = f["Hoehe"][g - 2] * voll * (1 - f["Mulde"][g - 2] * (c > .99))
            aus[b, g] = (li + re) / 2 + X * quer * (abs(li[0] - re[0]) / 2 + SITZROCK["Schenkel"][g - 2]) + hoch * h
    return aus, neigung


# Lage der Bahnen in m ab Hüftmitte bzw. Schenkelmitte. Anteil = Stelle zwischen Hüfte (0) und Knie (1), Mulde = tiefer zwischen den Beinen.
SEITE, BUNDTIEFER = (.60, .965), .018       # der Riemen rutscht unter den Bauch, statt im Oberteil zu verschwinden
SITZROCK = {"Huefte": .195, "Schenkel": (.114, .09),
            "vorn": {"Huefte": (.105, .165), "Anteil": (.68, .965), "Hoehe": (.124, .092), "Mulde": (.12, .30)},
            "hinten": {"Huefte": (-.095, -.145), "Anteil": (.45, .95), "Hoehe": (-.095, -.08), "Mulde": (0, 0)}}


def kleidpose(p, bahnen, neigung):
    """Weltlagen der 35 Zusatzknochen in der Reihenfolge des Trägers: 32 Bahnpunkte (Zipfel bleiben am Kopf in Ruhe)."""
    return [(um(X, neigung[g]), bahnen[b, g]) for b in range(8) for g in range(4)]


# ── Clips ──────────────────────────────────────────────────────────────────────────────────────────────────────────────
def zeiten(clip):
    a = next(x for x in Q.j["animations"] if x["name"] == clip)
    x = max((Q.feld(s["input"])[:, 0] for s in a["samplers"]), key=len)
    return x


def sitzen_becken(t):
    """Beckenhöhe: Gesäß auf der Bank, Sohlen am Boden."""
    versatz = np.zeros(3)
    for _ in range(12):
        versatz[1] += SITZFLAECHE + LUFT - gesaess(verformt(gestellt("Sitzen", t, versatz, {})))
    return versatz


def stehen_becken(ts):
    """So weit absenken, dass beide Beine in jeder Lage reichen."""
    tief = 0.
    for t in ts:
        O = gestellt("Stehen", t, np.zeros(3), {}).O
        for s, S in SEITEN.items():
            _, q = Q.lage("Stehen", t)
            f = np.array([q[S + "Foot"][0], ZO[f"foot_{s}"][1], q[S + "Foot"][2]])
            h = O[f"thigh_{s}"]
            l = (np.linalg.norm(Z.T[Z.id[f"calf_{s}"]]) + np.linalg.norm(Z.T[Z.id[f"foot_{s}"]])) * .997
            quer = np.hypot(h[0] - f[0], h[2] - f[2])
            tief = min(tief, f[1] + np.sqrt(l * l - quer * quer) - h[1])
    return np.array([0, tief, 0])


def spuren(clip, becken, haende):
    ts = zeiten(clip)
    posen = [gestellt(clip, t, becken, haende) for t in ts]
    dreh = {}
    for k in GELENKE:
        e = ELTERN[k]
        G = [quat((p.G[e] if e in p.G else np.eye(3)).T @ p.G[k]) for p in posen]
        for i in range(1, len(G)):
            if G[i] @ G[i - 1] < 0:
                G[i] = -G[i]
        dreh[k] = np.array(G)
    ort = np.array([posen[0].G["root"].T @ (p.O["pelvis"] - p.O["root"]) for p in posen])
    # Schleife schließen: letztes Bild = erstes Bild
    rest = {k: 2 * np.degrees(np.arccos(min(1, abs(q[0] @ q[-1])))) for k, q in dreh.items()}
    print(f"{clip}: {ts[-1]:.3f} s, {len(ts)} Bilder, Schleifenrest {max(rest.values()):.3f} Grad / {np.linalg.norm(ort[0] - ort[-1]) * 1000:.2f} mm")
    return ts, posen, dreh, ort


def glb_schreiben(datei, clips):
    puffer, sichten, zugriffe = bytearray(), [], []

    def ab(w, typ, grenzen=False):
        w = np.asarray(w, "<f4")
        sichten.append({"buffer": 0, "byteOffset": len(puffer), "byteLength": w.nbytes})
        puffer.extend(w.tobytes())
        z = {"bufferView": len(sichten) - 1, "componentType": 5126, "count": len(w), "type": typ}
        if grenzen:
            z |= {"min": [float(w.min())], "max": [float(w.max())]}
        zugriffe.append(z)
        return len(zugriffe) - 1
    wurzel = Z.n[Z.eltern[Z.id["root"]]]["name"]
    namen = [wurzel, *FOLGE]
    nr = {k: i for i, k in enumerate(namen)}
    knoten = []
    for k in namen:
        alt = Z.n[Z.id[k]]
        n = {"name": k} | {f: alt[f] for f in ("translation", "rotation", "scale") if f in alt}
        if kinder := [nr[c] for c in FOLGE if ELTERN[c] == k]:
            n["children"] = kinder
        knoten.append(n)
    haut = Z.j["skins"][0]
    bind = Z.feld(haut["inverseBindMatrices"])
    animationen = []
    for clip, (ts, _, dreh, ort) in clips.items():
        zeit = ab(ts, "SCALAR", True)
        s, c = [], []
        for k in GELENKE:
            s.append({"input": zeit, "output": ab(dreh[k], "VEC4"), "interpolation": "LINEAR"})
            c.append({"sampler": len(s) - 1, "target": {"node": nr[k], "path": "rotation"}})
        s.append({"input": zeit, "output": ab(ort, "VEC3"), "interpolation": "LINEAR"})
        c.append({"sampler": len(s) - 1, "target": {"node": nr["pelvis"], "path": "translation"}})
        animationen.append({"name": clip, "samplers": s, "channels": c})
    j = {"asset": {"version": "2.0", "generator": "Reichsgilde tools/modelle/raumbewegungen.py"}, "scene": 0,
         "scenes": [{"name": ID, "nodes": [0]}], "nodes": knoten,
         "skins": [{"name": haut.get("name", "Skelett"), "joints": [nr[k] for k in GELENKE], "inverseBindMatrices": ab(bind, "MAT4")}],
         "animations": animationen, "bufferViews": sichten, "accessors": zugriffe, "buffers": [{"byteLength": len(puffer)}]}
    text = json.dumps(j, separators=(",", ":"), ensure_ascii=False).encode()
    text += b" " * (-len(text) % 4)
    puffer.extend(b"\0" * (-len(puffer) % 4))
    with open(datei, "xb") as f:
        f.write(struct.pack("<4sII", b"glTF", 2, 28 + len(text) + len(puffer)) + struct.pack("<I4s", len(text), b"JSON") + text
                + struct.pack("<I4s", len(puffer), b"BIN\0") + puffer)


# ── Ausgabe für Bild und Kontaktmessung ────────────────────────────────────────────────────────────────────────────────
class Kleid:
    def __init__(self, stamm):
        from g1_laufzeit import Probe
        self.p = Probe(stamm)
        self.neu = {}

    def pose(self, name, p, bahnen, neigung):
        """Knochenlagen und Achselformen wie Achselsteuerung.cs."""
        namen = self.p.kopf["knochen"]
        ruhe = self.p.feld["ruhe"]
        aus = np.array(ruhe, "<f4")
        for i, k in enumerate(namen):
            if k in p.G:
                aus[i] = [*p.G[k].ravel(), *p.O[k]]
        for i, (g, o) in enumerate(kleidpose(p, bahnen, neigung)):
            aus[66 + i] = [*g.ravel(), *o]
        for i in range(66 + 32, len(namen)):       # Zipfel der Gugel: starr am Kopf
            m = p.G["Head"] @ ZR["Head"].T
            aus[i] = [*(m @ ruhe[i, :9].reshape(3, 3)).ravel(), *(p.O["Head"] + m @ (ruhe[i, 9:] - ZO["Head"]))]
        stufe = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
        k = next(k for k in Z.n if "mesh" in k and k["name"].endswith("Koerper"))
        formen = Z.j["meshes"][k["mesh"]]["extras"]["targetNames"]
        werte = np.zeros(len(formen), "<f4")
        for s, S in ((s, 1 if s == "l" else -1) for s in "lr"):
            r = ZR[ELTERN[f"upperarm_{s}"]] @ p.G[ELTERN[f"upperarm_{s}"]].T @ p.G[f"upperarm_{s}"][:, 1]
            c = np.clip(ZR[f"upperarm_{s}"][:, 1] @ r, -1, 1)
            w = stufe(.028, .273, (1 - c) / 2) * stufe(.72, .85, -r[1] + .68 * max(0, c) ** 2)
            for n, x in {f"Achsel_{s}": w, f"Vorgriff_{s}": stufe(.925, .996, r @ unit(np.array([0, -1, 1.]))),
                         f"Vorhalt_{s}": stufe(.925, .996, r[2]), f"Kreuzgriff_{s}": stufe(.925, .996, r @ unit(np.array([-.65 * S, 0, 1])))}.items():
                if n in formen:
                    werte[formen.index(n)] = x
        self.p.feld[name + "/pose"] = self.neu[name + "/pose"] = aus
        self.p.feld[name + "/form"] = self.neu[name + "/form"] = werte

    def netz(self, teil, name):
        return np.concatenate([self.p.stellen(teil, i, name)[0] for i in self.p.flaechen(teil)]) / 1000

    def dreiecke(self, teil, name):
        return np.concatenate([(self.p.stellen(teil, i, name)[0] / 1000)[self.p.index(teil, i)] for i in self.p.flaechen(teil)])

    def schreiben(self, stamm, alt):
        kopf = dict(self.p.kopf)
        roh = bytearray(Path(str(alt) + ".bin").read_bytes())
        felder = list(kopf["felder"])
        for n, a in self.neu.items():
            felder.append({"name": n, "ab": len(roh), "bytes": a.nbytes, "art": "<f4", "breite": a.shape[1] if a.ndim > 1 else 1})
            roh.extend(a.tobytes())
        kopf["felder"] = felder
        with open(str(stamm) + ".bin", "xb") as f:
            f.write(roh)
        with open(str(stamm) + ".json", "x", encoding="utf8") as f:
            json.dump(kopf, f)


def hoehe_ueber(tri, x, z):
    """Oberste Höhe der Dreiecke über den Punkten (x, z), sonst -inf."""
    a, b, c = tri[:, 0], tri[:, 1], tri[:, 2]
    n = (b[:, 0] - a[:, 0]) * (c[:, 2] - a[:, 2]) - (c[:, 0] - a[:, 0]) * (b[:, 2] - a[:, 2])
    gut = np.abs(n) > 1e-10
    a, b, c, n = a[gut], b[gut], c[gut], n[gut]
    aus = np.full(len(x), -np.inf)
    for i in range(len(x)):
        u = ((x[i] - a[:, 0]) * (c[:, 2] - a[:, 2]) - (c[:, 0] - a[:, 0]) * (z[i] - a[:, 2])) / n
        v = ((b[:, 0] - a[:, 0]) * (z[i] - a[:, 2]) - (x[i] - a[:, 0]) * (b[:, 2] - a[:, 2])) / n
        d = (u >= 0) & (v >= 0) & (u + v <= 1)
        if d.any():
            aus[i] = (a[d, 1] + u[d] * (b[d, 1] - a[d, 1]) + v[d] * (c[d, 1] - a[d, 1])).max()
    return aus


def haende_messen(kleid, name, p):
    """Kleinster Abstand der Handunterseite zum Schoß (Stoff) je Seite."""
    v = verformt(p)
    stoff = kleid.dreiecke("kleid:wollkittel", name)
    aus = {}
    for s in "lr":
        hand = np.array([k == f"hand_{s}" or k.split("_")[0] in (*FINGER, "thumb") and k.endswith("_" + s) for k in HAUPT])
        w = v[hand]
        h = w[:, 1] - hoehe_ueber(stoff, w[:, 0], w[:, 2])
        aus[s] = float(h[np.isfinite(h)].min())
    return aus


def main():
    ziel = Path(sys.argv[1])
    ziel.mkdir(parents=True, exist_ok=True)
    stamm = next((a.split("=", 1)[1] for a in sys.argv[2:] if a.startswith("--kleid=")), None)
    kleid = Kleid(stamm) if stamm else None
    ts = zeiten("Sitzen")
    becken = sitzen_becken(0)
    haende = {s: np.array(HANDVERSATZ[s]) for s in "lr"}
    p = gestellt("Sitzen", 0, becken, haende)
    bahnen, neigung = rock_sitz(p)
    if kleid:
        kleid.pose("sitzen0", p, bahnen, neigung)
        for _ in range(5):                       # Hände auf den Stoff legen, das Ergebnis steht danach fest in HANDVERSATZ
            h = haende_messen(kleid, "sitzen0", p)
            print("Hand über dem Schoß (m):", {k: round(w, 4) for k, w in h.items()}, "Versatz", {k: np.round(w, 4).tolist() for k, w in haende.items()})
            if "--haende" not in sys.argv:
                break
            haende = {k: w + [0, AUFLAGE - h[k], 0] for k, w in haende.items()}
            p = gestellt("Sitzen", 0, becken, haende)
        kleid.pose("sitzen0", p, bahnen, neigung)
        stoff = kleid.netz("kleid:wollkittel", "sitzen0")
        print("Rock über der Bank, tiefster Punkt", round(float(stoff[np.abs(stoff[:, 2]) < KANTE, 1].min()), 4))
    sitz = spuren("Sitzen", becken, haende)
    stand = spuren("Stehen", stehen_becken(zeiten("Stehen")), {})
    glb_schreiben(ziel / f"{ID}.glb", {"Sitzen": sitz, "Stehen": stand})

    v = [verformt(q) for q in sitz[1][::10]]
    huefte = (p.O["thigh_l"] + p.O["thigh_r"]) / 2
    wade = np.isin(HAUPT, ["calf_l", "calf_r"])
    schienbein = min(float(x[wade & (x[:, 1] < SITZFLAECHE)][:, 2].min()) for x in v) - huefte[2]
    fuss = np.isin(HAUPT, ["foot_l", "foot_r", "ball_l", "ball_r"])
    hoehen = [gesaess(x) for x in v]
    print(f"Gesäß {min(hoehen):.4f}–{max(hoehen):.4f} m, Hüfte x {huefte[0]:.4f} z {huefte[2]:.4f}, Wade {schienbein:.3f} m vor der Hüfte (Kante {KANTE}), "
          f"tiefster Fußpunkt {min(x[fuss, 1].min() for x in v):.4f} m, Hand gegen Unterarm höchstens {max(q.verdrehung for q in sitz[1] + stand[1]):.0f} Grad")
    finger = np.array([k == "hand_l" or k == "hand_r" or k.split("_")[0] in (*FINGER, "thumb") for k in HAUPT])
    print(f"Fingerspitzen bis {max(x[finger, 2].max() for x in v) - huefte[2]:.4f} m vor der Hüfte (Tischkante {TISCHKANTE})")
    knoechel = {c: np.ptp(np.array([[q.O[f"foot_{s}"] for s in "lr"] for q in x[1]]), 0).max() for c, x in (("Sitzen", sitz), ("Stehen", stand))}
    print("Fußrutschen (mm):", {k: round(float(w) * 1000, 2) for k, w in knoechel.items()}, "Becken Stehen", np.round(np.ptp([q.O["pelvis"] for q in stand[1]], 0), 4))
    daten = {"Koerper": ID, "Gesaess": round(hoehen[0], 4), "Huefte": [round(float(huefte[0]), 4), round(float(huefte[2]), 4)], "Schienbein": round(schienbein, 4),
             "Neigung": [round(float(x), 4) for x in neigung], "Saum": [[round(float(x), 4) for x in q] for q in bahnen.reshape(-1, 3)]}
    with open(ziel / f"raumsitz_{ID}.json", "x", encoding="utf8", newline="\n") as f:
        f.write("{\n" + ",\n".join(f"  {json.dumps(k)}: {json.dumps(w, ensure_ascii=False)}" for k, w in daten.items()) + "\n}\n")
    if kleid:
        for i in (30, 60, 90):
            kleid.pose(f"sitzen{i}", sitz[1][i], bahnen, neigung)
        print("Hand über dem Schoß, Schleife (m):", {i: haende_messen(kleid, f"sitzen{i}", sitz[1][i]) for i in (0, 30, 60, 90)})
        for i in (0, 30, 60, 90):
            kleid.pose(f"stehen{i}", stand[1][i], rock(stand[1][i].O), np.zeros(4))
        kleid.schreiben(ziel / f"{ID}_raum", stamm)


ELLBOGENAUSSEN = .12
TISCHKANTE = .281                   # kleinster Abstand der Tischplatte vom Sitzpunkt in den Menschenhäusern
AUFLAGE = .003
HANDANTEIL, HANDNEIGUNG, HANDEINWAERTS, FINGERBEUGE = .45, 0., np.radians(5), np.radians(36)
HANDVERSATZ = {"l": [.045, .1652, -.05], "r": [-.045, .1725, -.05]}   # so weit zurück, dass die Finger 1 cm vor der Tischkante enden

if __name__ == "__main__":
    main()
