"""Wohnstube gross (Halbling, Stufe 4 und 5): ca. 6 x 5 m im Erdgeschoss, Kamin, Kassettendecke, Kronleuchter, Fliesenboden; im Stadthof mit Wappenwand.


Wie die Stube der Menschen (wohnhaus_mensch_s45_stube.py, unveraendert) - Moebel und Gegenstaende der Stufe 3 in einem Bezugsrahmen der Stube
(x um die Stubenmitte, y von -2,5 bis 2,5), danach starr an ihren Platz im Haus versetzt - aber mit der Regel der Halblinge (wohnhaus_halbling_s23.py):
Blatt innen_trim_s23_halbling, Tisch 0,56 und Sitz 0,30, Greifhoehe von Apotheke und Bauplan, Blick in 1,02 m Augenhoehe, Feuerstelle ganz aus Stein
(kein Holz im Schlot: Balken und Unterzug der Decke enden an ihm), Hauswappen an der Stirn des Schlots. Gruppe wohnhaus_halbling_innen, Plaetze 12 (s4)
und 13 (s5).

FASSUNG v4 (PLAN_H1_NIEDRIGER.md): Stube 2,10 m licht (Decke bei Z 2,25). Daraus folgt: Haustuer 0,90 x 1,75, Zimmertuer 1,70, Fenster 0,95..1,95, Herdhaube
1,40 m ueber dem Fussboden, flachere Deckenbalken, Kronleuchter an kurzer Kette, Tellerbord, Wandbehang, Vorraete, Kuechenbord, Schrank der Guten Stube und
Hellebarde niedriger (Verschiebung bzw. Stauchung in z), Wappenbanner 1,45 m (statt Wappenwand 1,75 m) mit drei Hausschilden in voller Groesse.
"""
import math
import os

from mathutils import Vector

import wohnhaus_s45_basis as B
import wohnhaus_halbling_s45_masse as M
import wohnhaus_mensch_s23 as s23
import wohnhaus_mensch_s1_g1 as g1
import wohnhaus_mensch_s1 as s1
import wohnhaus_halbling_s23 as HS
import wohnhaus_halbling_s1 as HB
from netzbau import Teil
from trimsheet import BAENDER_INNEN as BI

S_ = "Innen"
ZB = M.Z_BODEN
IV_L, IH_L = -2.5, 2.5            # Bezugsrahmen: Vorder- und Rueckwand innen
IX_L = 3.0                         # halbe Stubenbreite
BLATT = "innen_trim_s23_halbling"
AUGE_Z = 1.02                      # Augenhoehe des Halblings


class _Schnittstelle:
    """Das, was die Bauteile von s23 aus `M` lesen (Stufe 3), fuer die grosse Stube."""


def _schnittstelle(H, xc, dy):
    st = H.S["stube"]
    sm = _Schnittstelle()
    sm.T, sm.STUFE = 0.22, 3
    sm.Z_EG_DECKE = H.S["z_eg_decke"]
    sm.Z_BODEN = ZB
    sm.VORN = IV_L - 0.22
    sm.STUBE_HINTEN = IH_L
    sm.ZIMMERTUER, sm.TUER_LICHT = (0.90, 1.70), (0.90, 1.75)
    sm.STUBE_TUER = (1.90, 2.80)
    tuer = (H.portal_x - 0.5 - xc, H.portal_x + 0.5 - xc)
    fen = [(f.spannen[0], f.z0, f.z1) for n, f in H.fenster if n == "vorn" and f.art == "fenster" and f.z0 < H.S["z_eg_decke"] and st["x0"] < f.w.o[0] + f.spannen[0][0] < st["x1"]]
    (a0, a1), z0, z1 = fen[0]
    a0, a1 = a0 + H.W["vorn"].o[0] - xc, a1 + H.W["vorn"].o[0] - xc
    sm.FENSTER = [("vorn_eg", tuer, (0.15, 1.90), "tuer"), ("vorn_eg", (a0, a1), (z0, z1), "fenster")]
    sm.AUGE = AUGE_Z
    return sm


def _gruppen(H, xc, dy):
    """Wandoeffnungen der Stube im Bezugsrahmen: vorn (Wandkoordinate s ab x = -IX_L), links (s ab y = IV_L)."""
    st = H.S["stube"]
    vorn, links = [], []
    for n, f in H.fenster:
        if n == "vorn" and f.z0 < H.S["z_eg_decke"]:
            for a, b in f.spannen:
                x0, x1 = a + H.W["vorn"].o[0], b + H.W["vorn"].o[0]
                if st["x0"] < (x0 + x1) / 2 < st["x1"]: vorn.append((x0 - xc + IX_L, x1 - xc + IX_L, f.z0, f.z1))
        elif n == "links":
            for a, b in f.spannen:
                y0, y1 = a + H.W["links"].o[1], b + H.W["links"].o[1]
                if f.z0 < H.S["z_eg_decke"] and st["y0"] < (y0 + y1) / 2 < st["y1"]: links.append((y0 - dy - IV_L, y1 - dy - IV_L, f.z0, f.z1))
    tuer = H.portal_x - xc
    vorn.append((tuer - 0.45 + IX_L, tuer + 0.45 + IX_L, ZB, ZB + 1.75))
    return vorn, links


def baue_raum(H, xc, dy, zc):
    r = Teil("Raum", BI, saat=31)
    vorn, links = _gruppen(H, xc, dy)
    s23.fliesen_boden(r, -IX_L, IX_L, IV_L, IH_L, ZB, 1)
    RAUM = Vector((0, 0, 1.4))
    for o, e, breite, lo in (((-IX_L, IV_L), (1, 0), 2 * IX_L, vorn), ((-IX_L, IV_L), (0, 1), IH_L - IV_L, links), ((IX_L, IV_L), (0, 1), IH_L - IV_L, [])):
        r.wand(S_, (*o, 0), (*e, 0), breite, ZB, ZB + 0.95, "bohlen", loecher=lo, zbasis=ZB, hoehe=0.8, zu=RAUM)
        r.wand(S_, (*o, 0), (*e, 0), breite, ZB + 0.95, zc, "lehmwand", loecher=lo, zbasis=ZB + 0.95, hoehe=1.6, zu=RAUM)
        n_in = Vector((e[1], -e[0], 0.0)) * (1 if (e == (1, 0)) else -1)
        if e == (0, 1) and o[0] > 0: n_in = Vector((-1, 0, 0))
        segs = [(0.0, breite)]
        for a, b, c, d in lo:
            if c < ZB + 0.97: segs = [(s0, min(s1, a)) for s0, s1 in segs] + [(b, breite)]
        for s0, s1_ in segs:
            if s1_ - s0 > 0.05:
                p0 = Vector((o[0], o[1], ZB + 0.95)) + Vector((e[0], e[1], 0)) * s0
                p1 = Vector((o[0], o[1], ZB + 0.95)) + Vector((e[0], e[1], 0)) * s1_
                r.brett(S_, p0, p1, 0.06, n_in, "balken", tiefe=0.03)
    s23.bretterwand_innen(r, -IX_L, IX_L, IH_L, ZB, zc)
    return r


def baue_fensterseiten(H, xc, dy, zc):
    """Rahmen der Fenster von innen, Haustuer von innen (Bretter, Riegel, Strebe, Langbaender), Schlot ueber der Herdhaube."""
    r = Teil("Fensterseiten", BI, saat=35)
    vorn, links = _gruppen(H, xc, dy)
    def gruppen_von(liste):
        g = []
        for a0, a1, z0, z1 in sorted(liste):
            if g and a0 - g[-1][1] < 0.30 and abs(g[-1][2] - z0) < 1e-6: g[-1][1] = a1; g[-1][4].append((a0, a1))
            else: g.append([a0, a1, z0, z1, [(a0, a1)]])
        return g
    for a0, a1, z0, z1, lichter in gruppen_von(vorn[:-1]):
        x0, x1 = a0 - IX_L, a1 - IX_L
        y = IV_L
        stoss = [(x0 - 0.05, 0.10)] + [((lichter[i][1] + lichter[i + 1][0]) / 2 - IX_L, 0.10) for i in range(len(lichter) - 1)] + [(x1 + 0.05, 0.10)]
        for a, b, br in (((x0 - 0.10, y, z0 - 0.04), (x1 + 0.10, y, z0 - 0.04), 0.08), ((x0 - 0.10, y, z1 + 0.04), (x1 + 0.10, y, z1 + 0.04), 0.08)):
            r.brett(S_, a, b, br, (0, 1, 0), "balken", tiefe=0.035)
        for xp, br in stoss:
            r.brett(S_, (xp, y, z0 + 0.0), (xp, y, z1), br, (0, 1, 0), "balken", tiefe=0.04)
        r.kasten(S_, (x0, y - 0.02, z0 - 0.015), (x1, y + 0.18, z0 - 0.005), "bruchstein", laengs="x")
    for a0, a1, z0, z1 in links:
        y0, y1 = a0 + IV_L, a1 + IV_L
        x = -IX_L
        for a, b, br in (((x, y0 - 0.10, z0 - 0.04), (x, y1 + 0.10, z0 - 0.04), 0.08), ((x, y0 - 0.10, z1 + 0.04), (x, y1 + 0.10, z1 + 0.04), 0.08),
                         ((x, y0 - 0.05, z0), (x, y0 - 0.05, z1), 0.10), ((x, y1 + 0.05, z0), (x, y1 + 0.05, z1), 0.10)):
            r.brett(S_, a, b, br, (1, 0, 0), "balken", tiefe=0.035 if abs(a[2] - b[2]) < 0.01 else 0.04)
        r.kasten(S_, (x - 0.02, y0, z0 - 0.015), (x + 0.18, y1, z0 - 0.005), "bruchstein", laengs="y")
    t0, t1 = vorn[-1][0] - IX_L, vorn[-1][1] - IX_L
    z0 = ZB
    yd, ztop = IV_L - 0.12, ZB + 1.75
    for i in range(3):
        r.rechteck(S_, (t0 + i * (t1 - t0) / 3, yd, z0), (1, 0, 0), (0, 0, 1), (t1 - t0) / 3, ztop - z0, "bohlen", laengs="v", zu=Vector((0, 0, 1.4)))
    for z in (z0 + 0.35, ztop - 0.35):
        r.brett(S_, (t0 + 0.04, yd, z), (t1 - 0.04, yd, z), 0.14, (0, 1, 0), "balken", tiefe=0.035)
    r.brett(S_, (t0 + 0.12, yd, z0 + 0.44), (t1 - 0.12, yd, ztop - 0.44), 0.12, (0, 1, 0), "balken", tiefe=0.03)
    for sx_ in (t0 - 0.06, t1 + 0.06):
        r.brett(S_, (sx_, IV_L, z0), (sx_, IV_L, ztop + 0.12), 0.12, (0, 1, 0), "balken", tiefe=0.04)
    r.brett(S_, (t0 - 0.12, IV_L, ztop + 0.06), (t1 + 0.12, IV_L, ztop + 0.06), 0.12, (0, 1, 0), "balken", tiefe=0.045)
    # Schlot der Herdhaube bis zur Decke (Kaminwand aus Bruchstein)
    kx0, kx1, ky0, ky1 = g1.KAMIN
    dxr, dyr = IX_L - g1.IX, IH_L - g1.IH
    hy0, hy1 = ky0 - 0.3 + dyr, ky1 + 0.3 + dyr
    r.kasten(S_, (kx0 - 0.16 + dxr, hy0 + 0.06, g1.Z_HAUBE + 0.2), (IX_L, hy1 - 0.06, zc), "bruchstein", ohne=("+x", "+z", "-z"), laengs="y")
    r.kasten(S_, (IX_L - 0.55, hy0 - 0.30, zc - 0.30), (IX_L, hy1 + 0.30, zc - 0.20), "bruchstein", ohne=("+x", "+z"), laengs="y")     # Kaminsims-Gesims an der Decke
    return r


def schlot_grundriss():
    """Grundriss des Schlots im Bezugsrahmen: (x0, x1, y0, y1)."""
    kx0, kx1, ky0, ky1 = g1.KAMIN
    dxr, dyr = IX_L - g1.IX, IH_L - g1.IH
    return kx0 - 0.16 + dxr, IX_L, ky0 - 0.3 + dyr + 0.06, ky1 + 0.3 + dyr - 0.06


def baue_decke(zc):
    """Kassettendecke: Dielen auf einem Raster aus Balken (7 x 5), dazwischen die Felder; kein Holz im Schlot: Balken enden an ihm. Kronleuchter an einer Kette."""
    r = Teil("Decke", BI, saat=33)
    sx0, sx1, sy0, sy1 = schlot_grundriss()
    r.rechteck(S_, (-IX_L, IV_L, zc), (0, 1, 0), (1, 0, 0), IH_L - IV_L, 2 * IX_L, "bohlen", zu=(0, 0, 0), anteil=(0.0, 1.0))
    nx, ny = 5, 3
    for i in range(nx + 1):
        x = -IX_L + 0.10 + i * (2 * IX_L - 0.20) / nx
        stuecke = [(IV_L, sy0 - 0.10), (sy1 + 0.10, IH_L)] if x + 0.09 > sx0 - 0.10 else [(IV_L, IH_L)]
        for ya, yb in stuecke:
            r.kasten(S_, (x - 0.09, ya, zc - 0.14), (x + 0.09, yb, zc), "balken", ohne=("+z", "-y", "+y"), laengs="y")
    for j in range(ny + 1):
        y = IV_L + 0.10 + j * (IH_L - IV_L - 0.20) / ny
        for i in range(nx):
            xa = -IX_L + 0.10 + i * (2 * IX_L - 0.20) / nx + 0.09
            xb = -IX_L + 0.10 + (i + 1) * (2 * IX_L - 0.20) / nx - 0.09
            if sy0 - 0.10 < y + 0.08 and y - 0.08 < sy1 + 0.10: xb = min(xb, sx0 - 0.10)
            if xb - xa < 0.05: continue
            r.kasten(S_, (xa, y - 0.08, zc - 0.10), (xb, y + 0.08, zc), "balken", ohne=("+z", "-x", "+x"), laengs="x")
    ue = g1.feld("eisen")
    wachs, glut = g1.feld("zwiebel_gelb"), g1.feld("glut")
    zk, rk = zc - 0.50, 0.45
    for k in range(8):
        a0, a1 = 2 * math.pi * k / 8, 2 * math.pi * (k + 1) / 8
        r.stab(S_, (rk * math.cos(a0), rk * math.sin(a0), zk), (rk * math.cos(a1), rk * math.sin(a1), zk), 0.04, "kleinteile", u_bereich=ue)
    for k in range(4):
        a = 2 * math.pi * k / 4 + math.pi / 4
        r.stab(S_, (rk * math.cos(a), rk * math.sin(a), zk), (0.0, 0.0, zc - 0.05), 0.02, "kleinteile", u_bereich=ue)
    for k in range(6):
        a = 2 * math.pi * k / 6
        cx, cy = rk * math.cos(a), rk * math.sin(a)
        r.dreh(S_, (cx, cy, zk + 0.02), [(0.025, 0.0), (0.025, 0.18)], "kleinteile", seiten=6, deckel=True, u_bereich=wachs)
        r.dreh(S_, (cx, cy, zk + 0.20), [(0.016, 0.0), (0.0, 0.06)], "kleinteile", seiten=5, deckel=False, u_bereich=glut)
    r.dreh(S_, (0, 0, zk - 0.16), [(0.0, 0.0), (0.07, 0.05), (0.09, 0.10), (0.0, 0.18)], "kleinteile", seiten=8, deckel=False, u_bereich=ue)
    return r


def baue_hauswappen_klein(zc):
    """Hauswappen innen an der Stirn des steinernen Schlots ueber der Herdhaube (hoch, nicht an der Haustuerwand), in der Mitte des Schlots."""
    c = Teil("Einrichtung_Hauswappen", BI, saat=87)
    sx0, sx1, sy0, sy1 = schlot_grundriss()
    g = 0.30
    o = (sx0, (sy0 + sy1) / 2, zc - 0.40)
    eu, ev, n = (0, -1, 0), (0, 0, 1), (-1, 0, 0)
    g1.prisma(c, "Innen", [(x * 1.2 * g, y * 1.14 * g) for x, y in g1.SCHILD], o, eu, ev, n, 0.0, 0.05, "balken")
    g1.prisma(c, "Hausfarbe", [(x * g, y * g) for x, y in g1.SCHILD], o, eu, ev, n, 0.05, 0.08, "balken", farbe=(1.0, 1.0, 1.0, 1.0))
    return c


# Wappenbanner (Stufe 5): Wand und Lage der Mitte entlang der Wand im Bezugsrahmen der Stube; Hoehe 1,45 m (z 0,60..2,05), Tafel 0,55 breit
BANNER = dict(wand="rechts", s=-1.745)
_WAENDE = {   # Wand: (Punkt auf der Wand bei s = 0, Richtung entlang der Wand, Normale in den Raum)
    "links": ((-IX_L, 0.0), (0, 1, 0), (1, 0, 0)),
    "rechts": ((IX_L, 0.0), (0, 1, 0), (-1, 0, 0)),
    "vorn": ((0.0, IV_L), (1, 0, 0), (0, 1, 0)),
    "hinten": ((0.0, IH_L), (1, 0, 0), (0, -1, 0)),
}


def baue_wappenbanner():
    """Stadthof: hochkantes Wappenbanner (Holztafel 0,55 x 1,29 mit Bodenleiste und Querholz oben, zusammen 1,45 m) mit drei Hausschilden in voller
    Groesse (klein 0,284 x 0,347 / gross 0,363 x 0,443 samt Rahmen, Reihenfolge klein-gross-klein, Abstaende 3,8 cm), unter der Balkendecke (z 0,60..2,05)."""
    c = Teil("Schmuck_Wappenwand", BI, saat=131)
    (wx, wy), eu, n = _WAENDE[BANNER["wand"]]
    eu, n = Vector(eu), Vector(n)
    ev = Vector((0, 0, 1))
    o = Vector((wx, wy, 0.0)) + eu * BANNER["s"]
    P = lambda a, t, z: o + eu * a + n * t + ev * z
    def kasten(a0, a1, t0, t1, z0, z1, ohne_n=True):
        ecken = [P(a0, t0, z0), P(a1, t1, z1)]
        mn = (min(e.x for e in ecken), min(e.y for e in ecken), z0); mx = (max(e.x for e in ecken), max(e.y for e in ecken), z1)
        w = {(1, 0): "-x", (-1, 0): "+x", (0, 1): "-y", (0, -1): "+y"}[(round(n.x), round(n.y))]
        c.kasten(S_, mn, mx, "bohlen" if t1 - t0 > 0.05 else "balken", ohne=(w,), laengs="z")
    ZU, ZO = 0.60, 2.05                      # Unterkante Bodenleiste, Oberkante Querholz
    B2 = 0.275                               # halbe Tafelbreite
    kasten(-B2, B2, 0.015, 0.075, ZU + 0.08, ZO - 0.08)                       # Tafel 6 cm tief, Rueck 1,5 cm vor der Wand
    for a in (-B2 - 0.015, B2 - 0.045):                                       # zwei Pfosten
        kasten(a, a + 0.06, 0.075, 0.100, ZU + 0.08, ZO - 0.08)
    kasten(-B2 - 0.015, B2 + 0.015, 0.075, 0.100, ZU, ZU + 0.08)              # Bodenleiste
    kasten(-B2 - 0.025, B2 + 0.025, 0.075, 0.100, ZO - 0.08, ZO)              # Querholz oben (0,60 breit)
    hoehen = (0.347, 0.443, 0.347)
    gaps = (ZO - 0.08 - (ZU + 0.08) - sum(hoehen)) / (len(hoehen) + 1)
    zt = ZO - 0.08 - gaps
    for k, h in enumerate(hoehen):
        gg = 0.36 if k != 1 else 0.46
        zmitte = zt - h / 2
        zt -= h + gaps
        mitte = P(0, 0, zmitte + 0.01 * gg)    # der Umriss reicht von y -0,44 bis +0,42: Mitte um 0,01*gg nach oben verschoben
        g1.prisma(c, "Innen", [(a * 1.16 * gg, b * 1.12 * gg) for a, b in g1.SCHILD], mitte, eu, ev, n, 0.100, 0.115, "balken")
        g1.prisma(c, "Hausfarbe", [(a * gg, b * gg) for a, b in g1.SCHILD], mitte, eu, ev, n, 0.115, 0.135, "balken", farbe=(1.0, 1.0, 1.0, 1.0))
    return c


def z_stauchen(teil, k, ab=None):
    """Staucht ein Teil in z um den Faktor k (ab dem Fussboden): z -> ZB + (z - ZB) * k (Moebel in Halblingshoehe)."""
    ab = ZB if ab is None else ab
    for fl in teil.flaechen:
        for p in fl[0]: p.z = ab + (p.z - ab) * k
    return teil


def z_senken(teil, dz, ab, dy=0.0):
    """Verschiebt alle Flaechen, deren Schwerpunkt ueber `ab` liegt, um dz in z (und dy in y): Tellerbord, Zwiebelzoepfe haengen tiefer."""
    for fl in teil.flaechen:
        if sum(p.z for p in fl[0]) / len(fl[0]) > ab:
            for p in fl[0]:
                p.z += dz
                p.y += dy
    return teil


def moebel(IX, IH):
    rechts = (IX_L - g1.IX, IH_L - g1.IH)
    herd = s1.versetze(g1.baue_herd(), t=rechts)
    vorrat = z_senken(g1.baue_vorrat(), -0.40, 1.40, dy=0.10)       # Zwiebelzoepfe und Kraeuter haengen tiefer (Halblingshoehe) und 10 cm weiter hinten (Platz fuer das Wappenbanner)
    vorrat.flaechen = [fl for fl in vorrat.flaechen if sum(p.y for p in fl[0]) / len(fl[0]) < 0.80]
    s1.versetze(vorrat, t=rechts)
    lage = (((0, 1), (-1, 0)), (0.0, IH_L - g1.IX))
    tisch = s1.versetze(g1.baue_tisch(), *lage)
    gegen = [g1.baue_truhe()] + [s1.versetze(f(), *lage) for f in (g1.baue_familienbuch, g1.baue_bauplan, g1.baue_werkzeug, g1.baue_geldkassette)]
    links = (-(IX_L - g1.IX), 0.0)
    apotheke = g1.baue_hausapotheke()
    waechter = s1.teile_auf(g1.baue_hauswaechter(), lambda m: "schemel" if m.x > -0.6 else "rest")
    s1.versetze(z_stauchen(waechter["rest"], 0.74), t=links)      # Hellebarde 1,60 statt 2,15 m, Laterne tiefer
    w = s1.zusammen("Einrichtung_Hauswaechter", waechter.values())
    return [herd, vorrat, tisch], gegen, [apotheke, w], lage


def anker_innen(H, tuer_mitten, lage, zc, sm):
    A = s1.Anker
    kx0, kx1, ky0, ky1 = g1.KAMIN
    dxr, dyr = IX_L - g1.IX, IH_L - g1.IH
    an_rueckwand = lambda x, y: (lage[0][0][0] * x + lage[0][0][1] * y + lage[1][0], lage[0][1][0] * x + lage[0][1][1] * y + lage[1][1])
    tm = (sm.FENSTER[0][1][0] + sm.FENSTER[0][1][1]) / 2
    auge, ziel = (-2.4, 1.9, ZB + AUGE_Z), (0.9, -1.2, ZB + 0.95)       # Halbling: von hinten links in die Stube (Augenhoehe 1,02 m)
    liste = [
        A("Blick_Auge", auge), A("Blick_Ziel", ziel),
        A("Licht_Herd", ((kx0 + kx1) / 2 - 0.35 + dxr, (ky0 + ky1) / 2 + dyr, 0.95)), A("Licht_Raum", (0.0, auge[1], zc - 0.35)),
        A("Feuer_Herd", ((kx0 + kx1) / 2 - 0.18 + dxr, (ky0 + ky1) / 2 + dyr, 0.53)),
        A("Tuer_Innen", (tm, IV_L, ZB + 0.9)),
        A("Platz_Oberhaupt", (*an_rueckwand(g1.BANK_X, g1.TISCH[2] + 0.52), ZB), "nord", haltung="sitzt", rolle="oberhaupt", sitzhoehe=g1.SITZ_HOEHE),
        A("Platz_Partner", (1.3 + dxr, ky0 - 0.3 - 0.42 + dyr, ZB), "ost", haltung="ruehrt", rolle="partner"),
        A("Platz_Kind_1", (*an_rueckwand(g1.BANK_X, g1.TISCH[2] + 0.90), ZB), "nord", haltung="sitzt", rolle="kind", sitzhoehe=g1.SITZ_HOEHE),
        A("Platz_Kind_2", (*an_rueckwand(*g1.SCHEMEL), ZB), "west", haltung="sitzt", rolle="kind", sitzhoehe=g1.SITZ_HOEHE),
        A("Platz_Kind_3", (g1.HERDSCHEMEL[0] + dxr, g1.HERDSCHEMEL[1] + dyr, ZB), "ost", haltung="sitzt", rolle="kind", sitzhoehe=g1.SITZ_HOEHE),
        A("Platz_Kind_4", (0.2, 0.2, ZB), "nord", haltung="spielt", rolle="kind"),
    ]
    for raum, m in tuer_mitten.items():
        liste.append(A(f"Tuer_Wohnstube_{raum}", tuple(m), ziel=raum, breite=0.90, hoehe=1.70, achse="z", blatt="Gang"))
    return liste


def stube_schreiben(H, opt):
    """Baut die Wohnstube und schreibt <ziel>/wohnhaus_halbling_s<stufe>_g1_innen.glb."""
    import bpy
    stufe = H.stufe
    st = H.S["stube"]
    xc = (st["x0"] + st["x1"]) / 2
    dy = st["y0"] - IV_L
    zc = H.S["z_eg_decke"]
    B.neue_szene()
    g1.Z_HAUBE = ZB + 1.40                                           # v4: Herdhaube 1,40 m ueber dem Fussboden (Menschen 1,80)
    s23.BEHANG.update(unten=0.35, oben=1.15)                          # v4: Wandbehang niedriger (Menschen 0,62..1,68)
    HS.masse_anlegen(3)                                              # Tisch 0,56 / Sitz 0,30 (g1.TISCH_HOEHE, g1.SITZ_HOEHE)
    a_apo, a_plan = g1.baue_hausapotheke, g1.baue_bauplan            # Greifhoehe wie Stufe 1 (HB.APOTHEKE_TIEFER, HB.BAUPLAN_TIEFER)
    g1.baue_hausapotheke = lambda: s1.versetze(a_apo(), t=(0.015, 0.0), dz=-HB.APOTHEKE_TIEFER)
    g1.baue_bauplan = lambda: s1.versetze(a_plan(), dz=-HB.BAUPLAN_TIEFER)
    sm = _schnittstelle(H, xc, dy)
    s23.M, s23.IX, s23.IV, s23.IH, s23.ZB = sm, IX_L, IV_L, IH_L, ZB
    s23.DX_RECHTS, s23.DY_RECHTS = IX_L - g1.IX, IH_L - g1.IH
    s23.LICHT_DECKE = False
    innen = {"Innen": B.g1.stoff("Innen", BLATT), "Innenglas": B.g1.stoff("Innenglas", farbe=(0.55, 0.62, 0.6), alpha=0.16, rauheit=0.15),
             "Hausfarbe": B.g1.stoff("Hausfarbe", farbe=(0.55, 0.12, 0.10)),
             "Behang": B.g1.stoff("Behang", farbe=(0.557, 0.165, 0.141)), "Behangsaum": B.g1.stoff("Behangsaum", farbe=(0.334, 0.099, 0.085))}
    m_raum, gegen, einr, lage = moebel(IX_L, IH_L)
    raum_t, fs_t = baue_raum(H, xc, dy, zc), baue_fensterseiten(H, xc, dy, zc)
    S23_IX = s23.IX
    HS.feuerstelle(m_raum + [raum_t, fs_t])                          # Feuerstelle ganz aus Stein (Regel der Halblinge)
    raum = [raum_t, fs_t, baue_decke(zc), z_senken(s23.baue_schmuck(), -0.35, ZB + 1.0)] + m_raum        # Tellerbord 0,35 tiefer
    if stufe == 5: raum.append(baue_wappenbanner())
    zt, tuer_mitten = s23.baue_zimmertueren()
    einrichtung = einr + [baue_hauswappen_klein(zc), z_stauchen(s23.baue_vorratskammer(), 0.84), z_stauchen(s23.baue_stube(), 0.80), s23.baue_riegel()] + zt + [z_stauchen(s23.baue_kueche(), 0.84), s23.baue_hund()]
    glas = Teil("Glas", BI, saat=7)
    vorn, links = _gruppen(H, xc, dy)
    for a0, a1, z0, z1 in vorn[:-1]:
        x0, x1 = a0 - IX_L, a1 - IX_L
        glas.vieleck("Innenglas", [(x0, IV_L - 0.004 - 0.11, z0), (x1, IV_L - 0.004 - 0.11, z0), (x1, IV_L - 0.004 - 0.11, z1), (x0, IV_L - 0.004 - 0.11, z1)], [(0, 1), (1, 1), (1, 0), (0, 0)], zu=(0, 0, 1.4))
    for a0, a1, z0, z1 in links:
        y0, y1 = a0 + IV_L, a1 + IV_L
        glas.vieleck("Innenglas", [(-IX_L - 0.004 - 0.11, y0, z0), (-IX_L - 0.004 - 0.11, y1, z0), (-IX_L - 0.004 - 0.11, y1, z1), (-IX_L - 0.004 - 0.11, y0, z1)], [(0, 1), (1, 1), (1, 0), (0, 0)], zu=(0, 0, 1.4))
    raum.append(s23.baue_wandbehang())
    anker = anker_innen(H, tuer_mitten, lage, zc, sm)
    alle = raum + einrichtung + gegen + [glas]
    s1.versetze(alle, t=(xc, dy))
    for a in anker: a.versetze(t=(xc, dy))
    s23.IH = IH_L + dy
    z = {t.name: t.dreiecke() for t in alle}
    print("DREIECKE Stube:", {k: v for k, v in z.items() if v > 0}, "Summe", sum(z.values()))
    o_raum = [t.objekt(innen, mit_farbe=False) for t in raum]
    o_einr = [t.objekt(innen, mit_farbe=False) for t in einrichtung + gegen]
    o_glas = glas.objekt(innen, mit_farbe=False)
    B.ao_backen([(o_raum, []), (o_einr, o_raum)], "wohnhaus_halbling_innen", f"wohnhaus_halbling_s{stufe}_g1", B.ao_ordner(opt), mit_ao="ohne-ao" not in opt)
    skelett = s23.behang_skelett(o_raum, xc)
    ao = [a.objekt() for a in anker]
    B.g1.exportiere(o_raum + o_einr + [o_glas] + skelett + ao, os.path.join(B.g1.ZIEL_MODELL, f"wohnhaus_halbling_s{stufe}_g1_innen.glb"))
    if "bilder" in opt:
        from mathutils import Vector as V
        ordner = opt["bilder"]; os.makedirs(ordner, exist_ok=True)
        lampe = bpy.data.objects.new("Kontrolllampe", bpy.data.lights.new("Kontrolllampe", "POINT"))
        lampe.data.energy = 260; lampe.location = (xc, (st["y0"] + st["y1"]) / 2 - 0.3, zc - 0.5)
        bpy.context.scene.collection.objects.link(lampe)
        vor = f"halbling_s{stufe}_stube_"
        kb = B.g1.kontrollbild
        a = next(x for x in anker if x.name == "Blick_Auge").ort; zl = next(x for x in anker if x.name == "Blick_Ziel").ort
        tm = next(x for x in anker if x.name.startswith("Tuer_Wohnstube")).ort
        kb(os.path.join(ordner, vor + "blick.jpg"), tuple(a), tuple(zl), brennweite=14)
        kb(os.path.join(ordner, vor + "zimmertuer.jpg"), tuple(a), tuple(V(tm)), brennweite=16)
        kb(os.path.join(ordner, vor + "kamin.jpg"), (xc - 1.5, st["y0"] + 0.9, zc - 1.0), (st["x1"], (st["y0"] + st["y1"]) / 2 + 0.3, 1.2), brennweite=16)
        kb(os.path.join(ordner, vor + "links.jpg"), tuple(a), (st["x0"], (st["y0"] + st["y1"]) / 2, 1.3), brennweite=16)
        kb(os.path.join(ordner, vor + "oben.jpg"), (xc + 1.2, st["y0"] - 3.3, zc + 3.6), (xc, (st["y0"] + st["y1"]) / 2 - 0.2, 0.7), brennweite=18, verbergen=["Decke"])
    return z
