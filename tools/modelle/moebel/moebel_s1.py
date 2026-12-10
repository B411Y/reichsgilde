"""Moebel der Stube Mensch S1 (Grundform 1) aus Tripo-Teilen: Tisch, Bank, Truhe und Kessel mit Lagerfeuer (Nutzer 08.12.2026, „M9 ja“); der Kessel mit Lagerfeuer ist seit 09.12.2026 („K6 Empfehlung“) durch den Tripo-Kamin ersetzt, der Kessel haengt seit 10.12.2026 an Kette und Buegel am Haken (kessel_haengend.py).

Wird von wohnhaus_mensch_s1_g1.py gerufen (`TRIPO_MOEBEL = True`, nur im eigenen Einstieg der Grundform 1); die anderen Grundformen
und Voelker bauen ihre Moebel weiter selbst. Die Tripo-Teile (quellen/*.glb, Tripo-Task-IDs im Asset-Protokoll) werden unveraendert
uebernommen, nur verschoben, gedreht und in der Flaeche skaliert (Tisch und Bank), ihr Holz kommt in einem gemeinsamen Eichenton
(moebel_texturen.py). Das Material heisst im Modell „Moebel_Tripo“ (Regel in Stadtansicht.Neubau.cs: eigene Farbtextur behalten, Verdeckung
auf UV2 aus dem AO-Atlas der Gruppe). Alles andere der Stube (Raum, Vorrat, Gegenstaende, Anker) bleibt.

Was von den bisherigen Moebeln bleibt: der gemauerte Sockel der Feuerstelle mit Rueckwand, Wange, Haubenpfosten und Rauchbalken (die Haube
steht 2,27 m hoch, weil das Dreibein 2,21 m misst), die zwei Schemel. Die Platzanker (Bank, Schemel) und Feuer_Herd/Licht_Herd behalten ihre Orte.
"""
import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

import moebel_bausteine as B
import kessel_haengend as KH
from moebel_bausteine import S, Teil, BAENDER_INNEN

HIER = os.path.dirname(os.path.abspath(__file__))
QUELLEN = os.path.join(HIER, "quellen")
STOFF_NAME = "Moebel_Tripo"
Z_BODEN = 0.15          # Fussboden der Stube (wie wohnhaus_mensch_s1_g1.Z_BODEN)
# Tripo-Kamin (1,28 x 1,31 x 2,80 m, Ursprung Boden-Mitte, Oeffnung -Y): um -90 Grad gedreht, Rueckseite 0,10 m in der rechten Wand (innen x = 1,98),
# Mitte in y wie die alte Herdstelle (KAMIN y -0,30 bis 0,40). Der Kessel haengt im Kamin bei Kamin-y -0,07 (Herdplatte oben 0,40, Kesselboden 0,60 ueber dem Kamin-Fuss).
KAMIN_MITTE = (1.98 + 0.10 - 1.312 / 2, 0.05)
FEUER = (KAMIN_MITTE[0] - 0.07, 0.05, Z_BODEN + 0.40)       # Fuss der Flamme (Feuer_Herd) auf der Herdplatte unter dem Kessel
LICHT_HERD = (FEUER[0] - 0.25, 0.05, Z_BODEN + 0.65)         # Licht_Herd: tiefer und weiter vorn als zuerst (K6: die Steinwand war ueberstrahlt)
SCHLOT_Z = Z_BODEN + 2.80 - 0.10                              # Schlot (Bruchstein) beginnt 0,10 m im Rauchfang-Kopf des Kamins
SCHLOT_X0 = 1.22                                              # Schlot ab dem vorderen Rand des Rauchfang-Kopfes (Kopf x etwa 1,22 bis 1,72)
HERDSCHEMEL = (0.50, 0.45)                                    # Schemel am Feuer, vor der Herdplatte (Platte beginnt bei x = 0,77)

def schemel(c, x, y, hoehe=0.44, r=0.17):
    """Dreibeiniger Schemel: Sitzscheibe mit gebrochener Kante, drei Beine leicht gespreizt, Zapfenkeile, Sprossenkranz."""
    zs = Z_BODEN + hoehe
    c.dreh(S, (x, y, zs - 0.045), [(r - 0.012, 0.0), (r, 0.012), (r, 0.034), (r - 0.012, 0.045), (0.0, 0.045)], "bohlen", seiten=12, deckel=False,
           u_bereich=(0.1, 0.2), anteil=(0.2, 0.7), glatt=False)
    c.dreh(S, (x, y, zs - 0.045), [(r - 0.012, 0.0), (0.0, 0.0)], "bohlen", seiten=12, deckel=False, u_bereich=(0.1, 0.2), anteil=(0.2, 0.7), glatt=False)
    fuss = []
    for w in (30, 150, 270):
        co, si = math.cos(math.radians(w)), math.sin(math.radians(w))
        oben = (x + 0.115 * co, y + 0.115 * si, zs - 0.045)
        unten = (x + 0.19 * co, y + 0.19 * si, Z_BODEN)
        c.stab(S, unten, oben, 0.045, "balken", kappen=True)
        fuss.append((x + 0.155 * co, y + 0.155 * si, Z_BODEN + 0.15))
        # Zapfenkeil: ein kleiner heller Keil quer ueber dem Zapfen im Sitz
        c.stab(S, (x + 0.115 * co - 0.025 * si, y + 0.115 * si + 0.025 * co, zs + 0.003), (x + 0.115 * co + 0.025 * si, y + 0.115 * si - 0.025 * co, zs + 0.003), 0.01, "balken")
    for i in range(3):
        c.stab(S, fuss[i], fuss[(i + 1) % 3], 0.028, "balken")


def baue_tisch_rest(W):
    """Esstisch-Set ohne Tisch und Bank (die kommen von Tripo): der Schemel am Tisch."""
    c = Teil("Esstisch_Set", BAENDER_INNEN, saat=43)
    schemel(c, *W.SCHEMEL)
    return c


def baue_herd(W):
    """Herd-Set: nur der Schemel am Feuer. Herdstelle, Haube und Rauchfang sind der Tripo-Kamin (Kamin_Tripo)."""
    c = Teil("Herd_Set", BAENDER_INNEN, saat=41)
    schemel(c, *HERDSCHEMEL)
    return c


# ── Tripo-Teile ──────────────────────────────────────────────────────────────────────────────────────────────────────
# Lage: Mitte (x, y), Unterkante z, Drehung um Z (Grad), Streckung (Laenge, Tiefe, Hoehe) in Modellachsen; Tripo-Konvention: Ursprung unten
# in der Mitte, lange Seite entlang X, Vorderseite bei -Y. Tisch und Bank: Laenge und Tiefe, nicht die Hoehe (Tisch 0,75, Sitz 0,45 bleiben).
TEILE = (
    # Knotenname, Datei, Textur, Grad, (x, y), z_unten, Streckung
    ("Gegenstand_Truhe", "truhe_v2", "truhe_v2_eiche.jpg", 180, (-0.62, -2.05), 0.15, (1, 1, 1)),      # Schloss zum Raum (+Y), anklickbar
    ("Tisch_Tripo", "tisch_v1", "tisch_v1_eiche.jpg", 90, (-1.58, -1.56), 0.14, (0.8, 0.9, 1.0)),         # 0,72 x 1,28 m, Platte 0,89 m (Buch liegt auf 0,89)
    ("Bank_Tripo", "bank_v1", "bank_v1_eiche.jpg", -90, (-0.96, -1.15), 0.14, (0.75, 1.0, 1.0)),          # 1,2 m lang, Sitz 0,59 m ueber Null (0,45 ueber dem Boden)
    ("Kamin_Tripo", "kamin_mensch_s1_v2", "kamin_mensch_s1_v2_ohnehaken.jpg", -90, KAMIN_MITTE, 0.15, (1, 1, 1)),   # Rauchfang buendig an der Wand, Oeffnung zum Raum (-X)
)


# Weitere Tripo-Moebel (Nutzer 08.12.2026, „M10 ja“): Platz wie in einer Stube um 1400, Laufwege, Plaetze, Tueren und die Leiter (x -1,35 bis -0,65,
# y -0,2 bis 0,57) bleiben frei. Letzte Spalte: Dreiecke des Teils roh und Ziel fuer die reduzierte Fassung (Budget Stube 25.000).
TEILE_V2 = (
    # Knotenname, Datei, Textur, Grad, (x, y), z_unten, Streckung, (Dreiecke, Ziel)
    ("Wandbrett_Tripo", "wandbrett_v1", None, -90, (1.74, 1.35), 1.30, (1, 1, 1), (4000, 2000)),       # haengt an der rechten Wand ueber der Wiege
    ("Wiege_Tripo", "wiege_v1", None, -90, (1.75, 1.25), 0.15, (1, 1, 1), (4000, 2000)),               # rechte Wand hinter dem Herd, am Feuer
    ("Holzkorb_Tripo", "holzkorb_v7", None, 90, (0.95, 1.06), 0.15, (1, 1, 1), (3798, 1800)),          # Holz neben der Feuerstelle (hinter dem Kamin-Vorbau, K6: der Kamin steht jetzt auf x 0,77 bis 2,08)
    ("Eimer_Tripo", "eimer_v2", None, 0, (0.70, -0.95), 0.15, (1, 1, 1), (2000, 1000)),                # Wasser am Herd
    ("Fass_Tripo", "fass_v1", None, 90, (-1.67, 0.95), 0.15, (1, 1, 1), (3000, 1300)),                 # linke Wand hinter der Leiter, Vorratsseite
    ("Mehlkiste_Tripo", "mehlkiste_v1", None, 0, (-1.52, 1.80), 0.15, (1, 1, 1), (3000, 1500)),        # linke hintere Ecke
    ("Butterfass_Tripo", "butterfass_v1", None, 0, (-0.25, 1.88), 0.15, (1, 1, 1), (2999, 1300)),      # Rueckwand bei den Vorraeten
    ("Kienspanhalter_Tripo", "kienspanhalter_v1", None, 0, (-0.35, -0.70), 0.15, (1, 1, 1), (2000, 900)),  # am Tisch, neben dem Bankende
)
# Ziele der reduzierten Fassung fuer die ersten vier Teile (Truhe, Tisch, Bank, Kessel)
ZIELE_V1 = {"truhe_v2": (5000, 2500), "tisch_v1": (5000, 2000), "bank_v1": (5000, 1200), "kamin_mensch_s1_v2": (5881, 3000)}


def _verkleinern(meshes, von, auf):
    """Dreiecke von `von` auf `auf` (Decimate, Zusammenfallen, UV bleiben); nur die reduzierte Fassung."""
    for m in meshes:
        bpy.context.view_layer.objects.active = m
        mod = m.modifiers.new("Verkleinern", "DECIMATE")
        mod.decimate_type = "COLLAPSE"; mod.ratio = auf / von; mod.use_collapse_triangulate = True
        bpy.ops.object.modifier_apply(modifier=mod.name)


def _huelle(meshes):
    pts = [o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
    return Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))), Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))


PUTZ_UV = (1572 / 2048, 1 - 1810 / 2048)   # Mitte der uebermalten Putzflaeche in kamin_mensch_s1_v2_ohnehaken.jpg (Blender-UV, v nach oben)


def _haken_entfernen(meshes):
    """Kamin: den zweiten Haken auf der Haubenvorderseite entfernen. Er besteht aus losen kleinen Teilen (hoechstens 8 Flaechen) dicht vor dem
    Putz (|x| < 0,2, y -0,38 bis -0,30, z 1,3 bis 2,1 im Modell). Diese Flaechen werden geloescht. Wo der Haken ein Loch im Putz liess
    (die Kralle unten), schliesst ein Flicken aus einem Gitter auf der Putzebene das Loch; seine UV folgt der Putz-UV daneben (UV aus
    einer ebenen Anpassung an die Putzpunkte der Insel), die Textur ist dort uebermalt (kamin_haken.py)."""
    import bmesh
    for o in meshes:
        bm = bmesh.new(); bm.from_mesh(o.data)
        # K7: Die Haubenvorderseite ist nicht eben (unten geneigt, oben fast senkrecht); als Flaeche dient daher die Hoehe y der grossen Putzflaechen
        # ringsum, je Punkt aus den sechs naechsten Stuetzpunkten gemischt (ys). n und p0 (mittlere Ebene) bleiben nur fuer die Normalen.
        import numpy as np
        gesehen = set(); komps = []
        for f in bm.faces:
            if f.index in gesehen: continue
            stapel = [f]; gesehen.add(f.index); teil = []
            while stapel:
                c = stapel.pop(); teil.append(c)
                for e in c.edges:
                    for g in e.link_faces:
                        if g.index not in gesehen: gesehen.add(g.index); stapel.append(g)
            komps.append(teil)
        gross = [f for t in komps if len(t) > 60 for f in t]
        stuetz = np.array([(v.co.x, v.co.z, v.co.y) for f in gross if f.normal.y < -0.6 and abs(f.calc_center_median().x) < 0.5 and 1.1 < f.calc_center_median().z < 2.2 and -0.5 < f.calc_center_median().y < -0.2 for v in f.verts])
        def ys(x, z):
            d2 = (stuetz[:, 0] - x) ** 2 + (stuetz[:, 1] - z) ** 2
            k = np.argsort(d2)[:6]
            w = 1.0 / (d2[k] + 1e-6)
            return float((stuetz[k, 2] * w).sum() / w.sum())
        n = Vector((0, 0, 0)); p0 = Vector((0, 0, 0))
        gut = [f for f in gross if f.normal.y < -0.8 and f.normal.z > 0.2 and abs(f.calc_center_median().x) < 0.3 and (f.calc_center_median() - Vector((0, -0.36, 1.45))).length < 0.4 and f.calc_area() > 0.002]
        wsum = 0.0
        for f in gut:
            a_ = f.calc_area(); n += f.normal * a_; p0 += f.calc_center_median() * a_; wsum += a_
        n.normalize(); p0 /= wsum
        print("KAMIN_HAKEN Stuetzpunkte", len(stuetz), "mittlere Normale", tuple(round(x, 2) for x in n))
        loeschen = []
        for teil in komps:
            if len(teil) > 60: continue
            vs = [v.co for p in teil for v in p.verts]
            dd = [ys(v.x, v.z) - v.y for v in vs]          # Abstand vor der Putzflaeche (nach vorn positiv)
            alt = all(abs(v.x) < 0.2 and -0.38 <= v.y <= -0.30 and 1.3 <= v.z <= 2.1 for v in vs)
            neu = all(abs(v.x) < 0.2 and 1.2 <= v.z <= 2.0 and -0.01 <= d <= 0.30 for v, d in zip(vs, dd))
            # obere Haken-Reste (bis 60 Flaechen, z 1,97 bis 2,75, 0,02 bis 0,35 m vor dem Putz): sie standen als hellgraue Scherben oben auf der Haube
            oben = all(abs(v.x) < 0.25 and 1.97 <= v.z <= 2.75 and -0.03 <= d <= 0.35 for v, d in zip(vs, dd))
            if len(teil) <= 8 and (alt or neu) or oben: loeschen += teil
        weg = set(loeschen)
        putz = [f for f in bm.faces if f not in weg and f.normal.y < -0.5 and abs(f.calc_center_median().x) < 0.3 and (f.calc_center_median() - Vector((0, -0.36, 1.45))).length < 0.4]
        uvs = bm.loops.layers.uv.active
        # Putz-UV zum Kopieren: nur Punkte auf der Insel der uebermalten Putzflaeche (UV nahe PUTZ_UV)
        schleifen = [(l.vert.co.copy(), Vector(l[uvs].uv)) for f in putz for l in f.loops if (Vector(l[uvs].uv) - Vector(PUTZ_UV)).length < 0.08]
        # Ebene Anpassung uv = [x, z, 1] @ koef: erst an die Insel-Punkte, dann mit allen Putzpunkten, die dazu passen (Fehler unter 0,003)
        alle = [(l.vert.co.copy(), Vector(l[uvs].uv)) for f in putz for l in f.loops]
        zeilen = np.array([(p.x, p.z, 1.0) for p, _ in alle]); ziele = np.array([tuple(u) for _, u in alle])
        keep = np.array([(u - Vector(PUTZ_UV)).length < 0.08 for _, u in alle])
        for _ in range(5):
            koef = np.linalg.lstsq(zeilen[keep], ziele[keep], rcond=None)[0]
            keep = np.abs(zeilen @ koef - ziele).max(axis=1) < 0.003
        print("KAMIN_HAKEN UV-Anpassung, Punkte", int(keep.sum()), "von", len(alle))
        # K7: Die Hakenflaechen werden geloescht (wie bei K6); das Loch, das sie und die Kralle lassen, deckt ein Gitter HINTER der Putzflaeche
        # (statt eines Flickens davor, der als helles Rechteck stehen blieb)
        bmesh.ops.delete(bm, geom=loeschen, context="FACES")
        loeschen = []
        # Loecher in der Putzflaeche (die Kralle riss ein Loch von etwa 0,27 x 0,13 m, durch das man in die Haube sah: hellgraue Scherben): ein Gitter
        # 4 mm HINTER der Putzflaeche (Hoehe ys + 0,004) deckt die Hakenzone ab; wo der Putz heil ist, bleibt es verdeckt, nur im Loch ist es zu sehen
        # (K6 legte ein Gitter davor, das als helles Rechteck stehen blieb). UV und Normalen wie bei den Hakenresten.
        nx, nz, x0, x1, z0, z1 = 9, 10, -0.14, 0.21, 1.34, 1.95
        gitter = []
        for j in range(nz + 1):
            zeile = []
            for i in range(nx + 1):
                x = x0 + (x1 - x0) * i / nx; z = z0 + (z1 - z0) * j / nz
                zeile.append(bm.verts.new(Vector((x, ys(x, z) + 0.004, z))))
            gitter.append(zeile)
        neue = []
        for j in range(nz):
            for i in range(nx):
                f = bm.faces.new((gitter[j][i], gitter[j][i + 1], gitter[j + 1][i + 1], gitter[j + 1][i]))
                if f.normal.dot(n) < 0: f.normal_flip()
                neue.append(f)
        loeschen = list(loeschen) + neue
        # UV: die des naechsten Putzpunkts der Insel (eine Ebenenanpassung lieferte weit oben und unten andere Textur als der Putz daneben;
        # die Hakenreste standen als hellere Scherben da)
        insel_punkte = [(p_, u_) for p_, u_ in alle if (u_ - Vector(PUTZ_UV)).length < 0.12]
        gitter_menge = set(neue)
        for f in loeschen:
            if f in gitter_menge:   # Gitter hinter dem Putz: glatte UV aus der Ebenenanpassung (sonst Bloecke)
                for l in f.loops:
                    u = np.array([l.vert.co.x, l.vert.co.z, 1.0]) @ koef
                    l[uvs].uv = (float(u[0]), float(u[1]))
                continue
            q = f.calc_center_median()    # Hakenreste: je Flaeche eine UV (keine Streifen), die des naechsten Putzpunkts
            uv_f = min(insel_punkte, key=lambda t: (t[0].x - q.x) ** 2 + (t[0].z - q.z) ** 2)[1].copy()
            for l in f.loops: l[uvs].uv = uv_f
        bm.faces.index_update(); idx = [f.index for f in loeschen]
        bm.to_mesh(o.data); bm.free()
        me = o.data
        alle_n = [tuple(c.vector) for c in me.corner_normals]
        # Normalen aus den Putzschleifen ringsum mischen (nach Abstand gewichtet): der Putz der Haube traegt geglaettete Tripo-Normalen, mit der
        # glatten Flaechennormalen der Ebene schimmerten die Hakenreste als hellere Scherben
        wegmenge = set(idx)
        nachbarn = []
        for q in me.polygons:
            if q.index in wegmenge: continue
            m_ = q.center
            if abs(m_.x) < 0.5 and abs(ys(m_.x, m_.z) - m_.y) < 0.03 and 1.1 < m_.z < 2.15 and q.normal.y < -0.5:
                for k in q.loop_indices: nachbarn.append((me.vertices[me.loops[k].vertex_index].co.copy(), Vector(alle_n[k])))
        for i in idx:
            for k in me.polygons[i].loop_indices:
                pos = me.vertices[me.loops[k].vertex_index].co
                nah = sorted(nachbarn, key=lambda t: (t[0] - pos).length_squared)[:12]
                acc = Vector((0, 0, 0))
                for q_, nn in nah: acc += nn / (1e-4 + (q_ - pos).length_squared)
                alle_n[k] = tuple(acc.normalized()) if acc.length > 1e-9 else tuple(n)
        me.normals_split_custom_set(alle_n)
        print("KAMIN_HAKEN auf die Putzebene gelegt", len(loeschen), "Putzbezug", len(putz))

def tripo_objekte(v2=None):
    """Liest die vier Tripo-GLB, stellt sie an ihren Platz und gibt {Knotenname: Wurzelobjekt} zurueck. Alle Netze tragen das Material
    „Moebel_Tripo“ (der Kessel behaelt seine Textur, Tisch, Bank und Truhe ihre Eichentextur aus moebel_texturen.py)."""
    aus = {}
    liste = [t + (None,) for t in TEILE]
    if v2: liste += list(TEILE_V2)                      # v2: "voll" oder "reduziert"
    for name, datei, textur, grad, mitte, z_unten, skal, dreiecke in liste:
        vor = set(bpy.data.objects)
        bpy.ops.import_scene.gltf(filepath=os.path.join(QUELLEN, datei + ".glb"))
        neu = [o for o in bpy.data.objects if o not in vor]
        wurzeln = [o for o in neu if o.parent is None]
        assert len(wurzeln) == 1, (datei, [o.name for o in neu])
        w = wurzeln[0]; w.name = name
        meshes = [o for o in neu if o.type == "MESH"]
        w.matrix_world = Matrix.Rotation(math.radians(grad), 4, "Z") @ Matrix.Diagonal((*skal, 1.0))
        bpy.context.view_layer.update()
        lo, hi = _huelle(meshes)
        c = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
        w.location = Vector((mitte[0], mitte[1], z_unten)) - (c - w.location)
        bpy.context.view_layer.update()
        if v2 == "reduziert":
            von, auf = dreiecke if dreiecke else ZIELE_V1[datei]
            _verkleinern(meshes, von, auf)
        if datei == "kamin_mensch_s1_v2": _haken_entfernen(meshes)
        bild = bpy.data.images.load(os.path.join(QUELLEN, textur)) if textur else None
        for m in meshes:
            m.name = name if m is w else name + "_Netz"
            for platz in m.material_slots:
                stoff = platz.material
                stoff.name = STOFF_NAME + "_" + datei
                if bild:
                    for k in stoff.node_tree.nodes:
                        if k.type == "TEX_IMAGE": k.image = bild
        lo, hi = _huelle(meshes)
        print("TRIPO_HUELLE %s x %.2f..%.2f y %.2f..%.2f z %.2f..%.2f" % (name, lo.x, hi.x, lo.y, hi.y, lo.z, hi.z))
        aus[name] = w
        if datei == "kamin_mensch_s1_v2":                # Kessel mit Kette und Buegel am Haken (kessel_haengend.py), eigenes Objekt mit eigener Farbtextur
            KH.alte_reste_loeschen(w)
            aus["Kessel_Tripo"] = KH.kessel_bauen(w)
    return aus
