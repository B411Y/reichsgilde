"""Bildtafeln der Hand (Blender, Cycles): mehrere Ansichten als gedrehte Kopien in einem einzigen Bild."""

import math
import sys

import bpy
import numpy as np
from mathutils import Vector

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


def sonnen(nur=None):
    """Haupt- und Fülllicht. nur: Sammlung, die allein beleuchtet wird und Schatten wirft (sonst fielen Schatten in die Nachbarzelle)."""
    for name, rich, st, winkel in (("haupt", (-.75, .75, .55), 2.7, 9), ("fuell", (.9, -.2, .7), .45, 40)):
        l = bpy.data.lights.new(name, "SUN")
        l.energy, l.angle = st, math.radians(winkel)
        o = bpy.data.objects.new(name, l)
        o.rotation_euler = Vector(rich).to_track_quat("Z", "Y").to_euler()
        bpy.context.scene.collection.objects.link(o)
        if nur:
            o.light_linking.receiver_collection = nur
            o.light_linking.blocker_collection = nur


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
    sonnen()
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


def beschnitten(p, f, n, b, h, streifen):
    """Flächen am Rand der Zelle glatt abschneiden (Sutherland-Hodgman an vier Kanten), Normalen mitführen."""
    grenzen = ((0, 1, b), (0, -1, b), (1, 1, h - streifen / 2), (1, -1, h - streifen / 2))
    punkte, flaechen, normalen = [], [], []
    for k, q in enumerate(f):
        e = [(p[i], np.asarray(n[k][j]) if n is not None else np.zeros(3)) for j, i in enumerate(q)]
        for achse, z, w in grenzen:
            neu = []
            for (a, na), (c, nc) in zip(e, e[1:] + e[:1]):
                da, dc = w - z * a[achse], w - z * c[achse]
                if da >= 0:
                    neu.append((a, na))
                if da * dc < 0:
                    t = da / (da - dc)
                    neu.append((a + (c - a) * t, na + (nc - na) * t))
            e = neu
            if len(e) < 3:
                break
        if len(e) > 2:
            flaechen.append(tuple(range(len(punkte), len(punkte) + len(e))))
            punkte += [x for x, _ in e]
            normalen.append([y for _, y in e])
    return np.array(punkte).reshape(-1, 3), flaechen, normalen if n is not None else None


def tafel(datei, felder, spalten, breite=2400, zelle=(170, 260), titel=None, proben=160, linien=False, mitte=(0, 75, -8), rand=7, ausschnitt=False):
    """felder: Liste aus (Beschriftung, Drehung 3x3, [(Punkte, Flächen, Normalen, Farbe)…], wahlweise eigene Mitte).

    Ohne Ausschnitt ist jede Zelle so groß wie das größte Modell samt Rand; die Beschriftung bekommt immer einen eigenen Streifen
    darunter. Mit Ausschnitt gilt die Größe aus „zelle“, und alles außerhalb wird abgeschnitten (Nahansichten).
    """
    streifen = 15
    kasten = []
    for feld in felder:
        r, teile = feld[1], feld[2]
        q = np.vstack([np.asarray(v) @ r.T for v, *_ in teile]) if teile else np.zeros((1, 3))
        kasten.append((q.min(0)[:2], q.max(0)[:2]))
    if not ausschnitt:
        gross = max(float((b - a)[0]) for a, b in kasten), max(float((b - a)[1]) for a, b in kasten)
        zelle = (gross[0] + 2 * rand, gross[1] + 2 * rand + streifen)
    zeilen = math.ceil(len(felder) / spalten)
    kopf = 26 if titel else 0
    gb, gh = zelle[0] * spalten, zelle[1] * zeilen + kopf
    hoehe = round(breite * gh / gb)
    s = szene(breite, hoehe, max(gb, gh), proben)
    for o in [o for o in bpy.data.objects if o.type == "LIGHT"]:
        bpy.data.objects.remove(o)
    stoffe = {}
    if titel:
        text(titel, 0, gh / 2 - 19, 13)
    for i, feld in enumerate(felder):
        name, r, teile = feld[:3]
        m = np.array(feld[3] if len(feld) > 3 else mitte) @ r.T if ausschnitt else np.array([*(kasten[i][0] + kasten[i][1]) / 2, 0])
        cx = (i % spalten + .5) * zelle[0] - gb / 2
        cy = gh / 2 - kopf - (i // spalten + .5) * zelle[1]
        zelle_c = bpy.data.collections.new(f"zelle{i}")
        if teile:
            sonnen(zelle_c)
        for v, f, n, farbe, *uv in teile:  # farbe: Farbwert oder eine Funktion, die den Stoff baut; uv: je Ecke, für Bilder
            if farbe not in stoffe:
                stoffe[farbe] = farbe() if callable(farbe) else stoff("s", farbe)
            p = np.asarray(v) @ r.T - m
            if ausschnitt:
                p, f, n = beschnitten(p, f, n, zelle[0] / 2 - 2, zelle[1] / 2 - 2, streifen)
                if not f:
                    continue
            p = p + np.array([cx, cy + streifen / 2, 0])
            o = netz(name, p, f, stoffe[farbe], None if n is None else [np.asarray(e) @ r.T for e in n])
            zelle_c.objects.link(o)
            if uv:
                o.data.uv_layers.new().data.foreach_set("uv", np.asarray(uv[0], float).ravel())
            if linien:
                d = netz(name + "l", p, f, stoffe.setdefault("linie", stoff("l", (.03, .05, .12))))
                w = d.modifiers.new("w", "WIREFRAME")
                w.thickness = .35
                w.offset = 1
        text(name, cx, cy - zelle[1] / 2 + 5, min(9, zelle[0] / 14 if ausschnitt else 9))
    s.render.filepath = datei
    s.render.image_settings.file_format = "PNG"
    bpy.ops.render.render(write_still=True)


def bemalt(ordner, ton, staerke, grundhell):
    """Stoff mit den Handbildern: Grundton der Figur mal Handbild, Relief und Zeichnung je nach Stärke (Männer 1, Frauen weniger)."""
    def baue():
        m = stoff("haut", ton)
        t, l, b = m.node_tree.nodes, m.node_tree.links, m.node_tree.nodes["Principled BSDF"]
        x = t.new("ShaderNodeTexImage")
        x.image = bpy.data.images.load(f"{ordner}/hand_ton.png", check_existing=True)
        r = t.new("ShaderNodeTexImage")
        r.image = bpy.data.images.load(f"{ordner}/hand_relief.png", check_existing=True)
        r.image.colorspace_settings.name = "Non-Color"
        r.image.alpha_mode = "CHANNEL_PACKED"
        te = t.new("ShaderNodeSeparateColor")
        l.new(r.outputs[0], te.inputs[0])

        def rechne(art, *w):
            k = t.new("ShaderNodeMath")
            k.operation = art
            for i, y in enumerate(w):
                if hasattr(y, "links"):
                    l.new(y, k.inputs[i])
                else:
                    k.inputs[i].default_value = y
            return k.outputs[0]
        fein = rechne("POWER", rechne("MULTIPLY", te.outputs[2], 2.0), staerke)
        f = t.new("ShaderNodeVectorMath")
        f.operation = "MULTIPLY"
        l.new(x.outputs[0], f.inputs[0])
        f.inputs[1].default_value = [y / grundhell for y in ton]
        g = t.new("ShaderNodeVectorMath")
        g.operation = "SCALE"
        l.new(f.outputs[0], g.inputs[0])
        l.new(fein, g.inputs["Scale"])
        l.new(g.outputs[0], b.inputs["Base Color"])
        l.new(r.outputs[1], b.inputs["Roughness"])
        nk = t.new("ShaderNodeNormalMap")
        nk.inputs[0].default_value = staerke
        co = t.new("ShaderNodeCombineColor")
        l.new(te.outputs[0], co.inputs[0])
        l.new(te.outputs[1], co.inputs[1])
        nx, ny = (rechne("SUBTRACT", rechne("MULTIPLY", te.outputs[i], 2.0), 1.0) for i in (0, 1))
        nz = rechne("SQRT", rechne("MAXIMUM", rechne("SUBTRACT", 1.0, rechne("ADD", rechne("MULTIPLY", nx, nx), rechne("MULTIPLY", ny, ny))), .01))
        l.new(rechne("ADD", rechne("MULTIPLY", nz, .5), .5), co.inputs[2])
        l.new(co.outputs[0], nk.inputs[1])
        l.new(nk.outputs[0], b.inputs["Normal"])
        return m
    return baue


GRAU = (.48, .455, .43)
