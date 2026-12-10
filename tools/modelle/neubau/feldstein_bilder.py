"""Vergleichsbilder Feldsteinsockel: altes flaches Sockelband, neue Feldsteine und (falls vorhanden) das Tripo-Fuellhaus nebeneinander.

    blender -b --python tools/modelle/neubau/feldstein_bilder.py -- --bilder=<ordner> [--satz=mensch_s1] [--tripo=<glb>] [--ohne-alt] [--hell=1.6]

Baut das Modul k_g6 zweimal (Schalter zeile_module.FELDSTEIN aus/an), rendert Augenhoehe an der Hausecke, Zoom 25 und 50 und gibt die
Dreiecke des Sockels je 8-m-Seite aus (Unterschied der Dreieckszahlen der beiden k_g6, geteilt durch die Seitenlaenge).
"""
import math
import os
import sys

import bpy
from mathutils import Vector

HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HIER)
import zeile_module as Z                 # noqa: E402
import zeile_bilder as ZB                # noqa: E402
import wohnhaus_mensch_s1_g1 as g1       # noqa: E402


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    opt = dict((a[2:].split("=", 1) + ["1"])[:2] for a in args if a.startswith("--"))
    satz = opt.get("satz", "mensch_s1")
    ordner = opt["bilder"]; os.makedirs(ordner, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if bpy.context.scene.world is None: bpy.context.scene.world = bpy.data.worlds.new("Welt")
    Z.stil(satz)
    stoffe = Z.stoffe_anlegen(Z.S["blatt"])
    ZB.akzent_zeigen(stoffe["Fachwerk"])
    hell = float(opt.get("hell", "1.0"))
    if hell != 1.0:   # Vorschau des hellen Steins (Nutzer 08.12.2026): Bruchstein-Albedo mit Warmton multiplizieren; im Spiel kommt der Stein aus der Ebene (trimsheet_ebenen.py)
        st = stoffe["Bruchstein"]; kn = st.node_tree.nodes
        trim = kn.get("Trim"); bsdf = next(k for k in kn if k.type == "BSDF_PRINCIPLED")
        mix = kn.new("ShaderNodeMix"); mix.data_type = "RGBA"; mix.blend_type = "MULTIPLY"; mix.inputs["Factor"].default_value = 1.0
        mix.inputs[7].default_value = (hell * 1.0, hell * 0.95, hell * 0.86, 1.0)
        st.node_tree.links.new(trim.outputs["Color"], mix.inputs[6]); st.node_tree.links.new(mix.outputs[2], bsdf.inputs["Base Color"])
    modul = opt.get("modul", "k_g6")
    dre = {}
    obj = {}
    for name, an in (("alt", False), ("neu", True)):
        Z.FELDSTEIN = an
        Z.stil(satz)
        t, _ = Z.BAUER[modul](modul)
        dre[name] = t.dreiecke()
        o = t.objekt(stoffe); o.name = f"{modul}_{name}"
        g1.verschmelzen(o)        # wie im Bau: gleiche Ecken zusammen, damit die glatten Steine weich schattiert sind
        obj[name] = o
    seiten = 2 * Z.BREITE[modul] / 8.0 if modul.startswith("k_g") else 1
    print("DREIECKE", dre, "Sockel je 8 m (grob, Vorder- und Rueckwand)", (dre["neu"] - dre["alt"]) / seiten)
    abstand = Z.BREITE[modul] + 3.0
    obj["alt"].location = (0, 0, 0)
    obj["neu"].location = (abstand, 0, 0)
    objekte = [obj["alt"], obj["neu"]]
    tripo = opt.get("tripo")
    if tripo and os.path.exists(tripo):
        vor = set(bpy.data.objects)
        bpy.ops.import_scene.gltf(filepath=tripo)
        neue = [o for o in bpy.data.objects if o not in vor and o.type == "MESH"]
        ecken = [o.matrix_world @ Vector(c) for o in neue for c in o.bound_box]
        mn = Vector((min(c.x for c in ecken), min(c.y for c in ecken), min(c.z for c in ecken)))
        mx = Vector((max(c.x for c in ecken), max(c.y for c in ecken), max(c.z for c in ecken)))
        print("TRIPO Masse", tuple(round(v, 2) for v in (mx - mn)))
        wurzel = [o for o in bpy.data.objects if o not in vor and o.parent is None]
        # auf 6 m Breite (kleinere Seite im Grundriss als Giebelbreite), Fuss auf z = 0, vor der Gasse bei y = 0
        breit = min(mx.x - mn.x, mx.y - mn.y)
        k = 6.0 / breit
        for o in wurzel:
            o.scale = (o.scale.x * k, o.scale.y * k, o.scale.z * k)
        bpy.context.view_layer.update()
        ecken = [o.matrix_world @ Vector(c) for o in neue for c in o.bound_box]
        mn = Vector((min(c.x for c in ecken), min(c.y for c in ecken), min(c.z for c in ecken)))
        for o in wurzel:
            o.location = o.location + Vector((2 * abstand - 2.0 - mn.x, -mn.y, -mn.z))
        objekte += neue
    bpy.ops.mesh.primitive_plane_add(size=200, location=(0, 0, 0))
    boden = bpy.context.active_object; boden.data.materials.append(g1.stoff("Kontrollboden", farbe=(0.36, 0.33, 0.27)))
    b = Z.BREITE[modul]
    # Augenhoehe an der Hausecke (vorn links des neuen Moduls), Zoom 25 und 50 auf alle drei
    ec = Vector((abstand, 0, 0))
    ZB.rendern(os.path.join(ordner, "ecke_neu_auge.png"), (ec.x - 1.0, ec.y - 2.6, 1.6), (ec.x + 2.5, ec.y, 0.3), 24)
    ec0 = Vector((0, 0, 0))
    if "ohne-alt" not in opt: ZB.rendern(os.path.join(ordner, "ecke_alt_auge.png"), (ec0.x - 1.0, ec0.y - 2.6, 1.6), (ec0.x + 2.5, ec0.y, 0.3), 24)
    mitte = Vector((abstand + (b / 2 if not tripo else b / 2 + abstand / 2 - 0), 0, 1.0))
    ziel = Vector((abstand + 1.5, 2.0, 1.5))
    for name, d in (("zoom25", 25.0), ("zoom50", 50.0)):
        auge = ziel + Vector((0.25, -0.75, 0.45)).normalized() * d
        ZB.rendern(os.path.join(ordner, f"vergleich_{name}.png"), auge, ziel, 28)
    # Sockelnah (Zoom 6) alt / neu
    for name, x in ((("neu", abstand),) if "ohne-alt" in opt else (("alt", 0), ("neu", abstand))):
        ZB.rendern(os.path.join(ordner, f"sockel_nah_{name}.png"), (x + b / 2 - 1.5, -4.0, 1.2), (x + b / 2, 0, 0.3), 30)


if __name__ == "__main__":
    main()
