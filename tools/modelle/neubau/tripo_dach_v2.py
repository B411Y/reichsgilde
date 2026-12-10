"""Tripo-Strohdach 1:1 auf unser Zeilenhaus, Weg v2 (Nutzer 06.12.2026: „die Polygone einfach abschneiden und 1:1 auf unsere Haeuser setzen“).

    blender -b --python tools/modelle/neubau/tripo_dach_v2.py -- [--satz=mensch_s1] [--modul=k_g6] [--quelle=<glb>] [--ohne-export]

Das Dach der Rohdatei `f_g6_stroh_A_roh.glb` (Task 01a245a7-920b-7860-a0be-0e858b9ad244, nur gelesen) wird als EIN Stueck ausgeschnitten: alle
Dreiecke oberhalb der beiden Dachebenen (Stroh beider Seiten, Firstbalken, Windbretter des Ortgangs, Unterseite); auch der Schornstein des Tripo-Hauses
bleibt (er schliesst das Loch im Stroh; der Schornstein unseres Moduls faellt dafuer im Spiel weg, Stadtansicht.Zeilen.cs). Keine Aufteilung je Seite, kein Ebenenfit der Ecken, kein Klemmen, keine eigene Kappe. Dann wird das Stueck als Ganzes
verschoben und achsweise gestreckt (Breite, Laenge, Hoehe), so dass Traufe, Ortgang und First auf das Modul passen; Ecken, Dreiecke, UV, Normalen
bleiben die der Rohdatei (Objekt-Transformation, dann angewendet). Schreibt `strohdach_<satz>_v2.glb` mit Knoten `<modul>_dach` und
`<modul>_dach_fern` (Fernstufe: Decimate 0,5); die Textur ist `strohdach_tripo_albedo.jpg`.
"""
import math
import os
import sys

import numpy as np

HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HIER)
import tripo_dach as T                                    # noqa: E402

UNTEN = -0.075          # Ecken tiefer als das Fell der Ebene gehoeren zu Wand und Boden des Tripo-Hauses
SCHORNSTEIN = ((0.03, 0.14), (0.10, 0.21))   # x- und y-Bereich des Schornsteins im Rohmass (Mittelpunkt der Dreiecke)
SCHORNSTEIN_H = 0.03   # nur was ueber dem Fell steht; der Fuss im Stroh bleibt (sonst klafft dort ein Loch im Dach)
RAND_X = 0.05           # Abstand der Dachkante zur Parzellengrenze (m) auf beiden Seiten


def auswaehlen(v, f, uv, px):
    p, c, n, a = T.dreiecksdaten(v, f)
    sel = np.zeros(len(f), bool)
    rahmen = {}
    for sg in (1, -1):
        k = T.ebene_fitten(c, n, sg)
        nn, e, u, o = T.rahmen(k, sg)
        rahmen[sg] = (k, nn, e, u, o)
        hv = (p - o) @ nn
        sel |= (sg * c[:, 0] >= 0) & (hv.min(1) > UNTEN)
    # Schornstein des Tripo-Hauses: graue Dreiecke im Kasten ueber der Deckung
    k, nn, e, u, o = rahmen[1]
    h_, w_ = px.shape[:2]
    uc = uv.mean(1)
    col = px[np.clip((uc[:, 1] * h_).astype(int), 0, h_ - 1), np.clip((uc[:, 0] * w_).astype(int), 0, w_ - 1)]
    sat = (col.max(1) - col.min(1)) / np.maximum(col.max(1), 1e-3)
    (x0, x1), (y0, y1) = SCHORNSTEIN
    kamin = (c[:, 0] > x0) & (c[:, 0] < x1) & (c[:, 1] > y0) & (c[:, 1] < y1) & ((c - o) @ nn > SCHORNSTEIN_H) & (sat < 0.3)
    if os.environ.get("TRIPO_OHNE_SCHORNSTEIN"): return sel & ~kamin, rahmen, kamin & sel
    return sel, rahmen, np.zeros(len(f), bool)


def main():
    import bpy, bmesh
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    opt = dict((a[2:].split("=", 1) + ["1"])[:2] for a in args if a.startswith("--"))
    satz, modul = opt.get("satz", "mensch_s1"), opt.get("modul", "k_g6")
    quelle = opt.get("quelle", T.QUELLE)
    v, f, uv, bild = T.lade_roh(quelle)             # nur zum Auswaehlen
    px = T.bild_farben(bild)
    sel, rahmen, kamin = auswaehlen(v, f, uv, px)
    print("DREIECKE Quelle gesamt", len(f), "Dach", int(sel.sum()), "Schornstein entfernt", int(kamin.sum()))
    # Objekt noch einmal laden und die Nicht-Dach-Dreiecke loeschen (Reihenfolge der Dreiecke = Reihenfolge der Polygone)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=quelle)
    o = [x for x in bpy.data.objects if x.type == "MESH"][0]
    me = o.data
    assert len(me.polygons) == len(f)
    bm = bmesh.new(); bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    loeschen = [bm.faces[i] for i in range(len(f)) if not sel[i]]
    bmesh.ops.delete(bm, geom=loeschen, context="FACES")
    lose = [vt for vt in bm.verts if not vt.link_faces]
    bmesh.ops.delete(bm, geom=lose, context="VERTS")
    # lose Inseln unter 4 Dreiecken (Reste der Tripo-Datei, die an nichts haengen) weg
    from mathutils.kdtree import KDTree
    bm.verts.ensure_lookup_table(); bm.faces.ensure_lookup_table()
    kd = KDTree(len(bm.verts))
    for i, vt in enumerate(bm.verts): kd.insert(vt.co, i)
    kd.balance()
    elter = list(range(len(bm.verts)))
    def find(a):
        while elter[a] != a:
            elter[a] = elter[elter[a]]; a = elter[a]
        return a
    for i, vt in enumerate(bm.verts):
        for co, j, d in kd.find_range(vt.co, 0.0001):
            elter[find(i)] = find(j)
    for fc in bm.faces:
        a_, b_, c_ = [vt.index for vt in fc.verts][:3]
        elter[find(a_)] = find(b_); elter[find(b_)] = find(c_)
    from collections import Counter
    gr = Counter(find(fc.verts[0].index) for fc in bm.faces)
    inseln = [fc for fc in bm.faces if gr[find(fc.verts[0].index)] < 4]
    print("INSELN entfernt", len(inseln), "Dreiecke")
    bmesh.ops.delete(bm, geom=inseln, context="FACES")
    bmesh.ops.delete(bm, geom=[vt for vt in bm.verts if not vt.link_faces], context="VERTS")
    bm.to_mesh(me); bm.free()
    me.update()
    ecken = np.array([c.co[:] for c in me.vertices])
    # Zielrahmen aus dem Modul
    import zeile_module as Z
    Z.stil(satz)
    w = T.BAUM[modul]
    y0, y1, rand, z_fuss, breite = Z.giebel_dach_masse(w)
    tg = Z.S["tg"]
    zf = Z.S["z_traufe"] + (w / 2 - Z.EIN) * tg + Z.S["dick"] / math.cos(math.radians(Z.S["neig_g"]))
    xmin, xmax = ecken[:, 0].min(), ecken[:, 0].max()
    ymin, ymax = ecken[:, 1].min(), ecken[:, 1].max()
    zr = 0.5 * (rahmen[1][0][2] + rahmen[-1][0][2])      # Ebenenhoehe am First (x = 0) im Rohmass
    ang = 0.5 * (abs(rahmen[1][0][0]) + abs(rahmen[-1][0][0]))   # tan der Tripo-Neigung
    sx = (w - 2 * RAND_X) / (xmax - xmin)
    sy = (y1 - y0) / (ymax - ymin)
    sz = sx * tg / ang                                     # unsere Neigung bei gleicher Breite
    print("STRECKUNG sx %.3f sy %.3f sz %.3f  (Neigung Tripo %.2f Grad -> %.2f Grad)" % (sx, sy, sz, math.degrees(math.atan(ang)), Z.S["neig_g"]))
    cx = 0.5 * (xmin + xmax)
    o.scale = (sx, sy, sz)
    # First (Ebene bei x = 0) auf zf, Mitte der Breite auf w/2, Laenge auf y0..y1
    o.location = (w / 2 - cx * sx, y0 - ymin * sy, zf - zr * sz)
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    o.name = f"{modul}_dach"; me.name = f"{modul}_dach"
    mat = bpy.data.materials.new("Strohdach")
    me.materials.clear(); me.materials.append(mat)
    # Farbattribute der Rohdatei weg (kommt nicht vor); AO nicht noetig
    fern = o.copy(); fern.data = me.copy(); fern.name = f"{modul}_dach_fern"
    bpy.context.scene.collection.objects.link(fern)
    md = fern.modifiers.new("Halbieren", "DECIMATE"); md.ratio = 0.5
    bpy.context.view_layer.objects.active = fern
    bpy.ops.object.modifier_apply(modifier="Halbieren")
    print("DREIECKE Ziel", len(me.polygons), "fern", len(fern.data.polygons))
    if opt.get("ohne-export") is None:
        T.exportieren([o, fern], os.path.join(T.ZIEL_GLB, f"strohdach_{satz}_v2.glb"))


if __name__ == "__main__":
    main()
