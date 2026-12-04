"""Hofanlage des Stadthofs (Halbling, Stufe 5): Torhaus mit Rundbogen-Durchfahrt, Backsteinmauer, Hof mit Brunnen und Gemuesebeeten, Scheune, Hintergarten.


Wird von wohnhaus_halbling_s45.py (bau_huelle, Stufe 5) nach dem Haupthaus aufgerufen und haengt seine Flaechen an dieselben Teile Haus und Dach
(ein Stoff = ein Primitiv, keine neuen Stoffe). Masse: wohnhaus_halbling_s45_masse.STUFEN[5]. Muster: wohnhaus_mensch_s5_hof.py (unveraendert).
Die Scheune hat ein Dach aus Holzschindeln (Band „planken“): das Blatt trim_s3_halbling hat kein Stroh.
"""
import math

from mathutils import Vector

import wohnhaus_s45_teile as TL
import wohnhaus_halbling_s45_teile as HT
from wohnhaus_s45_teile import Wand, Fenster, WERK, ROH, STEIN, HOLZ, WERK_LAGE


def torhaus(H):
    S = H.S["torbau"]
    h, d = H.h, H.d
    zt = S["traufe"]
    x0, x1, y0, y1 = S["x0"], S["x1"], S["y0"], S["y1"]
    b = x1 - x0
    wv = Wand((x0, y0), (1, 0), b, (0, -1))
    wh = Wand((x0, y1), (1, 0), b, (0, 1))
    wr = Wand((x0, y0), (0, 1), y1 - y0, (-1, 0))     # freie (linke) Wand; rechts stoesst das Haupthaus an
    sm = b / 2
    licht, zk = S["durchfahrt"], S["kaempfer"]
    r = licht / 2
    zb = 0.02                      # Boden der Durchfahrt knapp ueber dem Gelaende (ein Boden in z = 0 backt schwarz)
    loch = (sm - r, sm + r, zb, zk + r)
    sockel = H.S["sockel"]
    for w in (wv, wh):
        TL.steinwand(h, w, -0.10, sockel, [loch], band=WERK, kurs=WERK_LAGE, laibung=False)
        TL.steinwand(h, w, sockel, zt, [loch], band=ROH, kurs=None, laibung=False)
        TL.portal_rundbogen(h, w, sm, licht, zb, zk, band=WERK, stufen=0, mit_tuer=False)
        TL.gesims(h, w, -0.06, w.breite + 0.06, zt - 0.14, zt, vor=0.10)
    TL.tunnel(h, wv, sm, licht, zb, zk, y1 - y0 - wv.tiefe, band=ROH, boden_band=ROH)
    TL.steinwand(h, wr, -0.10, sockel, [], band=WERK, kurs=WERK_LAGE, laibung=False)
    TL.steinwand(h, wr, sockel, zt, [], band=ROH, kurs=None, laibung=False)
    z, i = sockel, 0                                  # Eckquader an der Strassenecke (links, freie Seite)
    while z < zt - 0.3:
        zn = min(z + WERK_LAGE, zt - 0.2)
        a, c = (0.0, 0.62) if i % 2 == 0 else (0.0, 0.30)
        TL.wkasten(h, wv, a, c, 0.0, 0.04, z + 0.01, zn - 0.01, WERK, laengs="x")
        z, i = zn, i + 1
    # Giebel: kleiner Rundgiebel (3 Stufen) mit Ochsenauge vorn, hinten schlicht
    hw = b / 2
    n, zh = 3, 0.90
    first = zt + hw * H.neigung_tor
    br = [hw] + [min(hw, max((first + 0.15 - (zt + k * zh)) / H.neigung_tor, 0.0) + 0.30) for k in range(1, n)]
    HT.rundgiebel(h, wv, sm, zt, n, zh, br, 0.30, band=ROH, fenster=[], ohne_fuss_seite=(False, False), r_kappe=0.13)
    HT.ochsenauge(h, H.sch, wv, sm, zt + (n - 1) * zh + zh / 2, r=0.22, ring=0.08)
    TL.treppengiebel(h, wh, sm, zt, n, zh, br, 0.30, band=ROH, fenster=[], fialen=False, ohne_fuss_seite=(False, False))
    # Dach: Satteldach, First entlang y; rechts an das Haupthaus gelehnt (kein Ueberstand)
    T = lambda a, bb, z: Vector((bb, a, z))
    HT.dach_band("stroh_franse")
    TL.sattel_dach(d, T, y0 + 0.28, y1 - 0.28, x0, x1, zt, H.neigung_tor, ueber=(0.38, 0.0), ortgang=(0.0, 0.0), ortgang_brett=(False, False), stirn_ende=(True, True),
                   weg=Vector(((x0 + x1) / 2, (y0 + y1) / 2, zt - 4)))
    H.leer_extra = getattr(H, "leer_extra", []) + [(wv, sm - r, sm + r, 0.0, 0.0, (0.55, 1.2, 1.85, 2.5))]
    H.geruest_extra = getattr(H, "geruest_extra", []) + [(x0, x1, y0, zt + 0.5)]


def mauern(H):
    S, h = H.S["mauer"], H.h
    x0, x1, y, hoch, dicke = S["x0"], S["x1"], S["y"], S["hoehe"], S["dicke"]
    w = Wand((x0, y), (1, 0), x1 - x0, (0, -1))
    TL.mauer(h, w, -0.10, hoch, 0.0, w.breite, band=ROH, pfeiler=2.0, dicke=dicke)
    sc = H.S["scheune"]
    wr = Wand((x0, y + dicke), (0, 1), sc["y0"] - y - dicke, (-1, 0))     # linke Hofmauer entlang der Grundstuecksgrenze
    TL.mauer(h, wr, -0.10, 1.5, 0.0, wr.breite, band=ROH, pfeiler=3.0, dicke=0.35, enden=(False, True))      # niedriger als die Strassenmauer (keine deckungsgleichen Deckplatten am Eck)


def beet(h, x0, y0, x1, y1, hoehe=0.30):
    """Gemuesebeet: niedriger Backsteinkasten, Erde (dunkles Holzband) knapp unter dem Rand."""
    h.kasten(STEIN, (x0, y0, 0.0), (x1, y1, hoehe), ROH, ohne=("-z", "+z"), laengs="x")
    h.rechteck(HOLZ, (x0 + 0.02, y0 + 0.02, hoehe - 0.05), (1, 0, 0), (0, 1, 0), x1 - x0 - 0.04, y1 - y0 - 0.04, "balken_c", zu=(0, 0, 99))


def hof(H):
    h = H.h
    S = H.S
    t, m, sc = S["torbau"], S["mauer"], S["scheune"]
    beete = [(-7.2, 0.4, -6.0, 1.7), (-5.7, 0.4, -4.5, 1.7), (-4.2, 0.4, -3.0, 1.7)]
    bx, by = S["brunnen"]
    for (xa, ya, xb, yb) in ((m["x0"] + 0.7, S["y0"] + 0.8, t["x0"] - 0.3 + 0.3, sc["y0"] - 0.3), (t["x0"] + 0.3, t["y1"] + 0.3, S["x0"] - 0.2, sc["y0"] - 0.3)):
        nx, ny = int((xb - xa) / 0.86), int((yb - ya) / 0.86)
        for i in range(nx):
            for j in range(ny):
                cx, cy = xa + (i + 0.5) * 0.86, ya + (j + 0.5) * 0.86
                if abs(cx - bx) < 0.85 and abs(cy - by) < 0.85: continue
                if any(b0 - 0.45 < cx < b2 + 0.45 and b1 - 0.45 < cy < b3 + 0.45 for b0, b1, b2, b3 in beete): continue
                h.kasten(STEIN, (xa + i * 0.86, ya + j * 0.86, 0.03), (xa + i * 0.86 + 0.80, ya + j * 0.86 + 0.80, 0.07), ROH, ohne=("-z",), laengs="x")
    for b_ in beete: beet(h, *b_)
    # Hintergarten hinter dem Haupthaus: Mauer 1,8 m mit Pfeilern und Beete
    wg = Wand((S["x0"] - 0.3, 6.7), (1, 0), 7.1, (0, 1))
    TL.mauer(h, wg, -0.10, 1.8, 0.0, wg.breite, band=ROH, pfeiler=2.4, dicke=0.35)
    for (a, b) in ((S["x0"] + 0.4, S["x0"] + 2.2), (S["x0"] + 2.8, S["x0"] + 4.6), (S["x0"] + 5.2, S["x0"] + 6.2)):
        beet(h, a, 3.4, b, 5.4)
    TL.brunnen(h, bx, by)


def scheune(H):
    S = H.S["scheune"]
    h, d = H.h, H.d
    x0, x1, y0, y1, zt = S["x0"], S["x1"], S["y0"], S["y1"], S["traufe"]
    b = x1 - x0
    sockel = 0.6
    W = {"vorn": Wand((x0, y0), (1, 0), b, (0, -1)), "hinten": Wand((x0, y1), (1, 0), b, (0, 1)),
         "links": Wand((x0, y0), (0, 1), y1 - y0, (-1, 0)), "rechts": Wand((x1, y0), (0, 1), y1 - y0, (1, 0))}
    for name, w in W.items():
        TL.steinwand(h, w, -0.10, sockel, [], band=ROH, kurs=None, laibung=False)
        achsen = [0.08] + [k * w.breite / round(w.breite / 1.6) for k in range(1, round(w.breite / 1.6))] + [w.breite - 0.08]
        TL.holzwand(h, w, sockel, zt, achsen=achsen)
    w = W["vorn"]
    for sm in (1.4, 4.4):
        for t in range(2):
            a = sm - 0.55 + t * 0.55
            TL.wkasten(h, w, a, a + 0.55, 0.0, 0.05, sockel, sockel + 2.15, "farbholz", stoff=HOLZ, laengs="z", ohne=("-z", "+z"))
        for z in (sockel + 0.45, sockel + 1.70):
            TL.wkasten(h, w, sm - 0.55, sm + 0.55, 0.05, 0.065, z, z + 0.10, "eisen", stoff=STEIN, laengs="x", ohne=("-z",))
    H.leer_extra = getattr(H, "leer_extra", []) + [(w, sm - 0.55, sm + 0.55, 0.0, 0.0, (sockel + 0.5, sockel + 1.3)) for sm in (1.4, 4.4)]
    neig = math.tan(math.radians(40))
    T = lambda a, bb, z: Vector((a, bb, z))
    HT.dach_band("planken")                           # Holzschindeln statt Stroh (das Blatt der Halblinge hat kein Stroh)
    zf = TL.sattel_dach(d, T, x0, x1, y0, y1, zt, neig, ueber=(0.38, 0.38), ortgang=(0.30, 0.30), ortgang_brett=(True, True), stirn_ende=(True, True),
                        weg=Vector(((x0 + x1) / 2, (y0 + y1) / 2, zt - 4)))
    HT.dach_band("stroh_franse")
    ym, hw = (y0 + y1) / 2, (y1 - y0) / 2
    v0, v1, m = h.baender["planken"]
    for x, nach in ((x0, -1), (x1, 1)):
        pts = [Vector((x, y0, zt)), Vector((x, y1, zt)), Vector((x, ym, zf))]
        h.vieleck(HOLZ, pts, [(0, v1), (2 * hw / m, v1), (hw / m, v1 - 0.7 * (v1 - v0))], weg_von=Vector((x - nach, ym, zt)))
        h.brett(HOLZ, Vector((x + nach * 0.02, y0, zt + 0.08)), Vector((x + nach * 0.02, y1, zt + 0.08)), 0.16, (nach, 0, 0), "balken_c", tiefe=0.06)
        for sg in (-1, 1):
            h.brett(HOLZ, Vector((x + nach * 0.02, ym + sg * hw, zt + 0.08)), Vector((x + nach * 0.02, ym, zf - 0.05)), 0.14, (nach, 0, 0), "balken_b", tiefe=0.065 + 0.006 * (sg > 0))
    h.rechteck(HOLZ, Vector((x1 + 0.035, ym - 0.42, zt + 0.40)), Vector((0, 1, 0)), Vector((0, 0, 1)), 0.84, 0.85, "farbholz", weg_von=Vector((x1 - 2, ym, zt + 1)),
               farbe=(1.0, 0.0, 0.0, 1.0))
    h.brett(HOLZ, Vector((x1 + 0.02, ym - 0.48, zt + 0.35)), Vector((x1 + 0.02, ym + 0.48, zt + 0.35)), 0.10, (1, 0, 0), "balken_c", tiefe=0.05)


def hof_bauen(H):
    """Haengt Torhaus, Mauern, Hof, Brunnen, Scheune und Beete an die Teile des Haupthauses."""
    H.neigung_tor = math.tan(math.radians(48))
    torhaus(H)
    mauern(H)
    hof(H)
    scheune(H)
    return True
