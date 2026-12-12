"""Kessel mit Kette und Buegel am Haken des Tripo-Kamins (Nutzer 10.12.2026: „der schwebt ja einfach nur, der haengt ja nicht an dem Haken“).

Der Kessel im Tripo-Kamin (kamin_mensch_s1_v2) ist nur ein dunkler Topf mit losen Drahtresten, er haengt an nichts. Hier wird er ersetzt
durch Topf, Buegel und Kette des frueheren Tripo-Kessels (quellen/kessel_v1.glb, Task 01a253e2-24ad-7737-ab04-3b762c9fc2e1, Dreibein, Steinring
und Feuer fallen weg): die Eisenflaechen (Farbe der Textur grau und dunkel) ab Topfboden werden behalten, der Buegel um die Haelfte
niedriger gestaucht (der Haken im Rauchfang haengt tief), die Kette bis zur Hoehe der Hakenspitze gekuerzt und so gesetzt, dass ihr oberes Glied
die Hakenspitze umfasst. Die alten Reste (Topf und Drahtstuecke zwischen Herdplatte und Haken) werden aus dem Kamin-Netz geloescht.

Aufruf aus moebel_s1.tripo_objekte (Blender); alle Masse im Raum des Kamins (Ursprung Boden-Mitte, Oeffnung -Y, vor der Drehung).
"""
import os

import bmesh
import bpy
from mathutils import Vector

HIER = os.path.dirname(os.path.abspath(__file__))
HAKEN_XY = (0.0, -0.09)      # Hakenspitze im Kamin-Raum (Strahl nach oben trifft sie bei z 0,932)
HAKEN_SPITZE = 0.932
KETTE_OBEN = 0.955            # Oberkante des obersten Glieds: 2 cm ueber der Hakenspitze, der Haken steckt im Glied
TOPF_BODEN = 0.47             # Unterkante des Topfs ueber dem Kamin-Fuss (Herdplatte oben bei 0,40)
SKAL = 0.65                   # Topf von 0,40 auf 0,26 m Hoehe, 0,34 m breit
BUEGEL_STAUCH = 0.5           # Buegel nur halb so hoch, die Kette hat mehr Platz
# Quelle (Masse des Tripo-Kessels): Topfboden, Topfrand, Buegelscheitel
Q_BODEN, Q_RAND = 0.38, 0.78
Q_SCHEITEL, Q_KETTE_OBEN = 1.10, 1.30     # Buegelscheitel (Kette beginnt dort); ab Q_KETTE_OBEN faellt alles weg (Ring des Dreibeins)
EISEN_SAETTIGUNG, EISEN_HELL = 0.07, 0.45


def _komponenten(bm):
    gesehen, liste = set(), []
    for f in bm.faces:
        if f.index in gesehen: continue
        st, cs = [f], []
        gesehen.add(f.index)
        while st:
            g = st.pop(); cs.append(g)
            for e in g.edges:
                for h in e.link_faces:
                    if h.index not in gesehen: gesehen.add(h.index); st.append(h)
        liste.append(cs)
    return liste


def alte_reste_loeschen(kamin):
    """Topf und Drahtreste (Teile ganz zwischen Herdplatte und Hakenspitze, 2 cm Luft) aus dem Kamin-Netz nehmen. Der Haken bleibt."""
    bm = bmesh.new(); bm.from_mesh(kamin.data)
    weg = []
    for cs in _komponenten(bm):
        vs = [v.co for f in cs for v in f.verts]
        lo = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
        hi = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
        if lo.z >= 0.42 and hi.z <= HAKEN_SPITZE + 0.04 and lo.x > -0.25 and hi.x < 0.25 and lo.y > -0.32 and hi.y < 0.12 and not (hi.z > HAKEN_SPITZE - 0.005 and hi.z - lo.z > 0.1):
            weg += cs
    print("KESSEL alte Reste: Teile", len({f.index for f in weg}), "Flaechen geloescht")
    bmesh.ops.delete(bm, geom=weg, context="FACES")
    bm.to_mesh(kamin.data); bm.free()


def _farbe(px, w, h, u, v):
    x = min(w - 1, max(0, int(u * w))); y = min(h - 1, max(0, int(v * h))); i = (y * w + x) * 4
    return px[i], px[i + 1], px[i + 2]


def kessel_bauen(kamin, name="Kessel_Tripo", stoff_name="Moebel_Tripo_kessel_v1"):
    """Neues Objekt mit Topf, Buegel und Kette, im Raum des Kamins gebaut, mit dessen Weltmatrix; gibt es zurueck."""
    vor = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(HIER, "quellen", "kessel_v1.glb"))
    neu = [o for o in bpy.data.objects if o not in vor]
    q = next(o for o in neu if o.type == "MESH")
    bild = next(n.image for n in q.data.materials[0].node_tree.nodes if n.type == "TEX_IMAGE")
    w, h = bild.size; px = list(bild.pixels)
    bm = bmesh.new(); bm.from_mesh(q.data); uv = bm.loops.layers.uv.active

    def eisen(f):
        u = sum(l[uv].uv.x for l in f.loops) / len(f.loops); v = sum(l[uv].uv.y for l in f.loops) / len(f.loops)
        r, g, b = _farbe(px, w, h, u, v)
        return max(r, g, b) - min(r, g, b) < EISEN_SAETTIGUNG and max(r, g, b) < EISEN_HELL
    behalten = [f for f in bm.faces if f.calc_center_median().z >= Q_BODEN - 0.01 and eisen(f)]
    # Achse des Topfs aus den Eisenflaechen unterhalb des Randes; alles weit daneben (Steine, Reste des Dreibeins) faellt weg
    topf = [f for f in behalten if f.calc_center_median().z < Q_RAND]
    ax = sum(f.calc_center_median().x for f in topf) / len(topf); ay = sum(f.calc_center_median().y for f in topf) / len(topf)
    behalten = [f for f in behalten if (f.calc_center_median().x - ax) ** 2 + (f.calc_center_median().y - ay) ** 2 < 0.30 ** 2]
    keep = set(f.index for f in behalten)
    # Teile mit wenigen Flaechen (lose Splitter) weg
    for cs in _komponenten(bm):
        if not any(f.index in keep for f in cs): continue
        sel = [f for f in cs if f.index in keep]
        if len(sel) < 8:
            for f in sel: keep.discard(f.index)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.index not in keep], context="FACES")
    # Kette: lose Teile ab Q_KETTE_OBEN (Ring des Dreibeins, Splitter) fallen weg
    for cs in _komponenten(bm):
        if min(v.co.z for f in cs for v in f.verts) >= Q_KETTE_OBEN:
            bmesh.ops.delete(bm, geom=cs, context="FACES")
    # Hoehe: Topf auf SKAL, Buegel gestaucht, Kette wieder auf SKAL; Achse des Topfs unter die Hakenspitze
    rand = TOPF_BODEN + (Q_RAND - Q_BODEN) * SKAL
    scheitel = rand + (Q_SCHEITEL - Q_RAND) * SKAL * BUEGEL_STAUCH
    for v in bm.verts:
        z = v.co.z
        if z <= Q_RAND: nz = TOPF_BODEN + (z - Q_BODEN) * SKAL
        elif z <= Q_SCHEITEL: nz = rand + (z - Q_RAND) * SKAL * BUEGEL_STAUCH
        else: nz = scheitel + (z - Q_SCHEITEL) * SKAL
        v.co = Vector((HAKEN_XY[0] + (v.co.x - ax) * SKAL, HAKEN_XY[1] + (v.co.y - ay) * SKAL, nz))
    for f in bm.faces: f.smooth = True
    hoehe = max(v.co.z for v in bm.verts)
    print("KESSEL Rand", round(rand, 3), "Buegelscheitel", round(scheitel, 3), "Kette oben", round(hoehe, 3), "Haken", HAKEN_SPITZE)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    stoff = q.data.materials[0]; stoff.name = stoff_name
    me.materials.append(stoff)
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    obj.matrix_world = kamin.matrix_world.copy()
    for o in neu: bpy.data.objects.remove(o, do_unlink=True)
    print("KESSEL Dreiecke", sum(len(p.vertices) - 2 for p in me.polygons))
    return obj
