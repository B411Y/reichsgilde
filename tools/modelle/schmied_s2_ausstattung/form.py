"""Feine Einrichtung der Schmiede Stufe 2: Formen mit Sculta (eine Zeile je Koerper). Koordinaten im Skript = Spiel (X Ost, Y hoch, Z zur Strasse), Meter.
Aufruf: python form.py <sculta.exe> <ausgabeordner>   (schreibt ausstattung.sculta, ausstattung_roh.glb, teile.json)"""
import json
import math
import random
import subprocess
import sys
from pathlib import Path

R = random.Random(2512)
BODEN = 0.314
# Am Raummodell und am Faltenbalg gemessen (Strahl, 25.12.2026)
ESSE_FRONT_Z = -0.27                    # Essenfront auf Hoehe der Werkzeugleisten
BANK_Z = 4.08                           # Vorderkante der Werkbankplatte (Platte Y 1,09 bis 1,15)
BALG_OBEN_KLEIN, BALG_OBEN_GROSS = 1.210, 1.240   # Balgoberseite an der Zugstange
# Karrenrad (aus karren_hand.glb, Radius 0,42 Holz, 0,45 Reif): Nabe, Neigung zur Wand, beruehrt Boden und Ostwand (7,05)
RAD_MITTE, RAD_NEIGUNG = (6.946, 0.767, 1.18), 7.0
# Faltenbalg (Duese am -X-Ende bei x = -0,53): Massstab und Ursprung so, dass die Duese knapp vor der Essenwand steht
BALG = {'Blasebalg_Klein': (0.62, (-1.716 + 0.53 * 0.62, 0.90, -0.50)), 'Blasebalg_Gross': (1.10, (-1.71 + 0.53 * 1.10, 0.70, -1.49))}
# Laternen: Netz, Mitte der Unterkante, Name des Lichts (Halle bei Z 4,15: bei 3,55 hing sie in R2 vor der Fensterscheibe)
LATERNEN = [('Halle', (-0.51, 2.42, 4.15), 'Licht_9'), ('Fluegel', (6.84, 1.93, 2.06), 'Licht_10')]
# Zug am Blasebalg: Griffachse (x, z), Oberkante des Griffs und der Punkt am Hebel, unter dem der Riemen haengt. Griff und Riemen sind eigene Netze:
# Das Spiel rueckt sie je Volk und Geschlecht zur Hand und kippt den Riemen um diesen Punkt (Stadtansicht.SchmiedAusstattung.cs).
GRIFF = (-1.69, -0.49)
GRIFF_OBEN = 1.80
RIEMEN = (GRIFF[0], 1.95, GRIFF[1])
# Innenmass des Kohlenverschlags zwischen den Brettern (x von/bis, z von/bis): so weit duerfen die Brocken
KISTE = (-7.02, -6.03, 0.805, 1.675)
NAGEL_AUF = 1.208                       # Oberkante der Einlagen in den Faechern des Nagelkastens (am Netz gemessen)
zeilen, teile = [], {}
KOHLE_HOEHE = []                        # Oberflaeche des Haufens im Verschlag (teil_a), fuer die Brocken obenauf


def z(x):
    s = ('%.5f' % x).rstrip('0').rstrip('.')
    return '0' if s in ('-0', '') else s


def sc(q):
    """Spiel -> Sculta (Z oben): (X, -Z, Y)."""
    return (q[0], -q[2], q[1])


def tup(q):
    return '(' + ','.join(z(v) for v in q) + ')'


def teil(knoten, stoff, ausdruck, **merkmale):
    name = 't%03d' % len(teile)
    teile[name] = {'knoten': knoten, 'stoff': stoff, **merkmale}
    zeilen.append(name + ' = ' + ausdruck + ' | flat()')
    return name


def drehung(d):
    """Drehung in Spielachsen (Grad um X, Y, Z), nacheinander um den Ursprung des Koerpers."""
    rx, ry, rz = d
    s = ''
    if rx:
        s += ' | rot(%s,0,0)' % z(rx)
    if ry:
        s += ' | rot(0,0,%s)' % z(ry)
    if rz:
        s += ' | rot(0,%s,0)' % z(-rz)
    return s


def quader(kn, st, x0, x1, y0, y1, z0, z1, fase=0, dreh=None):
    e = 'box(%s,%s,%s)' % (z(x1 - x0), z(z1 - z0), z(y1 - y0))
    if fase:
        e += ' | bevel(all,%s)' % z(fase)
    if dreh:
        e += drehung(dreh)
    return teil(kn, st, e + ' | move' + tup(sc(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2))))


def klotz(kn, st, mitte, groesse, dreh=None, fase=0):
    """Quader um eine Mitte; groesse = (X, Y, Z) im Spiel."""
    bx, by, bz = groesse
    x, y, zz = mitte
    e = 'box(%s,%s,%s)' % (z(bx), z(bz), z(by))
    if fase:
        e += ' | bevel(all,%s)' % z(fase)
    if dreh:
        e += drehung(dreh)
    return teil(kn, st, e + ' | move' + tup(sc(mitte)))


def lage(a, b):
    """Richtungsdrehung eines entlang +X gebauten Koerpers von a nach b (Sculta)."""
    A, B = sc(a), sc(b)
    d = [B[i] - A[i] for i in range(3)]
    laenge = math.sqrt(sum(v * v for v in d))
    nick = math.degrees(math.atan2(d[2], math.hypot(d[0], d[1])))
    gier = math.degrees(math.atan2(d[1], d[0])) if abs(d[0]) + abs(d[1]) > 1e-9 else 0
    s = ''
    if abs(nick) > 1e-6:
        s += ' | rot(0,%s,0)' % z(-nick)
    if abs(gier) > 1e-6:
        s += ' | rot(0,0,%s)' % z(gier)
    s += ' | move' + tup([(A[i] + B[i]) / 2 for i in range(3)])
    return laenge, s


def stab(kn, st, a, b, dick, dick2=None, rolle=0):
    """Vierkant von a nach b (12 Dreiecke); dick = senkrecht, dick2 = waagrecht."""
    laenge, s = lage(a, b)
    e = 'box(%s,%s,%s)' % (z(laenge), z(dick2 or dick), z(dick))
    if rolle:
        e += ' | rot(%s,0,0)' % z(rolle)
    return teil(kn, st, e + s)


def balken(kn, st, a, b, breit, hoch, fase=0.008, rolle=0):
    """Balken mit gebrochenen Kanten (Achteck-Querschnitt, 28 Dreiecke)."""
    laenge, s = lage(a, b)
    hx, hy = hoch / 2, breit / 2
    f = min(fase, hx * 0.6, hy * 0.6)
    achteck = [(hx, hy - f), (hx - f, hy), (-hx + f, hy), (-hx, hy - f), (-hx, -hy + f), (-hx + f, -hy), (hx - f, -hy), (hx, -hy + f)]
    e = 'extrude2d([%s],%s,%s) | rot(0,90,0)' % (','.join(tup(q) for q in achteck), z(-laenge / 2), z(laenge / 2))
    if rolle:
        e += ' | rot(%s,0,0)' % z(rolle)
    return teil(kn, st, e + s)


def flaeche(punkte):
    return sum(punkte[i][0] * punkte[(i + 1) % len(punkte)][1] - punkte[(i + 1) % len(punkte)][0] * punkte[i][1] for i in range(len(punkte))) / 2


def abstand_strecken(p1, p2, q1, q2):
    """kleinster Abstand zweier Strecken in der Ebene (0, wenn sie sich kreuzen)."""
    def seite(a, b, c):
        return (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])

    def punkt_strecke(c, a, b):
        dx, dy = b[0] - a[0], b[1] - a[1]
        t = max(0.0, min(1.0, ((c[0] - a[0]) * dx + (c[1] - a[1]) * dy) / (dx * dx + dy * dy + 1e-12)))
        return math.hypot(c[0] - a[0] - t * dx, c[1] - a[1] - t * dy)
    if seite(p1, p2, q1) * seite(p1, p2, q2) < 0 and seite(q1, q2, p1) * seite(q1, q2, p2) < 0:
        return 0.0
    return min(punkt_strecke(p1, q1, q2), punkt_strecke(p2, q1, q2), punkt_strecke(q1, p1, p2), punkt_strecke(q2, p1, p2))


def vieleck(n, rx, ry, streu=0.3, dreh=0, zufall=R):
    pts = []
    for i in range(n):
        w = 2 * math.pi * (i + zufall.uniform(-0.2, 0.2)) / n + dreh
        k = 1 + zufall.uniform(-streu, streu)
        pts.append((rx * k * math.cos(w), ry * k * math.sin(w)))
    return pts


def loftteil(kn, st, stufen, nach=''):
    e = 'loft([%s])' % ','.join('(%s,[%s])' % (z(h), ','.join(tup(q) for q in poly)) for h, poly in stufen)
    return teil(kn, st, e + nach)


def brocken(kn, st, mitte, laenge, dick, gier=None, nick=None, ecken=5, zufall=R):
    """Holzkohle: unregelmaessiges Stabstueck (16 Dreiecke, mit vier Ecken 12)."""
    gier = zufall.uniform(0, 180) if gier is None else gier
    nick = zufall.uniform(-25, 25) if nick is None else nick
    stufen = [(-laenge / 2, vieleck(ecken, dick / 2, dick * zufall.uniform(0.34, 0.46), 0.25, zufall=zufall)),
              (laenge / 2, vieleck(ecken, dick * zufall.uniform(0.36, 0.5), dick * 0.38, 0.3, zufall=zufall))]
    nach = ' | rot(0,90,0) | rot(%s,0,0) | rot(0,%s,0) | rot(0,0,%s)' % (z(zufall.uniform(0, 72)), z(-nick), z(gier)) + ' | move' + tup(sc(mitte))
    return loftteil(kn, st, stufen, nach)


def in_der_kiste(x, zz, laenge, dick, gier, nick):
    """Mitte eines Brockens so verschieben, dass er nicht in die Bretter des Verschlags ragt."""
    w, n = math.radians(gier), math.radians(nick)
    ex = abs(math.cos(w)) * math.cos(n) * laenge / 2 + dick * 0.65
    ez = abs(math.sin(w)) * math.cos(n) * laenge / 2 + dick * 0.65
    return min(max(x, KISTE[0] + ex), KISTE[1] - ex), min(max(zz, KISTE[2] + ez), KISTE[3] - ez)


def haufen(kn, st, x0, x1, z0, z1, hoehe, nx=4, nz=4, unten=BODEN, **merkmale):
    """Kohlehaufen: Querschnitte laengs X, Oberflaeche = hoehe(u, v) mit Zufall. Gibt die Hoehenfunktion zurueck."""
    gitter = [[hoehe(i / nx, j / nz) + (R.uniform(-0.035, 0.035) if 0 < j < nz else 0) for j in range(nz + 1)] for i in range(nx + 1)]
    stufen = []
    for i in range(nx + 1):
        x = x0 + (x1 - x0) * i / nx
        punkte = [(z0, unten), (z1, unten)] + [(z0 + (z1 - z0) * j / nz, gitter[i][j]) for j in range(nz, -1, -1)]
        poly = [(-y, -zz) for zz, y in punkte]
        if flaeche(poly) < 0:
            poly = poly[::-1]
        stufen.append((x, poly))
    teile[loftteil(kn, st, stufen, ' | rot(0,90,0)')].update(merkmale)

    def auf(x, zz):
        u = min(max((x - x0) / (x1 - x0), 0), 1) * nx
        v = min(max((zz - z0) / (z1 - z0), 0), 1) * nz
        i, j = min(int(u), nx - 1), min(int(v), nz - 1)
        a, b = u - i, v - j
        return (gitter[i][j] * (1 - a) * (1 - b) + gitter[i + 1][j] * a * (1 - b) + gitter[i][j + 1] * (1 - a) * b + gitter[i + 1][j + 1] * a * b)
    return auf


# ---------------------------------------------------------------- A Kohlenverschlag unter der Treppe
def teil_a():
    kn = 'Halle'
    for x, oben in ((-6.96, 0.96), (-5.96, 0.80)):
        for zz in (0.735, 1.745):
            balken(kn, 'Eiche', (x, BODEN, zz), (x + R.uniform(-0.004, 0.004), oben + R.uniform(-0.01, 0.01), zz), 0.07, 0.07, 0.012)
    for zz in (0.785, 1.695):
        for y0 in (0.335, 0.59):
            balken(kn, 'Dielen', (-7.0, y0 + 0.115, zz), (-5.928, y0 + 0.115 + R.uniform(-0.006, 0.006), zz), 0.03, 0.228, 0.006)
    balken(kn, 'Dielen', (-6.01, 0.455, 0.80), (-6.01, 0.455, 1.68), 0.03, 0.23, 0.006)
    h = haufen(kn, 'Kohle', -7.03, -6.025, 0.80, 1.68, lambda u, v: 0.90 - 0.42 * u ** 1.3 - 0.10 * abs(2 * v - 1) ** 2, 4, 4, schotter=True)
    KOHLE_HOEHE.append(h)
    for i in range(17):
        u, v = (i + R.uniform(0.1, 0.9)) / 17, R.uniform(0.08, 0.92)
        u, v = u ** 0.9, (v + i * 0.37) % 0.84 + 0.08
        x, zz = -7.0 + 0.95 * u, 0.83 + 0.82 * v
        laenge, dick = R.uniform(0.11, 0.18), R.uniform(0.07, 0.10)
        gier, nick = R.uniform(0, 180), R.uniform(-25, 25)
        x, zz = in_der_kiste(x, zz, laenge, dick, gier, nick)
        brocken(kn, 'Brocken', (x, h(x, zz) + 0.034, zz), laenge, dick, gier, nick)
    for x, zz in ((-5.84, 1.02), (-5.77, 1.47), (-5.86, 1.60)):
        brocken(kn, 'Brocken', (x, BODEN + 0.033, zz), R.uniform(0.09, 0.12), 0.07, nick=R.uniform(-6, 6))


# ---------------------------------------------------------------- B Kohlenmulde an der Esse
def teil_b():
    kn = 'Halle'
    x0, x1, z0, z1 = -0.63, -0.07, -0.91, -0.53
    aussen = [(0.34, (x0 + 0.05, x1 - 0.05, z0 + 0.05, z1 - 0.05)), (0.57, (x0, x1, z0, z1))]
    innen = [(0.365, (x0 + 0.075, x1 - 0.075, z0 + 0.075, z1 - 0.075)), (0.60, (x0 + 0.022, x1 - 0.022, z0 + 0.022, z1 - 0.022))]

    def loft_rechtecke(stufen):
        teile_ = []
        for y, (a, b, c, d) in stufen:
            teile_.append('(%s,[%s])' % (z(y), ','.join(tup(q) for q in ((a, -d), (b, -d), (b, -c), (a, -c)))))
        return 'loft([%s])' % ','.join(teile_)

    teil(kn, 'Dielen', loft_rechtecke(aussen) + ' | cut(' + loft_rechtecke(innen) + ')')
    for x in (x0 + 0.1, x1 - 0.1):
        balken(kn, 'Eiche', (x, BODEN + 0.014, z0 + 0.04), (x, BODEN + 0.014, z1 - 0.04), 0.05, 0.028, 0.006)
    h = haufen(kn, 'Kohle', x0 + 0.075, x1 - 0.075, z0 + 0.075, z1 - 0.075,
               lambda u, v: 0.50 + 0.09 * math.sin(math.pi * u) * math.sin(math.pi * v), 3, 3, unten=0.366)
    for i in range(10):
        x, zz = x0 + 0.1 + 0.36 * ((i % 4) + R.uniform(0.2, 0.8)) / 4, z0 + 0.09 + 0.2 * ((i // 4) + R.uniform(0.2, 0.8)) / 3
        brocken(kn, 'Brocken', (x, h(x, zz) + 0.026, zz), R.uniform(0.08, 0.13), R.uniform(0.055, 0.08))


# ---------------------------------------------------------------- C Haertetrog, Zange quer darueber
def teil_c():
    kn = 'Halle'
    x0, x1, z0, z1 = -1.95, -0.90, 0.72, 1.14
    for x in (-1.72, -1.13):
        balken(kn, 'Eiche', (x, BODEN + 0.063, z0 + 0.02), (x, BODEN + 0.063, z1 - 0.02), 0.17, 0.126, 0.02)
    u = [(z0 + 0.008, 0.80), (z0, 0.48), (z0 + 0.035, 0.44), (z1 - 0.035, 0.44), (z1, 0.48), (z1 - 0.008, 0.80),
         (z1 - 0.062, 0.80), (z1 - 0.062, 0.52), (z1 - 0.085, 0.50), (z0 + 0.085, 0.50), (z0 + 0.062, 0.52), (z0 + 0.062, 0.80)]
    poly = [(-y, -zz) for zz, y in u]
    if flaeche(poly) < 0:
        poly = poly[::-1]
    teil(kn, 'Eiche', 'extrude2d([%s],%s,%s) | rot(0,90,0)' % (','.join(tup(q) for q in poly), z(x0 + 0.055), z(x1 - 0.055)))
    for a, b in ((x0, x0 + 0.056), (x1 - 0.056, x1)):
        balken(kn, 'Eiche', ((a + b) / 2, 0.62, z0 + 0.006), ((a + b) / 2, 0.62, z1 - 0.006), b - a, 0.362, 0.014)
    for x in (-1.72, -1.13):
        quader(kn, 'Eisen', x - 0.022, x + 0.022, 0.70, 0.74, z0 - 0.006, z0 + 0.006)
        quader(kn, 'Eisen', x - 0.022, x + 0.022, 0.70, 0.74, z1 - 0.006, z1 + 0.006)
        quader(kn, 'Eisen', x - 0.022, x + 0.022, 0.434, 0.441, z0 + 0.03, z1 - 0.03)
    quader(kn, 'Wasser', x0 + 0.054, x1 - 0.054, 0.718, 0.732, z0 + 0.058, z1 - 0.058)
    # Zange liegt quer auf den Waenden (Oberkante 0,80): zwei Schenkel, die sich am Niet kreuzen
    y = 0.809
    niet = (-1.25, y, 0.98)
    for s in (-1, 1):
        griff = (-1.69, y, 0.98 + s * 0.052 - 0.16)
        maul = (-1.02, y, 0.98 - s * 0.012 + 0.10)
        stab(kn, 'Eisen', griff, (niet[0], y + s * 0.001, niet[2] + s * 0.004), 0.016, 0.018)
        mitte = (-1.13, y, niet[2] - s * 0.035 + 0.05)
        stab(kn, 'Eisen', (niet[0], y + s * 0.001, niet[2] - s * 0.004), mitte, 0.016, 0.022)
        stab(kn, 'Eisen', mitte, maul, 0.016, 0.018)
    teil(kn, 'Eisen', 'cyl(0.016,0.03,segs=8) | move' + tup(sc((niet[0], y + 0.001, niet[2]))))


# ---------------------------------------------------------------- D Zwei Leisten an der Essenfront
def teil_d():
    kn = 'Halle'
    leiste_z, leiste_y = -0.165, 1.03
    for a, b in ((-3.43, -2.87), (-2.44, -2.12)):   # links 40 cm oestlich: sonst schlaegt der Hammer an Platz 1 kleiner Figuren hindurch
        stab(kn, 'Eisen', (a, leiste_y, leiste_z), (b, leiste_y, leiste_z), 0.022, 0.014)
        for x in (a + 0.025, b - 0.025):
            quader(kn, 'Eisen', x - 0.012, x + 0.012, leiste_y - 0.014, leiste_y + 0.014, ESSE_FRONT_Z, leiste_z + 0.004)
    zz = leiste_z + 0.022
    for i, laenge in enumerate((0.50, 0.56, 0.45, 0.53)):
        x = -3.345 + i * 0.128
        oben = leiste_y + 0.016
        nietz = oben - laenge * 0.72
        for s in (-1, 1):
            stab(kn, 'Eisen', (x + s * 0.030, oben, zz + s * 0.002), (x - s * 0.006, nietz, zz + s * 0.002), 0.013, 0.014)
            stab(kn, 'Eisen', (x - s * 0.006, nietz, zz + s * 0.002), (x + s * 0.010, oben - laenge, zz + s * 0.002), 0.015, 0.018)
        stab(kn, 'Eisen', (x + 0.030, oben - 0.004, zz), (x + 0.030, oben + 0.008, leiste_z - 0.016), 0.010, 0.012)
        klotz(kn, 'Eisen', (x, nietz, zz), (0.020, 0.020, 0.018), dreh=(0, 0, 45))
    for x, rechen in ((-2.37, False), (-2.21, True)):
        stab(kn, 'Eisen', (x, leiste_y + 0.016, zz), (x, 0.40, zz), 0.016, 0.016)
        stab(kn, 'Eisen', (x, leiste_y + 0.014, zz), (x, leiste_y + 0.024, leiste_z - 0.016), 0.012, 0.012)
        if rechen:
            quader(kn, 'Eisen', x - 0.058, x + 0.058, 0.385, 0.45, zz - 0.010, zz + 0.006)
        else:
            stab(kn, 'Eisen', (x, 0.41, zz), (x - 0.075, 0.385, zz), 0.016, 0.016)


# ---------------------------------------------------------------- E Stabeisen am Wandgestell, Luppen am Boden
def teil_e():
    kn = 'Halle'
    for zz in (3.05, 4.10):
        balken(kn, 'Eiche', (1.90, BODEN, zz), (1.90, 1.87, zz), 0.10, 0.10, 0.014)
        for y in (0.68, 1.08, 1.48):
            stab(kn, 'Eiche', (1.86, y, zz), (1.50, y + 0.032, zz), 0.065, 0.065)

    def auflage(x, y):
        return y + 0.032 * (1.86 - x) / 0.36 + 0.0325 / math.cos(math.atan(0.032 / 0.36))

    for i, (za, zb) in enumerate(((2.79, 4.36), (2.92, 4.46), (2.77, 4.12), (2.86, 4.30))):
        x = 1.565 + i * 0.078 + R.uniform(-0.008, 0.008)
        y = auflage(x, 0.68) + 0.017
        stab(kn, 'Eisen', (x, y, za), (x + R.uniform(-0.02, 0.02), y + R.uniform(-0.002, 0.004), zb), 0.034, 0.036)
    for i, (za, zb) in enumerate(((2.82, 4.28), (2.94, 4.44), (2.76, 4.15), (2.88, 4.38), (2.96, 4.22))):
        x = 1.55 + i * 0.062
        hoch = R.uniform(0.052, 0.064)
        y = auflage(x, 1.08) + hoch / 2
        stab(kn, 'Eisen', (x, y, za), (x + R.uniform(-0.012, 0.012), y, zb), hoch, 0.014)
    for i, (za, zb) in enumerate(((2.90, 4.40), (2.78, 4.20), (3.00, 4.46))):
        x = 1.59 + i * 0.085
        y = auflage(x, 1.48) + 0.014
        stab(kn, 'Eisen', (x, y, za), (x + R.uniform(-0.015, 0.015), y, zb), 0.028, 0.028, rolle=45 * (i % 2))
    for x in (1.50, 1.74):
        balken(kn, 'Eiche', (x, BODEN + 0.028, 3.22), (x, BODEN + 0.028, 4.02), 0.08, 0.056, 0.010)
    for x, zz, k in ((1.62, 3.39, 0.29), (1.64, 3.66, 0.27), (1.61, 3.97, 0.31)):   # die dritte steckte 41 mm in der zweiten
        r = k / 2
        stufen = [(0.0, vieleck(7, r * 0.70, r * 0.66, 0.24)), (k * 0.24, vieleck(7, r, r * 0.92, 0.26, 0.4)),
                  (k * 0.48, vieleck(7, r * 0.84, r * 0.88, 0.30, 0.8)), (k * 0.64, vieleck(7, r * 0.40, r * 0.45, 0.35, 1.3))]
        loftteil(kn, 'Luppe', stufen, ' | move' + tup(sc((x, BODEN + 0.054, zz))))


# ---------------------------------------------------------------- F Werkbank: Haemmerleiste vorn, Alteisenkiste darunter
def teil_f():
    kn = 'Halle'
    x0, x1, y0, y1 = -1.22, -0.42, 1.088, 1.128
    z0 = BANK_Z - 0.068
    haemmer = ((-1.10, 0.17, 0.064, 0.50, 'vorschlag'), (-0.87, 0.13, 0.052, 0.36, 'setz'), (-0.64, 0.15, 0.040, 0.38, 'schrot'))
    e = 'box(%s,%s,%s) | move%s' % (z(x1 - x0), z(BANK_Z - z0), z(y1 - y0), tup(sc(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + BANK_Z) / 2))))
    for x, _, _, _, _ in haemmer:
        e += ' | cut(box(0.03,0.05,0.1) | move%s)' % tup(sc((x, (y0 + y1) / 2, z0 + 0.02)))
    teil(kn, 'Eiche', e)
    for x, kopf, dick, stiel, art in haemmer:
        hz = z0 + 0.024
        yk = y1 + dick / 2
        if art == 'vorschlag':
            balken(kn, 'Eisen', (x - kopf / 2, yk, hz), (x + kopf / 2, yk, hz), dick, dick, 0.012)
        elif art == 'setz':
            balken(kn, 'Eisen', (x - kopf / 2, yk, hz), (x + kopf * 0.12, yk, hz), dick, dick, 0.008)
            balken(kn, 'Eisen', (x + kopf * 0.12, yk, hz), (x + kopf / 2, yk, hz), dick * 0.66, dick * 0.66, 0.006)
        else:
            balken(kn, 'Eisen', (x - kopf / 2, yk, hz), (x + kopf * 0.05, yk, hz), dick, dick, 0.008)
            keil = [(-dick / 2, -dick / 2), (dick / 2, -dick / 2), (dick / 2, dick / 2), (-dick / 2, dick / 2)]
            schneide = [(-0.003, -dick / 2), (0.003, -dick / 2), (0.003, dick / 2), (-0.003, dick / 2)]
            loftteil(kn, 'Eisen', [(0, keil), (kopf * 0.42, schneide)], ' | rot(0,90,0) | move' + tup(sc((x + kopf * 0.05, yk, hz))))
        balken(kn, 'Eiche', (x, y1 + dick * 0.8, hz), (x + R.uniform(-0.012, 0.012), y1 - stiel, hz + R.uniform(-0.004, 0.004)), 0.022, 0.026, 0.006)
    kx0, kx1, kz0, kz1 = -1.02, -0.42, 4.22, 4.58
    quader(kn, 'Dielen', kx0 + 0.005, kx1 - 0.005, BODEN, BODEN + 0.022, kz0 + 0.005, kz1 - 0.005)
    for a, b in ((kz0, kz0 + 0.024), (kz1 - 0.024, kz1)):
        quader(kn, 'Dielen', kx0, kx1, BODEN + 0.022, 0.56, a, b)
    for a, b in ((kx0, kx0 + 0.024), (kx1 - 0.024, kx1)):
        quader(kn, 'Dielen', a, b, BODEN + 0.022, 0.55, kz0 + 0.024, kz1 - 0.024)
    # Abfallstuecke liegen waagrecht uebereinander: jedes auf dem Kistenboden oder auf dem, was es kreuzt
    liegt = []
    for i in range(10):
        laenge, w = R.uniform(0.14, 0.28), R.uniform(0, math.pi)
        x, zz = R.uniform(-0.86, -0.58), R.uniform(4.34, 4.46)
        ende = lambda f: (min(max(x + f * math.cos(w) * laenge / 2, -0.985), -0.455), min(max(zz + f * math.sin(w) * laenge / 2, 4.262), 4.538))
        p, q = ende(-1), ende(1)
        hoch, breit = R.uniform(0.016, 0.028), R.uniform(0.022, 0.040)
        stuetze = max([oben for a, c, b2, oben in liegt if abstand_strecken(p, q, a, c) < (breit + b2) / 2 - 0.004] + [BODEN + 0.022])
        liegt.append((p, q, breit, stuetze + hoch))
        stab(kn, 'Eisen', (p[0], stuetze + hoch / 2, p[1]), (q[0], stuetze + hoch / 2, q[1]), hoch, breit)


# ---------------------------------------------------------------- G Wandbrett fuer den Nagelkasten
def teil_g():
    kn = 'Halle'
    balken(kn, 'Dielen', (0.05, 1.015, 4.54), (0.81, 1.015, 4.54), 0.315, 0.03, 0.006)
    for x in (0.17, 0.69):
        quader(kn, 'Eiche', x - 0.028, x + 0.028, 0.76, 1.00, 4.645, 4.70)
        quader(kn, 'Eiche', x - 0.022, x + 0.022, 0.955, 1.00, 4.43, 4.645)
        stab(kn, 'Eiche', (x, 0.80, 4.66), (x, 0.965, 4.47), 0.034, 0.038)


# ---------------------------------------------------------------- H Klingenbord an der Ostwand des Fluegels
def teil_h():
    kn = 'Fluegel'
    balken(kn, 'Eiche', (6.945, 1.4375, 0.70), (6.945, 1.4375, 1.74), 0.21, 0.035, 0.006)
    for zz in (0.86, 1.58):
        dreieck = [(6.90, 1.42), (7.05, 1.25), (7.05, 1.42)]
        if flaeche(dreieck) < 0:
            dreieck = dreieck[::-1]
        teil(kn, 'Eiche', 'extrude2d([%s],%s,%s) | rot(90,0,0)' % (','.join(tup(q) for q in dreieck), z(zz - 0.028), z(zz + 0.028)))
    balken(kn, 'Eiche', (7.0175, 1.7225, 0.74), (7.0175, 1.7225, 1.70), 0.065, 0.045, 0.008)
    neigung = 13.0
    tn = math.radians(neigung)
    # Zwei lange Klingen lehnen schraeg in der Wandebene (Grad, + = oben zur Strasse): die beiden aeusseren, so kreuzen sie keine Nachbarin
    schraeg = {0: -12, 6: 15}
    # Je Klinge eine Form (M Hiebmesser, D Dolch, K kurzes Messer) und die Seite der Schneide, damit es nicht wie ein Lattenzaun wirkt
    for i, (art, seite) in enumerate((('M', 1), ('D', 1), ('K', 1), ('M', -1), ('D', 1), ('K', 1), ('M', -1))):
        zz = 0.82 + i * 0.125 + R.uniform(-0.008, 0.008)
        quer = schraeg.get(i, 0)
        s = (1.745 - 1.455 + 0.004 * math.sin(tn)) / (math.cos(tn) * math.cos(math.radians(quer)))    # bis zur Leiste
        fuss_x = 6.985 - 0.004 * math.cos(tn) - s * math.sin(tn)
        zug_l = R.uniform(0.33, 0.42)
        laenge = {'M': zug_l + 0.10, 'D': zug_l + 0.14, 'K': 0.30 + (zug_l - 0.33) * 0.4}[art]
        b = R.uniform(0.020, 0.026)
        a, t = 0.085, 0.0065                # schmale Angel unten (Laenge, halbe Breite): daran erkennt man eine Klinge ohne Griff
        if art == 'M':                      # nach vorn breiter, mit Bauch an der Schneide und hochgezogener Spitze
            v = [(0.75, -0.8), (1.0, -1.0), (0.9, 1.0), (0.72, 1.35)]
        elif art == 'D':                    # schlank, zweischneidig
            v = [(0.82, -0.6), (1.0, 0.0), (0.82, 0.6)]
        else:                               # kurz, gerader Ruecken
            v = [(0.86, -0.9), (1.0, -0.75), (0.8, 0.75)]
        breite0 = {'M': 0.8, 'D': 0.9, 'K': 0.95}[art]
        umriss = [(0.0, -t), (a, -t), (a + 0.004, -b * breite0)] + [(laenge * l, b * q) for l, q in v] + [(a + 0.004, b * breite0), (a, t), (0.0, t)]
        umriss = [(u, q * seite) for u, q in umriss]
        if flaeche(umriss) < 0:
            umriss = umriss[::-1]
        teile[teil(kn, 'Klinge', 'extrude2d([%s],-0.004,0.004) | rot(0,-90,0) | rot(0,%s,0)%s | move%s' % (
            ','.join(tup(q) for q in umriss), z(neigung), drehung((quer, 0, 0)), tup(sc((fuss_x, 1.455, zz)))))]['schneide'] = seite
    for zz, w in ((0.883, 14), (1.133, -9), (1.383, 6)):   # Hammerkoepfe zwischen den Angeln, damit man diese sieht
        a, b = (6.884, 1.4785, zz - 0.055), (6.884, 1.4785, zz + 0.055)
        dx = math.sin(math.radians(w)) * 0.055
        balken(kn, 'Eisen', (a[0] - dx, a[1], a[2]), (b[0] + dx, b[1], b[2]), 0.046, 0.047, 0.010)


# ---------------------------------------------------------------- I Eisenschienen um das Karrenrad (das Holzrad selbst kommt in Blender dazu)
def teil_i():
    kn = 'Fluegel'
    ab_in_die_lage = ' | rot(0,%s,0) | move%s' % (z(RAD_NEIGUNG), tup(sc(RAD_MITTE)))
    for k in range(8):
        winkel = [math.radians(k * 45 + w) for w in (0.7, 15, 30, 44.3)]
        umriss = [(0.45 * math.sin(a), 0.45 * math.cos(a)) for a in winkel] + [(0.419 * math.sin(a), 0.419 * math.cos(a)) for a in winkel[::-1]]
        poly = [(-y, -zz) for y, zz in umriss]
        if flaeche(poly) < 0:
            poly = poly[::-1]
        teil(kn, 'Eisen', 'extrude2d([%s],-0.046,0.046) | rot(0,90,0)%s' % (','.join(tup(q) for q in poly), ab_in_die_lage), reif=True)
        for w, x in ((11, -0.018), (34, 0.018)):
            a = k * 45 + w
            r = 0.453
            teil(kn, 'Eisen', 'cone(0.014,0,0.008,segs=3) | rot(%s,0,0) | move%s%s' % (
                z(90 - a), tup(sc((x, r * math.sin(math.radians(a)), r * math.cos(math.radians(a))))), ab_in_die_lage))


# ---------------------------------------------------------------- J Zwei Hornlaternen
def laterne(kn, ort, haken_y):
    """ort = Mitte der Unterkante; haken_y = wo die Stange oben haengt."""
    x, y, zz = ort
    b = 0.078                                    # Scheibenabstand: gegenueberliegende Scheiben unter 16 cm, sonst zaehlt das Spiel sie nicht zur Laterne
    quader(kn, 'Eisen', x - b - 0.008, x + b + 0.008, y, y + 0.016, zz - b - 0.008, zz + b + 0.008)
    for sx in (-1, 1):
        for sz in (-1, 1):
            quader(kn, 'Eisen', x + sx * b - 0.007, x + sx * b + 0.007, y + 0.016, y + 0.246, zz + sz * b - 0.007, zz + sz * b + 0.007)
    quader(kn, 'Eisen', x - b - 0.008, x + b + 0.008, y + 0.246, y + 0.262, zz - b - 0.008, zz + b + 0.008)
    teil(kn, 'Eisen', 'cone(0.13,0.02,0.085,segs=4) | rot(0,0,45) | move' + tup(sc((x, y + 0.262 + 0.0425, zz))))
    stab(kn, 'Eisen', (x, y + 0.34, zz), (x, haken_y, zz), 0.012, 0.012)
    stab(kn, 'Eisen', (x - 0.03, y + 0.36, zz), (x + 0.03, y + 0.36, zz), 0.010, 0.014)


def teil_j():
    laterne('Fluegel', LATERNEN[1][1], 2.43)
    quader('Fluegel', 'Eisen', 6.825, 7.05, 2.43, 2.455, 2.047, 2.073)
    stab('Fluegel', 'Eisen', (7.045, 2.30, 2.06), (6.93, 2.432, 2.06), 0.016, 0.016)
    laterne('Halle', LATERNEN[0][1], 3.5995)
    quader('Halle', 'Eisen', -0.54, -0.48, 3.585, 3.5995, LATERNEN[0][1][2] - 0.03, LATERNEN[0][1][2] + 0.03)


# ---------------------------------------------------------------- M Gestelle und Zug fuer den Blasebalg (Balg selbst kommt in Blender dazu)
def bock(kn, x, z0, z1, oben):
    """Stuetzbock: zwei leicht gespreizte Beine und ein Querholz, auf dem der Balg liegt."""
    balken(kn, 'Eiche', (x, oben - 0.022, z0), (x, oben - 0.022, z1), 0.065, 0.044, 0.008)
    for zz, s in ((z0 + 0.045, -1), (z1 - 0.045, 1)):
        stab(kn, 'Eiche', (x, BODEN, zz + s * 0.02), (x, oben - 0.044, zz - s * 0.008), 0.055, 0.050)
    stab(kn, 'Eiche', (x, BODEN + 0.14, z0 + 0.045), (x, BODEN + 0.14, z1 - 0.045), 0.035, 0.030)


def zug(kn, pfosten_x, pfosten_z, hebel_a, kette_xz, balg_oben):
    """Pfosten mit Gabel, Schwengel zum Arbeiter und Zugstange zum Balg; Riemen und Griff haengen als eigene Netze darunter (teil_griff)."""
    # 4 cm hoeher als zuvor (sonst steckt das Ende im Handruecken der Orks), 1 cm zur Strasse (sonst streifen Schwengel und Schlaufe den Essenstein)
    ende = (GRIFF[0] - 0.035, 1.975, GRIFF[1] + 0.01)
    richtung = (ende[0] - hebel_a[0], ende[2] - hebel_a[2])
    lg = math.hypot(*richtung)
    nx, nz = -richtung[1] / lg, richtung[0] / lg
    am_pfosten = ((pfosten_x - hebel_a[0]) * richtung[0] + (pfosten_z - hebel_a[2]) * richtung[1]) / (lg * lg)
    dreh_y = hebel_a[1] + (ende[1] - hebel_a[1]) * am_pfosten          # Mitte des Schwengels ueber dem Pfosten
    balken(kn, 'Eiche', (pfosten_x, BODEN, pfosten_z), (pfosten_x, dreh_y - 0.03, pfosten_z), 0.08, 0.08, 0.012)
    for s in (-1, 1):
        a = (pfosten_x + s * nx * 0.035, dreh_y - 0.05, pfosten_z + s * nz * 0.035)
        stab(kn, 'Eiche', a, (a[0], dreh_y + 0.06, a[2]), 0.02, 0.05)
    balken(kn, 'Eiche', hebel_a, ende, 0.05, 0.06, 0.012)
    # Lederschlaufe um den Schwengel, an der der Riemen haengt
    anteil = (GRIFF[0] - hebel_a[0]) / (ende[0] - hebel_a[0])
    mitte = [hebel_a[i] + (ende[i] - hebel_a[i]) * anteil for i in range(3)]
    ein = [(ende[i] - hebel_a[i]) * 0.018 / math.dist(hebel_a, ende) for i in range(3)]
    teile[stab(kn, 'Leder', [mitte[i] - ein[i] for i in range(3)], [mitte[i] + ein[i] for i in range(3)], 0.068, 0.058)]['ton'] = 2  # helles Leder: hebt sich vom dunklen Eichengriff ab
    stab(kn, 'Eisen', (pfosten_x + nx * 0.062, dreh_y, pfosten_z + nz * 0.062), (pfosten_x - nx * 0.062, dreh_y, pfosten_z - nz * 0.062), 0.016, 0.016)
    kx, kz = kette_xz
    s = ((kx - hebel_a[0]) * richtung[0] + (kz - hebel_a[2]) * richtung[1]) / (lg * lg)
    ky = hebel_a[1] + (ende[1] - hebel_a[1]) * s - 0.03
    stab(kn, 'Eisen', (kx, balg_oben - 0.004, kz), (kx, ky + 0.004, kz), 0.012, 0.012)
    quader(kn, 'Eisen', kx - 0.022, kx + 0.022, balg_oben - 0.006, balg_oben + 0.006, kz - 0.022, kz + 0.022)


def teil_griff():
    """Holzgriff (wo die rechte Hand greift) und der Lederriemen, an dem er unter dem Schwengel haengt, fuer beide Balge dieselben. Der Riemen
    haengt im Modell senkrecht unter RIEMEN; das Spiel kippt ihn um diesen Punkt und rueckt den Griff (je Volk und Geschlecht der Figur)."""
    gx, gz = GRIFF
    teil('Griff', 'Eiche', 'cyl(0.019,0.31,segs=8) | move' + tup(sc((gx, GRIFF_OBEN - 0.155, gz))))
    teil('Griff', 'Eiche', 'cyl(0.025,0.022,segs=8) | move' + tup(sc((gx, GRIFF_OBEN - 0.319, gz))))
    teile[quader('Riemen', 'Leder', gx - 0.014, gx + 0.014, GRIFF_OBEN - 0.01, RIEMEN[1], gz - 0.0035, gz + 0.0035)]['ton'] = 2


def teil_m():
    for x in (-1.53, -1.13):
        bock('BalgKlein', x, -0.66, -0.34, 0.90)
    zug('BalgKlein', -0.95, -0.50, (-0.84, 1.945, -0.50), (-1.12, -0.50), BALG_OBEN_KLEIN)
    for x in (-1.45, -0.74):
        bock('BalgGross', x, -1.765, -1.215, 0.70)
    zug('BalgGross', -0.47, -1.49, (-0.38, 1.985, -1.564), (-0.80, -1.22), BALG_OBEN_GROSS)


# ---------------------------------------------------------------- N Drei Lederschuerzen an Holzzapfen
def blatt(kn, punkte, dicke, ton):
    """Lederstueck als Flaeche durch die Punktreihen (unten nach oben); ton = Lederfarbe im Sammelbild (0 dunkel, 1 mittel, 2 hell)."""
    name = teil(kn, 'Leder', 'sheet([%s],t=%s)' % (','.join('[%s]' % ','.join(tup(sc(q)) for q in reihe) for reihe in punkte), z(dicke)))
    teile[name]['ton'] = ton


def band(kn, a, b, dick, breit, ton):
    teile[stab(kn, 'Leder', a, b, dick, breit)]['ton'] = ton


def teil_n():
    """Drei verschiedene Schuerzen: eine lange dunkle und eine kuerzere mit Flicken (beide mit Latz), eine kurze helle Hueftschuerze."""
    kn = 'Schuerzen'
    balken(kn, 'Eiche', (1.93, 2.17, -1.46), (1.93, 2.17, -0.14), 0.04, 0.06, 0.008)
    schnitte = ((-1.25, 0, (1.20, 1.42, 1.72, 1.86, 2.02), (0.215, 0.205, 0.165, 0.115, 0.095)),
                (-0.80, 1, (1.38, 1.56, 1.74, 1.87, 2.02), (0.180, 0.170, 0.140, 0.095, 0.080)),
                (-0.35, 2, (1.40, 1.53, 1.66, 1.78), (0.180, 0.172, 0.155, 0.150)))
    for i, (mz, ton, hoehen, breiten) in enumerate(schnitte):
        stab(kn, 'Eiche', (1.915, 2.17, mz), (1.855, 2.182, mz), 0.024, 0.022)
        reihen = []
        for j, (y, b) in enumerate(zip(hoehen, breiten)):
            reihe = []
            for k in range(5):
                u = k / 4 * 2 - 1
                falte = (0.030, 0.026, 0.008, 0.012, 0.004)[j] * (1 - math.cos((u + (i * 0.3)) * math.pi * 1.6)) / 2
                schief = (0.012, 0.006, 0, 0, 0)[j] * math.sin(i * 2.1 + k)
                reihe.append((1.922 - falte - 0.012 * (j < 2), y + schief, mz + u * b + R.uniform(-0.006, 0.006)))
            reihen.append(reihe)
        blatt(kn, reihen, 0.006, ton)
        if i == 1:                          # aufgenaehter Flicken, liegt auf den Falten
            def auf(s, t):                  # Punkt auf dem Blatt zwischen Reihe 1 und 2 (t) und zwischen Spalte 2 und 4 (s), knapp davor
                p = [[reihen[1 + r][k] for k in (2, 3, 4)] for r in (0, 1)]
                m = int(min(s * 2, 1.999))
                f = s * 2 - m
                unten, oben = ([p[r][m][c] * (1 - f) + p[r][m + 1][c] * f for c in range(3)] for r in (0, 1))
                return (unten[0] * (1 - t) + oben[0] * t - 0.0075, unten[1] * (1 - t) + oben[1] * t, unten[2] * (1 - t) + oben[2] * t)
            blatt(kn, [[auf(0.06, 0.12), auf(0.62, 0.10)], [auf(0.08, 0.66), auf(0.60, 0.70)]], 0.004, 2)
        if i < 2:                           # Latzschuerze: Nackenband ueber den Zapfen, Bindebaender haengen seitlich
            for s in (-1, 1):
                band(kn, (1.918, 2.012, mz + s * breiten[-1] * 0.9), (1.872, 2.196, mz + s * 0.008), 0.006, 0.026, ton)
            for s, k in ((-1, 0), (1, 4)):
                rand = reihen[2][k]                                    # Seitenrand des Blatts auf Huefthoehe
                band(kn, (rand[0] - 0.005, rand[1] + 0.004, rand[2]), (rand[0] - 0.012, 1.50 + 0.04 * s, rand[2] + s * 0.03), 0.007, 0.024, ton)
        else:                               # Hueftschuerze: Bund, und an den zwei Bindebaendern haengt sie ueber dem Zapfen
            a, b = reihen[-1][0], reihen[-1][4]
            band(kn, (a[0] - 0.006, a[1], a[2] - 0.012), (b[0] - 0.006, b[1], b[2] + 0.012), 0.030, 0.010, ton)
            for s, k in ((-1, 0), (1, 4)):
                ecke = reihen[-1][k]
                band(kn, (ecke[0] - 0.006, ecke[1], ecke[2]), (1.870, 2.196, mz + s * 0.008), 0.006, 0.018, ton)


def teil_a_dazu():
    """Noch 23 Brocken auf dem Haufen im Verschlag, damit er nach Holzkohle aussieht statt nach einer dunklen Decke. Eigener Zufall."""
    zufall, h = random.Random(40), KOHLE_HOEHE[0]
    for i in range(23):
        u, v = (i % 5 + zufall.uniform(0.15, 0.85)) / 5, (i // 5 + zufall.uniform(0.15, 0.85)) / 5
        x, zz = KISTE[0] + 0.04 + 0.92 * u, KISTE[2] + 0.02 + 0.85 * v
        laenge, dick = zufall.uniform(0.12, 0.18), zufall.uniform(0.08, 0.11)
        gier, nick = zufall.uniform(0, 180), zufall.uniform(-35, 35)
        x, zz = in_der_kiste(x, zz, laenge, dick, gier, nick)
        brocken('Halle', 'Brocken', (x, h(x, zz) + zufall.uniform(0.015, 0.04), zz), laenge, dick, gier, nick, ecken=4, zufall=zufall)


def teil_naegel():
    """Zehn geschmiedete Naegel obenauf in den drei Faechern (das ausgeduennte Sortierbord hat seine verloren): Vierkant zur Spitze, breiter Kopf."""
    laenge = 0.115
    for x, zz, w, oben in ((0.226, 4.458, 9, 0), (0.234, 4.515, -16, 0), (0.224, 4.568, 14, 0), (0.229, 4.512, 66, 1),
                           (0.428, 4.462, -11, 0), (0.434, 4.540, 24, 0), (0.427, 4.505, -60, 1),
                           (0.632, 4.452, 17, 0), (0.627, 4.515, -27, 0), (0.636, 4.566, 5, 0)):
        dx, dz = math.cos(math.radians(w)) * laenge / 2, math.sin(math.radians(w)) * laenge / 2
        kopf = (x - dx, NAGEL_AUF + 0.0122 + oben * 0.012, zz - dz)        # liegt auf Kopfrand und Spitze
        spitze = (x + dx, NAGEL_AUF + 0.0022 + oben * 0.012, zz + dz)
        lang, s = lage(kopf, spitze)
        schaft = [(-lang / 2, 0.0065), (lang / 2, 0.0018)]
        teil('Halle', 'Nagel', 'loft([%s]) | rot(0,90,0)%s' % (','.join('(%s,[%s])' % (z(h), ','.join(tup(q) for q in ((-d, -d), (d, -d), (d, d), (-d, d))))
                                                                        for h, d in schaft), s))
        teil('Halle', 'Nagel', 'box(0.008,0.024,0.024) | move%s%s' % (tup((-lang / 2, 0, 0)), s))


def main():
    sculta, aus = sys.argv[1], Path(sys.argv[2])
    # Spaeter Ergaenztes steht am Ende, damit die uebrigen Formen (gemeinsamer Zufall) gleich bleiben
    for bauen in (teil_a, teil_b, teil_c, teil_d, teil_e, teil_f, teil_g, teil_h, teil_i, teil_j, teil_m, teil_n, teil_a_dazu, teil_naegel, teil_griff):
        bauen()
    skript = aus / 'ausstattung.sculta'
    skript.write_text('\n'.join(zeilen) + '\n', encoding='utf-8')
    erg = subprocess.run([sculta, 'eval', '--dialect', 'pipe', '--scene', '--json', '--out', str(aus / 'ausstattung_roh.glb'), str(skript)],
                         capture_output=True, text=True, encoding='utf-8')
    (aus / 'sculta.json').write_text(erg.stdout, encoding='utf-8')
    daten = json.loads(erg.stdout or '{}')
    print('sculta', erg.returncode, daten.get('ok'), 'Teile', len(teile), erg.stderr[-2000:])
    if erg.returncode:
        print(erg.stdout[-3000:])
        sys.exit(erg.returncode)
    offen = [n for n, p in daten['parts'].items() if not p['watertight']]
    print('Dreiecke', sum(p['tris'] for p in daten['parts'].values()), 'nicht wasserdicht', offen)
    info = {'teile': teile, 'rad': [RAD_MITTE, RAD_NEIGUNG], 'balg': BALG, 'laternen': LATERNEN, 'drehpunkt': {'Riemen': RIEMEN}}
    (aus / 'teile.json').write_text(json.dumps(info), encoding='utf-8')


if __name__ == '__main__':
    main()
