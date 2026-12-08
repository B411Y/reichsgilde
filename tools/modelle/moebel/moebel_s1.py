"""Moebel der Stube Mensch S1 (Grundform 1) aus Tripo-Teilen: Tisch, Bank, Truhe und Kessel mit Lagerfeuer (Nutzer 08.12.2026, „M9 ja“).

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
from moebel_bausteine import fkasten, feld, S, Teil, BAENDER_INNEN

HIER = os.path.dirname(os.path.abspath(__file__))
QUELLEN = os.path.join(HIER, "quellen")
STOFF_NAME = "Moebel_Tripo"
HAUBE_Z = 2.27           # Unterkante des Rauchbalkens (vorher 1,95): das Dreibein des Kessels ist 1,70 m hoch und steht auf 0,51 m
Z_BODEN = 0.15          # Fussboden der Stube (wie wohnhaus_mensch_s1_g1.Z_BODEN)
FEUER_Z = 0.62           # Fuss der Flamme (Feuer_Herd) auf dem Lagerfeuer der Tripo-Gruppe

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


def mauerwerk(c, x0, x1, y0, y1, z0, z1, kurs=3, seed=7):
    """Bruchsteinsockel aus einzelnen, sauber behauenen Quadern in Lagen; sichtbar sind -x (zum Raum), -y (offene Stirn) und +y (zur Galerie)."""
    zu = c.zufall
    h = (z1 - z0) / kurs
    fuge = 0.01
    def reihe(a0, a1, z, hh, achse, fest, aussen, versatz):
        pos = a0 + versatz
        first = True
        while pos < a1 - 0.02:
            l = zu.uniform(0.24, 0.42)
            s0, s1 = pos, min(a1, pos + l)
            if a1 - s1 < 0.16: s1 = a1
            r = zu.uniform(0.0, 0.012)
            e0, e1 = s0 + (0 if first else fuge / 2), s1 - (fuge / 2 if s1 < a1 else 0)
            if achse == "y":
                mn = (fest - (r if aussen < 0 else 0.0), e0, z); mx = (fest + (r if aussen > 0 else 0.0) + (0.05 if aussen < 0 else 0.0), e1, z + hh - fuge / 2)
                mn = (fest - r if aussen < 0 else fest - 0.05, e0, z); mx = (fest + 0.05 if aussen < 0 else fest + r, e1, z + hh - fuge / 2)
                if aussen < 0: mn = (fest - r, e0, z); mx = (fest + 0.05, e1, z + hh - fuge / 2)
                else: mn = (fest - 0.05, e0, z); mx = (fest + r, e1, z + hh - fuge / 2)
            else:
                if aussen < 0: mn = (e0, fest - r, z); mx = (e1, fest + 0.05, z + hh - fuge / 2)
                else: mn = (e0, fest - 0.05, z); mx = (e1, fest + r, z + hh - fuge / 2)
            fkasten(c, mn, mx, "bruchstein", f=0.006, ohne=("-z",))
            pos = s1; first = False
    for k in range(kurs):
        z = z0 + k * h
        v = 0.0 if k % 2 == 0 else 0.14
        reihe(y0, y1, z, h, "y", x0, -1, v)            # Raumseite (-x)
        reihe(x0, x1, z, h, "x", y0, -1, v)            # offene Stirn (-y)
        reihe(x0, x1, z, h, "x", y1, +1, v + 0.06)     # zur Galerie (+y)



def baue_tisch_rest(W):
    """Esstisch-Set ohne Tisch und Bank (die kommen von Tripo): der Schemel am Tisch."""
    c = Teil("Esstisch_Set", BAENDER_INNEN, saat=43)
    schemel(c, *W.SCHEMEL)
    return c


def baue_herd(W):
    """Herd-Set ohne Feuerstelle: Sockel mit Plattenbelag, Rueckwand, Wange, Haubenpfosten und Rauchbalken, Schemel am Feuer."""
    c = Teil("Herd_Set", BAENDER_INNEN, saat=41)
    x0, x1, y0, y1 = W.KAMIN
    hy0, hy1 = y0 - 0.3, y1 + 0.3
    zh = HAUBE_Z; zs = 0.5; xo = 1.0
    mauerwerk(c, xo, W.IX, hy0, hy1, W.Z_BODEN, zs, kurs=3)
    zp = zs + 0.012
    nx, ny = 3, 4
    bx, by = (W.IX - xo) / nx, (hy1 - hy0) / ny
    for i in range(nx):
        for j in range(ny):
            fkasten(c, (xo + i * bx + 0.004, hy0 + j * by + 0.004, zs - 0.01), (xo + (i + 1) * bx - 0.004, hy0 + (j + 1) * by - 0.004, zp),
                    "bruchstein", f=0.004, ohne=("-z", "-x", "+x", "-y", "+y"))
    c.rechteck(S, (W.IX - 0.012, hy0, zs), (0, 1, 0), (0, 0, 1), hy1 - hy0 - 0.2, zh - zs, "kleinteile", u_bereich=feld("russ"), zu=W.RAUM)
    fkasten(c, (x0 - 0.1, hy1 - 0.2, zs), (W.IX, hy1, zh), "bruchstein", f=0.006, ohne=("-z", "+z", "+x"), laengs="z")
    fkasten(c, (x0 - 0.12, hy0, zs), (x0 + 0.02, hy0 + 0.14, zh), "balken", f=0.006, ohne=("-z", "+z"), laengs="z")
    fkasten(c, (x0 - 0.16, hy0 - 0.04, zh), (W.IX, hy1 + 0.04, zh + 0.2), "balken", f=0.008, ohne=("+x",), laengs="y")
    schemel(c, *W.HERDSCHEMEL)
    return c


# ── Tripo-Teile ──────────────────────────────────────────────────────────────────────────────────────────────────────
# Lage: Mitte (x, y), Unterkante z, Drehung um Z (Grad), Streckung (Laenge, Tiefe, Hoehe) in Modellachsen; Tripo-Konvention: Ursprung unten
# in der Mitte, lange Seite entlang X, Vorderseite bei -Y. Tisch und Bank: Laenge und Tiefe, nicht die Hoehe (Tisch 0,75, Sitz 0,45 bleiben).
TEILE = (
    # Knotenname, Datei, Textur, Grad, (x, y), z_unten, Streckung
    ("Gegenstand_Truhe", "truhe_v2", "truhe_v2_eiche.jpg", 180, (-0.62, -2.05), 0.15, (1, 1, 1)),      # Schloss zum Raum (+Y), anklickbar
    ("Tisch_Tripo", "tisch_v1", "tisch_v1_eiche.jpg", 90, (-1.58, -1.56), 0.14, (0.8, 0.9, 1.0)),         # 0,72 x 1,28 m, Platte 0,89 m (Buch liegt auf 0,89)
    ("Bank_Tripo", "bank_v1", "bank_v1_eiche.jpg", -90, (-0.96, -1.15), 0.14, (0.75, 1.0, 1.0)),          # 1,2 m lang, Sitz 0,59 m ueber Null (0,45 ueber dem Boden)
    ("Lagerfeuer_Tripo", "kessel_v1", None, 90, (1.5, 0.05), 0.512, (1, 1, 1)),                           # auf der Herdplatte (Oberkante 0,512)
)


# Weitere Tripo-Moebel (Nutzer 08.12.2026, „M10 ja“): Platz wie in einer Stube um 1400, Laufwege, Plaetze, Tueren und die Leiter (x -1,35 bis -0,65,
# y -0,2 bis 0,57) bleiben frei. Letzte Spalte: Dreiecke des Teils roh und Ziel fuer die reduzierte Fassung (Budget Stube 25.000).
TEILE_V2 = (
    # Knotenname, Datei, Textur, Grad, (x, y), z_unten, Streckung, (Dreiecke, Ziel)
    ("Wandbrett_Tripo", "wandbrett_v1", None, -90, (1.74, 1.35), 1.30, (1, 1, 1), (4000, 2000)),       # haengt an der rechten Wand ueber der Wiege
    ("Wiege_Tripo", "wiege_v1", None, -90, (1.75, 1.25), 0.15, (1, 1, 1), (4000, 2000)),               # rechte Wand hinter dem Herd, am Feuer
    ("Holzkorb_Tripo", "holzkorb_v7", None, 90, (0.62, -0.35), 0.15, (1, 1, 1), (3798, 1800)),         # Holz neben der Feuerstelle
    ("Eimer_Tripo", "eimer_v2", None, 0, (0.70, -0.95), 0.15, (1, 1, 1), (2000, 1000)),                # Wasser am Herd
    ("Fass_Tripo", "fass_v1", None, 90, (-1.67, 0.95), 0.15, (1, 1, 1), (3000, 1300)),                 # linke Wand hinter der Leiter, Vorratsseite
    ("Mehlkiste_Tripo", "mehlkiste_v1", None, 0, (-1.52, 1.80), 0.15, (1, 1, 1), (3000, 1500)),        # linke hintere Ecke
    ("Butterfass_Tripo", "butterfass_v1", None, 0, (-0.25, 1.88), 0.15, (1, 1, 1), (2999, 1300)),      # Rueckwand bei den Vorraeten
    ("Kienspanhalter_Tripo", "kienspanhalter_v1", None, 0, (-0.35, -0.70), 0.15, (1, 1, 1), (2000, 900)),  # am Tisch, neben dem Bankende
)
# Ziele der reduzierten Fassung fuer die ersten vier Teile (Truhe, Tisch, Bank, Kessel)
ZIELE_V1 = {"truhe_v2": (5000, 2500), "tisch_v1": (5000, 2000), "bank_v1": (5000, 1200), "kessel_v1": (6000, 3000)}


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
        bild = bpy.data.images.load(os.path.join(QUELLEN, textur)) if textur else None
        for m in meshes:
            m.name = name if m is w else name + "_Netz"
            for platz in m.material_slots:
                stoff = platz.material
                stoff.name = STOFF_NAME + "_" + datei
                if bild:
                    for k in stoff.node_tree.nodes:
                        if k.type == "TEX_IMAGE": k.image = bild
        aus[name] = w
    return aus
