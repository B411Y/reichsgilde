"""Masse der Wohnhaeuser Halbling, Stufe 4 (Stadtpalais) und Stufe 5 (Stadthof) - reines Python, nach dem Muster von wohnhaus_mensch_s45_masse.py.

    python tools/modelle/neubau/wohnhaus_halbling_s45_masse.py [--stufe=<4|5>] [--glb=<datei.glb>]


Koordinaten wie bei allen Bauskripten: X rechts, Y nach hinten (Gasse bei -Y), Z oben, Ursprung = Mitte der belegten Flaeche (Katalog: Stadtpalais
12 x 10 m, Stadthof 16 x 14 m), Vorplatz 2 m: Hausfront bei y = -3 bzw. -5. Die Raummodule (3,96 x 4,56 m, tools/modelle/raeume/raeume_masse.py) sitzen
rechts vorn, rechtsbuendig an der Innenseite der rechten Aussenwand und vorn an der Innenseite der Gassenwand; ihre Fenster sind die Fenster der Huelle.
Die Raummodule haben Menschenhoehe (2,40 licht, Regel der Halblinge wie in s1 bis s3); drei Geschosse brauchen darum eine Traufe von 7,85 m
(Plan: 6,8 bzw. 6,0 m - nicht erreichbar, siehe BERICHT_HALBLING.md).
"""
import math
import sys

import wohnhaus_mensch_s45_masse as MM      # Konstanten, GLB-Umriss und Modulversatz der Menschen (unveraendert, nur gelesen)

T, Z_BODEN = MM.T, MM.Z_BODEN
MODUL_IX, MODUL_IV, MODUL_IH, MODUL_BODEN, MODUL_LICHT = MM.MODUL_IX, MM.MODUL_IV, MM.MODUL_IH, MM.MODUL_BODEN, MM.MODUL_LICHT
FENSTER_Z_REL = MM.FENSTER_Z_REL
LICHT, PFEILER = MM.LICHT, MM.PFEILER
NEIGUNG_GRAD = {4: 52.0, 5: 40.0}
glb_umriss = MM.glb_umriss

_VERT = dict(z_eg_decke=2.60, z_og1=2.75, z_og1_decke=5.15, z_og2=5.30, z_og2_decke=7.70, traufe=7.85)

STUFEN = {
    4: dict(
        name="Stadtpalais", platz=(12.0, 10.0), front=-3.0,
        x0=-5.4, x1=5.4, y0=-3.0, y1=3.6,                          # Backsteinpalais 10,8 x 6,6
        sockel=0.60, giebel_stufen=3, giebel_hoehe=0.917, dicke_vorn=0.36, dicke_hinten=0.30, **_VERT,
        # Fenster zur Gasse, Obergeschosse: Einzel, Paar, Paar, Paar, Einzel (Paar bei 2,58 = Fenster des Raummoduls), symmetrisch zur Mitte
        achsen=[("einzel", -4.25), ("paar", -2.58), ("paar", 0.0), ("paar", 2.58), ("einzel", 4.25)],
        eg_fenster=[("paar", -1.70), ("einzel", -0.10), ("paar", 2.58), ("einzel", 4.25)], portal=-3.83,
        stube=dict(x0=-5.18, x1=0.82, y0=-2.78, y1=2.22),            # 6,0 x 5,0 innen
        modul=dict(dx=3.20, dy=-0.40),
        links_y={"eg": [0.2], "og1": [-0.6, 2.0], "og2": [-0.6, 2.0]},
        rechts_y={"eg": [-1.4, 1.9], "og1": [2.7], "og2": [2.7]},
    ),
    5: dict(
        name="Stadthof", platz=(16.0, 14.0), front=-5.0,
        x0=0.8, x1=7.6, y0=-5.0, y1=2.4,                           # Haupthaus 6,8 x 7,4, RECHTS im Platz (Regel W4: Raummodule an freier Aussenwand)
        sockel=0.60, giebel_stufen=5, giebel_hoehe=0.66, dicke_vorn=0.36, dicke_hinten=0.30, **_VERT,
        achsen=[("paar", 2.18), ("paar", 4.78), ("einzel", 6.45)],
        eg_fenster=[("paar", 4.78), ("einzel", 6.35)], portal=2.20,
        stube=dict(x0=1.02, x1=7.02, y0=-4.78, y1=0.22),
        modul=dict(dx=5.40, dy=-2.40),
        links_y={"eg": [], "og1": [0.9], "og2": [0.9]},                # links stoesst bis y -1,8 der Torbau an; in der Stube stehen dort Schrank und Wappenwand
        rechts_y={"eg": [-1.2], "og1": [], "og2": []},
        torbau=dict(x0=-3.6, x1=0.8, y0=-5.0, y1=-1.8, traufe=4.5, durchfahrt=2.6, kaempfer=2.4),
        mauer=dict(x0=-7.8, x1=-3.6, y=-5.0, hoehe=1.8, dicke=0.40),
        scheune=dict(x0=-7.4, x1=-1.4, y0=2.7, y1=6.4, traufe=3.6),
        brunnen=(-4.8, -0.6),
    ),
}


def tan_dach(stufe):
    return math.tan(math.radians(NEIGUNG_GRAD[stufe]))


def modul_boden(stufe, geschoss):
    S = STUFEN[stufe]
    return S["z_og1"] if geschoss == 1 else S["z_og2"]


def modul_versatz(stufe, geschoss):
    """Verschiebung des Raummoduls ins Haus: (dx, dy, dz)."""
    S = STUFEN[stufe]
    return (S["modul"]["dx"], S["modul"]["dy"], modul_boden(stufe, geschoss) - MODUL_BODEN)


def modul_fenster_welt(stufe, geschoss):
    S = STUFEN[stufe]
    dx, dy, dz = modul_versatz(stufe, geschoss)
    vorn = [((a + dx, b + dx), (z0 + dz, z1 + dz)) for (a, b), (z0, z1) in MM.MODUL_FENSTER_VORN]
    (a, b), (z0, z1) = MM.MODUL_FENSTER_RECHTS
    return vorn, ((a + dy, b + dy), (z0 + dz, z1 + dz))


def glb_pruefen(stufe, pfad):
    """Umriss und Hoehe aus der GLB (ohne Geruest und Leerstand): im Platz des Katalogs und hoechstens Kern-Blitzhoehe + 0,6 m."""
    S = STUFEN[stufe]
    bx, by = S["platz"]
    x0, x1, y0, y1, zm = glb_umriss(pfad)
    blitz = 13.0 if stufe == 4 else 12.0
    f = lambda v: f"{v:.2f}".replace(".", ",")
    return [("Umriss aus der GLB im Platz", f"x +-{bx / 2:g}, y +-{by / 2:g}", f"x {f(x0)}..{f(x1)}, y {f(y0)}..{f(y1)}",
             x0 >= -bx / 2 and x1 <= bx / 2 and y0 >= -by / 2 and y1 <= by / 2),
            ("Hoehe aus der GLB", f"<= {f(blitz + 0.6)} (Kern-Blitzhoehe {blitz:g} + 0,6)", f(zm), zm <= blitz + 0.6),
            ("Front bei y (Vorplatz 2 m)", f(-by / 2 + 2.0), f(y0), abs(y0 - (-by / 2 + 2.0)) < 1.0)]


def soll_ist(stufe):
    S = STUFEN[stufe]
    z = []
    f = lambda v: f"{v:.2f}".replace(".", ",")
    def p(name, soll, ist, ok): z.append((name, soll, ist, ok))
    bx, by = S["platz"]
    p("Belegte Flaeche (Katalog)", f"x +-{bx / 2:g}, y +-{by / 2:g}", f"Hauskoerper x {f(S['x0'])}..{f(S['x1'])}, y {f(S['y0'])}..{f(S['y1'])}",
      S["x0"] >= -bx / 2 and S["x1"] <= bx / 2 and S["y0"] >= -by / 2 + 2.0 - 1e-9 and S["y1"] <= by / 2)
    p("Front mit 2 m Vorplatz", f(-by / 2 + 2.0), f(S["y0"]), abs(S["y0"] - (-by / 2 + 2.0)) < 1e-9)
    st = S["stube"]
    p("Stube innen = Aussenwand - Wand (vorn, links)", f"{f(S['y0'] + T)} / {f(S['x0'] + T)}", f"{f(st['y0'])} / {f(st['x0'])}",
      abs(st["y0"] - (S["y0"] + T)) < 1e-6 and abs(st["x0"] - (S["x0"] + T)) < 1e-6)
    sb, st_t = st["x1"] - st["x0"], st["y1"] - st["y0"]
    p("Wohnstube gross (P2: ca. 6 x 5 m)", "5,5..6,2 x 4,8..5,2", f"{f(sb)} x {f(st_t)}", 5.5 <= sb <= 6.2 and 4.8 <= st_t <= 5.2)
    p("Stubenhoehe (Kassettendecke)", ">= 2,40", f(S["z_eg_decke"] - Z_BODEN), S["z_eg_decke"] - Z_BODEN >= 2.40)
    for g in (1, 2):
        dx, dy, dz = modul_versatz(stufe, g)
        zb = modul_boden(stufe, g)
        decke = zb + MODUL_LICHT
        grenze = S["z_og1_decke"] if g == 1 else S["z_og2_decke"]
        p(f"Raum Obergeschoss {g}: Decke unter Balkenlage", f"<= {f(grenze)}", f(decke), decke <= grenze + 1e-6)
        x1 = dx + MODUL_IX
        p(f"Raum Obergeschoss {g}: rechtsbuendig an der Innenseite der rechten Wand", f(S["x1"] - T), f(x1), abs(x1 - (S["x1"] - T)) < 1e-6)
        yv = dy + MODUL_IV
        p(f"Raum Obergeschoss {g}: vorn an der Innenseite der Gassenwand", f(S["y0"] + T), f(yv), abs(yv - (S["y0"] + T)) < 1e-6)
        yh = dy + MODUL_IH
        p(f"Raum Obergeschoss {g}: hinten im Haus", f"<= {f(S['y1'] - T)}", f(yh), yh <= S["y1"] - T)
    if "torbau" in S:
        p("Raummodule an freier Aussenwand: Torbau steht nicht an der rechten Wand (Regel W4)", f"Torbau rechts <= {f(S['x0'])}", f(S["torbau"]["x1"]),
          S["torbau"]["x1"] <= S["x0"] + 1e-6)
    hw = (S["x1"] - S["x0"]) / (2 * (3 if stufe == 4 else 1))
    first = S["traufe"] + hw * tan_dach(stufe)
    krone = S["traufe"] + S["giebel_stufen"] * S["giebel_hoehe"]
    blitz = 13.0 if stufe == 4 else 12.0
    p("Giebelkrone ueber dem First", f">= {f(first)}", f(krone), krone >= first + 0.05)
    p(f"Krone mit Rundkappe <= Kern-Blitzhoehe ({blitz:g} m) + 0,6", f"<= {f(blitz + 0.6)}", f(krone + 0.4), krone + 0.4 <= blitz + 0.6)
    p(f"Dachneigung {NEIGUNG_GRAD[stufe]:g} Grad", "40..52", f(NEIGUNG_GRAD[stufe]), 40 <= NEIGUNG_GRAD[stufe] <= 52)
    return z


def tabelle(stufe):
    zeilen = [f"Soll/Ist Wohnhaus Halbling Stufe {stufe} ({STUFEN[stufe]['name']})"]
    for name, soll, ist, ok in soll_ist(stufe):
        zeilen.append(f"  [{'ok' if ok else 'FEHLER':6}] {name}: Soll {soll}, Ist {ist}")
    fehler = sum(1 for *_, ok in soll_ist(stufe) if not ok)
    zeilen.append("Soll/Ist: ok" if not fehler else f"Soll/Ist: {fehler} Fehler")
    return "\n".join(zeilen)


if __name__ == "__main__":
    opt = dict((a[2:].split("=", 1) + ["1"])[:2] for a in sys.argv[1:] if a.startswith("--"))
    stufen = [int(opt["stufe"])] if "stufe" in opt else [4, 5]
    bad = False
    for s_ in stufen:
        print(tabelle(s_))
        bad |= any(not ok for *_, ok in soll_ist(s_))
        if "glb" in opt:
            for name, soll, ist, ok in glb_pruefen(s_, opt["glb"]):
                print(f"  [{'ok' if ok else 'FEHLER':6}] {name}: Soll {soll}, Ist {ist}")
                bad |= not ok
    if bad:
        sys.exit(1)
