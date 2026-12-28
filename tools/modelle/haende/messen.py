"""Messungen am fertigen Handnetz (Bauplan Abschnitt e.1): P1, P4, P5, P7 bis P15, P21, P22.

    blender -b --factory-startup -P messen.py -- hand_links.blend haltungen.json [bericht.json]

Gemessen wird am gespeicherten Netz aus der Blender-Datei (Punkte, Gewichte, Korrekturformen, Knochen), nicht an der Bauform.
"""

import json
import os
import sys
from collections import Counter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.dont_write_bytecode = True

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

import skelett as S
from form import BAU, DICKE, FINGER, GLIED, DAUMEN, NAGEL, ROLLE, DAUMENRUHE, GG, fingerkette, kette, rot
from ablauf import STABENDEN, bilder, einzeln, fuenf, mische, weg
from haltungen import stabachse, STAB_R, TISCH
from schnitte import Schnitte

GLIEDNAME = dict(Z="Zeige", M="Mittel", R="Ring", K="Klein", D="Daumen")


def lade(pfad):
    """Netz, Gewichte, Formen und Knochen aus der Quelldatei; Längen in mm."""
    bpy.ops.wm.open_mainfile(filepath=pfad)
    o, a = bpy.data.objects["hand_links"], bpy.data.objects["skelett_hand_l"]
    me = o.data
    n = type("Netz", (), {})()
    n.v = np.array([p.co for p in me.shape_keys.key_blocks["Basis"].data]) * 1000
    n.f = [tuple(p.vertices) for p in me.polygons]
    n.nn = np.array([c.vector for c in me.corner_normals]).reshape(-1, 3, 3)
    beschreibung = json.loads(me["punkte"])
    n.info = beschreibung["info"]
    n.ring = {tuple(k.split("/")): r for k, r in beschreibung["ring"].items()}
    n.nagel = beschreibung["nagel"]
    n.naht = beschreibung["naht"]
    f = S.Figur.__new__(S.Figur)
    f.n = n
    f.w = np.zeros((len(n.v), len(S.KNOCHEN)))
    namen = {g.index: g.name for g in o.vertex_groups}
    for p in me.vertices:
        for g in p.groups:
            f.w[p.index, S.NR[namen[g.group]]] = g.weight
    f.k = {x: np.array([p.co for p in me.shape_keys.key_blocks[f"mg_{S.NAMEN[x]}"].data]) * 1000 - n.v for x in FINGER}
    f.k["D"] = np.array([p.co for p in me.shape_keys.key_blocks[f"gg_{S.NAMEN['D']}"].data]) * 1000 - n.v
    f.ruhe = []
    for b in S.KNOCHEN:
        m = np.array(a.data.bones[b].matrix_local)
        m[:3, 3] *= 1000
        f.ruhe.append(m)
    f.ruhe = np.array(f.ruhe)
    f.inv = np.linalg.inv(f.ruhe)
    return n, f


class Teil:
    """Oberfläche eines Netzteils mit Vorzeichen (negativ = innen).

    Innen oder außen entscheidet der Raumwinkel; offene Ränder werden dafür mit einem Deckel geschlossen.
    """

    def __init__(self, v, t):
        self.b = BVHTree.FromPolygons([tuple(p) for p in v], [tuple(x) for x in t])
        kanten = {(a, b) for q in t for a, b in zip(q, q[1:] + q[:1])}
        weiter = {b: a for a, b in kanten if (b, a) not in kanten}
        d = [v[list(q)] for q in t]
        while weiter:
            k = [next(iter(weiter))]
            while k[-1] in weiter:
                k.append(weiter.pop(k[-1]))
            m = v[k[:-1]].mean(0)
            d += [np.array([v[x], v[y], m]) for x, y in zip(k, k[1:])]
        self.d = np.array(d)

    def innen(self, q):
        a, b, c = (self.d[None, :, i] - q[:, None] for i in range(3))
        la, lb, lc = (np.linalg.norm(x, axis=2) for x in (a, b, c))
        o = np.einsum("ijk,ijk->ij", a, np.cross(b, c))
        u = la * lb * lc + (a * b).sum(2) * lc + (b * c).sum(2) * la + (c * a).sum(2) * lb
        return np.abs(np.arctan2(o, u).sum(1)) > np.pi

    def abstand(self, q):
        d = np.array([self.b.find_nearest(Vector(p))[3] for p in q])
        nah = d < 16
        z = np.ones(len(q))
        if nah.any():
            z[nah] = np.where(self.innen(np.asarray(q)[nah]), -1, 1)
        return d * z


def stecktiefe(t, q):
    """Wie tief die Punkte höchstens im Teil stecken; geprüft werden nur Punkte in seinem Hüllquader, andere sind sicher draußen."""
    lo, hi = t.d.min((0, 1)), t.d.max((0, 1))
    q = q[((q > lo) & (q < hi)).all(1)]
    return max(0.0, -t.abstand(q).min()) if len(q) else 0.0


def teile(n):
    """Dreiecke je Finger (ab dem ersten freien Ring) und Handteller ohne Daumenglieder."""
    t = {f: [] for f in "DZMRKH"}
    for q in n.f:
        k = [n.info[i] for i in q]
        fs = {x.get("f") for x in k if x.get("ring") and x["ring"] not in ("gg-",)}
        if all(x.get("ring") for x in k) and len(fs) == 1:
            t[fs.pop()].append(q)
        elif not any(x.get("ring") for x in k):
            t["H"].append(q)
    return t


def dicht(v, t, je=3):
    """Punkte auf den Dreiecken (Ecken, Kantenmitten, Mitte) für genauere Abstände."""
    a = np.array([v[list(q)] for q in t])
    g = [(1, 0, 0), (0, 1, 0), (0, 0, 1), (.5, .5, 0), (0, .5, .5), (.5, 0, .5), (1 / 3,) * 3]
    return np.concatenate([np.einsum("i,jik->jk", np.array(x), a) for x in g])


def volumen(v, t):
    """Rauminhalt eines Fingers; das offene Ende wird mit einer Kappe geschlossen."""
    k = Counter()
    for q in t:
        for a, b in zip(q, q[1:] + q[:1]):
            k[(a, b)] += 1
    rand = [(b, a) for (a, b) in k if (b, a) not in k]
    m = v[[a for a, _ in rand]].mean(0)
    s = sum(np.dot(v[q[0]] - m, np.cross(v[q[1]] - m, v[q[2]] - m)) for q in t)
    return abs(s) / 6


def film(fig, te, sch, daten, end, stab, sag):
    """Jedes Bild des Films: Selbstschnitte, Durchdringung, Stab, Daumendrehung."""
    n, (sp, sd, sf) = fig.n, stab
    folge = bilder(daten)
    eigen, klein, tief, stabt, dreh, fremd = {}, (9, ""), {}, (0, ""), (0, ""), 0
    for i, (name, h, lage) in enumerate(folge):
        v = fig.haltung(h)
        p, q = sch.sorten(v)
        fremd += len(q) > 0
        if p:
            eigen.setdefault(name, []).append((i, len(p), sch.name(p[0][0]) + " x " + sch.name(p[0][1])))
        x = sch.flaechen(v).min()
        klein = min(klein, (x, f"Bild {i} {name}"))
        dreh = max(dreh, (S.daumenwinkel(h["D"]), f"Bild {i} {name}"))
        if i and h == folge[i - 1][1] and lage == folge[i - 1][2]:
            continue
        flaeche = {f: Teil(v, te[f]) for f in "DZMRKH"}
        pkt = {f: dicht(v, te[f]) for f in "DZMRK"}
        for a, b in ("ZM", "MR", "RK", "DZ", "DM", "DR", "DK", "ZH", "MH", "RH", "KH", "DH"):
            pa = dicht(v, end(a, 3) + end(a, 2)) if a == "D" or b == "H" else pkt[a]
            if a == "D" and b == "H":
                pa = dicht(v, end("D", 3))
            d = stecktiefe(flaeche[b], pa)
            if b != "H":
                d = max(d, stecktiefe(flaeche[a], pkt[b]))
            art = "Handteller" if b == "H" else ("Daumen" if a == "D" else "Nachbarfinger")
            if d < 15 and d > tief.get(art, (0, ""))[0]:
                tief[art] = (d, f"{a}{b} Bild {i} {name}")
        if lage is not None:
            q = np.vstack([dicht(v, n.f)]) + sd * lage  # Stab verschoben = Hand entgegengesetzt verschoben
            l = (q - sp) @ sd
            drin = np.minimum(-sf(q), np.minimum(l - STABENDEN[0], STABENDEN[1] - l)).max()
            stabt = max(stabt, (drin, f"Bild {i} {name}, Stab {lage:.0f} mm draußen"))
    zahl = sum(len(x) for x in eigen.values())
    sag("Film", zahl == 0, f"{len(folge)} Bilder, davon {zahl} mit Selbstschnitten der Haut" + "".join(f"; {k}: Bilder {x[0][0]}-{x[-1][0]} bis {max(y[1] for y in x)} Paare, {x[0][2]}" for k, x in eigen.items()))
    sag("Film", klein[0] > .02, f"kleinste Dreiecksfläche {klein[0]:.3f} mm² ({klein[1]})")
    for art, soll in (("Nachbarfinger", 1.5), ("Daumen", 1.5), ("Handteller", 1)):
        x = tief.get(art, (0, ""))
        sag("Film", x[0] <= soll, f"{art}: höchstens {x[0]:.2f} mm tief (erlaubt {soll}) {x[1]}")
    sag("Film", stabt[0] <= 1, f"Stab samt Ein- und Ausfahrt: höchstens {stabt[0]:.2f} mm tief {stabt[1]}")
    sag("Film", dreh[0] <= 55, f"Daumenwinkel höchstens {dreh[0]:.1f} Grad {dreh[1]}")
    print(f"       Bilder mit Berührung verschiedener Teile: {fremd}")


def main():
    arg = sys.argv[sys.argv.index("--") + 1:]
    teil = arg.pop() if arg[-1] in ("film", "rest") else ""  # die ganze Messung dauert auf dem NAS über 15 Minuten
    n, fig = lade(arg[0])
    daten = json.load(open(arg[1]))
    halt = {k: fuenf(h) for k, h in daten["haltungen"].items()}
    zeilen, wert = [], {}

    def sag(p, gut, text):
        zeilen.append((p, gut, text))
        wert.setdefault(p, []).append(dict(gut=bool(gut), text=text))
        print(f"{p:4s} {'ok   ' if gut else 'NEIN '} {text}", flush=True)

    te = teile(n)
    info = n.info
    gerade = {f: (0, 0, 0, 0, 0) for f in FINGER} | {"D": (0, 0, 0, 0, 0)}
    vg = fig.haltung(gerade)
    platte = {f: r for f, r in n.nagel.items()}

    # P1
    ps = {f: vg[[i for i, k in enumerate(info) if k.get("f") == f]] for f in "DZMRK"}
    spitze = {f: ps[f][:, 1].max() for f in FINGER}
    sag("P1", abs(spitze["M"] / 190 - 1) < .02, f"Handlänge {spitze['M']:.1f} mm (190)")
    kn = vg[[i for i, k in enumerate(info) if k.get("f") != "D" and k.get("teil") != "ballen" and not k.get("loch") and 66 < n.v[i][1] < 97]]
    breite = kn[:, 0].max() - kn[:, 0].min()
    sag("P1", abs(breite / 90 - 1) < .02, f"Handbreite über die Knöchel {breite:.1f} mm (90)")
    dicke = kn[:, 2].max() - kn[np.abs(kn[:, 0]) < 14][:, 2].min()
    zeilen.append(("P1", True, f"Dicke an den Knöcheln {dicke:.1f} mm (etwa 30, nicht belegt)"))
    for f in FINGER:
        j = [fig.ruhe[S.nr(f, i)][:3, 3] for i in (1, 2, 3, 4)]
        l = [np.linalg.norm(j[i + 1] - j[i]) for i in range(3)]
        b = np.linalg.norm(vg[n.ring[f, "eg"][2]] - vg[n.ring[f, "eg"][6]])
        a = vg[n.ring[f, "netz"]]
        r = a[:, [0, 2]] - a[:, [0, 2]].mean(0)
        um = np.linalg.norm(r - np.roll(r, 1, 0), axis=1).sum() / np.pi
        ok = all(abs(x / y - 1) < .02 for x, y in zip(l, GLIED[f])) and abs(b / DICKE[f][1] - 1) < .02
        sag("P1", ok, f"{GLIEDNAME[f]}: Glieder {l[0]:.1f}/{l[1]:.1f}/{l[2]:.1f}, Breite am Endgelenk {b:.1f} ({DICKE[f][1]}), "
            f"Umfang/Pi am Ansatz {um:.1f} ({DICKE[f][0]})")
        if abs(um / DICKE[f][0] - 1) > .02:
            sag("P1", False, f"{GLIEDNAME[f]}: Dicke am Ansatz weicht {100 * (um / DICKE[f][0] - 1):+.1f} % ab")
    j = [fig.ruhe[S.nr("D", i)][:3, 3] for i in (1, 2, 3, 4)]
    l = [np.linalg.norm(j[i + 1] - j[i]) for i in range(3)]
    b = np.linalg.norm(vg[n.ring["D", "eg"][2]] - vg[n.ring["D", "eg"][6]])
    sag("P1", all(abs(x / y - 1) < .02 for x, y in zip(l, DAUMEN)) and abs(b / 22.3 - 1) < .02,
        f"Daumen: Glieder {l[0]:.1f}/{l[1]:.1f}/{l[2]:.1f}, Breite am Endgelenk {b:.1f} (22.3)")
    sag("P1", spitze["M"] > spitze["R"] > spitze["Z"] > spitze["K"],
        "Spitzen Mittel/Ring/Zeige/Klein " + "/".join(f"{spitze[f]:.0f}" for f in "MRZK"))

    # P4, P5
    for f in "DZMRK":
        t = Teil(n.v, te[f])
        for g, ring in ((2, "mg" if f != "D" else "gg"), (3, "eg")):
            if f == "D" and g == 2:
                continue  # liegt halb in der Falte, keine freie Innenseite
            m = fig.ruhe[S.nr(f, g)]
            m0 = fig.ruhe[S.nr(f, g - 1)]
            q = m0[:3, 2] + m[:3, 2]
            q /= np.linalg.norm(q)
            strahl = lambda r: t.b.ray_cast(Vector(m[:3, 3]), Vector(r))[3]
            innen, ruecken = strahl(q), strahl(-q)
            re, li = strahl(m[:3, 0]), strahl(-m[:3, 0])
            tiefe = ruecken / (innen + ruecken) * 100
            mitte = n.v[n.ring[f, ring]].mean(0) - m[:3, 3]
            sag("P4", 45 <= tiefe <= 55 and abs(re - li) / 2 <= 1,
                f"{GLIEDNAME[f]} {'Mittel' if g == 2 else 'End'}gelenk: {tiefe:.0f} % vom Rücken, {abs(re - li) / 2:.1f} mm neben der Mitte")
    schlimm = [0, 0]
    for f in "DZMRK":
        for g in (1, 2, 3):
            m = fig.ruhe[S.nr(f, g)]
            d = fig.ruhe[S.nr(f, g + 1)][:3, 3] - m[:3, 3]
            w = np.degrees(np.arccos(np.clip(m[:3, 1] @ d / np.linalg.norm(d), -1, 1)))
            soll = -(DAUMENRUHE[:, 0] if f == "D" else (rot((0, 0, 1), -BAU[f][3]) @ rot((0, 1, 0), -ROLLE[f]))[:, 0])
            x = np.degrees(np.arccos(np.clip(m[:3, 0] @ soll, -1, 1)))
            schlimm = [max(schlimm[0], w), max(schlimm[1], x)]
    sag("P5", max(schlimm) <= 1, f"größte Abweichung Knochenachse {schlimm[0]:.2f} Grad, Beugeachse {schlimm[1]:.2f} Grad")

    # P7
    fehlt = [f + g for f in FINGER for g in ("mg", "eg") if not all((f, g + s) in n.ring for s in ("-", "", "+"))]
    ab = max(abs(info[n.ring[f, g + s][0]]["u"] - info[n.ring[f, g][0]]["u"]) for f in FINGER for g in ("mg", "eg") for s in "-+")
    sag("P7", not fehlt, f"je drei Ringe an Mittel- und Endgelenk, am Rücken höchstens {ab:.1f} mm vom Gelenk")

    # P8
    gemeinsam = 0
    for q in n.f:
        fs = {info[i].get("f") for i in q if info[i].get("ring") and info[i]["ring"] != "netz" and info[i]["f"] != "D"}
        gemeinsam += len(fs) > 1
    luft = []
    for a, b in ("ZM", "MR", "RK"):
        pa = np.array([vg[i] for i, k in enumerate(info) if k.get("f") == a and k.get("ring") and k["ring"] != "netz"])
        luft.append(Teil(vg, te[b]).abstand(pa).min())
    frei = {f: 100 * max(info[i]["u"] for i in n.ring[f, "netz"]) / GLIED[f][0] for f in FINGER}
    sag("P8", gemeinsam == 0 and min(luft) > 0 and min(frei.values()) >= 45 and max(frei.values()) <= 55,
        f"gemeinsame Dreiecke {gemeinsam}, Luft zwischen gestreckten Fingern {'/'.join(f'{x:.1f}' for x in luft)} mm, "
        f"frei ab {'/'.join(f'{frei[f]:.0f}' for f in FINGER)} % des Grundglieds (Soll 45 bis 55)")

    # P9, P10, P21, P22
    ruhe = halt["Ruhe"]
    stab = daten["stab"]
    sp, sd = stabachse(stab)
    sf = lambda q: np.linalg.norm((q - sp) - np.outer((q - sp) @ sd, sd), axis=1) - STAB_R
    end = lambda f, g: [q for q in te[f] if all(glied(info[i], f) == g for i in q)]

    def glied(k, f):
        fuge = np.cumsum(GLIED[f] if f != "D" else DAUMEN)
        return 1 + int(k["u"] > fuge[0]) + int(k["u"] > fuge[1])

    if teil == "film":
        film(fig, te, Schnitte(n.f, info), daten, end, (sp, sd, sf), sag)
        print(f"\n{sum(z[1] for z in zeilen)} von {len(zeilen)} bestanden")
        return

    for name, h in halt.items():
        tief = dict(finger=0, teller=0, stab=0, daumen=0)
        ort = {}
        for z in range(11):
            t = z / 10
            hh, _ = weg(ruhe, h, t, name)
            v = fig.haltung(hh)
            flaeche = {f: Teil(v, te[f]) for f in "DZMRKH"}
            pkt = {f: dicht(v, te[f]) for f in "DZMRK"}
            for a, b in ("ZM", "MR", "RK"):
                d = max(-flaeche[b].abstand(pkt[a]).min(), -flaeche[a].abstand(pkt[b]).min())
                if d > tief["finger"]:
                    tief["finger"], ort["finger"] = d, f"{a}{b} bei {t:.1f}"
            for a in FINGER:
                vorn = dicht(v, end(a, 3) + end(a, 2))
                d = -flaeche["H"].abstand(vorn).min()
                if 0 < d < 15 and d > tief["teller"]:
                    tief["teller"], ort["teller"] = d, f"{a} bei {t:.1f}"
                dd = dicht(v, end("D", 3) + end("D", 2))
                d = max(-flaeche[a].abstand(dd).min(), -flaeche["D"].abstand(pkt[a]).min())
                if d < 15 and d > tief["daumen"]:
                    tief["daumen"], ort["daumen"] = d, f"{a} bei {t:.1f}"
            if name.startswith("Stab") and t >= .62:  # vorher liegt der Stab noch nicht in der Hand
                for a in "DZMRKH":
                    d = -sf(pkt[a] if a != "H" else dicht(v, te["H"])).min()
                    if d > tief["stab"]:
                        tief["stab"], ort["stab"] = d, f"{a} bei {t:.1f}"
        sag("P9", tief["finger"] <= 1.5 and tief["teller"] <= 1 and tief["stab"] <= 1 and tief["daumen"] <= 1.5,
            f"{name}: Nachbarfinger {tief['finger']:.1f} {ort.get('finger', '')}, Handteller {tief['teller']:.1f} {ort.get('teller', '')}"
            + (f", Stab {tief['stab']:.1f} {ort.get('stab', '')}" if name.startswith("Stab") else "") + f", Daumen {tief['daumen']:.1f} {ort.get('daumen', '')}" + " mm tief (mit 10 Zwischenbildern)")
        # Endhaltung
        def a2(f, g, f2, g2):
            x, y = end(f, g), end(f2, g2)
            return min(np.abs(Teil(v, y).abstand(dicht(v, x))).min(), np.abs(Teil(v, x).abstand(dicht(v, y))).min())
        d_ein = max(max(-flaeche[a].abstand(dicht(v, end("D", 3) + end("D", 2))).min(), -flaeche["D"].abstand(pkt[a]).min()) for a in FINGER)
        d_ein = max(0, d_ein) if d_ein < 15 else 0
        if name == "Faust":
            x = max(a2("D", 3, "M", 2), min(a2("D", 3, "Z", 2), a2("D", 2, "Z", 2)))
            sag("P21", d_ein <= 1.5 and x <= 1, f"Faust: Daumen zu Zeige- und Mittelfinger höchstens {x:.1f} mm Luft, steckt {d_ein:.1f} mm")
            pal = {f: Teil(v, te["H"]).abstand(dicht(v, end(f, 3))).min() for f in FINGER}
            sag("P9", max(pal.values()) <= 1.5, "Faust: Kuppen zum Handteller " + ", ".join(f"{GLIEDNAME[f]} {x:+.1f}" for f, x in pal.items()) + " mm")
        elif name == "Zeigen":
            x = a2("D", 3, "M", 2)
            sag("P21", d_ein <= 1.5 and x <= 1, f"Zeigen: Daumen zum Mittelfinger {x:.1f} mm, steckt {d_ein:.1f} mm")
        elif name == "Spitzgriff":
            x = a2("D", 3, "Z", 3)
            sag("P10", x <= 1, f"Spitzgriff: Kuppen {x:.1f} mm auseinander")
            sag("P21", d_ein <= 1.5 and x <= 1, f"Spitzgriff: Ziel {x:.1f} mm, steckt {d_ein:.1f} mm")
        elif name == "Schlüsselgriff":
            x = a2("D", 3, "Z", 2)
            sag("P21", d_ein <= 1.5 and x <= 1, f"Schlüsselgriff: Beere zum Zeigefinger {x:.1f} mm, steckt {d_ein:.1f} mm")
        elif name.startswith("Stab"):
            l = {f: [sf(dicht(v, end(f, g))).min() for g in (1, 2, 3)] for f in FINGER}
            sag("P10", max(max(x) for x in l.values()) <= 2,
                "Stab: Luft je Glied " + ", ".join(f"{GLIEDNAME[f]} " + "/".join(f"{y:.1f}" for y in x) for f, x in l.items()))
            x = sf(dicht(v, end("D", 3))).min()
            sag("P21", x <= 2 and x >= -1.5 and d_ein <= 1.5, f"Stab: Daumen {x:+.1f} mm am Stab, steckt {d_ein:.1f} mm im Finger")
        elif name == "Flach":
            hoch = {GLIEDNAME[f]: dicht(v, end(f, 3))[:, 2].min() - TISCH for f in "DZMRK"}
            ballen = dicht(v, te["H"])
            hoch |= {"Daumenballen": ballen[ballen[:, 0] > 5][:, 2].min() - TISCH, "Kleinfingerballen": ballen[ballen[:, 0] < -5][:, 2].min() - TISCH}
            tief_t = TISCH - v[:, 2].min()
            sag("P21", tief_t <= 1 and max(x for k, x in hoch.items() if k != "Kleinfingerballen") <= 1, "Flach auf dem Tisch: Abstand " + ", ".join(f"{a} {x:+.1f}" for a, x in hoch.items())
                + f" mm, tiefster Durchtritt {max(0, tief_t):.1f} mm")
        wi = max(S.daumenwinkel(weg(ruhe, h, z / 10, name)[0]["D"]) for z in range(11))
        sag("P22", wi <= 55, f"{name}: Daumenwinkel höchstens {wi:.0f} Grad")

    sch = Schnitte(n.f, info)
    # Einzelbewegungen und Daumen zu allen Kuppen: Finger dürfen sich nicht durchdringen
    proben = [(x, y) for x, y in einzeln(ruhe)] + [("Daumen zur " + x, fuenf(y)) for x, y in daten.get("kuppen", {}).items()]
    for name, h in proben:
        tief, ort = 0, ""
        for z in range(1, 6):
            v = fig.haltung(mische(ruhe, h, z / 5))
            fl = {f: Teil(v, te[f]) for f in "DZMRK"}
            for a, b in ("ZM", "MR", "RK", "DZ", "DM", "DR", "DK"):
                pa = dicht(v, end("D", 3) + end("D", 2)) if a == "D" else dicht(v, te[a])
                d = max(-fl[b].abstand(pa).min(), -fl[a].abstand(dicht(v, te[b])).min())
                if tief < d < 15:
                    tief, ort = d, f"{a}{b} bei {z / 5:.1f}"
        zusatz, gut = "", True
        if name.startswith("Daumen zur"):
            f = dict(Zeige="Z", Mittel="M", Ring="R", Klein="K")[name.split()[-1]]
            x = min(np.abs(fl[f].abstand(dicht(v, end("D", 3)))).min(), np.abs(fl["D"].abstand(dicht(v, end(f, 3)))).min())
            zusatz, gut = f", Kuppen {x:.1f} mm auseinander", x <= 1
        eigen = len(sch.sorten(v)[0])
        sag("Einz", tief <= 1.5 and gut and not eigen, f"{name}: Durchdringung {tief:.1f} mm {ort}, Selbstschnitte der Haut {eigen}{zusatz}")

    # Selbstschnitte und Durchdringung in Grundform und jedem Filmbild
    p, fl = sch.paare(n.v), sch.flaechen(n.v)
    sag("P13", not p and fl.min() > .02, f"Grundform: {len(p)} Selbstschnitte (Nagelfalz eingeschlossen), kleinste Fläche {fl.min():.3f} mm²")
    if teil != "rest":
        film(fig, te, sch, daten, end, (sp, sd, sf), sag)

    # P11, P12
    for f in FINGER:
        h = dict(gerade)
        h[f] = (0, 90, 0, 0, 0)
        d = []
        for x in (gerade, h):
            v = fig.haltung(x)
            m = S.stellung(x)
            a, b = m[S.nr(f, 1)], m[S.nr(f, 2)]
            r = -(a[:3, 2] + b[:3, 2])
            r /= np.linalg.norm(r)
            t = Teil(v, te[f])
            q = b[:3, 3]
            ruecken = t.b.ray_cast(Vector(q), Vector(r))[3]
            seiten = sum(t.b.ray_cast(Vector(q), Vector(s * a[:3, 0]))[3] for s in (1, -1))
            d.append((ruecken, seiten))
        o = fig.haltung(h, korrigiert=False)
        t = Teil(o, te[f])
        ohne = t.b.ray_cast(Vector(q), Vector(r))[3] / d[0][0]
        sag("P11", d[1][0] / d[0][0] >= .85 and d[1][1] / d[0][1] >= .85,
            f"{GLIEDNAME[f]} bei 90 Grad: Knöchel {100 * d[1][0] / d[0][0]:.0f} % (ohne Korrekturform {100 * ohne:.0f} %), Breite {100 * d[1][1] / d[0][1]:.0f} %")
    vf = fig.haltung(halt["Faust"])
    for f in FINGER:
        x = volumen(vf, te[f]) / volumen(vg, te[f])
        sag("P12", x >= .9, f"{GLIEDNAME[f]}: Rauminhalt in der Faust {100 * x:.0f} %")

    # P13
    k = Counter(frozenset(e) for q in n.f for e in zip(q, q[1:] + q[:1]))
    offen = [e for e, c in k.items() if c == 1]
    nahtk = {frozenset((a, b)) for a, b in zip(n.naht, n.naht[1:] + n.naht[:1])}
    a = np.array([n.v[list(q)] for q in n.f])
    fl = np.linalg.norm(np.cross(a[:, 1] - a[:, 0], a[:, 2] - a[:, 0]), axis=1) / 2
    nf = np.cross(a[:, 1] - a[:, 0], a[:, 2] - a[:, 0])
    nf /= np.linalg.norm(nf, axis=1)[:, None]
    nb = {}
    for i, q in enumerate(n.f):
        for e in zip(q, q[1:] + q[:1]):
            nb.setdefault(frozenset(e), []).append(i)
    knick = [(np.degrees(np.arccos(np.clip(nf[p[0]] @ nf[p[1]], -1, 1))), e) for e, p in nb.items() if len(p) == 2]
    um = [(w, [(info[i].get("f"), info[i].get("ring") or info[i].get("teil")) for i in e]) for w, e in knick if w > 150]
    falz = np.array([all(info[i].get("ring") in ("falz", "nagel") for i in q) for q in n.f])  # steile Wand am Nagel, gewollt
    gegen = int((((nf[:, None] * n.nn).sum(2).mean(1) <= 0) & ~falz).sum())  # Dreiecke gegen die Hautrichtung
    sag("P13", gegen == 0 and set(offen) == nahtk and max(k.values()) == 2 and fl.min() > .02 and not um,
        f"{len(n.f)} Dreiecke, {len(n.v)} Punkte, offene Kanten {len(offen)} (nur Nahtring {len(nahtk)}), kleinste Fläche {fl.min():.3f} mm², "
        f"gegen die Hautrichtung {gegen}, Knicke über 150 Grad {len(um)} {um[:3] if um else ''}")

    # P14
    for f in FINGER:
        p, g, _ = GLIED[f]
        lage = [p - info[n.ring[f, "mg"][4]]["u"], p + g - info[n.ring[f, "eg"][4]]["u"], info[n.ring[f, "netz"][4]]["u"]]
        hohl = [i for i, k in enumerate(info) if k.get("teil") == "teller" and k.get("dy") == -8.5 and k.get("f") == f and k["s"] == 4]
        h = GG[f][1] - n.v[hohl[0]][1]
        sag("P14", 2 - 1.5 <= lage[0] <= 3 + 1.5 and 5.5 <= lage[1] <= 9.5 and 12.5 <= lage[2] <= 21.5 and 5.3 <= h <= 11.8,
            f"{GLIEDNAME[f]}: Falten {lage[0]:.1f} hinter Mittelgelenk, {lage[1]:.1f} hinter Endgelenk, {lage[2]:.1f} vor und {h:.1f} hinter Grundgelenk")

    # P15
    for f in "DZMRK":
        r = platte[f][:14]
        m = fig.ruhe[S.nr(f, 3)]
        q = (n.v[r] - m[:3, 3]) @ m[:3, :3]
        b, l = np.ptp(q[:, 0]), np.ptp(q[:, 1])
        fest = fig.w[platte[f], S.nr(f, 3)].min()
        starr = fig.haltung(halt["Faust"])[platte[f]]
        d0 = np.linalg.norm(n.v[platte[f]][:, None] - n.v[platte[f]][None], axis=2)
        d1 = np.linalg.norm(starr[:, None] - starr[None], axis=2)
        sag("P15", .9 <= b / l <= 1.05 and fest == 1 and np.abs(d1 - d0).max() < .01 and abs(b / NAGEL[f][0] - 1) < .03,
            f"{GLIEDNAME[f]}: Nagel {b:.1f} x {l:.1f} mm (Soll {NAGEL[f][0]} x {NAGEL[f][1]}), Verhältnis {b / l:.2f}, Endknochen {100 * fest:.0f} %, "
            f"Verformung {np.abs(d1 - d0).max():.3f} mm")
    schlecht = [z for z in zeilen if not z[1]]
    print(f"\n{len(zeilen) - len(schlecht)} von {len(zeilen)} bestanden")
    if len(arg) > 2:
        json.dump(wert, open(arg[2], "w"), ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()
