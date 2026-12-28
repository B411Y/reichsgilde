"""Baut die Quelldatei der linken Hand: Netz, Knochen, Gewichte, Korrekturformen, Haltungen.

    blender -b --factory-startup -P bauen.py -- haltungen.json hand_links.blend

Maße in Metern, Achsen wie in form.py. In der Datei liegen die Haltungen als Bilder 1, 11, 21 … (Marken mit Namen), dazwischen
die Übergänge. Die Korrekturformen heißen mg_<finger> und gg_thumb; ihr Regler folgt über einen Treiber dem Gelenkwinkel, das Spiel
rechnet dasselbe (skelett.regler_aus).
"""

import json
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.dont_write_bytecode = True

import bpy
import numpy as np

import netz
import skelett as S
from form import FINGER
from uebergaenge import DAUMEN_FREI, paare, strecke

SCHRITT = 10  # Bilder von einer Haltung zur nächsten

FORMEN = {f: f"mg_{S.NAMEN[f]}" for f in FINGER} | {"D": f"gg_{S.NAMEN['D']}"}


def baue(json_datei, ziel):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    n = netz.baue()
    nn = netz.ecknormalen(n)
    fig = S.Figur(n, nn)
    me = bpy.data.meshes.new("hand_links")
    me.from_pydata([tuple(p / 1000) for p in n.v], [], n.f)
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    me.normals_split_custom_set([tuple(e) for q in nn for e in q])
    m = bpy.data.materials.new("haut_grau")
    m.diffuse_color = (.6, .57, .54, 1)
    me.materials.append(m)
    o = bpy.data.objects.new("hand_links", me)
    bpy.context.collection.objects.link(o)
    for i, k in enumerate(S.KNOCHEN):
        g = o.vertex_groups.new(name=k)
        for p in np.nonzero(fig.w[:, i])[0]:
            g.add([int(p)], float(fig.w[p, i]), "REPLACE")
    o.shape_key_add(name="Basis")
    for f in FORMEN:
        s = o.shape_key_add(name=FORMEN[f], from_mix=False)
        for i in np.nonzero(np.abs(fig.k[f]).sum(1))[0]:
            s.data[int(i)].co = tuple((n.v[i] + fig.k[f][i]) / 1000)
    sauber = lambda k: {a: (float(b) if isinstance(b, (np.floating, float)) else b) for a, b in k.items()}
    me["punkte"] = json.dumps(dict(info=[sauber(k) for k in n.info], ring={"/".join(k): r for k, r in n.ring.items()},
                                   nagel=n.nagel, naht=n.naht))
    # Knochen
    a = bpy.data.armatures.new("skelett_hand_l")
    r = bpy.data.objects.new("skelett_hand_l", a)
    bpy.context.collection.objects.link(r)
    bpy.context.view_layer.objects.active = r
    bpy.ops.object.mode_set(mode="EDIT")
    for i, k in enumerate(S.KNOCHEN):
        b = a.edit_bones.new(k)
        t = fig.ruhe[i]
        lang = 80 if i == 0 else (8 if k.endswith("leaf_l") else np.linalg.norm(fig.ruhe[i + 1][:3, 3] - t[:3, 3]))
        b.head = tuple(t[:3, 3] / 1000)
        b.tail = tuple((t[:3, 3] + t[:3, 1] * lang) / 1000)
        b.align_roll(tuple(t[:3, 2]))
        if i:
            b.parent = a.edit_bones[S.KNOCHEN[0 if (i - 1) % 4 == 0 else i - 1]]
    bpy.ops.object.mode_set(mode="OBJECT")
    o.parent = r
    o.modifiers.new("skelett", "ARMATURE").object = r
    # Korrekturformen hängen am Gelenkwinkel, nicht an der Haltung: Regler = (1 / cos(Winkel / 2) - 1) / Vollausschlag
    voll = 1 / np.cos(np.radians(S.KORREKTUR_BEI / 2)) - 1
    for f in FORMEN:
        fc = me.shape_keys.key_blocks[FORMEN[f]].driver_add("value")
        for name, k in zip("wxyz", range(4)):
            x = fc.driver.variables.new()
            x.name = name
            x.targets[0].id = r
            x.targets[0].data_path = f'pose.bones["{S.KNOCHEN[S.nr(f, 2)]}"].rotation_quaternion[{k}]'
        fc.driver.type = "SCRIPTED"
        fc.driver.expression = f"max(0, sqrt(w*w+x*x+y*y+z*z)/max(abs(w),.3)-1)/{voll:.6f}*(w*x>0)"
    # Haltungen und die Wege dazwischen: Ruhe - Haltung - Ruhe ...; vor Faust und Zeigen steht die Zwischenhaltung mit freiem Daumen
    if json_datei and os.path.exists(json_datei):
        halt = json.load(open(json_datei))["haltungen"]
        szene = bpy.context.scene
        folge = [("Ruhe", halt["Ruhe"])]
        for a, b in paare(halt):
            weg = strecke(halt, a, b)
            if folge[-1][0] != a:
                folge.append((a, halt[a]))
            folge += [(b + " frei", x) for x in weg[1:-1]] + [(b, halt[b])]
            if b in DAUMEN_FREI:
                folge.append((b + " frei", weg[-2]))
            if (a, b) != paare(halt)[-1] and b != "Ruhe":
                folge.append(("Ruhe", halt["Ruhe"]))
        for k in S.KNOCHEN:
            r.pose.bones[k].rotation_mode = "QUATERNION"
        for z, (name, h) in enumerate(folge):
            bild = 1 + SCHRITT * z
            szene.timeline_markers.new(name, frame=bild)
            for k, q in zip(S.KNOCHEN, S.drehungen(h)):
                r.pose.bones[k].rotation_quaternion = q.tolist()
                r.pose.bones[k].keyframe_insert("rotation_quaternion", frame=bild)
        szene.frame_end = 1 + SCHRITT * (len(folge) - 1)
        szene.frame_set(1)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(ziel), compress=True)
    print("gespeichert", ziel, len(n.v), "Punkte", len(n.f), "Dreiecke")


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:]
    baue(a[0], a[1])
