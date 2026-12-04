"""Neubau der Gebaeude: Wohnhaus Mensch, Stufe 4 (Stadtpalais) und Stufe 5 (Stadthof) - Huelle, Wohnstube, Raeume.

    blender -b --factory-startup --python tools/modelle/neubau/wohnhaus_mensch_s45.py -- --stufe=4|5 [--ziel=<ordner>] [--ao=<ordner>]
            [--ohne-ao] [--nur=huelle|stube|alles] [--bilder=<ordner>]


Schreibt <ziel>/wohnhaus_mensch_s<stufe>_g1.glb (Knoten Haus, Dach, Scheiben, Wappen, Fahne, Leerstand, Geruest, Anker_Tuer, Anker_Schornstein)
und <ziel>/wohnhaus_mensch_s<stufe>_g1_innen.glb (Wohnstube gross, im Spiel „InteriorRoot“). Hinterzimmer und Bibliothek: raeume_s45.py.
Masse: wohnhaus_mensch_s45_masse.py. Bauteile: wohnhaus_s45_teile.py, Unterbau: wohnhaus_s45_basis.py.

Stadtpalais (s4): Patrizierhaus mit zwei Treppengiebeln (Quader aus Haustein ueber Bruchsteinsockel), drei Geschosse, Utlucht rechts im
1. Obergeschoss, Rundbogenportal links, Treppenturm hinten links, zwei Schlote. Stadthof (s5): Koelner Hofanlage - Haupthaus mit breitem
Treppengiebel, Torbau mit Durchfahrt, Strassenmauer, Hof mit Brunnen, Stall. Gleiche Trimsheets, Stoffe und Masstab wie Stufe 3.
"""
import math
import os
import sys

import bpy
from mathutils import Vector

HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HIER)
import wohnhaus_s45_basis as B                                     # noqa: E402
import wohnhaus_s45_teile as TL                                    # noqa: E402
import wohnhaus_mensch_s45_masse as M                              # noqa: E402
from netzbau import Teil                                           # noqa: E402
from trimsheet import BAENDER_AUSSEN as BA                          # noqa: E402
from wohnhaus_s45_teile import (Wand, Fenster, fenster_paar, WERK, ROH, STEIN, HOLZ, SCHIEFER, FIRST, WERK_LAGE)  # noqa: E402

EZ = Vector((0, 0, 1))
ZB = M.Z_BODEN
DAECHER = {4: 2, 5: 1}            # Zahl der Satteldaecher (Doppelgiebel beim Stadtpalais)


class Haus:
    """Der Hauskoerper (Haupthaus) einer Stufe: Waende, Fenster, Giebel, Dach, Anbauten. Sammelt die Teile Haus/Dach/Scheiben."""

    def __init__(self, stufe):
        self.stufe = stufe
        self.S = M.STUFEN[stufe]
        S = self.S
        self.x0, self.x1, self.y0, self.y1 = S["x0"], S["x1"], S["y0"], S["y1"]
        self.h, self.d, self.sch = Teil("Haus", BA, saat=11), Teil("Dach", BA, saat=23), Teil("Scheiben", BA, saat=5)
        b, t = self.x1 - self.x0, self.y1 - self.y0
        self.W = {"vorn": Wand((self.x0, self.y0), (1, 0), b, (0, -1)), "hinten": Wand((self.x0, self.y1), (1, 0), b, (0, 1)),
                  "links": Wand((self.x0, self.y0), (0, 1), t, (-1, 0)), "rechts": Wand((self.x1, self.y0), (0, 1), t, (1, 0))}
        self.fenster = []                       # (Wandname, Fenster)
        self.neigung = M.tan_dach(stufe)
        self.hw = b / (2 * DAECHER[stufe])      # halbe Dachspanne
        self.portal = None
        self.erker = None
        self.sperr = (S["torbau"]["y1"] - self.y0) if "torbau" in S else 0.0

    # ── Fensterplan ───────────────────────────────────────────────────────────────────────────────────────────────
    def etagen(self):
        S = self.S
        return [("eg", ZB, S["z_eg_decke"]), ("og1", S["z_og1"], S["z_og1_decke"]), ("og2", S["z_og2"], S["z_og2_decke"])]

    def plan(self):
        S, W = self.S, self.W
        fz = M.FENSTER_Z_REL
        eg_z = (ZB + 0.95, ZB + 2.10)
        def f(wand, form, mitte, z0, z1, **kw):
            w = W[wand]
            s = (mitte - w.o[0]) if w.e[0] else (mitte - w.o[1])
            self.fenster.append((wand, Fenster(w, fenster_paar(s, M.LICHT, M.PFEILER, 2 if form == "paar" else 1), z0, z1, **kw)))
        # Gassenseite
        for art, x in S["eg_fenster"]: f("vorn", art, x, *eg_z)
        for g, zb, _ in self.etagen()[1:]:
            for ach in S["achsen"]:
                art, x = ach[0], ach[1]
                if len(ach) > 2 and g not in ach[2]: continue
                kw = {}
                if g == "og1" and self.stufe == 4 and abs(x - S["utlucht"]["sm"]) < 0.01: kw = dict(art="offen", ohne_gewaende=True, ohne_kreuz=True)
                f("vorn", art, x, zb + fz[0], zb + fz[1], **kw)
        # Seiten und Rueckseite
        b = self.x1 - self.x0
        vorn1, rechts1 = M.modul_fenster_welt(self.stufe, 1)
        vorn2, rechts2 = M.modul_fenster_welt(self.stufe, 2)
        t0 = self.y0
        links_y = {4: {"eg": [0.2], "og1": [-0.6, 2.0], "og2": [-0.6, 2.0]}, 5: {"eg": [-0.6], "og1": [-0.6], "og2": [-0.6]}}[self.stufe]
        for g, zb, _ in self.etagen():
            z = eg_z if g == "eg" else (zb + fz[0], zb + fz[1])
            for y in links_y[g]: f("links", "einzel", y, *z)
        rechts_y = {4: {"eg": [-1.4, 1.9], "og1": [2.7], "og2": [2.7]}, 5: {"eg": [], "og1": [], "og2": []}}[self.stufe]
        for g, zb, _ in self.etagen():
            z = eg_z if g == "eg" else (zb + fz[0], zb + fz[1])
            for y in rechts_y[g]: f("rechts", "einzel", y, *z)
        for g, r in (("og1", rechts1), ("og2", rechts2)):
            (a, bb), (z0, z1) = r
            self.fenster.append(("rechts", Fenster(W["rechts"], [(a - t0, bb - t0)], z0, z1)))
        xs = [self.x0 + b * q for q in (0.25, 0.55, 0.85)]
        for g, zb, _ in self.etagen():
            z = eg_z if g == "eg" else (zb + fz[0], zb + fz[1])
            for x in (xs if g != "eg" else xs[1:]): f("hinten", "einzel", x, *z)

    # ── Mauern ────────────────────────────────────────────────────────────────────────────────────────────────────
    def waende(self):
        S, W, h = self.S, self.W, self.h
        for name, w in W.items():
            oeff = [l for wn, fz_ in self.fenster if wn == name for l in fz_.loecher()]
            if name == "vorn":
                s0 = self.portal_s
                oeff = oeff + [self.portal_loch]
            TL.steinwand(h, w, -0.10, S["sockel"], [o for o in oeff if o[2] < S["sockel"]], band=ROH, kurs=None, laibung=False)
            TL.steinwand(h, w, S["sockel"], S["traufe"], oeff, band=WERK, kurs=WERK_LAGE, laibung=True)
            # Gurtgesimse auf den Geschossen (Vorderseite stark, Seiten und Rueckseite schlank); an der linken Wand des Stadthofs
            # entfaellt, was im Torbau steckt (sperr = Laenge der Wand vom Torbau verdeckt)
            sperr = self.sperr if name == "links" else 0.0
            for zg in (S["z_eg_decke"], S["z_og1_decke"] + 0.075):
                e = 0.06 if name in ("vorn", "hinten") else 0.0
                TL.gesims(h, w, sperr - e, w.breite + e, zg - 0.06, zg + 0.09, vor=0.06)
            e = 0.08 if name in ("vorn", "hinten") else 0.0
            TL.gesims(h, w, sperr - e, w.breite + e, S["traufe"] - 0.16, S["traufe"], vor=0.11)
            self.fries(w, sperr)
        self.eckquader()

    def fries(self, w, sperr=0.0):
        """Rundbogenfries unter dem Traufgesims (wie das Steinhaus, kleiner): Bogenreihe zwischen den Eckquadern."""
        S = self.S
        r = 0.17
        zk = S["traufe"] - 0.17 - r
        breite = w.breite - sperr
        n = int((breite - 1.1) / (2 * r))
        rand = (breite - n * 2 * r) / 2
        for k in range(n):
            TL.bogen_ring(self.h, w, sperr + rand + r + 2 * r * k, zk, r, 0.04, 0.05, WERK, seiten=5)

    def eckquader(self):
        """Eckquader (Laeufer und Binder im Wechsel, 4 cm vor der Mauer) an allen vier Ecken ueber dem Sockel."""
        S, W, h = self.S, self.W, self.h
        z, i = S["sockel"], 0
        while z < S["traufe"] - 0.30:
            zn = min(z + WERK_LAGE, S["traufe"] - 0.20)
            if any(z < zg + 0.09 and zn > zg - 0.06 for zg in (S["z_eg_decke"], S["z_og1_decke"] + 0.075)):      # unter und auf den Gurten stehen keine Quader (deckungsgleiche Flaechen)
                z, i = zn, i + 1
                continue
            lang = 0.55 if i % 2 == 0 else 0.28
            kurz = 0.28 if i % 2 == 0 else 0.55
            for name, links in (("vorn", True), ("vorn", False), ("hinten", True), ("hinten", False)):
                w = W[name]
                a, b = (0.0, lang) if links else (w.breite - lang, w.breite)
                TL.wkasten(h, w, a, b, 0.0, 0.04, z + 0.01, zn - 0.01, WERK, laengs=w.laengs)
            for name, vorn in (("links", True), ("links", False), ("rechts", True), ("rechts", False)):
                w = W[name]
                if name == "links" and vorn and self.sperr > 0: continue
                a, b = (0.04, kurz) if vorn else (w.breite - kurz, w.breite - 0.04)
                TL.wkasten(h, w, a, b, 0.0, 0.04, z + 0.01, zn - 0.01, WERK, laengs=w.laengs)
            z, i = zn, i + 1

    def fenster_teile(self):
        for _, f in self.fenster:
            TL.fenster_bauen(self.h, f)
        TL.scheiben_bauen(self.sch, [f for _, f in self.fenster])

    # ── Giebel, Dach ──────────────────────────────────────────────────────────────────────────────────────────────
    def giebel_breiten(self, n):
        S = self.S
        zt, zh = S["traufe"], S["giebel_hoehe"]
        first = zt + self.hw * self.neigung
        br = [self.hw]
        for k in range(1, n):
            br.append(min(self.hw, max((first + 0.15 - (zt + k * zh)) / self.neigung, 0.0) + 0.32))
        return br

    def giebel(self):
        S, W = self.S, self.W
        n, zh, zt = S["giebel_stufen"], S["giebel_hoehe"], S["traufe"]
        br = self.giebel_breiten(n)
        d_ = DAECHER[self.stufe]
        for name, dicke, fialen in (("vorn", S["dicke_vorn"], True), ("hinten", S["dicke_hinten"], False)):
            w = W[name]
            for i in range(d_):
                sc = self.hw * (2 * i + 1)
                lo = []
                if name == "vorn" or True:
                    fb = 0.62 if name == "vorn" else 0.5
                    fh = 0.95 if name == "vorn" else 0.75
                    z0 = zt + 0.80 if self.stufe == 4 else zt + 0.85
                    lo = [(sc - fb / 2, sc + fb / 2, z0, z0 + fh)]
                    if self.stufe == 5 and name == "vorn":
                        lo = [(sc - 1.55 - fb / 2, sc - 1.55 + fb / 2, z0, z0 + fh), (sc + 1.55 - fb / 2, sc + 1.55 + fb / 2, z0, z0 + fh),
                              (sc - fb / 2, sc + fb / 2, z0 + 0.9, z0 + 0.9 + fh)]
                TL.treppengiebel(self.h, w, sc, zt, n, zh, br, dicke, band=WERK, fenster=lo, fialen=fialen,
                                 ohne_fuss_seite=(i > 0, i < d_ - 1), fiale_hoch=0.30 if self.stufe == 4 else 0.26, fiale_helm=0.36 if self.stufe == 4 else 0.30)
                for a0, a1, c0, c1 in lo:
                    wd = Wand(w.o, w.e, w.breite, w.n, tiefe=dicke)
                    self.fenster.append((name + "_gb", Fenster(wd, [(a0, a1)], c0, c1, "fenster", ohne_gewaende=True, ohne_kreuz=True, tief=dicke / 2)))

    def dach(self):
        S, d, W = self.S, self.d, self.W
        zt = S["traufe"]
        yv, yh = self.y0 + S["dicke_vorn"] - 0.02, self.y1 - S["dicke_hinten"] + 0.02
        T = lambda a, b, z: Vector((b, a, z))
        n = DAECHER[self.stufe]
        for i in range(n):
            b0, b1 = self.x0 + 2 * self.hw * i, self.x0 + 2 * self.hw * (i + 1)
            ue_ = 0.38 if self.stufe == 4 else 0.30        # Stadthof: knapper, der Platz endet bei x = 8
            ueber = (ue_ if i == 0 else 0.0, ue_ if i == n - 1 else 0.0)
            TL.sattel_dach(d, T, yv, yh, b0, b1, zt, self.neigung, ueber=ueber, ortgang=(0.0, 0.0), ortgang_brett=(False, False),
                           stirn_ende=(True, True), weg=Vector(((b0 + b1) / 2, (yv + yh) / 2, zt - 4)))
        for i in range(1, n):
            TL.kehle(d, T, yv, yh, self.x0 + 2 * self.hw * i, zt)
        self.first = zt + self.hw * self.neigung + 0.10

    # ── Anbauten ──────────────────────────────────────────────────────────────────────────────────────────────────
    def portal_bauen(self):
        S = self.S
        w = self.W["vorn"]
        sm = S["portal"] - w.o[0]
        zk = ZB + 2.05
        self.portal_s = sm
        self.portal_x = S["portal"]
        r = 0.50
        self.portal_loch = (sm - r, sm + r, ZB, zk + r)
        TL.portal_rundbogen(self.h, w, sm, 2 * r, ZB, zk, stufen=3)

    def turm(self):
        S = self.S
        mx, my, r = S["turm"]
        TL.turm_achteck(self.h, self.h, mx, my, r, 0.0, S["traufe"] + (1.7 if self.stufe == 4 else 1.4), 2.4 if self.stufe == 4 else 2.2)
        self.turm_top = S["traufe"] + (1.7 if self.stufe == 4 else 1.4) + (2.4 if self.stufe == 4 else 2.2)
        # Schlitzfenster (Glas) an drei Seiten in drei Hoehen
        a = math.radians(22.5)
        for hz in (2.0, 4.6, 7.2):
            for k in (1, 2, 3):          # nach hinten und Westen: der Turm sitzt hinten links
                ang = math.pi / 8 + 2 * math.pi * k / 8
                nx, ny = math.cos(ang), math.sin(ang)
                px, py = mx + (r * math.cos(math.pi / 8) + 0.012) * nx, my + (r * math.cos(math.pi / 8) + 0.012) * ny
                tx, ty = -ny, nx
                pts = [Vector((px - tx * 0.10, py - ty * 0.10, hz)), Vector((px + tx * 0.10, py + ty * 0.10, hz)),
                       Vector((px + tx * 0.10, py + ty * 0.10, hz + 0.65)), Vector((px - tx * 0.10, py - ty * 0.10, hz + 0.65))]
                self.sch.vieleck("Fenster", pts, [(0, 1), (0.2, 1), (0.2, 0.3), (0, 0.3)], weg_von=Vector((mx, my, hz)))

    def utlucht(self):
        S = self.S
        u = S["utlucht"]
        w = self.W["vorn"]
        sm = u["sm"] - w.o[0]
        zb = S["z_og1"]
        fz = M.FENSTER_Z_REL
        erg = TL.utlucht(self.h, self.h, w, sm, u["breite"], u["tief"], zb + 0.18, S["z_og1_decke"],
                         [(fenster_paar(u["breite"] / 2, M.LICHT, M.PFEILER, 2), zb + fz[0], zb + fz[1])], f_seite=(zb + fz[0] + 0.05, zb + fz[1] - 0.05, 0.5), dach_hoehe=0.75)
        for f in erg: self.fenster.append(("erker", f))

    def schlote(self):
        S = self.S
        n = DAECHER[self.stufe]
        self.schlot_oben = None
        self.schlote_oben = []
        for i in range(n):
            xm = self.x0 + self.hw * (2 * i + 1)
            ym = self.y1 - 1.6 if self.stufe == 4 else self.y1 - 1.5
            zf = S["traufe"] + self.hw * self.neigung
            TL.schlot(self.h, xm - 0.42, xm + 0.42, ym - 0.32, ym + 0.32, zf - 0.55, zf + 0.85, band=WERK if False else ROH)
            self.schlot_oben = (xm, ym, zf + 0.85 + 0.12)
            self.schlote_oben.append(self.schlot_oben)

    # ── Zusatzteile ───────────────────────────────────────────────────────────────────────────────────────────────
    def wappen(self):
        import wohnhaus_mensch_s1_g1 as g1
        w = Teil("Wappen", BA, saat=61)
        x = self.S["portal"] - 0.0
        g = 0.55
        z = M.Z_BODEN + (3.15 if self.stufe == 4 else 2.6) + 0.45 + 0.43 * g if False else (self.S["z_eg_decke"] + 0.20 + 0.44 * g)
        y = self.y0
        o = (x, y, z)
        g1.prisma(w, "Fachwerk", [(a * 1.16 * g, b * 1.12 * g) for a, b in g1.SCHILD], o, (1, 0, 0), (0, 0, 1), (0, -1, 0), 0.0, 0.045, "balken_c")
        g1.prisma(w, "Hausfarbe", [(a * g, b * g) for a, b in g1.SCHILD], o, (1, 0, 0), (0, 0, 1), (0, -1, 0), 0.045, 0.075, "farbholz", farbe=(1.0, 1.0, 1.0, 1.0))
        return w

    def fahne(self):
        f = Teil("Fahne", BA, saat=67)
        n = DAECHER[self.stufe]
        x = self.x0 + self.hw if self.stufe == 4 else self.x0 + self.hw
        y = self.y0 + self.S["dicke_vorn"] + 0.55
        z = self.first - 0.45
        hoehe = 1.30
        f.stab("Holz", (x, y, z), (x, y, z + hoehe), 0.08, "balken_a")
        f.kasten("Eisen", (x - 0.07, y - 0.07, z + hoehe - 0.02), (x + 0.07, y + 0.07, z + hoehe + 0.12), "eisen")
        tuch = [(0, 0), (1.15, 0.05), (0.90, 0.34), (1.15, 0.64), (0, 0.64)]
        o = Vector((x + 0.04, y, z + hoehe - 0.72))
        for t in (-0.015, 0.015):
            f.vieleck("Hausfarbe", [o + Vector((u, t, v)) for u, v in tuch], [(0.1, 0.8)] * 5, weg_von=o + Vector((0.6, -t, 0.36)))
        for (au, av), (bu, bv) in zip(tuch, tuch[1:] + tuch[:1]):
            f.vieleck("Hausfarbe", [o + Vector((au, -0.015, av)), o + Vector((bu, -0.015, bv)), o + Vector((bu, 0.015, bv)), o + Vector((au, 0.015, av))],
                      [(0.1, 0.8)] * 4, weg_von=o + Vector((0.6, 0, 0.36)))
        return f

    def leerstand(self):
        l = Teil("Leerstand", BA, saat=71)
        for name, f in self.fenster:
            if name.endswith("_gb") or name == "erker": continue
            w = f.w
            if f.art == "offen": continue
            for a, b in f.spannen:
                l.brett("Fachwerk", w.P(a - 0.1, f.z0 + 0.05), w.P(b + 0.1, f.z1 - 0.08), 0.15, w.nv, "planken", tiefe=0.13)
                l.brett("Fachwerk", w.P(a - 0.1, f.z1 - 0.02), w.P(b + 0.1, f.z0 + 0.12), 0.15, w.nv, "planken", tiefe=0.155)
        w = self.W["vorn"]
        sm = self.portal_s
        for z in (ZB + 0.55, ZB + 1.05, ZB + 1.6):
            l.brett("Fachwerk", w.P(sm - 0.66, z - 0.06), w.P(sm + 0.66, z + 0.07), 0.17, w.nv, "planken", tiefe=0.12)
        for (wd, s0, s1_, z0, z1, hz) in getattr(self, "leer_extra", []):      # Stufe 5: Torbau (Durchfahrt) und Stall (Tore) liegen auch brach
            for z in hz:
                l.brett("Fachwerk", wd.P(s0 - 0.12, z - 0.06), wd.P(s1_ + 0.12, z + 0.07), 0.17, wd.nv, "planken", tiefe=0.12)
        return l

    def geruest(self):
        g = Teil("Geruest", BA, saat=73)
        S = self.S
        yi, ya = self.y0 - 0.30, self.y0 - 1.10
        xs = (self.x0 - 0.1, (self.x0 + self.x1) / 2, self.x1 + 0.1)
        hoch = S["traufe"] + 0.5
        eb = (S["z_eg_decke"] + 0.20, S["z_og1_decke"] + 0.25, S["z_og2_decke"] + 0.20)
        for x in xs:
            g.stab("Fachwerk", (x, yi, 0), (x, yi, hoch), 0.09, "balken_a")
            g.stab("Fachwerk", (x, ya, 0), (x, ya, hoch + 0.7), 0.09, "balken_a")
        for z in eb:
            for x in xs:
                g.stab("Fachwerk", (x, yi - 0.05, z - 0.07), (x, ya + 0.05, z - 0.07), 0.08, "balken_b")
            g.kasten("Fachwerk", (xs[0] - 0.15, ya + 0.08, z), (xs[-1] + 0.15, yi - 0.08, z + 0.05), "planken", laengs="x")
            g.stab("Fachwerk", (xs[0], ya, z + 0.95), (xs[-1], ya, z + 0.95), 0.06, "balken_a")
        g.stab("Fachwerk", (xs[0], ya, 0.1), (xs[1], ya, eb[0] - 0.1), 0.07, "balken_c")
        g.stab("Fachwerk", (xs[1], ya, eb[0] + 0.1), (xs[2], ya, eb[1] - 0.1), 0.07, "balken_c")
        for (xa, xb, yfront, hoch_) in getattr(self, "geruest_extra", []):      # Stufe 5: auch vor dem Torbau
            yi2, ya2 = yfront - 0.30, yfront - 1.10
            for x in (xa - 0.1, xb + 0.1):
                g.stab("Fachwerk", (x, yi2, 0), (x, yi2, hoch_), 0.09, "balken_a")
                g.stab("Fachwerk", (x, ya2, 0), (x, ya2, hoch_ + 0.5), 0.09, "balken_a")
            for z in (2.4, 4.6):
                for x in (xa - 0.1, xb + 0.1):
                    g.stab("Fachwerk", (x, yi2 - 0.05, z - 0.07), (x, ya2 + 0.05, z - 0.07), 0.08, "balken_b")
                g.kasten("Fachwerk", (xa - 0.25, ya2 + 0.08, z), (xb + 0.25, yi2 - 0.08, z + 0.05), "planken", laengs="x")
                g.stab("Fachwerk", (xa - 0.1, ya2, z + 0.95), (xb + 0.1, ya2, z + 0.95), 0.06, "balken_a")
        fx = self.x1 - 1.4
        fuss, kopf = Vector((fx, ya - 0.55, 0)), Vector((fx, ya + 0.02, eb[0] - 0.2))
        for dx in (-0.2, 0.2):
            g.stab("Fachwerk", fuss + Vector((dx, 0, 0)), kopf + Vector((dx, 0, 0)), 0.05, "balken_a")
        for i in range(7):
            p = fuss.lerp(kopf, (i + 0.7) / 7.6)
            g.stab("Fachwerk", p + Vector((-0.2, 0, 0)), p + Vector((0.2, 0, 0)), 0.04, "balken_b")
        return g


def bau_huelle(stufe, opt, schreiben=True):
    """Baut die Huelle (Haupthaus; Stufe 5 mit Hofanlage) und schreibt die GLB (schreiben=False: nur die Daten fuer die Stube)."""
    B.neue_szene()
    S = M.STUFEN[stufe]
    stoffe = B.aussen_stoffe("trim_s3")
    H = Haus(stufe)
    H.portal_bauen()
    H.plan()
    if stufe == 4: H.utlucht()
    H.waende()
    H.fenster_teile()
    H.giebel()
    H.dach()
    H.turm()
    H.schlote()
    erweitert = None
    if stufe == 5:
        import wohnhaus_mensch_s5_hof as HOF
        erweitert = HOF.hof_bauen(H)
    wappen, leerstand, geruest = H.wappen(), H.leerstand(), H.geruest()
    fahne = H.fahne()
    H.sch.vieleck  # (Scheiben sind fertig)
    # Scheiben aller Giebelfenster
    TL.scheiben_bauen(H.sch, [f for n, f in H.fenster if n.endswith("_gb")])
    name = f"wohnhaus_mensch_s{stufe}_g1"
    if not schreiben: return H, None
    xm, ym, zm = H.schlote_oben[0]
    from wohnhaus_mensch_s1 import Anker
    anker = [Anker("Anker_Tuer", (H.portal_x, H.y0 - 0.2, ZB + 0.02)), Anker("Anker_Schornstein", (xm, ym, zm + 0.3))]
    for k, (xs_, ys_, zs_) in enumerate(H.schlote_oben[1:]):
        anker.append(Anker("Anker_Schornstein_%d" % (k + 2), (xs_, ys_, zs_ + 0.3)))
    print("UMRISS Huelle: x %.2f..%.2f, y %.2f..%.2f, z bis %.2f" % B.xyz_umriss([H.h, H.d]))
    z = B.huelle_schreiben(name, f"wohnhaus_mensch_s45", [H.h, H.d], H.sch, [wappen, leerstand, geruest], fahne, anker, stoffe, opt)
    return H, z


def main():
    opt = B.optionen()
    stufe = int(opt.get("stufe", "4"))
    if stufe not in (4, 5): raise SystemExit("--stufe=<4|5>")
    print(M.tabelle(stufe))
    nur = opt.get("nur", "alles")
    H, z = bau_huelle(stufe, opt, schreiben=nur in ("alles", "huelle"))
    if nur in ("alles", "stube"):
        import wohnhaus_mensch_s45_stube as ST
        ST.stube_schreiben(H, opt)


if __name__ == "__main__":
    main()
