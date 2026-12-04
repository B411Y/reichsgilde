"""Hofanlage des Stadthofs (Mensch, Stufe 5): Torbau, Strassenmauer, Hofmauer, Hof mit Brunnen, Stall, Beete.


Wird von wohnhaus_mensch_s45.py (bau_huelle, Stufe 5) nach dem Haupthaus aufgerufen und haengt seine Flaechen an dieselben Teile Haus und Dach
(ein Stoff = ein Primitiv, keine neuen Stoffe). Masse: wohnhaus_mensch_s45_masse.STUFEN[5].
"""
import math

from mathutils import Vector

import wohnhaus_s45_teile as TL
import wohnhaus_mensch_s45_masse as M
from wohnhaus_s45_teile import Wand, WERK, ROH, STEIN, HOLZ, SCHIEFER, WERK_LAGE


def torbau(H):
    S = H.S["torbau"]
    h, d = H.h, H.d
    zt = S["traufe"]
    x0, x1, y0, y1 = S["x0"], S["x1"], S["y0"], S["y1"]
    b = x1 - x0
    wv = Wand((x0, y0), (1, 0), b, (0, -1))
    wh = Wand((x0, y1), (1, 0), b, (0, 1))
    wr = Wand((x0, y0), (0, 1), y1 - y0, (-1, 0))     # freie (linke) Wand; rechts stoesst das Haupthaus an
    sm = b / 2
    licht, zk = S["durchfahrt"], 2.65
    r = licht / 2
    zb = 0.02                      # Boden der Durchfahrt knapp ueber dem Gelaende (ein Boden in z = 0 backt schwarz)
    loch = (sm - r, sm + r, zb, zk + r)
    for w, nach in ((wv, "vorn"), (wh, "hinten")):
        TL.steinwand(h, w, -0.10, H.S["sockel"], [loch], band=ROH, kurs=None, laibung=False)
        TL.steinwand(h, w, H.S["sockel"], zt, [loch], band=WERK, kurs=WERK_LAGE, laibung=False)
        TL.portal_rundbogen(h, w, sm, licht, zb, zk, stufen=0, mit_tuer=False)
        TL.gesims(h, w, -0.06, w.breite + 0.06, zt - 0.14, zt, vor=0.10)
        r_ = 0.17
        n_ = int((w.breite - 0.9) / (2 * r_))
        for k in range(n_):
            TL.bogen_ring(h, w, (w.breite - n_ * 2 * r_) / 2 + r_ + 2 * r_ * k, zt - 0.15 - 2 * r_, r_, 0.04, 0.05, WERK, seiten=5)
    TL.tunnel(h, wv, sm, licht, zb, zk, y1 - y0 - wv.tiefe)
    TL.steinwand(h, wr, -0.10, H.S["sockel"], [], band=ROH, kurs=None, laibung=False)
    TL.steinwand(h, wr, H.S["sockel"], zt, [], band=WERK, kurs=WERK_LAGE, laibung=False)
    # Eckquader an der Strassenecke (links, freie Seite) und Gurt auf Hoehe des Haupthauses
    z, i = H.S["sockel"], 0
    while z < zt - 0.3:
        zn = min(z + WERK_LAGE, zt - 0.2)
        a, c = (0.0, 0.62) if i % 2 == 0 else (0.0, 0.30)
        TL.wkasten(h, wv, a, c, 0.0, 0.04, z + 0.01, zn - 0.01, WERK, laengs="x")
        z, i = zn, i + 1
    # Giebel: kleiner Treppengiebel (3 Stufen), vorn mit Fialen und einem Fenster, hinten schlicht
    hw = b / 2
    n, zh = 3, 0.675
    first = zt + hw * H.neigung_tor
    br = [hw] + [min(hw, max((first + 0.15 - (zt + k * zh)) / H.neigung_tor, 0.0) + 0.30) for k in range(1, n)]
    vor_f = [(sm - 0.31, sm + 0.31, zt + 0.15, zt + 1.05)]
    TL.treppengiebel(h, wv, sm, zt, n, zh, br, 0.30, band=WERK, fenster=vor_f, fialen=True, ohne_fuss_seite=(False, False), fiale_hoch=0.26, fiale_helm=0.30)
    TL.treppengiebel(h, wh, sm, zt, n, zh, br, 0.30, band=WERK, fenster=[], fialen=False, ohne_fuss_seite=(False, False))
    from wohnhaus_s45_teile import Fenster
    for a0, a1, c0, c1 in vor_f:
        H.fenster.append(("torbau_gb", Fenster(Wand(wv.o, wv.e, wv.breite, wv.n, tiefe=0.30), [(a0, a1)], c0, c1, "fenster", ohne_gewaende=True, ohne_kreuz=True, tief=0.15)))
    # Dach: Satteldach, First entlang y; links an das Haupthaus gelehnt (kein Ueberstand)
    T = lambda a, bb, z: Vector((bb, a, z))
    TL.sattel_dach(d, T, y0 + 0.28, y1 - 0.28, x0, x1, zt, H.neigung_tor, ueber=(0.38, 0.0), ortgang=(0.0, 0.0), ortgang_brett=(False, False), stirn_ende=(True, True),
                   weg=Vector(((x0 + x1) / 2, (y0 + y1) / 2, zt - 4)))
    # fuer Leerstand und Geruest: Durchfahrt vorn und das Geruest davor
    H.leer_extra = getattr(H, "leer_extra", []) + [(wv, sm - r, sm + r, 0.0, 0.0, (0.55, 1.2, 1.85, 2.5))]
    H.geruest_extra = getattr(H, "geruest_extra", []) + [(x0, x1, y0, zt + 0.5)]
    return (x0, x1, y0, y1)


def mauern(H):
    S, h = H.S["mauer"], H.h
    x0, x1, y, hoch, dicke = S["x0"], S["x1"], S["y"], S["hoehe"], S["dicke"]
    w = Wand((x0, y), (1, 0), x1 - x0, (0, -1))
    TL.mauer(h, w, -0.10, hoch, 0.0, w.breite, band=ROH, pfeiler=2.0, dicke=dicke)
    # Pforte? Nein: die Mauer ist geschlossen; rechte Hofmauer entlang der Grundstuecksgrenze (niedriger)
    st = H.S["stall"]
    wr = Wand((x0, y + dicke), (0, 1), st["y0"] - y - dicke, (-1, 0))     # linke Hofmauer entlang der Grundstuecksgrenze, hinter der Strassenmauer
    TL.mauer(h, wr, -0.10, 2.4, 0.0, wr.breite, band=ROH, pfeiler=3.0, dicke=0.35, enden=(False, True))


def hof(H):
    h = H.h
    S = H.S
    t, m = S["torbau"], S["mauer"]
    # Pflaster: Hof zwischen Strassenmauer/Torbau und Stall, links des Haupthauses
    TL.bodenplatte(h, (m["x0"] + 0.4, S["y0"] + 0.45, t["x0"] + 0.0, S["stall"]["y0"]), band=ROH, z=0.03)
    TL.bodenplatte(h, (t["x0"], t["y1"], S["x0"], S["stall"]["y0"]), band=ROH, z=0.03, saat=0.3)
    bx, by = S["brunnen"]
    for (xa, ya, xb, yb) in ((m["x0"] + 0.7, S["y0"] + 0.8, t["x0"] - 0.3 + 0.3, S["stall"]["y0"] - 0.3), (t["x0"] + 0.3, t["y1"] + 0.3, S["x0"] - 0.2, S["stall"]["y0"] - 0.3)):
        nx, ny = int((xb - xa) / 0.86), int((yb - ya) / 0.86)
        for i in range(nx):
            for j in range(ny):
                if abs(xa + (i + 0.5) * 0.86 - bx) < 0.85 and abs(ya + (j + 0.5) * 0.86 - by) < 0.85: continue
                h.kasten(STEIN, (xa + i * 0.86, ya + j * 0.86, 0.03), (xa + i * 0.86 + 0.80, ya + j * 0.86 + 0.80, 0.07), ROH, ohne=("-z",), laengs="x")
    # Gartenmauer hinter dem Haupthaus (Hintergarten), 1,8 m mit Pfeilern
    wg = Wand((S["x0"] - 0.3, 6.6), (1, 0), 8.6, (0, 1))
    TL.mauer(h, wg, -0.10, 1.8, 0.0, wg.breite, band=ROH, pfeiler=2.15, dicke=0.35)
    TL.brunnen(h, bx, by)
    # Beete im Hintergarten: niedrige Steinkaesten (Bruchstein, kein Fensterbild)
    for (x0_, x1_) in ((S["x0"] + 0.7, S["x0"] + 2.9), (S["x0"] + 3.7, S["x0"] + 5.9), (S["x0"] + 6.7, S["x0"] + 7.7)):
        h.kasten(STEIN, (x0_, 3.9, 0.0), (x1_, 6.1, 0.30), ROH, ohne=("-z",), laengs="x")


def stall(H):
    S = H.S["stall"]
    h, d = H.h, H.d
    x0, x1, y0, y1, zt = S["x0"], S["x1"], S["y0"], S["y1"], S["traufe"]
    b = x1 - x0
    sockel = 0.9
    W = {"vorn": Wand((x0, y0), (1, 0), b, (0, -1)), "hinten": Wand((x0, y1), (1, 0), b, (0, 1)),
         "links": Wand((x0, y0), (0, 1), y1 - y0, (-1, 0)), "rechts": Wand((x1, y0), (0, 1), y1 - y0, (1, 0))}
    for name, w in W.items():
        TL.steinwand(h, w, -0.10, sockel, [], band=ROH, kurs=None, laibung=False)
        achsen = [0.08] + [k * w.breite / round(w.breite / 1.6) for k in range(1, round(w.breite / 1.6))] + [w.breite - 0.08]
        TL.holzwand(h, w, sockel, zt, achsen=achsen)
    # Tore in der Hofseite: zwei Torfluegel mit Eisenbaendern, Heuluke darueber ist im Giebel (links)
    w = W["vorn"]
    for sm in (1.4, 4.4):
        for t in range(2):
            a = sm - 0.55 + t * 0.55
            TL.wkasten(h, w, a, a + 0.55, 0.0, 0.05, sockel, sockel + 2.15, "farbholz", stoff=HOLZ, laengs="z", ohne=("-z", "+z"))
        for z in (sockel + 0.45, sockel + 1.70):
            TL.wkasten(h, w, sm - 0.55, sm + 0.55, 0.05, 0.065, z, z + 0.10, "eisen", stoff=STEIN, laengs="x", ohne=("-z",))
    H.leer_extra = getattr(H, "leer_extra", []) + [(w, sm - 0.55, sm + 0.55, 0.0, 0.0, (sockel + 0.5, sockel + 1.3)) for sm in (1.4, 4.4)]
    # Dach: First entlang x, Pitch 40 Grad
    neig = math.tan(math.radians(40))
    T = lambda a, bb, z: Vector((a, bb, z))
    zf = TL.sattel_dach(d, T, x0, x1, y0, y1, zt, neig, ueber=(0.38, 0.38), ortgang=(0.30, 0.30), ortgang_brett=(True, True), stirn_ende=(True, True),
                        weg=Vector(((x0 + x1) / 2, (y0 + y1) / 2, zt - 4)))
    # Giebeldreiecke (Brettergiebel) links und rechts, links mit Heuluke
    ym, hw = (y0 + y1) / 2, (y1 - y0) / 2
    v0, v1, m = h.baender["planken"]
    for x, nach in ((x0, -1), (x1, 1)):
        pts = [Vector((x, y0, zt)), Vector((x, y1, zt)), Vector((x, ym, zf))]
        h.vieleck(HOLZ, pts, [(0, v1), (2 * hw / m, v1), (hw / m, v1 - 0.7 * (v1 - v0))], weg_von=Vector((x - nach, ym, zt)))
        # Rahmen und Streben im Giebel
        h.brett(HOLZ, Vector((x + nach * 0.02, y0, zt + 0.08)), Vector((x + nach * 0.02, y1, zt + 0.08)), 0.16, (nach, 0, 0), "balken_c", tiefe=0.06)
        for sg in (-1, 1):
            h.brett(HOLZ, Vector((x + nach * 0.02, ym + sg * hw, zt + 0.08)), Vector((x + nach * 0.02, ym, zf - 0.05)), 0.14, (nach, 0, 0), "balken_b", tiefe=0.065 + 0.006 * (sg > 0))
    # Heuluke links (hofzugewandt, Giebel zum Hof hin: Klappe aus gestrichenem Holz)
    h.rechteck(HOLZ, Vector((x1 + 0.035, ym - 0.42, zt + 0.55)), Vector((0, 1, 0)), Vector((0, 0, 1)), 0.84, 0.95, "farbholz", weg_von=Vector((x1 - 2, ym, zt + 1)),
               farbe=(1.0, 0.0, 0.0, 1.0))
    h.brett(HOLZ, Vector((x1 + 0.02, ym - 0.48, zt + 0.50)), Vector((x1 + 0.02, ym + 0.48, zt + 0.50)), 0.10, (1, 0, 0), "balken_c", tiefe=0.05)


def hof_bauen(H):
    """Haengt Torbau, Mauern, Hof, Brunnen, Stall und Beete an die Teile des Haupthauses."""
    H.neigung_tor = math.tan(math.radians(48))
    torbau(H)
    mauern(H)
    hof(H)
    stall(H)
    return True
