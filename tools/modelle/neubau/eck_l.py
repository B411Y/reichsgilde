"""L-Eckhaus Mensch (Ziegeldach), Fachwerkhaus, komplett neu mit den eigenen Bauskripten (Auftrag P2).

    blender -b --python eck_l.py -- --lod=0,1,2 --ausgabe=<ordner> [--ohne-ao] [--bilder] [--pruefen] [--textur1=<1024er Albedo>] [--textur2=<512er Albedo>]
    blender -b --python eck_l.py -- --vergleich --ausgabe=<ordner>      (nur den Bestand aus denselben Kameras rendern)
    GPU fuers Backen: Umgebungsvariable REICHSGILDE_CYCLES=OPTIX

Kein Tripo, keine KI. Bausteine des Satzes "mensch_s2" aus tools/modelle/neubau/zeile_module.py (echtes Fachwerk mit Holzlage und
Putzfeldern, Bruchsteinsockel, Fenster, Tuer, Ziegeldach in Lagen, First, Schornstein), unveraendert aus dem Quellordner importiert.

Koordinaten wie im Bestand f_eck_l_ziegel (Blender; glTF/Godot: x, z, -y): Ursprung an der Kreuzungsecke (Hof-Ecke), u = x entlang der
Vorderseite, v = y in die Tiefe (Godot -z). Fluegel A (Tuer, Giebel vorn bei y = 0): x 6,24..14, y 0..14; Fluegel B (Giebel bei x = 0):
x 0..6,24, y 6,30..14. Wie im Bestand misst der Hof (6,24 x 6,30 m) an der DACHKANTE (Traufe) der beiden Hofseiten; die Waende
stehen 0,35 m innen (Bestand: 0,3..0,35 m), die Dachkante aussen liegt auf 0 und 14 m.
"""
import json
import math
import os
import random
import sys
import types

sys.dont_write_bytecode = True      # nichts in den Quellordner schreiben (kein __pycache__)

import bmesh                        # noqa: E402
import bpy                          # noqa: E402
import numpy as np                  # noqa: E402
from mathutils import Vector        # noqa: E402
from mathutils.bvhtree import BVHTree   # noqa: E402

HIER = os.path.dirname(os.path.abspath(__file__))
NEUBAU = HIER
PROJEKT = os.path.abspath(os.path.join(HIER, "..", "..", ".."))      # Repo-Wurzel (tools/modelle/neubau/ -> drei Ebenen hoch)
TEXTUR = os.path.join(PROJEKT, "game", "assets", "texturen", "neubau")
BESTAND = os.path.join(PROJEKT, "game", "assets", "modelle", "gebaeude", "fuellhaus", "f_eck_l_ziegel_lod0.glb")
LOD2_FARBE = os.path.join(HIER, "eck_l_trim_512_lod2farbe.png")     # LOD2-Textur mit zwei einfarbigen Feldern (siehe neu9)
sys.path.insert(0, NEUBAU)
# zeile_module importiert wohnhaus_mensch_s1_g1 (das wiederum Dateien aus tools/modelle/raeume braucht, die der Quellordner nicht
# enthaelt). Beim Import wird davon nichts benutzt: leerer Platzhalter; die Repo-Dateien bleiben unveraendert.
sys.modules["wohnhaus_mensch_s1_g1"] = types.ModuleType("wohnhaus_mensch_s1_g1")
import zeile_module as Z            # noqa: E402

BA = Z.BA

# ── Masse ─────────────────────────────────────────────────────────────────────────────────────────────────────────────
KANTE = 14.0
HOF_U, HOF_V = 6.24, 6.30                     # Hof an der Dachkante (EckPlatzU, EckPlatzV)
OW = 0.35                                     # Wandeinrueckung = Dachueberstand (Bestand: Waende bei 0,3..0,35)
XL, XR, YF, YK, X0, Y0 = HOF_U, KANTE, HOF_V, KANTE, 0.0, 0.0     # Dachkanten (Traufen: x = 6,24 und 14, y = 6,30 und 14; Ortgang x = 0, y = 0)
A_L, A_R, B_F, B_B = XL + OW, XR - OW, YF + OW, YK - OW            # Wandflaechen der Traufwaende
WX0, WY0 = X0 + OW, Y0 + OW                   # Giebelwaende x = 0,35 (B) und y = 0,35 (A)
XA, YB = (XL + XR) / 2, (YF + YK) / 2         # Firste: A bei x = 10,12, B bei y = 10,15
NEIG = 50.0
TA = math.tan(math.radians(NEIG)); COSA = math.cos(math.radians(NEIG))
DICK = 0.12
DDA = DICK / COSA
ZW = 3.4                                      # Unterseite der Deckung an den Waenden des Fluegels A (Erdgeschoss des Satzes mensch_s2)
ZE = ZW + DDA - TA * OW                       # Oberseite der Deckung an der Dachkante (beide Fluegel gleich hoch)
FIRST_OBEN = ZE + TA * (XR - XL) / 2          # Oberseite der Deckung am First
TB = (FIRST_OBEN - ZE) / ((YK - YF) / 2)      # Fluegel B ist 6 cm weniger tief: gleicher First, darum eine Spur steiler (50,2 Grad)
NEIG_B = math.degrees(math.atan(TB)); COSB = math.cos(math.radians(NEIG_B))
DDB = DICK / COSB
ZWB = ZE + TB * OW - DDB                      # Unterseite der Deckung an den Waenden des Fluegels B
FIRST_UNTEN_A = FIRST_OBEN - DDA
FIRST_UNTEN_B = FIRST_OBEN - DDB
EMB = 0.10                                    # Wandoberkante so weit in der Deckung
MODUL = "eck_l_ziegel"
M_WAND, M_DACH, M_FENSTER = "Fuellhaus_eck_l_ziegel", "Dachziegel", "Fenster"


def aktiv(x, y):
    """Oberseite der Deckung bei (x, y) und Fluegel der aktiven Ebene: Satteldach beider Fluegel, aussen Grat, innen Kehle."""
    ar, bb = ZE + TA * (XR - x), ZE + TB * (YK - y)
    al, bf = ZE + TA * (x - XL), ZE + TB * (y - YF)
    m, wm = (al, "A") if al >= bf else (bf, "B")
    z = min(ar, bb, m)
    w = "A" if z == ar else "B" if z == bb else wm
    return z, w


def oben(x, y): return aktiv(x, y)[0]
def unter(x, y):
    z, w = aktiv(x, y)
    return z - (DDA if w == "A" else DDB)


# ── Waende (Fachwerk mit Putzfeldern, Bruchsteinsockel) ───────────────────────────────────────────────────────────────

def stil_setzen(lod):
    Z.stil("mensch_s2")
    Z.S["holzlage"] = None; Z.S["variante"] = None; Z.S["modul_breite"] = None; Z.S["modul_eck"] = False
    Z.S["fachwerk_echt"] = lod == 0     # LOD1: einfaches Fachwerk des Systems (Staender, Riegel, Streben) statt Holzlage mit Figuren
    Z.S["fw_wuerfel"] = random.Random(sum(ord(c) * (i + 3) for i, c in enumerate("mensch_s2" + MODUL)))
    Z.S["fw_stufe"] = 2
    Z.S["ohne_quader"] = True
    if lod >= 1:
        Z.S["og"] = "putz"          # nur damit die offenen Laeden (Satz mensch_s2: Fachwerk-OG) in LOD1 entfallen; geschoss() bekommt "fachwerk" ausdruecklich


def wandliste():
    FA, FZ = Z.fenster_hoehen(0.0, ZW, True)
    fb = 0.4
    fen = lambda s: (s - fb, s + fb, FA, FZ, "fenster")
    tuer = lambda s: (s - 0.48, s + 0.48, 0.0, 2.15, "tuer")
    bA, bB = A_R - A_L, B_B - B_F
    lang = B_B - WY0
    return [
        dict(name="A_vorn", tg=TA, o=(A_L, WY0, 0), eu=(1, 0, 0), innen=(XA, 5, 2), b=bA, z=ZW, giebel=FIRST_UNTEN_A, oeff=[fen(1.35), tuer(bA / 2), fen(bA - 1.35)]),
        dict(name="B_links", tg=TB, o=(WX0, B_B, 0), eu=(0, -1, 0), innen=(3, YB, 2), b=bB, z=ZWB, giebel=FIRST_UNTEN_B, oeff=[fen(1.4), fen(bB - 1.4)]),
        dict(name="A_rechts", o=(A_R, WY0, 0), eu=(0, 1, 0), innen=(XA, 5, 2), b=lang, z=ZW, giebel=None, oeff=[fen(1.7), fen(4.9), fen(8.3), fen(11.6)]),
        dict(name="hinten", o=(A_R, B_B, 0), eu=(-1, 0, 0), innen=(7, 12, 2), b=A_R - WX0, z=ZWB, giebel=None, oeff=[fen(1.7), fen(4.9), fen(9.4), fen(12.0)]),
        dict(name="Hof_A", o=(A_L, B_F, 0), eu=(0, -1, 0), innen=(XA, 3, 2), b=B_F - WY0, z=ZW, giebel=None, oeff=[fen(1.6), fen(4.3)]),
        dict(name="Hof_B", o=(WX0, B_F, 0), eu=(1, 0, 0), innen=(3, YB, 2), b=A_L - WX0, z=ZWB, giebel=None, oeff=[fen(1.6), fen(4.3)]),
    ]


def haus_bauen(lod):
    stil_setzen(lod)
    haus = Z.Teil("haus", BA, saat=77)
    dach = Z.Teil("dach", BA, saat=78)
    a_tuer, a_fenster = [], []
    for w in wandliste():
        eb = Z.Ebene(w["o"], w["eu"], (0, 0, 1), w["innen"])
        b, z_t = w["b"], w["z"]
        gieb = w["giebel"] is not None
        Z.geschoss(haus, eb, b, 0.0, z_t, w["oeff"], "fachwerk", a_tuer, MODUL, sockel=True, hoch=0.0 if gieb else EMB)
        for o in w["oeff"]:
            if o[4] == "fenster": a_fenster.append((eb.p((o[0] + o[1]) / 2, (o[2] + o[3]) / 2, 0.05), eb.n()))
        if gieb:      # Giebeldreieck bis unter die Dachflaeche, Fachwerk in einer Holzlage (wie Z._koerper_giebel)
            first_z = w["giebel"]
            poly = [(0, z_t), (b, z_t), (b, z_t + 0.1), (b / 2, first_z + 0.1), (0, z_t + 0.1)]
            loch = (b / 2 - 0.30, b / 2 + 0.30, z_t + 0.55, z_t + 1.35)
            Z.gefachflaeche(haus, eb, poly, first_z - z_t, [loch], haus.zufall.random())
            if lod == 0:
                Z.giebel_holzlage(haus, eb, b, z_t, first_z, b / 2, loch)
            else:     # einfaches Giebelfachwerk wie Z._koerper_giebel ohne echtes Fachwerk
                n_ = eb.n(); tg = w["tg"]
                kz = z_t + (first_z - z_t) * 0.55
                ks = (first_z - kz) / tg
                for s_ in (loch[0] - Z.BW / 2, loch[1] + Z.BW / 2):
                    ob = first_z - abs(s_ - b / 2) * tg - 0.12
                    if ob > z_t + 0.3: haus.brett("Fachwerk", eb.p(s_, z_t), eb.p(s_, ob), Z.BW, n_, "balken_a", tiefe=0.04)
                haus.brett("Fachwerk", eb.p(b / 2 - ks + 0.08, kz), eb.p(b / 2 + ks - 0.08, kz), Z.RIEGEL, n_, "balken_b", tiefe=0.04)
                Z.fenster(haus, eb, loch, laeden=False)
            a_fenster.append((eb.p(b / 2, z_t + 0.95, 0.05), eb.n()))
    boden_bauen(haus)
    ks = schornstein_bauen(haus)
    dach_bauen(dach, lod == 0)
    return haus, dach, a_tuer, a_fenster, ks


# ── Dach ──────────────────────────────────────────────────────────────────────────────────────────────────────────────

DACHFLAECHEN = {
    # Name: (Grundriss, Fuss (x, y), entlang der Traufe, hangaufwaerts, Neigung (Tangens), Kanten mit Stirn: Traufe und Ortgang)
    "AL": ([(XL, Y0), (XA, Y0), (XA, YB), (XL, YF)], (XL, Y0), (0, 1), (1, 0), "A", (0, 3)),
    "BF": ([(X0, YF), (XL, YF), (XA, YB), (X0, YB)], (X0, YF), (1, 0), (0, 1), "B", (0, 3)),
    "AR": ([(XA, Y0), (XR, Y0), (XR, YK), (XA, YB)], (XR, Y0), (0, 1), (-1, 0), "A", (0, 1)),
    "BB": ([(X0, YB), (XA, YB), (XR, YK), (X0, YK)], (X0, YK), (1, 0), (0, -1), "B", (2, 3)),
}


def dach_bauen(d, detail):
    for name, (grund, fuss, entlang, hang, fl, kanten) in DACHFLAECHEN.items():
        cos_, sin_ = (COSA, math.sin(math.radians(NEIG))) if fl == "A" else (COSB, math.sin(math.radians(NEIG_B)))
        e3 = Vector((entlang[0], entlang[1], 0))
        h3 = Vector((hang[0] * cos_, hang[1] * cos_, sin_))
        f3 = Vector((fuss[0], fuss[1], oben(*fuss)))
        poly = [((Vector((x, y, oben(x, y))) - f3).dot(e3), (Vector((x, y, oben(x, y))) - f3).dot(h3)) for x, y in grund]
        mx = sum(p[0] for p in grund) / 4; my = sum(p[1] for p in grund) / 4
        Z.dachflaeche(d, poly, f3, e3, h3, (mx, my, unter(mx, my) - 1.0), kanten=kanten, karten=False, stirn=False)
    zf = FIRST_OBEN
    sA = (-0.35, 0, -0.35 * TA + 0.1); sA2 = (0.35, 0, -0.35 * TA + 0.1)
    sB = (0, -0.35, -0.35 * TB + 0.1); sB2 = (0, 0.35, -0.35 * TB + 0.1)
    Z.first(d, (XA, Y0, zf), (XA, YB, zf), sA, sA2, (XA, 5, ZW), kappen=(True, True))
    Z.first(d, (X0, YB, zf), (XA, YB, zf), sB, sB2, (5, YB, ZW), kappen=(True, True))
    gv0, gv1, gm = BA["stroh"]
    p0, p1 = Vector((XA, YB)), Vector((XR, YK))
    p1 = p1 - (p1 - p0).normalized() * 0.2     # Gratziegel enden 0,2 m vor der Ecke (sonst stehen die Seiten ueber die Dachkante)
    quer = Vector((-(p1 - p0).y, (p1 - p0).x)).normalized() * 0.14
    kamm = [Vector((p.x, p.y, oben(p.x, p.y) + 0.06)) for p in (p0, p1)]
    raender = []
    unten_g = Vector((XA + 1.5, YB + 1.0, ZW))
    for sg in (1, -1):
        r = [Vector((p.x + quer.x * sg, p.y + quer.y * sg, oben(p.x + quer.x * sg, p.y + quer.y * sg) - 0.02)) for p in (p0, p1)]
        raender.append(r)
        laenge = (kamm[1] - kamm[0]).length
        d.vieleck("Stroh", [r[0], r[1], kamm[1], kamm[0]], [(0.2, gv0 + 0.02), (0.2 + laenge / gm, gv0 + 0.02), (0.2 + laenge / gm, gv0 + 0.06), (0.2, gv0 + 0.06)],
                  weg_von=unten_g)
    d.vieleck("Stroh", [raender[0][1], kamm[1], raender[1][1]], [(0.2, gv0 + 0.02), (0.25, gv0 + 0.06), (0.3, gv0 + 0.02)], weg_von=Vector((XA, YB, kamm[1].z)))
    d.vieleck("Stroh", [raender[0][0], kamm[0], raender[1][0]], [(0.2, gv0 + 0.02), (0.25, gv0 + 0.06), (0.3, gv0 + 0.02)], weg_von=Vector((XR, YK, kamm[0].z)))   # Stirn am Kreuzungsende
    if detail:   # Windbretter an den vier Ortgangkanten (wie Z.koerper_giebel)
        for (x_s, y_s), (x_e, y_e), aussen in (
                ((XL + 0.11, Y0), (XA, Y0), (0, -1)), ((XR - 0.11, Y0), (XA, Y0), (0, -1)),
                ((X0, YF + 0.11), (X0, YB), (-1, 0)), ((X0, YK - 0.11), (X0, YB), (-1, 0))):
            a = Vector((x_s, y_s, oben(x_s, y_s) - DICK - 0.02)) + Vector((aussen[0] * 0.015, aussen[1] * 0.015, 0))
            b = Vector((x_e, y_e, oben(x_e, y_e) - 0.04)) + Vector((aussen[0] * 0.015, aussen[1] * 0.015, 0))
            d.stab("Fachwerk", a, b, 0.03, "balken_c", breite=0.20, oben=(aussen[0], aussen[1], 0), kappen=True)


def boden_bauen(h, fest=None):
    v0, v1, m = BA["bruchstein"]
    vm = (v0 + v1) / 2
    for x0, x1, y0, y1 in ((A_L, A_R, WY0, B_B), (WX0, A_L, B_F, B_B)):
        pts = [Vector((x0, y0, 0)), Vector((x1, y0, 0)), Vector((x1, y1, 0)), Vector((x0, y1, 0))]
        h.vieleck("Bruchstein", pts, [(fest if fest else (x / m, vm)) for x in (x0, x1, x1, x0)], weg_von=((x0 + x1) / 2, (y0 + y1) / 2, -1.0))


def schornstein_bauen(h):
    y_k = 8.4
    z_oben = FIRST_OBEN + 0.9
    z_u = FIRST_UNTEN_A - 0.6
    Z.schornstein(h, XA, y_k, z_u, z_oben)
    b = 0.55
    v0, v1, m = BA["bruchstein"]; vm = (v0 + v1) / 2
    h.vieleck("Bruchstein", [Vector((XA - b / 2, y_k - b / 2, z_u)), Vector((XA + b / 2, y_k - b / 2, z_u)), Vector((XA + b / 2, y_k + b / 2, z_u)), Vector((XA - b / 2, y_k + b / 2, z_u))],
              [(0.0, vm), (b / m, vm), (b / m, vm), (0.0, vm)], weg_von=(XA, y_k, z_u + 1.0))   # Boden des Schlots (nur von innen sichtbar)
    return Vector((XA, y_k, z_oben))


def haus_lod2():
    """LOD 2 (rund 30 Dreiecke): Wandkoerper mit Giebeldreiecken, vier Dachflaechen, Boden; die Textur liegt als flache Linie in der Bandmitte."""
    Z.stil("mensch_s2")
    haus = Z.Teil("haus", BA, saat=77)
    dach = Z.Teil("dach", BA, saat=78)
    v0, v1, m = BA["bruchstein"]; vm = (v0 + v1) / 2
    # LOD2-Wandfarbe (Pruefung 08.12.2026): die Wand liest einen Verlauf im Trim-Atlas von Putz (v 0,665) bis Holz/Putz (v 0,795), Mittel nahe LOD0/LOD1
    # neu9: ruhige Flaechen. Die LOD2-Textur (--textur2, verkleinerte Kopie des Trim-Atlas) traegt links unten zwei einfarbige Felder zu 64 x 64 Pixeln:
    # Wandmittel von LOD0 (Feld bei u 0,0625, v 0,9375) und Dachmittel von LOD0 (Feld bei u 0,1875, v 0,9375). Alle UV der LOD2-Flaechen zeigen auf die Feldmitte.
    wand_uv, dach_uv = (32 / 512, 480 / 512), (96 / 512, 480 / 512)
    d0, d1, dm = BA["stroh_franse"]; dmid = (d0 + d1) / 2
    innen = Vector((XA, 6.0, 1.0))
    zA, zB = ZW + DDA, ZWB + DDB          # Wandoberkante = Oberseite der Deckung an der Wand (LOD2 hat keine Dicke: die Wand schliesst an die Dachflaeche)
    ecken = [(A_L, WY0, zA), (A_R, WY0, zA), (A_R, B_B, zA), (WX0, B_B, zB), (WX0, B_F, zB), (A_L, B_F, zB)]
    innen_je = [Vector((XA, 5, 2)), Vector((XA, 5, 2)), Vector((7, 12, 2)), Vector((3, YB, 2)), Vector((3, YB, 2)), Vector((XA, 3, 2))]
    for a, b, innen in zip(ecken, ecken[1:] + ecken[:1], innen_je):
        s = math.hypot(b[0] - a[0], b[1] - a[1])
        haus.vieleck("Bruchstein", [(a[0], a[1], 0.0), (b[0], b[1], 0.0), (b[0], b[1], b[2]), (a[0], a[1], a[2])],
                     [wand_uv] * 4, weg_von=innen)
    haus.vieleck("Bruchstein", [(A_L, WY0, zA), (A_R, WY0, zA), (XA, WY0, FIRST_OBEN)], [wand_uv] * 3, weg_von=innen_je[0])
    haus.vieleck("Bruchstein", [(WX0, B_B, zB), (WX0, B_F, zB), (WX0, YB, FIRST_OBEN)], [wand_uv] * 3, weg_von=innen_je[3])
    for name, (grund, fuss, entlang, hang, fl, kanten) in DACHFLAECHEN.items():
        pts = [(x, y, oben(x, y)) for x, y in grund]
        mx = sum(p[0] for p in grund) / 4; my = sum(p[1] for p in grund) / 4
        dach.vieleck("Stroh", pts, [dach_uv] * 4, weg_von=(mx, my, unter(mx, my) - 1.0))
    boden_bauen(haus, wand_uv)
    return haus, dach


# ── Material, Netz, UV2, AO, Export ────────────────────────────────────────────────────────────────────────────────────

def stoffe_anlegen(textur):
    bild = bpy.data.images.load(textur, check_existing=True)
    def mit_trim(name, rauheit):
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        b = m.node_tree.nodes["Principled BSDF"]
        b.inputs["Roughness"].default_value = rauheit
        b.inputs["Metallic"].default_value = 0.0
        t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = bild; t.name = "Trim"
        m.node_tree.links.new(t.outputs["Color"], b.inputs["Base Color"])
        m.use_backface_culling = False
        return m
    fen = bpy.data.materials.new(M_FENSTER)
    fen.use_nodes = True
    b = fen.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (0.09, 0.11, 0.14, 1.0)
    b.inputs["Roughness"].default_value = 0.2
    fen.use_backface_culling = False
    return {M_WAND: mit_trim(M_WAND, 0.92), M_DACH: mit_trim(M_DACH, 0.90), M_FENSTER: fen}


ABB_HAUS = {"Bruchstein": M_WAND, "Lehmputz": M_WAND, "Fachwerk": M_WAND, "Stroh": M_WAND, "Strohkante": M_WAND, "Fenster": M_FENSTER}
ABB_DACH = {"Bruchstein": M_DACH, "Lehmputz": M_DACH, "Fachwerk": M_DACH, "Stroh": M_DACH, "Strohkante": M_DACH, "Fenster": M_FENSTER}


def netz_bauen(name, teile, mats):
    ecken, flaechen, uvs, plaetze, namen = [], [], [], [], []
    for teil, abb in teile:
        for pts, uv, stoff, farbe, weich in teil.flaechen:
            mn = abb[stoff]
            if mn not in namen: namen.append(mn)
            start = len(ecken)
            ecken.extend(tuple(p) for p in pts)
            flaechen.append(tuple(range(start, start + len(pts))))
            uvs.extend(uv); plaetze.append(namen.index(mn))
    netz = bpy.data.meshes.new(name)
    netz.from_pydata(ecken, [], flaechen)
    for n in namen: netz.materials.append(mats[n])
    netz.polygons.foreach_set("material_index", plaetze)
    netz.polygons.foreach_set("use_smooth", [False] * len(flaechen))
    kanal = netz.uv_layers.new(name="UVMap")
    for i, (u, v) in enumerate(uvs): kanal.data[i].uv = (u, 1.0 - v)
    netz.update()
    obj = bpy.data.objects.new(name, netz)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def verschmelzen(obj):
    bm = bmesh.new(); bm.from_mesh(obj.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0005)
    bm.to_mesh(obj.data); bm.free()


def cycles_geraet():
    art = os.environ.get("REICHSGILDE_CYCLES", "").upper()
    if art not in ("CUDA", "OPTIX"): return "CPU"
    try:
        ein = bpy.context.preferences.addons["cycles"].preferences
        ein.compute_device_type = art
        ein.get_devices()
        karten = [g for g in ein.devices if g.type == art]
        for g in ein.devices: g.use = g.type == art
        if karten:
            print(f"BACKEN mit {art}: {', '.join(g.name for g in karten)}")
            return "GPU"
    except Exception as fehler:                                            # noqa: BLE001
        print(f"BACKEN {art} nicht verfuegbar ({fehler})")
    print("BACKEN mit der CPU")
    return "CPU"


UEBERABTASTUNG = 4


def abdeckung(obj, zelle):
    maske = np.zeros((zelle, zelle), dtype=bool)
    uv2 = obj.data.uv_layers["UV2"]
    for p in obj.data.polygons:
        pts = [uv2.data[i].uv * zelle for i in p.loop_indices]
        for k in range(1, len(pts) - 1):
            a, b, c = pts[0], pts[k], pts[k + 1]
            x0, x1 = max(int(min(a.x, b.x, c.x)) - 1, 0), min(int(max(a.x, b.x, c.x)) + 2, zelle)
            y0, y1 = max(int(min(a.y, b.y, c.y)) - 1, 0), min(int(max(a.y, b.y, c.y)) + 2, zelle)
            if x0 >= x1 or y0 >= y1: continue
            xx, yy = np.meshgrid(np.arange(x0, x1) + 0.5, np.arange(y0, y1) + 0.5)
            k1 = (b.x - a.x) * (yy - a.y) - (b.y - a.y) * (xx - a.x)
            k2 = (c.x - b.x) * (yy - b.y) - (c.y - b.y) * (xx - b.x)
            k3 = (a.x - c.x) * (yy - c.y) - (a.y - c.y) * (xx - c.x)
            drin = ((k1 >= 0) & (k2 >= 0) & (k3 >= 0)) | ((k1 <= 0) & (k2 <= 0) & (k3 <= 0))
            maske[y0:y1, x0:x1] |= drin
    return maske


def uv2_und_ao(obj, boden, ao_pfad, kante, mit_ao=True, samples=96):
    """UV2 (Smart UV Project, Inselrand 0,003, das ganze Bild gehoert diesem einen Modell) und gebackene Verdeckung (Cycles) dorthin.
    Wie g1.uv2_und_ao (Repo), nur fuer ein Einzelmodell ohne Atlas."""
    zelle = kante
    verschmelzen(obj)
    uv2 = obj.data.uv_layers.new(name="UV2")
    obj.data.uv_layers.active = uv2
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.003, area_weight=0.0, correct_aspect=True, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    rand = 3.0 / zelle
    for d in obj.data.uv_layers["UV2"].data:
        d.uv = (rand + d.uv[0] * (1 - 2 * rand), rand + d.uv[1] * (1 - 2 * rand))
    if mit_ao:
        fein = zelle * UEBERABTASTUNG
        bild = bpy.data.images.new("AO-Zelle", fein, fein, alpha=False)
        bild.colorspace_settings.name = "Non-Color"
        bild.generated_color = (1, 1, 1, 1)
        szene = bpy.context.scene
        szene.render.engine = "CYCLES"
        szene.cycles.device = cycles_geraet()
        szene.cycles.samples = samples
        szene.render.bake.margin = 0
        szene.render.bake.use_clear = False
        if szene.world is None: szene.world = bpy.data.worlds.new("Welt")
        szene.world.light_settings.distance = 1.1
        for o in bpy.data.objects: o.hide_render = o not in (obj, boden)
        for m in obj.data.materials:
            kn = m.node_tree.nodes
            ziel = kn.get("AO-Ziel") or kn.new("ShaderNodeTexImage")
            ziel.name = "AO-Ziel"; ziel.image = bild
            kn.active = ziel
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.bake(type="AO", uv_layer="UV2")
        feld = np.empty(fein * fein * 4, dtype=np.float32); bild.pixels.foreach_get(feld)
        f_grau = feld.reshape(fein, fein, 4)[..., 0]
        f_drin = abdeckung(obj, fein)
        u = UEBERABTASTUNG
        zahl_f = f_drin.reshape(zelle, u, zelle, u).sum(axis=(1, 3))
        grau = (f_grau * f_drin).reshape(zelle, u, zelle, u).sum(axis=(1, 3)) / np.maximum(zahl_f, 1)
        drin = zahl_f > 0
        def nachbarn(feld_, maske_):
            summe, zahl = feld_ * maske_, maske_.astype(np.float32)
            for ax, s in ((0, 1), (0, -1), (1, 1), (1, -1)):
                summe = summe + np.roll(feld_ * maske_, s, ax); zahl = zahl + np.roll(maske_, s, ax)
            return summe, zahl
        summe, zahl = nachbarn(grau, drin)
        grau = np.where(drin, summe / np.maximum(zahl, 1), grau)
        gefuellt = drin.copy()
        for _ in range(6):
            summe, zahl = nachbarn(grau, gefuellt)
            neu = ~gefuellt & (zahl > 0)
            grau = np.where(neu, summe / np.maximum(zahl, 1), grau); gefuellt |= neu
        grau = np.clip(np.where(gefuellt, grau, 1.0), 0, 1)
        ganz = np.ones((kante, kante, 4), dtype=np.float32)
        ganz[..., :3] = grau[..., None]
        atlas = bpy.data.images.new("AO-Atlas", kante, kante, alpha=False)
        atlas.colorspace_settings.name = "Non-Color"
        atlas.pixels.foreach_set(ganz.ravel())
        os.makedirs(os.path.dirname(ao_pfad), exist_ok=True)
        atlas.filepath_raw = ao_pfad; atlas.file_format = "PNG"; atlas.save()
        print("AO geschrieben", ao_pfad, "min/mittel", float(grau.min()), float(grau.mean()))
        for m in obj.data.materials:
            kn = m.node_tree.nodes
            if kn.get("AO-Ziel"): kn.remove(kn["AO-Ziel"])
            if kn.get("Trim"): kn.active = kn["Trim"]
    obj.data.uv_layers.active = obj.data.uv_layers["UVMap"]
    for o in bpy.data.objects: o.hide_render = False


def anker_anlegen(name, ort, normale=None):
    e = bpy.data.objects.new(name, None)
    e.location = ort
    if normale is not None: e.rotation_euler = (0, 0, math.atan2(-normale.x, normale.y))   # -Z im Spiel zeigt aus dem Haus (wie Z.main)
    bpy.context.scene.collection.objects.link(e)
    return e


def exportiere(objekte, datei):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objekte: o.select_set(True)
    os.makedirs(os.path.dirname(datei), exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=datei, export_format="GLB", use_selection=True, export_yup=True, export_apply=True,
                              export_texcoords=True, export_normals=True, export_vertex_color="NONE", export_all_vertex_colors=False,
                              export_image_format="AUTO", export_materials="EXPORT", export_extras=True, export_cameras=False, export_lights=False)
    print("geschrieben", datei, os.path.getsize(datei), "Bytes")


# ── Pruefungen ────────────────────────────────────────────────────────────────────────────────────────────────────────

def randkanten_pruefen(obj):
    """Offene Kanten (nur eine Flaeche, nach dem Verschmelzen mit 0,5 mm): 'anliegend' (Mitte bis 2 mm an einer anderen Flaeche), 'eingebettet'
    (Mitte im Inneren eines geschlossenen Volumens: Strahl nach oben und unten trifft jeweils eine Rueckseite), sonst 'frei'."""
    bm = bmesh.new(); bm.from_mesh(obj.data)
    bm.edges.ensure_lookup_table(); bm.faces.ensure_lookup_table()
    tri = bm.copy(); bmesh.ops.triangulate(tri, faces=tri.faces[:]); tri.faces.ensure_lookup_table()
    baum = BVHTree.FromBMesh(tri)
    rand = [e for e in bm.edges if len(e.link_faces) == 1]
    mehr = [e for e in bm.edges if len(e.link_faces) > 2]
    zahlen = {"kanten": len(bm.edges), "rand_roh": len(rand), "nicht_manifold_mehr_als_2": len(mehr)}
    anl = emb = 0
    frei = []
    mats = obj.data.materials
    for e in rand:
        a, b = e.verts[0].co, e.verts[1].co
        if (a - b).length < 0.004: anl += 1; continue
        m = (a + b) / 2
        fremd = False
        for _, _, idx, _ in baum.find_nearest_range(m, 0.002):
            cos_ = [v.co for v in tri.faces[idx].verts]
            if a in cos_ and b in cos_: continue
            fremd = True; break
        if fremd: anl += 1; continue
        innen = True
        for richtung in (Vector((0, 0, 1)), Vector((0, 0, -1))):
            hit = baum.ray_cast(m + richtung * 0.003, richtung, 50.0)
            if hit[0] is None or hit[1].dot(richtung) <= 0: innen = False; break
        if innen: emb += 1; continue
        frei.append((m.copy(), (a - b).length, mats[e.link_faces[0].material_index].name))
    kat = {"am_boden_z0": sum(1 for p, l, mn in frei if p.z < 0.01), "dach": sum(1 for p, l, mn in frei if mn == M_DACH),
           "wand_oeffnungen_und_holz": sum(1 for p, l, mn in frei if p.z >= 0.01 and mn != M_DACH)}
    zahlen.update(anliegend=anl, eingebettet=emb, frei=len(frei), frei_kategorien=kat)
    bm.free(); tri.free()
    return zahlen, frei


def strahlenpruefung(obj, schritt=0.15):
    """(1) Durchblick: Strahlen aus vielen Richtungen (Azimut 15 Grad, Hoehenwinkel 0, 20, 40, 60, 85 Grad von oben) auf Punkte im Inneren;
    kommt ein Strahl ohne Treffer an, geht er durch die Huelle. (2) Rueckseiten: Rasterstrahlen von aussen (waagerecht und wie die
    Spielkamera); ist das erste getroffene Dreieck eine Rueckseite, sieht man in ein Bauteil hinein."""
    bm = bmesh.new(); bm.from_mesh(obj.data)
    bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.faces.ensure_lookup_table()
    baum = BVHTree.FromBMesh(bm)
    ziele = []
    for x in np.arange(0.8371, 13.3, 0.7):
        for y in np.arange(0.8273, 13.3, 0.7):
            if x < A_L + 0.3 and y < B_F + 0.3: continue
            for z in (0.5, 1.5, 2.6):
                ziele.append(Vector((x, y, z)))
    richtungen = []
    for az in range(0, 360, 15):
        for el in (0, 20, 40, 60, 85):
            a, e = math.radians(az), math.radians(el)
            richtungen.append(Vector((math.cos(a) * math.cos(e), math.sin(a) * math.cos(e), -math.sin(e))))
    leck = []
    for p in ziele:
        for r in richtungen:
            if baum.ray_cast(p - r * 60.0, r, 60.0 - 0.001)[0] is None: leck.append((p.copy(), r.copy()))
    mitte = Vector((7.0, 7.0, 4.0))
    rueck, gesamt = [], 0
    for az in range(0, 360, 30):
        for el in (0, 25, 40):
            a, e = math.radians(az), math.radians(el)
            r = Vector((-math.cos(a) * math.cos(e), -math.sin(a) * math.cos(e), -math.sin(e)))
            quer = Vector((-r.y, r.x, 0)).normalized()
            hoch = quer.cross(r).normalized()
            for u in np.arange(-11 + 0.0371, 11, schritt):
                for v in np.arange(-9 + 0.0273, 9, schritt):
                    hit = baum.ray_cast(mitte - r * 40.0 + quer * u + hoch * v, r, 100.0)
                    if hit[0] is None: continue
                    gesamt += 1
                    if hit[1].dot(r) > 1e-6: rueck.append((hit[0].copy(), az, el))
    bm.free()
    return leck, rueck, gesamt


def masse_messen(obj):
    me = obj.data
    nm = [m.name for m in me.materials]
    wand_mat, dach_mat = nm.index(M_WAND), nm.index(M_DACH)
    ebenen = {}
    for p in me.polygons:
        if p.material_index != wand_mat or p.area < 0.3 or abs(p.normal.z) > 0.01: continue
        n = p.normal
        achse = "x" if abs(n.x) > 0.99 else "y" if abs(n.y) > 0.99 else None
        if achse is None: continue
        c = round(p.center.x if achse == "x" else p.center.y, 2)
        vorz = "+" if (n.x if achse == "x" else n.y) > 0 else "-"
        ebenen[f"{achse}{vorz} {c}"] = ebenen.get(f"{achse}{vorz} {c}", 0.0) + p.area
    neig = {}
    dv = [me.vertices[v].co for p in me.polygons if p.material_index == dach_mat for v in p.vertices]
    for p in me.polygons:
        if p.material_index == dach_mat and p.area > 1.0 and p.normal.z > 0.1:
            w = round(math.degrees(math.acos(max(-1, min(1, p.normal.z)))), 2)
            neig[w] = neig.get(w, 0.0) + p.area
    # Hof an der Dachkante: kleinste x der Dachflaechen im Fluegel A (y < 5) und kleinste y der Dachflaechen im Fluegel B (x < 5), ohne Ortgang
    hof_x = min(v.x for v in dv if v.y < 6.0 and v.x > 3.0)
    hof_y = min(v.y for v in dv if v.x < 6.0 and v.y > 3.0)
    xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; zs = [v.co.z for v in me.vertices]
    schlot = max(v.co.z for v in me.vertices)
    first = max(v.z for v in dv)
    return {"wandebenen_flaeche_m2": {k: round(a, 1) for k, a in sorted(ebenen.items(), key=lambda kv: -kv[1])[:16]},
            "neigung_grad_flaeche_m2": {str(k): round(v, 1) for k, v in sorted(neig.items())},
            "hof_dachkante_x": round(hof_x, 3), "hof_dachkante_y": round(hof_y, 3),
            "bbox_min": [round(min(xs), 3), round(min(ys), 3), round(min(zs), 3)], "bbox_max": [round(max(xs), 3), round(max(ys), 3), round(max(zs), 3)],
            "z_max_dach_ohne_schlot": round(first, 3), "z_max_gesamt": round(schlot, 3)}


# ── Kontrollbilder ────────────────────────────────────────────────────────────────────────────────────────────────────

def bilder_rendern(ordner, praefix, nur_fern=False):
    szene = bpy.context.scene
    if szene.world is None: szene.world = bpy.data.worlds.new("Welt")
    szene.world.use_nodes = True
    szene.world.node_tree.nodes["Background"].inputs[0].default_value = (0.62, 0.66, 0.72, 1)
    szene.world.node_tree.nodes["Background"].inputs[1].default_value = 0.9
    if bpy.data.objects.get("Sonne") is None:
        sonne = bpy.data.objects.new("Sonne", bpy.data.lights.new("Sonne", "SUN"))
        sonne.data.energy = 3.2; sonne.rotation_euler = (math.radians(52), 0, math.radians(-35))
        szene.collection.objects.link(sonne)
    if bpy.data.objects.get("Kontrollboden") is None:
        bpy.ops.mesh.primitive_plane_add(size=80, location=(7, 7, -0.01))
        bo = bpy.context.active_object; bo.name = "Kontrollboden"
        m = bpy.data.materials.new("Kontrollboden"); m.use_nodes = True
        m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.33, 0.30, 0.24, 1)
        bo.data.materials.append(m)
    kam = bpy.data.objects.get("Kontrollkamera")
    if kam is None:
        kam = bpy.data.objects.new("Kontrollkamera", bpy.data.cameras.new("Kontrollkamera"))
        szene.collection.objects.link(kam)
    szene.camera = kam
    szene.render.engine = "CYCLES"; szene.cycles.device = cycles_geraet(); szene.cycles.samples = 32
    szene.render.resolution_x, szene.render.resolution_y = 1280, 960
    szene.render.image_settings.file_format = "JPEG"
    kam.data.lens = 35
    ziele = [
        ("vorn_suedwest", (-10, -20, 11), (7, 6, 3.5)),
        ("ost", (30, 7, 12), (7, 7, 3.5)),
        ("hinten_nordost", (24, 26, 12), (7, 7, 3.5)),
        ("west", (-22, 12, 9), (6, 9, 3.5)),
        ("hof_blick", (-4.5, -4.5, 6.5), (7, 7, 2.5)),
        ("dach_von_oben", (7, -8, 30), (7, 7, 5)),
    ]
    if nur_fern:   # ein Blick aus der Ferne (wie von der Spielkamera weit weg), fuer den Vergleich LOD0 gegen LOD2
        ziele = [("fern", (-45, -55, 40), (7, 7, 3.5))]
        kam.data.lens = 50
    os.makedirs(ordner, exist_ok=True)
    for name, auge, ziel in ziele:
        kam.location = auge
        kam.rotation_euler = (Vector(ziel) - Vector(auge)).to_track_quat("-Z", "Y").to_euler()
        szene.render.filepath = os.path.join(ordner, f"{praefix}_{name}.jpg")
        bpy.ops.render.render(write_still=True)


# ── Ablauf ────────────────────────────────────────────────────────────────────────────────────────────────────────────

def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    opt = dict((a[2:].split("=", 1) + ["1"])[:2] for a in args if a.startswith("--"))
    ausgabe = opt.get("ausgabe") or os.path.join(PROJEKT, "zwischen", "lauf_unbenannt")   # Ausgabe: <ausgabe>/glb, <ausgabe>/ao
    lods = [int(x) for x in opt.get("lod", "0,1,2").split(",")]
    mit_ao = "ohne-ao" not in opt
    bericht = {}
    if "vergleich" in opt:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.context.preferences.filepaths.save_version = 0
        bpy.ops.import_scene.gltf(filepath=BESTAND)
        bilder_rendern(os.path.join(ausgabe, "bilder"), "bestand")
        return
    voll = os.path.join(TEXTUR, "trim_s2_albedo.png")
    texturen = {0: voll, 1: opt.get("textur1") or voll, 2: opt.get("textur2") or LOD2_FARBE}
    for lod in lods:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.context.preferences.filepaths.save_version = 0
        if bpy.context.scene.world is None: bpy.context.scene.world = bpy.data.worlds.new("Welt")
        mats = stoffe_anlegen(texturen[lod])
        name = f"f_eck_l_ziegel_lod{lod}"
        anker = []
        if lod == 2:
            haus, dach = haus_lod2()
        else:
            haus, dach, a_tuer, a_fenster, ks = haus_bauen(lod)
            if lod == 0:   # Anker nur an der Stufe 0 (wie im Bestand: dort tragen sie Tuer, Fenster, Dach, Schlot)
                anker.append(("Anker_Dach1", Vector((9.4, 3.3, oben(9.4, 3.3) + 0.02)), None))
                anker.append(("Anker_Dach2", Vector((3.35, 9.2, oben(3.35, 9.2) + 0.02)), None))
                for i, (ort, n) in enumerate(a_fenster, 1): anker.append((f"Anker_Fenster{i}", ort, n))
                anker.append(("Anker_Schornstein", ks, None))
                for nm, ort, n in a_tuer:
                    anker.append(("Anker_Tuer", Vector((ort.x + n.x * 0.2, ort.y + n.y * 0.2, 0.02)), n))   # Bestand: 0,2 m vor der Wand
                    anker.append((nm, ort, n))
        print(f"LOD{lod}: Flaechen-Dreiecke vor dem Verschmelzen: {haus.dreiecke() + dach.dreiecke()}")
        obj = netz_bauen(name, [(haus, ABB_HAUS), (dach, ABB_DACH)], mats)
        bpy.ops.mesh.primitive_plane_add(size=60, location=(0, 0, 0))
        boden = bpy.context.active_object; boden.name = "Kontrollboden"
        bm_ = bpy.data.materials.new("Kontrollboden"); bm_.use_nodes = True
        boden.data.materials.append(bm_)
        kante = {0: 1024, 1: 1024, 2: 512}[lod]
        uv2_und_ao(obj, boden, os.path.join(ausgabe, "ao", f"{name}_ao.png"), kante, mit_ao=mit_ao)
        if "pruefen" in opt:
            roh, frei = randkanten_pruefen(obj)
            leck, rueck, gesamt = strahlenpruefung(obj)
            r2 = lambda v: [round(x, 3) for x in v]
            bericht[f"lod{lod}"] = {"randkanten": roh, "freie_kanten_beispiele": [(r2(p), round(l, 3), mn) for p, l, mn in frei[:60]],
                                    "durchblick_strahlen": len(leck), "durchblick_beispiele": [(r2(p), r2(r)) for p, r in leck[:10]],
                                    "rueckseiten_treffer": len(rueck), "rueckseiten_beispiele": [(r2(p), az, el) for p, az, el in rueck[:20]],
                                    "raster_treffer": gesamt, "masse": masse_messen(obj)}
            print("PRUEFUNG", json.dumps(bericht[f"lod{lod}"], ensure_ascii=False)[:5000])
        objekte = [obj] + [anker_anlegen(n_, o_, nn_) for n_, o_, nn_ in anker]
        bpy.data.objects.remove(boden, do_unlink=True)
        exportiere(objekte, os.path.join(ausgabe, "glb", f"{name}.glb"))
        if "bilder" in opt and lod == 0 and "nur-fern" not in opt:
            for o in objekte[1:]: o.hide_render = True
            bilder_rendern(os.path.join(ausgabe, "bilder"), "neu")
        if "bilder" in opt and lod in (0, 2):
            for o in objekte[1:]: o.hide_render = True
            bilder_rendern(os.path.join(ausgabe, "bilder"), f"neu_lod{lod}", nur_fern=True)
    if bericht:
        os.makedirs(ausgabe, exist_ok=True)
        with open(os.path.join(ausgabe, "pruefung_roh.json"), "w", encoding="utf-8") as f:
            json.dump(bericht, f, ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()
