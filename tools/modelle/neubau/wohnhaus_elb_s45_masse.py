"""Masse der Wohnhaeuser Elb, Stufe 4 (Stadtpalais) und Stufe 5 (Stadthof) - reines Python.

    python tools/modelle/neubau/wohnhaus_elb_s45_masse.py [--stufe=<4|5>] [--glb=<datei.glb>]

Nach dem Muster von wohnhaus_mensch_s45_masse.py (diese Datei wird nur gelesen, nicht geaendert). Koordinaten: X rechts, Y nach hinten (Gasse bei
-Y, im Spiel +Z), Z oben, Ursprung = Mitte der belegten Flaeche (Katalog: Stadtpalais 12 x 10 m, Stadthof 16 x 14 m), Vorplatz 2 m: Hausfront bei
y = -3 bzw. -5. Raummodule (3,96 x 4,56 m) rechts vorn, rechtsbuendig an der Innenseite der rechten Aussenwand: die rechte Wand und die Gassenwand
vor dem Modul bleiben frei (Regel W4); beim Stadthof liegt das Haupthaus deshalb RECHTS im Platz, Gartenmauer, Laubengang und Hof links.

Abweichungen vom Plan (Elb): Traufe s4 8,10 m statt 7,6 m (zwei Raummodule mit 2,40 m licht uebereinander brauchen mit der Stube drei Geschosse bis
7,95 m; der Mensch liegt bei 8,25 m), Dach s4 55 Grad (Plan 58), s5 40 Grad (Plan: Krone ca. 12 m bei Kern-Blitzhoehe 12 m).
"""
import math
import sys

T = 0.22                        # Aussenwand
Z_BODEN = 0.15                  # Fussboden Erdgeschoss
MODUL_IX, MODUL_IV, MODUL_IH = 1.98, -2.38, 2.18        # Innenmasse des Raummoduls (raeume_masse.py)
MODUL_BODEN, MODUL_LICHT = 0.15, 2.40
MODUL_FENSTER_VORN = [((-1.4467, -0.7050), (1.05, 2.00)), ((-0.5350, 0.2067), (1.05, 2.00))]      # Modul-Koordinaten (wie Mensch)
MODUL_FENSTER_RECHTS = ((-1.4383, -0.6167), (1.05, 2.00))
FENSTER_Z_REL = (0.90, 1.85)    # Bruestung und Sturz ueber dem Fussboden des Geschosses
LICHT, PFEILER = 0.7417, 0.17   # Breite eines Lichts, Pfeiler zwischen zwei Lichtern (wie Stufe 3)
NEIGUNG_GRAD = {4: 55.0, 5: 40.0}
TUER_HOCH = 2.10                # Haustuer und Zimmertueren licht (groesster Elb 1,90 + 0,20, elb_masse.py)
BRUSTUNG = 0.25                 # Schildgiebel steht so weit ueber der Dachdeckung (wie Stufe 3)
FIALE_HOCH, FIALE_SPITZE = 0.50, 0.42
ELB_GROESST = 1.90

STUFEN = {
    4: dict(
        name="Stadtpalais", platz=(12.0, 10.0), front=-3.0,
        x0=-4.8, x1=4.8, y0=-3.0, y1=3.8,                           # Hauskoerper 9,6 x 6,8
        z_eg_decke=2.85, z_og1=3.00, z_og1_decke=5.40, z_og2=5.55, z_og2_decke=7.95, traufe=8.10,
        sockel=1.0, dicke_vorn=0.36, dicke_hinten=0.30,
        achsen=[("paar", -3.20), ("paar", -0.80)],                  # OG-Fenster zur Gasse links vom Raummodul (das Paar des Moduls kommt aus modul_fenster_welt)
        eg_fenster=[("paar", -1.90), ("paar", 2.00), ("einzel", 3.65)], portal=-3.60,
        stube=dict(x0=-4.58, x1=1.42, y0=-2.78, y1=2.22),           # 6,0 x 5,0 innen
        modul=dict(dx=2.60, dy=-0.40),
        laube=dict(x0=-4.50, x1=0.30, tiefe=1.20, z=2.55),          # Holzlaube vor der Front (4,8 x 1,2 m), Dachoberkante an der Wand
        reiter=(-2.40, 0.40),                                       # Dachreiter auf dem linken First
        schlot=(2.40, 2.20),
    ),
    5: dict(
        name="Stadthof", platz=(16.0, 14.0), front=-5.0,
        x0=0.0, x1=7.6, y0=-5.0, y1=2.6,                            # Haupthaus 7,6 x 7,6, RECHTS im Platz (Regel W4)
        z_eg_decke=2.60, z_og1=2.75, z_og1_decke=5.15, z_og2=5.30, z_og2_decke=7.70, traufe=7.85,
        sockel=1.0, dicke_vorn=0.36, dicke_hinten=0.30,
        achsen=[("paar", 2.40)],
        eg_fenster=[("paar", 3.30), ("einzel", 5.00), ("einzel", 6.50)], portal=1.45,
        stube=dict(x0=0.22, x1=6.22, y0=-4.78, y1=0.22),
        modul=dict(dx=5.40, dy=-2.40),
        mauer=dict(x0=-7.7, x1=0.0, y=-5.0, hoehe=1.4, dicke=0.36, tor=-4.0, tor_licht=1.5, y_hinten=6.7),     # Gartenmauer mit Kielbogentor
        laubengang=dict(x=0.0, tiefe=1.5, y0=-3.8, y1=1.2, z=2.50),
        pavillon=(-5.8, 4.8, 1.55),                                 # Mitte x, y und Umkreisradius des Sechsecks
        linde=(-2.2, 4.4),
        brunnen=(-3.2, -1.3),
        schlot=(3.8, 1.1),
    ),
}


def glb_umriss(pfad, alle=False):
    """Umriss aller Netze einer GLB in Blender-Koordinaten (x, y = -z, z = y) ohne Geruest und Leerstand (Zustandsteile): (xmin, xmax, ymin, ymax, zmax).
    Reines Python (liest die GLB selbst)."""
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
        if "mesh" not in n or (not alle and n.get("name") in ("Geruest", "Leerstand")): continue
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


def glb_pruefen(stufe, pfad, alle=False):
    """Soll/Ist des ganzen Umrisses aus der GLB: im Platz des Katalogs (mit Vorplatz) und hoechstens Kern-Blitzhoehe + 0,6 m."""
    S = STUFEN[stufe]
    bx, by = S["platz"]
    x0, x1, y0, y1, zm = glb_umriss(pfad, alle)
    blitz = 13.0 if stufe == 4 else 12.0
    f = lambda v: f"{v:.2f}".replace(".", ",")
    return [("Umriss aus der GLB im Platz" + (" (mit Geruest und Leerstand)" if alle else ""), f"x +-{bx / 2:g}, y +-{by / 2:g}", f"x {f(x0)}..{f(x1)}, y {f(y0)}..{f(y1)}",
             x0 >= -bx / 2 and x1 <= bx / 2 and y0 >= -by / 2 and y1 <= by / 2),
            ("Hoehe aus der GLB", f"<= {f(blitz + 0.6)} (Kern-Blitzhoehe {blitz:g} + 0,6)", f(zm), zm <= blitz + 0.6)]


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
    """Die Fenster der Huelle, die zum Raum im Geschoss gehoeren: Gasse (x) und rechte Wand (y, in Hauskoordinaten)."""
    dx, dy, dz = modul_versatz(stufe, geschoss)
    vorn = [((a + dx, b + dx), (z0 + dz, z1 + dz)) for (a, b), (z0, z1) in MODUL_FENSTER_VORN]
    (a, b), (z0, z1) = MODUL_FENSTER_RECHTS
    return vorn, ((a + dy, b + dy), (z0 + dz, z1 + dz))


def anzahl_daecher(stufe):
    return 2 if stufe == 4 else 1


def krone(stufe):
    """Oberkante des Schildgiebels (Mitte) ueber der Dachlinie."""
    S = STUFEN[stufe]
    hw = (S["x1"] - S["x0"]) / (2 * anzahl_daecher(stufe))
    return S["traufe"] + hw * tan_dach(stufe) + 0.10 + BRUSTUNG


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
    sb, stt = st["x1"] - st["x0"], st["y1"] - st["y0"]
    p("Wohnstube gross (P2: ca. 6 x 5 m)", "5,5..6,2 x 4,8..5,2", f"{f(sb)} x {f(stt)}", 5.5 <= sb <= 6.2 and 4.8 <= stt <= 5.2)
    p("Stubenhoehe fuer Elben (Kassettendecke, Kronleuchter)", f">= {f(ELB_GROESST + 0.40)}", f(S["z_eg_decke"] - Z_BODEN), S["z_eg_decke"] - Z_BODEN >= ELB_GROESST + 0.40)
    for g in (1, 2):
        dx, dy, dz = modul_versatz(stufe, g)
        zb = modul_boden(stufe, g)
        p(f"Raum Obergeschoss {g}: Modulboden", f(zb), f(MODUL_BODEN + dz), abs(MODUL_BODEN + dz - zb) < 1e-9)
        decke = zb + MODUL_LICHT
        grenze = S["z_og1_decke"] if g == 1 else S["z_og2_decke"]
        p(f"Raum Obergeschoss {g}: Decke unter Balkenlage", f"<= {f(grenze)}", f(decke), decke <= grenze + 1e-6)
        x1 = dx + MODUL_IX
        p(f"Raum Obergeschoss {g}: rechtsbuendig an der Innenseite der rechten Wand", f(S["x1"] - T), f(x1), abs(x1 - (S["x1"] - T)) < 1e-6)
        yv = dy + MODUL_IV
        p(f"Raum Obergeschoss {g}: vorn an der Innenseite der Gassenwand", f(S["y0"] + T), f(yv), abs(yv - (S["y0"] + T)) < 1e-6)
        yh = dy + MODUL_IH
        p(f"Raum Obergeschoss {g}: hinten im Haus", f"<= {f(S['y1'] - T)}", f(yh), yh <= S["y1"] - T)
        h_ = MODUL_LICHT
        p(f"Raum Obergeschoss {g}: Raumhoehe fuer Elben", f">= {f(ELB_GROESST + 0.30)}", f(h_), h_ >= ELB_GROESST + 0.30)
    if "mauer" in S:
        m = S["mauer"]
        p("Raummodule an freier Aussenwand: Gartenmauer und Laubengang stehen links des Haupthauses (Regel W4)", f"Mauer rechts <= {f(S['x0'])}", f(m["x1"]), m["x1"] <= S["x0"] + 1e-6)
        lg = S["laubengang"]
        p("Laubengang an der linken (Hof-)Wand", f"x <= {f(S['x0'])}", f(lg["x"]), lg["x"] <= S["x0"] + 1e-6)
    if "laube" in S:
        lb = S["laube"]
        p("Holzlaube im Vorplatz (Front bis -by/2)", f">= {f(-by / 2)}", f(S["y0"] - lb["tiefe"]), S["y0"] - lb["tiefe"] >= -by / 2)
        dx, _dy, _dz = modul_versatz(stufe, 1)
        vorn, _r = modul_fenster_welt(stufe, 1)
        p("Laube liegt im Erdgeschoss unter den OG-Fenstern der Raummodule (Dach unter Brustung)", f"Laubendach <= {f(S['z_og1'] + FENSTER_Z_REL[0])}", f(lb["z"] + 0.5),
          lb["z"] + 0.5 <= S["z_og1"] + FENSTER_Z_REL[0])
    n = anzahl_daecher(stufe)
    hw = (S["x1"] - S["x0"]) / (2 * n)
    first = S["traufe"] + hw * tan_dach(stufe)
    blitz = 13.0 if stufe == 4 else 12.0
    k = krone(stufe)
    p("Giebelkrone ueber dem First", f">= {f(first)}", f(k), k >= first + 0.05)
    top = k + FIALE_HOCH + FIALE_SPITZE + 0.1
    p(f"Krone mit Fiale und Knospe <= Kern-Blitzhoehe ({blitz:g} m) + 0,6", f"<= {f(blitz + 0.6)}", f(top), top <= blitz + 0.6)
    ng = NEIGUNG_GRAD[stufe]
    p(f"Dachneigung {ng:g} Grad", "38..58", f(ng), 38 <= ng <= 58)
    return z


def tabelle(stufe):
    zeilen = [f"Soll/Ist Wohnhaus Elb Stufe {stufe} ({STUFEN[stufe]['name']})"]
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
            for alle in (False, True):
                for name, soll, ist, ok in glb_pruefen(s_, opt["glb"], alle):
                    print(f"  [{'ok' if ok else 'FEHLER':6}] {name}: Soll {soll}, Ist {ist}")
                    bad |= not ok
    if bad:
        sys.exit(1)
