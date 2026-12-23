"""G-1 Schritt 3a: Bilder der geschnittenen Stadttracht. Blender nur im Hintergrund, Cycles auf der CPU.

Aufruf (nie ohne -b):
  blender.exe -b --factory-startup -t 6 --python-exit-code 1 -P g1_bilder.py -- SATZ TEILE_ORDNER VERGLEICH_ORDNER KONTAKT_ORDNER AUSGABE_ORDNER KOERPER_ID
SATZ: ansichten | vergleich | gleichehoehe | nah | kontakt | glb
  TEILE_ORDNER     enthält teile.npz von g1_schnitte.py
  VERGLEICH_ORDNER enthält <id>_koerper.npz, m_w1_koerper.npz und heute.npz von g1_mensch_heute.py
  KONTAKT_ORDNER   enthält abstand.npz von g1_pruefen.py
  AUSGABE_ORDNER   neu oder bestehend; vorhandene Dateien werden nie überschrieben (Name bekommt ein Suffix)
Koordinaten: Millimeter im Binderaum (x links, y oben, z vorn); in Blender als Meter mit (x, -z, y).
"""
import math
import sys
from pathlib import Path
import numpy as np
import bpy
from mathutils import Vector

ARG = sys.argv[sys.argv.index("--") + 1:]
SATZ, TEILE, VERGL, KONTAKT, AUS, KID = ARG[0], Path(ARG[1]), Path(ARG[2]), Path(ARG[3]), Path(ARG[4]), ARG[5]
KLEIDUNG = Path(__file__).resolve().parents[2] / "game/assets/texturen/kleidung"
AUS.mkdir(exist_ok=True)

# Farben aus KleiderKatalog (Platz 0 jeder Farbreihe) und Shader KleiderNetz: (Muster, Ton)
ZONEN = {1: ("arbeitskleid", "804C42"), 2: ("arbeitskleid", "804C42"), 3: ("riemenschuh", "664739"), 4: ("leinenhaube", "C2B292"),
         5: ("langhemd", "C8B99E"), 6: ("langhemd", "C8B99E"), 7: ("wollstrumpf", "93866F"), 8: (None, None)}
NAMEN = {1: "wolle_oberteil", 2: "wolle_rock", 3: "schuh", 4: "haube", 5: "leinen_hemdrock", 6: "leinen_hemdoberteil", 7: "strumpf", 8: "leder"}


def lin(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return [x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c] + [1.0]


def frei(name):
    """Dateiname ohne Überschreiben."""
    p = AUS / name
    i = 2
    while p.exists():
        p = AUS / f"{Path(name).stem}_{i}{Path(name).suffix}"
        i += 1
    return p


def szene(breite, hoehe, proben=24):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    s = bpy.context.scene
    s.render.engine = "CYCLES"
    s.cycles.device = "CPU"
    s.cycles.samples = proben
    s.cycles.use_denoising = True
    s.render.resolution_x, s.render.resolution_y = breite, hoehe
    s.render.resolution_percentage = 100
    s.render.film_transparent = False
    w = bpy.data.worlds.new("w")
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (.42, .44, .47, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = .9
    s.world = w
    s.view_settings.view_transform = "Standard"
    return s


def material_stoff(zone):
    m = bpy.data.materials.new(NAMEN[zone])
    m.use_nodes = True
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Roughness"].default_value = .87
    muster, ton = ZONEN[zone]
    if muster is None:
        bsdf.inputs["Base Color"].default_value = (.087, .043, .024, 1)
        return m
    tc = nt.nodes.new("ShaderNodeTexCoord")
    mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (3, 3, 3)           # wie p*3 im Shader, in Metern
    img = nt.nodes.new("ShaderNodeTexImage")
    img.image = bpy.data.images.load(str(KLEIDUNG / (muster + ".png")))
    img.image.colorspace_settings.name = "Non-Color"
    img.interpolation = "Linear"
    sep = nt.nodes.new("ShaderNodeSeparateColor")
    div = nt.nodes.new("ShaderNodeMath")
    div.operation = "DIVIDE"
    div.inputs[1].default_value = .753
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.blend_type = "MULTIPLY"
    mix.inputs[0].default_value = 1.0
    mix.inputs[6].default_value = lin(ton)
    nt.links.new(tc.outputs["Object"], mp.inputs["Vector"])
    nt.links.new(mp.outputs["Vector"], img.inputs["Vector"])
    nt.links.new(img.outputs["Color"], sep.inputs["Color"])
    nt.links.new(sep.outputs["Red"], div.inputs[0])
    gray = nt.nodes.new("ShaderNodeCombineColor")
    for c in ("Red", "Green", "Blue"):
        nt.links.new(div.outputs[0], gray.inputs[c])
    nt.links.new(gray.outputs["Color"], mix.inputs[7])
    nt.links.new(mix.outputs[2], bsdf.inputs["Base Color"])
    return m


def material_einfach(name, rgb, rau=.6):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = rgb + (1,)
    b.inputs["Roughness"].default_value = rau
    return m


def material_farbe():
    m = bpy.data.materials.new("kontakt")
    m.use_nodes = True
    nt = m.node_tree
    for n in list(nt.nodes):
        if n.type != "OUTPUT_MATERIAL":
            nt.nodes.remove(n)
    a = nt.nodes.new("ShaderNodeAttribute")
    a.attribute_name = "abstand"
    e = nt.nodes.new("ShaderNodeEmission")
    nt.links.new(a.outputs["Color"], e.inputs["Color"])
    nt.links.new(e.outputs[0], nt.nodes["Material Output"].inputs["Surface"])
    return m


def netz(name, v, f, mats, matindex=None, uv=None, ort=(0, 0, 0), faktor=1.0, farbe=None, glatt=True):
    """v in mm (Modell), f Dreiecke; Blender-Koordinaten (x, -z, y) in Metern, optional skaliert und verschoben (ort in Metern, Blender)."""
    p = np.asarray(v, float) * faktor / 1000.
    b = np.stack([p[:, 0], -p[:, 2], p[:, 1]], 1) + np.array(ort)
    me = bpy.data.meshes.new(name)
    me.from_pydata(b.tolist(), [], np.asarray(f).tolist())
    me.update()
    for m in mats:
        me.materials.append(m)
    if matindex is not None:
        me.polygons.foreach_set("material_index", np.asarray(matindex, np.int32))
    me.polygons.foreach_set("use_smooth", [glatt] * len(me.polygons))
    if uv is not None:
        l = me.uv_layers.new(name="UVMap")
        idx = np.empty(len(me.loops), np.int32)
        me.loops.foreach_get("vertex_index", idx)
        l.data.foreach_set("uv", np.asarray(uv, float)[idx].ravel())
    if farbe is not None:
        a = me.color_attributes.new("abstand", "FLOAT_COLOR", "POINT")
        a.data.foreach_set("color", np.column_stack([farbe, np.ones(len(farbe))]).ravel())
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    return o


def koerper(kid, ort=(0, 0, 0), faktor=1.0):
    z = np.load(VERGL / f"{kid}_koerper.npz")
    haut = material_einfach("haut", (.78, .58, .46), .55)
    waesche = material_einfach("waesche", (.80, .76, .68), .85)
    o1 = netz(kid + "_koerper", z["v"], z["f"], [haut, waesche], np.where(z["fhaut"], 0, 1), ort=ort, faktor=faktor)
    o2 = netz(kid + "_kopf", z["kv"], z["kf"], [haut], None, ort=ort, faktor=faktor)
    return [o1, o2]


def teile_laden(pfad, ort=(0, 0, 0), faktor=1.0, auswahl=None, farbe=None):
    z = np.load(pfad)
    namen = sorted({n.rsplit("_", 1)[0] for n in z.files if n.endswith("_v")})
    objekte = []
    mats = {zn: material_stoff(zn) for zn in ZONEN}
    for n in namen:
        if auswahl and n not in auswahl:
            continue
        v, f, uv, zone = z[n + "_v"], z[n + "_f"], z[n + "_uv"], z[n + "_zone"]
        zs = sorted(set(int(x) for x in zone))
        fa = None
        if farbe is not None:
            fa = farbe(n, len(v), f)
            ml = [material_farbe()]
            mi = np.zeros(len(f), int)
        else:
            ml = [mats[x] for x in zs]
            mi = np.array([zs.index(int(x)) for x in zone])
        objekte.append(netz(n, v, f, ml, mi, uv=uv, ort=ort, faktor=faktor, farbe=fa))
    return objekte


def licht(blick):
    """Sonne von links oben vorn (aus Sicht der Kamera) plus weiches Himmelslicht; blick = Richtung Kamera -> Ziel."""
    d = Vector(blick).normalized()
    rechts = d.cross(Vector((0, 0, 1))).normalized()
    quelle = -d * 1.0 - rechts * .6 + Vector((0, 0, 1.0))
    sonne = bpy.data.lights.new("sonne", "SUN")
    sonne.energy = 3.2
    sonne.angle = math.radians(9)
    so = bpy.data.objects.new("sonne", sonne)
    so.rotation_euler = (-quelle).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.collection.objects.link(so)
    auf = bpy.data.lights.new("auf", "SUN")
    auf.energy = .9
    auf.angle = math.radians(40)
    ao = bpy.data.objects.new("auf", auf)
    ao.rotation_euler = (-(rechts * .8 + Vector((0, 0, 1.0)) - d * .2)).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.collection.objects.link(ao)


def kamera(ziel, az_grad, mass, hoch_grad=6, abstand=6.0, ortho=True):
    """Kamera um die Hochachse des Modells. az 0 = vorn (Modell +z, Blender -y), 90 = linke Körperseite (Modell +x)."""
    a = math.radians(az_grad)
    h = math.radians(hoch_grad)
    # Modellrichtung (sin a, 0, cos a) -> Blender (x, -z, y)
    r = Vector((math.sin(a) * math.cos(h), -math.cos(a) * math.cos(h), math.sin(h)))
    cam = bpy.data.cameras.new("kamera")
    cam.type = "ORTHO" if ortho else "PERSP"
    cam.ortho_scale = mass
    cam.clip_end = 50
    o = bpy.data.objects.new("kamera", cam)
    bpy.context.scene.collection.objects.link(o)
    o.location = Vector(ziel) + r * abstand
    o.rotation_euler = (-r).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.camera = o
    licht(-r)
    return o


def rendern(name):
    p = frei(name)
    bpy.context.scene.render.filepath = str(p)
    bpy.ops.render.render(write_still=True)
    print("BILD", p)
    return p


def rechts_vektor(az):
    a = math.radians(az)
    # Blicktrichtung Kamera -> Ziel ist -(sin a, -cos a, 0); "rechts" im Bild = Blickrichtung x oben
    return Vector((math.cos(a), math.sin(a), 0))


def ansichten():
    for az, nm in ((0, "vorn"), (180, "hinten"), (90, "links"), (270, "rechts"), (35, "dreiviertel")):
        szene(520, 720)
        koerper(KID)
        teile_laden(TEILE / "teile.npz")
        kamera((0, 0, .52), az, 1.32)
        rendern(f"ansicht_{KID}_{nm}.png")


def vergleich(gleich):
    f_mensch = 1046. / 1662. if gleich else 1.0
    mensch_h = 1.662 * f_mensch
    for az, nm in ((0, "vorn"), (90, "links"), (35, "dreiviertel"), (180, "hinten")):
        szene(1400, 800)
        r = rechts_vektor(az)
        abst = .62 if not gleich else .5
        o_m = tuple(-r * abst * (1 if az not in (90, 270) else .8))
        o_h = tuple(r * (.62 if not gleich else .5))
        koerper("m_w1", ort=o_m, faktor=f_mensch)
        teile_laden(VERGL / "heute.npz", ort=o_m, faktor=f_mensch)
        koerper(KID, ort=o_h)
        teile_laden(TEILE / "teile.npz", ort=o_h)
        kamera((0, 0, .5 * (1.662 if not gleich else 1.046)), az, 2.7 if not gleich else 1.9)
        bpy.context.scene.render.resolution_x = 1400 if not gleich else 1100
        rendern(f"vergleich_{'gleichehoehe' if gleich else 'masstab'}_{nm}.png")


def nah():
    # (Name, Blickziel (Modell mm), Azimut, Ausschnitt in m, Höhenwinkel, Auswahl)
    ansichten_nah = [
        ("saum_schuh_vorn", (0, 90, 0), 0, .62, 8),
        ("saum_schuh_dreiviertel", (60, 95, -30), 40, .5, 12),
        ("bund_seite", (110, 560, -20), 90, .55, 6),
        ("kragen_vorlaeufig", (0, 800, -10), 20, .42, 10),
        ("buendchen_arm", (320, 760, -60), 20, .38, 20),
        ("haube_vorlaeufig_dreiviertel", (0, 950, -10), 35, .40, 8),
    ]
    for nm, z, az, mass, hoch in ansichten_nah:
        szene(900, 900)
        koerper(KID)
        teile_laden(TEILE / "teile.npz")
        kamera((z[0] / 1000, -z[2] / 1000, z[1] / 1000), az, mass, hoch_grad=hoch)
        rendern(f"nah_{KID}_{nm}.png")


def kontakt():
    k = np.load(KONTAKT / "abstand.npz")

    def farbe(n, nv, f):
        p, d = k[n + "_p"], k[n + "_d"]
        u = np.unique(f)
        dv = np.zeros(nv)
        dv[u] = d[:len(u)]
        rampe = [(-1e9, (.85, .05, .05)), (0, (.95, .45, .05)), (1, (.95, .85, .1)), (2, (.35, .75, .25)), (4, (.1, .65, .6)), (8, (.15, .35, .8))]
        out = np.zeros((nv, 3))
        for i in range(nv):
            c = rampe[0][1]
            for g, col in rampe:
                if dv[i] >= g:
                    c = col
            out[i] = c
        return out

    for az, nm in ((0, "vorn"), (180, "hinten"), (90, "links")):
        szene(520, 720)
        z = np.load(VERGL / f"{KID}_koerper.npz")
        grau = material_einfach("grau", (.55, .55, .55), .9)
        netz("k", z["v"], z["f"], [grau], None)
        netz("kopf", z["kv"], z["kf"], [grau], None)
        teile_laden(TEILE / "teile.npz", farbe=farbe)
        kamera((0, 0, .52), az, 1.32)
        rendern(f"kontakt_{KID}_{nm}.png")


def glb():
    szene(64, 64)
    mats = {}
    z = np.load(TEILE / "teile.npz")
    for n in sorted({x.rsplit("_", 1)[0] for x in z.files if x.endswith("_v")}):
        v, f, uv, zone = z[n + "_v"], z[n + "_f"], z[n + "_uv"], z[n + "_zone"]
        zs = sorted(set(int(x) for x in zone))
        ml = []
        for x in zs:
            m = bpy.data.materials.new(f"stoff_{x}_{NAMEN[x]}")
            m.use_nodes = True
            b = next(nn for nn in m.node_tree.nodes if nn.type == "BSDF_PRINCIPLED")
            ton = ZONEN[x][1]
            b.inputs["Base Color"].default_value = lin(ton) if ton else (.087, .043, .024, 1)
            b.inputs["Roughness"].default_value = .87
            ml.append(m)
        netz(f"{KID}_{n}", v, f, ml, [zs.index(int(x)) for x in zone], uv=uv)
    blend = frei(f"{KID}_stadttracht_form.blend")
    bpy.ops.wm.save_as_mainfile(filepath=str(blend))
    ziel = frei(f"{KID}_stadttracht_form.glb")
    bpy.ops.export_scene.gltf(filepath=str(ziel), export_format="GLB", export_apply=False, use_selection=False, export_yup=True)
    print("GLB", ziel, "BLEND", blend)


if __name__ == "__main__":
    {"ansichten": ansichten, "vergleich": lambda: vergleich(False), "gleichehoehe": lambda: vergleich(True), "nah": nah, "kontakt": kontakt, "glb": glb}[SATZ]()
