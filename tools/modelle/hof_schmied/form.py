"""Formen der Hofstücke in Sculta, nah und fern (PLAN_BAU.md, Schritt 1).

Aufruf: python -X utf8 form.py <Rohordner> [--sculta <Pfad zu sculta>] [--nur Stück,...]   (sonst Umgebungsvariable SCULTA)
Schreibt je Netz formen/<Name>.sculta (die Formen, eingecheckt), dazu in den Rohordner <Name>.glb und <Name>.json (Stoff und
Färberegeln je Körper); Fernfassung = <Name>_Fern.
Koordinaten: x quer, y nach hinten (im Spiel -z), z oben, Meter. Nullpunkt am Boden. Alle Zufallswerte mit fester Saat.
"""
import json
import math
import os
import random
import subprocess
import sys
from math import atan2, cos, degrees, hypot, pi, radians, sin, sqrt
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import masse as M  # noqa: E402

FORMEN = Path(__file__).resolve().parent / "formen"


# ── Sculta-Ausdrücke und dieselbe Rechnung in Python (für Lage, Boden und Wand) ─────────────────────────────────────────
def f(x):
    return repr(round(float(x), 5) + 0.0)


def tup(*a):
    return "(" + ",".join(map(f, a)) + ")"


def liste(punkte):
    return "[" + ",".join(tup(*p) for p in punkte) + "]"


def drehfunktion(rx, ry, rz):
    """Sculta rot(rx,ry,rz): erst um x, dann um y, dann um z (Grad)."""
    def g(p):
        x, y, z = p
        a = radians(rx)
        y, z = y * cos(a) - z * sin(a), y * sin(a) + z * cos(a)
        a = radians(ry)
        x, z = x * cos(a) + z * sin(a), -x * sin(a) + z * cos(a)
        a = radians(rz)
        x, y = x * cos(a) - y * sin(a), x * sin(a) + y * cos(a)
        return (x, y, z)
    return g


class Form:
    """Ein Körper: Sculta-Ausdruck und seine Eckpunkte (für Maße ohne Sculta)."""

    def __init__(self, ausdruck, punkte):
        self.a, self.p = ausdruck, [tuple(map(float, q)) for q in punkte]

    def rot(self, rx, ry, rz):
        g = drehfunktion(rx, ry, rz)
        return Form(self.a + " | rot" + tup(rx, ry, rz), [g(q) for q in self.p])

    def move(self, x, y, z):
        return Form(self.a + " | move" + tup(x, y, z), [(q[0] + x, q[1] + y, q[2] + z) for q in self.p])

    def min(self, k):
        return min(q[k] for q in self.p)

    def max(self, k):
        return max(q[k] for q in self.p)


def quader(sx, sy, sz):
    return Form("box" + tup(sx, sy, sz), [(x * sx / 2, y * sy / 2, z * sz / 2) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)])


def prisma(profil, z0, z1):
    return Form("extrude2d(" + liste(profil) + "," + f(z0) + "," + f(z1) + ")",
                [(u, v, z) for u, v in profil for z in (z0, z1)])


def schichten(ringe):
    """loft: ringe = [(z, [(x,y), ...]), ...] mit gleicher Punktzahl, z aufsteigend."""
    return Form("loft([" + ",".join("(" + f(z) + "," + liste(r) + ")" for z, r in ringe) + "])",
                [(x, y, z) for z, r in ringe for x, y in r])


def drehkoerper(profil, segs):
    return Form("revolve(" + liste(profil) + ",segs=%d)" % segs,
                [(r * cos(2 * pi * i / segs), r * sin(2 * pi * i / segs), z) for r, z in profil for i in range(segs)])


def walze(r, h, segs, achse="z"):
    ecken = [(r * cos(2 * pi * i / segs), r * sin(2 * pi * i / segs)) for i in range(segs)]
    if achse == "z":
        punkte = [(x, y, s * h / 2) for x, y in ecken for s in (-1, 1)]
    elif achse == "y":
        punkte = [(x, s * h / 2, y) for x, y in ecken for s in (-1, 1)]
    else:
        punkte = [(s * h / 2, x, y) for x, y in ecken for s in (-1, 1)]
    return Form("cyl(%s,%s,segs=%d,axis=%s)" % (f(r), f(h), segs, achse), punkte)


def kegel(r0, r1, h, segs):
    return Form("cone(%s,%s,%s,segs=%d)" % (f(r0), f(r1), f(h), segs),
                [(r * cos(2 * pi * i / segs), r * sin(2 * pi * i / segs), s * h / 2) for r, s in ((r0, -1), (r1, 1)) for i in range(segs)])


def rohr(ro, ri, h, segs):
    """Ring mit rechteckigem Querschnitt um die z-Achse (Radreifen)."""
    return Form("pipe(%s,%s,%s,segs=%d)" % (f(ro), f(ri), f(h), segs),
                [(r * cos(2 * pi * i / segs), r * sin(2 * pi * i / segs), s * h / 2) for r in (ro, ri) for s in (-1, 1) for i in range(segs)])


def reifen(R, r, segs):
    """Ring mit dreieckigem Querschnitt (Fassreifen): Spitze außen bei R + r, halbe Höhe 0,866·r."""
    return Form("torus(%s,%s,segs=%d,rings=3)" % (f(R), f(r), segs),
                [(q * cos(2 * pi * i / segs), q * sin(2 * pi * i / segs), z) for q, z in ((R + r, 0.0), (R - r / 2, 0.866 * r), (R - r / 2, -0.866 * r))
                 for i in range(segs)])


def acht(a, b, fase):
    """Rechteck mit halben Maßen a, b und gebrochenen Ecken (8 Punkte, gegen den Uhrzeiger)."""
    return [(-a + fase, -b), (a - fase, -b), (a, -b + fase), (a, b - fase), (a - fase, b), (-a + fase, b), (-a, b - fase), (-a, -b + fase)]


def lage_balken(p, q):
    dx, dy, dz = (b - a for a, b in zip(p, q))
    laenge = sqrt(dx * dx + dy * dy + dz * dz)
    return laenge, degrees(atan2(dz, hypot(dx, dy))), degrees(atan2(dy, dx)), [(a + b) / 2 for a, b in zip(p, q)]


def balken(p, q, b, h, fase=0.012):
    """Balken von p nach q, Querschnitt b (waagerecht) x h (senkrecht), alle Längskanten gebrochen (28 Dreiecke)."""
    laenge, hoch, dreh, mitte = lage_balken(p, q)
    return prisma(acht(h / 2, b / 2, fase), -laenge / 2, laenge / 2).rot(0, 90, 0).rot(0, -hoch, 0).rot(0, 0, dreh).move(*mitte)


def stab(p, q, b, h):
    """Kantholz oder Flacheisen von p nach q (12 Dreiecke)."""
    laenge, hoch, dreh, mitte = lage_balken(p, q)
    return quader(laenge, b, h).rot(0, -hoch, 0).rot(0, 0, dreh).move(*mitte)


def rundstab(p, q, r, segs):
    laenge, hoch, dreh, mitte = lage_balken(p, q)
    return walze(r, laenge, segs, "x").rot(0, -hoch, 0).rot(0, 0, dreh).move(*mitte)


def stein(cx, cy, z0, z1, b, t, R, fase=0.0, wackel=0.015):
    """Unregelmäßiger Quaderstein: verschobene Ecken, mit fase oben eine gebrochene Kante."""
    def ring(einzug):
        return [(cx + sx * (b / 2 - einzug) + R.uniform(-wackel, wackel), cy + sy * (t / 2 - einzug) + R.uniform(-wackel, wackel))
                for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    if fase <= 0:
        return schichten([(z0, ring(0)), (z1, ring(0))])
    unten, mitte = ring(0), ring(0)
    oben = [(cx + (x - cx) * (1 - 2 * fase / b), cy + (y - cy) * (1 - 2 * fase / t)) for x, y in mitte]
    return schichten([(z0, unten), (z1 - fase, mitte), (z1, oben)])


def brocken(r, R, kipp=55):
    """Kantiger Kohlebrocken: sechs schiefe Flächen aus zwei verschieden großen Vierecken (12 Dreiecke), um den Ursprung.
    Das obere Viereck ist kleiner, damit die Brocken wie Bruch aussehen und nicht wie Würfel."""
    def ring(k):
        dreh = R.uniform(0, 90)
        return [(1.2 * k * r * R.uniform(0.62, 1.2) * cos(radians(dreh + i * 90 + R.uniform(-28, 28))),
                 k * r * R.uniform(0.62, 1.2) * sin(radians(dreh + i * 90 + R.uniform(-28, 28)))) for i in range(4)]
    return schichten([(-r * R.uniform(0.4, 0.65), ring(1.0)), (r * R.uniform(0.45, 0.75), ring(R.uniform(0.4, 0.85)))]).rot(
        R.uniform(-kipp, kipp), R.uniform(-kipp, kipp), R.uniform(0, 360))


class Stueck:
    def __init__(self, name, saat):
        self.name, self.teile, self.R = name, [], random.Random(saat)

    def teil(self, stoff, form, **regel):
        assert stoff in M.STOFFE or stoff in M.EIGENE, stoff
        self.teile.append(("p%03d" % len(self.teile), stoff, form, regel))
        return form

    def kasten(self):
        return [(min(t[2].min(k) for t in self.teile), max(t[2].max(k) for t in self.teile)) for k in range(3)]


def aufsetzen(form, boden=0.0):
    """Verschiebt einen Körper so, dass sein tiefster Punkt auf `boden` liegt."""
    return form.move(0, 0, boden - form.min(2))


# ── Stufe 1 ─────────────────────────────────────────────────────────────────────────────────────────────────────────────
def kohlehaufen():
    s = Stueck("Kohlehaufen", 23)
    R = s.R
    halb, hoch, n = (1.34, 0.92), 1.12, 12
    rand = [R.uniform(0.92, 1.08) for _ in range(n)]
    stufen = [(1.0, 0.0), (0.76, 0.3), (0.45, 0.66), (0.12, 0.94)]

    def ring(k, v):
        return (0.0 + hoch * v - 0.02, [(halb[0] * k * rand[i] * cos(2 * pi * i / n), halb[1] * k * rand[i] * sin(2 * pi * i / n)) for i in range(n)])

    s.teil("kohle_staub", schichten([ring(k, v) for k, v in stufen]))

    def hoehe(k):
        for (a, u), (b, v) in zip(stufen, stufen[1:]):
            if b <= k <= a:
                return u + (a - k) / (a - b) * (v - u)
        return stufen[-1][1]

    def auf_kegel(k, w, r, hebung):
        j = int((w % (2 * pi)) / (2 * pi) * n) % n
        v = hoehe(min(k, 1))
        return (halb[0] * k * rand[j] * cos(w), halb[1] * k * rand[j] * sin(w), hoch * v - 0.02 + r * hebung)

    zahl = 90                                       # viele kleine Brocken (Sonnenblumenmuster): wirkt wie auf der Tafel
    for i in range(zahl):
        k = sqrt((i + 0.5) / zahl) * 1.04
        w = i * 2.399963 + R.uniform(-0.25, 0.25)
        r = R.uniform(0.11, 0.17) * (1.0 if k < 0.96 else 0.75)
        form = brocken(r, R, 30).move(*auf_kegel(k, w, r, 0.08 if k < 1 else 0.35))
        s.teil("kohle_glanz" if R.random() < 0.12 else "kohle", aufsetzen(form, -0.04) if form.min(2) < -0.04 else form)
    for i in range(22):                             # Grus am Rand
        w = i * 2 * pi / 22 + R.uniform(-0.12, 0.12)
        k = R.uniform(0.96, 1.06)
        r = R.uniform(0.045, 0.075)
        form = brocken(r, R, 30).move(halb[0] * k * cos(w), halb[1] * k * sin(w), r * 0.35)
        s.teil("kohle" if R.random() < 0.9 else "kohle_glanz", form)
    fern = Stueck("Kohlehaufen_Fern", 1)
    fern.teil("kohle", schichten([(-0.03, [(1.42 * cos(2 * pi * i / 8), 1.0 * sin(2 * pi * i / 8)) for i in range(8)]),
                                  (0.62, [(0.86 * cos(2 * pi * i / 8 + 0.2), 0.6 * sin(2 * pi * i / 8 + 0.2)) for i in range(8)]),
                                  (1.12, [(0.2 * cos(2 * pi * i / 8), 0.14 * sin(2 * pi * i / 8)) for i in range(8)])]))
    return s, fern


def scheite():
    s = Stueck("Scheite", 9)                        # Lage wie auf der Tafel (gleiche Saat wie der Entwurf)
    R = s.R
    for lage, zahl, rx, ry, z in ((0, 11, 0.62, 0.42, 0.065), (1, 7, 0.40, 0.26, 0.17), (2, 3, 0.20, 0.12, 0.27)):
        for i in range(zahl):
            w = 2 * pi * i / zahl + R.uniform(-0.3, 0.3)
            k = sqrt(R.uniform(0.25, 1))
            r = R.uniform(0.075, 0.10)
            laenge = R.uniform(0.42, 0.52)
            profil = [(r * cos(radians(a)), r * sin(radians(a))) for a in (-48, 4, 52)] + [(-r * 0.8, -0.01)]   # viel Spaltholz, wenig Rinde
            R.random()                              # Entwurf: Stoffwahl; die Farben stehen jetzt je Fläche
            psi = 90 + (R.uniform(0, 360) - 180) / 3   # Spaltflächen zeigen meist nach oben: heller Haufen wie auf der Tafel
            tx, tz = R.uniform(-9, 9), R.uniform(0, 180)
            ziel = (rx * k * cos(w), ry * k * sin(w), z + 0.01)

            def legen(punkte, psi=psi, tx=tx, tz=tz, ziel=ziel):
                g = [drehfunktion(90, 0, 0), drehfunktion(0, psi, 0), drehfunktion(tx, 0, tz)]
                aus = []
                for q in punkte:
                    for h in g:
                        q = h(q)
                    aus.append([q[0] + ziel[0], q[1] + ziel[1], q[2] + ziel[2]])
                return aus

            form = prisma(profil, -laenge / 2, laenge / 2).rot(90, 0, 0).rot(0, psi, 0).rot(tx, 0, tz).move(*ziel)
            spitze = legen([(-r * 0.8, -0.01, -laenge / 2), (-r * 0.8, -0.01, laenge / 2)])
            achse = legen([(0, 0, 0), (0, 0, 1)])
            richtung = [b - a for a, b in zip(*achse)]
            s.teil("scheitholz", form, spalt={"linie": spitze, "achse": richtung, "rinde": "rinde", "rinde_bis_nz": 0.2}, dunkel=0.0)
    return s, None


def regentonne():
    s = Stueck("Regentonne", 3)
    R = s.R
    n = 12
    hoehen = (0.09, 0.58, 1.07)                     # Fassboden, Bauch, Rand
    radien = (0.335, 0.392, 0.345)
    dicke = 0.038
    for i in range(n):
        w0 = 2 * pi * i / n + radians(0.55)
        w1 = 2 * pi * (i + 1) / n - radians(0.55)   # schmale Fuge zwischen den Dauben
        oben = R.uniform(-0.012, 0.012)
        ringe = []
        for k, (z, r) in enumerate(zip(hoehen, radien)):
            z = z + (oben if k == 2 else 0)
            ringe.append((z, [(r * cos(w0), r * sin(w0)), (r * cos(w1), r * sin(w1)),
                              ((r - dicke) * cos(w1), (r - dicke) * sin(w1)), ((r - dicke) * cos(w0), (r - dicke) * sin(w0))]))
        s.teil("holz", schichten(ringe))
    for z, r in ((0.19, 0.347), (0.52, 0.386), (0.88, 0.364)):   # drei breite Eisenreifen wie auf der Tafel; r = Dauben in dieser Höhe
        s.teil("eisen", rohr(r + 0.014, r - 0.028, 0.065, n).move(0, 0, z))
    innen = 0.345 - dicke + 0.006
    s.teil("wasser", prisma([(innen * cos(2 * pi * i / n), innen * sin(2 * pi * i / n)) for i in range(n)], 0.93, 0.955))
    for y in (-0.2, 0.2):
        s.teil("holz_alt", quader(0.78, 0.12, 0.09).move(0, y, 0.045))
    fern = Stueck("Regentonne_Fern", 1)
    fern.teil("holz", prisma([(0.385 * cos(2 * pi * i / 6), 0.385 * sin(2 * pi * i / 6)) for i in range(6)], 0.0, 1.06), oben="wasser_fern")
    return s, fern


def an_die_wand(teile, wand):
    """Verschiebt die Körper gemeinsam so, dass der hinterste (kleinstes y) genau die Wandebene y = wand berührt."""
    d = wand - min(t.min(1) for t in teile)
    return [t.move(0, d, 0) for t in teile]


def alteisen():
    s = Stueck("Alteisen", 5)
    wand = M.ALTEISEN_WAND_Y
    # Gitterrest, lehnt an der Wand
    neig, roll = 15.0, 5.0
    gitter = []
    for i in range(4):
        gitter.append(quader(0.055, 0.03, 1.12).move(-0.39 + i * 0.26, 0, 0.56))
    for z in (0.20, 0.60, 1.00):
        gitter.append(quader(1.0, 0.035, 0.065).move(0, 0.02, z))
    gitter = [t.rot(neig, roll, 0).move(0.62, -0.25, 0.0) for t in gitter]
    boden = min(t.min(2) for t in gitter)
    gitter = [t.move(0, 0, -boden - 0.005) for t in gitter]
    for t, stoff in zip(an_die_wand(gitter, wand), ["alteisen", "alteisen", "alteisen", "alteisen", "rost", "alteisen", "alteisen"]):
        s.teil(stoff, t, streu=0.2)
    # zwei Radreifen: einer lehnt schräg am Gitter, einer liegt angelehnt auf Stabresten
    def reif(r, breite, dick, segs):
        return rohr(r, r - dick, breite, segs)

    ring = reif(0.47, 0.10, 0.034, 14).rot(90, 0, 0).rot(18, 0, 14).move(-0.40, -0.16, 0.47)
    ring = aufsetzen(ring, -0.005)
    if ring.min(1) < wand:
        ring = ring.move(0, wand - ring.min(1), 0)
    s.teil("rost", ring)
    s.teil("alteisen", aufsetzen(reif(0.40, 0.085, 0.034, 14).rot(17, -8, -20).move(-0.60, 0.22, 0.12), 0.0), streu=0.2)
    # zwei lange Stangen vom Boden an die Wand (Plan: vorher fehlten 19 cm)
    for p, q, b, h, stoff in (((-1.02, 0.22, 0.02), (-1.12, -0.52, 1.38), 0.075, 0.035, "alteisen"),
                              ((-1.22, 0.26, 0.02), (-0.94, -0.52, 1.52), 0.05, 0.05, "alteisen")):
        for _ in range(3):                          # oberes Ende nachführen, bis die Stange die Wand berührt
            t = stab(p, q, b, h)
            q = (q[0], q[1] + (wand - t.min(1)), q[2])
        s.teil(stoff, aufsetzen(stab(p, q, b, h), -0.008), streu=0.2)
    # Kessel mit Loch, gekippt
    profil = [(0.0, 0.0), (0.19, 0.03), (0.32, 0.16), (0.37, 0.34), (0.40, 0.35), (0.40, 0.39), (0.34, 0.39), (0.30, 0.19), (0.18, 0.07), (0, 0.045)]
    loch = "sphere(0.13,segs=8) | move(0.12,0.28,0.2)"
    kessel = drehkoerper(profil, 14)
    kessel = Form(kessel.a + " | cut(" + loch + ")", kessel.p)
    s.teil("alteisen", aufsetzen(kessel.rot(-50, 0, -28).move(0.48, 0.34, 0.26), -0.01), streu=0.2, faktor=0.8, kante=1.0)     # Öffnung zum Betrachter, innen dunkel
    # Pflugschar: Schar und Griessäule
    schar = prisma([(0, 0), (0.70, 0.04), (0.80, 0.15), (0.34, 0.30), (0.10, 0.44)], 0, 0.045)
    s.teil("rost", aufsetzen(schar.rot(10, -6, 30).move(-0.62, 0.40, 0.05), -0.01))
    s.teil("alteisen", aufsetzen(stab((-0.40, 0.55, 0.02), (-0.16, 0.66, 0.26), 0.09, 0.03), -0.005), streu=0.2)
    # Stabreste am Boden
    for (p, q, b, h, stoff) in (((-0.35, 0.70, 0.04), (0.72, 0.78, 0.04), 0.085, 0.04, "alteisen"),
                                ((-0.10, 0.46, 0.04), (0.10, 1.00, 0.04), 0.075, 0.04, "rost"),
                                ((0.10, 0.92, 0.04), (0.86, 0.56, 0.06), 0.07, 0.05, "alteisen"),
                                ((-1.10, 0.50, 0.04), (-0.55, 0.92, 0.04), 0.095, 0.04, "alteisen")):
        s.teil(stoff, aufsetzen(stab(p, q, b, h), -0.008), streu=0.2)
    fern = Stueck("Alteisen_Fern", 1)
    fern.teil("alteisen", aufsetzen(walze(0.36, 0.36, 6).move(0.48, 0.34, 0.18), 0.0))        # Kessel, davor die Schar flach (keine große Platte)
    fern.teil("rost", aufsetzen(prisma([(0, 0), (0.70, 0.04), (0.80, 0.15), (0.10, 0.44)], 0, 0.045).rot(10, -6, 30).move(-0.62, 0.40, 0.05), 0.0))
    for p, q, b in (((-1.02, 0.22, 0.02), (-1.12, -0.55, 1.38), 0.07), ((-1.22, 0.26, 0.02), (-0.94, -0.55, 1.52), 0.06)):
        t = stab(p, q, b, b)
        fern.teil("alteisen", aufsetzen(an_die_wand([t], wand)[0], 0.0))
    return s, fern


def holz_fern():
    """Fernfassungen der übernommenen Stücke (Maße der Vorlage gemessen)."""
    wand = Stueck("Scheitwand_Fern", 1)
    wand.teil("stapel", quader(2.34, 0.50, 1.42).move(0.0, 0.0, 0.71), oben="scheitholz")
    for y in (-0.255, 0.255):                        # ein heller Streifen je Seite: die Stirnseiten der Scheite
        wand.teil("scheitholz", quader(2.20, 0.02, 0.34).move(0.0, y, 0.80))
    for x in (-1.22, 1.22):
        wand.teil("holz", quader(0.08, 0.10, 1.58).move(x, 0.0, 0.79))
    klotz = Stueck("Hackklotz_Fern", 1)
    klotz.teil("rinde", prisma([(-0.10 + 0.23 * cos(2 * pi * i / 6), 0.09 + 0.23 * sin(2 * pi * i / 6)) for i in range(6)], 0.0, 0.55), oben="scheitholz")
    trog = Stueck("Loeschtrog_Fern", 1)
    trog.teil("sandstein_alt", quader(1.90, 0.86, 0.60).move(0.0, 0.0, 0.29))
    trog.teil("wasser_trog", quader(1.50, 0.52, 0.04).move(0.0, 0.0, 0.60))
    return wand, klotz, trog


# ── Stufe 2 ─────────────────────────────────────────────────────────────────────────────────────────────────────────────
def kohleschuppen():
    s = Stueck("Kohleschuppen", 11)
    R = s.R
    hv, hh = 1.80, 2.36                             # Unterkante der Pfetten vorn (Zaunseite) und hinten (Haus)
    for x in (-1.45, 1.45):
        s.teil("holz", balken((x, 0.85, -0.02), (x + R.uniform(-0.015, 0.015), 0.85, hv), 0.15, 0.15, 0.02))
        s.teil("holz", balken((x, -0.85, -0.02), (x + R.uniform(-0.015, 0.015), -0.85, hh), 0.15, 0.15, 0.02))
    s.teil("holz", balken((0.38, 0.85, -0.02), (0.40, 0.85, hv), 0.13, 0.13, 0.018))
    s.teil("holz", balken((-1.60, 0.85, hv + 0.07), (1.60, 0.85, hv + 0.07), 0.15, 0.14, 0.02))
    s.teil("holz", balken((-1.60, -0.85, hh + 0.07), (1.60, -0.85, hh + 0.07), 0.15, 0.14, 0.02))
    k = (hv - hh) / 1.70
    w = degrees(math.atan(k))

    def zd(y):
        return hv + 0.14 + k * (y - 0.85)

    for x in (-1.5, -0.75, 0, 0.75, 1.5):
        s.teil("holz_alt", stab((x, -1.08, zd(-1.08) + 0.05), (x, 1.16, zd(1.16) + 0.05), 0.09, 0.09))
    # Bretterdach: acht Reihen, je drei Bretter mit Fugen, jede Reihe liegt auf der darunter
    n, ya, yb = 8, -1.14, 1.24
    t = (yb - ya) / n
    for i in range(n):
        y = yb - (i + 0.5) * t
        a = -1.73 + R.uniform(-0.02, 0.02)
        e = 1.73 + R.uniform(-0.02, 0.02)
        schnitte = sorted((a + (e - a) * (j + 1) / 3 + R.uniform(-0.3, 0.3) for j in range(2)))
        for u, v in zip([a] + schnitte, schnitte + [e]):
            s.teil("totholz", quader(v - u - 0.012, t * 1.32, 0.035).rot(w - 3.2, 0, 0).move((u + v) / 2, y - 0.02, zd(y) + 0.135 + R.uniform(-0.004, 0.004)),
                   streu=0.02, faktor=1.09 if i % 2 == 0 else 0.93, schicht="fachwerkholz")
    s.teil("holz_alt", quader(3.5, 0.13, 0.05).rot(w, 0, 0).move(0, ya + 0.04, zd(ya) + 0.19))
    # Seiten: stehende Bretter mit gebrochenen Außenkanten, links bis ans Dach, rechts halbhoch
    def brett_seite(x, y, z0, z1, breite, dick, aussen):
        d, b, c = dick / 2, breite / 2, 0.012
        profil = [(-d, -b), (d, -b), (d, b - c), (d - c, b), (-d + c, b), (-d, b - c)]
        profil = [(u * aussen, v) for u, v in profil]
        if aussen < 0:
            profil = profil[::-1]
        return prisma(profil, z0, z1).move(x, y, 0)

    for x in (-1.53, 1.53):
        for i in range(7):
            y = -0.78 + i * 0.255
            h = (zd(y) - 0.06) * (1 if x < 0 else 0.62) + R.uniform(-0.05, 0.02)
            s.teil("bretter", brett_seite(x, y, 0.05 + R.uniform(-0.02, 0.01), h, 0.238, 0.035, -1 if x < 0 else 1), streu=0.05)
        s.teil("holz_alt", quader(0.05, 1.75, 0.10).move(x * 1.022, 0, 0.55))
    for i in range(6):                              # Rückwand (zum Haus)
        s.teil("bretter", quader(3.0, 0.035, 0.232).move(0, -0.945, 0.14 + i * 0.255 + R.uniform(-0.006, 0.006)), streu=0.05)
    for i in range(3):                              # halbe Vorderwand links
        s.teil("bretter", quader(1.84, 0.04, 0.222).move(-0.535, 0.945, 0.15 + i * 0.245 + R.uniform(-0.006, 0.006)), streu=0.05)
    # Kohle: links hinter den Brettern, rechts läuft sie heraus
    k1 = [(-0.88, 0), (-0.88, 1.34), (-0.35, 1.26), (0.35, 0.92), (0.90, 0.66), (0.90, 0)]
    k2 = [(-0.88, 0), (-0.88, 1.26), (-0.30, 1.12), (0.35, 0.70), (0.95, 0.32), (1.42, 0.05), (1.42, 0)]

    def haufen(profil, x0, x1):                     # Profil (y, z), quer von x0 bis x1
        return prisma(profil, x0, x1).rot(90, 0, 0).rot(0, 0, 90)

    s.teil("kohle_staub", haufen(k1, -1.40, 0.36))
    s.teil("kohle_staub", haufen(k2, 0.36, 1.38))

    def auf_haufen(p, y):
        for (a, u), (b, v) in zip(p[1:], p[2:]):
            if a <= y <= b:
                return u + (y - a) / (b - a) * (v - u)
        return 0

    for i in range(64):
        x = R.uniform(-1.30, 1.32)
        p = k1 if x < 0.36 else k2
        y = R.uniform(-0.5, 0.84 if x < 0.36 else 1.40)
        r = R.uniform(0.09, 0.17)
        form = brocken(r, R).move(x, y, auf_haufen(p, y) + r * 0.25)
        s.teil("kohle_glanz" if R.random() < 0.3 else "kohle", aufsetzen(form, -0.03) if form.min(2) < -0.03 else form)
    for x, y, r in ((0.55, 1.55, 0.085), (0.95, 1.62, 0.10), (1.30, 1.50, 0.07), (0.20, 1.30, 0.07), (1.12, 1.76, 0.06)):
        s.teil("kohle_glanz" if R.random() < 0.3 else "kohle", aufsetzen(brocken(r, R).move(x, y, r), -0.015))
    fern = Stueck("Kohleschuppen_Fern", 1)
    for x in (-1.45, 1.45):
        fern.teil("holz", quader(0.15, 0.15, hv).move(x, 0.85, hv / 2))
        fern.teil("holz", quader(0.15, 0.15, hh).move(x, -0.85, hh / 2))
    ym = (ya + yb) / 2
    fern.teil("totholz", quader(3.48, (yb - ya) / cos(radians(w)) + 0.06, 0.08).rot(w - 1.0, 0, 0).move(0, ym, zd(ym) + 0.15))
    fern.teil("bretter", quader(3.0, 0.05, 1.55).move(0, -0.945, 0.83))
    for x, h in ((-1.53, 2.05), (1.53, 1.25)):
        fern.teil("bretter", quader(0.05, 1.70, h).move(x, -0.03, h / 2 + 0.02))
    fern.teil("kohle", schichten([(-0.02, [(-1.4, -0.85), (1.4, -0.85), (1.42, 1.55), (-1.38, 0.9)]),
                                  (0.75, [(-1.3, -0.82), (1.2, -0.82), (0.9, 0.35), (-1.25, 0.55)]),
                                  (1.25, [(-1.2, -0.78), (0.5, -0.8), (0.1, -0.2), (-1.1, -0.2)])]))
    return s, fern


def schleifstein():
    s = Stueck("Schleifstein", 12)
    profil = [(0.0, -0.095), (0.43, -0.095), (0.575, -0.095), (0.61, -0.062), (0.61, 0.062), (0.575, 0.095), (0.43, 0.095), (0.0, 0.095)]
    rad = drehkoerper(profil, 18).rot(90, 0, 0).move(0, 0, 0.86)
    s.teil("schleifstein", rad, radial={"mitte": (0, 0, 0.86), "achse": (0, 1, 0), "r": 0.43, "stoff": "schleifstaub"})
    s.teil("holz", quader(0.17, 0.27, 0.17).move(0, 0, 0.86))
    s.teil("eisen", rundstab((0, -0.44, 0.86), (0, 0.46, 0.86), 0.035, 8))
    for y in (-0.27, 0.27):
        s.teil("fachwerk", balken((-0.98, y, 0.70), (0.98, y, 0.70), 0.13, 0.13, 0.018))
        s.teil("holz", quader(0.26, 0.13, 0.13).move(0, y, 0.82))
        for x in (-0.74, 0.74):
            s.teil("fachwerk", aufsetzen(stab((x, y, 0.66), (x * 1.20, y * 1.5, -0.02), 0.115, 0.115), -0.02))
    for x in (-0.86, 0.86):
        s.teil("fachwerk", quader(0.12, 0.66, 0.11).move(x, 0, 0.70))
        s.teil("fachwerk", quader(0.09, 0.70, 0.09).move(x * 1.05, 0, 0.26))
    # Wassertrog unter dem Stein
    for y in (-0.19, 0.19):
        s.teil("bretter", quader(1.04, 0.04, 0.26).move(0, y, 0.32))
    for x in (-0.50, 0.50):
        s.teil("bretter", quader(0.04, 0.336, 0.26).move(x, 0, 0.32))
    s.teil("bretter", quader(0.996, 0.336, 0.04).move(0, 0, 0.21))
    s.teil("wasser", quader(0.96, 0.336, 0.03).move(0, 0, 0.375))
    for x in (-0.36, 0.36):
        s.teil("holz_alt", quader(0.10, 0.48, 0.20).move(x, 0, 0.09))
    # Kurbel
    s.teil("eisen", stab((0, 0.45, 0.86), (0.26, 0.47, 0.66), 0.05, 0.05))
    s.teil("eisen", rundstab((0.26, 0.45, 0.66), (0.26, 0.72, 0.66), 0.022, 6))
    s.teil("holz", rundstab((0.26, 0.52, 0.66), (0.26, 0.74, 0.66), 0.038, 6))
    fern = Stueck("Schleifstein_Fern", 1)
    fern.teil("schleifstein", prisma([(0.63 * cos(2 * pi * (i + 0.5) / 8), 0.63 * sin(2 * pi * (i + 0.5) / 8)) for i in range(8)], -0.10, 0.10).rot(90, 0, 0).move(0, 0, 0.86))
    for y in (-0.155, 0.155):
        fern.teil("fachwerk", quader(1.96, 0.13, 0.74).move(0, y, 0.37))
    return s, fern


def stangengestell():
    s = Stueck("Stangengestell", 13)
    R = s.R
    for x in (-0.95, 0.95):
        s.teil("fachwerk", balken((x, -0.25, -0.02), (x, -0.13, 1.61), 0.11, 0.11, 0.016))
        s.teil("fachwerk", aufsetzen(stab((x, 0.43, 0.0), (x, 0.0, 1.02), 0.09, 0.09), -0.02))
        for z in (0.34, 0.86, 1.34):
            s.teil("fachwerk", stab((x, -0.22, z), (x, 0.40, z + 0.02), 0.085, 0.085))
            s.teil("fachwerk", stab((x, 0.365, z), (x, 0.405, z + 0.19), 0.065, 0.065))   # Haltezapfen
    s.teil("fachwerk", quader(2.02, 0.08, 0.10).move(0, -0.24, 0.13))
    s.teil("fachwerk", quader(2.12, 0.08, 0.10).move(0, -0.165, 1.52))
    # helle Stangen, ungleich lang, mit Lücken: je Lage eigene Form (flach, vierkant, rund)
    def laenge_versatz(i, zahl):
        lang = R.uniform(2.15, 2.95) if i else 3.14
        v = R.uniform(-0.26, 0.26)
        grenze = lang / 2 - 1.04                    # muss auf beiden Böcken aufliegen
        v = max(-grenze, min(grenze, v))
        v = max(-(1.59 - lang / 2), min(1.59 - lang / 2, v))       # Gestell bleibt 3,2 m breit
        return lang, v

    for z0, zahl, b, h, art in ((0.385, 4, 0.085, 0.045, "flach"), (0.905, 4, 0.060, 0.060, "vierkant"), (1.385, 5, 0.034, 0.034, "rund")):
        for i in range(zahl):
            y = -0.08 + i * 0.40 / (zahl - 1)
            lang, v = laenge_versatz(i, zahl)
            stoff = "rost" if R.random() < 0.18 else "stange"
            z = z0 + 0.02 * (y + 0.2) / 0.62 + h / 2 + 0.01
            p, q = (v - lang / 2, y, z), (v + lang / 2, y + R.uniform(-0.02, 0.02), z)
            if art == "rund":
                s.teil(stoff, rundstab(p, q, h, 6), streu=0.18)
            else:
                s.teil(stoff, stab(p, q, b, h), streu=0.18)
    for i in range(3):                              # eine zweite Lage unten
        s.teil("stange" if i != 1 else "rost", stab((-1.36 + i * 0.12, -0.04 + i * 0.13, 0.215), (1.10 + i * 0.13, -0.02 + i * 0.13, 0.215), 0.07, 0.045), streu=0.18)
    fern = Stueck("Stangengestell_Fern", 1)           # einzelne Stangen mit Luft dazwischen, sonst sieht es wie eine graue Bank aus
    for x in (-0.95, 0.95):
        fern.teil("fachwerk", quader(0.12, 0.62, 1.62).move(x, 0.06, 0.79))
    for z, y, lang, v in ((0.44, 0.24, 3.14, 0.0), (0.98, 0.12, 2.75, -0.08), (1.45, -0.02, 2.60, 0.10)):
        fern.teil("stange", quader(lang, 0.12, 0.07).move(v, y, z))          # flache Oberseite: trägt wie nah den Schnee
    return s, fern


def zellen(punkte, rand, fuge):
    """Unregelmäßige Platten: Voronoi-Zellen der Punkte, an rand (konvexe Teilflächen je Punkt) geschnitten, um die halbe Fuge verkleinert."""
    def halb(p, nx, ny, c):
        q = []
        for (ax, ay), (bx, by) in zip(p, p[1:] + p[:1]):
            da, db = nx * ax + ny * ay - c, nx * bx + ny * by - c
            if da <= 0:
                q.append((ax, ay))
            if da * db < 0:
                t = da / (da - db)
                q.append((ax + t * (bx - ax), ay + t * (by - ay)))
        return q

    for i, (x, y) in enumerate(punkte):
        p = [(x - 1, y - 1), (x + 1, y - 1), (x + 1, y + 1), (x - 1, y + 1)]
        for j, (u, v) in enumerate(punkte):
            d = hypot(u - x, v - y)
            if i != j and d < 2.2:
                nx, ny = (u - x) / d, (v - y) / d
                p = halb(p, nx, ny, nx * (u + x) / 2 + ny * (v + y) / 2 - fuge / 2)
            if not p:
                break
        for nx, ny, c in rand(x, y):
            if p:
                p = halb(p, nx, ny, c)
        q = []
        for a in p:
            if not q or hypot(a[0] - q[-1][0], a[1] - q[-1][1]) > 0.05:
                q.append(a)
        if len(q) > 2 and hypot(q[0][0] - q[-1][0], q[0][1] - q[-1][1]) < 0.05:
            q.pop()
        if len(q) > 2:
            yield q


def flaeche(p):
    return abs(sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(p, p[1:] + p[:1]))) / 2


def wegplatten(R):
    """Die 34 Platten der Tafel: [(Stoff, Vieleck, Höhe)] mit derselben Saat wie der Entwurf."""
    linie, breit = M.WEG_LINIE, M.WEG_HALB
    laenge = [0.0]
    for a, b in zip(linie, linie[1:]):
        laenge.append(laenge[-1] + math.dist(a, b))

    def ort(t):
        for (a, b), (u, v) in zip(zip(linie, linie[1:]), zip(laenge, laenge[1:])):
            if t <= v or v == laenge[-1]:
                w = (t - u) / (v - u)
                dx, dy = (b[0] - a[0]) / (v - u), (b[1] - a[1]) / (v - u)
                return a[0] + w * (b[0] - a[0]), a[1] + w * (b[1] - a[1]), -dy, dx

    punkte, t, i = [], 0.28, 0
    while t < laenge[-1] - 0.1:
        x, y, nx, ny = ort(t)
        q = (-0.34, 0.34) if i % 2 == 0 else (-0.42, 0.02, 0.45) if i % 5 == 3 else (-0.28, 0.38)
        for v in q:
            punkte.append((x + nx * (v + R.uniform(-0.07, 0.07)) + ny * R.uniform(-0.10, 0.10),
                           y + ny * (v + R.uniform(-0.07, 0.07)) - nx * R.uniform(-0.10, 0.10)))
        t += R.uniform(0.56, 0.70)
        i += 1

    def rand(x, y):
        best = None
        for a, b in zip(linie, linie[1:]):
            u = max(0, min(1, ((x - a[0]) * (b[0] - a[0]) + (y - a[1]) * (b[1] - a[1])) / math.dist(a, b) ** 2))
            px, py = a[0] + u * (b[0] - a[0]), a[1] + u * (b[1] - a[1])
            e = hypot(x - px, y - py)
            if best is None or e < best[0]:
                best = (e, px, py, -(b[1] - a[1]) / math.dist(a, b), (b[0] - a[0]) / math.dist(a, b))
        _, px, py, nx, ny = best
        j, l = R.uniform(-0.09, 0.07), R.uniform(-0.09, 0.07)
        return [(nx, ny, nx * px + ny * py + breit + j), (-nx, -ny, -(nx * px + ny * py) + breit + l),
                (-ny, nx, -ny * x + nx * y + 0.46), (ny, -nx, ny * x - nx * y + 0.46)]

    platten = []
    for p in zellen(punkte, rand, 0.07):
        if flaeche(p) < 0.07:
            continue
        stoff = "fels" if R.random() < 0.66 else "fels_dunkel"
        platten.append((stoff, p, 0.055 + R.uniform(0, 0.03)))
    return platten


def plattenweg():
    s = Stueck("Plattenweg", 21)
    for stoff, p, h in wegplatten(s.R):
        cx, cy = sum(x for x, _ in p) / len(p), sum(y for _, y in p) / len(p)
        oben = []
        for x, y in p:                              # gebrochene Kante: oben 2 cm zur Mitte
            d = hypot(cx - x, cy - y)
            oben.append((x + (cx - x) / d * 0.02, y + (cy - y) / d * 0.02))
        s.teil(stoff, schichten([(-0.02, p), (h, oben)]), dunkel=0.0)
    fern = Stueck("Plattenweg_Fern", 1)                # fünf Felder mit Fuge statt eines Bandes: wie nah einzelne Platten
    weg = [0.0]
    for a, b in zip(M.WEG_LINIE, M.WEG_LINIE[1:]):
        weg.append(weg[-1] + math.dist(a, b))

    def quer(s_):                                     # Querschnitt (links, rechts) an der Weglänge s_
        i = next(k for k in range(1, len(weg)) if weg[k] >= s_ - 1e-9)
        a, b = M.WEG_LINIE[i - 1], M.WEG_LINIE[i]
        u = (s_ - weg[i - 1]) / (weg[i] - weg[i - 1])
        x, y = a[0] + u * (b[0] - a[0]), a[1] + u * (b[1] - a[1])
        d = math.dist(a, b)
        nx, ny = -(b[1] - a[1]) / d, (b[0] - a[0]) / d
        return (x + nx * 0.6, y + ny * 0.6), (x - nx * 0.6, y - ny * 0.6)

    for k in range(5):
        l0, r0 = quer(k * weg[-1] / 5 + 0.07)
        l1, r1 = quer((k + 1) * weg[-1] / 5 - 0.07)
        fern.teil("fels_fern" if k % 2 == 0 else "fels", prisma([r0, r1, l1, l0], -0.02, 0.055))
    return s, fern


# ── Stufe 3 ─────────────────────────────────────────────────────────────────────────────────────────────────────────────
def pflasterhof():
    s = Stueck("Pflasterhof", 35)
    s.teil("pflaster", prisma(M.PFLASTER_ECKEN, -0.02, 0.05))
    fern = Stueck("Pflasterhof_Fern", 1)
    fern.teil("pflaster", prisma(M.PFLASTER_ECKEN, -0.02, 0.05))
    return s, fern


def ofen():
    s = Stueck("Schmelzofen", 31)
    R = s.R
    bx, by, oy = 1.06, 0.92, M.OFEN_Y
    for x in (-bx, bx):
        for y in (-by, by):
            s.teil("haustein", stein(x, y, -0.01, 0.19, 0.33, 0.33, R))
            s.teil("fachwerk", quader(0.16, 0.16, 2.12).move(x, y, 1.24))
        s.teil("fachwerk", quader(0.16, 2.22, 0.16).move(x, 0, 2.37))
    for y in (-by, by):
        s.teil("fachwerk", quader(1.98, 0.15, 0.15).move(0, y, 2.37))
    for x in (-bx, bx):                             # Kopfbänder an der Vorderseite
        s.teil("fachwerk", stab((x, by, 1.80), (x * 0.58, by, 2.32), 0.10, 0.10))
    hb, zt, zf = 1.36, 2.36, 3.42
    w = degrees(math.atan((zf - zt) / hb))
    la = hb / cos(radians(w))
    lg = 1.17
    for y in (-lg + 0.12, lg - 0.12):
        for e in (-1, 1):
            s.teil("fachwerk", stab((e * hb, y, zt + 0.02), (e * 0.03, y, zf), 0.09, 0.09))
    reihen, spalten = 9, 8                          # kleine Schieferplatten wie auf dem Hausdach: Reihen liegen aufeinander,
    t, pw = (la + 0.06) / reihen, 2 * lg / spalten  # darauf einzelne hellere und dunklere Platten, je Reihe um eine halbe versetzt
    Z = random.Random(57)                           # eigener Zufall: die Steine des Ofens bleiben wie sie sind
    for e in (-1, 1):
        for i in range(reihen):
            d = (i - (reihen - 1) / 2) * t           # entlang der Dachschräge, + zum First (e = -1) bzw. zur Traufe (e = 1)
            mx = e * hb / 2 + d * cos(radians(w)) * 1.0
            mz = (zt + zf) / 2 + 0.10 - e * d * sin(radians(w))
            a = e * (w - 4.0)                       # deutlich aufliegend: die Kante jeder Reihe wirft eine Linie
            s.teil("schiefer", quader(t * 1.22, 2 * lg, 0.04).rot(0, a, 0).move(mx, 0, mz), streu=0.02)
            ca, sa = cos(radians(a)), sin(radians(a))
            u, n = e * t * 0.11, 0.018              # sichtbarer Teil zur Traufe hin, Platte 2 mm über der Reihe
            px, pz = mx + u * ca + n * sa, mz - u * sa + n * ca
            for k in range(spalten + i % 2):
                v0, v1 = max(-lg, -lg + (k - 0.5 * (i % 2)) * pw), min(lg, -lg + (k + 1 - 0.5 * (i % 2)) * pw)
                wurf = Z.random()
                if wurf < 0.40:
                    s.teil("schiefer", quader(t * 0.92, v1 - v0 - 0.012, 0.008).rot(0, a, 0).move(px, (v0 + v1) / 2, pz),
                           streu=0.02, faktor=1.17 if wurf < 0.18 else 0.82)
        for y in (-lg + 0.01, lg - 0.01):
            s.teil("fachwerk", stab((e * (hb + 0.03), y, zt + 0.05), (0, y, zf + 0.06), 0.05, 0.15))
    s.teil("schiefer", quader(0.20, 2 * lg + 0.04, 0.06).move(0, 0, zf + 0.13))

    # Ofensockel aus Ziegelsteinen: zwei Lagen um das Feuerloch, darüber der Sturz; dahinter ein dunkler Kern in den Fugen
    b, t = 1.02, 0.96
    x0, y0, y1 = -b / 2, oy - t / 2, oy + t / 2
    fuge, loch = 0.012, 0.24                        # halbe Lochbreite
    sockelruss = {"p": (0.0, y1, 0.74), "breit": 0.34, "hoch": 0.55, "staerke": 0.9}

    def lage(z0, z1, versatz):
        for sx in (-1, 1):                          # Vorderseite: Wangen neben dem Loch
            s.teil("ziegel", stein(sx * (loch + b / 2) / 2, y1 - 0.09, z0, z1 - fuge, b / 2 - loch - fuge, 0.18, R, wackel=0.008), russ=sockelruss)
        for sx in (-1, 1):                          # Seiten: je zwei Steine, versetzt
            teil = y0 + (t - 0.18) * versatz
            for a, e in ((y0, teil), (teil, y1 - 0.18)):
                s.teil("ziegel", stein(sx * (b / 2 - 0.09), (a + e) / 2, z0, z1 - fuge, 0.18, e - a - fuge, R, wackel=0.008))
        s.teil("ziegel", stein(0.0, y0 + 0.09, z0, z1 - fuge, b - 0.36 - fuge, 0.18, R, wackel=0.008))     # Rückseite

    lage(0.0, 0.36, 0.55)
    lage(0.36, 0.70, 0.40)
    for sx in (-1, 1):                              # Sturz aus zwei Steinen: die Fuge in der Mitte trägt den Ruß
        s.teil("ziegel", stein(sx * (loch + 0.07) / 2, y1 - 0.09, 0.70, 0.87, loch + 0.07 - fuge / 2, 0.18, R, wackel=0.004), russ=sockelruss)
    for sx in (-1, 1):
        s.teil("ziegel", stein(sx * (loch + 0.07 + b / 2) / 2, y1 - 0.09, 0.70, 0.87, b / 2 - loch - 0.07 - fuge, 0.18, R, wackel=0.008), russ=sockelruss)
        s.teil("ziegel", stein(sx * (b / 2 - 0.09), (y0 + y1 - 0.18) / 2, 0.70, 0.87, 0.18, t - 0.18 - fuge, R, wackel=0.008))
    s.teil("ziegel", stein(0.0, y0 + 0.09, 0.70, 0.87, b - 0.36 - fuge, 0.18, R, wackel=0.008))
    # Kern: füllt die Fugen und das Innere (außer der Feuerstelle)
    s.teil("russ", quader(b - 0.10, t - 0.50, 0.85).move(0, y0 + 0.05 + (t - 0.50) / 2, 0.43))
    s.teil("russ", quader(2 * loch + 0.12, 0.42, 0.16).move(0, y1 - 0.25, 0.78))
    s.teil("russ", quader(2 * loch + 0.12, 0.42, 0.09).move(0, y1 - 0.25, 0.045))
    s.teil("glut", quader(2 * loch - 0.04, 0.24, 0.11).move(0, y1 - 0.27, 0.145))
    # Deckplatte, Herdstein davor, Lehmkuppel, Schlot
    for sx in (-1, 1):
        s.teil("haustein", stein(sx * 0.285, oy, 0.87, 0.97, 0.564, 1.08, R, wackel=0.008), russ={"p": (0.0, y1, 0.9), "breit": 0.36, "hoch": 0.35, "staerke": 0.92})
    s.teil("haustein", stein(0.0, y1 + 0.16, -0.01, 0.13, 0.82, 0.28, R))
    kuppel = drehkoerper([(0, 0.96), (0.45, 0.96), (0.47, 1.14), (0.42, 1.38), (0.31, 1.58), (0.20, 1.70), (0, 1.70)], 10).move(0, oy, 0)
    s.teil("lehm", kuppel, russ={"p": (0.0, oy + 0.47, 1.0), "breit": 0.28, "hoch": 0.5, "staerke": 0.35}, glatt=True)
    for z0, z1, br in ((1.68, 3.36, 0.35), (3.36, 3.84, 0.36)):
        s.teil("ziegel", stein(0.0, oy, z0, z1, br, br, R, wackel=0.006), oben="russ",
               russ={"p": (0.0, oy, 3.9), "breit": 0.55, "hoch": 0.8, "staerke": 0.85, "unten": True})
    s.teil("haustein", rohr(0.339, 0.156, 0.10, 4).rot(0, 0, 45).move(0, oy, 3.89),
           russ={"p": (0.0, oy, 3.94), "breit": 0.22, "hoch": 0.12, "staerke": 0.45})

    fern = Stueck("Schmelzofen_Fern", 1)
    for x in (-bx, bx):
        for y in (-by, by):
            fern.teil("fachwerk", quader(0.16, 0.16, 2.28).move(x, y, 1.14))
    for e in (-1, 1):
        fern.teil("schiefer", quader(la + 0.06, 2 * lg, 0.06).rot(0, e * w, 0).move(e * hb / 2, 0, (zt + zf) / 2 + 0.10))
    fern.teil("schiefer", quader(0.20, 2 * lg + 0.04, 0.06).move(0, 0, zf + 0.13))
    fern.teil("ziegel", quader(1.02, 0.96, 0.96).move(0, oy, 0.48))
    fern.teil("glut", quader(0.40, 0.03, 0.34).move(0, y1 + 0.02, 0.30))
    fern.teil("lehm", schichten([(0.96, [(0.46 * cos(2 * pi * i / 6), oy + 0.46 * sin(2 * pi * i / 6)) for i in range(6)]),
                                 (1.70, [(0.18 * cos(2 * pi * i / 6), oy + 0.18 * sin(2 * pi * i / 6)) for i in range(6)])]))
    fern.teil("ziegel", quader(0.38, 0.38, 2.24).move(0, oy, 2.80))
    return s, fern


def truhe():
    s = Stueck("Truhe", 32)
    R = s.R
    b, t, h = 1.20, 0.62, 0.46
    for x in (-0.38, 0.38):
        s.teil("holz_alt", quader(0.12, 0.68, 0.09).move(x, 0, 0.045))
    for i in range(3):                              # Rumpf aus drei Bohlen, außen gebrochene Kanten
        z0 = 0.09 + i * h / 3
        c = 0.014
        profil = [(-t / 2 + c, -h / 6), (t / 2 - c, -h / 6), (t / 2, -h / 6 + c), (t / 2, h / 6 - c), (t / 2 - c, h / 6), (-t / 2 + c, h / 6),
                  (-t / 2, h / 6 - c), (-t / 2, -h / 6 + c)]
        s.teil("schnittholz", prisma(profil, -b / 2 + R.uniform(-0.004, 0.004), b / 2).rot(90, 0, 0).rot(0, 0, 90).move(0, 0, z0 + h / 6))
    d = [(-t / 2, 0), (t / 2, 0), (t / 2, 0.07), (t * 0.40, 0.16), (t * 0.20, 0.225), (-t * 0.20, 0.225), (-t * 0.40, 0.16), (-t / 2, 0.07)]

    def quer(profil, x0, x1, z):                    # Profil (y, z), quer von x0 bis x1
        return prisma(profil, x0, x1).rot(90, 0, 0).rot(0, 0, 90).move(0, 0, z)

    s.teil("schnittholz", quer(d, -b / 2 - 0.01, b / 2 + 0.01, 0.09 + h + 0.015))
    dg = [(u * 1.05, v * 1.09) for u, v in d]
    for x in (-0.45, 0, 0.45):
        s.teil("eisen", quer(dg, x - 0.045, x + 0.045, 0.09 + h + 0.012))
        s.teil("eisen", quader(0.09, t + 0.035, h + 0.01).move(x, 0, 0.09 + h / 2))
    for z in (0.115, 0.09 + h - 0.03):
        s.teil("eisen", quader(b + 0.03, t + 0.03, 0.05).move(0, 0, z))
    s.teil("messing", quader(0.24, 0.05, 0.24).move(0, t / 2 + 0.035, 0.09 + h - 0.07))
    s.teil("eisen", quader(0.08, 0.05, 0.18).move(0, t / 2 + 0.07, 0.09 + h + 0.02))
    s.teil("eisen", Form("torus(0.055,0.018,segs=8,rings=4)", [(x, y, z) for x in (-0.073, 0.073) for y in (-0.073, 0.073) for z in (-0.018, 0.018)])
           .rot(90, 0, 0).move(0, t / 2 + 0.092, 0.09 + h - 0.10))
    s.teil("eisen", quader(0.14, 0.05, 0.12).move(0, t / 2 + 0.075, 0.09 + h - 0.20))
    for x in (-1, 1):
        s.teil("eisen", Form("torus(0.075,0.016,segs=8,rings=4)", [(px, py, pz) for px in (-0.091, 0.091) for py in (-0.091, 0.091) for pz in (-0.016, 0.016)])
               .rot(0, 90, 0).move(x * (b / 2 + 0.012), 0, 0.36))     # liegt an der Stirnbohle an
    fern = Stueck("Truhe_Fern", 1)
    fern.teil("schnittholz", quader(1.22, 0.64, 0.55).move(0, 0, 0.275))
    fern.teil("schnittholz", quader(1.22, 0.56, 0.22).move(0, 0, 0.65))   # Deckel aus Holz wie nah, darüber zwei Bänder
    for x in (-0.40, 0.40):                            # Bänder wie nah über Vorderseite und Deckel
        fern.teil("eisen", quader(0.14, 0.70, 0.78).move(x, 0, 0.39))
    return s, fern


def bank():
    s = Stueck("Bank", 33)
    R = s.R
    s.teil("schnittholz", balken((-0.95, 0.0, 0.465), (0.95, 0.004, 0.465), 0.40, 0.07, 0.016))
    for x in (-0.68, 0.68):
        s.teil("holz_alt", stein(x, 0.0, -0.01, 0.43, 0.18, 0.34, R, wackel=0.012))
    fern = Stueck("Bank_Fern", 1)                     # Umriss wie nah: Sitzbrett auf zwei Steinen, kein voller Kasten
    fern.teil("schnittholz", quader(1.9, 0.40, 0.07).move(0, 0, 0.465))
    for x in (-0.68, 0.68):
        fern.teil("holz_alt", quader(0.18, 0.34, 0.44).move(x, 0, 0.22))
    return s, fern


def kraeuterbeet():
    s = Stueck("Kraeuterbeet", 34)
    R = s.R
    b, t, h = 3.40, 0.70, 0.28
    for y in (-t / 2 + 0.06, t / 2 - 0.06):
        x = -b / 2
        for lang in (0.74, 0.62, 0.70, 0.64, 0.70):
            s.teil("haustein" if R.random() < 0.55 else "sandstein_alt", stein(x + lang / 2, y, -0.01, h + R.uniform(-0.014, 0.012), lang - 0.025, 0.125, R))
            x += lang
    for x in (-b / 2 + 0.06, b / 2 - 0.06):
        s.teil("sandstein_alt", stein(x, 0.0, -0.01, h, 0.125, t - 0.27, R))
    s.teil("erde", quader(b - 0.22, t - 0.22, 0.22).move(0, 0, 0.11))

    def busch(stoff, x, y, r, hz, n=2):             # kleine Büschel aus flachen Kegeln, keine Kugeln
        for i in range(n):
            w = 2 * pi * i / n + R.uniform(-0.5, 0.5)
            kegelform = kegel(r * R.uniform(0.55, 0.72), r * R.uniform(0.12, 0.25), hz * R.uniform(0.8, 1.15), 5)
            s.teil(stoff, kegelform.rot(R.uniform(-16, 16), R.uniform(-16, 16), R.uniform(0, 72)).move(x + r * 0.42 * cos(w), y + r * 0.42 * sin(w), 0.20 + hz * 0.45))

    for i in range(5):
        for y in (-0.125, 0.125):
            busch("salbei", -1.44 + i * 0.21 + (0.07 if y > 0 else 0), y, 0.135, 0.25)
    for i in range(5):
        for y in (-0.13, 0.0, 0.13):
            s.teil("laub", kegel(0.09, 0.05, 0.095, 6).rot(0, 0, R.uniform(0, 60)).move(-0.30 + i * 0.165 + R.uniform(-0.02, 0.02), y + R.uniform(-0.02, 0.02), 0.255))
    for i in range(14):
        x = 0.66 + (i % 7) * 0.147 + R.uniform(-0.03, 0.03)
        y = (-0.12 if i < 7 else 0.12) + R.uniform(-0.03, 0.03)
        hh, nx, ny = R.uniform(0.34, 0.48), R.uniform(-0.05, 0.05), R.uniform(-0.05, 0.05)
        s.teil("kraut", kegel(0.072, 0.02, hh * 0.60, 5).move(x, y, 0.20 + hh * 0.30))
        s.teil("bluete", kegel(0.052, 0.012, hh * 0.55, 5).move(x + nx * 0.4, y + ny * 0.4, 0.20 + hh * 0.76))
    fern = Stueck("Kraeuterbeet_Fern", 1)
    fern.teil("sandstein_alt", quader(3.40, 0.72, 0.29).move(0, 0, 0.14), oben="erde")
    for stoff, mx, lang, hz in (("salbei", -1.0, 1.0, 0.26), ("laub", -0.02, 0.78, 0.14), ("bluete_fern", 1.05, 1.05, 0.34)):
        unten = [(mx - lang / 2, -0.22), (mx + lang / 2, -0.22), (mx + lang / 2, 0.22), (mx - lang / 2, 0.22)]
        oben = [(mx - lang * 0.36, -0.09), (mx + lang * 0.36, -0.09), (mx + lang * 0.36, 0.09), (mx - lang * 0.36, 0.09)]
        fern.teil(stoff, schichten([(0.26, unten), (0.29 + hz, oben)]))
    return s, fern


# ── Tor und Stufe ───────────────────────────────────────────────────────────────────────────────────────────────────────
def zauntor():
    """Tor im Zaunfeld: zwei Pfosten, innen und außen Bretter mit Fugen vor den Riegeln, Leiste, Bänder, Riegel.
    y = 0 ist die Zaunachse; +y außen (vom Haus weg, Kameraseite), -y zum Hof. Die Hausriegel liegen in RIEGEL_Y."""
    s = Stueck("Zauntor", 41)
    R = s.R
    px = M.TOR_PFOSTEN
    halb = px - 0.08                                # innere Pfostenfläche = Blattkante
    ri0, ri1 = M.RIEGEL_Y
    for x in (-px, px):
        ecken = acht(0.08, 0.08, 0.018)
        s.teil("zaun_pfosten", schichten([(-0.05, [(x + u, v) for u, v in ecken]), (1.57 + R.uniform(-0.004, 0.004), [(x + u, v) for u, v in ecken]),
                                          (1.65, [(x + u * 0.55, v * 0.55) for u, v in ecken])]))

    def blatt(fugen, y_innen, y_aussen, seite):
        """Eine Bretterlage als ein Körper: V-Fugen (9 mm tief) an den Stoßstellen; seite = +1 außen, -1 innen."""
        k = 0.009
        vorn = y_aussen
        profil = [(-halb, y_innen), (halb, y_innen), (halb, vorn)]
        for x in sorted(fugen, reverse=True):
            profil += [(x + k, vorn), (x, vorn - seite * k), (x - k, vorn)]
        profil += [(-halb, vorn)]
        if seite < 0:
            profil = profil[::-1]                   # gegen den Uhrzeiger halten
        return prisma(profil, 0.06, 1.235)

    fugen_a = [-halb + 0.25, -halb + 0.47, -halb + 0.72, -halb + 0.94]
    fugen_i = [-halb + 0.22, -halb + 0.45, -halb + 0.69, -halb + 0.93]
    s.teil("zaun_riegel", blatt(fugen_a, ri1, ri1 + 0.023, 1), bretter={"fugen": fugen_a})
    s.teil("zaun_riegel", blatt(fugen_i, ri0, ri0 - 0.023, -1), bretter={"fugen": fugen_i})
    s.teil("zaun_pfosten", balken((-halb - 0.02, 0.0, 1.26), (halb + 0.02, 0.0, 1.26), 0.136, 0.06, 0.014))     # Leiste oben, 2 cm in den Pfosten
    for z0, z1 in ((0.33, 0.395), (0.93, 0.995)):   # zwei Eisenbänder außen, 1,4 cm stark, mit Spitze
        zm = (z0 + z1) / 2
        profil = [(-halb, z0), (0.36, z0), (0.45, zm), (0.36, z1), (-halb, z1)]
        s.teil("eisen", prisma(profil, -(ri1 + 0.037), -(ri1 + 0.023)).rot(90, 0, 0))
    s.teil("eisen", quader(0.38, 0.030, 0.042).move(0.49, ri1 + 0.038, 0.665))     # Schubriegel bis über den Pfosten
    s.teil("eisen", quader(0.035, 0.045, 0.095).move(0.64, 0.092, 0.665))          # Krampe, 1 cm im Pfosten
    fern = Stueck("Zauntor_Fern", 1)
    for x in (-px, px):                             # Pfosten und Blatt mit dem Umriss der Nahfassung: beim Zoomen springt nichts
        fern.teil("zaun_pfosten", quader(0.16, 0.138, 1.70).move(x, 0, 0.80))
    fern.teil("zaun_riegel", quader(2 * px, ri1 - ri0 + 0.022, 1.23).move(0, (ri0 + ri1) / 2, 0.675))
    return s, fern


def torstufe():
    """Stufe vor dem Tor: Nullpunkt mitten auf der Trittfläche, der Block steckt 1,3 m tief. Tiefe = Auftritt,
    damit zwei Stufen hintereinander nicht ineinanderstecken."""
    s = Stueck("Torstufe", 42)
    s.teil("haustein", quader(1.30, M.STUFE_AUFTRITT, 1.30).move(0, 0, -0.65), faktor=0.75)
    fern = Stueck("Torstufe_Fern", 1)
    fern.teil("haustein", quader(1.30, M.STUFE_AUFTRITT, 1.30).move(0, 0, -0.65), faktor=0.75)
    return s, fern


# ── Ausgabe ─────────────────────────────────────────────────────────────────────────────────────────────────────────────
def schreiben(s, ordner, sculta):
    zeilen, regeln = [], {}
    for pid, stoff, form, regel in s.teile:
        zeilen.append('%s = %s | flat() | mat("%s")' % (pid, form.a, stoff))
        regeln[pid] = dict(regel, stoff=stoff)
    quelle = FORMEN / (s.name + ".sculta")
    ziel = ordner / (s.name + ".glb")
    quelle.write_text("\n".join(zeilen) + "\n", encoding="utf-8", newline="\n")
    r = subprocess.run([sculta, "eval", "--unit", "m", "--scene", "--json", "--out", str(ziel), str(quelle)], capture_output=True, text=True, encoding="utf-8")
    if r.returncode:
        raise SystemExit("%s: Sculta-Fehler\n%s\n%s" % (s.name, r.stdout[:800], r.stderr[:800]))
    j = json.loads(r.stdout)
    if not j["ok"] or j["boolean_approximate"]:
        raise SystemExit("%s: Sculta meldet ok=%s, genähert=%s" % (s.name, j["ok"], j["boolean_approximate"]))
    offen = [n for n, p in j["parts"].items() if not p["watertight"]]
    if offen:
        raise SystemExit("%s: offene Körper %s" % (s.name, offen))
    dreiecke = sum(p["tris"] for p in j["parts"].values())
    (ordner / (s.name + ".json")).write_text(json.dumps({"name": s.name, "teile": regeln}, ensure_ascii=False, indent=1, sort_keys=True) + "\n",
                                            encoding="utf-8", newline="\n")
    lo = [min(p["bbox_min"][k] for p in j["parts"].values()) for k in range(3)]
    hi = [max(p["bbox_max"][k] for p in j["parts"].values()) for k in range(3)]
    print("%-22s %3d Körper %5d Dreiecke  x %.2f..%.2f  y %.2f..%.2f  z %.2f..%.2f" % (s.name, len(s.teile), dreiecke, lo[0], hi[0], lo[1], hi[1], lo[2], hi[2]))


def main():
    args = sys.argv[1:]
    sculta = os.environ.get("SCULTA", "sculta")
    if "--sculta" in args:
        i = args.index("--sculta")
        sculta = args[i + 1]
        del args[i:i + 2]
    nur = set()
    if "--nur" in args:                             # einzelne Stücke neu bauen: --nur Truhe,Bank
        i = args.index("--nur")
        nur = set(args[i + 1].split(","))
        del args[i:i + 2]
    ordner = Path(args[0])
    ordner.mkdir(parents=True, exist_ok=True)
    FORMEN.mkdir(exist_ok=True)
    netze = []
    for bauen in (kohlehaufen, scheite, regentonne, alteisen, kohleschuppen, schleifstein, stangengestell, plattenweg, pflasterhof, ofen, truhe, bank,
                  kraeuterbeet, zauntor, torstufe):
        netze += [x for x in bauen() if x is not None]
    netze += holz_fern()
    for s in netze:
        if not nur or s.name.split("_")[0] in nur:
            schreiben(s, ordner, sculta)


if __name__ == "__main__":
    main()
