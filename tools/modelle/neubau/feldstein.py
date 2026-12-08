"""Feldsteinsockel (Haeuser-Plan Schritt 2, Nutzer 06.12.2026: „der Steinsockel ganz unten am Boden ... mit echter Form und Struktur durch
die Steine“, Vorbild Tripo-Fuellhaus, nachgebaut mit eigener Geometrie).

Baustein fuer die Bauskripte der Haeuserzeilen (`zeile_module.geschoss`): legt vor eine Wand, die bis zum Boden reicht, zwei unregelmaessige
Lagen Feldsteine. Jeder Stein ist ein flacher Buckel aus 12 Randpunkten und einem Mittelpunkt (12 Dreiecke): der Rand liegt kaum vor der
Fugenflaeche, die Mitte woelbt sich 3 bis 8 cm vor die Wand. Zwischen den Steinen bleibt eine Fuge, in der die Fugenflaeche (die
vorhandene Bruchsteinflaeche, vom Aufrufer gebaut) zurueckgesetzt zu sehen ist. Die Oberkante der oberen Lage schwankt um wenige
Zentimeter. An den Luecken (Tueren) endet jede Lage buendig an der Oeffnung. Die UV liegen im Bruchsteinband der Ebene des Satzes
(`BAENDER_AUSSEN["bruchstein"]`), im gleichen Massstab wie die flache Flaeche (Band = 0,4 m hoch, 4 m breit), je Stein an anderer Stelle.

Der Zufall ist eigen (nicht `teil.zufall`), damit die uebrigen Flaechen des Hauses unveraendert bleiben.
"""
import math
import random

LAGE_BAND = 0.4          # natuerliche Hoehe des Bruchsteinbands in Metern (wie zeile_module.BANDLAGE)
FUGE = 0.02              # Abstand zwischen zwei Steinen
RAND_RAUS = (0.030, 0.042)     # Hoehe des Steinrandes ueber der Wand (m)
MITTE_RAUS = (0.055, 0.080)    # Wolbung in der Steinmitte: 3 bis 8 cm vor der Wand (Fugenflaeche bei 0,025)
BREITE = (0.34, 0.62)


def _teilen(a, e, rnd, versatz):
    """Zerlegt die Strecke a..e in Steinbreiten (die letzte passt sich an, kein Rest unter 0,2 m)."""
    stuecke, s = [], a
    erst = versatz
    while e - s > 1e-3:
        w = rnd.uniform(*BREITE) * (erst if erst else 1.0)
        erst = 0.0
        if e - s - w < 0.2: w = e - s
        stuecke.append((s, s + w)); s += w
    return stuecke


def _stein(teil, ebene, stoff, s0, s1, t0, t1, band, rnd):
    """Ein Feldstein: 12 Randpunkte (abgerundetes Rechteck, leicht verschoben) und eine gewoelbte Mitte, 12 Dreiecke."""
    v0, v1, m = band
    g = FUGE / 2
    s0, s1, t0, t1 = s0 + g, s1 - g, t0 + g, t1 - g
    w, h = s1 - s0, t1 - t0
    if w < 0.06 or h < 0.06: return
    sm, tm = (s0 + s1) / 2, (t0 + t1) / 2
    # Rand: 12 Punkte auf einem abgerundeten Rechteck (Superellipse, Exponent 3,2), je Punkt Radius und Winkel leicht verschoben
    rand, EXP = [], 3.2
    for k in range(12):
        w_ = 2 * math.pi * k / 12 + (rnd.uniform(-0.12, 0.12) if k % 3 else 0.0)
        c, sn = math.cos(w_), math.sin(w_)
        f = rnd.uniform(0.93, 1.0)
        rand.append((sm + (w / 2) * f * math.copysign(abs(c) ** (2 / EXP), c), tm + (h / 2) * f * math.copysign(abs(sn) ** (2 / EXP), sn)))
    kern = (sm + rnd.uniform(-0.03, 0.03), tm + rnd.uniform(-0.02, 0.02))
    r_mitte = rnd.uniform(*MITTE_RAUS)
    r_rand = [rnd.uniform(*RAND_RAUS) for _ in rand]
    # UV: je Stein ein anderer Ausschnitt des Bands (u frei, v innerhalb des Bands, Massstab wie lagenflaeche: v faellt mit der Hoehe)
    anteil = (t1 - t0) / LAGE_BAND * (v1 - v0)
    rv = 0.004
    vu = v1 - rv - rnd.uniform(0.0, max(0.0, (v1 - v0) - anteil - 2 * rv))      # v am Fuss des Steins
    u_saat = rnd.uniform(0.0, 4.0)
    uv_ = lambda s, t: (u_saat + (s - s0) / m, vu - (t - t0) / LAGE_BAND * (v1 - v0))
    mitte = (ebene.p(kern[0], kern[1], r_mitte), uv_(*kern))
    ecken = [(ebene.p(p[0], p[1], r), uv_(*p)) for p, r in zip(rand, r_rand)]
    n = len(ecken)
    for i in range(n):
        a, b = ecken[i], ecken[(i + 1) % n]
        teil.vieleck(stoff, [mitte[0], a[0], b[0]], [mitte[1], a[1], b[1]], weg_von=ebene.innen, glatt=True)


def feldsteine(teil, ebene, b, z_unten, z_oben, loecher, band, saat, stoff="Bruchstein"):
    """Zwei Lagen Feldsteine vor der Wand von s = 0 bis b, Hoehe z_unten bis z_oben, ausgespart an `loecher` (s0, s1, t0, t1).
    Gibt die Zahl der Steine zurueck."""
    rnd = random.Random(saat)
    luecken = sorted((l[0], l[1]) for l in loecher if l[2] < z_oben)
    strecken, s = [], 0.0
    for a, e in luecken:
        if a > s: strecken.append((s, a))
        s = max(s, e)
    if s < b: strecken.append((s, b))
    hoehe = z_oben - z_unten
    z_mitte = z_unten + hoehe * rnd.uniform(0.47, 0.53)
    zahl = 0
    for lage, (t0, t1) in enumerate(((z_unten, z_mitte), (z_mitte, z_oben))):
        for a, e in strecken:
            if e - a < 0.12: continue
            for s0, s1 in _teilen(a, e, rnd, 0.55 if lage else 0.0):
                # Oberkante der oberen Lage unruhig: bis zu 5 cm unter z_oben, Fugen zur unteren Lage laufen wellig
                oben = t1 - (rnd.uniform(0.005, 0.05) if lage else 0.0)
                unten = t0 + (rnd.uniform(-0.012, 0.012) if lage else 0.0)
                _stein(teil, ebene, stoff, s0, s1, unten, oben, band, rnd)
                zahl += 1
    return zahl
