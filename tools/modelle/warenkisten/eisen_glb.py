"""Schreibt Netz und Kartenblatt des Eisenbuendels in eine GLB, mit Tangenten, ohne Fernstufen (eine UV-Lage; die Kisten nehmen kiste_glb.py).
Aufruf: blender -b --factory-startup -P eisen_glb.py -- <teil> <quellordner> <zielordner> <Knotenname>
Quelle: <teil>_fertig.npz (ecken, dreiecke, uv, normalen), <teil>_farbe.png, <teil>_normal.png, <teil>_orm.png; Ziel: <teil>.glb"""
import bpy, sys, numpy as np, os
teil, q, ziel, knoten = sys.argv[sys.argv.index("--") + 1:]
os.makedirs(ziel, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
G = np.load("%s/%s_fertig.npz" % (q, teil))
E, T, UV, NL = G["ecken"], G["dreiecke"], G["uv"], G["normalen"]
bl = lambda a: np.stack([a[..., 0], -a[..., 2], a[..., 1]], -1)
me = bpy.data.meshes.new(knoten)
me.from_pydata(bl(E).tolist(), [], T.tolist())
u = me.uv_layers.new(name="UVMap")
uv = UV.reshape(-1, 2).copy(); uv[:, 1] = 1 - uv[:, 1]
u.data.foreach_set("uv", uv.astype(np.float32).ravel())
for p in me.polygons:
    p.use_smooth = True
me.normals_split_custom_set(bl(NL).reshape(-1, 3).tolist())
mat = bpy.data.materials.new("Splat_" + teil.capitalize()); mat.use_nodes = True
nt = mat.node_tree; bs = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
a = nt.nodes.new("ShaderNodeTexImage"); a.image = bpy.data.images.load("%s/%s_farbe.png" % (q, teil))
b = nt.nodes.new("ShaderNodeTexImage"); b.image = bpy.data.images.load("%s/%s_normal.png" % (q, teil)); b.image.colorspace_settings.name = "Non-Color"
m = nt.nodes.new("ShaderNodeNormalMap")
nt.links.new(a.outputs[0], bs.inputs["Base Color"]); nt.links.new(b.outputs[0], m.inputs["Color"]); nt.links.new(m.outputs[0], bs.inputs["Normal"])
bs.inputs["Roughness"].default_value = .9; bs.inputs["Metallic"].default_value = 0; bs.inputs["Specular IOR Level"].default_value = .3
# Metall und Rauheit aus einem Bild (glTF: G Rauheit, B Metall)
e = nt.nodes.new("ShaderNodeTexImage"); e.image = bpy.data.images.load("%s/%s_orm.png" % (q, teil)); e.image.colorspace_settings.name = "Non-Color"
k = nt.nodes.new("ShaderNodeSeparateColor"); nt.links.new(e.outputs[0], k.inputs[0]); nt.links.new(k.outputs[1], bs.inputs["Roughness"]); nt.links.new(k.outputs[2], bs.inputs["Metallic"])
me.materials.append(mat)
o = bpy.data.objects.new(knoten, me); bpy.context.scene.collection.objects.link(o)

o.select_set(True); bpy.context.view_layer.objects.active = o
bpy.ops.export_scene.gltf(filepath="%s/%s.glb" % (ziel, teil), use_selection=True, export_format="GLB", export_tangents=True, export_yup=True, export_image_format="AUTO")
