"""Strohdach „v4“: das NEUE Tripo-Strohdach des Grafik-PCs (Wurf 3, text_to_model, 08.12.2026) als ein einzelnes Stueck auf das Modul k_g6 (Set mensch_s1).

Das Dach ist ein massiver Strohkeil (First entlang X, 9,0 x 6,9 x 4,47 m): Strohflaechen beider Seiten, Strohstirn an beiden Giebeln, Holzrahmen unten, kleiner
Ziegelschornstein auf dem First. Wir setzen es 1:1 auf das Haus (nur verschieben und achsweise strecken, Ecken, Dreiecke, UV und Normalen der Rohdatei bleiben):

  * Holzrahmen unten und Unterseite fallen weg.
  * Die Giebelstirn (senkrechte Strohflaeche am Ortgang) bleibt nur als Band entlang der Dachschraege bis zur Wandkante: darunter ist das Fachwerk des Giebels frei.
  * Dach so gestreckt, dass die Strohkante an der Traufe und am Ortgang ueber die Wand ragt (Ueberstand wie das alte Dach oder mehr), die Neigung der der
    Haeuser (50 Grad) entspricht und die tiefste Strohspitze an der Traufe knapp ueber dem Wandkopf liegt.
  * Der Tripo-Schornstein bleibt; der Schornstein unseres Moduls entfaellt im Spiel (OhneSchornstein fuer `_v4`).

Aufruf:
    blender -b --python tools/modelle/neubau/tripo_dach_v4.py -- [--quelle=<glb>] [--satz=mensch_s1] [--modul=k_g6]
Schreibt `strohdach_<satz>_v4.glb` (Knoten `<modul>_dach` und `<modul>_dach_fern`) und kopiert die Textur nach `game/assets/texturen/neubau/strohdach_v4_albedo.jpg`.
"""
import math
import os
import shutil
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import tripo_dach as T                                    # noqa: E402

QUELLE = "/home/claude/archiv/strohdach_tripo_v2_0812/final/strohdach_v2.glb"
TEXTUR = "/home/claude/archiv/strohdach_tripo_v2_0812/final/strohdach_v2_textur.jpg"
HEM_X = 0.02            # Zugabe an der Traufe wie bei v3
HEM_Y = 0.12            # und am Ortgang
STEIL = 1.08            # Zuschlag auf die Neigung
BAND_UNTEN = 0.40        # Stirnband reicht so weit unter die Wandkante (m)
RAHMEN_Z = 0.32         # Holzrahmen und Rand unten (Rohmass)


def saum(P, achse, vorzeichen, mitte=0.0, breite=0.04):
    q = P[vorzeichen * (P[:, achse] - mitte) > 0]
    quer = 1 - achse
    bins = np.arange(q[:, quer].min(), q[:, quer].max(), breite)
    h = []
    for bn in bins:
        m = (q[:, quer] >= bn) & (q[:, quer] < bn + breite)
        if m.sum() > 3: h.append(q[m, achse].max() if vorzeichen > 0 else q[m, achse].min())
    return float(np.median(h))


def main():
    import bpy, bmesh
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    opt = dict((a[2:].split("=", 1) + ["1"])[:2] for a in args if a.startswith("--"))
    satz, modul = opt.get("satz", "mensch_s1"), opt.get("modul", "k_g6")
    quelle = opt.get("quelle", QUELLE)
    import zeile_module as Z
    Z.stil(satz)
    w = T.BAUM[modul]
    y0, y1, rand, z_fuss, breite = Z.giebel_dach_masse(w)
    tg = Z.S["tg"]; ez = Z.EIN
    zt = Z.S["z_traufe"]

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=quelle)
    o = [x for x in bpy.data.objects if x.type == "MESH"][0]
    me = o.data
    bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
    V = np.array([v.co[:] for v in bm.verts])
    fl = [[v.index for v in fc.verts] for fc in bm.faces]
    C = np.array([V[f].mean(0) for f in fl])
    Nn = np.array([fc.normal[:] for fc in bm.faces])
    print("QUELLE Dreiecke", len(fl), "Box", V.min(0).round(2), V.max(0).round(2))

    # ---- Rohmasse: Saum (Strohspitzen) an Traufe (Y) und Giebel (X), Neigung der Oberseite
    P_dach = V[V[:, 2] > RAHMEN_Z + 0.05]
    hemY_p = saum(P_dach, 1, 1); hemY_m = saum(P_dach, 1, -1)
    hemX_p = saum(P_dach, 0, 1); hemX_m = saum(P_dach, 0, -1)
    print("SAUM roh: Y %.3f .. %.3f, X %.3f .. %.3f" % (hemY_m, hemY_p, hemX_m, hemX_p))
    oben = (Nn[:, 2] > 0.4) & (np.abs(C[:, 1]) > 0.6) & (np.abs(C[:, 1]) < 2.4) & (np.abs(C[:, 0]) < 3.0)
    A = np.c_[np.abs(C[oben, 1]), np.ones(oben.sum())]
    neig, _ = np.linalg.lstsq(A, C[oben, 2], rcond=None)[0]
    neig = -neig                                          # dz/d|y| negativ
    print("NEIGUNG Roh dz/dY = %.3f (%.1f Grad)" % (neig, math.degrees(math.atan(neig))))

    # ---- Abbildung: Rohmodell (X laengs, Y quer) -> Modul (y laengs, x quer)
    sW = (w - 2 * HEM_X) / (hemY_p - hemY_m)
    sL = (y1 - y0 + 2 * HEM_Y) / (hemX_p - hemX_m)
    sz = sW * tg / neig * STEIL      # etwas steiler als das Haus, damit die Giebelspitze des Moduls unter dem Strohfirst bleibt
    cx = 0.5 * (hemY_p + hemY_m); cy = 0.5 * (hemX_p + hemX_m)
    def abb(X, Y, Zr):
        return (w / 2 + (Y - cx) * sW, (y0 + y1) / 2 + (X - cy) * sL, Zr * sz)

    # ---- Auswahl: Rahmen und Unterseite weg, Giebelstirn nur als Band
    keep = np.ones(len(fl), bool)
    keep &= ~(C[:, 2] < RAHMEN_Z)                          # Holzrahmen und unterster Rand
    keep &= ~((Nn[:, 2] < -0.5) & (C[:, 2] < 0.6))           # Unterseite (nur der ebene Boden, die Strohfransen bleiben)
    # Giebelstirn: senkrechte Flaechen (Normale in X) ganz am Ende
    stirn = np.abs(C[:, 0]) > 3.75                          # ganze Endzone (Stirnflaeche samt Strohfransen davor)
    print("STIRN Dreiecke:", int(stirn.sum()))
    # Hoehe der Wandkante am Giebel (Modulmass) -> in Rohmass; Stirn darunter weg
    def wandkante(xm): return zt + 0.1 + (min(xm, w - xm) - ez) * tg + 0.05
    # Hoehenversatz so, dass die tiefste Strohspitze an der Traufe (2 %) knapp ueber dem Wandkopf liegt
    ptr = P_dach[(P_dach[:, 1] < hemY_m + 0.35)]
    z_lo_roh = float(np.percentile(ptr[:, 2], 2))
    zoff = zt + 0.03 - z_lo_roh * sz
    print("LIFT zoff %.3f (tiefste Spitze roh %.3f)" % (zoff, z_lo_roh))
    tief = np.zeros(len(fl), bool)
    for i in np.where(stirn)[0]:
        xm, ym, zm = abb(*C[i])
        z_oben = 4.07 - neig * abs(C[i, 1])                    # Hoehe der Strohoberflaeche an dieser Stelle (Rohmass)
        if zm + zoff < wandkante(xm) - BAND_UNTEN and C[i, 2] < z_oben - 0.35 / sz: tief[i] = True      # nur das Innere der Stirn; das Band reicht bis BAND_UNTEN unter die Wandkante (Bohlenenden verdeckt)
    keep &= ~(stirn & tief)
    print("STIRN weg (unter der Wandkante):", int((stirn & tief).sum()), "Rest Band:", int((stirn & ~tief).sum()))

    print("BEHALTEN vor Inseln:", int(keep.sum()), "von", len(fl), "Rahmen", int((C[:, 2] < RAHMEN_Z).sum()), "Boden", int(((Nn[:, 2] < -0.5) & (C[:, 2] < 0.6)).sum()))
    bmesh.ops.delete(bm, geom=[bm.faces[i] for i in range(len(fl)) if not keep[i]], context="FACES")
    bmesh.ops.delete(bm, geom=[vt for vt in bm.verts if not vt.link_faces], context="VERTS")
    # lose Inseln unter 4 Dreiecken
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
        for co, j, d in kd.find_range(vt.co, 0.0001): elter[find(i)] = find(j)
    for fc in bm.faces:
        vs = [vt.index for vt in fc.verts]
        elter[find(vs[1])] = find(vs[0]); elter[find(vs[2])] = find(vs[0])
    gr = {}
    for fc in bm.faces: gr.setdefault(find(fc.verts[0].index), []).append(fc)
    klein = [fc for g in gr.values() if len(g) < 4 for fc in g]
    print("INSELN klein:", len(klein), "Gruppen", len(gr), "groesste", max(len(g) for g in gr.values()))
    bmesh.ops.delete(bm, geom=klein, context="FACES")
    bmesh.ops.delete(bm, geom=[vt for vt in bm.verts if not vt.link_faces], context="VERTS")
    # ---- Verschieben/Strecken (nur Ecken)
    for vt in bm.verts:
        X, Y, Zr = vt.co.x, vt.co.y, vt.co.z
        # Walmung am Ende: die obere Strohflaeche faellt in den letzten 0,8 m zum Giebel ab; dort heben wir sie wieder auf die Firsthoehe (nur oben, die Strohkante unten bleibt)
        e = min(max((abs(X) - 3.5) / 0.8, 0.0), 1.0)
        hz = min(max((Zr - 1.8) / 1.5, 0.0), 1.0)
        vt.co.z = Zr + 0.55 * e * e * hz
    for vt in bm.verts:
        x, y, z = abb(*vt.co)
        vt.co = (x, y, z + zoff)
    # ---- Boden: ein flacher Strohboden in Hoehe des Wandkopfs (Unterseite des Dachs), 0,5-m-Kacheln mit einem Strohfenster der Textur
    import tripo_dach_v3 as V3
    img = None
    for mt in me.materials:
        if mt and mt.use_nodes:
            for nd in mt.node_tree.nodes:
                if nd.type == "TEX_IMAGE": img = nd.image
    px = T.bild_farben(img)
    swin = V3.fenster_passend(px, px.reshape(-1, 3).mean(0), breite=0.06, hoehe=0.045)
    uvl = bm.loops.layers.uv.active
    zb = zt + 0.02
    xs = np.linspace(0.0, w, int(round(w / 0.5)) + 1); ys = np.linspace(y0, y1, int(round((y1 - y0) / 0.5)) + 1)
    for i in range(len(xs) - 1):
        for j in range(len(ys) - 1):
            fc = bm.faces.new([bm.verts.new(p) for p in ((xs[i], ys[j], zb), (xs[i + 1], ys[j], zb), (xs[i + 1], ys[j + 1], zb), (xs[i], ys[j + 1], zb))])
            for lp, (uu, vv) in zip(fc.loops, ((0, 0), (1, 0), (1, 1), (0, 1))): lp[uvl].uv = (swin[0] + (swin[1] - swin[0]) * uu, swin[2] + (swin[3] - swin[2]) * vv)
    bm.to_mesh(me); bm.free(); me.update()
    me.name = modul + "_dach"; o.name = modul + "_dach"
    o.location = (0, 0, 0); o.rotation_euler = (0, 0, 0); o.scale = (1, 1, 1)
    # Material mit dem Namen des Spiels
    me.materials.clear()
    m = bpy.data.materials.new("Strohdach"); m.use_nodes = True
    me.materials.append(m)
    fern = o.copy(); fern.data = me.copy(); fern.name = f"{modul}_dach_fern"
    bpy.context.scene.collection.objects.link(fern)
    md = fern.modifiers.new("Halbieren", "DECIMATE"); md.ratio = 0.5
    bpy.context.view_layer.objects.active = fern
    bpy.ops.object.modifier_apply(modifier="Halbieren")
    E = np.array([c.co[:] for c in me.vertices])
    print("DREIECKE Ziel", len(me.polygons), "fern", len(fern.data.polygons))
    print("STRECKUNG sW %.3f sL %.3f sz %.3f" % (sW, sL, sz))
    print("HUELLE x %.3f..%.3f y %.3f..%.3f z %.3f..%.3f" % (E[:, 0].min(), E[:, 0].max(), E[:, 1].min(), E[:, 1].max(), E[:, 2].min(), E[:, 2].max()))
    if opt.get("ohne-export") is None:
        T.exportieren([o, fern], os.path.join(T.ZIEL_GLB, f"strohdach_{satz}_v4.glb"))
        shutil.copyfile(TEXTUR, os.path.join(T.ZIEL_TEX, "strohdach_v4_albedo.jpg"))
        print("TEXTUR kopiert")


if __name__ == "__main__":
    main()
