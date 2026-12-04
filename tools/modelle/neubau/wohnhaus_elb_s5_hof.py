"""Gartenhof des Stadthofs (Elb, Stufe 5): Gartenmauer mit Kielbogentor, Laubengang an der Hofseite, sechseckiger Pavillon, Linde, Brunnenschale, Wege.


Wird von wohnhaus_elb_s45.py (bau_huelle, Stufe 5) nach dem Haupthaus aufgerufen und haengt seine Flaechen an dieselben Teile Haus und Dach (ein Stoff =
ein Primitiv, keine neuen Stoffe). Masse: wohnhaus_elb_s45_masse.STUFEN[5]. Der Hof ist nur Aussenansicht (keine Buerger im Hof).
"""
import math

from mathutils import Vector

import wohnhaus_s45_teile as TL
import wohnhaus_elb_s45_masse as M
import wohnhaus_elb_s45_teile as ET
from wohnhaus_s45_teile import Wand, STEIN, HOLZ, SCHIEFER, EZ

HB = ET.HB


def gartenmauer(H):
    """Niedrige Gartenmauer (1,4 m, Haustein-Bruchstein) an der Gassenseite des Hofs mit Pfeilern, Deckplatten und einem Kielbogentor mit Fiale-Pfeilern."""
    S = H.S["mauer"]
    h = H.h
    x0, x1, y, hoch, dicke = S["x0"], S["x1"], S["y"], S["hoehe"], S["dicke"]
    w = Wand((x0, y), (1, 0), x1 - x0, (0, -1))
    tor = S["tor"] - x0
    br = S["tor_licht"] / 2
    pf = 0.28                               # halbe Pfeilerbreite
    ph = 2.30                               # Pfeilerhoehe
    a_, b_ = tor - br - 2 * pf, tor + br + 2 * pf
    EP = 0.62                                # Eckpfeiler (quadratisch, 12 cm vor den Mauerfluchten): die Mauern enden an seinen Seiten
    # Mauer links und rechts des Tors (die Enden am Torpfeiler bleiben offen; rechts endet die Mauer 4 cm vor dem Haus)
    TL.mauer(h, w, -0.10, hoch, EP, a_, band="bruchstein", pfeiler=None, dicke=dicke, enden=(False, False))
    TL.mauer(h, w, -0.10, hoch, b_, w.breite - 0.04, band="bruchstein", pfeiler=None, dicke=dicke, enden=(False, False))
    sp = 6.45                                # Zwischenpfeiler vor dem Haus
    TL.wkasten(h, w, sp - 0.27, sp + 0.27, 0.0, 0.12, -0.10, hoch + 0.20, HB, laengs="z", ohne=("-z",))
    TL.wkasten(h, w, sp - 0.32, sp + 0.32, 0.0, 0.17, hoch + 0.20, hoch + 0.28, HB, laengs=w.laengs, ohne=("-z",))
    # Pfeiler am Tor (Haustein, Deckplatte, Fiale mit Knospe)
    for sm, aussen in ((tor - br - pf, -1), (tor + br + pf, 1)):
        ohne = ("-z", "-x") if aussen < 0 else ("-z", "+x")      # die Seite zur Mauer ist offen
        TL.wkasten(h, w, sm - pf, sm + pf, -dicke, 0.06, -0.10, ph, HB, laengs="z", ohne=ohne)
        TL.wkasten(h, w, sm - pf - 0.06, sm + pf + 0.06, -dicke - 0.04, 0.10, ph, ph + 0.08, HB, laengs=w.laengs, ohne=("-z",))
        ET.fiale_elb(h, w, sm, 0.0, ph + 0.08, 0.30, 0.34, b=0.22, tief=0.22)
    # Kielbogen zwischen den Pfeilern (Relief) und Torfluegel aus Brettern; im Tor liegt kein Boden-Stein
    zk = 1.90
    ET.kielbogen_zug(h, w, tor - br, tor + br, zk, 0.42, n=6, breite=0.10, relief=0.08, mit_knospe=True)
    ET.zug(h, w, [(tor - br, 0.0), (tor - br, zk)], 0.10, 0.08)
    ET.zug(h, w, [(tor + br, 0.0), (tor + br, zk)], 0.10, 0.08)
    # Torfluegel: senkrechte Bretter, oben im Kielbogen, in der halben Mauerdicke
    kb = ET.kielbogen(tor - br + 0.05, tor + br - 0.05, zk, 0.38, 10)
    kurve = lambda s: _hoehe(kb, s)
    n = 10
    v0, v1, m = h.baender["planken"]
    for i in range(n):
        a, c = tor - br + 0.05 + i * (2 * br - 0.10) / n, tor - br + 0.05 + (i + 1) * (2 * br - 0.10) / n
        za, zc = zk + kurve(a), zk + kurve(c)
        u = (i * 0.31) % 1
        h.vieleck(HOLZ, [w.P(a, 0.0, -0.14), w.P(c, 0.0, -0.14), w.P(c, zc, -0.14), w.P(a, za, -0.14)],
                  [(u, v1 - 0.004), (u, v0 + 0.004), (u + zc / m, v0 + 0.004), (u + za / m, v1 - 0.004)][:4], zu=w.P(tor, 1.0, 2.0))
    for z in (0.45, 1.35):
        h.rechteck(STEIN, w.P(tor - br + 0.07, z - 0.05, -0.14 + 0.012), w.ev, EZ, 2 * br - 0.14, 0.10, "eisen", zu=w.P(tor, z, 2.0))
    # Leerstand: Bretter quer vor dem Tor
    H.leer_extra.append(("bretter", (x0 + tor - br - 0.05, y - 0.12), (x0 + tor + br + 0.05, y - 0.12), (0.45, 1.0, 1.55), (0, -1, 0)))
    H.geruest_extra.append(lambda g: _tor_geruest(H, g, x0 + tor, y))
    # Seiten- und Rueckmauer des Gartens: links bis zum hinteren Eckpfeiler, hinten bis zum Eckpfeiler am rechten Ende
    yh = S["y_hinten"]
    xr = M.STUFEN[5]["x1"] + 0.10
    wl = Wand((x0, y), (0, 1), yh - y, (-1, 0))
    TL.mauer(h, wl, -0.10, hoch, EP, wl.breite - EP, band="bruchstein", pfeiler=None, dicke=dicke, enden=(False, False))
    wr = Wand((x0, yh), (1, 0), xr - x0, (0, 1))
    TL.mauer(h, wr, -0.10, hoch, EP, wr.breite - EP, band="bruchstein", pfeiler=None, dicke=dicke, enden=(False, False))
    # Eckpfeiler: vorn links, hinten links, hinten rechts
    for (cx, cy, nx_, ny_) in ((x0, y, 1, 1), (x0, yh, 1, -1), (xr, yh, -1, -1)):
        xa, xb = sorted((cx - 0.12 * nx_, cx + nx_ * EP))
        ya, yb = sorted((cy - 0.12 * ny_, cy + ny_ * EP))
        h.kasten(STEIN, (xa, ya, -0.10), (xb, yb, hoch + 0.20), HB, ohne=("-z",), laengs="z")
        h.kasten(STEIN, (xa - 0.05, ya - 0.05, hoch + 0.20), (xb + 0.05, yb + 0.05, hoch + 0.28), HB, ohne=("-z",), laengs="x")
        ET.knospe(h, ((xa + xb) / 2, (ya + yb) / 2, hoch + 0.30), 0.07, stoff=STEIN, band=HB)
    for sp in (3.6, 7.2):                    # Zwischenpfeiler links
        TL.wkasten(h, wl, sp - 0.27, sp + 0.27, 0.0, 0.12, -0.10, hoch + 0.20, HB, laengs="z", ohne=("-z",))
        TL.wkasten(h, wl, sp - 0.32, sp + 0.32, 0.0, 0.17, hoch + 0.20, hoch + 0.28, HB, laengs=wl.laengs, ohne=("-z",))
    for sp in (5.0, 9.0, 12.5):              # Zwischenpfeiler hinten
        TL.wkasten(h, wr, sp - 0.27, sp + 0.27, 0.0, 0.12, -0.10, hoch + 0.20, HB, laengs="z", ohne=("-z",))
        TL.wkasten(h, wr, sp - 0.32, sp + 0.32, 0.0, 0.17, hoch + 0.20, hoch + 0.28, HB, laengs=wr.laengs, ohne=("-z",))
    # Efeu an den Mauern
    import efeu_karten
    eb = [((x0, y), (1, 0), w.breite, (0, -1)), ((x0, y), (0, 1), wl.breite, (-1, 0)), ((x0, yh), (1, 0), wr.breite, (0, 1))]
    n_ = efeu_karten.bewachsen(h, [h], eb, 30, 91, lambda nr, s_: hoch + 0.0, gross=0.9, nur_ecken=False)
    print(f"EFEU Mauern: {n_} Karten")
    return (x0, x1, y)


def _hoehe(kb, s):
    """Hoehe des Kielbogens (Punkte kb als (s, z) ab zs = 0) an der Stelle s: lineare Naeherung."""
    zs0 = kb[0][1]
    for (s0, z0), (s1, z1) in zip(kb[:-1], kb[1:]):
        if s0 <= s <= s1 and s1 > s0:
            return z0 + (z1 - z0) * (s - s0) / (s1 - s0) - zs0
    return 0.0


def _tor_geruest(H, g, xt, y):
    """Kleines Geruest an der Torpfeilern (zwei Staender, Quer und Bohle in 1,0 und 2,0 m)."""
    br = H.S["mauer"]["tor_licht"] / 2 + 0.6
    for sx in (-1, 1):
        for dy in (-0.9, -1.4):
            g.stab("Fachwerk", (xt + sx * br, y + dy, 0), (xt + sx * br, y + dy, 2.9), 0.09, "balken_a")
    for z in (1.1, 2.1):
        g.kasten("Fachwerk", (xt - br - 0.1, y - 1.5, z), (xt + br + 0.1, y - 0.8, z + 0.05), "planken", laengs="x")
        for sx in (-1, 1):
            g.stab("Fachwerk", (xt + sx * br, y - 0.8, z - 0.07), (xt + sx * br, y - 1.5, z - 0.07), 0.08, "balken_b")


def laubengang(H):
    """Laubengang aus Holz an der Hofseite (linke Wand): Pultdach auf Schnitzstuetzen, Pfette, Kopfstreben, Steinplatten am Boden."""
    S = H.S["laubengang"]
    w = H.W["links"]
    s0, s1 = S["y0"] - w.o[1], S["y1"] - w.o[1]
    h, d = H.h, H.d
    unten, oben = ET.pultdach(d, w, s0, s1, S["z"], S["tiefe"], 0.45)
    zo = S["z"] - 0.45 * (S["tiefe"] - 0.12) / S["tiefe"] - 0.10
    n = 5
    ys = [s0 + 0.30 + k * (s1 - s0 - 0.60) / (n - 1) for k in range(n)]
    for s in ys:
        p = w.P(s, 0.0, S["tiefe"] - 0.12)
        ET.schnitzstuetze(h, p.x, p.y, 0.03, zo - 0.11, rueck=-w.nv)
    a, b = w.P(s0 + 0.05, zo, S["tiefe"] - 0.12), w.P(s1 - 0.05, zo, S["tiefe"] - 0.12)
    h.kasten(HOLZ, (min(a.x, b.x) - 0.07, min(a.y, b.y) - 0.06, zo - 0.11), (max(a.x, b.x) + 0.07, max(a.y, b.y) + 0.06, zo), "balken_b", laengs=w.laengs)
    # Brettergelaender zwischen den Stuetzen (niedrig, 0,75 m), Tuer bleibt auf der Hausseite frei: Kielbogen-Bruestung
    wf = w.teil(s0, s1, S["tiefe"] - 0.10)
    ET.holzbogenreihe(h, wf, ys, zo - 0.11)
    zu = S["z"] - 0.45 * 0.35 / S["tiefe"] - 0.07
    ET.laterne(h, w.P((ys[1] + ys[2]) / 2, zu, 0.35), 0.10)
    TL.bodenplatte(h, (S["x"] - S["tiefe"], S["y0"], S["x"], S["y1"]), band="bruchstein", z=0.03)
    H.leer_extra.append(("bretter", (S["x"] - S["tiefe"] + 0.12, S["y0"] + 0.35), (S["x"] - S["tiefe"] + 0.12, S["y1"] - 0.35), (0.40, 1.00, 1.60), (-1, 0, 0)))


def pavillon(H):
    S = H.S["pavillon"]
    mx, my, r = S
    top = ET.pavillon(H.h, H.d, mx, my, r, 2.55)
    # Leerstand: Bretter vor der Eingangsseite (Seite zum Haus), Geruest als Ring aus vier Staendern
    H.leer_extra.append(("bretter", (mx + r * 0.80 - 0.1, my - 0.9), (mx + r * 0.80 - 0.1, my + 0.9), (0.55, 1.25, 1.95), (1, 0, 0)))
    def ger(g):
        for k in range(6):
            a = 2 * math.pi * k / 6 + math.pi / 6
            px, py = mx + (r + 0.55) * math.cos(a), my + (r + 0.55) * math.sin(a)
            g.stab("Fachwerk", (px, py, 0), (px, py, 3.0), 0.09, "balken_a")
        for z in (1.2, 2.3):
            for k in range(6):
                a0, a1 = 2 * math.pi * k / 6 + math.pi / 6, 2 * math.pi * (k + 1) / 6 + math.pi / 6
                p0 = Vector((mx + (r + 0.55) * math.cos(a0), my + (r + 0.55) * math.sin(a0), z))
                p1 = Vector((mx + (r + 0.55) * math.cos(a1), my + (r + 0.55) * math.sin(a1), z))
                g.stab("Fachwerk", p0, p1, 0.08, "balken_b")
    H.geruest_extra.append(ger)
    return top


def wege(H):
    """Steinplatten-Weg im Garten (flach, Haustein): vom Tor zum Brunnen."""
    m = H.S["mauer"]
    bx, by = H.S["brunnen"]
    tor = m["tor"]
    TL.bodenplatte(H.h, (tor - 0.55, m["y"] + 0.40, tor + 0.55, by - 0.85), band="bruchstein", z=0.03)


def beete(H):
    """Vier niedrige Beete (Haustein-Einfassung, Erde, Pflanzenreihe aus Knospen) beiderseits des Wegs und um den Brunnen."""
    h = H.h
    bx, by = H.S["brunnen"]
    for (x0_, y0_, x1_, y1_) in ((bx - 3.0, by - 2.2, bx - 1.2, by - 0.5), (bx + 1.4, by - 2.2, bx + 3.0, by - 0.5), (bx - 3.0, by + 0.9, bx - 1.2, by + 2.6), (bx + 1.4, by + 0.9, bx + 3.0, by + 2.6)):
        h.kasten(STEIN, (x0_, y0_, 0.0), (x1_, y1_, 0.28), HB, ohne=("-z",), laengs="x")
        n = int((x1_ - x0_) / 0.30)
        m = int((y1_ - y0_) / 0.55)
        for i in range(n):
            for j in range(m):
                ET.knospe(h, (x0_ + 0.15 + i * 0.30, y0_ + 0.30 + j * 0.55, 0.30), 0.06, stoff=STEIN, band=HB)


def hof_bauen(H):
    """Haengt Gartenmauer, Laubengang, Pavillon, Linde, Brunnenschale und Wege an die Teile des Haupthauses."""
    gartenmauer(H)
    laubengang(H)
    pavillon(H)
    lx, ly = H.S["linde"]
    n = ET.baum_linde(H.h, H.h, lx, ly)
    print(f"LINDE Blattkarten: {n}")
    bx, by = H.S["brunnen"]
    TL.brunnen(H.h, bx, by, r=0.70, hoehe=0.62, mit_gestell=False)
    wege(H)
    beete(H)
    return True
