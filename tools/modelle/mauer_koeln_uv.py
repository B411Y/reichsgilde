"""Koelner Mauerbaukasten auf das Trim-Sheet der Mauer (Paket P3a): Form unveraendert, nur Stoff, UV und gebackene Verdeckung.

Wird von koeln_stadtbauten.py (bau_mauer) aufgerufen, nach dem Bau und vor dem Export:

    einkleiden(objekte)            Steinflaechen (Tuff, Trachyt, Basalt und die Steine der allgemeinen Teile) bekommen den Stoff
                                   „Mauerstein“ mit UV1 auf die Baender von mauer_koeln_trim.py, alle Teile ein UV2 (ein Atlas)
    ao_backen(objekte)             Verdeckung auf UV2 backen (Cycles, CPU, Kontaktschatten bis 1,5 m, Boden als Verdecker)
                                   -> game/assets/texturen/mauer/mauer_koeln_ao_atlas.png

Die Form bleibt: Hohe Flaechen werden nur in Streifen der Bandhoehe geteilt (die Teilung liegt in der Flaeche, keine Ecke wandert),
weil jedes Band nur seine Hoehe deckt. Jede Flaeche des Baukastens ist eine eigene Insel (keine geteilten Ecken), darum entstehen
durch die Schnitte keine offenen Kanten. Die Steinlagen laufen in Weltkoordinaten (UV.y aus der Hoehe z), UV.x laeuft ohne Sprung
um Tuerme und Ecken herum (Flaechen, die sich eine senkrechte Kante teilen, setzen UV.x fort).

Was nicht Stein ist, bleibt wie es war (Schiefer, Schieferkante, Firstblech, Eisen, Gold, Glas): eigener Stoff, UV „Art“ wie bisher
(bausteine.arten_setzen). Die Farbfelder (Loch, Stadtrot, Stadtweiss) liegen im Band „felder“.
"""
import math
import os

import bpy
import bmesh
from mathutils import Vector

import bausteine as bs
from mauer_koeln_trim import FELDER, MAUER_BAENDER, ZIEL

STOFF = "Mauerstein"                   # Name des Stoffs im Modell; das Spiel tauscht ihn gegen building_trim (Stadtansicht.Mauer.cs)
AO_DATEI = "mauer_koeln_ao_atlas.png"
AO_KANTE = 2048
AO_REICHWEITE = 1.5
UV2_RAND = 0.002
BLATT_M = 8.0                          # Meter je UV.x 0..1
TEXEL = 1.0 / 2048.0

# Stoff des Bauskripts -> Band des Trim-Sheets
BAND_VON = {
    "Tuff": "tuff", "Haustein": "tuff",
    "Trachyt": "trachyt", "Sandstein": "trachyt",
    "Basalt": "basalt", "Bruchstein dunkel": "basalt",
    "Holz alt": "holz",
    "Loch": "loch", "Stadtrot": "stadtrot", "Stadtweiss": "stadtweiss",
}
OBEN = 0.7                             # |Normale.z| darueber: liegende Flaeche


def _hoehe(band):
    v0, v1, meter = MAUER_BAENDER[band]
    return (v1 - v0) * meter


def _art(f, band):
    """Wie die Flaeche aufs Blatt kommt: (Band, Achse des Schnitts, Schrittweite) bzw. ("feld", None, 0)."""
    if band in FELDER:
        return ("feld", None, 0.0)
    if f.normal.z > OBEN and band != "holz":
        return ("platten", "y", _hoehe("platten"))
    if f.normal.z < -OBEN:
        return (band, "y", _hoehe(band))
    return (band, "z", _hoehe(band))


def _schneiden(bm, auswahl, achse, schritt):
    """Teilt alle Flaechen in `auswahl` (Funktion Flaeche -> bool) an den Ebenen achse = k * schritt."""
    i = "xyz".index(achse)
    no = Vector((0, 0, 0)); no[i] = 1.0
    flaechen = [f for f in bm.faces if auswahl(f)]
    if not flaechen:
        return
    werte = [v.co[i] for f in flaechen for v in f.verts]
    k0, k1 = math.floor(min(werte) / schritt) + 1, math.ceil(max(werte) / schritt) - 1
    for k in range(k0, k1 + 1):
        ebene = k * schritt
        flaechen = [f for f in bm.faces if auswahl(f) and min(v.co[i] for v in f.verts) < ebene - 1e-4 < ebene + 1e-4 < max(v.co[i] for v in f.verts)]
        if not flaechen:
            continue
        kanten = {e for f in flaechen for e in f.edges}
        ecken = {v for f in flaechen for v in f.verts}
        co = Vector((0, 0, 0)); co[i] = ebene
        bmesh.ops.bisect_plane(bm, geom=list(ecken) + list(kanten) + flaechen, plane_co=co, plane_no=no, dist=1e-5)


def _v_im_band(band, t):
    """t = 0 unten (bzw. Anfang der Achse) bis 1 oben im Streifen -> Blender-v (1 - Godot-UV.y), einen Texel vom Bandrand entfernt."""
    v0, v1, _ = MAUER_BAENDER[band]
    a, e = v0 + TEXEL, v1 - TEXEL
    y = e - min(max(t, 0.0), 1.0) * (e - a)
    return 1.0 - y


def _feld_uv(name):
    v0, v1, _ = MAUER_BAENDER["felder"]
    i = FELDER.index(name)
    return ((i + 0.5) / len(FELDER), 1.0 - (v0 + v1) / 2)


def _stoff_im_modell():
    m = bpy.data.materials.get(STOFF)
    if m is None:
        m = bpy.data.materials.new(STOFF)
        try:
            m.use_nodes = True
        except AttributeError:
            pass
        p = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        p.inputs["Base Color"].default_value = (0.36, 0.32, 0.25, 1.0)   # Mittel des Tuffbands (linear), falls ohne Blatt gezeigt
        p.inputs["Roughness"].default_value = 0.9
    return m


def einkleiden(objekte):
    """Stoff, Schnitte, UV1 und UV2 fuer alle Netze des Baukastens. Gibt die Zahl der Dreiecke vorher und nachher zurueck."""
    netze = [o for o in objekte if o.type == "MESH"]
    stoff = _stoff_im_modell()
    vorher = nachher = 0
    for o in netze:
        me = o.data
        namen = [m.name.split(".")[0] if m else "" for m in me.materials]
        if not any(n in BAND_VON for n in namen):
            continue
        me.calc_loop_triangles(); vorher += len(me.loop_triangles)
        bs.arten_setzen(me, namen)                       # UV „Art“ fuer die uebrigen Stoffe wie bisher (Schiefer: Dachreihen)
        if STOFF not in [m.name for m in me.materials if m]:
            me.materials.append(stoff)
        si = [m.name for m in me.materials if m is not None].index(STOFF)
        bm = bmesh.new(); bm.from_mesh(me)
        band_der = lambda f: BAND_VON.get(namen[f.material_index]) if f.material_index < len(namen) else None
        gruppen = {}
        for f in bm.faces:
            b = band_der(f)
            if b is not None:
                art = _art(f, b)
                if art[1]:
                    gruppen[art] = True
        for art in sorted(gruppen):
            _schneiden(bm, lambda f, art=art: band_der(f) is not None and _art(f, band_der(f)) == art, art[1], art[2])
        uv = bm.loops.layers.uv.get("Art")
        # UV.x ohne Sprung: senkrechte Flaechen ueber gemeinsame senkrechte Kanten (Punkte im Grundriss) verketten
        def schluessel(co):
            return (round(co.x, 3), round(co.y, 3))
        stehend = []
        for f in bm.faces:
            b = band_der(f)
            if b is None:
                continue
            art = _art(f, b)
            if art[1] == "z":
                t = Vector((-f.normal.y, f.normal.x, 0.0))
                if t.length < 1e-6:
                    t = Vector((1, 0, 0))
                t.normalize()
                s = [v.co.dot(t) for v in f.verts]
                links = f.verts[s.index(min(s))].co
                rechts = f.verts[s.index(max(s))].co
                stehend.append((f, t, min(s), schluessel(links), schluessel(rechts), max(s) - min(s)))
        nachbarn = {}
        for _, _, _, p, q, w in stehend:
            nachbarn.setdefault(p, []).append((q, w))
            nachbarn.setdefault(q, []).append((p, -w))
        U = {}
        for start in sorted(nachbarn):
            if start in U:
                continue
            U[start] = (start[0] * 0.37 + start[1] * 0.61) % BLATT_M      # fester Versatz je Kette (aus dem Ort, kein Zufall)
            stapel = [start]
            while stapel:
                p = stapel.pop()
                for q, w in nachbarn[p]:
                    if q not in U:
                        U[q] = U[p] + w
                        stapel.append(q)
        for f, t, s0, p, _, _ in stehend:
            b = band_der(f)
            h = _hoehe(b)
            k = math.floor(f.calc_center_median().z / h)
            for l in f.loops:
                u = (U[p] + l.vert.co.dot(t) - s0) / BLATT_M
                l[uv].uv = (u, _v_im_band(b, (l.vert.co.z - k * h) / h))
            f.material_index = si
        for f in bm.faces:
            b = band_der(f)
            if b is None or f.material_index == si:
                continue
            art = _art(f, b)
            if art[0] == "feld":
                for l in f.loops:
                    l[uv].uv = _feld_uv(b)
            else:
                band, _, h = art
                k = math.floor(f.calc_center_median().y / h)
                for l in f.loops:
                    l[uv].uv = (l.vert.co.x / BLATT_M, _v_im_band(band, (l.vert.co.y - k * h) / h))
            f.material_index = si
        bm.to_mesh(me); bm.free()
        # Eckenfarbe weiss wie bei farben_zusammenlegen fuer Stoffe ausser „Farben“ (der Trim-Shader liest COLOR.r als Akzentmaske)
        attr = me.color_attributes.get("Farbe") or me.color_attributes.new("Farbe", "BYTE_COLOR", "CORNER")
        attr.data.foreach_set("color", [1.0] * (len(me.loops) * 4))
        me.color_attributes.active_color = attr
        me.color_attributes.render_color_index = me.color_attributes.find("Farbe")
        # nicht mehr benutzte Steinstoffe aus den Plaetzen nehmen (sonst blieben leere Plaetze im Export)
        benutzt = {p.material_index for p in me.polygons}
        for i in reversed(range(len(me.materials))):
            if i not in benutzt and me.materials[i] is not None and me.materials[i].name.split(".")[0] in BAND_VON:
                me.materials.pop(index=i)
        me.calc_loop_triangles(); nachher += len(me.loop_triangles)
    uv2_anlegen(netze)
    return vorher, nachher


def uv2_anlegen(netze):
    """UV2 aller Teile in einem Atlas (Smart UV Project wie bei der Klappbruecke, schmaler Inselrand)."""
    bpy.ops.object.select_all(action="DESELECT")
    for o in netze:
        uv2 = o.data.uv_layers.get("UV2") or o.data.uv_layers.new(name="UV2")
        o.data.uv_layers.active = uv2
        o.select_set(True)
    bpy.context.view_layer.objects.active = netze[0]
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=UV2_RAND, area_weight=0.0, correct_aspect=True, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    for o in netze:
        o.data.uv_layers.active_index = 0


def ao_backen(objekte, ziel=None):
    """Verdeckung auf UV2 backen (Cycles, CPU) und als Atlas schreiben; gibt den Pfad zurueck."""
    import numpy as np
    netze = [o for o in objekte if o.type == "MESH"]
    pfad = os.path.join(ziel or ZIEL, AO_DATEI)
    bild = bpy.data.images.new("AO", AO_KANTE, AO_KANTE, alpha=False)
    bild.colorspace_settings.name = "Non-Color"; bild.generated_color = (1, 1, 1, 1)
    szene = bpy.context.scene
    szene.render.engine = "CYCLES"; szene.cycles.device = "CPU"; szene.cycles.samples = 64
    szene.render.bake.margin = 2; szene.render.bake.use_clear = False
    if szene.world is None:
        szene.world = bpy.data.worlds.new("Welt")
    szene.world.light_settings.distance = AO_REICHWEITE
    bpy.ops.mesh.primitive_plane_add(size=80, location=(0, 0, 0))           # Boden (Verdecker, nicht im Export)
    boden = bpy.context.active_object; boden.name = "_BackBoden"
    for o in netze:
        for m in o.data.materials:
            if m is None:
                continue
            kn = m.node_tree.nodes
            z = kn.get("AO-Ziel") or kn.new("ShaderNodeTexImage"); z.name = "AO-Ziel"; z.image = bild; kn.active = z
    for o in netze:
        # alle Teile stehen im Ursprung uebereinander: beim Backen nur dieses Teil und den Boden zeigen (sonst Verdeckung durch die anderen)
        for a in netze:
            a.hide_render = a is not o
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True); bpy.context.view_layer.objects.active = o
        o.data.uv_layers.active_index = 1
        bpy.ops.object.bake(type="AO", uv_layer="UV2")
        o.data.uv_layers.active_index = 0
    for a in netze:
        a.hide_render = False
    for o in netze:                                                          # Backknoten wieder weg (nicht in den Export)
        for m in o.data.materials:
            if m is not None and m.node_tree.nodes.get("AO-Ziel"):
                m.node_tree.nodes.remove(m.node_tree.nodes["AO-Ziel"])
    feld = np.empty(AO_KANTE * AO_KANTE * 4, dtype=np.float32); bild.pixels.foreach_get(feld)
    grau = feld.reshape(AO_KANTE, AO_KANTE, 4)[..., 0]
    grau = np.clip((grau + np.roll(grau, 1, 0) + np.roll(grau, -1, 0) + np.roll(grau, 1, 1) + np.roll(grau, -1, 1)) / 5, 0, 1)
    ganz = np.ones((AO_KANTE, AO_KANTE, 4), dtype=np.float32)
    ganz[..., :3] = grau[..., None]
    atlas = bpy.data.images.new("AO-Atlas", AO_KANTE, AO_KANTE, alpha=False)
    atlas.colorspace_settings.name = "Non-Color"; atlas.pixels.foreach_set(ganz.ravel())
    os.makedirs(os.path.dirname(pfad), exist_ok=True)
    szene.render.image_settings.color_depth = "8"
    atlas.filepath_raw = pfad; atlas.file_format = "PNG"; atlas.save()
    bpy.data.images.remove(atlas); bpy.data.images.remove(bild)
    bpy.data.objects.remove(boden, do_unlink=True)
    print("geschrieben", pfad)
    return pfad


def vorschau_stoff(ordner=None, ao_pfad=None):
    """Knoten des Stoffs „Mauerstein“ fuer Blender-Bilder: Blatt (Albedo, Normale, ORM) auf UV „Art“, Verdeckung auf UV2.
    Nur fuers Bild; das Spiel setzt die Bilder selbst."""
    ordner = ordner or ZIEL
    m = _stoff_im_modell()
    bn, lk = m.node_tree.nodes, m.node_tree.links
    bsdf = next(n for n in bn if n.type == "BSDF_PRINCIPLED")

    def bild(art):
        b = bpy.data.images.load(os.path.join(ordner, f"mauer_koeln_ebenen_{art}.png"), check_existing=True)
        b.colorspace_settings.name = "sRGB" if art == "albedo" else "Non-Color"
        k = bn.new("ShaderNodeTexImage"); k.image = b; k.interpolation = "Linear"
        u = bn.new("ShaderNodeUVMap"); u.uv_map = "Art"
        lk.new(u.outputs["UV"], k.inputs["Vector"])
        return k
    alb, nor, orm = bild("albedo"), bild("normal"), bild("orm")
    nm = bn.new("ShaderNodeNormalMap"); nm.uv_map = "Art"
    lk.new(nor.outputs["Color"], nm.inputs["Color"]); lk.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    sep = bn.new("ShaderNodeSeparateColor"); lk.new(orm.outputs["Color"], sep.inputs["Color"])
    lk.new(sep.outputs["Green"], bsdf.inputs["Roughness"])
    ao = bn.new("ShaderNodeMath"); ao.operation = "MULTIPLY"
    lk.new(sep.outputs["Red"], ao.inputs[0])
    if ao_pfad and os.path.exists(ao_pfad):
        ab = bpy.data.images.load(ao_pfad, check_existing=True); ab.colorspace_settings.name = "Non-Color"
        ak = bn.new("ShaderNodeTexImage"); ak.image = ab
        u2 = bn.new("ShaderNodeUVMap"); u2.uv_map = "UV2"
        lk.new(u2.outputs["UV"], ak.inputs["Vector"])
        sa = bn.new("ShaderNodeSeparateColor"); lk.new(ak.outputs["Color"], sa.inputs["Color"])
        lk.new(sa.outputs["Red"], ao.inputs[1])
    else:
        ao.inputs[1].default_value = 1.0
    grau = bn.new("ShaderNodeCombineColor")
    for i in range(3):
        lk.new(ao.outputs["Value"], grau.inputs[i])
    mul = bn.new("ShaderNodeMix"); mul.data_type = "RGBA"; mul.blend_type = "MULTIPLY"; mul.inputs[0].default_value = 1.0
    lk.new(alb.outputs["Color"], mul.inputs[6]); lk.new(grau.outputs["Color"], mul.inputs[7])
    lk.new(mul.outputs[2], bsdf.inputs["Base Color"])
    return m
