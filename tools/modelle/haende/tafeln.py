"""Bildtafeln und Film der Hand.

    blender -b --factory-startup -P tafeln.py -- form <bild.png>
    blender -b --factory-startup -P tafeln.py -- haltungen <haltungen.json> <bild.png>
    blender -b --factory-startup -P tafeln.py -- grenzen <haltungen.json> <bild.png>
    blender -b --factory-startup -P tafeln.py -- film <haltungen.json> <ordner> [von bis]
"""

import json
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.dont_write_bytecode = True

import bpy
import numpy as np

import bild
import netz
import skelett as S
from form import FINGER, NAMEN, rot, X, Y, Z
from haltungen import STAB_R, stabachse
from ablauf import STABENDEN, bilder, einzeln, fuenf

HOLZ = (.36, .22, .12)


def stab(p, von=-75, bis=70):
    m, d = stabachse(p)
    u = np.cross(d, Z)
    u /= np.linalg.norm(u)
    w = np.cross(d, u)
    v, f = [], []
    k = 40
    for s in (von, bis):
        for i in range(k):
            a = 2 * np.pi * i / k
            v.append(m + d * s + STAB_R * (np.cos(a) * u + np.sin(a) * w))
    for i in range(k):
        f.append((i, (i + 1) % k, k + (i + 1) % k, k + i))
    f += [tuple(range(k)), tuple(range(k, 2 * k))]
    return np.array(v), f, None, HOLZ


def figur():
    n = netz.baue()
    return n, S.Figur(n, netz.ecknormalen(n)), (*netz.stumpf(n), bild.GRAU)


def form(aus):
    n, fig, arm = figur()
    f = [(k, r, [(n.v, n.f, fig.nn, bild.GRAU), arm]) for k, r in bild.ANSICHT.items()]
    bild.tafel(aus, f, 3, zelle=(150, 250), titel="Neue linke Hand, Grundform 190 x 90 mm", mitte=(0, 78, -12))


BLICK = [("vom Rücken", np.eye(3)), ("von der Daumenseite", rot(Y, -80)), ("von innen", rot(Y, -160))]


def haltungen(datei, aus):
    d = json.load(open(datei))
    n, fig, arm = figur()
    f = []
    for z, (_, r) in enumerate(BLICK):
        for name, h in d["haltungen"].items():
            v, nn = fig.haltung(fuenf(h), normalen=True)
            t = [(v, n.f, nn, bild.GRAU), arm]
            if name.startswith("Stab"):
                t.append(stab(d["stab"]))
            f.append((name, r, t))
    bild.tafel(aus, f, len(d["haltungen"]), zelle=(150, 235), titel="Haltungen: vom Rücken, von der Daumenseite, von innen", mitte=(0, 72, -14))


def grenzen(datei, aus):
    d = json.load(open(datei))
    ruhe = fuenf(d["haltungen"]["Ruhe"])
    n, fig, arm = figur()
    f = []
    alle = einzeln(ruhe) + [("Daumen zur " + x, fuenf(h)) for x, h in d.get("kuppen", {}).items() if x != "Kuppe Zeige"]
    for z, (_, r) in enumerate(BLICK):
        for name, h in alle:
            v, nn = fig.haltung(h, normalen=True)
            f.append((name, r, [(v, n.f, nn, bild.GRAU), arm]))
    f = [x for teil in (slice(0, 6), slice(6, None)) for z in range(3) for x in f[z * len(alle):(z + 1) * len(alle)][teil]
         + [("", np.eye(3), [])] * (6 - len(alle[teil]))]
    bild.tafel(aus, f, 6, zelle=(205, 236), titel="Jeder Finger einzeln und Grenzen: vom Rücken, von der Daumenseite, von innen",
               mitte=(0, 72, -14))


def nah(datei, alt, aus):
    """Nahansichten vorher und nachher. alt: Punkte und Normalen der früheren Hand als .npz (Grundform und Haltungen)."""
    d = json.load(open(datei))["haltungen"]
    n, fig, _ = figur()
    a = np.load(alt, allow_pickle=True)["hand"].item()
    vorne = rot(X, 62)  # Blick auf die Knöchel der Faust
    stellen = [("Kuppen mit Nägeln", "Grundform", rot(X, 25), (2, 170, -14), 1), ("Kuppen seitlich", "Grundform", rot(Y, -62) @ rot(Z, 0), (2, 166, -18), 1),
               ("Knöchel, Grundform", "Grundform", rot(X, -30) @ rot(Y, -25), (0, 96, 0), 1), ("Knöchel, Faust", "Faust", vorne, (-4, 92, -22), 1),
               ("Daumenansatz", "Grundform", rot(Y, -110), (26, 58, -16), 1), ("Daumenansatz, Faust", "Faust", rot(Y, -145), (18, 52, -28), 1),
               ("Daumenansatz, Zeigen", "Zeigen", rot(Y, -145), (18, 52, -28), 1)]
    f = []
    for wann in ("vorher", "nachher"):
        for name, h, r, m, _ in stellen:
            if wann == "vorher":
                v, fl, nn = a[h]
            else:
                fl = n.f
                v, nn = (n.v, fig.nn) if h == "Grundform" else fig.haltung(fuenf(d[h]), normalen=True)
            f.append((f"{name}, {wann}", r, [(v, fl, nn, bild.GRAU)], m))
    bild.tafel(aus, f, len(stellen), breite=3500, zelle=(90, 105), ausschnitt=True)


TOENE = [("Mann", (.468, .231, .159), 1.0), ("Frau", (.621, .429, .335), .2)]  # Haut am Unterarm von m_m1 und e_w1


def bemalung(datei, ordner, aus, namen="Flach,Faust,Ruhe"):
    """Bemalte Hand in beiden Fassungen: Ordner mit hand_ton.png und hand_relief.png."""
    d = json.load(open(datei))["haltungen"]
    n, fig, arm = figur()
    u = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "uv.json")))
    assert u["kennung"] == S.kennung(n), "uv.json passt nicht zum Netz"
    f = []
    for wer, ton, stark in TOENE:
        haut = bild.bemalt(ordner, ton, stark, .55)
        blick = BLICK[:2] + [("von innen", rot(Y, 180))]
        for h, (wo, r) in [(h, b) for h in namen.split(",") for b in blick]:
            v, nn = fig.haltung(fuenf(d[h]), normalen=True)
            f.append((f"{wer}, {h}, {wo}", r, [(v, n.f, nn, haut, u["uv"])]))
    bild.tafel(aus, f, len(f) // 2, breite=2800, titel="Bemalte Hand: oben Mann, unten Frau (gleiche Bilder)", mitte=(0, 72, -14), rand=4)


def film(datei, ordner, von=0, bis=10 ** 6):
    d = json.load(open(datei))
    n, fig, arm = figur()
    folge = bilder(d)
    os.makedirs(ordner, exist_ok=True)
    s = bild.szene(1280, 720, 470, 48)
    bild.text("", 0, -124, 10)
    schrift = bpy.context.scene.objects["t"]
    mat = bild.stoff("haut", bild.GRAU)
    holz = bild.stoff("holz", HOLZ)
    lage = [((-140, 8, 0), BLICK[0][1]), ((0, 8, 0), BLICK[1][1]), ((140, 8, 0), BLICK[2][1])]
    m = np.array([0, 72, -14.])
    hand, stock = [], []
    achse = stabachse(d["stab"])[1]
    for ort, r in lage:
        hand.append(bild.netz("h", n.v, n.f, mat))
        bild.netz("a", (arm[0] - m) @ r.T + ort, arm[1], mat, [np.asarray(e) @ r.T for e in arm[2]])
        sv, sf, _, _ = stab(d["stab"], *STABENDEN)
        stock.append((bild.netz("s", sv, sf, holz), sv))
    print("Bilder", len(folge), flush=True)
    for i, (name, h, lage_stab) in enumerate(folge):
        if not von <= i < bis:
            continue
        v, nn = fig.haltung(h, normalen=True)
        for (ort, r), o, (so, sv) in zip(lage, hand, stock):
            o.data.vertices.foreach_set("co", ((v - m) @ r.T + ort).ravel())
            o.data.normals_split_custom_set([tuple(r @ e) for q in nn for e in q])
            o.data.update()
            weit = sv - achse * (lage_stab or 0)  # gleitet zur Kleinfingerseite heraus
            so.data.vertices.foreach_set("co", ((weit - m) @ r.T + ort).ravel())
            so.data.update()
            so.hide_render = lage_stab is None
        schrift.data.body = name
        s.render.filepath = f"{ordner}/b{i:04d}.png"
        bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:]
    if a[0] == "film":
        film(a[1], a[2], *(int(x) for x in a[3:]))
    else:
        dict(form=form, haltungen=haltungen, grenzen=grenzen, nah=nah, bemalung=bemalung)[a[0]](*a[1:])
