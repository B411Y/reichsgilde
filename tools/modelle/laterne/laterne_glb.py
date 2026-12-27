# laterne_glb.py - Laterne als GLB: Netze Koerper, Horn, Buegel, Ring, Haken und die leeren Knoten Standflaeche, Griff, Haengepunkt, Flamme, Licht
# AUFRUF: blender -b --factory-startup -P laterne_glb.py -- <quellordner> <ziel.glb>
import bpy, sys, json, numpy as np
q, ziel = sys.argv[sys.argv.index("--") + 1:][:2]; J = json.load(open(q + "/laterne.json"))
bpy.ops.wm.read_factory_settings(use_empty=True); bl = lambda a: np.stack([a[..., 0], -a[..., 2], a[..., 1]], -1); O = {}
def stoff(name, karte):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; bs = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"); bs.inputs["Specular IOR Level"].default_value = .3; m.use_backface_culling = True
    def bild(datei, daten=False):
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(q + "/" + datei, check_existing=True)
        if daten: t.image.colorspace_settings.name = "Non-Color"
        return t
    f = bild(karte); nt.links.new(f.outputs[0], bs.inputs["Base Color"])
    if name == "Laterne":
        n = nt.nodes.new("ShaderNodeNormalMap"); k = nt.nodes.new("ShaderNodeSeparateColor")
        for a, b in ((bild("laterne_normal.png", 1).outputs[0], n.inputs["Color"]), (n.outputs[0], bs.inputs["Normal"]), (bild("laterne_orm.png", 1).outputs[0], k.inputs[0]), (k.outputs[1], bs.inputs["Roughness"]), (k.outputs[2], bs.inputs["Metallic"])): nt.links.new(a, b)
    else: nt.links.new(f.outputs[1], bs.inputs["Alpha"]); bs.inputs["Roughness"].default_value = .62; m.surface_render_method = "BLENDED"
    return m
def netz(name, P, NN, U, stoffe, wahl=None, ort=(0, 0, 0), eltern=None, elternort=(0, 0, 0)):
    e, t = np.unique((P.reshape(-1, 3) - ort).round(6), axis=0, return_inverse=True); me = bpy.data.meshes.new(name); me.from_pydata(bl(e).tolist(), [], t.reshape(-1, 3).tolist()); assert len(me.polygons) == len(P)
    u = U.reshape(-1, 2).astype(np.float32).copy(); u[:, 1] = 1 - u[:, 1]; me.uv_layers.new(name="UVMap").data.foreach_set("uv", u.ravel())
    for p in me.polygons: p.use_smooth = True
    me.normals_split_custom_set(bl(NN).reshape(-1, 3).tolist())
    for m in stoffe: me.materials.append(m)
    if wahl is not None: me.polygons.foreach_set("material_index", wahl.astype(np.int32))
    return knoten(name, ort, eltern, elternort, me)
def knoten(name, ort, eltern=None, elternort=(0, 0, 0), me=None):
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); o.location = bl(np.subtract(ort, elternort)); o.select_set(True); O[name] = o
    if eltern: o.parent = O[eltern]
    return o
G = np.load(q + "/laterne_fertig.npz"); P, U, N = G["ecken"][G["dreiecke"]], G["uv"], G["normalen"]; M = stoff("Laterne", "laterne_farbe.png")
ORT = {"Buegel": J["buegel"], "Ring": J["ring"]}; ELT = {"Ring": "Buegel"}
for n, a, b in J["teile"]: e = ELT.get(n); netz(n, P[a:b], N[a:b], U[a:b], [M], ort=ORT.get(n, (0, 0, 0)), eltern=e, elternort=ORT.get(e, (0, 0, 0)))
H = np.load(q + "/horn.npz"); f = np.cross(H["P"][:, 1] - H["P"][:, 0], H["P"][:, 2] - H["P"][:, 0]); f /= np.linalg.norm(f, axis=1, keepdims=True)
netz("Horn", H["P"], np.repeat(f[:, None], 3, 1), H["U"], [stoff("Laternenhorn_innen", "horn_farbe.png"), stoff("Laternenhorn_aussen", "horn_farbe.png")], H["aussen"])
for n, o, e in (("Standflaeche", (0, 0, 0), None), ("Griff", J["griff"], "Buegel"), ("Haengepunkt", J["haken"], None), ("Flamme", J["flamme"], None), ("Licht", J["licht"], None)): knoten(n, o, e, ORT.get(e, (0, 0, 0)))
bpy.context.view_layer.objects.active = O["Koerper"]
bpy.ops.export_scene.gltf(filepath=ziel, use_selection=True, export_format="GLB", export_tangents=True, export_yup=True, export_image_format="AUTO"); print("Dreiecke", len(P) + len(H["P"]))
