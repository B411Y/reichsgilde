"""Kontrollbilder fuer Wohnhaus Stufe 4/5: liest fertige GLB und rendert sie mit den Trim-Texturen (Cycles, nur zum Ansehen).

    blender -b --factory-startup --python tools/modelle/neubau/bild_s45.py -- --ausgabe=<ordner> --praefix=<name> --glb=<datei>[@x[,y]] [--glb=...]
            [--sichten=vorn,45,oben,hinten] [--platte=<breite>x<tiefe>[@x,y]] [--auf=<breite>] [--proben=24] [--blatt=trim_s3]


Mehrere --glb nebeneinander (z. B. Stadtpalais neben dem Steinhaus: Groessenvergleich). Stoffe nach Namen: Haustein, Fachwerk, Schiefer und Firstblech
bekommen das Trim-Sheet (UVMap), die uebrigen Farbe. Rote Stange = 1,75 m. Nicht im Pixel-Look: Pixel 2 und 3 gehoeren in den Klicktest.
"""
import math
import os
import sys

import bpy
from mathutils import Vector

HIER = os.path.dirname(os.path.abspath(__file__))
WURZEL = os.path.dirname(os.path.dirname(os.path.dirname(HIER)))
TEX = os.path.join(WURZEL, "game", "assets", "texturen", "neubau")
args = sys.argv[sys.argv.index("--") + 1:]
opt, glbs, platten, kams = {}, [], [], []
for a in args:
    if a.startswith("--glb="): glbs.append(a[6:])
    elif a.startswith("--platte="): platten.append(a[9:])
    elif a.startswith("--kam="): kams.append(a[6:])
    elif a.startswith("--"): opt.update([(a[2:].split("=", 1) + ["1"])[:2]])
AUS = opt["ausgabe"]; PRAE = opt.get("praefix", "bild")
SICHTEN = [x for x in opt.get("sichten", "vorn,45,oben,hinten").split(",") if x]
BLATT = opt.get("blatt", "trim_s3")

bpy.ops.wm.read_factory_settings(use_empty=True)
szene = bpy.context.scene
szene.world = bpy.data.worlds.new("Welt")
szene.world.use_nodes = True
hg = szene.world.node_tree.nodes["Background"]
hg.inputs[0].default_value = (0.70, 0.76, 0.84, 1); hg.inputs[1].default_value = 1.0
bild = bpy.data.images.load(os.path.join(TEX, f"{BLATT}_albedo.png"))
TEXSTOFFE = {"Haustein", "Fachwerk", "Schiefer", "Firstblech", "Lehmputz"}
FARBEN = {"Fenster": (0.09, 0.11, 0.14), "Bleinetz": (0.1, 0.1, 0.11), "Hausfarbe": (0.55, 0.12, 0.10), "Holz": (0.30, 0.22, 0.15), "Eisen": (0.12, 0.12, 0.13), "Efeublatt": (0.22, 0.38, 0.14)}


def stoff_setzen(m):
    m.use_nodes = True
    knoten, links = m.node_tree.nodes, m.node_tree.links
    p = next(n for n in knoten if n.type == "BSDF_PRINCIPLED")
    base = m.name.split(".")[0]
    for l in list(p.inputs["Base Color"].links): links.remove(l)        # die Eckenfarbe des GLB (schwarz) nicht aufmultiplizieren
    if base == "Efeublatt":      # Platzhalter fuers Kontrollbild: gruene Blattflecken (im Spiel liest der Stoff die Blattbilder der Ebene der Halblinge)
        tc = knoten.new("ShaderNodeTexCoord"); vo = knoten.new("ShaderNodeTexVoronoi"); vo.inputs["Scale"].default_value = 70.0
        mt = knoten.new("ShaderNodeMath"); mt.operation = "LESS_THAN"; mt.inputs[1].default_value = 0.42
        links.new(tc.outputs["UV"], vo.inputs["Vector"]); links.new(vo.outputs["Distance"], mt.inputs[0]); links.new(mt.outputs["Value"], p.inputs["Alpha"])
        p.inputs["Base Color"].default_value = (0.17, 0.36, 0.09, 1.0)
        m.surface_render_method = "DITHERED"
        return
    if base in TEXSTOFFE:
        t = knoten.new("ShaderNodeTexImage"); t.image = bild
        links.new(t.outputs["Color"], p.inputs["Base Color"])
    else:
        p.inputs["Base Color"].default_value = (*FARBEN.get(base, (0.5, 0.5, 0.5)), 1.0)
    p.inputs["Roughness"].default_value = 0.85
    if base == "Bleinetz": p.inputs["Alpha"].default_value = 0.5


alle = []
for eintrag in glbs:
    pfad, _, ort = eintrag.partition("@")
    ox, oy = (list(map(float, ort.split(","))) + [0.0])[:2] if ort else (0.0, 0.0)
    vorher = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=pfad)
    neu = [o for o in bpy.data.objects if o not in vorher]
    for o in neu:
        if o.parent is None: o.location += Vector((ox, oy, 0))
        if o.type == "EMPTY": o.hide_render = True
        if o.name.split(".")[0] in ("Leerstand", "Geruest") and o.name.split(".")[0] != opt.get("zustand"): o.hide_render = True
    alle += neu
for m in bpy.data.materials: stoff_setzen(m)

# Platten und Gasse
def kasten(mn, mx, farbe, name):
    bpy.ops.mesh.primitive_cube_add()
    o = bpy.context.active_object; o.name = name
    o.scale = ((mx[0] - mn[0]) / 2, (mx[1] - mn[1]) / 2, (mx[2] - mn[2]) / 2)
    o.location = ((mx[0] + mn[0]) / 2, (mx[1] + mn[1]) / 2, (mx[2] + mn[2]) / 2)
    m = bpy.data.materials.new(name); m.use_nodes = True
    next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (*farbe, 1)
    o.data.materials.append(m)
    return o

kasten((-60, -60, -0.3), (60, 60, -0.01), (0.46, 0.55, 0.38), "Wiese")
xmin = xmax = 0.0
for p in platten:
    maß, _, ort = p.partition("@")
    b, t = map(float, maß.split("x"))
    ox, oy = (list(map(float, ort.split(","))) + [0.0])[:2] if ort else (0.0, 0.0)
    kasten((ox - b / 2, oy - t / 2, -0.01), (ox + b / 2, oy + t / 2, 0.0), (0.58, 0.55, 0.48), "Platte")
    kasten((ox - b / 2, oy - t / 2 - 3, -0.01), (ox + b / 2, oy - t / 2, 0.0), (0.45, 0.43, 0.40), "Gasse")
    xmin, xmax = min(xmin, ox - b / 2), max(xmax, ox + b / 2)
    stange = kasten((ox + b / 2 - 0.5 - 0.1, oy - t / 2 + 0.6 - 0.1, 0), (ox + b / 2 - 0.5 + 0.1, oy - t / 2 + 0.6 + 0.1, 1.75), (0.85, 0.2, 0.18), "Stange")

sonne = bpy.data.objects.new("Sonne", bpy.data.lights.new("Sonne", "SUN"))
sonne.data.energy = 3.4; sonne.rotation_euler = (math.radians(50), 0, math.radians(-38))
szene.collection.objects.link(sonne)
kam = bpy.data.objects.new("Kamera", bpy.data.cameras.new("Kamera")); szene.collection.objects.link(kam); szene.camera = kam
szene.render.engine = "CYCLES"; szene.cycles.device = "CPU"; szene.cycles.samples = int(opt.get("proben", 24))
szene.render.resolution_x, szene.render.resolution_y = int(opt.get("breite", 1600)), int(opt.get("hoehe", 1000))
szene.render.image_settings.file_format = "PNG"
mx = (xmin + xmax) / 2 if platten else 0.0
auf = float(opt.get("auf", max(xmax - xmin, 12.0)))
ziel = Vector((mx, 0.0, 5.0))
SICHT = {
    "vorn": (Vector((mx, -(auf * 2.2 + 12), 7.0)), ziel, 50 if auf < 20 else 45),
    "45": (Vector((mx + auf * 1.6 + 8, -auf * 1.6 - 8, auf * 0.95 + 9)), ziel, 42),
    "oben": (Vector((mx + 0.01, -3.0, auf * 2.2 + 25)), Vector((mx, 0.0, 0.0)), 42),
    "hinten": (Vector((mx, auf * 2.2 + 12, 7.0)), ziel, 50 if auf < 20 else 45),
    "hinten45": (Vector((mx - auf * 1.6 - 8, auf * 1.6 + 8, auf * 0.95 + 9)), ziel, 42),
}
for k in kams:                      # --kam=name,ax,ay,az,zx,zy,zz,brennweite: eigener Blick (Blender-Koordinaten)
    n_, *v = k.split(",")
    v = list(map(float, v))
    SICHT[n_] = (Vector(v[0:3]), Vector(v[3:6]), v[6])
    SICHTEN.append(n_)
os.makedirs(AUS, exist_ok=True)
for s in SICHTEN:
    auge, z, lens = SICHT[s]
    kam.location = auge
    kam.rotation_euler = (z - auge).to_track_quat("-Z", "Y").to_euler()
    kam.data.lens = lens
    szene.render.filepath = os.path.join(AUS, f"{PRAE}_{s}.png")
    bpy.ops.render.render(write_still=True)
    print("Bild", szene.render.filepath)
