"""Neubau der Gebaeude: Wohnhaus Halbling, Stufe 4 (Stadtpalais) und Stufe 5 (Stadthof) - Huelle, Wohnstube.

    blender -b --factory-startup --python tools/modelle/neubau/wohnhaus_halbling_s45.py -- --stufe=4|5 [--ziel=<ordner>] [--ao=<ordner>]
            [--ohne-ao] [--nur=huelle|stube|alles] [--bilder=<ordner>]


Schreibt <ziel>/wohnhaus_halbling_s<stufe>_g1.glb (Knoten Haus, Dach, Scheiben, Wappen, Fahne, Leerstand, Geruest, Anker_Tuer, Anker_Schornstein)
und <ziel>/wohnhaus_halbling_s<stufe>_g1_innen.glb (Wohnstube gross). Hinterzimmer und Bibliothek: raeume_halbling_s45.py.
Masse: wohnhaus_halbling_s45_masse.py. Bauteile: wohnhaus_s45_teile.py (gemeinsam, unveraendert) und wohnhaus_halbling_s45_teile.py (Halbling).

Stadtpalais (s4): Backsteinpalais mit drei Giebeln (Rundgiebel: Treppengiebel mit Rundkappen aus Werkstein, Ochsenauge), blauer Schiefer, Kupferfirst,
Werksteingewaende, Rundbogenportal mit Kupfervordach, Fensterlaeden in Hausfarbe. Stadthof (s5): Backsteinhof - Haupthaus mit einem Rundgiebel
(5 Stufen), Torhaus mit Rundbogen-Durchfahrt, Backsteinmauer, Scheune (Holzschindeln), Gemuesebeete und Brunnen im Hof; das Haupthaus steht rechts
im Platz (Regel W4). Blatt trim_s3_halbling, gleiche Stoffe wie Stufe 3.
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
import wohnhaus_halbling_s45_teile as HT                           # noqa: E402  (stellt auch die Dachlagen auf Schiefer blau um)
import wohnhaus_halbling_s45_masse as M                            # noqa: E402
from netzbau import Teil                                           # noqa: E402
from trimsheet import BAENDER_AUSSEN as BA                          # noqa: E402
from wohnhaus_s45_teile import (Wand, Fenster, fenster_paar, WERK, ROH, STEIN, HOLZ, SCHIEFER, FIRST, WERK_LAGE)  # noqa: E402

ZB = M.Z_BODEN
DAECHER = {4: 3, 5: 1}            # Zahl der Satteldaecher (Stadtpalais: drei Giebel nebeneinander)
BLATT = "trim_s3_halbling"
PORTAL_R, PORTAL_KAEMPFER = 0.45, ZB + 1.30      # v4: Halblingstuer 0,90 breit, 1,75 licht (Bogenscheitel 1,90 ueber Z 0)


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
        self.sperr = (S["torbau"]["y1"] - self.y0) if "torbau" in S else 0.0

    def etagen(self):
        S = self.S
        return [("eg", ZB, S["z_eg_decke"]), ("og1", S["z_og1"], S["z_og1_decke"]), ("og2", S["z_og2"], S["z_og2_decke"])]

    # -- Fensterplan ------------------------------------------------------------------------------------------------------------------
    def plan(self):
        S, W = self.S, self.W
        fz = M.FENSTER_Z_REL
        eg_z = (ZB + 0.80, ZB + 1.80)             # v4: Stubenfenster unter der Kassettendecke (Decke bei 2,25)
        def f(wand, form, mitte, z0, z1, **kw):
            w = W[wand]
            s = (mitte - w.o[0]) if w.e[0] else (mitte - w.o[1])
            self.fenster.append((wand, Fenster(w, fenster_paar(s, M.LICHT, M.PFEILER, 2 if form == "paar" else 1), z0, z1, **kw)))
        for art, x in S["eg_fenster"]: f("vorn", art, x, *eg_z)
        for g, zb, _ in self.etagen()[1:]:
            for art, x in S["achsen"]: f("vorn", art, x, zb + fz[0], zb + fz[1])
        b = self.x1 - self.x0
        vorn1, rechts1 = M.modul_fenster_welt(self.stufe, 1)
        vorn2, rechts2 = M.modul_fenster_welt(self.stufe, 2)
        t0 = self.y0
        for g, zb, _ in self.etagen():
            z = eg_z if g == "eg" else (zb + fz[0], zb + fz[1])
            for y in S["links_y"][g]: f("links", "einzel", y, *z)
            for y in S["rechts_y"][g]: f("rechts", "einzel", y, *z)
        for g, r in (("og1", rechts1), ("og2", rechts2)):
            (a, bb), (z0, z1) = r
            self.fenster.append(("rechts", Fenster(W["rechts"], [(a - t0, bb - t0)], z0, z1)))
        xs = [self.x0 + b * q for q in (0.25, 0.55, 0.80)]
        for g, zb, _ in self.etagen():
            z = eg_z if g == "eg" else (zb + fz[0], zb + fz[1])
            for x in (xs if g != "eg" else xs[1:]): f("hinten", "einzel", x, *z)

    # -- Mauern ------------------------------------------------------------------------------------------------------------------------
    def _gesims(self, w, sperr, e, z0, z1, vor, luecke=None):
        """Gesims an der Wand, bei `luecke` = (s0, s1) unterbrochen (Portal)."""
        a, c = sperr - e, w.breite + e
        if luecke is None:
            TL.gesims(self.h, w, a, c, z0, z1, vor=vor)
        else:
            TL.gesims(self.h, w, a, luecke[0], z0, z1, vor=vor)
            TL.gesims(self.h, w, luecke[1], c, z0, z1, vor=vor)

    def waende(self):
        S, W, h = self.S, self.W, self.h
        for name, w in W.items():
            oeff = [l for wn, fz_ in self.fenster if wn == name for l in fz_.loecher()]
            if name == "vorn": oeff = oeff + [self.portal_loch]
            TL.steinwand(h, w, -0.10, S["sockel"], [o for o in oeff if o[2] < S["sockel"]], band=WERK, kurs=WERK_LAGE, laibung=False)
            TL.steinwand(h, w, S["sockel"], S["traufe"], oeff, band=ROH, kurs=None, laibung=True)
            sperr = self.sperr if name == "links" else 0.0
            luecke = (self.portal_s - 0.85, self.portal_s + 0.85) if name == "vorn" else None
            e = 0.06 if name in ("vorn", "hinten") else 0.0
            self._gesims(w, sperr, e, S["z_eg_decke"] - 0.06, S["z_eg_decke"] + 0.09, 0.06, luecke)
            self._gesims(w, sperr, e, S["z_og1_decke"] + 0.075 - 0.06, S["z_og1_decke"] + 0.075 + 0.09, 0.06)
            e = 0.08 if name in ("vorn", "hinten") else 0.0
            TL.gesims(h, w, sperr - e, w.breite + e, S["traufe"] - 0.16, S["traufe"], vor=0.11)
        self.eckquader()

    def eckquader(self):
        """Eckquader aus Werkstein (Laeufer und Binder im Wechsel, 4 cm vor der Mauer) an allen vier Ecken ueber dem Sockel."""
        S, W, h = self.S, self.W, self.h
        z, i = S["sockel"], 0
        while z < S["traufe"] - 0.30:
            zn = min(z + WERK_LAGE, S["traufe"] - 0.20)
            if any(z < zg + 0.09 and zn > zg - 0.06 for zg in (S["z_eg_decke"], S["z_og1_decke"] + 0.075)):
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

    def laeden(self):
        """Fensterlaeden in Hausfarbe: je Luecke zwischen zwei Fenstergruppen der Gassenseite ein Laden, abwechselnd rechts des linken bzw. links des
        rechten Fensters (nur wenn Platz ist: Laden 0,26 m, Luft zum Nachbargewaende 5 cm)."""
        W = self.W["vorn"]
        for zr in sorted({round(f.z0, 2) for n, f in self.fenster if n == "vorn"}):
            gr = sorted([(f.spannen[0][0], f.spannen[-1][1], f) for n, f in self.fenster if n == "vorn" and round(f.z0, 2) == zr and f.art == "fenster"], key=lambda g: g[0])
            sperren = []
            if zr == round(ZB + 0.80, 2): sperren = [(self.portal_s - 0.72, self.portal_s + 0.72)]       # Portal mit Gewaende
            for i, (a, b, f) in enumerate(gr[:-1]):
                a2, b2, f2 = gr[i + 1]
                if a2 - b < 0.60: continue
                if any(s0 < a2 and s1 > b for s0, s1 in sperren): continue
                if i % 2 == 0:
                    HT.ladenpaar(self.h, W, a, b, f.z0, f.z1, links=False)
                else:
                    HT.ladenpaar(self.h, W, a2, b2, f2.z0, f2.z1, rechts=False)

    # -- Giebel, Dach -----------------------------------------------------------------------------------------------------------------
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
        for name, dicke in (("vorn", S["dicke_vorn"]), ("hinten", S["dicke_hinten"])):
            w = W[name]
            for i in range(d_):
                sc = self.hw * (2 * i + 1)
                lo = []
                if name == "hinten":
                    lo = [(sc - 0.25, sc + 0.25, zt + 0.80, zt + 1.55)]
                elif self.stufe == 5:
                    lo = [(sc - 1.4 - 0.31, sc - 1.4 + 0.31, zt + 0.75, zt + 1.70), (sc + 1.4 - 0.31, sc + 1.4 + 0.31, zt + 0.75, zt + 1.70)]
                kw = dict(band=ROH, fenster=lo, ohne_fuss_seite=(i > 0, i < d_ - 1))
                if name == "vorn":
                    HT.rundgiebel(self.h, w, sc, zt, n, zh, br, dicke, **kw)
                    top = zt + (n - 1) * zh + zh / 2
                    HT.ochsenauge(self.h, self.sch, w, sc, top, r=0.28 if self.stufe == 4 else 0.24, ring=0.10 if self.stufe == 4 else 0.09)
                else:
                    TL.treppengiebel(self.h, w, sc, zt, n, zh, br, dicke, fialen=False, **kw)
                for a0, a1, c0, c1 in lo:
                    wd = Wand(w.o, w.e, w.breite, w.n, tiefe=dicke)
                    self.fenster.append((name + "_gb", Fenster(wd, [(a0, a1)], c0, c1, "fenster", ohne_gewaende=True, ohne_kreuz=True, tief=dicke / 2)))

    def dach(self):
        S, d = self.S, self.d
        zt = S["traufe"]
        yv, yh = self.y0 + S["dicke_vorn"] - 0.02, self.y1 - S["dicke_hinten"] + 0.02
        T = lambda a, b, z: Vector((b, a, z))
        n = DAECHER[self.stufe]
        HT.dach_band("stroh_franse")
        for i in range(n):
            b0, b1 = self.x0 + 2 * self.hw * i, self.x0 + 2 * self.hw * (i + 1)
            ue_ = 0.38 if self.stufe == 4 else 0.30
            ueber = (ue_ if i == 0 else 0.0, ue_ if i == n - 1 else 0.0)
            TL.sattel_dach(d, T, yv, yh, b0, b1, zt, self.neigung, ueber=ueber, ortgang=(0.0, 0.0), ortgang_brett=(False, False),
                           stirn_ende=(True, True), weg=Vector(((b0 + b1) / 2, (yv + yh) / 2, zt - 4)))
        for i in range(1, n):
            TL.kehle(d, T, yv, yh, self.x0 + 2 * self.hw * i, zt)
        self.first = zt + self.hw * self.neigung + 0.10

    # -- Anbauten ---------------------------------------------------------------------------------------------------------------------
    def portal_bauen(self):
        S = self.S
        w = self.W["vorn"]
        sm = S["portal"] - w.o[0]
        self.portal_s, self.portal_x = sm, S["portal"]
        r = PORTAL_R
        self.portal_loch = (sm - r, sm + r, ZB, PORTAL_KAEMPFER + r)
        TL.portal_rundbogen(self.h, w, sm, 2 * r, ZB, PORTAL_KAEMPFER, stufen=3, stufe_band=WERK)
        # Kupfervordach ueber dem Portal (ueber Schlussstein und Gurt)
        HT.kupfer_vordach(self.d, w, sm, 1.7, 0.62, S["z_eg_decke"] + 0.20, S["z_eg_decke"] + 0.50)

    def schlote(self):
        S = self.S
        n = DAECHER[self.stufe]
        self.schlote_oben = []
        for i in range(n):
            xm = self.x0 + self.hw * (2 * i + 1)
            ym = self.y1 - 1.6 if self.stufe == 4 else self.y1 - 1.5
            zf = S["traufe"] + self.hw * self.neigung
            TL.schlot(self.h, xm - 0.42, xm + 0.42, ym - 0.32, ym + 0.32, zf - 0.55, zf + 0.85, band=ROH)
            self.schlote_oben.append((xm, ym, zf + 0.85 + 0.12))
        self.schlot_oben = self.schlote_oben[-1]

    # -- Zusatzteile ------------------------------------------------------------------------------------------------------------------
    def wappen(self):
        import wohnhaus_mensch_s1_g1 as g1
        w = Teil("Wappen", BA, saat=61)
        g = 0.55
        x = 0.0 if self.stufe == 4 else 3.8              # freie Stelle der Gassenwand: weder unter einem Laden noch ueber dem Vordach
        z = self.S["z_eg_decke"] + 0.52                 # v4: Band zwischen Gurt und den Fenstern des 1. Obergeschosses
        o = (x, self.y0, z)
        g1.prisma(w, "Fachwerk", [(a * 1.16 * g, b * 1.12 * g) for a, b in g1.SCHILD], o, (1, 0, 0), (0, 0, 1), (0, -1, 0), 0.0, 0.045, "balken_c")
        g1.prisma(w, "Hausfarbe", [(a * g, b * g) for a, b in g1.SCHILD], o, (1, 0, 0), (0, 0, 1), (0, -1, 0), 0.045, 0.075, "farbholz", farbe=(1.0, 1.0, 1.0, 1.0))
        return w

    def fahne(self):
        f = Teil("Fahne", BA, saat=67)
        x = self.x0 + self.hw if self.stufe == 5 else (self.x0 + self.x1) / 2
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
            for a, b in f.spannen:
                l.brett("Fachwerk", w.P(a - 0.1, f.z0 + 0.05), w.P(b + 0.1, f.z1 - 0.08), 0.15, w.nv, "planken", tiefe=0.13)
                l.brett("Fachwerk", w.P(a - 0.1, f.z1 - 0.02), w.P(b + 0.1, f.z0 + 0.12), 0.15, w.nv, "planken", tiefe=0.155)
        w = self.W["vorn"]
        sm = self.portal_s
        for z in (ZB + 0.45, ZB + 0.90, ZB + 1.35):
            l.brett("Fachwerk", w.P(sm - 0.66, z - 0.06), w.P(sm + 0.66, z + 0.07), 0.17, w.nv, "planken", tiefe=0.12)
        for (wd, s0, s1_, z0, z1, hz) in getattr(self, "leer_extra", []):      # Stufe 5: Torbau (Durchfahrt) und Scheune (Tore) liegen auch brach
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
            for z in (2.4, 4.0):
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
    stoffe = B.aussen_stoffe(BLATT)
    H = Haus(stufe)
    H.portal_bauen()
    H.plan()
    H.waende()
    H.fenster_teile()
    H.laeden()
    H.giebel()
    H.dach()
    H.schlote()
    if stufe == 5:
        import wohnhaus_halbling_s5_hof as HOF
        HOF.hof_bauen(H)
    wappen, leerstand, geruest = H.wappen(), H.leerstand(), H.geruest()
    fahne = H.fahne()
    TL.scheiben_bauen(H.sch, [f for n, f in H.fenster if n.endswith("_gb")])
    name = f"wohnhaus_halbling_s{stufe}_g1"
    if not schreiben: return H, None
    xm, ym, zm = H.schlote_oben[0]
    from wohnhaus_mensch_s1 import Anker
    anker = [Anker("Anker_Tuer", (H.portal_x, H.y0 - 0.2, ZB + 0.02)), Anker("Anker_Schornstein", (xm, ym, zm + 0.3))]
    for k, (xs_, ys_, zs_) in enumerate(H.schlote_oben[1:]):
        anker.append(Anker("Anker_Schornstein_%d" % (k + 2), (xs_, ys_, zs_ + 0.3)))
    print("UMRISS Huelle: x %.2f..%.2f, y %.2f..%.2f, z bis %.2f" % B.xyz_umriss([H.h, H.d]))
    z = B.huelle_schreiben(name, "wohnhaus_halbling_s45", [H.h, H.d], H.sch, [wappen, leerstand, geruest], fahne, anker, stoffe, opt)
    return H, z


def main():
    opt = B.optionen()
    stufe = int(opt.get("stufe", "4"))
    if stufe not in (4, 5): raise SystemExit("--stufe=<4|5>")
    print(M.tabelle(stufe))
    nur = opt.get("nur", "alles")
    H, z = bau_huelle(stufe, opt, schreiben=nur in ("alles", "huelle"))
    if nur in ("alles", "stube"):
        import wohnhaus_halbling_s45_stube as ST
        ST.stube_schreiben(H, opt)


if __name__ == "__main__":
    main()
