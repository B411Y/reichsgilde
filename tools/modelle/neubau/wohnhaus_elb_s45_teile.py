"""Bauteile der Elben fuer Wohnhaus Stufe 4 (Stadtpalais) und Stufe 5 (Stadthof): Schildgiebel mit Kielbogen, Knospen und Astwerk, Spitzbogen,
Holzlaube, Dachreiter, Pavillon, Linde. Auf wohnhaus_s45_teile.py (nur gelesen) und netzbau.Teil.

Alle Bauteile arbeiten an einer `Wand` (wohnhaus_s45_teile.Wand). Haustein = Stoff „Haustein“ auf dem Band „bruchstein“ (Elb-Blatt trim_s3_elb: dort ist
„putz“ der Kalkputz, nicht der Werkstein des Menschen), Kalkputz = Stoff „Lehmputz“ auf dem Band „putz“. Keine neuen Stoffe ausser „Efeublatt“ (wie Stufe 3).
"""
import math
import sys

sys.dont_write_bytecode = True

from mathutils import Vector

import wohnhaus_s45_teile as TL
from wohnhaus_s45_teile import Wand, EZ, STEIN, HOLZ, SCHIEFER, FIRST

PUTZ = "Lehmputz"
HB = "bruchstein"                   # Band des Hausteins (Sockel, Gewaende, Giebel)
PB = "putz"                         # Band des Kalkputzes
KURS_HB = 0.40                      # Lage Haustein (Band bruchstein: 0,1 der Bildhoehe, 4 m Breite)
KURS_PB = 1.60                      # Lage Putz (Band putz: 0,2 der Bildhoehe, 8 m Breite)


# ── Flaechen und Zuege ──────────────────────────────────────────────────────────────────────────────────────────────────

def fl(h, stoff, pts, band, weg_von=None, zu=None, farbe=None):
    """Ebene Flaeche mit planarer UV im wahren Massstab auf dem Band (Querrichtung mittig im Band, nie darueber hinaus)."""
    pts = [Vector(p) for p in pts]
    v0, v1, m = h.baender[band]
    bh = (v1 - v0) * m
    eu = (pts[1] - pts[0]).normalized()
    n = (pts[1] - pts[0]).cross(pts[2] - pts[0])
    if n.length < 1e-12: return
    n.normalize()
    ev = n.cross(eu).normalized()
    if ev.z < -1e-6: ev = -ev
    us = [(p - pts[0]).dot(eu) for p in pts]
    ts = [(p - pts[0]).dot(ev) for p in pts]
    span = max(max(ts) - min(ts), 1e-6)
    sk = 1.0 if span <= 0.9 * bh else 0.9 * bh / span
    tm, vm = (max(ts) + min(ts)) / 2, (v0 + v1) / 2
    u0 = h.zufall.random()
    uvs = [(u0 + u * sk / m, vm - (t - tm) * sk / bh * (v1 - v0)) for u, t in zip(us, ts)]
    kw = {} if farbe is None else dict(farbe=farbe)
    h.vieleck(stoff, pts, uvs, weg_von=weg_von, zu=zu, **kw)


def zug(h, w, pts, breite, relief, band=HB, stoff=STEIN, kappen=(True, True)):
    """Band (Relief) auf der Wand `w`: Streckenzug `pts` = [(s, z), ...], `breite` quer, `relief` vor der Wandflaeche. Sichtseite und beide Kanten
    (je Strecke 6 Dreiecke); die Enden bleiben offen."""
    n = len(pts)
    segs = [Vector((b[0] - a[0], b[1] - a[1])) for a, b in zip(pts[:-1], pts[1:])]
    nrm = []
    for i in range(n):
        d = []
        if i > 0: d.append(segs[i - 1].normalized())
        if i < n - 1: d.append(segs[i].normalized())
        t = sum(d, Vector((0, 0))) / len(d)
        t.normalize()
        nrm.append(Vector((-t.y, t.x)))
    L = [Vector(p) + nrm[i] * breite / 2 for i, p in enumerate(pts)]
    R = [Vector(p) - nrm[i] * breite / 2 for i, p in enumerate(pts)]
    P = lambda q, r: w.P(q.x, q.y, r)
    for i in range(n - 1):
        mitte = (P(L[i], relief / 2) + P(R[i + 1], relief / 2)) / 2
        innen = w.P((pts[i][0] + pts[i + 1][0]) / 2, (pts[i][1] + pts[i + 1][1]) / 2, -2.0)
        fl(h, stoff, [P(L[i], relief), P(R[i], relief), P(R[i + 1], relief), P(L[i + 1], relief)], band, weg_von=innen)
        for A, B in ((L[i], L[i + 1]), (R[i], R[i + 1])):
            fl(h, stoff, [P(A, 0.0), P(B, 0.0), P(B, relief), P(A, relief)], band, weg_von=mitte)
    if kappen is True: kappen = (True, True)
    if kappen is False: kappen = (False, False)
    for (i, j), da in zip(((0, 1), (n - 1, n - 2)), kappen):       # Enden schliessen (sonst blickt man in den hohlen Zug)
        if da:
            mitte = (P(L[j], relief / 2) + P(R[j], relief / 2)) / 2
            fl(h, stoff, [P(L[i], 0.0), P(R[i], 0.0), P(R[i], relief), P(L[i], relief)], band, weg_von=mitte)


def knospe(h, p, s=0.05, stoff=STEIN, band=HB, achse=EZ, a=Vector((1, 0, 0)), b=Vector((0, 1, 0))):
    """Knospe: Raute aus acht Dreiecken (Spitze der Kielboegen und Fialen), `p` = Mitte, Hoehe 2 s."""
    p = Vector(p)
    v0, v1, m = h.baender[band]
    oben, unten = p + achse * (1.6 * s), p - achse * (0.4 * s)
    ring = [p + a * s, p + b * s, p - a * s, p - b * s]
    for i in range(4):
        for spitze in (oben, unten):
            pts = [ring[i], ring[(i + 1) % 4], spitze] if spitze is oben else [ring[(i + 1) % 4], ring[i], spitze]
            h.vieleck(stoff, pts, [(0.1, v1 - 0.03), (0.2, v1 - 0.03), (0.15, v0 + 0.03)], weg_von=p)


def knospe_wand(h, w, s, z, raus, groesse=0.05, **kw):
    knospe(h, w.P(s, z, raus), groesse, achse=EZ, a=w.ev, b=w.nv, **kw)


def kielbogen(x0, x1, zs, hoch, n=10):
    """Kielbogen (Eselsruecken) ueber x0..x1, Kaempfer zs, Scheitel zs + hoch: Punkte vom linken Kaempfer ueber die Spitze zum rechten."""
    xm = (x0 + x1) / 2
    links = []
    for k in range(n + 1):
        t = k / n
        links.append((x0 + (xm - x0) * (3 * t * t - 2 * t ** 3), zs + hoch * t))
    return links + [(2 * xm - x, z) for x, z in reversed(links[:-1])]


def kielbogen_band(h, w, s0, s1, zs, hoch, n, breite, relief, **kw):
    """Kielbogen als zwei Haelften (an der Spitze ein 180-Grad-Knick: ein durchgehendes Band wuerde sich dort verdrehen); die Haelften liegen 4 mm
    auseinander (keine deckungsgleichen Flaechen), die Enden an den Kaempfern und die linke Spitze sind geschlossen."""
    pk = kielbogen(s0, s1, zs, hoch, n)
    zug(h, w, pk[:n + 1], breite, relief, kappen=(True, True), **kw)
    zug(h, w, pk[n:], breite, relief + 0.004, kappen=(False, True), **kw)


def kielbogen_zug(h, w, s0, s1, zs, hoch, n=3, breite=0.05, relief=0.045, mit_knospe=True, **kw):
    kielbogen_band(h, w, s0, s1, zs, hoch, n, breite, relief, **kw)
    if mit_knospe: knospe_wand(h, w, (s0 + s1) / 2, zs + hoch + 0.02, relief, 0.045)


def astwerk(h, w, sm, z, relief=0.045, gross=1.0):
    """Astwerk-Relief (verzweigte Aeste statt Okulus): Stamm, zwei Hauptaeste, Zweige, Knospen an den Spitzen."""
    g = gross
    zug(h, w, [(sm, z), (sm, z + 0.18 * g), (sm - 0.03 * g, z + 0.38 * g)], 0.045, relief)
    for sx in (-1, 1):
        zug(h, w, [(sm, z + 0.22 * g), (sm + sx * 0.13 * g, z + 0.36 * g), (sm + sx * 0.24 * g, z + 0.55 * g), (sm + sx * 0.25 * g, z + 0.78 * g)], 0.04, relief)
        zug(h, w, [(sm + sx * 0.14 * g, z + 0.37 * g), (sm + sx * 0.36 * g, z + 0.43 * g), (sm + sx * 0.42 * g, z + 0.58 * g)], 0.032, relief)
        for ks, kz in ((sm + sx * 0.25 * g, z + 0.80 * g), (sm + sx * 0.42 * g, z + 0.60 * g)):
            knospe_wand(h, w, ks, kz, relief, 0.035)
    knospe_wand(h, w, sm - 0.03 * g, z + 0.40 * g, relief, 0.04)


def spitzbogen_oben(h, w, s0, s1, oben, vor=0.012, n=3, stoff=STEIN, band=HB):
    """Spitzbogen aussen in einer rechteckigen Oeffnung (Stufe 1 und 3 der Elben): Zwickel aus Stein in den oberen Ecken, Stich 1,3 x halbe Weite;
    die Oeffnung bleibt rechteckig (innen = aussen)."""
    a = (s1 - s0) / 2
    hh = 1.3 * a
    r = (a * a + hh * hh) / (2 * a)
    zs = oben - hh
    winkel = math.atan2(hh, a - r)
    links = []
    for k in range(n + 1):
        t = math.pi + (winkel - math.pi) * k / n
        links.append((s0 + r + r * math.cos(t), zs + r * math.sin(t)))
    rechts = [(s0 + s1 - s, z) for s, z in links]
    innen = w.P((s0 + s1) / 2, oben - 0.2, -2.0)
    for seite, ecke in ((links, (s0, oben)), (rechts, (s1, oben))):
        for (sa, za), (sb, zb) in zip(seite[:-1], seite[1:]):
            fl(h, stoff, [w.P(*ecke, vor), w.P(sa, za, vor), w.P(sb, zb, vor)], band, weg_von=innen)
    return links, rechts


# ── Mauern mit Lagen, Giebelwand ────────────────────────────────────────────────────────────────────────────────────────

def laibungen(h, w, oeff, stoff=STEIN, band=HB):
    """Vier Laibungsflaechen je Oeffnung in der Wandtiefe (Stein, auch in Putzwaenden)."""
    for s0, s1, za, zb in oeff:
        m = w.P((s0 + s1) / 2, (za + zb) / 2, -w.tiefe / 2)
        for p, r, l in ((w.P(s0, za), w.ev, s1 - s0), (w.P(s0, zb), w.ev, s1 - s0), (w.P(s0, za), EZ, zb - za), (w.P(s1, za), EZ, zb - za)):
            h.rechteck(stoff, p, r, -w.nv, l, w.tiefe, band, zu=m, anteil=(0.0, 0.6))


def putzwand(h, w, z0, z1, oeff, laibung=True):
    """Kalkputz in grossen Lagen (Band putz) mit Oeffnungen; Laibungen aus Haustein."""
    TL.steinwand(h, w, z0, z1, oeff, band=PB, kurs=KURS_PB, stoff=PUTZ, laibung=False)
    if laibung: laibungen(h, w, [o for o in oeff if o[2] >= z0 - 1e-6 and o[3] <= z1 + 1e-6])


def hausteinwand(h, w, z0, z1, oeff, laibung=False, kurs=KURS_HB):
    TL.steinwand(h, w, z0, z1, oeff, band=HB, kurs=kurs, stoff=STEIN, laibung=laibung)


def giebel_wand(h, w, sc, zt, apex, neig, a, b, dicke, loecher=(), stoff=STEIN, band=HB, kurs=KURS_HB, stirn=(True, True), zeichen_zu=None):
    """Giebelmauer aus Lagen vor der Wand `w`: Mitte sc, Spitze in `apex`, Flanken mit der Neigung `neig`; links bis sc - a, rechts bis sc + b (a, b = Breite
    am Fuss, a = b = halbe Dachspanne + Rand). Jede Lage: Rechteck (mit den Oeffnungen `loecher` = [(s0, s1, z0, z1)]) plus je ein Dreieck zur Flanke.
    Stirnflaechen aussen (stirn) bis zur Flanke. Mauerdicke `dicke` nach innen."""
    hb = lambda z: (apex - z) / neig
    xl = lambda z: sc - min(a, hb(z))
    xh = lambda z: sc + min(b, hb(z))
    mitte = w.P(sc, zt + 1.0, -3.0)
    z = zt
    breaks = sorted(q for q in (apex - a * neig, apex - b * neig) if zt + 1e-3 < q < apex - 1e-3)      # hier trifft die Flanke auf den Fuss: Lage teilen
    while z < apex - 1e-4:
        zn = min(z + kurs, apex)
        for q in breaks:
            if z + 1e-4 < q < zn - 1e-4: zn = q
        l0, h0, l1, h1 = xl(z), xh(z), xl(zn), xh(zn)
        if h1 - l1 > 1e-3:
            sub = w.teil(l1, h1, 0.0, tiefe=dicke)
            lo = [(max(p0, l1) - l1, min(p1, h1) - l1, c0, c1) for p0, p1, c0, c1 in loecher if c1 > z + 1e-4 and c0 < zn - 1e-4 and p1 > l1 + 1e-4 and p0 < h1 - 1e-4]
            TL.steinwand(h, sub, z, zn, lo, band=band, kurs=kurs, stoff=stoff, laibung=False, mitte=mitte)
        if l1 - l0 > 1e-3:
            h.welt(stoff, [w.P(l0, z), w.P(l1, z), w.P(l1, zn)], band, w.P(l0, 0.0), w.ev, z, kurs, weg_von=mitte)
        if h0 - h1 > 1e-3:
            h.welt(stoff, [w.P(h1, z), w.P(h0, z), w.P(h1, zn)], band, w.P(l0, 0.0), w.ev, z, kurs, weg_von=mitte)
        z = zn
    # Stirnflaechen (senkrecht, aussen) bis zur Flanke
    for sx, vorhanden in ((-1, stirn[0]), (1, stirn[1])):
        if not vorhanden: continue
        s_ = sc + sx * (a if sx < 0 else b)
        zs = apex - (a if sx < 0 else b) * neig
        if zs <= zt + 1e-3: continue
        fl(h, stoff, [w.P(s_, zt, 0.0), w.P(s_, zt, -dicke), w.P(s_, zs, -dicke), w.P(s_, zs, 0.0)], band, weg_von=w.P(sc, (zt + zs) / 2, -dicke / 2))
    return xl, xh


def rueckflanke(h, w, sc, apex, neig, a, b, dicke, brust, stoff=STEIN, band=HB):
    """Rueckseite der Giebelmauer ueber der Dachhaut: Streifen entlang der Flanke (Brustung `brust` hoch), von der Dachhaut bis zur Oberkante."""
    for sx, ext in ((-1, a), (1, b)):
        sf = sc + sx * ext
        zf = apex - ext * neig
        pts = [w.P(sc, apex - brust + 0.03, -dicke), w.P(sf, zf - brust + 0.03, -dicke), w.P(sf, zf, -dicke), w.P(sc, apex, -dicke)]
        fl(h, stoff, pts, band, weg_von=w.P(sc, apex - 0.5, 1.0))


def deckplatte(h, w, sa, za, sb, zb, dicke_wand, vor=0.13, hinten=0.03, d=0.08, enden=(True, True), stoff=STEIN, band=HB):
    """Abdeckplatte auf der Flanke von (sa, za) nach (sb, zb) (Oberkante der Mauer): Prisma, steht `vor` vor der Mauer und `hinten` hinter ihr. Die
    Enden (`enden`) werden geschlossen; an der Kehle und am First stoesst die Nachbarplatte an."""
    A, B = (sa, za), (sb, zb)
    f = lambda s, z, r: w.P(s, z, r)
    r1, r0 = vor, -dicke_wand - hinten
    mitte = (f(sa, za, 0) + f(sb, zb, 0)) / 2 + Vector((0, 0, d / 2)) - w.nv * (dicke_wand / 2)
    qs = {}
    for k, (s, z) in (("a", A), ("b", B)):
        for lage, dz in (("o", d), ("u", 0.0)):
            for rk, r in (("v", r1), ("h", r0)):
                qs[k + lage + rk] = f(s, z + dz, r)
    q = qs
    fl(h, stoff, [q["aov"], q["bov"], q["boh"], q["aoh"]], band, weg_von=mitte - Vector((0, 0, 5)))          # Oberseite
    fl(h, stoff, [q["auv"], q["buv"], q["bov"], q["aov"]], band, weg_von=mitte)                              # Front
    fl(h, stoff, [q["auh"], q["buh"], q["boh"], q["aoh"]], band, weg_von=mitte)                              # Rueckseite
    for r in (r1, r0):
        pass
    # Unterseite nur ueber den Ueberstaenden (vorn, hinten)
    fl(h, stoff, [f(sa, za, r1), f(sb, zb, r1), f(sb, zb, 0.0), f(sa, za, 0.0)], band, weg_von=mitte + Vector((0, 0, 5)))
    fl(h, stoff, [f(sa, za, -dicke_wand), f(sb, zb, -dicke_wand), f(sb, zb, r0), f(sa, za, r0)], band, weg_von=mitte + Vector((0, 0, 5)))
    for (s, z), vorhanden in ((A, enden[0]), (B, enden[1])):
        if vorhanden:
            fl(h, stoff, [f(s, z, r0), f(s, z, r1), f(s, z + d, r1), f(s, z + d, r0)], band, weg_von=mitte)


def fiale_elb(h, w, s, raus, z, hoch, helm, b=0.17, tief=0.20, band=HB, knospe_oben=True):
    """Fiale (Schaft und Pyramide, 14 Dreiecke) mit Knospe auf der Spitze."""
    TL.fiale(h, w, s, raus, z, hoch=hoch, helm=helm, b=b, tief=tief, band=band)
    if knospe_oben:
        c = w.P(s, z + hoch + helm - 0.01, raus - tief / 2)
        knospe(h, c, 0.045, achse=EZ, a=w.ev, b=w.nv)


# ── Schildgiebel (Reihe) ────────────────────────────────────────────────────────────────────────────────────────────────

def schildgiebel_reihe(h, w, zt, centers, hw, neig, dicke, brustung, fenster, ueberstand=0.06, fialen=True, fiale_mass=(0.5, 0.42), zier=True,
                       vor_deck=0.13, hinten_deck=0.03, kehl_fiale=False, astwerk_hoch=True):
    """Reihe aneinanderstossender Schildgiebel aus Haustein (Stufe 3 der Elben): Mauer vor dem Dach, Oberkante `brustung` ueber der Dachhaut (die Haut liegt
    0,10 ueber der Traufe), Flanken mit der Dachneigung, Abdeckplatten aus Werkstein, Fialen mit Knospen an den Fuessen und auf den Spitzen.
    `centers`: Mitten der Giebel (Wandkoordinaten), alle mit halber Spanne `hw`; `fenster`: Liste je Giebel von (s0, s1, z0, z1)-Oeffnungen (auf der Wand).
    Zwischen zwei Giebeln liegt die Kehle: dort entfallen Stirnflaechen und die Platte stoesst an die des Nachbarn. Rueckgabe: Giebelfenster (Wandkoordinaten)."""
    n = len(centers)
    apex_dz = 0.10 + brustung + hw * neig
    for i, sc in enumerate(centers):
        links_frei, rechts_frei = i > 0, i < n - 1
        a = hw + (0.0 if links_frei else ueberstand)
        b = hw + (0.0 if rechts_frei else ueberstand)
        apex = zt + apex_dz
        giebel_wand(h, w, sc, zt, apex, neig, a, b, dicke, loecher=fenster[i], stirn=(not links_frei, not rechts_frei))
        # Laibungen der Giebelfenster
        for s0, s1, z0, z1 in fenster[i]:
            laibungen(h, Wand(w.o, w.e, w.breite, w.n, tiefe=dicke), [(s0, s1, z0, z1)])
        rueckflanke(h, w, sc, apex, neig, a, b, dicke, brustung)
        # Abdeckplatten: je Flanke ein Prisma; am First stossen die zwei Platten aneinander, an der Kehle die der Nachbarn
        for sx, ext, frei in ((-1, a, links_frei), (1, b, rechts_frei)):
            sf = sc + sx * ext
            zf = apex - ext * neig
            if sx < 0:
                deckplatte(h, w, sf, zf, sc, apex, dicke, vor_deck, hinten_deck, enden=(not frei, False))
            else:
                deckplatte(h, w, sc, apex, sf, zf, dicke, vor_deck, hinten_deck, enden=(False, not frei))
        # Fialen: Fuesse aussen, Spitze; in der Kehle eine kleine
        fh, fs = fiale_mass
        if fialen:
            if not links_frei:
                xf = sc - a + 0.17 / 2 + 0.05
                fiale_elb(h, w, xf, -0.04, apex - (a - 0.17 / 2 - 0.05) * neig + 0.06 - 0.02, fh * 0.8, fs * 0.8, tief=dicke + 0.04)
            if not rechts_frei:
                xf = sc + b - 0.17 / 2 - 0.05
                fiale_elb(h, w, xf, -0.04, apex - (b - 0.17 / 2 - 0.05) * neig + 0.06 - 0.02, fh * 0.8, fs * 0.8, tief=dicke + 0.04)
            fiale_elb(h, w, sc, -0.04, apex + 0.08 - 0.02, fh, fs, tief=dicke + 0.04)
    if fialen and kehl_fiale:
        for i in range(n - 1):
            sk = (centers[i] + centers[i + 1]) / 2
            fiale_elb(h, w, sk, -0.04, zt + apex_dz - hw * neig + 0.06, fh * 0.6, fs * 0.6, b=0.14, tief=dicke + 0.04)
    # Zier: Kielbogen ueber dem Fenster, Astwerk darueber (Relief vor der Mauer)
    if zier:
        for i, sc in enumerate(centers):
            for s0, s1, z0, z1 in fenster[i]:
                sm = (s0 + s1) / 2
                kielbogen_zug(h, w, s0 - 0.12, s1 + 0.12, z1 + 0.18, 0.34, n=5, relief=0.045)
                if astwerk_hoch and zier == 1: astwerk(h, w, sm, z1 + 0.58, gross=0.85)
    # Gesims an der Traufe (unter dem Schild)
    TL.gesims(h, w, -0.08, w.breite + 0.08, zt - 0.10, zt, vor=0.10, band=HB)
    return fenster


# ── Holzlaube, Laubengang ───────────────────────────────────────────────────────────────────────────────────────────────

def schnitzstuetze(h, x, y, z0, zo, rueck=None):
    """Stuetze mit Schnitzwerk (wie Stufe 3): Basis, drei Ringe, Kapitell; Schaft in Stuecken unter 0,8 m; Kopfband zur Wand/zum Balken (rueck = Richtung)."""
    ringe = [z0 + 0.45, z0 + 0.95, z0 + 1.45]
    grenzen = [z0 + 0.10] + [z_ for r_ in ringe for z_ in (r_, r_ + 0.05)] + [zo - 0.14]
    for k in range(0, len(grenzen), 2):
        if grenzen[k + 1] - grenzen[k] > 0.01:
            h.kasten(HOLZ, (x - 0.055, y - 0.055, grenzen[k]), (x + 0.055, y + 0.055, grenzen[k + 1]), "balken_c", laengs="z", ohne=("-z", "+z") if k else ("-z",))
    h.kasten(HOLZ, (x - 0.085, y - 0.085, z0), (x + 0.085, y + 0.085, z0 + 0.10), "balken_c", laengs="z", ohne=("-z",))
    for r_ in ringe:
        h.kasten(HOLZ, (x - 0.075, y - 0.075, r_), (x + 0.075, y + 0.075, r_ + 0.05), "balken_c", laengs="z", ohne=("-z", "+z"))
    h.kasten(HOLZ, (x - 0.10, y - 0.10, zo - 0.14), (x + 0.10, y + 0.10, zo), "balken_c", laengs="z", ohne=("+z",))
    if rueck is not None:
        r = Vector(rueck)
        h.stab(HOLZ, Vector((x, y, zo - 0.14)) + r * 0.02, Vector((x, y, zo - 0.14)) + r * 0.28 + Vector((0, 0, 0.0)) + Vector((0, 0, 0.14)), 0.06, "balken_c", kappen=True)


def pultdach(d, w, s0, s1, z_wand, tiefe, fall, stoff=SCHIEFER, ueber=0.18):
    """Pultdach (Schindeln) an der Wand `w` von s0 bis s1: an der Wand in z_wand, `tiefe` nach aussen um `fall` abfallend, mit Ueberstand vorn und seitlich.
    Dazu Untersicht (Bretter) und Stirnen. Das Dach ruht auf Pfosten (Aufrufer)."""
    sa, sb = s0 - ueber, s1 + ueber
    wand_p = lambda s, z: w.P(s, z, 0.0)
    out = tiefe + ueber
    f = fall * out / tiefe
    unten = lambda s: w.P(s, z_wand - f, out)
    oben = lambda s: w.P(s, z_wand, 0.0)
    weg = w.P((s0 + s1) / 2, z_wand - 4.0, 1.0)
    TL._dachlagen(d, stoff, lambda s: unten(s), lambda s: oben(s), (sa, sb), saat=1, weg=weg)
    v0p, v1p, _ = d.baender["planken"]
    dick = 0.06
    # Untersicht
    d.vieleck(HOLZ, [unten(sa) - Vector((0, 0, dick)), unten(sb) - Vector((0, 0, dick)), oben(sb) - Vector((0, 0, dick)), oben(sa) - Vector((0, 0, dick))],
              [(0, v1p - 0.004), ((sb - sa) / 4, v1p - 0.004), ((sb - sa) / 4, v0p + 0.004), (0, v0p + 0.004)], zu=w.P((s0 + s1) / 2, z_wand - 4.0, 1.0))
    # Stirn vorn (Traufkante) und seitlich
    d.vieleck(HOLZ, [unten(sa) - Vector((0, 0, dick)), unten(sb) - Vector((0, 0, dick)), unten(sb), unten(sa)],
              [(0.1, v1p - 0.004), (0.4, v1p - 0.004), (0.4, v0p + 0.004), (0.1, v0p + 0.004)], weg_von=w.P((s0 + s1) / 2, z_wand - 1.0, -2.0))
    for s_, sg in ((sa, -1), (sb, 1)):
        d.vieleck(HOLZ, [unten(s_) - Vector((0, 0, dick)), oben(s_) - Vector((0, 0, dick)), oben(s_), unten(s_)],
                  [(0.1, v1p - 0.004), (0.4, v1p - 0.004), (0.4, v0p + 0.004), (0.1, v0p + 0.004)], weg_von=w.P((s0 + s1) / 2, z_wand - 0.5, 0.5))
    return unten, oben


def laube(h, d, w, s0, s1, z_wand, tiefe, fall=0.40, pfosten=5, hoehe=None):
    """Holzlaube vor der Wand `w` (Gassenseite): Pultdach auf Schnitzstuetzen, Pfette, Kopfbaendern, Kielbogenfries am Vordach."""
    unten, oben = pultdach(d, w, s0, s1, z_wand, tiefe, fall)
    zo = z_wand - fall * (tiefe - 0.10) / tiefe - 0.10             # Unterkante der Pfette an den Pfosten
    xs = [s0 + 0.30 + k * (s1 - s0 - 0.60) / (pfosten - 1) for k in range(pfosten)]
    for s in xs:
        p = w.P(s, 0.0, tiefe - 0.12)
        schnitzstuetze(h, p.x, p.y, 0.03 if hoehe is None else hoehe, zo - 0.11, rueck=-w.nv)
    # Pfette (Balken) auf den Kapitellen, Kopfstreben zur Wand
    a, b = w.P(s0 + 0.05, zo, tiefe - 0.12), w.P(s1 - 0.05, zo, tiefe - 0.12)
    h.kasten(HOLZ, (min(a.x, b.x) - 0.06, min(a.y, b.y) - 0.07, zo - 0.11), (max(a.x, b.x) + 0.06, max(a.y, b.y) + 0.07, zo), "balken_b", laengs=w.laengs)
    return xs


# ── Dachreiter ──────────────────────────────────────────────────────────────────────────────────────────────────────────

def dachreiter(h, d, mx, my, z_first, r=0.36, hoch=0.62, kegel=0.85):
    """Dachreiter auf dem First: Achteck aus Holz, Kegeldach (Schindeln), Knospe auf der Spitze (Holz)."""
    z0 = z_first - 0.15
    umf = 2 * r * math.sin(math.pi / 8) * 8
    v0, v1, m = h.baender["balken_b"]
    h.dreh(HOLZ, (mx, my, z0), [(r, 0.0), (r, hoch)], "balken_b", seiten=8, deckel=False, u_bereich=(0.0, umf / m), glatt=False)
    h.dreh(HOLZ, (mx, my, z0 + hoch - 0.06), [(r + 0.06, 0.0), (r + 0.06, 0.06)], "balken_c", seiten=8, deckel=False, u_bereich=(0.0, umf / m), glatt=False)
    TL.kegeldach(d, (mx, my, 0), r + 0.06, z0 + hoch, z0 + hoch + kegel, seiten=8, ueber=0.14)
    knospe(h, (mx, my, z0 + hoch + kegel + 0.03), 0.06, stoff=HOLZ, band="balken_c")
    return z0 + hoch + kegel + 0.03 + 0.1


# ── Pavillon, Linde, Kielbogentor ──────────────────────────────────────────────────────────────────────────────────────

def sechseck(mx, my, r, k, drehung=0.0):
    a = drehung + 2 * math.pi * k / 6
    return Vector((mx + r * math.cos(a), my + r * math.sin(a), 0.0))


def pavillon(h, d, mx, my, r, z_traufe, sockel=0.22):
    """Sechseckiger Gartenpavillon: Steinsockel, sechs Schnitzstuetzen, Kielbogen-Fries zwischen den Stuetzen, Pfette, Kegeldach (sechs Seiten) mit Knospe.
    Rueckgabe: Hoehe der Spitze."""
    umf = 2 * r * math.sin(math.pi / 6) * 6
    v0, v1, m = h.baender[HB]
    # Sockel: Sechseck-Prisma aus Haustein
    h.dreh(STEIN, (mx, my, 0.0), [(r + 0.25, 0.0), (r + 0.25, sockel)], HB, seiten=6, deckel=True, u_bereich=(0.0, (2 * (r + 0.25) * math.sin(math.pi / 6) * 6) / m), glatt=False)
    ecken = [sechseck(mx, my, r - 0.12, k) for k in range(6)]
    zo = z_traufe
    for e in ecken:
        schnitzstuetze(h, e.x, e.y, sockel, zo, rueck=None)
    # Pfette (sechs Balken) und Kielbogen zwischen den Stuetzen (zwei Seiten offen: Tuer und Rueckseite bleiben frei)
    for k in range(6):                       # abwechselnd 12 mm hoeher: die Balken kreuzen sich an den Stuetzen ohne gleiche Ebenen
        a, b = ecken[k], ecken[(k + 1) % 6]
        dz = 0.012 * (k % 2)
        h.stab(HOLZ, Vector((a.x, a.y, zo - 0.05 + dz)), Vector((b.x, b.y, zo - 0.05 + dz)), 0.12, "balken_b", breite=0.14, oben=Vector((0, 0, 1)), kappen=True)
    for k in range(6):                       # Kielbogen zwischen den Stuetzen (haengen unter der Pfette)
        a, b = ecken[k], ecken[(k + 1) % 6]
        L = (b - a).length
        e = (b - a) / L
        fw = FreiWand((a.x, a.y), (e.x, e.y), L, (e.y, -e.x))
        if (fw.nv.dot(Vector((mx, my, 0)) - a)) > 0: fw = FreiWand((a.x, a.y), (e.x, e.y), L, (-e.y, e.x))
        kielbogen_band(h, fw, 0.14, L - 0.14, zo - 0.08 - 0.30, 0.28, 5, 0.06, 0.05, band="balken_c", stoff=HOLZ)
    # Dach: Kegel mit sechs Seiten
    hd = 1.25
    TL.kegeldach(d, (mx, my, 0), r + 0.30, zo + 0.04, zo + hd, seiten=6, ueber=0.0)
    knospe(h, (mx, my, zo + hd + 0.02), 0.075, stoff=HOLZ, band="balken_c")
    return zo + hd + 0.02 + 0.12


def baum_linde(h, bl, mx, my, hoehe=5.2, kronen_r=1.7, saat=7, karten=84):
    """Linde: Stamm aus Holz (sechs Seiten, drei Absaetze) und Krone aus Blattkarten (Stoff Efeublatt, zweiseitig, an Aesten); `bl` = Teil fuer die Blaetter
    (das Haus-Teil; Stoff Efeublatt hat Alpha). Rueckgabe: Zahl der Karten."""
    import random
    rng = random.Random(saat)
    v0, v1, m = h.baender["balken_a"]
    h.dreh(HOLZ, (mx, my, 0.0), [(0.26, 0.0), (0.20, 1.2), (0.17, 2.4)], "balken_a", seiten=6, deckel=False, u_bereich=(0.0, 0.5), glatt=False)
    z_k = 2.1
    # Aeste
    for k in range(4):                       # Aeste setzen am Stamm an (Abstand 0,20 von der Achse: untereinander ohne Ueberdeckung)
        a = 2 * math.pi * k / 4 + 0.4
        fuss = Vector((mx + 0.20 * math.cos(a), my + 0.20 * math.sin(a), z_k - 0.15 + 0.12 * (k % 2)))
        e = Vector((mx + 0.95 * math.cos(a), my + 0.95 * math.sin(a), z_k + 1.0 + 0.3 * (k % 2)))
        h.stab(HOLZ, fuss, e, 0.10, "balken_a", kappen=True)
    # Blattkarten: Kugelkrone um (mx, my, z_k + 1.6)
    zc = z_k + 1.6
    EV0, EV1 = 0.004, 0.121
    n = 0
    for i in range(karten):
        # Punkte auf der Kugelschale (Fibonacci), Karten liegen waagerecht bis schraeg
        t = (i + 0.5) / karten
        phi = math.acos(1 - 1.7 * t)            # nach oben betont, unten offen
        th = 2.399963 * i
        rr = kronen_r * (0.80 + 0.22 * rng.random())
        c = Vector((mx + rr * math.sin(phi) * math.cos(th), my + rr * math.sin(phi) * math.sin(th), zc + 0.75 * rr * math.cos(phi) - 0.1))
        g = 0.62 + 0.25 * rng.random()
        nrm = (c - Vector((mx, my, zc))).normalized()
        e1 = nrm.cross(Vector((0, 0, 1)))
        if e1.length < 0.1: e1 = Vector((1, 0, 0))
        e1.normalize()
        e2 = nrm.cross(e1).normalized()
        bild = rng.randrange(0, 8)
        u0, u1 = bild / 8 + 0.002, (bild + 1) / 8 - 0.002
        pts = [c - e1 * g / 2 - e2 * g / 2, c + e1 * g / 2 - e2 * g / 2, c + e1 * g / 2 + e2 * g / 2, c - e1 * g / 2 + e2 * g / 2]
        uv = [(u0, EV1), (u1, EV1), (u1, EV0), (u0, EV0)]
        bl.vieleck("Efeublatt", pts, uv, weg_von=Vector((mx, my, zc)))
        bl.vieleck("Efeublatt", [p + nrm * 0.006 for p in pts][::-1], uv[::-1], zu=Vector((mx, my, zc)))
        n += 1
    return n


# ── Weitere Elbendetails (Stufe 3 der Elben fortgefuehrt) ────────────────────────────────────────────────────────────────

def blumenkasten(h, w, a0, a1, z_fenster, knospen=True):
    """Blumenkasten aus dunklem Holz unter einem Fenster (Spannen a0..a1, Fensterbrett-Unterkante z_fenster): zwei Kastenhaelften, zwei Knaggen, Pflanzenreihe
    aus Knospen (Erde ist die Kastenoberseite)."""
    zt_ = z_fenster - 0.20
    xm = (a0 + a1) / 2
    for xa, xb in ((a0 - 0.05, xm - 0.01), (xm + 0.01, a1 + 0.05)):
        TL.wkasten(h, w, xa, xb, 0.02, 0.22, zt_ - 0.17, zt_, "balken_c", stoff=HOLZ, ohne=("+z",), laengs=w.laengs)
    for xk in (a0 + 0.05, a1 - 0.05):
        TL.wkasten(h, w, xk - 0.025, xk + 0.025, 0.02, 0.20, zt_ - 0.30, zt_ - 0.17, "balken_c", stoff=HOLZ, laengs="z", ohne=("-z",))
    if knospen:
        n = max(3, int((a1 - a0) / 0.20))
        for k in range(n):
            knospe_wand(h, w, a0 + 0.04 + (a1 - a0 - 0.08) * (k + 0.5) / n, zt_ + 0.01, 0.12, 0.04)


def rautenband(h, w, s0, s1, zc, abstand=0.30, stoff="Hausfarbe", ausser=()):
    """Rautenband (Wandmalerei) in der Hausfarbe: flache Rauten 2 cm vor dem Putz, 0,16 m hoch."""
    v0, v1, mm = h.baender["eisen"]
    s = s0
    while s <= s1:
        if any(abs(s - c) < r for c, r in ausser):
            s += abstand
            continue
        pts = [w.P(s - 0.11, zc, 0.02), w.P(s, zc - 0.08, 0.02), w.P(s + 0.11, zc, 0.02), w.P(s, zc + 0.08, 0.02)]
        h.vieleck(stoff, pts[::-1], [(0.1, v0 + 0.01), (0.2, v0 + 0.01), (0.3, v1 - 0.01), (0.2, v1 - 0.01)], weg_von=w.P(s, zc, -2.0), farbe=(1.0, 1.0, 1.0, 1.0))
        s += abstand


def holzbogenreihe(h, w, xs, z_unten, hoch=0.28, relief=0.05, breite=0.06, n=5):
    """Kielbogen-Reihe aus Holz zwischen Stuetzen: je Spannfeld ein Bogen, der von den Stuetzen herab haengt (Kopfbaender der Laube/des Laubengangs).
    `w`: Wand in der Flucht der Stuetzen (Aussenkante), `xs`: Stuetzenmitten, `z_unten`: Unterkante der Pfette."""
    for a, b in zip(xs[:-1], xs[1:]):
        kielbogen_band(h, w, a + 0.10, b - 0.10, z_unten - hoch - 0.02, hoch, n, breite, relief, band="balken_c", stoff=HOLZ)


def laterne(h, p, laenge_kette=0.30):
    """Laterne aus Eisen an einer Kette (Kasten mit Dach, vier Seitenstaebe, Boden), p = Aufhaengepunkt."""
    p = Vector(p)
    h.stab("Eisen", p, p - Vector((0, 0, laenge_kette)), 0.02, "eisen", kappen=True)
    z0 = p.z - laenge_kette - 0.26
    for dx, dy in ((-0.06, -0.06), (0.06, -0.06), (-0.06, 0.06), (0.06, 0.06)):
        h.kasten("Eisen", (p.x + dx - 0.008, p.y + dy - 0.008, z0), (p.x + dx + 0.008, p.y + dy + 0.008, z0 + 0.22), "eisen", ohne=("-z", "+z"))
    h.kasten("Eisen", (p.x - 0.09, p.y - 0.09, z0 - 0.025), (p.x + 0.09, p.y + 0.09, z0), "eisen")
    h.kasten("Eisen", (p.x - 0.09, p.y - 0.09, z0 + 0.22), (p.x + 0.09, p.y + 0.09, z0 + 0.25), "eisen", ohne=("-z",))


class FreiWand:
    """Wand mit beliebiger Richtung in der Grundebene (fuer das Sechseck des Pavillons): o, e (Einheitsvektor), n (nach aussen) als Gleitkommazahlen;
    P(s, z, raus) wie TL.Wand."""

    def __init__(self, o, e, breite, n, tiefe=0.1):
        self.o, self.e, self.n = (float(o[0]), float(o[1])), (float(e[0]), float(e[1])), (float(n[0]), float(n[1]))
        self.breite, self.tiefe = breite, tiefe

    def P(self, s, z, raus=0.0):
        return Vector((self.o[0] + self.e[0] * s + self.n[0] * raus, self.o[1] + self.e[1] * s + self.n[1] * raus, z))

    @property
    def nv(self):
        return Vector((self.n[0], self.n[1], 0.0))

    @property
    def ev(self):
        return Vector((self.e[0], self.e[1], 0.0))
