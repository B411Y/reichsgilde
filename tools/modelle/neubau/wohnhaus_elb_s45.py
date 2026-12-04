"""Neubau der Gebaeude: Wohnhaus Elb, Stufe 4 (Stadtpalais) und Stufe 5 (Stadthof) - Huelle, Wohnstube, Raeume.

    blender -b --factory-startup --python tools/modelle/neubau/wohnhaus_elb_s45.py -- --stufe=4|5 [--ziel=<ordner>] [--ao=<ordner>]
            [--ohne-ao] [--nur=huelle|stube|alles] [--bilder=<ordner>]

Schreibt <ziel>/wohnhaus_elb_s<stufe>_g1.glb (Knoten Haus, Dach, Scheiben, Wappen, Fahne, Leerstand, Geruest, Anker_Tuer, Anker_Schornstein) und
<ziel>/wohnhaus_elb_s<stufe>_g1_innen.glb (Wohnstube gross). Hinterzimmer und Bibliothek: raeume_s45.py --volk=elb. Masse: wohnhaus_elb_s45_masse.py,
Bauteile: wohnhaus_s45_teile.py (gemeinsam) und wohnhaus_elb_s45_teile.py (Elben), Unterbau: wohnhaus_s45_basis.py.

Stadtpalais (s4): Kalkputz ueber Haustein-Sockel, zwei Schildgiebel mit Kielbogen, Knospen und Astwerk (Stufe 3 der Elben fortgefuehrt), Holzlaube mit
Schnitzstuetzen vor der Front, Dachreiter mit Knospenspitze, Efeu, Kielbogenfries. Stadthof (s5): Haupthaus mit einem breiten Schildgiebel, Laubengang
aus Holz an der Hofseite, niedrige Gartenmauer mit Kielbogentor, sechseckiger Pavillon, Linde und Brunnenschale. Gleiche Trim-Sheets (trim_s3_elb),
Stoffe und Masstab wie Stufe 3; kein neuer Stoff (Efeublatt wie Stufe 3).
"""
import math
import os
import sys

sys.dont_write_bytecode = True

import bpy
from mathutils import Vector

HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HIER)
import wohnhaus_s45_basis as B                                     # noqa: E402
import wohnhaus_s45_teile as TL                                    # noqa: E402
import wohnhaus_elb_s45_masse as M                                 # noqa: E402
import wohnhaus_elb_s45_teile as ET                                # noqa: E402
from netzbau import Teil                                           # noqa: E402
from trimsheet import BAENDER_AUSSEN as BA                          # noqa: E402
from wohnhaus_s45_teile import Wand, Fenster, fenster_paar, STEIN, HOLZ, SCHIEFER, FIRST   # noqa: E402

BLATT = "trim_s3_elb"
ZB = M.Z_BODEN
EZ = Vector((0, 0, 1))
HB = ET.HB


class Haus:
    """Haupthaus einer Stufe: Waende, Fensterplan, Schildgiebel, Dach, Laube, Dachreiter, Schlot. Sammelt die Teile Haus/Dach/Scheiben."""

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
        self.neig = M.tan_dach(stufe)
        self.n = M.anzahl_daecher(stufe)
        self.hw = b / (2 * self.n)
        self.zt = S["traufe"]
        self.first = self.zt + self.hw * self.neig + 0.10
        self.portal_x = S["portal"]
        self.leer_extra, self.geruest_extra = [], []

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
            s = mitte - (w.o[0] if w.e[0] else w.o[1])
            self.fenster.append((wand, Fenster(w, fenster_paar(s, M.LICHT, M.PFEILER, 2 if form == "paar" else 1), z0, z1, **kw)))
        for art, x in S["eg_fenster"]: f("vorn", art, x, *eg_z)
        mod_x = S["modul"]["dx"] - 0.62                                  # das Paar des Raummoduls (modul_fenster_welt)
        for g, zb, _ in self.etagen()[1:]:
            for ach in S["achsen"] + [("paar", mod_x)]:
                f("vorn", ach[0], ach[1], zb + fz[0], zb + fz[1])
        vorn1, rechts1 = M.modul_fenster_welt(self.stufe, 1)
        vorn2, rechts2 = M.modul_fenster_welt(self.stufe, 2)
        t0 = self.y0
        links_y = {4: {"eg": [0.2], "og1": [-0.6, 2.0], "og2": [-0.6, 2.0]}, 5: {"eg": [-0.6], "og1": [-0.6], "og2": [-0.6]}}[self.stufe]
        rechts_y = {4: {"eg": [-1.4, 1.9], "og1": [2.7], "og2": [2.7]}, 5: {"eg": [], "og1": [], "og2": []}}[self.stufe]
        for g, zb, _ in self.etagen():
            z = eg_z if g == "eg" else (zb + fz[0], zb + fz[1])
            for y in links_y[g]: f("links", "einzel", y, *z)
            for y in rechts_y[g]: f("rechts", "einzel", y, *z)
        for g, r in (("og1", rechts1), ("og2", rechts2)):
            (a, bb), (z0, z1) = r
            self.fenster.append(("rechts", Fenster(W["rechts"], [(a - t0, bb - t0)], z0, z1)))
        b = self.x1 - self.x0
        xs = [self.x0 + b * q for q in (0.25, 0.55, 0.85)]
        for g, zb, _ in self.etagen():
            z = eg_z if g == "eg" else (zb + fz[0], zb + fz[1])
            for x in (xs if g != "eg" else xs[1:]): f("hinten", "einzel", x, *z)

    # ── Haustuer (Spitzbogen) ─────────────────────────────────────────────────────────────────────────────────────
    def portal_bauen(self):
        w = self.W["vorn"]
        h = self.h
        sm = self.portal_x - w.o[0]
        z0, z1 = ZB, ZB + M.TUER_HOCH
        br = 0.50
        self.portal_loch = (sm - br, sm + br, z0, z1)
        self.portal_s = sm
        ET.spitzbogen_oben(h, w, sm - br, sm + br, z1, vor=0.014)
        # Gewaende: Pfosten, Sturz, Sohle (Haustein)
        for a, c in ((sm - br - 0.15, sm - br), (sm + br, sm + br + 0.15)):          # Pfosten enden unter dem Sturz (keine deckungsgleichen Oberseiten)
            TL.wkasten(h, w, a, c, 0.0, 0.06, z0 - 0.02, z1 + 0.02, HB, ohne=("-z", "+z"), laengs="z")
        TL.wkasten(h, w, sm - br - 0.19, sm + br + 0.19, 0.0, 0.08, z1 + 0.02, z1 + 0.20, HB, laengs="x")
        # Tuerblatt aus senkrechten Brettern (Holz), zwei Eisenbaender, Griff; in der halben Wandtiefe
        tief = 0.12
        v0, v1, mm = h.baender["planken"]
        fach = 4
        for i in range(fach):
            a, c = sm - br + i * 2 * br / fach, sm - br + (i + 1) * 2 * br / fach
            u = (i * 0.29) % 1
            h.vieleck(HOLZ, [w.P(a, z0, -tief), w.P(c, z0, -tief), w.P(c, z1, -tief), w.P(a, z1, -tief)],
                      [(u, v1), (u, v0), (u + (z1 - z0) / mm, v0), (u + (z1 - z0) / mm, v1)][:4], zu=w.P(sm, z0 + 1, 1.0))
        for z in (z0 + 0.45, z1 - 0.40):
            h.rechteck(STEIN, w.P(sm - br + 0.03, z - 0.05, -tief + 0.012), w.ev, EZ, 2 * br - 0.06, 0.10, "eisen", zu=w.P(sm, z, 1.0))
        h.rechteck(STEIN, w.P(sm + br - 0.30, z0 + 0.95, -tief + 0.012), w.ev, EZ, 0.14, 0.15, "eisen", zu=w.P(sm, z0 + 1, 1.0))
        # eine Stufe vor der Tuer (Bodenhoehe 0,15)
        TL.wkasten(h, w, sm - br - 0.30, sm + br + 0.30, 0.0, 0.32, 0.0, ZB, "bruchstein", ohne=("-z",), laengs="x")

    # ── Mauern ────────────────────────────────────────────────────────────────────────────────────────────────────
    def waende(self):
        S, W, h = self.S, self.W, self.h
        for name, w in W.items():
            oeff = [l for wn, fz_ in self.fenster if wn == name for l in fz_.loecher()]
            if name == "vorn": oeff = oeff + [self.portal_loch]
            ET.hausteinwand(h, w, -0.10, S["sockel"], oeff)
            ET.putzwand(h, w, S["sockel"], S["traufe"], oeff, laibung=False)
            ET.laibungen(h, w, oeff)
            # Sockelgesims und Gurtgesimse (Haustein) auf den Geschossen
            TL.gesims(h, w, -0.04, w.breite + 0.04, S["sockel"] - 0.04, S["sockel"] + 0.08, vor=0.05, band=HB)
            for zg in (S["z_eg_decke"], S["z_og1_decke"] + 0.075):
                e = 0.06 if name in ("vorn", "hinten") else 0.0
                TL.gesims(h, w, -e, w.breite + e, zg - 0.06, zg + 0.09, vor=0.05, band=HB)
            if name in ("links", "rechts"):        # an der Giebelseite sitzt das Traufgesims im Schildgiebel
                TL.gesims(h, w, 0.0, w.breite, S["traufe"] - 0.16, S["traufe"], vor=0.11, band=HB)
        self.eckquader()
        self.fries()

    def fries(self):
        """Kielbogenfries unter dem Traufgesims aller vier Seiten (Stufe 3 der Elben): Reihe kleiner Kielboegen."""
        for name in ("vorn", "hinten", "links", "rechts"):
            self.fries_wand(self.W[name])

    def fries_wand(self, w):
        S = self.S
        breite = w.breite
        zt = S["traufe"]
        bg = 0.50
        n = int((breite - 1.2) / bg)
        rand = (breite - n * bg) / 2
        for k in range(n):
            xa = rand + k * bg
            ET.kielbogen_band(self.h, w, xa + 0.04, xa + bg - 0.04, zt - 0.42, 0.20, 3, 0.04, 0.04)

    def eckquader(self):
        """Eckquader aus Haustein (Laeufer und Binder im Wechsel, 4 cm vor dem Putz) an den vier Ecken ueber dem Sockel."""
        S, W, h = self.S, self.W, self.h
        z, i = S["sockel"] + 0.08, 0
        schritt = 0.80
        while z < S["traufe"] - 0.30:
            zn = min(z + schritt, S["traufe"] - 0.18)
            if any(z < zg + 0.09 and zn > zg - 0.06 for zg in (S["z_eg_decke"], S["z_og1_decke"] + 0.075)):
                z, i = zn, i + 1
                continue
            lang = 0.55 if i % 2 == 0 else 0.28
            kurz = 0.28 if i % 2 == 0 else 0.55
            for name, links in (("vorn", True), ("vorn", False), ("hinten", True), ("hinten", False)):
                w = W[name]
                a, b = (0.0, lang) if links else (w.breite - lang, w.breite)
                TL.wkasten(h, w, a, b, 0.0, 0.04, z + 0.01, zn - 0.01, HB, laengs=w.laengs, ohne=("-z",))
            for name, vorn in (("links", True), ("links", False), ("rechts", True), ("rechts", False)):
                w = W[name]
                a, b = (0.04, kurz) if vorn else (w.breite - kurz, w.breite - 0.04)
                TL.wkasten(h, w, a, b, 0.0, 0.04, z + 0.01, zn - 0.01, HB, laengs=w.laengs, ohne=("-z",))
            z, i = zn, i + 1

    def fenster_zier(self):
        """Gewaende und Kreuzstoecke (Haustein), Kielbogen mit Knospe ueber den Fenstern der Gassenseite, Blumenkaesten unter den Fenstern des 1. OG,
        Rautenband in der Hausfarbe ueber dem Gurtgesims der Gassenseite."""
        S = self.S
        for name, f in self.fenster:
            TL.fenster_bauen(self.h, f, band=HB)
        w = self.W["vorn"]
        for name, f in self.fenster:
            if name != "vorn": continue
            a0, a1 = f.spannen[0][0], f.spannen[-1][1]
            ET.kielbogen_zug(self.h, w, a0 - 0.20, a1 + 0.20, f.z1 + 0.20, 0.26, n=6, breite=0.045, relief=0.04)
            if S["z_og1"] < f.z0 < S["z_og1_decke"]:
                ET.blumenkasten(self.h, w, a0, a1, f.z0)
        zc = (S["z_eg_decke"] + 0.09 + (S["z_og1"] + M.FENSTER_Z_REL[0] - 0.50)) / 2
        ET.rautenband(self.h, w, 0.75, w.breite - 0.75, zc, ausser=((self.portal_x - w.o[0], 0.50),) if self.stufe == 5 else ())
        TL.scheiben_bauen(self.sch, [f for _, f in self.fenster])

    # ── Giebel, Dach ──────────────────────────────────────────────────────────────────────────────────────────────
    def giebel(self):
        S, W = self.S, self.W
        zt = self.zt
        for name, dicke in (("vorn", S["dicke_vorn"]), ("hinten", S["dicke_hinten"])):
            w = W[name]
            vorn = name == "vorn"
            fb = 0.62 if vorn else 0.50
            fh = 0.95 if vorn else 0.75
            z0 = zt + (0.80 if self.stufe == 4 else 0.62)
            fenster = []
            for i in range(self.n):
                sc = self.hw * (2 * i + 1)
                if self.stufe == 5 and vorn:
                    lo = [(sc - 1.55 - fb / 2, sc - 1.55 + fb / 2, z0, z0 + fh), (sc + 1.55 - fb / 2, sc + 1.55 + fb / 2, z0, z0 + fh),
                          (sc - fb / 2, sc + fb / 2, z0 + 0.62, z0 + 0.62 + fh)]
                else:
                    lo = [(sc - fb / 2, sc + fb / 2, z0, z0 + fh)]
                fenster.append(lo)
            centers = [self.hw * (2 * i + 1) for i in range(self.n)]
            brust = M.BRUSTUNG if vorn else 0.14
            ET.schildgiebel_reihe(self.h, w, zt, centers, self.hw, self.neig, dicke, brust, fenster, fialen=vorn,
                                  fiale_mass=(M.FIALE_HOCH, M.FIALE_SPITZE), zier=1 if vorn else 2, astwerk_hoch=(self.stufe == 4),
                                  vor_deck=0.13 if vorn else 0.06, hinten_deck=0.03, kehl_fiale=False)
            for lo in fenster:
                for a0, a1, c0, c1 in lo:
                    wd = Wand(w.o, w.e, w.breite, w.n, tiefe=dicke)
                    self.fenster.append((name + "_gb", Fenster(wd, [(a0, a1)], c0, c1, "fenster", ohne_gewaende=True, ohne_kreuz=True, tief=dicke / 2)))
                    TL.kreuzstock(self.h, wd, a0, a1, c0, c1, band=HB)
                    if vorn: ET.spitzbogen_oben(self.h, w, a0, a1, c1, vor=0.012)

    def dach(self):
        S, d = self.S, self.d
        zt = self.zt
        yv, yh = self.y0 + S["dicke_vorn"] - 0.02, self.y1 - S["dicke_hinten"] + 0.02
        T = lambda a, b, z: Vector((b, a, z))
        n = self.n
        for i in range(n):
            b0, b1 = self.x0 + 2 * self.hw * i, self.x0 + 2 * self.hw * (i + 1)
            ue_ = 0.38 if self.stufe == 4 else 0.30
            ueber = (ue_ if i == 0 else 0.0, ue_ if i == n - 1 else 0.0)
            TL.sattel_dach(d, T, yv, yh, b0, b1, zt, self.neig, ueber=ueber, ortgang=(0.0, 0.0), ortgang_brett=(False, False),
                           stirn_ende=(True, True), weg=Vector(((b0 + b1) / 2, (yv + yh) / 2, zt - 4)))
        for i in range(1, n):
            TL.kehle(d, T, yv, yh, self.x0 + 2 * self.hw * i, zt, neigung=self.neig)

    # ── Anbauten ──────────────────────────────────────────────────────────────────────────────────────────────────
    def laube_bauen(self):
        S = self.S
        lb = S["laube"]
        w = self.W["vorn"]
        s0, s1 = lb["x0"] - w.o[0], lb["x1"] - w.o[0]
        self.laube_s = (s0, s1)
        self.laube_xs = ET.laube(self.h, self.d, w, s0, s1, lb["z"], lb["tiefe"])
        xs = self.laube_xs
        wf = w.teil(s0, s1, lb["tiefe"] - 0.10)
        fall, tiefe = 0.40, lb["tiefe"]
        zo = lb["z"] - fall * (tiefe - 0.10) / tiefe - 0.10
        ET.holzbogenreihe(self.h, wf, [x - s0 for x in xs], zo - 0.11)
        zu = lb["z"] - fall * 0.35 / tiefe - 0.07
        ET.laterne(self.h, w.P((xs[1] + xs[2]) / 2, zu, 0.35), 0.10)
        # Leerstand: Bretter zwischen den Stuetzen
        self.leer_extra.append(("laube", w, s0, s1))

    def dachreiter_bauen(self):
        S = self.S
        mx, my = S["reiter"]
        self.reiter_top = ET.dachreiter(self.h, self.d, mx, my, self.first)

    def schlot_bauen(self):
        S = self.S
        mx, my = S["schlot"]
        zf = self.first - 0.10
        TL.schlot(self.h, mx - 0.42, mx + 0.42, my - 0.32, my + 0.32, zf - 0.55, zf + 0.85, band="bruchstein")
        self.schlot_oben = (mx, my, zf + 0.85 + 0.12)

    # ── Zusatzteile ───────────────────────────────────────────────────────────────────────────────────────────────
    def efeu(self):
        """Efeu an den Hausecken und dem Giebelrand (Karten mit Alpha; Stoff Efeublatt wie Stufe 3)."""
        import efeu_karten
        S, W = self.S, self.W
        budget = 72 if self.stufe == 4 else 56
        ebenen = [((W[n].o[0], W[n].o[1]), W[n].e, W[n].breite, W[n].n) for n in ("vorn", "hinten", "links", "rechts")]
        zt = self.zt
        def z_grenze(nr, s_):
            return zt - 0.35
        teile = [self.h]
        n = efeu_karten.bewachsen(self.h, teile, ebenen, budget, 53 + 10 * self.stufe, z_grenze, nur_ecken=True, gross=1.2)
        print(f"EFEU Karten: {n} (Budget {budget})")

    def wappen(self):
        import wohnhaus_mensch_s1_g1 as g1
        w = Teil("Wappen", BA, saat=61)
        g = 0.55
        if self.stufe == 4:
            x, z = 0.80, ZB + 1.55
        else:
            x, z = self.portal_x, self.S["z_eg_decke"] + 0.20 + 0.44 * g
        y = self.y0
        o = (x, y, z)
        g1.prisma(w, "Fachwerk", [(a * 1.16 * g, b * 1.12 * g) for a, b in g1.SCHILD], o, (1, 0, 0), (0, 0, 1), (0, -1, 0), 0.0, 0.045, "balken_c")
        g1.prisma(w, "Hausfarbe", [(a * g, b * g) for a, b in g1.SCHILD], o, (1, 0, 0), (0, 0, 1), (0, -1, 0), 0.045, 0.075, "farbholz", farbe=(1.0, 1.0, 1.0, 1.0))
        return w

    def fahne(self):
        f = Teil("Fahne", BA, saat=67)
        x = self.x0 + (3 * self.hw if self.n == 2 else self.hw)
        y = self.y0 + self.S["dicke_vorn"] + 0.55
        z = self.first - 0.45
        hoehe = 1.20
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
        """Brach: Fenster und Tuer vernagelt, Bretter zwischen den Stuetzen der Laube bzw. am Laubengang, Pavillon und Gartentor (Stufe 5)."""
        l = Teil("Leerstand", BA, saat=71)
        for name, f in self.fenster:
            if name.endswith("_gb") or name == "erker": continue
            w = f.w
            for a, b in f.spannen:
                l.brett("Fachwerk", w.P(a - 0.1, f.z0 + 0.05), w.P(b + 0.1, f.z1 - 0.08), 0.15, w.nv, "planken", tiefe=0.13)
                l.brett("Fachwerk", w.P(a - 0.1, f.z1 - 0.02), w.P(b + 0.1, f.z0 + 0.12), 0.15, w.nv, "planken", tiefe=0.155)
        w = self.W["vorn"]
        sm = self.portal_s
        for z in (ZB + 0.55, ZB + 1.05, ZB + 1.6):
            l.brett("Fachwerk", w.P(sm - 0.66, z - 0.06), w.P(sm + 0.66, z + 0.07), 0.17, w.nv, "planken", tiefe=0.12)
        for e in self.leer_extra:
            if e[0] == "laube":
                _, wd, s0, s1 = e
                for z in (0.55, 1.15, 1.75):          # Bretter quer vor der Laube (an den Stuetzen)
                    l.brett("Fachwerk", wd.P(s0 + 0.1, z, 1.08), wd.P(s1 - 0.1, z, 1.08), 0.16, wd.nv, "planken", tiefe=0.04)
            elif e[0] == "bretter":
                _, a, b, hz, nrm = e
                for z in hz:
                    l.brett("Fachwerk", Vector((a[0], a[1], z)), Vector((b[0], b[1], z)), 0.17, Vector(nrm), "planken", tiefe=0.05)
        return l

    def gerueststrecke(self, g, w, s0, s1, hoch, abstand=1.15, innen=0.32):
        """Baugeruest vor der Wand `w` von s0 bis s1: Staender im Raster, Laengsriegel, Beplankung auf drei Ebenen, Gelaender, Diagonale."""
        S = self.S
        eb = (S["z_eg_decke"] + 0.20, S["z_og1_decke"] + 0.25, S["z_og2_decke"] + 0.20)
        n = max(1, int(round((s1 - s0) / 2.4)))
        ss = [s0 + k * (s1 - s0) / n for k in range(n + 1)]
        for s in ss:
            for r in (innen, abstand):
                p = w.P(s, 0.0, r)
                g.stab("Fachwerk", (p.x, p.y, 0), (p.x, p.y, hoch + (0.7 if r == abstand else 0.0)), 0.09, "balken_a")
        for z in eb:
            for s in ss:
                a, c = w.P(s, z - 0.07, innen - 0.05), w.P(s, z - 0.07, abstand + 0.05)
                g.stab("Fachwerk", a, c, 0.08, "balken_b")
            a, c = w.P(s0 - 0.15, z, abstand - 0.08), w.P(s1 + 0.15, z, innen + 0.08)
            g.kasten("Fachwerk", (min(a.x, c.x), min(a.y, c.y), z), (max(a.x, c.x), max(a.y, c.y), z + 0.05), "planken", laengs=w.laengs)
            a2, c2 = w.P(s0, z + 0.95, abstand), w.P(s1, z + 0.95, abstand)
            g.stab("Fachwerk", a2, c2, 0.06, "balken_a")
        a, c = w.P(ss[0], 0.1, abstand), w.P(ss[1], eb[0] - 0.1, abstand)
        g.stab("Fachwerk", a, c, 0.07, "balken_c")
        a, c = w.P(ss[1], eb[0] + 0.1, abstand), w.P(ss[-1], eb[1] - 0.1, abstand)
        g.stab("Fachwerk", a, c, 0.07, "balken_c")

    def geruest(self):
        g = Teil("Geruest", BA, saat=73)
        S = self.S
        hoch = S["traufe"] + 0.5
        w = self.W["vorn"]
        if self.stufe == 4:
            # vor der Laube geht kein Geruest: rechts neben ihr (Front) und an der linken Seite
            self.gerueststrecke(g, w, S["laube"]["x1"] - w.o[0] + 0.45, w.breite + 0.1, hoch)
            self.gerueststrecke(g, self.W["links"], -0.1, self.W["links"].breite + 0.1, hoch)
        else:
            self.gerueststrecke(g, w, -0.1, w.breite + 0.1, hoch)
        for ex in self.geruest_extra:
            ex(g)
        # Leiter an der Front
        w = self.W["vorn"]
        s_l = (S["laube"]["x1"] - w.o[0] + 1.5) if self.stufe == 4 else 3.5
        fuss, kopf = w.P(s_l, 0.0, 1.15 + 0.55), w.P(s_l, S["z_eg_decke"] + 0.0, 1.15 + 0.03)
        for dx in (-0.2, 0.2):
            g.stab("Fachwerk", Vector((fuss.x + dx, fuss.y, 0.0)), Vector((kopf.x + dx, kopf.y, kopf.z)), 0.05, "balken_a")
        for i in range(7):
            p = Vector((fuss.x, fuss.y, 0.0)).lerp(kopf, (i + 0.7) / 7.6)
            g.stab("Fachwerk", p + Vector((-0.2, 0, 0)), p + Vector((0.2, 0, 0)), 0.04, "balken_b")
        return g


def bau_huelle(stufe, opt, schreiben=True):
    """Baut die Huelle (Haupthaus; Stufe 5 mit Gartenhof) und schreibt die GLB (schreiben=False: nur die Daten fuer die Stube)."""
    B.neue_szene()
    S = M.STUFEN[stufe]
    stoffe = B.aussen_stoffe(BLATT)
    import wohnhaus_mensch_s1_g1 as g1
    stoffe["Lehmputz"] = g1.stoff("Lehmputz", BLATT)
    import efeu_karten
    efeu_karten.stoff_anlegen(g1, BLATT)
    H = Haus(stufe)
    H.portal_bauen()
    H.plan()
    H.waende()
    H.fenster_zier()
    H.giebel()
    H.dach()
    H.schlot_bauen()
    if stufe == 4:
        H.laube_bauen()
        H.dachreiter_bauen()
    H.efeu()
    if stufe == 5:
        import wohnhaus_elb_s5_hof as HOF
        HOF.hof_bauen(H)
    wappen, leerstand, geruest = H.wappen(), H.leerstand(), H.geruest()
    fahne = H.fahne()
    TL.scheiben_bauen(H.sch, [f for n, f in H.fenster if n.endswith("_gb")])
    name = f"wohnhaus_elb_s{stufe}_g1"
    if not schreiben: return H, None
    xm, ym, zm = H.schlot_oben
    from wohnhaus_mensch_s1 import Anker
    anker = [Anker("Anker_Tuer", (H.portal_x, H.y0 - 0.2, ZB + 0.02)), Anker("Anker_Schornstein", (xm, ym, zm + 0.3))]
    print("UMRISS Huelle: x %.2f..%.2f, y %.2f..%.2f, z bis %.2f" % B.xyz_umriss([H.h, H.d]))
    z = B.huelle_schreiben(name, "wohnhaus_elb_s45", [H.h, H.d], H.sch, [wappen, leerstand, geruest], fahne, anker, stoffe, opt)
    return H, z


def main():
    opt = B.optionen()
    stufe = int(opt.get("stufe", "4"))
    if stufe not in (4, 5): raise SystemExit("--stufe=<4|5>")
    print(M.tabelle(stufe))
    nur = opt.get("nur", "alles")
    H, z = bau_huelle(stufe, opt, schreiben=nur in ("alles", "huelle"))
    if nur in ("alles", "stube"):
        import wohnhaus_elb_s45_stube as ST
        ST.stube_schreiben(H, opt)


if __name__ == "__main__":
    main()
