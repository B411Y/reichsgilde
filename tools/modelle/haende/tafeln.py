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
from messen import fuenf, mische, weg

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
    return n, S.Figur(n, netz.ecknormalen(n)), (*netz.stumpf(n), None, bild.STUMPF)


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
            f.append((name if z == 2 else "", r, t))
    bild.tafel(aus, f, len(d["haltungen"]), zelle=(150, 235), titel="Haltungen: vom Rücken, von der Daumenseite, von innen", mitte=(0, 72, -14))


def einzeln(ruhe):
    """Jeder Finger allein bis an seine Grenzen, mit den Kopplungen aus Bauplan c.4."""
    aus = []
    for f, (g, m, e) in dict(Z=(85, 95, 62), M=(85, 95, 62), R=(82, 95, 62), K=(80, 90, 60)).items():
        h = dict(ruhe)
        h[f] = (g, m, e, 0, 0)
        mit = dict(Z={}, M=dict(R=.45, Z=.2), R=dict(M=.4, K=.45), K=dict(R=.6, M=.2))[f]
        for a, x in mit.items():
            h[a] = tuple(np.array(ruhe[a]) + x * (np.array([g, m, e, 0, 0]) - np.array(ruhe[a])))
        aus.append((dict(Z="Zeige", M="Mittel", R="Ring", K="Klein")[f] + "finger gebeugt", h))
    strecke = dict(ruhe) | dict(Z=(-20, 0, 0, 0, 0), M=(-20, 0, 0, 0, 0), R=(-18, 0, 0, 0, 0), K=(-22, 0, 0, 0, 0))
    aus.append(("alle überstreckt", strecke))
    aus.append(("gespreizt", dict(Z=(0, 2, 0, 14, 0), M=(0, 2, 0, 0, 0), R=(0, 2, 0, -11, 0), K=(0, 2, 0, -22, 0), D=(-26, -4, -6, 0, 0))))
    aus.append(("Daumen gebeugt", dict(ruhe) | dict(D=(14, 4, 5, 55, 80))))
    aus.append(("Daumen weit ab", dict(ruhe) | dict(D=(-10, 24, 4, 0, -5))))
    return aus


def grenzen(datei, aus):
    d = json.load(open(datei))
    ruhe = fuenf(d["haltungen"]["Ruhe"])
    n, fig, arm = figur()
    f = []
    alle = einzeln(ruhe) + [("Daumen zur " + x, fuenf(h)) for x, h in d.get("kuppen", {}).items() if x != "Kuppe Zeige"]
    for z, (_, r) in enumerate(BLICK):
        for name, h in alle:
            v, nn = fig.haltung(h, normalen=True)
            f.append((name if z == 2 else "", r, [(v, n.f, nn, bild.GRAU), arm]))
    f = [x for teil in (slice(0, 6), slice(6, None)) for z in range(3) for x in f[z * len(alle):(z + 1) * len(alle)][teil]
         + [("", np.eye(3), [])] * (6 - len(alle[teil]))]
    bild.tafel(aus, f, 6, zelle=(205, 236), titel="Jeder Finger einzeln und Grenzen: vom Rücken, von der Daumenseite, von innen",
               mitte=(0, 72, -14))


def ablauf(d):
    """Liste (Sekunden, Name, Haltung) für den Film."""
    h = {k: fuenf(x) for k, x in d["haltungen"].items()}
    r = h["Ruhe"]
    teile = [("Ruhe", r, .5)]
    for name in ("Flach", "Faust"):
        teile += [(name, h[name], .8), (name, h[name], .5), ("Ruhe", r, .7)]
    for name, x in einzeln(r)[:4]:
        teile += [(name, x, .5), (name, x, .2), ("Ruhe", r, .45)]
    for name in ("Kuppe Zeige", "Kuppe Mittel", "Kuppe Ring", "Kuppe Klein"):
        if name in d.get("kuppen", {}):
            x = fuenf(d["kuppen"][name])
            teile += [("Daumen zur " + name, x, .5), ("Daumen zur " + name, x, .25)]
    teile += [("Ruhe", r, .6)]
    for name in ("Zeigen", "Spitzgriff", "Schlüsselgriff", "Stab 40 mm"):
        teile += [(name, h[name], .7), (name, h[name], .55), ("Ruhe", r, .6)]
    return teile


def film(datei, ordner, von=0, bis=10 ** 6):
    d = json.load(open(datei))
    n, fig, arm = figur()
    teile = ablauf(d)
    bilder, vorher, ruhe = [], teile[0], teile[0][1]
    for t in teile[1:]:
        k = max(1, round(t[2] * 24))
        for i in range(1, k + 1):
            s = i / k
            s = s * s * (3 - 2 * s)
            if t[0] in ("Faust", "Zeigen", "Stab 40 mm") and vorher[0] == "Ruhe":
                h = weg(ruhe, t[1], s, t[0])
            elif t[0] == "Ruhe" and vorher[0] in ("Faust", "Zeigen", "Stab 40 mm"):
                h = weg(ruhe, vorher[1], 1 - s, vorher[0])
            else:
                h = mische(vorher[1], t[1], s)
            name = t[0] if t[0] != "Ruhe" else (vorher[0] if s < .5 else "Ruhe")
            griff = min(1, max(0, (s - .1) / .38)) if t[0].startswith("Stab") and vorher[0] == "Ruhe" else \
                (1 if t[0].startswith("Stab") else (max(0, 1 - s / .5) if vorher[0].startswith("Stab") else 0))
            bilder.append((name, h, griff))
        vorher = t
    os.makedirs(ordner, exist_ok=True)
    s = bild.szene(1280, 720, 410, 48)
    bild.text("", 0, -108, 10)
    schrift = bpy.context.scene.objects["t"]
    mat = bild.stoff("haut", bild.GRAU)
    st = bild.stoff("arm", bild.STUMPF)
    holz = bild.stoff("holz", HOLZ)
    lage = [((-125, 6, 0), BLICK[0][1]), ((0, 6, 0), BLICK[1][1]), ((125, 6, 0), BLICK[2][1])]
    m = np.array([0, 72, -14.])
    hand, stock = [], []
    for ort, r in lage:
        hand.append(bild.netz("h", n.v, n.f, mat))
        bild.netz("a", (arm[0] - m) @ r.T + ort, arm[1], st)
        sv, sf, _, _ = stab(d["stab"], -65, 60)
        stock.append((bild.netz("s", sv, sf, holz), sv))
    print("Bilder", len(bilder), flush=True)
    for i, (name, h, griff) in enumerate(bilder):
        if not von <= i < bis:
            continue
        v, nn = fig.haltung(h, normalen=True)
        for (ort, r), o, (so, sv) in zip(lage, hand, stock):
            o.data.vertices.foreach_set("co", ((v - m) @ r.T + ort).ravel())
            o.data.normals_split_custom_set([tuple(r @ e) for q in nn for e in q])
            o.data.update()
            weit = sv + np.array([0, 90, -110.]) * (1 - griff)
            so.data.vertices.foreach_set("co", ((weit - m) @ r.T + ort).ravel())
            so.data.update()
            so.hide_render = griff <= 0
        schrift.data.body = name
        s.render.filepath = f"{ordner}/b{i:04d}.png"
        bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:]
    if a[0] == "film":
        film(a[1], a[2], *(int(x) for x in a[3:]))
    else:
        dict(form=form, haltungen=haltungen, grenzen=grenzen)[a[0]](*a[1:])
