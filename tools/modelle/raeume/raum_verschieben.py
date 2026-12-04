"""Raum-GLB unveraendert an einen anderen Platz im Haus legen (nur Verschiebung, UV und UV2 bleiben bitgleich in der Anordnung).

    blender -b --factory-startup --python tools/modelle/raeume/raum_verschieben.py -- --quelle=<datei.glb> --ziel=<datei.glb> --dx=<m> --dy=<m> --dz=<m>

Warum: Die Zellen hinterzimmer_s23 / bibliothek_s23 im Atlas der Raeume wurden mit der UV2 gebacken, die Blender 4.5 aus dem Modul machte
(GLB-Erzeuger „Blender I/O v4.5“). Blender 5.2 legt die Smart-UV-Inseln anders an, ein neu gebautes Modul passt dann nicht mehr zu den Zellen
(uv2_pruefung: Verdeckung schwarz, auch beim unveraenderten raeume_halbling_s23.py). Die Quell-GLB ist die des Steinhauses (s3_g1, Versatz 0,62 / -0,22 / 2,6);
dx, dy, dz = Versatz im neuen Haus minus Versatz im Steinhaus. Anker, Namen und Extras bleiben.
"""
import os
import sys

sys.dont_write_bytecode = True

import bpy
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
opt = dict((a[2:].split("=", 1) + ["1"])[:2] for a in args if a.startswith("--"))
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=opt["quelle"])
d = Vector((float(opt["dx"]), float(opt["dy"]), float(opt["dz"])))
neu = [o for o in bpy.data.objects if o.parent is None]
for o in neu: o.location += d
bpy.context.view_layer.update()
bpy.ops.object.select_all(action="DESELECT")
for o in bpy.data.objects: o.select_set(True)
os.makedirs(os.path.dirname(opt["ziel"]), exist_ok=True)
bpy.ops.export_scene.gltf(filepath=opt["ziel"], export_format="GLB", use_selection=True, export_yup=True, export_apply=True,
                          export_texcoords=True, export_normals=True, export_vertex_color="ACTIVE", export_all_vertex_colors=False,
                          export_image_format="NONE", export_materials="EXPORT", export_extras=True, export_cameras=False, export_lights=False)
print("geschrieben", opt["ziel"], os.path.getsize(opt["ziel"]), "Bytes", len(neu), "Wurzelobjekte")
