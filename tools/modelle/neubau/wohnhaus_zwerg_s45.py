"""Neubau der Gebaeude: Wohnhaus Zwerg, Stufe 4 (Stadtpalais) und Stufe 5 (Stadthof) - Huelle, Wohnstube, Raeume.

    blender -b --factory-startup --python tools/modelle/neubau/wohnhaus_zwerg_s45.py -- --stufe=4|5 [--ziel=<ordner>] [--ao=<ordner>]
            [--ohne-ao] [--nur=huelle|stube|alles] [--bilder=<ordner>]


Schreibt <ziel>/wohnhaus_zwerg_s<stufe>_g1.glb (Knoten Haus, Dach, Scheiben, Wappen, Fahne, Leerstand, Geruest, Anker_Tuer, Anker_Schornstein)
und <ziel>/wohnhaus_zwerg_s<stufe>_g1_innen.glb (Wohnstube gross, im Spiel „InteriorRoot“). Hinterzimmer und Bibliothek: raeume_zwerg_s45.py.
Masse: wohnhaus_zwerg_s45_masse.py. Bauteile: wohnhaus_s45_teile.py (gemeinsam), wohnhaus_zwerg_s45_teile.py (Zwerge), Unterbau: wohnhaus_s45_basis.py.

Stadtpalais (s4): Quaderhalle aus dunklem Quader mit Sockel, hellem Haustein (Eckquader, Gewaende, Gesimse, Kragsteinfries), Walmdach in Tonziegel, zwei
Eckrisaliten (Tuerme mit Zinnenkranz) rahmen das Mittelrisalit mit Doppeltor (stumpfer Bogen, Eisenbeschlaege) und Zinnengiebel mit Schlaegel und Eisen;
Esse an der Rueckwand. Stadthof (s5): Halle mit Zinnengiebel (6 Stufen), Torhaus mit Fallgitter und Zinnen, Zinnenmauer mit Seitentor, Hof mit Brunnen,
Schmiede mit Esse und Pultdach. Gleiche Trimsheets (trim_s3_zwerg), Stoffe und Massstab wie Stufe 3.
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
import wohnhaus_zwerg_s45_teile as ZT                              # noqa: E402
import wohnhaus_zwerg_s45_masse as M                               # noqa: E402
from netzbau import Teil                                           # noqa: E402
from trimsheet import BAENDER_AUSSEN as BA                          # noqa: E402
from wohnhaus_s45_teile import Wand, Fenster, fenster_paar, STEIN, HOLZ, SCHIEFER, FIRST   # noqa: E402

ZT.setup()
DUNKEL, LICHT = ZT.DUNKEL, ZT.LICHT
EZ = Vector((0, 0, 1))
ZB = M.Z_BODEN
BLATT = "trim_s3_zwerg"


class Haus:
    """Der Hauskoerper (Halle) einer Stufe: Waende, Fenster, Giebel, Dach, Anbauten. Sammelt die Teile Haus/Dach/Scheiben."""

    def __init__(self, stufe):
        self.stufe = stufe
        self.S = M.STUFEN[stufe]
        S = self.S
        self.x0, self.x1, self.y0, self.y1 = S["x0"], S["x1"], S["y0"], S["y1"]
        self.h, self.d, self.sch = Teil("Haus", BA, saat=11), Teil("Dach", BA, saat=37), Teil("Scheiben", BA, saat=5)
        b, t = self.x1 - self.x0, self.y1 - self.y0
        self.W = {"vorn": Wand((self.x0, self.y0), (1, 0), b, (0, -1)), "hinten": Wand((self.x0, self.y1), (1, 0), b, (0, 1)),
                  "links": Wand((self.x0, self.y0), (0, 1), t, (-1, 0)), "rechts": Wand((self.x1, self.y0), (0, 1), t, (1, 0))}
        self.fenster = []                       # (Wandname, Fenster)
        self.neigung = M.tan_dach(stufe)
        self.hw = b / 2 if stufe == 5 else t / 2          # Stufe 5: halbe Dachspanne des Satteldachs; Stufe 4: halbe Tiefe des Walms
        self.sperr = (S["torbau"]["y1"] - self.y0 + 0.10) if "torbau" in S else 0.0
        self.leer_extra, self.geruest_extra = [], []
        self.schlote_oben = []
        # Der Teil der Gassenwand, der sichtbar bleibt (Stufe 4: zwischen den Eckrisaliten und dem Mittelrisalit)
        if stufe == 4:
            e, r = S["eckturm"], S["risalit"]
            self.vorn_segs = [(-e["x0"] - self.x0, -r["hx"] - self.x0), (r["hx"] - self.x0, e["x0"] - self.x0)]
        else:
            self.vorn_segs = [(0.12, b)]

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
        for art, x in S["eg_fenster"]: f("vorn", art, x, *eg_z)
        for g, zb, _ in self.etagen()[1:]:
            for ach in S["achsen"]:
                art, x = ach[0], ach[1]
                if len(ach) > 2 and g not in ach[2]: continue
                f("vorn", art, x, zb + fz[0], zb + fz[1])
        b = self.x1 - self.x0
        vorn1, rechts1 = M.modul_fenster_welt(self.stufe, 1)
        vorn2, rechts2 = M.modul_fenster_welt(self.stufe, 2)
        t0 = self.y0
        if self.stufe == 4:
            links_y = {"eg": [-1.4, 1.9], "og1": [-1.4, 1.9], "og2": [-1.4, 1.9]}
            rechts_y = {"eg": [-1.4, 1.9], "og1": [2.7], "og2": [2.7]}
            xs_h = {"eg": [-3.4, -1.9, 1.9, 3.4], "og1": [-3.4, -1.9, 1.9, 3.4], "og2": [-3.4, -1.9, 1.9, 3.4]}
        else:
            links_y = {"eg": [-0.6], "og1": [-0.6], "og2": [-0.6]}
            rechts_y = {"eg": [], "og1": [], "og2": []}
            xs = [self.x0 + b * q for q in (0.25, 0.55, 0.85)]
            xs_h = {"eg": xs[1:], "og1": xs, "og2": xs}
        for g, zb, _ in self.etagen():
            z = eg_z if g == "eg" else (zb + fz[0], zb + fz[1])
            for y in links_y[g]: f("links", "einzel", y, *z)
            for y in rechts_y[g]: f("rechts", "einzel", y, *z)
            for x in xs_h[g]: f("hinten", "einzel", x, *z)
        for g, r in (("og1", rechts1), ("og2", rechts2)):
            (a, bb), (z0, z1) = r
            self.fenster.append(("rechts", Fenster(W["rechts"], [(a - t0, bb - t0)], z0, z1)))

    # ── Mauern ────────────────────────────────────────────────────────────────────────────────────────────────────
    def segs(self, name, sperr):
        """Wandstuecke (s0, s1), an denen Gesimse und Fries stehen: an der Gassenwand der Stufe 4 nur zwischen den Risaliten."""
        w = self.W[name]
        if name == "vorn": return self.vorn_segs
        return [(sperr, w.breite)]

    def waende(self):
        S, W, h = self.S, self.W, self.h
        gurte = (S["z_eg_decke"], S["z_og1_decke"] + 0.075)
        for name, w in W.items():
            oeff = [l for wn, fz_ in self.fenster if wn == name for l in fz_.loecher()]
            if name == "vorn" and self.stufe == 5:
                oeff = oeff + [self.portal_loch]
            TL.steinwand(h, w, -0.10, S["sockel"], [o for o in oeff if o[2] < S["sockel"]], band=DUNKEL, kurs=None, laibung=False)
            TL.steinwand(h, w, S["sockel"], S["traufe"], oeff, band=DUNKEL, kurs=None, laibung=True)
            sperr = self.sperr if name == "links" else 0.0
            if self.stufe == 4 and name in ("links", "rechts"): sperr = 0.98              # davor stehen die Eckrisalite
            for s0, s1 in self.segs(name, sperr):
                e = 0.06 if name in ("vorn", "hinten") else 0.0
                s0e, s1e = (s0 - e, s1 + e) if name != "vorn" else (s0, s1)
                tuer_luecke = [(self.portal_s - self.portal_licht / 2 - 0.20, self.portal_s + self.portal_licht / 2 + 0.20)] if (name == "vorn" and self.stufe == 5) else []
                ZT.sockelgesims(h, w, s0e, s1e, S["sockel"] - 0.14, S["sockel"], vor=0.08, band=LICHT, luecken=tuer_luecke)      # Sockelgesims, an der Haustuer unterbrochen
                for zg in gurte:
                    TL.gesims(h, w, s0e, s1e, zg - 0.06, zg + 0.09, vor=0.06, band=LICHT)
                ZT.kragsteine(h, w, s0e, s1e, S["traufe"], abstand=0.80)
        sp = ("vorn_links", "vorn_rechts", "links_vorn", "rechts_vorn") if self.stufe == 4 else ("vorn_links", "links_vorn")
        ZT.eckquader(h, W, S["sockel"], S["traufe"], gurte, sperr=sp)

    def fenster_teile(self):
        for _, f in self.fenster:
            ZT.fenster_bauen_z(self.h, f)
        TL.scheiben_bauen(self.sch, [f for _, f in self.fenster])

    # ── Portal, Risalit (Stufe 4) ─────────────────────────────────────────────────────────────────────────────────
    def portal_bauen(self):
        S = self.S
        h = self.h
        if self.stufe == 5:
            w = self.W["vorn"]
            sm = S["portal"] - w.o[0]
            zk = ZB + S["portal_kaempfer"]
            self.portal_s, self.portal_x, self.portal_ebene = sm, S["portal"], w
            self.portal_licht, self.portal_zk = S["portal_licht"], zk
            self.portal_loch = (sm - S["portal_licht"] / 2, sm + S["portal_licht"] / 2, ZB, zk + ZT.segment_form(S["portal_licht"])[0])
            ZT.portal_segment(h, w, sm, S["portal_licht"], ZB, zk, stufen=3, doppel=False)
            return
        # Stufe 4: Mittelrisalit (Doppeltor, Zinnengiebel) vor der Gassenwand
        r = S["risalit"]
        w = self.W["vorn"]
        WR = Wand((-r["hx"], self.y0 - r["vor"]), (1, 0), 2 * r["hx"], (0, -1), tiefe=r["vor"])
        self.WR = WR
        sm = r["hx"]
        licht = S["portal_licht"]
        zk = ZB + S["portal_kaempfer"]
        self.portal_s, self.portal_x, self.portal_ebene = sm, S["portal"], WR
        self.portal_licht, self.portal_zk = licht, zk
        self.portal_loch = (sm - licht / 2, sm + licht / 2, ZB, zk + ZT.segment_form(licht)[0])
        # Seitenflaechen und Vorderflaeche des Risalits
        for s_, links in ((-r["hx"] - self.x0, True), (r["hx"] - self.x0, False)):
            sw = w.seite(s_, r["vor"], links)
            TL.steinwand(h, sw, -0.10, S["traufe"], [], band=DUNKEL, kurs=None, laibung=False)
            ZT.sockelgesims(h, sw, -0.02, sw.breite, S["sockel"] - 0.14, S["sockel"], vor=0.08, band=LICHT)
        fz = M.FENSTER_Z_REL
        fr = Fenster(WR, fenster_paar(sm, M.LICHT, M.PFEILER, 1), S["z_og2"] + fz[0], S["z_og2"] + fz[1], tief=0.40)     # Fenster in der Mitte des 2. Obergeschosses
        self.fenster.append(("risalit", fr))
        TL.steinwand(h, WR, -0.10, S["sockel"], [self.portal_loch], band=DUNKEL, kurs=None, laibung=False)
        TL.steinwand(h, WR, S["sockel"], S["traufe"], [self.portal_loch] + fr.loecher(), band=DUNKEL, kurs=None, laibung=True)
        ZT.portal_segment(h, WR, sm, licht, ZB, zk, stufen=3, doppel=True, tuer_tief=0.25)
        gurte = (S["z_eg_decke"], S["z_og1_decke"] + 0.075)
        ZT.sockelgesims(h, WR, -0.06, WR.breite + 0.06, S["sockel"] - 0.14, S["sockel"], vor=0.08, band=LICHT, luecken=[(sm - licht / 2 - 0.20, sm + licht / 2 + 0.20)])
        for zg in gurte:
            TL.gesims(h, WR, -0.06, WR.breite + 0.06, zg - 0.06, zg + 0.09, vor=0.06, band=LICHT)
        ZT.kragsteine(h, WR, -0.06, WR.breite + 0.06, S["traufe"] - 0.0, abstand=0.60, tief=0.16, hoch=0.20)
        # Zinnengiebel auf dem Risalit; rueckseitig stoesst er an die Dachflaeche
        n, zh = S["zinnen_stufen"], S["zinnen_hoehe"]
        br = [r["hx"] - 0.25 * k for k in range(n)]
        self.giebel_x = r["hx"]
        WG = Wand(WR.o, WR.e, WR.breite, WR.n, tiefe=r["vor"])
        TL.treppengiebel(h, WG, r["hx"], S["traufe"], n, zh, br, r["vor"], band=LICHT, fenster=[], fialen=True, fiale_hoch=0.30, fiale_helm=0.36)
        ZT.hammer_ring(h, WG, r["hx"], S["traufe"] + 1.5 * zh, 0.40, tiefe=0.08)
        # Eckrisalite (Tuerme)
        e = S["eckturm"]
        gz = (S["z_eg_decke"], S["z_og1_decke"] + 0.075)
        schl_v = [(1.55, 2.35), (3.45, 4.35), (5.85, 6.75)]
        for rechts in (True, False):
            if rechts: x0, x1 = e["x0"], e["x1"]
            else: x0, x1 = -e["x1"], -e["x0"]
            sl = []
            for z0, z1 in schl_v:
                sl.append(("vorn", (x1 - x0) / 2, z0, z1))
                sl.append(("rechts" if rechts else "links", (e["y1"] - e["y0"]) / 2, z0, z1))
            ZT.eckturm(self, x0, x1, e["y0"], e["y1"], e["traufe"], S["sockel"], gz, sl)

    def esse(self):
        """Stufe 4: Esse an der Rueckwand (Schaft aus dunklem Quader, Haube aus Haustein)."""
        S = self.S
        e = S["esse"]
        h = self.h
        x0, x1 = e["x"] - e["breite"] / 2, e["x"] + e["breite"] / 2
        top = e["oben"] - 0.40
        wb = Wand((x0, e["y1"]), (1, 0), e["breite"], (0, 1))
        wl = Wand((x0, self.y1), (0, 1), e["y1"] - self.y1, (-1, 0))
        wr = Wand((x1, self.y1), (0, 1), e["y1"] - self.y1, (1, 0))
        for w in (wb, wl, wr):
            TL.steinwand(h, w, -0.10, S["sockel"], [], band=DUNKEL, kurs=None, laibung=False)
            TL.steinwand(h, w, S["sockel"], top, [], band=DUNKEL, kurs=None, laibung=False)
        for zg in (S["z_eg_decke"], S["z_og1_decke"] + 0.075, S["traufe"] + 0.9):
            for w in (wb, wl, wr):
                TL.gesims(h, w, -0.04 if w is wb else 0.0, w.breite + 0.04, zg - 0.06, zg + 0.09, vor=0.06, band=LICHT)
        h.kasten(STEIN, (x0 - 0.08, self.y1 - 0.0, top), (x1 + 0.08, e["y1"] + 0.08, top + 0.40), LICHT, ohne=("-z", "-y"), laengs="x")
        h.rechteck(STEIN, (x0 + 0.12, self.y1 + 0.12, top + 0.405), (1, 0, 0), (0, 1, 0), x1 - x0 - 0.24, e["y1"] - self.y1 - 0.12, "eisen", zu=(0, 0, 99), anteil=(0.0, 0.2))
        self.schlote_oben = [(e["x"], (self.y1 + e["y1"]) / 2, top + 0.40 + 0.005)]

    # ── Giebel, Dach (Stufe 5) ────────────────────────────────────────────────────────────────────────────────────
    def giebel_breiten(self, n):
        S = self.S
        zt, zh = S["traufe"], S["zinnen_hoehe"]
        first = zt + self.hw * self.neigung
        br = [self.hw]
        for k in range(1, n):
            br.append(min(self.hw, max((first + 0.15 - (zt + k * zh)) / self.neigung, 0.0) + 0.32))
        return br

    def giebel(self):
        S, W = self.S, self.W
        n, zh, zt = S["zinnen_stufen"], S["zinnen_hoehe"], S["traufe"]
        br = self.giebel_breiten(n)
        sc = self.hw
        for name, dicke, fialen in (("vorn", 0.36, True), ("hinten", 0.30, False)):
            w = W[name]
            fb, fh = (0.62, 0.95) if name == "vorn" else (0.5, 0.75)
            z0 = zt + 0.85
            lo = [(sc - 1.55 - fb / 2, sc - 1.55 + fb / 2, z0, z0 + fh), (sc + 1.55 - fb / 2, sc + 1.55 + fb / 2, z0, z0 + fh)]
            TL.treppengiebel(self.h, w, sc, zt, n, zh, br, dicke, band=LICHT, fenster=lo, fialen=fialen, fiale_hoch=0.30, fiale_helm=0.36)
            for a0, a1, c0, c1 in lo:
                wd = Wand(w.o, w.e, w.breite, w.n, tiefe=dicke)
                self.fenster.append((name + "_gb", Fenster(wd, [(a0, a1)], c0, c1, "fenster", ohne_gewaende=True, ohne_kreuz=True, tief=dicke / 2)))
            if name == "vorn":
                ZT.hammer_ring(self.h, w, sc, zt + 4.45 * zh, 0.40, tiefe=0.08)

    def dach(self):
        S, d = self.S, self.d
        zt = S["traufe"]
        if self.stufe == 4:
            zr, (xa, xb, ym) = ZT.walmdach(d, self.x0, self.x1, self.y0, self.y1, zt, self.neigung, ueber=0.35)
            self.first = zr
            self.first_ort = (1.40, ym)
            return
        yv, yh = self.y0 + 0.36 - 0.02, self.y1 - 0.30 + 0.02
        T = lambda a, b, z: Vector((b, a, z))
        ue_ = 0.30
        TL.sattel_dach(d, T, yv, yh, self.x0, self.x1, zt, self.neigung, ueber=(ue_, ue_), ortgang=(0.0, 0.0), ortgang_brett=(False, False),
                       stirn_ende=(True, True), weg=Vector(((self.x0 + self.x1) / 2, (yv + yh) / 2, zt - 4)))
        self.first = zt + self.hw * self.neigung + 0.10
        self.first_ort = (self.x0 + self.hw, self.y0 + 0.36 + 0.55)

    def schlot(self):
        """Stufe 5: Schornstein der Halle auf dem First; Stufe 4: die Esse (siehe esse)."""
        if self.stufe == 4: return
        xm = self.x0 + self.hw
        ym = self.y1 - 1.5
        zf = self.S["traufe"] + self.hw * self.neigung
        TL.schlot(self.h, xm - 0.42, xm + 0.42, ym - 0.32, ym + 0.32, zf - 0.55, zf + 0.70, band=DUNKEL, kurs=1.6)
        self.schlote_oben = [(xm, ym, zf + 0.70 + 0.12)]

    # ── Zusatzteile ───────────────────────────────────────────────────────────────────────────────────────────────
    def wappen(self):
        import wohnhaus_mensch_s1_g1 as g1
        w = Teil("Wappen", BA, saat=61)
        g = 0.95 if self.stufe == 4 else 0.55
        z = (self.S["z_og1"] + 1.20) if self.stufe == 4 else (self.S["z_eg_decke"] + 0.20 + 0.44 * g)
        y = self.portal_ebene.o[1]
        o = (self.portal_x, y, z)
        g1.prisma(w, "Fachwerk", [(a * 1.16 * g, b * 1.12 * g) for a, b in g1.SCHILD], o, (1, 0, 0), (0, 0, 1), (0, -1, 0), 0.0, 0.045, "balken_c")
        g1.prisma(w, "Hausfarbe", [(a * g, b * g) for a, b in g1.SCHILD], o, (1, 0, 0), (0, 0, 1), (0, -1, 0), 0.045, 0.075, "farbholz", farbe=(1.0, 1.0, 1.0, 1.0))
        return w

    def fahne(self):
        f = Teil("Fahne", BA, saat=67)
        x, y = self.first_ort
        z = self.first - 0.45
        hoehe = 1.30 if self.stufe == 4 else 1.10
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
        """Bretter vor Fenstern, Schiessscharten und Toren: Gassenseite des Hauses und aller Anbauten (Tuerme, Torhaus, Schmiede)."""
        l = Teil("Leerstand", BA, saat=71)
        for name, f in self.fenster:
            if name.endswith("_gb"): continue
            w = f.w
            if f.art == "offen": continue
            for a, b in f.spannen:
                l.brett("Fachwerk", w.P(a - 0.1, f.z0 + 0.05), w.P(b + 0.1, f.z1 - 0.08), 0.15, w.nv, "planken", tiefe=0.13)
                l.brett("Fachwerk", w.P(a - 0.1, f.z1 - 0.02), w.P(b + 0.1, f.z0 + 0.12), 0.15, w.nv, "planken", tiefe=0.155)
        w, sm, hb = self.portal_ebene, self.portal_s, self.portal_licht / 2 + 0.10
        for z in (ZB + 0.55, ZB + 1.05, ZB + 1.6):
            l.brett("Fachwerk", w.P(sm - hb, z - 0.06), w.P(sm + hb, z + 0.07), 0.17, w.nv, "planken", tiefe=0.12)
        for (wd, s0, s1_, z0, z1, hz) in self.leer_extra:
            for z in hz:
                l.brett("Fachwerk", wd.P(s0 - 0.12, z - 0.06), wd.P(s1_ + 0.12, z + 0.07), 0.17, wd.nv, "planken", tiefe=0.12)
        return l

    def geruest(self):
        g = Teil("Geruest", BA, saat=73)
        S = self.S
        if self.stufe == 4:
            front = self.y0 - S["risalit"]["vor"] - 0.9                 # vor den Stufen des Doppeltors
            yi = min(S["eckturm"]["y0"], front) - 0.20
            xs = (-5.75, -2.0, 2.0, 5.75)                                  # mit den Bohlen (+-0,15) im Platz (+-6)
        else:
            yi = self.y0 - 0.30
            xs = (self.x0 - 0.1, (self.x0 + self.x1) / 2, self.x1 + 0.1)
        ya = yi - 0.38 if self.stufe == 4 else yi - 0.80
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
        for k in range(len(xs) - 1):
            g.stab("Fachwerk", (xs[k], ya, 0.1 if k % 2 == 0 else eb[0] + 0.1), (xs[k + 1], ya, eb[0] - 0.1 if k % 2 == 0 else eb[1] - 0.1), 0.07, "balken_c")
        for (xa, xb, yfront, hoch_) in self.geruest_extra:
            yi2, ya2 = yfront - 0.30, yfront - 1.10
            for x in (xa - 0.1, xb + 0.1):
                g.stab("Fachwerk", (x, yi2, 0), (x, yi2, hoch_), 0.09, "balken_a")
                g.stab("Fachwerk", (x, ya2, 0), (x, ya2, hoch_ + 0.5), 0.09, "balken_a")
            for z in (2.4, 4.6):
                if z > hoch_: continue
                for x in (xa - 0.1, xb + 0.1):
                    g.stab("Fachwerk", (x, yi2 - 0.05, z - 0.07), (x, ya2 + 0.05, z - 0.07), 0.08, "balken_b")
                g.kasten("Fachwerk", (xa - 0.25, ya2 + 0.08, z), (xb + 0.25, yi2 - 0.08, z + 0.05), "planken", laengs="x")
                g.stab("Fachwerk", (xa - 0.1, ya2, z + 0.95), (xb + 0.1, ya2, z + 0.95), 0.06, "balken_a")
        fx = self.x1 - 1.4 if self.stufe == 5 else 3.0
        fuss, kopf = Vector((fx, ya - (0.03 if self.stufe == 4 else 0.55), 0)), Vector((fx, ya + 0.02, eb[0] - 0.2))
        for dx in (-0.2, 0.2):
            g.stab("Fachwerk", fuss + Vector((dx, 0, 0)), kopf + Vector((dx, 0, 0)), 0.05, "balken_a")
        for i in range(7):
            p = fuss.lerp(kopf, (i + 0.7) / 7.6)
            g.stab("Fachwerk", p + Vector((-0.2, 0, 0)), p + Vector((0.2, 0, 0)), 0.04, "balken_b")
        return g


def bau_huelle(stufe, opt, schreiben=True):
    """Baut die Huelle (Halle; Stufe 5 mit Hofanlage) und schreibt die GLB (schreiben=False: nur die Daten fuer die Stube)."""
    B.neue_szene()
    S = M.STUFEN[stufe]
    stoffe = B.aussen_stoffe(BLATT)
    H = Haus(stufe)
    H.portal_bauen()
    H.plan()
    H.waende()
    H.fenster_teile()
    if stufe == 5: H.giebel()
    H.dach()
    if stufe == 4: H.esse()
    else: H.schlot()
    if stufe == 5:
        import wohnhaus_zwerg_s5_hof as HOF
        HOF.hof_bauen(H)
    wappen, leerstand, geruest = H.wappen(), H.leerstand(), H.geruest()
    fahne = H.fahne()
    TL.scheiben_bauen(H.sch, [f for n, f in H.fenster if n.endswith("_gb")])
    name = f"wohnhaus_zwerg_s{stufe}_g1"
    if not schreiben: return H, None
    from wohnhaus_mensch_s1 import Anker
    anker = [Anker("Anker_Tuer", (H.portal_x, H.portal_ebene.o[1] - 0.2, ZB + 0.02))]
    for k, (xs_, ys_, zs_) in enumerate(H.schlote_oben):
        anker.append(Anker("Anker_Schornstein" if k == 0 else "Anker_Schornstein_%d" % (k + 1), (xs_, ys_, zs_ + 0.3)))
    print("UMRISS Huelle: x %.2f..%.2f, y %.2f..%.2f, z bis %.2f" % B.xyz_umriss([H.h, H.d]))
    z = B.huelle_schreiben(name, "wohnhaus_zwerg_s45", [H.h, H.d], H.sch, [wappen, leerstand, geruest], fahne, anker, stoffe, opt)
    return H, z


def main():
    opt = B.optionen()
    stufe = int(opt.get("stufe", "4"))
    if stufe not in (4, 5): raise SystemExit("--stufe=<4|5>")
    print(M.tabelle(stufe))
    nur = opt.get("nur", "alles")
    H, z = bau_huelle(stufe, opt, schreiben=nur in ("alles", "huelle"))
    if nur in ("alles", "stube"):
        import wohnhaus_zwerg_s45_stube as ST
        ST.stube_schreiben(H, opt)


if __name__ == "__main__":
    main()
