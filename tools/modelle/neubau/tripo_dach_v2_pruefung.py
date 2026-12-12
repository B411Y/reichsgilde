"""Pruefung des 1:1 aufgesetzten Tripo-Strohdachs (tripo_dach_v2.py): Strahltest, Inseln, kleine Kanten.

    blender -b --python tools/modelle/neubau/tripo_dach_v2_pruefung.py -- [--satz=mensch_s1] [--modul=k_g6]

  1  Dreieckszahl Ziel = Dach der Quelle (ohne Schornstein); Fernstufe etwa die Haelfte
  2  Durchsicht von oben: senkrechte Strahlen ueber die Dachflaeche (0,1-m-Raster) treffen alle das Dach
  3  Durchsicht seitlich: Strahlen entlang y (vom Giebel aus) und x (von der Traufe aus) treffen im Dachraum Haus oder Dach
  4  Inseln: Gruppen von Dreiecken, die weder untereinander noch an das Hauptstueck grenzen (Halme der Tripo-Datei zaehlen nicht, wenn
     sie ueberlappen; gemeldet werden Inseln unter 4 Dreiecken)
  5  Ecken unter 1 mm: verschiedene Ecken, die naeher als 1 mm beieinander liegen, und Dreiecke mit einer Kante unter 1 mm
Exitcode 1 bei Fehlern.
"""
import math
import os
import sys

import numpy as np

HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HIER)
import tripo_dach as T                                    # noqa: E402


def main():
    import bpy, bmesh
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    from mathutils.kdtree import KDTree
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    opt = dict((a[2:].split("=", 1) + ["1"])[:2] for a in args if a.startswith("--"))
    satz, modul = opt.get("satz", "mensch_s1"), opt.get("modul", "k_g6")
    import zeile_module as Z
    Z.stil(satz)
    w = T.BAUM[modul]
    y0, y1, rand, z_fuss, breite = Z.giebel_dach_masse(w)
    z_t = Z.S["z_traufe"]; tg = Z.S["tg"]
    zf = z_t + (w / 2 - Z.EIN) * tg + Z.S["dick"] / math.cos(math.radians(Z.S["neig_g"]))
    # Haus ohne Altdach aus der Zeilen-GLB (Module in Blender-Koordinaten)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=os.path.join(T.ZIEL_GLB, f"zeile_{satz}.glb"))
    haus = bpy.data.objects[modul]
    bm = bmesh.new(); bm.from_mesh(haus.data); bm.faces.ensure_lookup_table()
    stroh = [i for i, m in enumerate(haus.data.materials) if m and m.name.startswith("Stroh")]
    bmesh.ops.delete(bm, geom=[fc for fc in bm.faces if fc.material_index in stroh], context="FACES")
    bm.to_mesh(haus.data); bm.free()
    for o in list(bpy.data.objects):
        if o is not haus: bpy.data.objects.remove(o, do_unlink=True)
    bpy.ops.import_scene.gltf(filepath=os.path.join(T.ZIEL_GLB, f"strohdach_{satz}_v2.glb"))
    dach = bpy.data.objects[f"{modul}_dach"]; fern = bpy.data.objects[f"{modul}_dach_fern"]
    dg = bpy.context.evaluated_depsgraph_get()
    def bvh(o):
        return BVHTree.FromObject(o, dg)
    b_dach, b_haus = bvh(dach), bvh(haus)
    fehler = 0
    def melde(name, ok, text):
        nonlocal fehler
        print(("OK     " if ok else "FEHLER ") + name + ": " + text)
        if not ok: fehler += 1
    me = dach.data
    n_dach, n_fern = len(me.polygons), len(fern.data.polygons)
    melde("1 Dreieckszahl", n_dach > 0 and 0.45 < n_fern / n_dach < 0.55, f"Dach {n_dach}, Fern {n_fern} ({n_fern / n_dach:.0%})")
    # 2 von oben
    miss = []
    xs = np.arange(0.1, w - 0.09, 0.1); ys = np.arange(y0 + 0.05, y1 - 0.04, 0.1)
    for x in xs:
        for y in ys:
            hit = b_dach.ray_cast(Vector((x, y, zf + 3.0)), Vector((0, 0, -1)))
            if hit[0] is None: miss.append((x, y))
    innen = [m for m in miss if 0.45 < m[0] < w - 0.45 and y0 + 0.45 < m[1] < y1 - 0.45]
    melde("2 Durchsicht von oben (Flaeche, 0,45 m vom Rand weg)", not innen, f"{len(xs) * len(ys)} Strahlen, {len(innen)} ohne Treffer" + (f", erste {innen[:3]}" if innen else ""))
    print(f"INFO   2 Durchsicht am Rand (Strohspitzen der Tripo-Kante, Traufe und Ortgang): {len(miss) - len(innen)} von {len(miss)} Strahlen ohne Treffer, x {min(m[0] for m in miss):.2f}..{max(m[0] for m in miss):.2f}" if miss else "")
    # 3 seitlich: entlang y (von vorn und von hinten) durch den Dachraum zwischen Traufhoehe und Dachflaeche
    lecks = 0; n = 0
    for x in np.arange(0.4, w - 0.39, 0.2):
        z_dach = zf - abs(x - w / 2) * tg          # Hoehe der Dachflaeche an dieser Stelle
        for z in np.arange(z_t + 0.3, z_dach - 0.25, 0.2):
            for y_start, d in ((y0 - 3, 1), (y1 + 3, -1)):
                n += 1
                h1 = b_dach.ray_cast(Vector((x, y_start, z)), Vector((0, d, 0)))[0]
                h2 = b_haus.ray_cast(Vector((x, y_start, z)), Vector((0, d, 0)))[0]
                if h1 is None and h2 is None: lecks += 1
    melde("3 Durchsicht seitlich (entlang y)", lecks == 0, f"{n} Strahlen durch die Giebelseiten, {lecks} ohne Treffer")
    lecks = 0; n = 0
    for y in np.arange(y0 + 0.2, y1 - 0.19, 0.2):
        for z in np.arange(z_t + 0.5, zf - 0.6, 0.3):
            for x_start, d in ((-3, 1), (w + 3, -1)):
                n += 1
                h1 = b_dach.ray_cast(Vector((x_start, y, z)), Vector((d, 0, 0)))[0]
                h2 = b_haus.ray_cast(Vector((x_start, y, z)), Vector((d, 0, 0)))[0]
                if h1 is None and h2 is None: lecks += 1
    melde("3 Durchsicht seitlich (entlang x)", lecks == 0, f"{n} Strahlen durch die Traufseiten, {lecks} ohne Treffer")
    # 4 Inseln
    bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
    # Verbindung ueber Ecken gleicher Lage (UV-Nahtecken sind getrennt)
    kd = KDTree(len(bm.verts))
    for i, vt in enumerate(bm.verts): kd.insert(vt.co, i)
    kd.balance()
    elter = list(range(len(bm.verts)))
    def find(a):
        while elter[a] != a:
            elter[a] = elter[elter[a]]; a = elter[a]
        return a
    for i, vt in enumerate(bm.verts):
        for co, j, d in kd.find_range(vt.co, 0.001):
            if j != i: elter[find(i)] = find(j)
    for fc in bm.faces:
        a, b, c = [v.index for v in fc.verts][:3]
        elter[find(a)] = find(b); elter[find(b)] = find(c)
    from collections import Counter
    gr = Counter(find(fc.verts[0].index) for fc in bm.faces)
    kleine = [g for g, k in gr.items() if k < 4]
    melde("4 Inseln unter 4 Dreiecken", not kleine, f"{len(gr)} Gruppen (Halme der Tripo-Datei als eigene Schalen), davon {len(kleine)} unter 4 Dreiecken; groesste {max(gr.values())} Dreiecke")
    # 5 Ecken unter 1 mm
    nah = 0; gleich = 0
    for i, vt in enumerate(bm.verts):
        for co, j, d in kd.find_range(vt.co, 0.001):
            if j > i:
                if d < 1e-6: gleich += 1          # gleiche Lage: UV-/Normalen-Naht der GLB, kein Fehler
                else: nah += 1
    kurz = sum(1 for fc in bm.faces if any(e.calc_length() < 0.001 for e in fc.edges))
    melde("5 Ecken unter 1 mm", nah == 0 and kurz == 0, f"{nah} Eckenpaare mit Abstand 1 um bis 1 mm, {kurz} Dreiecke mit Kante unter 1 mm (dazu {gleich} Eckenpaare gleicher Lage = Nahtecken der GLB)")
    print("ERGEBNIS", "FEHLER" if fehler else "OK", fehler)
    sys.exit(1 if fehler else 0)


if __name__ == "__main__":
    main()
