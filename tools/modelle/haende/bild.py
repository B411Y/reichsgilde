"""Bildtafeln der Hand (Blender, Cycles): mehrere Ansichten als gedrehte Kopien in einem einzigen Bild."""

import math
import sys

import bpy
import numpy as np

from form import rot, X, Y, Z

# Blick: Drehung der Hand so, dass die gewünschte Seite zur Kamera (+z) und die Finger nach oben (+y) zeigen
ANSICHT = {
    "Rücken": np.eye(3),
    "Handteller": rot(Y, 180),
    "Daumenseite": rot(Y, -90),
    "Kleinfingerseite": rot(Y, 90),
    "Kuppen von vorn": rot(Z, 180) @ rot(X, 90),
    "Schräg": rot(X, -38) @ rot(Y, -38) @ rot(Z, 12),
}


def stoff(name, farbe, rau=.62):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*farbe, 1)
    b.inputs["Roughness"].default_value = rau
    b.inputs["Specular IOR Level"].default_value = .3
    return m


def netz(name, v, f, mat, norm=None, glatt=True):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(p) for p in v], [], [tuple(int(i) for i in t) for t in f])
    me.polygons.foreach_set("use_smooth", [glatt] * len(me.polygons))
    if norm is not None:
        me.normals_split_custom_set([tuple(e) for q in norm for e in q])
    me.materials.append(mat)
    o = bpy.data.objects.new(name, me)
    o.cycles.shadow_terminator_geometry_offset = .35  # sonst zackige Schatten an groben Dreiecken
    o.cycles.shadow_terminator_offset = .15
    bpy.context.collection.objects.link(o)
    return o


def szene(breite, hoehe, sicht, proben=160):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.render.engine = "CYCLES"
    try:
        p = bpy.context.preferences.addons["cycles"].preferences
        p.compute_device_type = "CUDA"
        p.get_devices()
        for d in p.devices:
            d.use = d.type == "CUDA"
        s.cycles.device = "GPU"
    except Exception as e:  # ohne Karte rechnet der Prozessor
        print("ohne Karte:", e, file=sys.stderr)
    s.cycles.samples = proben
    s.cycles.use_denoising = False  # der Entrauscher hängt auf der NAS
    s.cycles.max_bounces = 3
    s.view_settings.view_transform = "Standard"
    s.render.resolution_x, s.render.resolution_y = breite, hoehe
    w = bpy.data.worlds.new("w")
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (.93, .92, .90, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = .42
    s.world = w
    for name, rich, st, winkel in (("haupt", (-.75, .75, .55), 2.7, 9), ("fuell", (.9, -.2, .7), .45, 40)):
        l = bpy.data.lights.new(name, "SUN")
        l.energy, l.angle = st, math.radians(winkel)
        o = bpy.data.objects.new(name, l)
        from mathutils import Vector
        o.rotation_euler = Vector(rich).to_track_quat("Z", "Y").to_euler()
        s.collection.objects.link(o)
    c = bpy.data.cameras.new("k")
    c.type, c.ortho_scale, c.clip_end = "ORTHO", sicht, 5000
    o = bpy.data.objects.new("k", c)
    o.location = (0, 0, 1500)
    s.collection.objects.link(o)
    s.camera = o
    # Hintergrund: leuchtende Fläche, wirft und fängt keine Schatten
    m = bpy.data.materials.new("grund")
    m.use_nodes = True
    n = m.node_tree.nodes
    n.clear()
    e, a = n.new("ShaderNodeEmission"), n.new("ShaderNodeOutputMaterial")
    e.inputs[0].default_value = (.86, .855, .84, 1)
    m.node_tree.links.new(e.outputs[0], a.inputs[0])
    g = netz("grund", [(-3000, -3000, -900), (3000, -3000, -900), (3000, 3000, -900), (-3000, 3000, -900)], [(0, 1, 2, 3)], m, glatt=False)
    g.visible_diffuse = g.visible_glossy = g.visible_shadow = False
    return s


def text(t, x, y, gr=11, farbe=(.02, .02, .02), mitte=True):
    c = bpy.data.curves.new("t", "FONT")
    c.body, c.size = t, gr
    c.align_x = "CENTER" if mitte else "LEFT"
    m = bpy.data.materials.get("schrift")
    if not m:
        m = bpy.data.materials.new("schrift")
        m.use_nodes = True
        n = m.node_tree.nodes
        n.clear()
        e, a = n.new("ShaderNodeEmission"), n.new("ShaderNodeOutputMaterial")
        e.inputs[0].default_value = (*farbe, 1)
        m.node_tree.links.new(e.outputs[0], a.inputs[0])
    c.materials.append(m)
    o = bpy.data.objects.new("t", c)
    o.location = (x, y, 600)
    o.visible_shadow = False
    bpy.context.collection.objects.link(o)


def tafel(datei, felder, spalten, breite=2400, zelle=(170, 260), titel=None, proben=160, linien=False, mitte=(0, 75, -8)):
    """felder: Liste aus (Beschriftung, Drehung 3x3, [(Punkte, Flächen, Normalen, Farbe)…])."""
    zeilen = math.ceil(len(felder) / spalten)
    kopf = 26 if titel else 0
    gb, gh = zelle[0] * spalten, zelle[1] * zeilen + kopf
    hoehe = round(breite * gh / gb)
    s = szene(breite, hoehe, max(gb, gh), proben)
    stoffe = {}
    if titel:
        text(titel, 0, gh / 2 - 19, 13)
    for i, (name, r, teile) in enumerate(felder):
        cx = (i % spalten + .5) * zelle[0] - gb / 2
        cy = gh / 2 - kopf - (i // spalten + .5) * zelle[1]
        for v, f, n, farbe in teile:
            if farbe not in stoffe:
                stoffe[farbe] = stoff("s", farbe)
            p = (np.asarray(v) - np.array(mitte)) @ r.T + np.array([cx, cy + 6, 0])
            o = netz(name, p, f, stoffe[farbe], None if n is None else [np.asarray(e) @ r.T for e in n])
            if linien:
                d = netz(name + "l", p, f, stoffe.setdefault("linie", stoff("l", (.03, .05, .12))))
                w = d.modifiers.new("w", "WIREFRAME")
                w.thickness = .35
                w.offset = 1
        text(name, cx, cy - zelle[1] / 2 + 7, 9)
    s.render.filepath = datei
    s.render.image_settings.file_format = "PNG"
    bpy.ops.render.render(write_still=True)


GRAU = (.48, .455, .43)
STUMPF = (.62, .60, .58)
