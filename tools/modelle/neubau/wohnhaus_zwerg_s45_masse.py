"""Masse der Wohnhaeuser Zwerg, Stufe 4 (Stadtpalais) und Stufe 5 (Stadthof) - reines Python.

    python tools/modelle/neubau/wohnhaus_zwerg_s45_masse.py [--stufe=<4|5>] [--glb=<datei>]


Das Bauskript (wohnhaus_zwerg_s45.py) liest alle Masse von hier. Koordinaten wie bei allen Bauskripten: X rechts, Y nach hinten (Gasse bei -Y,
im Spiel +Z), Z oben, Ursprung = Mitte der belegten Flaeche (Katalog: Stadtpalais 12 x 10 m, Stadthof 16 x 14 m), Vorplatz 2 m: Hausfront
bei y = -3 bzw. -5. Die Raummodule (3,96 x 4,56 m, tools/modelle/raeume/raeume_masse.py) sitzen wie bei den Menschen rechts vorn im Haus,
rechtsbuendig an der Innenseite der rechten Aussenwand und vorn an der Innenseite der Gassenwand; ihre Fenster (Paar zur Gasse bei Modul-x -0,62,
ein Fenster in der rechten Wand) sind die Fenster der Huelle. Geschosshoehen wie beim Menschen-Stadthof (der Raum braucht 2,40 m Licht je Geschoss).

Zwerg Stadtpalais: Quaderhalle 10,8 x 6,8 m mit Walmdach, zwei Eckrisaliten an der Gassenseite (Tuerme 2,05 x 2,0 m, Zinnenkranz) und einem
Mittelrisalit mit Doppeltor und Zinnengiebel; Esse an der Rueckwand. Zwerg Stadthof: Halle 8,0 x 7,8 m RECHTS im Platz mit Zinnengiebel,
Torhaus mit Fallgitter und Zinnen LINKS, Zinnenmauer, Hof mit Brunnen, Schmiede mit Esse und Pultdach an der Rueckwand.
"""
import math
import sys

T = 0.22                        # Aussenwand
DECKE = 0.15                    # Balkenlage mit Dielen (Stube: Kassettendecke zaehlt zur Stube)
Z_BODEN = 0.15                  # Fussboden Erdgeschoss
MODUL_IX, MODUL_IV, MODUL_IH = 1.98, -2.38, 2.18        # Innenmasse des Raummoduls (raeume_masse.py)
MODUL_BODEN, MODUL_LICHT = 0.15, 2.40
MODUL_FENSTER_VORN = [((-1.4467, -0.7050), (1.05, 2.00)), ((-0.5350, 0.2067), (1.05, 2.00))]      # wie wohnhaus_mensch_s23_masse (Modul-Koordinaten)
MODUL_FENSTER_RECHTS = ((-1.4383, -0.6167), (1.05, 2.00))
MODUL_TUER = (0.85, 1.75)
FENSTER_Z_REL = (0.90, 1.85)    # Bruestung und Sturz ueber dem Fussboden des Geschosses (aus dem Modul: 1,05 - 0,15 und 2,00 - 0,15)
LICHT, PFEILER = 0.7417, 0.17   # Breite eines Lichts, Pfeiler zwischen zwei Lichtern (wie Stufe 3)
NEIGUNG_GRAD = {4: 42.0, 5: 42.0}

STUFEN = {
    4: dict(
        name="Stadtpalais", platz=(12.0, 10.0), front=-3.0,
        x0=-5.4, x1=5.4, y0=-3.0, y1=3.8,                           # Quaderhalle 10,8 x 6,8
        z_eg_decke=2.60, z_og1=2.75, z_og1_decke=5.15, traufe=5.30, z_dg_decke=7.70,
        sockel=0.95, zinnen_stufen=4, zinnen_hoehe=0.78,
        achsen=[("paar", -2.58), ("paar", 2.58)],           # OG zur Gasse; Mitte (Risalit): Wappen im Obergeschoss
        eg_fenster=[("paar", -2.58), ("paar", 2.58)],
        portal=0.0, portal_licht=2.0, portal_kaempfer=1.60,                            # Doppeltor
        stube=dict(x0=-1.18, x1=4.82, y0=-2.78, y1=2.22),               # 6,0 x 5,0 innen; Haustuer in der Stubenwand bei x = 0
        modul=dict(dx=3.20, dy=-0.40),                                   # Verschiebung des Raummoduls (Mittelpunkt x, Vorderkante)
        risalit=dict(hx=1.5, vor=0.45),                                  # Mittelrisalit (Doppeltor, Zinnengiebel)
        eckturm=dict(x0=3.75, x1=5.80, y0=-4.10, y1=-2.10, traufe=6.30),   # rechts; links gespiegelt
        esse=dict(x=0.0, y0=3.8, y1=4.40, breite=1.2, oben=9.40),
    ),
    5: dict(
        name="Stadthof", platz=(16.0, 14.0), front=-5.0,
        x0=-0.4, x1=7.6, y0=-5.0, y1=2.8,                           # Halle 8,0 x 7,8, RECHTS im Platz (Torhaus und Hof links; Regel W4: Raummodule an freier Aussenwand)
        z_eg_decke=2.60, z_og1=2.75, z_og1_decke=5.15, traufe=5.30, z_dg_decke=7.70,
        sockel=0.95, zinnen_stufen=6, zinnen_hoehe=0.65,
        achsen=[("paar", 2.18), ("paar", 4.78)],
        eg_fenster=[("paar", 3.20), ("einzel", 4.90), ("einzel", 6.25)],
        portal=1.05, portal_licht=1.10, portal_kaempfer=1.70,                            # Haustuer der Halle
        stube=dict(x0=-0.18, x1=5.82, y0=-4.78, y1=0.22),
        modul=dict(dx=5.40, dy=-2.40),
        torbau=dict(x0=-4.4, x1=-0.4, y0=-5.0, y1=-1.4, traufe=6.0, durchfahrt=2.6, kaempfer=2.20),
        mauer=dict(x0=-7.8, x1=-4.4, y=-5.0, hoehe=2.6, dicke=0.40),
        schmiede=dict(x0=-7.4, x1=-1.6, y0=3.3, y1=6.5, z_vorn=3.7, z_hinten=5.0),
        brunnen=(-4.6, 0.6),
    ),
}


def glb_umriss(pfad, zustand=False):
    """Umriss aller Netze einer GLB in Blender-Koordinaten (x, y = -z, z = y) ohne Geruest und Leerstand (Zustandsteile): (xmin, xmax, ymin, ymax, zmax).
    Reines Python (liest die GLB selbst), damit die Masspruefung den ganzen Umriss misst und nicht nur den Hauskoerper."""
    import json, struct
    d = open(pfad, "rb").read()
    laenge = struct.unpack_from("<I", d, 8)[0]
    off, js, bin_ = 12, None, b""
    while off < laenge:
        l, t = struct.unpack_from("<II", d, off)
        blk = d[off + 8: off + 8 + l]
        if t == 0x4E4F534A: js = json.loads(blk)
        elif t == 0x004E4942: bin_ = blk
        off += 8 + l
    xs, ys, zs = [], [], []
    for n in js["nodes"]:
        if "mesh" not in n or (not zustand and n.get("name") in ("Geruest", "Leerstand")): continue
        t = n.get("translation", [0, 0, 0])
        for p in js["meshes"][n["mesh"]]["primitives"]:
            a = js["accessors"][p["attributes"]["POSITION"]]
            bv = js["bufferViews"][a["bufferView"]]
            o = bv.get("byteOffset", 0) + a.get("byteOffset", 0)
            st = bv.get("byteStride", 12)
            for i in range(a["count"]):
                x, y, z = struct.unpack_from("<fff", bin_, o + i * st)
                xs.append(x + t[0]); ys.append(-(z + t[2])); zs.append(y + t[1])
    return min(xs), max(xs), min(ys), max(ys), max(zs)


def glb_pruefen(stufe, pfad):
    """Soll/Ist des ganzen Umrisses aus der GLB: im Platz des Katalogs (mit Vorplatz) und hoechstens Kern-Blitzhoehe + 0,6 m."""
    S = STUFEN[stufe]
    bx, by = S["platz"]
    x0, x1, y0, y1, zm = glb_umriss(pfad)
    blitz = 13.0 if stufe == 4 else 12.0
    f = lambda v: f"{v:.2f}".replace(".", ",")
    z = [("Umriss aus der GLB im Platz", f"x +-{bx / 2:g}, y +-{by / 2:g}", f"x {f(x0)}..{f(x1)}, y {f(y0)}..{f(y1)}",
          x0 >= -bx / 2 and x1 <= bx / 2 and y0 >= -by / 2 and y1 <= by / 2),
         ("Hoehe aus der GLB", f"<= {f(blitz + 0.6)} (Kern-Blitzhoehe {blitz:g} + 0,6)", f(zm), zm <= blitz + 0.6)]
    x0, x1, y0, y1, zm = glb_umriss(pfad, zustand=True)
    z.append(("Umriss mit Geruest und Leerstand im Platz", f"x +-{bx / 2:g}, y +-{by / 2:g}", f"x {f(x0)}..{f(x1)}, y {f(y0)}..{f(y1)}",
              x0 >= -bx / 2 and x1 <= bx / 2 and y0 >= -by / 2 and y1 <= by / 2))
    return z


def tan_dach(stufe):
    return math.tan(math.radians(NEIGUNG_GRAD[stufe]))


def modul_boden(stufe, geschoss):
    """Fussbodenhoehe des Raummoduls im Obergeschoss (1) oder in der separaten Dachraumszene (2)."""
    S = STUFEN[stufe]
    return S["z_og1"] if geschoss == 1 else S["traufe"]


def modul_versatz(stufe, geschoss):
    """Verschiebung des Raummoduls ins Haus: (dx, dy, dz)."""
    S = STUFEN[stufe]
    return (S["modul"]["dx"], S["modul"]["dy"], modul_boden(stufe, geschoss) - MODUL_BODEN)


def modul_fenster_welt(stufe, geschoss):
    """Die Fenster der Huelle, die zum Raum im Geschoss gehoeren: Gasse (x) und rechte Wand (y, in Hauskoordinaten)."""
    S = STUFEN[stufe]
    dx, dy, dz = modul_versatz(stufe, geschoss)
    vorn = [((a + dx, b + dx), (z0 + dz, z1 + dz)) for (a, b), (z0, z1) in MODUL_FENSTER_VORN]
    (a, b), (z0, z1) = MODUL_FENSTER_RECHTS
    return vorn, ((a + dy, b + dy), (z0 + dz, z1 + dz))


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
    p("Stube innen: vorn an der Innenseite der Gassenwand, im Hauskoerper", f"y {f(S['y0'] + T)}, x {f(S['x0'] + T)}..{f(S['x1'] - T)}",
      f"y {f(st['y0'])}, x {f(st['x0'])}..{f(st['x1'])}",
      abs(st["y0"] - (S["y0"] + T)) < 1e-6 and st["x0"] >= S["x0"] + T - 1e-6 and st["x1"] <= S["x1"] - T + 1e-6)
    sb, st_t = st["x1"] - st["x0"], st["y1"] - st["y0"]
    p("Wohnstube gross (P2: ca. 6 x 5 m)", "5,5..6,2 x 4,8..5,2", f"{f(sb)} x {f(st_t)}", 5.5 <= sb <= 6.2 and 4.8 <= st_t <= 5.2)
    p("Haustuer in der Stubenwand", f"x {f(st['x0'] + 0.9)}..{f(st['x1'] - 0.9)}", f(S["portal"]), st["x0"] + 0.9 <= S["portal"] <= st["x1"] - 0.9)
    p("Stubenhoehe (Kassettendecke)", ">= 2,40", f(S["z_eg_decke"] - Z_BODEN), S["z_eg_decke"] - Z_BODEN >= 2.40)
    for g in (1, 2):
        dx, dy, dz = modul_versatz(stufe, g)
        zb = modul_boden(stufe, g)
        p(f"Raum {'OG' if g == 1 else 'DG'}: Modulboden", f(zb), f(MODUL_BODEN + dz), abs(MODUL_BODEN + dz - zb) < 1e-9)
        decke = zb + MODUL_LICHT
        grenze = S["z_og1_decke"] if g == 1 else S["z_dg_decke"]
        p(f"Raum {'OG' if g == 1 else 'DG'}: Decke unter Balkenlage", f"<= {f(grenze)}", f(decke), decke <= grenze + 1e-6)
        x1 = dx + MODUL_IX
        p(f"Raum {'OG' if g == 1 else 'DG'}: rechtsbuendig an der Innenseite der rechten Wand", f(S["x1"] - T), f(x1), abs(x1 - (S["x1"] - T)) < 1e-6)
        yv = dy + MODUL_IV
        p(f"Raum {'OG' if g == 1 else 'DG'}: vorn an der Innenseite der Gassenwand", f(S["y0"] + T), f(yv), abs(yv - (S["y0"] + T)) < 1e-6)
        yh = dy + MODUL_IH
        p(f"Raum {'OG' if g == 1 else 'DG'}: hinten im Haus", f"<= {f(S['y1'] - T)}", f(yh), yh <= S["y1"] - T)
    if "torbau" in S:
        p("Raummodule an freier Aussenwand: Torhaus steht nicht an der rechten Wand (Regel W4)", f"Torhaus rechts <= {f(S['x0'])}", f(S["torbau"]["x1"]), S["torbau"]["x1"] <= S["x0"] + 1e-6)
    if "eckturm" in S:
        e = S["eckturm"]
        vorn, rechts = modul_fenster_welt(stufe, 1)
        (ya, yb), _ = rechts
        p("Raummodule an freier Aussenwand: Eckturm (rechts) steht nicht vor dem Fenster der rechten Wand (0,20 Gewaende)", f"Eckturm y1 <= {f(ya - 0.20)}", f(e["y1"]), e["y1"] <= ya - 0.20)
        xa = vorn[0][0][0] - 0.17
        p("Raummodule an freier Aussenwand: Eckturm steht nicht vor dem Fensterpaar zur Gasse (Sohlbank 0,17)", f"Eckturm x0 >= {f(vorn[1][0][1] + 0.17)}", f(e["x0"]), e["x0"] >= vorn[1][0][1] + 0.17)
        p("Raummodule an freier Aussenwand: Mittelrisalit steht nicht vor dem Fensterpaar", f"Risalit hx <= {f(xa)}", f(S["risalit"]["hx"]), S["risalit"]["hx"] <= xa)
        p("Eckturm im Platz (mit 0,18 Kragsteinen)", f"x <= {f(bx / 2)}", f(e["x1"] + 0.18), e["x1"] + 0.18 <= bx / 2 and e["y0"] - 0.18 >= -by / 2)
    ng = NEIGUNG_GRAD[stufe]
    hw = (S["y1"] - S["y0"]) / 2 if stufe == 4 else (S["x1"] - S["x0"]) / 2
    first = S["traufe"] + hw * tan_dach(stufe)
    krone = S["traufe"] + S["zinnen_stufen"] * S["zinnen_hoehe"]
    blitz = 13.0 if stufe == 4 else 12.0
    if stufe == 5:
        p("Zinnengiebelkrone ueber dem First", f">= {f(first)}", f(krone), krone >= first + 0.05)
    else:
        p("Zinnengiebel (Mittelrisalit) ueber der Traufe", f">= {f(S['traufe'] + 2.0)}", f(krone), krone >= S["traufe"] + 2.0)
    kopf = 0.62 if stufe == 5 else 0.40
    p(f"Krone mit Zinnenkopf <= Kern-Blitzhoehe ({blitz:g} m) + 0,6", f"<= {f(blitz + 0.6)}", f(krone + 0.08 + kopf), krone + 0.08 + kopf <= blitz + 0.6)
    p(f"Dachneigung {ng:g} Grad", "40..52", f(ng), 40 <= ng <= 52)
    return z


def tabelle(stufe):
    zeilen = [f"Soll/Ist Wohnhaus Zwerg Stufe {stufe} ({STUFEN[stufe]['name']})"]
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
        if "glb" in opt:                       # --glb=<datei>: ganzer Umriss und Hoehe aus der GLB (mit --stufe)
            for name, soll, ist, ok in glb_pruefen(s_, opt["glb"]):
                print(f"  [{'ok' if ok else 'FEHLER':6}] {name}: Soll {soll}, Ist {ist}")
                bad |= not ok
    if bad:
        sys.exit(1)
