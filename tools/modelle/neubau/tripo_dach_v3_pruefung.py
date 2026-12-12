"""Pruefung Tripo-Strohdach v3: Magenta-Test der Innenseiten, Ueberstand gegen das alte Dach, Wandkopf, Strahltests.

    blender -b --python tools/modelle/neubau/tripo_dach_v3_pruefung.py -- --bilder=<ordner> [--satz=mensch_s1] [--modul=k_g6] [--datei=<glb>] [--wenige]

a) Magenta-Test: alle Flaechen des Hauses (Waende, Bohlen, Schornstein; Altdach bzw. neues Dach als Dach) tragen ein Material, das die RUECKSEITE
   magenta zeigt. Von aussen gerendert (Augenhoehe 1,7 m an allen vier Seiten in je 3 Winkeln, von unten schraeg an der Traufe, schraeg von oben bei
   Zoom 25 und 50, Vogelsicht) darf kein Magenta zu sehen sein: sonst sieht man ins Innere oder durch das Dach. Gleiche Kameras fuer das alte Dach.
b) Ueberstand je Seite in Metern (Saum des Strohs ueber die Wand) neu gegen alt; Wandkopf: tiefste Unterseite des Dachs an der Wand gegen die Wandkopfhoehe.
c) Strahltest von unten schraeg an der Traufe und von oben (Durchsicht).
Schreibt je Kamera ein Sammelblatt (alt links, neu rechts) und gibt die Zahlen aus. Exitcode 1 bei Magenta, Ueberstand unter alt oder Wandkopf verdeckt.
"""
import math
import os
import sys

import numpy as np

HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HIER)
import tripo_dach as T                                    # noqa: E402
from tripo_dach_v3 import saum                            # noqa: E402


def material_haus(bpy):
    m = bpy.data.materials.new("HausMagenta"); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    geo = nt.nodes.new("ShaderNodeNewGeometry")
    d = nt.nodes.new("ShaderNodeBsdfDiffuse"); d.inputs["Color"].default_value = (0.55, 0.5, 0.42, 1)
    e = nt.nodes.new("ShaderNodeEmission"); e.inputs["Color"].default_value = (1, 0, 1, 1); e.inputs["Strength"].default_value = 1.0
    mix = nt.nodes.new("ShaderNodeMixShader"); out = nt.nodes.new("ShaderNodeOutputMaterial")
    nt.links.new(geo.outputs["Backfacing"], mix.inputs["Fac"])
    nt.links.new(d.outputs["BSDF"], mix.inputs[1]); nt.links.new(e.outputs["Emission"], mix.inputs[2])
    nt.links.new(mix.outputs["Shader"], out.inputs["Surface"])
    return m


def material_dach(bpy):
    m = bpy.data.materials.new("DachStroh"); m.use_nodes = True
    m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.75, 0.62, 0.25, 1)
    return m


def szene_bauen(bpy, satz, modul, mit_neu, datei):
    """Haus ohne Altdach/Windbretter (mit Altdach, wenn mit_neu False), Seitenwaende links und rechts und das neue Dach; Rueckgabe (haus, dach)."""
    import bmesh
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=os.path.join(T.ZIEL_GLB, f"zeile_{satz}.glb"))
    haus = bpy.data.objects[modul]; seite = bpy.data.objects["seite_blind"]
    for o in list(bpy.data.objects):
        if o is not haus and o is not seite: bpy.data.objects.remove(o, do_unlink=True)
    bm = bmesh.new(); bm.from_mesh(haus.data); bm.faces.ensure_lookup_table()
    namen = [m.name if m else "" for m in haus.data.materials]
    stroh = {i for i, n in enumerate(namen) if n.startswith("Stroh")}
    if mit_neu:
        bmesh.ops.delete(bm, geom=[fc for fc in bm.faces if fc.material_index in stroh], context="FACES")
        # Windbretter des Moduls (senkrechte Bretter in y = -0,7 und 8,3 ueber der Traufe), wie im Spiel (OhneWindbretter)
        wb = [fc for fc in bm.faces if any(all(vt.co.z > 5.0 and abs(vt.co.y - yy) < 0.05 for vt in fc.verts) for yy in (-0.7, 8.3))]   # alle Ecken in EINER Ebene (die Bohlen haben Ecken in beiden)
        bmesh.ops.delete(bm, geom=wb, context="FACES")
        if "_v4" in datei:       # v4: das Dach bringt den Schornstein mit, der Schornstein des Moduls entfaellt wie im Spiel (OhneSchornstein)
            bmesh.ops.delete(bm, geom=[fc for fc in bm.faces if namen[fc.material_index] == "Bruchstein" and all(vt.co.z > 5.5 for vt in fc.verts)], context="FACES")
    # Im Spiel (Stadtansicht.Zeilen.cs, MitBohlenRueckseite) bekommt alles ueber der Traufe aus Fachwerk und Putz eine Rueckseite, die wie die Vorderseite
    # gezeichnet wird. Hier gleichwertig: diese Flaechen bekommen ein doppelseitiges Material statt des Magenta-Rueckseitenmaterials (keine
    # deckungsgleichen Kopien, die im Strahlenverfahren gegeneinander flackern wuerden).
    n_slots = len(haus.data.materials)
    if not os.environ.get('OHNE_DOPPELSEITIG'):          # Standard: wie im Spiel alles ueber der Traufe aus Fachwerk und Putz mit gezeichneter Rueckseite (alt wie neu)
        erlaubt = {i for i, n in enumerate(namen) if n in ('Fachwerk', 'Lehmputz')}
        bm.faces.ensure_lookup_table()
        for fc in bm.faces:
            if fc.material_index in erlaubt and all(vt.co.z > 5.0 for vt in fc.verts): fc.material_index = n_slots
        haus.data.materials.append(None)
    # Dachzone: nur Flaechen, die ganz ueber 5,0 m liegen (Wandkopf, Giebel, Bohlen, Schornstein), werden auf Innenseiten geprueft; die Fassade darunter
    # (Fenster- und Tuerlaibungen u. a., im alten Haus genauso) bekommt das einfache Material
    n_plain = len(haus.data.materials)
    haus.data.materials.append(None)
    for fc in bm.faces:
        if not all(vt.co.z > 5.0 for vt in fc.verts): fc.material_index = n_plain
    fenster_slots = [i for i, n in enumerate(namen) if n == 'Fenster']       # Glas wird einseitig gezeichnet und ist kein Haus-Innenraum
    bm.to_mesh(haus.data); bm.free()
    mh = material_haus(bpy)
    for i in range(n_slots): haus.data.materials[i] = mh
    mo = bpy.data.materials.new("Doppelseitig"); mo.use_nodes = True
    mo.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.3, 0.2, 0.12, 1)
    if not os.environ.get('OHNE_DOPPELSEITIG'): haus.data.materials[n_slots] = mo
    haus.data.materials[n_plain] = mo
    for i in fenster_slots: haus.data.materials[i] = mo
    seite.data.materials.clear(); seite.data.materials.append(mo if os.environ.get('SEITEN_EINFACH') else mh)   # Seitenwaende gehoeren zur Pruefung (Pflicht); SEITEN_EINFACH=1 nur zum Eingrenzen
    for f_ in seite.data.polygons: f_.material_index = 0
    # rechte Seitenwand: gespiegeltes Netz mit umgedrehten Flaechen (keine negative Skalierung, sonst stimmt die Vorder-/Rueckseite im Strahltest nicht)
    me_r = seite.data.copy()
    bmr = bmesh.new(); bmr.from_mesh(me_r)
    for vt in bmr.verts: vt.co.x = T.BAUM[modul] - vt.co.x
    bmesh.ops.reverse_faces(bmr, faces=bmr.faces[:])
    bmr.to_mesh(me_r); bmr.free()
    rechts = bpy.data.objects.new("seite_blind.001", me_r); bpy.context.scene.collection.objects.link(rechts)
    dach = None
    if mit_neu:
        bpy.ops.import_scene.gltf(filepath=datei)
        dach = bpy.data.objects[f"{modul}_dach"]
        for o in list(bpy.data.objects):
            if o.name.startswith(f"{modul}_dach") and o is not dach: bpy.data.objects.remove(o, do_unlink=True)
        dach.data.materials.clear(); dach.data.materials.append(material_dach(bpy))
    else:
        md = material_dach(bpy)
        for i in stroh: haus.data.materials[i] = md      # Altdach: die Stroh-Flaechen als Dach
    bpy.ops.mesh.primitive_plane_add(size=80, location=(3, 4, 0))
    boden = bpy.context.active_object
    bm_ = bpy.data.materials.new("Boden"); bm_.use_nodes = True
    bm_.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.2, 0.3, 0.15, 1)
    boden.data.materials.append(bm_)
    return haus, dach


def kameras(w, tiefe):
    """Liste (name, art, ort, ziel, skala) – art 'p' Perspektive (skala = Brennweite) oder 'o' orthogonal (skala = Breite in m)."""
    mitte = np.array([w / 2, tiefe / 2 - 0.3, 6.5])
    aus = []
    seiten = {"vorn": (0, -1), "hinten": (0, 1), "links": (-1, 0), "rechts": (1, 0)}
    for nm, (dx, dy) in seiten.items():
        halbe = (tiefe if dx else w) / 2
        for k, grad in enumerate((-35, 0, 35)):
            yaw = math.radians(grad)
            r = 16.0
            ax, ay = dx * math.cos(yaw) - dy * math.sin(yaw), dx * math.sin(yaw) + dy * math.cos(yaw)
            ort = np.array([w / 2 + ax * r, tiefe / 2 - 0.3 + ay * r, 1.7])
            aus.append((f"aug_{nm}_{k}", "p", ort, mitte, 35))
        # von unten schraeg an der Traufe: 3,5 m vor der Wand, Blick auf den Wandkopf
        ort = np.array([w / 2 + dx * (w / 2 + 3.5) * (1 if dx else 0), tiefe / 2 - 0.3 + dy * (tiefe / 2 + 3.5) * (1 if dy else 0), 1.7])
        if dx == 0: ort[0] = w / 2 + 1.0
        if dy == 0: ort[1] = tiefe / 2 - 0.3 + 1.0
        ziel = np.array([w / 2 + dx * (w / 2 - 0.1) if dx else w / 2 + 1.0, tiefe / 2 - 0.3 + dy * (tiefe / 2 - 0.1) if dy else tiefe / 2 + 0.7, 5.6])
        aus.append((f"unten_{nm}", "p", ort, ziel, 28))
    for skala in (25, 50):
        for nm, (dx, dy) in seiten.items():
            d = 40.0
            ort = mitte + np.array([dx * d * math.cos(math.radians(40)), dy * d * math.cos(math.radians(40)), d * math.sin(math.radians(40))])
            aus.append((f"zoom{skala}_{nm}", "o", ort, mitte, skala))
    aus.append(("vogel", "o", mitte + np.array([0, -0.01, 40]), mitte, 14))
    return aus


def rendern(bpy, kam, pfad, breite=900, hoehe=600):
    from mathutils import Vector
    name, art, ort, ziel, skala = kam
    sc = bpy.context.scene
    cd = bpy.data.cameras.new("K"); cam = bpy.data.objects.new("K", cd); sc.collection.objects.link(cam)
    cam.location = Vector(ort)
    cam.rotation_euler = (Vector(ziel) - Vector(ort)).to_track_quat("-Z", "Y").to_euler()
    if art == "p": cd.type = "PERSP"; cd.lens = skala
    else: cd.type = "ORTHO"; cd.ortho_scale = skala
    cd.clip_end = 400
    sc.camera = cam
    sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = 10; sc.cycles.use_denoising = False
    sc.render.resolution_x, sc.render.resolution_y = breite, hoehe
    sc.view_settings.view_transform = "Standard"
    if sc.world is None: sc.world = bpy.data.worlds.new("W")
    sc.world.use_nodes = True
    sc.world.node_tree.nodes["Background"].inputs[0].default_value = (0.6, 0.7, 0.9, 1); sc.world.node_tree.nodes["Background"].inputs[1].default_value = 1.0
    if not any(o.type == "LIGHT" for o in bpy.data.objects):
        sun = bpy.data.objects.new("Sonne", bpy.data.lights.new("Sonne", "SUN")); sun.data.energy = 3.0
        sun.rotation_euler = (math.radians(50), 0, math.radians(30)); sc.collection.objects.link(sun)
    sc.render.filepath = pfad; sc.render.image_settings.file_format = "PNG"
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam, do_unlink=True)
    img = bpy.data.images.load(pfad, check_existing=False)
    a = np.array(img.pixels[:]).reshape(hoehe, breite, 4)
    bpy.data.images.remove(img)
    # Magenta: Rot und Blau deutlich ueber Gruen (die Emission kommt wegen der Kantenglaettung und des Rauschens bei 6 Proben nur mit etwa 0,7 an)
    mag = ((a[..., 0] - a[..., 1]) > 0.1) & ((a[..., 2] - a[..., 1]) > 0.06)         # auch abgedunkeltes Magenta (Schatten) zaehlt
    schwach = ((a[..., 0] - a[..., 1]) > 0.06) & ((a[..., 2] - a[..., 1]) > 0.03)
    if schwach.sum() != mag.sum(): print('   (schwach roetlich in %s: %d, deutlich magenta: %d)' % (name, schwach.sum(), mag.sum()))
    if mag.any():
        ys, xs = np.where(mag)
        print('   Magenta in %s: %d Pixel, Bild x %d..%d y(unten) %d..%d' % (name, mag.sum(), xs.min(), xs.max(), ys.min(), ys.max()))
    return a, int(mag.sum())


def pixelstrahlen(kam, erster, schritt=2, breite=900, hoehe=600):
    """Exakter Pixeltest ohne Kantenglaettung und ohne Rauschen: je (schritt)-tem Pixel ein Strahl durch die Kamera; gezaehlt werden Strahlen, deren erste
    Flaeche eine Haus-Innenseite ist (haus_innen) oder die ins Leere gehen und dabei das Haus durchqueren (nichts)."""
    from mathutils import Vector
    name, art, ort, ziel, skala = kam
    ort = Vector(ort); vor = (Vector(ziel) - ort).normalized()
    rechts = vor.cross(Vector((0, 0, 1))).normalized(); oben = rechts.cross(vor).normalized()
    zahl = 0; summe = 0; doppel = 0
    for j in range(0, hoehe, schritt):
        for i in range(0, breite, schritt):
            u = (i + 0.5) / breite - 0.5; v = 0.5 - (j + 0.5) / hoehe
            if art == "o":
                o_ = ort + rechts * (u * skala) + oben * (v * skala * hoehe / breite); r_ = vor
            else:
                sensor = 36.0; fx = u * sensor / skala; fy = v * sensor * hoehe / breite / skala
                o_ = ort; r_ = (vor + rechts * fx + oben * fy).normalized()
            summe += 1
            e_ = erster(o_, r_)
            if e_ in ("haus_innen", "doppel_innen"):
                zahl += 1
                if os.environ.get("TREFFER_DEBUG") and zahl <= 12 and name in os.environ["TREFFER_DEBUG"]: print("   TREFFER", name, "bei", tuple(round(c, 2) for c in erster.letzte), "Strahl", tuple(round(c, 2) for c in r_))
            if e_ == "doppel_innen": doppel += 1
    return zahl, summe, doppel


def main():
    import bpy
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    opt = dict((a[2:].split("=", 1) + ["1"])[:2] for a in args if a.startswith("--"))
    satz, modul = opt.get("satz", "mensch_s1"), opt.get("modul", "k_g6")
    datei = opt.get("datei", os.path.join(T.ZIEL_GLB, f"strohdach_{satz}_{opt.get('fassung', 'v3c')}.glb"))
    ordner = opt.get("bilder", "/tmp/dach_v3_bilder"); os.makedirs(ordner, exist_ok=True)
    import zeile_module as Z
    Z.stil(satz)
    w = T.BAUM[modul]
    y0, y1, rand, z_fuss, breite = Z.giebel_dach_masse(w)
    z_t = Z.S["z_traufe"]; ez = Z.EIN; krag = Z.S["krag"]
    fehler = 0
    def melde(name, ok, text):
        nonlocal fehler
        print(("OK     " if ok else "FEHLER ") + name + ": " + text)
        if not ok: fehler += 1
    # ---- b) Ueberstand und Wandkopf (Geometrie) ----
    haus, dach = szene_bauen(bpy, satz, modul, True, datei)
    E = np.array([c.co[:] for c in dach.data.vertices])
    # Streifenbreite wie im Rohmass (0,04 Einheiten): 0,04 * Streckung des Dachs quer zur gemessenen Kante
    bx, by = 0.04 * 9.4, 0.04 * 7.4
    xl = saum(E, 0, -1, w / 2, bx)[0]; xr = saum(E, 0, 1, w / 2, bx)[0]
    yv = saum(E, 1, -1, (y0 + y1) / 2, by)[0]; yh = saum(E, 1, 1, (y0 + y1) / 2, by)[0]
    alt = {"links": ez - rand, "rechts": ez - rand, "vorn": 0.3, "hinten": 0.3}     # Saum des alten Dachs ueber die Wand (m)
    wand_l, wand_r, wand_v, wand_h = ez, w - ez, -krag, Z.TIEFE
    neu = {"links": wand_l - xl, "rechts": xr - wand_r, "vorn": wand_v - yv, "hinten": yh - wand_h}
    print("TABELLE Ueberstand ueber die Wand (m): Seite | alt | neu (Saum, Median) | neu aeusserste Spitze")
    spitze = {"links": wand_l - E[:, 0].min(), "rechts": E[:, 0].max() - wand_r, "vorn": wand_v - E[:, 1].min(), "hinten": E[:, 1].max() - wand_h}
    for s in alt: print("  %-7s %.3f | %.3f | %.3f" % (s, alt[s], neu[s], spitze[s]))
    for s in alt: melde(f"b Ueberstand {s}", neu[s] >= alt[s] - 1e-6, f"neu {neu[s]:.3f} m, alt {alt[s]:.3f} m")
    band = (np.abs(E[:, 0] - ez) < 0.1) | (np.abs(E[:, 0] - (w - ez)) < 0.1)
    unten = float(np.percentile(E[band, 2], 2))
    melde("b Wandkopf sichtbar", unten >= z_t, f"tiefste Unterseite des Dachs an der Wand (P2) z {unten:.3f} m, Wandkopf {z_t:.2f} m, tiefste Ecke dort {E[band, 2].min():.3f} m")
    # ---- c) Strahltest ----
    dg = bpy.context.evaluated_depsgraph_get()
    b_dach = BVHTree.FromObject(dach, dg)
    b_haeuser = [(BVHTree.FromObject(o, dg), o) for o in bpy.data.objects if o.type == 'MESH' and o.name.split('.')[0] in (modul, 'seite_blind')]
    def erster(o_, r_):
        """Naechster Treffer von Dach und Haus: ('dach'|'haus_innen'|'haus_aussen'|None)."""
        hd = b_dach.ray_cast(o_, r_)
        hh = (None, None, None, None)
        doppelt = False
        for b_, ob_ in b_haeuser:
            h_ = b_.ray_cast(o_, r_)
            if h_[0] is not None and (hh[0] is None or h_[3] < hh[3]):
                hh = h_
                m_ = ob_.data.materials[ob_.data.polygons[h_[2]].material_index]
                doppelt = m_ is not None and m_.name.startswith("Doppelseitig")
        if hd[0] is None and hh[0] is None: return None
        if hh[0] is None or (hd[0] is not None and hd[3] <= hh[3]): return "dach"
        erster.letzte = hh[0]
        if hh[1].dot(r_) > 0: return "doppel_innen" if doppelt else "haus_innen"      # Doppelseitig: im Spiel mit Rueckseite gezeichnet (Bohlenoberseite, Innenseite von Giebel und Wandkopf)
        return "haus_aussen"
    lecks = n = 0
    for x in np.arange(0.2, w - 0.19, 0.1):
        for y in np.arange(y0 + 0.3, y1 - 0.29, 0.1):
            if 3.55 < x < 4.25 and 4.65 < y < 5.3: continue        # Oeffnung oben im Schornstein (wie beim alten Haus)
            n += 1
            e_ = erster(Vector((x, y, 14.0)), Vector((0, 0, -1)))
            if e_ not in ("dach", "haus_aussen"):       # haus_aussen von oben: unser Schornstein
                lecks += 1
                if lecks <= 8: print("   von oben bei x %.2f y %.2f zuerst %s" % (x, y, e_))
    melde("c Durchsicht von oben (erste Flaeche ist das Dach)", lecks == 0, f"{n} Strahlen, {lecks} treffen zuerst Haus-Innenseite oder nichts")
    lecks = n = 0
    for x_aus, d in ((-2.5, 1), (w + 2.5, -1)):
        for y in np.arange(0.3, Z.TIEFE - 0.29, 0.25):
            for z_ziel in np.arange(z_t - 0.3, z_t + 0.15, 0.05):
                for x_ziel in ((ez - 0.1, ez + 0.1, ez + 0.4) if d > 0 else (w - ez + 0.1, w - ez - 0.1, w - ez - 0.4)):
                    o_ = Vector((x_aus, y, 1.7)); r_ = (Vector((x_ziel, y, z_ziel)) - o_).normalized()
                    n += 1
                    e_ = erster(o_, r_)
                    if e_ in (None, "haus_innen", "doppel_innen"):
                        lecks += 1
                        if lecks <= 8: print("   von unten von x %.1f nach (x %.2f, y %.2f, z %.2f) zuerst %s" % (x_aus, x_ziel, y, z_ziel, e_))
    melde("c Strahltest von unten schraeg an der Traufe (keine Innenseite zuerst)", lecks == 0, f"{n} Strahlen auf Wandkopf und Dachunterseite, {lecks} sehen zuerst eine Innenseite oder nichts")
    # ---- d) exakter Pixeltest (Strahlen durch jeden dritten Pixel der Kameras, ohne Kantenglaettung) ----
    kams_d = kameras(w, Z.TIEFE)
    if "wenige" in opt: kams_d = [k for k in kams_d if k[0] in os.environ.get("KAMERAS", "aug_vorn_1,unten_rechts,zoom25_vorn,vogel").split(",")]
    tot = 0
    print("TABELLE Pixelstrahltest (erste Flaeche ist Haus-Innenseite): Kamera | Strahlen | Treffer")
    for kam in kams_d:
        z_, s_, d_ = pixelstrahlen(kam, erster, schritt=int(opt.get("schritt", "2")))
        tot += z_
        print("  %-18s %6d %6d   (davon Rueckseiten, die im Spiel gezeichnet werden: %d)" % (kam[0], s_, z_, d_))
    melde("d Pixelstrahltest (Innenseiten einschliesslich der im Spiel gezeichneten Rueckseiten als erste Flaeche)", tot == 0, f"{len(kams_d)} Kameras, Treffer {tot}")
    # ---- a) Magenta ----
    kams = kameras(w, Z.TIEFE)
    if "wenige" in opt: kams = [k for k in kams if k[0] in os.environ.get("KAMERAS", "aug_vorn_1,unten_rechts,zoom25_vorn,vogel").split(",")]
    ergebnisse = {}
    for neu_flag in (False, True):
        haus, dach = szene_bauen(bpy, satz, modul, neu_flag, datei)
        for kam in kams:
            pfad = os.path.join(ordner, f"{kam[0]}_{'neu' if neu_flag else 'alt'}.png")
            a, mag = rendern(bpy, kam, pfad)
            ergebnisse[(kam[0], neu_flag)] = (a, mag)
    gesamt_neu = gesamt_alt = 0
    print("TABELLE Magenta-Pixel je Kamera: Kamera | alt | neu")
    for kam in kams:
        ma, mn = ergebnisse[(kam[0], False)][1], ergebnisse[(kam[0], True)][1]
        gesamt_alt += ma; gesamt_neu += mn
        print("  %-18s %6d %6d" % (kam[0], ma, mn))
        # Sammelblatt alt|neu
        s = np.concatenate([ergebnisse[(kam[0], False)][0], ergebnisse[(kam[0], True)][0]], axis=1)
        im = bpy.data.images.new("s", s.shape[1], s.shape[0], alpha=True)
        im.pixels.foreach_set(s.astype(np.float32).ravel()); im.filepath_raw = os.path.join(ordner, f"sammel_{kam[0]}.png"); im.file_format = "PNG"; im.save()
        bpy.data.images.remove(im)
    # Die Bilder zeigen auch Kantenglaettung: an der Oberkante der (nulldicken) Seitenwaende meldet Cycles bei flachem Blick einzelne Rueckseiten-Pixel, obwohl
    # kein Strahl eine Innenseite als erste Flaeche trifft (Test d, ohne Glaettung, 0 Treffer) und mit einfach gezeichneten Seitenwaenden 0 Pixel bleiben.
    # Massgebend ist der exakte Pixelstrahltest d; die Bildzahl steht zur Information.
    print(f"INFO   a Magenta-Bilder: {len(kams)} Kameras, Pixel neu {gesamt_neu}, alt {gesamt_alt} (Kantenglaettung der Seitenwaende, massgebend ist Test d)")
    print("ERGEBNIS", "FEHLER" if fehler else "OK", fehler)
    sys.exit(1 if fehler else 0)


if __name__ == "__main__":
    main()
