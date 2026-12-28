"""Baut die Quelldatei der linken Hand: Netz, Knochen, Gewichte, Korrekturformen, Haltungen.

    blender -b --factory-startup -P bauen.py -- haltungen.json hand_links.blend

Maße in Metern, Achsen wie in form.py. In der Datei liegen die Haltungen als Bilder 1, 11, 21 … der Aktion „Haltungen“
(Marken mit Namen). Die Korrekturformen heißen mg_<finger> und gg_thumb; ihr Regler ist skelett.regler.
"""

import json
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.dont_write_bytecode = True

import bpy
import numpy as np
from mathutils import Matrix

import netz
import skelett as S
from form import BAU, FINGER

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
    # Haltungen
    if json_datei and os.path.exists(json_datei):
        halt = json.load(open(json_datei))["haltungen"]
        szene = bpy.context.scene
        for z, (name, h) in enumerate(halt.items()):
            bild = 1 + 10 * z
            szene.timeline_markers.new(name, frame=bild)
            stell = S.stellung(h)
            for i, k in enumerate(S.KNOCHEN):
                b = r.pose.bones[k]
                e = 0 if i == 0 or (i - 1) % 4 == 0 else i - 1
                rel = lambda x: x[i] if i == 0 else np.linalg.inv(x[e]) @ x[i]
                basis = np.linalg.inv(rel(fig.ruhe)) @ rel(stell)
                b.rotation_mode = "QUATERNION"
                b.rotation_quaternion = Matrix(basis.tolist()).to_quaternion()
                b.keyframe_insert("rotation_quaternion", frame=bild)
            for f in FORMEN:
                s = me.shape_keys.key_blocks[FORMEN[f]]
                s.value = float(S.regler(f, h))
                s.keyframe_insert("value", frame=bild)
        szene.frame_end = 1 + 10 * (len(halt) - 1)
        szene.frame_set(1)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(ziel), compress=True)
    print("gespeichert", ziel, len(n.v), "Punkte", len(n.f), "Dreiecke")


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:]
    baue(a[0], a[1])
