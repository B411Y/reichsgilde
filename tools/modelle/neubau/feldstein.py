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
FUGE = 0.03              # Abstand zwischen zwei Steinen (im Mittel; die unregelmaessigen Umrisse machen die Fuge mal breiter, mal schmaler)
RAND_RAUS = (0.025, 0.045)     # Hoehe des Steinrandes ueber der Wand (m); die Fugenflaeche liegt bei 0,025
MITTE_RAUS = (0.08, 0.15)      # Buckel in der Steinmitte: 8 bis 15 cm vor der Wand, je Stein anders
FLACH_ANTEIL = 0.3             # so viele Steine bleiben flacher (6 bis 9 cm)
BREITE = (0.42, 0.78)
ECKE_UEBER = 0.07              # Ecksteine ragen so weit ueber das Wandende (decken die Hausecke)
N_AUSSEN = 7                   # Randpunkte je Stein; dazu ein innerer Ring aus 7 Punkten und die Mitte: 7 + 14 = 21 Dreiecke


def _teilen(a, e, rnd, versatz):
    """Zerlegt die Strecke a..e in Steinbreiten (die letzte passt sich an, kein Rest unter 0,3 m)."""
    stuecke, s = [], a
    erst = versatz
    while e - s > 1e-3:
        w = rnd.uniform(*BREITE) * (erst if erst else 1.0)
        erst = 0.0
        if e - s - w < 0.3: w = e - s
        stuecke.append((s, s + w)); s += w
    return stuecke


def _stein(teil, ebene, stoff, s0, s1, t0, t1, band, rnd, bis_links=False, bis_rechts=False, ueber=ECKE_UEBER):
    """Ein unfoermiger Feldstein: 7 Randpunkte auf einem unregelmaessigen, verkippten Umriss, ein innerer Ring und eine Mitte, die 8 bis 15 cm
    vor der Wand liegt (Kissen); Neigung quer ueber den Stein, 21 Dreiecke. `bis_*`: Stein reicht ueber das Wandende (Eckstein)."""
    v0, v1, m = band
    g = FUGE / 2
    s0 = s0 - ueber if bis_links else s0 + g
    s1 = s1 + ueber if bis_rechts else s1 - g
    t0, t1 = t0 + g, t1 - g
    w, h = s1 - s0, t1 - t0
    if w < 0.1 or h < 0.08: return
    sm, tm = (s0 + s1) / 2 + rnd.uniform(-0.03, 0.03), (t0 + t1) / 2 + rnd.uniform(-0.02, 0.02)
    exp = rnd.uniform(2.3, 3.6)
    phase = rnd.uniform(0.0, 2 * math.pi)
    punkte = []
    for k in range(N_AUSSEN):
        wk = phase + 2 * math.pi * (k + rnd.uniform(-0.2, 0.2)) / N_AUSSEN
        c, sn = math.cos(wk), math.sin(wk)
        f = rnd.uniform(0.86, 1.0)
        # Superellipse, danach auf das Rechteck gedehnt: Ecken bleiben rund, Kanten sind nie gerade
        x = math.copysign(abs(c) ** (2 / exp), c) * 1.08
        y = math.copysign(abs(sn) ** (2 / exp), sn) * 1.08
        # nie ueber das Rechteck hinaus (die verschobene Mitte darf den Stein nicht ueber das Wandende schieben: Parzellenrahmen der Pruefung)
        punkte.append((max(s0, min(s1, sm + max(-1.0, min(1.0, x)) * f * w / 2)), max(t0, min(t1, tm + max(-1.0, min(1.0, y)) * f * h / 2))))
    ds, dt = rnd.uniform(-0.10, 0.10), rnd.uniform(-0.08, 0.08)         # Kippung: Tiefe aendert sich quer ueber den Stein
    tief = rnd.uniform(*MITTE_RAUS) if rnd.random() > FLACH_ANTEIL else rnd.uniform(0.06, 0.09)
    rand_r = rnd.uniform(*RAND_RAUS)
    kern = (sm + rnd.uniform(-0.06, 0.06) * w, tm + rnd.uniform(-0.12, 0.12) * h)
    def raus(p, f_):
        return max(0.022, f_ + ds * (p[0] - sm) + dt * (p[1] - tm))
    aussen = [(p, raus(p, rand_r + rnd.uniform(-0.006, 0.01))) for p in punkte]
    innen = []
    for p in punkte:
        q = (kern[0] + (p[0] - kern[0]) * 0.55 + rnd.uniform(-0.015, 0.015), kern[1] + (p[1] - kern[1]) * 0.55 + rnd.uniform(-0.01, 0.01))
        innen.append((q, raus(q, tief * rnd.uniform(0.82, 1.0))))
    mitte = (kern, raus(kern, tief * rnd.uniform(0.95, 1.1)))
    # UV: je Stein ein anderer Ausschnitt des Bands (u frei, v innerhalb des Bands, Massstab wie lagenflaeche: v faellt mit der Hoehe)
    anteil = (t1 - t0) / LAGE_BAND * (v1 - v0)
    rv = 0.004
    vu = v1 - rv - rnd.uniform(0.0, max(0.0, (v1 - v0) - anteil - 2 * rv))      # v am Fuss des Steins
    u_saat = rnd.uniform(0.0, 4.0)
    def knoten(pr):
        (s, t), r = pr
        u = u_saat + (s - s0) / m
        v = max(v0 + rv, min(v1 - rv, vu - (t - t0) / LAGE_BAND * (v1 - v0)))
        return ebene.p(s, t, r), (u, v)
    A = [knoten(p) for p in aussen]
    I = [knoten(p) for p in innen]
    M = knoten(mitte)
    n = len(A)
    def dreieck(x, y, z):
        # Sichtseite immer nach aussen (Hoehenfeld ueber der Wand): `weg_von=ebene.innen` drehte steile Flanken je nach Lage falsch (Rueckseiten)
        c = (x[0] + y[0] + z[0]) / 3
        teil.vieleck(stoff, [x[0], y[0], z[0]], [x[1], y[1], z[1]], zu=c + ebene.n() * 2.0, glatt=True)
    for i in range(n):
        j = (i + 1) % n
        dreieck(M, I[i], I[j])
        dreieck(I[i], A[i], A[j])
        dreieck(I[i], A[j], I[j])


def feldsteine(teil, ebene, b, z_unten, z_oben, loecher, band, saat, stoff="Bruchstein", ueber=ECKE_UEBER):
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
    z_mitte = z_unten + hoehe * rnd.uniform(0.44, 0.56)
    zahl = 0
    for lage, (t0, t1) in enumerate(((z_unten, z_mitte), (z_mitte, z_oben))):
        for a, e in strecken:
            if e - a < 0.12: continue
            teile = _teilen(a, e, rnd, 0.6 if lage else 0.0)
            for k, (s0, s1) in enumerate(teile):
                # Oberkante der oberen Lage unruhig (bis 7 cm unter z_oben), Fuge zwischen den Lagen wellig, Unterkante unten leicht im Boden
                oben = t1 - (rnd.uniform(0.0, 0.07) if lage else rnd.uniform(-0.03, 0.03))
                unten = t0 + (rnd.uniform(-0.03, 0.03) if lage else -rnd.uniform(0.0, 0.04))
                _stein(teil, ebene, stoff, s0, s1, unten, oben, band, rnd,
                       bis_links=(k == 0 and abs(a) < 1e-6 and ueber > 0), bis_rechts=(k == len(teile) - 1 and abs(e - b) < 1e-6 and ueber > 0), ueber=ueber)
                zahl += 1
    return zahl
