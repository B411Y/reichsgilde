"""Hofanlage des Stadthofs (Zwerg, Stufe 5): Torhaus mit Fallgitter und Zinnen, Zinnenmauer mit Seitentor, Hof mit Brunnen, Schmiede mit Esse und Pultdach.


Wird von wohnhaus_zwerg_s45.py (bau_huelle, Stufe 5) nach der Halle aufgerufen und haengt seine Flaechen an dieselben Teile Haus und Dach (ein Stoff =
ein Primitiv, keine neuen Stoffe). Masse: wohnhaus_zwerg_s45_masse.STUFEN[5]. Wie beim Menschen steht die Halle RECHTS im Platz, Torhaus und Hof liegen
links (Regel W4: das Raummodul-Fenster in der rechten Wand bleibt frei).
"""
import math

from mathutils import Vector

import wohnhaus_s45_teile as TL
import wohnhaus_zwerg_s45_teile as ZT
import wohnhaus_zwerg_s45_masse as M
from wohnhaus_s45_teile import Wand, Fenster, STEIN, HOLZ
from wohnhaus_zwerg_s45_teile import DUNKEL, LICHT


def torhaus(H):
    S = H.S["torbau"]
    h = H.h
    zt = S["traufe"]
    x0, x1, y0, y1 = S["x0"], S["x1"], S["y0"], S["y1"]
    b = x1 - x0
    sockel = H.S["sockel"]
    wv = Wand((x0, y0), (1, 0), b, (0, -1))
    wh = Wand((x0, y1), (1, 0), b, (0, 1))
    wl = Wand((x0, y0), (0, 1), y1 - y0, (-1, 0))        # freie (linke) Wand; rechts stoesst die Halle an
    sm = b / 2
    licht, zb = S["durchfahrt"], 0.02                    # Boden der Durchfahrt knapp ueber dem Gelaende (ein Boden in z = 0 backt schwarz)
    zk = S["kaempfer"]
    pf = ZT.segment_form(licht)[0]
    loch = (sm - licht / 2, sm + licht / 2, zb, zk + pf)
    fz0, fz1 = 4.05, 4.95
    fen = Fenster(wv, [(sm - 0.36, sm + 0.36)], fz0, fz1, "fenster", tief=0.11)             # Fenster ueber dem Tor (Gassenseite)
    H.fenster.append(("torhaus", fen))
    for w, nach in ((wv, "vorn"), (wh, "hinten")):
        oeff = [loch] + (fen.loecher() if w is wv else [])
        TL.steinwand(h, w, -0.10, sockel, [loch], band=DUNKEL, kurs=None, laibung=False)
        TL.steinwand(h, w, sockel, zt, oeff, band=DUNKEL, kurs=None, laibung=True)
        ZT.portal_segment(h, w, sm, licht, zb, zk, stufen=0, mit_tuer=False)
        ZT.sockelgesims(h, w, -0.06, w.breite + 0.06, sockel - 0.14, sockel, vor=0.08, band=LICHT, luecken=[(sm - licht / 2 - 0.20, sm + licht / 2 + 0.20)])
        TL.gesims(h, w, -0.06, w.breite + 0.06, 3.50, 3.64, vor=0.07, band=LICHT)
        ZT.kragsteine(h, w, -0.06, w.breite + 0.06, zt - 0.0, abstand=0.62, tief=0.16, hoch=0.20)
        ZT.zinnenkranz(h, w, -0.06, w.breite + 0.06, zt, 0.22, raus=0.04)
    ZT.fenster_bauen_z(h, fen)
    ZT.tunnel_segment(h, wv, sm, licht, zb, zk, y1 - y0 - wv.tiefe)
    TL.steinwand(h, wl, -0.10, sockel, [], band=DUNKEL, kurs=None, laibung=False)
    TL.steinwand(h, wl, sockel, zt, [], band=DUNKEL, kurs=None, laibung=False)
    ZT.sockelgesims(h, wl, 0.10, wl.breite, sockel - 0.14, sockel, vor=0.08, band=LICHT)
    TL.gesims(h, wl, 0.10, wl.breite, 3.50, 3.64, vor=0.07, band=LICHT)
    ZT.kragsteine(h, wl, 0.10, wl.breite, zt, abstand=0.62, tief=0.16, hoch=0.20)
    ZT.zinnenkranz(h, wl, 0.22, wl.breite - 0.22, zt, 0.22, raus=0.04)
    W4 = {"vorn": wv, "hinten": wh, "links": wl, "rechts": wl}
    ZT.eckquader(h, W4, sockel, zt - 0.40, (3.57,), nur=("vorn", "hinten", "links"), sperr=("vorn_rechts", "hinten_rechts"))
    # Plattform
    v0, v1, m = h.baender[LICHT]
    h.vieleck(STEIN, [(x0, y0, zt), (x1, y0, zt), (x1, y1, zt), (x0, y1, zt)], [(0, v1), (b / m, v1), (b / m, v1 - (v1 - v0) * 0.9), (0, v1 - (v1 - v0) * 0.9)],
              zu=(x0, y0, zt + 9))
    # Fallgitter, halb gehoben, im Torbogen der Gassenseite
    ZT.fallgitter(h, wv, sm, licht, zk, 1.45)
    H.leer_extra.append((wv, sm - licht / 2, sm + licht / 2, 0.0, 0.0, (0.55, 1.2, 1.85, 2.5)))
    H.geruest_extra.append((x0, x1, y0, zt + 0.5))
    return (x0, x1, y0, y1)


def mauern(H):
    S, h = H.S["mauer"], H.h
    x0, x1, y, hoch, dicke = S["x0"], S["x1"], S["y"], S["hoehe"], S["dicke"]
    w = Wand((x0, y), (1, 0), x1 - x0, (0, -1))
    sm, br, hh = 1.7, 1.1, 2.05                                  # Seitentor in der Strassenmauer
    tor = (sm - br / 2, sm + br / 2, 0.02, hh)
    TL.mauer(h, w, -0.10, hoch, 0.0, w.breite - 0.06, band=DUNKEL, pfeiler=None, dicke=dicke, oeff=[tor])
    ZT.zinnenkranz(h, w, 0.0, w.breite - 0.06, hoch + 0.08, dicke, raus=0.04, bruestung=0.0, merlon=0.45, luecke=0.45, hoch=0.52)
    # Torfluegel mit Eisenbaendern, in der Laibung
    for k in range(2):
        a = sm - br / 2 + 0.03 + k * (br - 0.06) / 2
        TL.wkasten(h, w, a, a + (br - 0.06) / 2 - 0.01, -0.12, -0.07, 0.02, hh - 0.04, "planken", stoff=HOLZ, laengs="z", ohne=("-z", "+z"))
    for z in (0.40, 1.65):
        TL.wkasten(h, w, sm - br / 2 + 0.03, sm + br / 2 - 0.03, -0.07, -0.045, z, z + 0.12, "eisen", stoff=STEIN, laengs="x", ohne=("-z",))
    H.leer_extra.append((w, tor[0], tor[1], 0.0, 0.0, (0.55, 1.25, 1.85)))
    st = H.S["schmiede"]
    wr = Wand((x0, y + dicke + 0.06), (0, 1), st["y0"] - y - dicke - 0.06, (-1, 0))     # linke Hofmauer entlang der Grundstuecksgrenze, hinter der Strassenmauer
    TL.mauer(h, wr, -0.10, 2.4, 0.0, wr.breite, band=DUNKEL, pfeiler=None, dicke=0.35, enden=(False, True))
    ZT.zinnenkranz(h, wr, 0.0, wr.breite, 2.4 + 0.08, 0.35, raus=0.04, bruestung=0.0, merlon=0.45, luecke=0.45, hoch=0.50)


def hof(H):
    h = H.h
    S = H.S
    t, m = S["torbau"], S["mauer"]
    st = S["schmiede"]
    TL.bodenplatte(h, (m["x0"] + 0.4, S["y0"] + 0.45, t["x0"] + 0.0, st["y0"]), band=LICHT, z=0.03)
    TL.bodenplatte(h, (t["x0"], t["y1"], S["x0"], st["y0"]), band=LICHT, z=0.03, saat=0.3)
    bx, by = S["brunnen"]
    for (xa, ya, xb, yb) in ((m["x0"] + 0.7, S["y0"] + 0.8, t["x0"], st["y0"] - 0.3), (t["x0"] + 0.3, t["y1"] + 0.3, S["x0"] - 0.2, st["y0"] - 0.3)):
        nx, ny = int((xb - xa) / 0.86), int((yb - ya) / 0.86)
        for i in range(nx):
            for j in range(ny):
                if abs(xa + (i + 0.5) * 0.86 - bx) < 0.85 and abs(ya + (j + 0.5) * 0.86 - by) < 0.85: continue
                h.kasten(STEIN, (xa + i * 0.86, ya + j * 0.86, 0.03), (xa + i * 0.86 + 0.80, ya + j * 0.86 + 0.80, 0.07), LICHT, ohne=("-z",), laengs="x")
    wg = Wand((S["x0"] - 0.3, 6.6), (1, 0), 8.2, (0, 1))
    TL.mauer(h, wg, -0.10, 1.8, 0.0, wg.breite, band=DUNKEL, pfeiler=2.05, dicke=0.35)
    TL.brunnen(h, bx, by, band=LICHT)


def schmiede(H):
    S = H.S["schmiede"]
    h, d = H.h, H.d
    x0, x1, y0, y1, zv, zh = S["x0"], S["x1"], S["y0"], S["y1"], S["z_vorn"], S["z_hinten"]
    b = x1 - x0
    sockel = H.S["sockel"]
    wv = Wand((x0, y0), (1, 0), b, (0, -1))
    wh = Wand((x0, y1), (1, 0), b, (0, 1))
    wl = Wand((x0, y0), (0, 1), y1 - y0, (-1, 0))
    wr = Wand((x1, y0), (0, 1), y1 - y0, (1, 0))
    sm = b / 2 + 0.6
    licht, zk = 2.4, 1.85
    pf = ZT.segment_form(licht)[0]
    loch = (sm - licht / 2, sm + licht / 2, 0.02, zk + pf)
    TL.steinwand(h, wv, -0.10, sockel, [loch], band=DUNKEL, kurs=None, laibung=False)
    TL.steinwand(h, wv, sockel, zv, [loch], band=DUNKEL, kurs=None, laibung=False)
    ZT.portal_segment(h, wv, sm, licht, 0.02, zk, stufen=0, doppel=True, tuer_tief=0.14)
    for w, z in ((wh, zh), (wl, zv), (wr, zv)):
        TL.steinwand(h, w, -0.10, sockel, [], band=DUNKEL, kurs=None, laibung=False)
        TL.steinwand(h, w, sockel, z, [], band=DUNKEL, kurs=None, laibung=False)
    for w in (wl, wr):                   # Giebelkeil der Seitenwaende (Pultdach steigt nach hinten)
        o = w.P(0.0, 0.0)
        pts = [w.P(0.0, zv), w.P(w.breite, zv), w.P(w.breite, zh)]
        h.welt(STEIN, pts, DUNKEL, o, w.ev, zv, 1.6, weg_von=w.innen(zv))
    ZT.sockelgesims(h, wv, -0.06, b + 0.06, sockel - 0.14, sockel, vor=0.08, band=LICHT, luecken=[(sm - licht / 2 - 0.20, sm + licht / 2 + 0.20)])
    ZT.kragsteine(h, wv, -0.06, b + 0.06, zv, abstand=0.62, tief=0.16, hoch=0.20)
    ZT.eckquader(h, {"vorn": wv, "hinten": wh, "links": wl, "rechts": wr}, sockel, zv - 0.30, ())
    ZT.pultdach(d, x0, x1, y0, y1, zv, zh)
    # Esse auf dem Dach (Schaft aus dunklem Quader, Haube aus Haustein), links hinten
    ex, ey = x0 + 1.0, y1 - 0.9
    zf = zv + (ey - y0) * (zh - zv) / (y1 - y0) + 0.1
    top = zh + 2.55
    TL.schlot(h, ex - 0.42, ex + 0.42, ey - 0.42, ey + 0.42, zf - 0.40, top, band=DUNKEL, kurs=1.6)
    H.schlote_oben.append((ex, ey, top + 0.12))
    H.leer_extra.append((wv, sm - licht / 2, sm + licht / 2, 0.0, 0.0, (0.55, 1.3, 2.05)))
    H.geruest_extra.append((x0, x1, y0, zv + 0.6))


def hof_bauen(H):
    """Haengt Torhaus, Mauern, Hof, Brunnen und Schmiede an die Teile des Hauptbaus."""
    torhaus(H)
    mauern(H)
    hof(H)
    schmiede(H)
    return True
