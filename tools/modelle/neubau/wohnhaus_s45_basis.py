"""Gemeinsamer Unterbau fuer Wohnhaus Stufe 4 und 5 (alle Voelker): Optionen, Stoffe, Objekte, UV2 und Verdeckung, Export.


Die Bauskripte (wohnhaus_<volk>_s45.py) bauen ihre `Teil`-Listen und rufen `huelle_schreiben(...)`. Ziele (nie in das Repository, wenn nicht
angegeben): --ziel=<Ordner der GLB> (Standard: game/assets/modelle/gebaeude/neubau im Repo), --ao=<Ordner der AO-Atlanten> (Standard:
game/assets/texturen/neubau), --bilder=<Ordner>, --ohne-ao.
"""
import inspect
import os
import sys

sys.dont_write_bytecode = True

import bpy
from mathutils import Vector

HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HIER)
sys.path.insert(0, os.path.join(os.path.dirname(HIER), "raeume"))
import wohnhaus_mensch_s1_g1 as g1                                # noqa: E402  (stoff, uv2_und_ao, exportiere, kontrollbild)
import wohnhaus_mensch_s1 as s1                                   # noqa: E402  (Anker, versetze)
from trimsheet import BAENDER_AUSSEN as BA                          # noqa: E402


def optionen(argv=None):
    args = argv if argv is not None else (sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    opt = dict((a[2:].split("=", 1) + ["1"])[:2] for a in args if a.startswith("--"))
    if "ziel" in opt: g1.ZIEL_MODELL = opt["ziel"]
    return opt


def ao_ordner(opt):
    return opt.get("ao", g1.ZIEL_TEXTUR)


def aussen_stoffe(blatt):
    """Die Stoffe der Huelle (wie Stufe 3, keine neuen): Haustein, Fachwerk, Schiefer, Firstblech, Hausfarbe, Fenster, Bleinetz, Holz, Eisen."""
    st = g1.stoff
    return {
        "Schiefer": st("Schiefer", blatt), "Firstblech": st("Firstblech", blatt), "Fachwerk": st("Fachwerk", blatt), "Haustein": st("Haustein", blatt),
        "Fenster": st("Fenster", farbe=(0.09, 0.11, 0.14), rauheit=0.2), "Bleinetz": st("Bleinetz", farbe=(0.1, 0.1, 0.11), alpha=0.5),
        "Hausfarbe": st("Hausfarbe", farbe=(0.55, 0.12, 0.10)), "Holz": st("Holz", farbe=(0.30, 0.22, 0.15)), "Eisen": st("Eisen", farbe=(0.12, 0.12, 0.13), rauheit=0.5),
    }


def neue_szene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if bpy.context.scene.world is None: bpy.context.scene.world = bpy.data.worlds.new("Welt")


_SMART = "bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.003, area_weight=0.0, correct_aspect=True, scale_to_bounds=False)"
_PACK = "\n    bpy.ops.uv.pack_islands(udim_source='CLOSEST_UDIM', rotate=True, scale=True, merge_overlap=False, margin_method='FRACTION', margin=0.0022, shape_method='CONCAVE')"


def uv2_dicht_packen():
    """Liefert eine Fassung von g1.uv2_und_ao, die nach Smart UV Project die Inseln noch einmal formschluessig und rotiert packt und dabei auf die
    Zelle skaliert (Blender packt nach dem Smart-UV-Lauf nur mit dem Inselrand, die Zelle blieb zu rund 12 % belegt: UV2-Dichte der Huelle s4 139,
    s5 98 Bildpunkte je m2). Nur fuer die Huelle und die Stube von Stufe 4/5; Raeume behalten die alte UV2 (ihre AO-Zellen sind im Atlas gebacken)."""
    quelle = inspect.getsource(g1.uv2_und_ao)
    if _SMART not in quelle: raise SystemExit("g1.uv2_und_ao hat sich geaendert: Smart-UV-Aufruf nicht gefunden")
    ns = dict(g1.__dict__)
    exec(quelle.replace(_SMART, _SMART + _PACK), ns)
    return ns["uv2_und_ao"]


def ao_backen(gruppen, gruppe, modell, ordner, mit_ao=True):
    """uv2_und_ao (dicht gepackt) mit anderem Zielordner fuer den AO-Atlas (der Atlas wird dort gelesen und geschrieben)."""
    alt = g1.ZIEL_TEXTUR
    os.makedirs(ordner, exist_ok=True)
    g1.ZIEL_TEXTUR = ordner
    try:
        fn = uv2_dicht_packen()
        # die neue Fassung liest ZIEL_TEXTUR aus ihrem eigenen Namensraum (Kopie): dort setzen
        fn.__globals__["ZIEL_TEXTUR"] = ordner
        fn(gruppen, gruppe, modell, mit_ao=mit_ao)
    finally:
        g1.ZIEL_TEXTUR = alt


def zaehle(teile):
    return {t.name: t.dreiecke() for t in teile}


def huelle_schreiben(name, gruppe, huelle, scheiben, zusatz, fahne, anker, stoffe, opt, haupt_teile=None):
    """Baut die Objekte, backt UV2/AO (Gruppe `gruppe`, Platz `name` in ao_atlas.json), exportiert <name>.glb.
    huelle: [Haus, Dach]; zusatz: [Wappen, Leerstand, Geruest]; Rueckgabe: Dreiecke je Knoten."""
    z = {t.name: t.dreiecke() for t in huelle + [scheiben] + zusatz + [fahne]}
    print("DREIECKE Huelle:", z, "sichtbar", sum(z[k] for k in ("Haus", "Dach", "Scheiben")))
    o_huelle = [t.objekt(stoffe) for t in huelle]
    o_zusatz = [t.objekt(stoffe) for t in zusatz]
    o_scheiben = scheiben.objekt(stoffe, mit_farbe=False)
    o_fahne = fahne.objekt(stoffe, mit_farbe=False)
    for o in o_zusatz[1:]:
        o["zustand"] = True; o["sichtbar"] = False
    bpy.ops.mesh.primitive_plane_add(size=60, location=(0, 0, 0))
    boden = bpy.context.active_object; boden.name = "Kontrollboden"
    boden.data.materials.append(g1.stoff("Kontrollboden", farbe=(0.33, 0.3, 0.24)))
    mit_ao = "ohne-ao" not in opt
    ao_backen([(o_huelle, [boden]), (o_zusatz, o_huelle + [boden])], gruppe, name, ao_ordner(opt), mit_ao=mit_ao)
    ob = [a.objekt() for a in anker]
    g1.exportiere(o_huelle + [o_scheiben] + o_zusatz + [o_fahne] + ob, os.path.join(g1.ZIEL_MODELL, f"{name}.glb"))
    return z


def xyz_umriss(teile):
    xs = [p.x for t in teile for f in t.flaechen for p in f[0]]
    ys = [p.y for t in teile for f in t.flaechen for p in f[0]]
    zs = [p.z for t in teile for f in t.flaechen for p in f[0]]
    return (min(xs), max(xs), min(ys), max(ys), max(zs))
