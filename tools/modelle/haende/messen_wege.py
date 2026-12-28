"""Übergänge am tatsächlich verformten Netz der Blender-Datei messen (Bild für Bild, mit Treibern der Korrekturformen).

    blender -b --factory-startup -P messen_wege.py -- hand_links.blend haltungen.json [bericht.json]

Je Bild: Selbstschnitte der Haut, Eindringen (Nachbarfinger, Handteller, Daumen, in mm), kleinste Dreiecksfläche, steilste Falte.
Dazu jede Haltung mit 1 Grad Abweichung je Gelenk und in 24 Zufallsmischungen.
"""

import json
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.dont_write_bytecode = True

import bpy
import numpy as np

import messen as M
import skelett as S
from schnitte import Schnitte
from uebergaenge import wackeln


def falten(f):
    """Benachbarte Dreiecke je Kante."""
    k = {}
    for d, q in enumerate(f):
        for a, b in zip(q, q[1:] + q[:1]):
            k.setdefault(frozenset((a, b)), []).append(d)
    e = [(sorted(a), d) for a, d in k.items() if len(d) == 2]
    return np.array([a for a, _ in e]), np.array([d for _, d in e])


def main():
    arg = sys.argv[sys.argv.index("--") + 1:]
    n, fig = M.lade(arg[0])
    halt = json.load(open(arg[1]))["haltungen"]
    te, s = M.teile(n), Schnitte(n.f, n.info)
    f = np.array(n.f)
    kanten, zwei = falten(n.f)
    platte = np.array([n.info[a].get("ring") in ("falz", "nagel") and n.info[b].get("ring") in ("falz", "nagel") for a, b in kanten])

    def winkel(v):
        t = v[f]
        nn = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0])
        nn /= np.linalg.norm(nn, axis=1)[:, None]
        w = np.degrees(np.arccos(np.clip((nn[zwei[:, 0]] * nn[zwei[:, 1]]).sum(1), -1, 1)))
        w[platte] = 0
        i = int(w.argmax())
        return float(w[i]), kanten[i].tolist()

    def glied(q, x, ab):
        return all(n.info[i]["u"] > ab for i in q)
    laenge = lambda x: M.GLIED[x][0] if x != "D" else M.DAUMEN[0]
    vorn = {x: [q for q in te[x] if glied(q, x, laenge(x))] for x in "DZMRK"}

    def tief(v):
        fl = {x: M.Teil(v, te[x]) for x in "DZMRKH"}
        p = {x: M.dicht(v, te[x]) for x in "DZMRK"}
        pv = {x: M.dicht(v, vorn[x]) for x in "DZMRK"}
        return dict(finger=max(max(M.stecktiefe(fl[b], p[a]), M.stecktiefe(fl[a], p[b])) for a, b in ("ZM", "MR", "RK")),
                    teller=max(M.stecktiefe(fl["H"], pv[a]) for a in "ZMRK"),
                    daumen=max(max(M.stecktiefe(fl[a], pv["D"]), M.stecktiefe(fl["D"], p[a])) for a in "ZMRK"))

    szene = bpy.context.scene
    o = bpy.data.objects["hand_links"]
    marken = sorted((m.frame, m.name) for m in szene.timeline_markers)
    aus = {}
    for (a, na), (b, nb) in zip(marken, marken[1:]):
        z = dict(bilder=0, schnitte=0, finger=0, teller=0, daumen=0, klein=9.0, falte=0.0, wo=None, abweichung=0.0)
        for bild in range(a, b + 1):
            szene.frame_set(bild)
            dg = bpy.context.evaluated_depsgraph_get()
            me = o.evaluated_get(dg).to_mesh()
            v = np.zeros(len(me.vertices) * 3)
            me.vertices.foreach_get("co", v)
            v = v.reshape(-1, 3) * 1000
            z["bilder"] += 1
            z["schnitte"] += len(s.sorten(v)[0])
            for k, x in tief(v).items():
                z[k] = max(z[k], float(x))
            z["klein"] = min(z["klein"], float(s.flaechen(v).min()))
            w, k = winkel(v)
            if w > z["falte"]:
                z["falte"], z["wo"] = w, k
            if bild in (a, b) and (na if bild == a else nb) in halt:
                z["abweichung"] = max(z["abweichung"], float(np.linalg.norm(v - fig.haltung(halt[na if bild == a else nb]), axis=1).max()))
        z["ok"] = not z["schnitte"] and z["finger"] <= 1.5 and z["teller"] <= 1 and z["daumen"] <= 1.5 and z["abweichung"] < .01
        aus[f"{na} > {nb}"] = z
        print("ok   " if z["ok"] else "NEIN ", f"{na} > {nb}: {z['bilder']} Bilder, Selbstschnitte {z['schnitte']}, steckt Finger {z['finger']:.2f} "
              f"Handteller {z['teller']:.2f} Daumen {z['daumen']:.2f} mm, kleinste Fläche {z['klein']:.3f}, steilste Falte {z['falte']:.0f} Grad {z['wo']}, "
              f"Haltung getroffen auf {z['abweichung']:.4f} mm", flush=True)
    for k, h in halt.items():
        e, w, m = 0, (0, None), 0
        for _, x in wackeln(h):
            v = fig.haltung(x)
            e += len(s.sorten(v)[0])
            w = max(w, winkel(v), key=lambda y: y[0])
            m += 1
        aus[k + " +-1 Grad"] = dict(stellungen=m, schnitte=e, falte=w[0], wo=w[1], ok=not e)
        print("NEIN " if e else "ok   ", f"{k} mit 1 Grad Abweichung: {m} Stellungen, Selbstschnitte {e}, steilste Falte {w[0]:.0f} Grad {w[1]}", flush=True)
    print(f"\n{sum(x['ok'] for x in aus.values())} von {len(aus)} bestanden")
    if len(arg) > 2:
        json.dump(aus, open(arg[2], "w"), ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()
