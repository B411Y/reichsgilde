# kiste_glb.py - Kiste mit zweiter UV-Lage (Zeichenfeld) als GLB, Kopie von glb.py mit den Aenderungen UV2 und Fernstufen aus eigenen Netzen
# AUFRUF: bl kiste_glb.py -- <teil> <quellordner> <ziel.glb> <Knotenname> [fern]     fern: <teil>_fern1/_fern2 ohne Bilder, Knoten <Knotenname>_Fern1/2
import bpy, sys, numpy as np
teil, q, ziel, knoten = sys.argv[sys.argv.index("--") + 1:][:4]; FERN = "fern" in sys.argv
bpy.ops.wm.read_factory_settings(use_empty=True); bl = lambda a: np.stack([a[..., 0], -a[..., 2], a[..., 1]], -1)
mat = bpy.data.materials.new("Holz_" + knoten); mat.use_nodes = True; nt = mat.node_tree; bs = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
if not FERN:
    def bild(art, daten):
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load("%s/%s_%s.png" % (q, teil, art))
        if daten: t.image.colorspace_settings.name = "Non-Color"
        return t.outputs[0]
    m = nt.nodes.new("ShaderNodeNormalMap"); k = nt.nodes.new("ShaderNodeSeparateColor")
    for a, b in ((bild("farbe", 0), bs.inputs["Base Color"]), (bild("normal", 1), m.inputs["Color"]), (m.outputs[0], bs.inputs["Normal"]), (bild("orm", 1), k.inputs[0]), (k.outputs[1], bs.inputs["Roughness"]), (k.outputs[2], bs.inputs["Metallic"])): nt.links.new(a, b)
bs.inputs["Specular IOR Level"].default_value = .3; obs = []
for name, kn in ([(teil + "_fern1", knoten + "_Fern1"), (teil + "_fern2", knoten + "_Fern2")] if FERN else [(teil, knoten)]):
    G = np.load("%s/%s_fertig.npz" % (q, name)); me = bpy.data.meshes.new(kn); me.from_pydata(bl(G["ecken"]).tolist(), [], G["dreiecke"].tolist()); assert len(me.polygons) == len(G["dreiecke"])
    for lage, uv in (("UVMap", G["uv"]), ("Zeichenfeld", G["uv2"])):
        u = uv.reshape(-1, 2).astype(np.float32).copy(); u[:, 1] = 1 - u[:, 1]; me.uv_layers.new(name=lage).data.foreach_set("uv", u.ravel())
    for p in me.polygons: p.use_smooth = True
    me.normals_split_custom_set(bl(G["normalen"]).reshape(-1, 3).tolist()); me.materials.append(mat); o = bpy.data.objects.new(kn, me); bpy.context.scene.collection.objects.link(o); o.select_set(True); obs.append(o); print(kn, len(me.polygons))
bpy.context.view_layer.objects.active = obs[0]
bpy.ops.export_scene.gltf(filepath=ziel, use_selection=True, export_format="GLB", export_tangents=True, export_yup=True, export_image_format="NONE" if FERN else "AUTO")
