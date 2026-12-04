"""Bauteile der Zwerge fuer Wohnhaus Stufe 4 (Stadtpalais) und 5 (Stadthof): Ergaenzung zu wohnhaus_s45_teile.py (unveraendert, gemeinsam mit den
anderen Voelkern), reines Netzwerk-Handwerk auf `netzbau.Teil` und `Wand`.

Die Zwerge mauern die Waende aus dem dunklen Quader (Band „putz“, in der Stufenzeile 1,6 m hoch mit vier Lagen) und setzen den hellen Haustein
(Band „bruchstein“) fuer Eckquader, Gewaende, Gesimse, Giebel und Zinnen. Hier liegt, was die gemeinsame Datei nicht hat:
  setup                    stellt wohnhaus_s45_teile auf den hellen Werkstein um (WERK = bruchstein) und ersetzt `fiale` durch Zinnenkoepfe
  zinnenkopf               statt der Fiale: Sockel und drei Zinnen (Stufenecke), auf der Spitze ein groesserer Kopf
  zinnenkranz              Bruestung mit Zinnen entlang einer Wand (Turmplattform, Mauerkrone, Torhaus)
  kragsteine               Kragsteinfries unter dem Gesims (statt Rundbogenfries)
  segment_punkte, segment_ring  stumpfer Bogen (Pfeil = 0,25 x Spannweite) als Punktfolge und als Relief ueber Fenstern und Portalen
  fenster_bauen_z          Fenster der Zwerge: Gewaende aus Haustein, Mittelpfosten aus Holz (25 x 10 cm), Kreuzstock, Segmentbogen darueber
  portal_segment           Portal mit stumpfem Bogen, ein- oder zweifluegeliges Tor mit Eisenbaendern; tunnel_segment dahinter
  fallgitter               halb gehobenes Fallgitter aus Eisenstaeben im Torbogen
  hammer_ring              Ring mit gekreuztem Schlaegel und Eisen als Relief (Zeichen der Bergleute)
  walmdach, pultdach       Dach aus Tonziegeln in Lagen (Band „stroh“ der Zwergenzeile) mit Firstblech
  eckturm                  Turm (Risalit) quadratisch mit Sockel, Eckquadern, Schiessscharten und Zinnenkranz
"""
import math

from mathutils import Vector

import wohnhaus_s45_teile as TL
from wohnhaus_s45_teile import Wand, STEIN, HOLZ, SCHIEFER, FIRST, EZ

DUNKEL = "putz"            # Mauer der Zwerge: dunkler Quader
LICHT = "bruchstein"       # Werkstein: heller Haustein
SEGMENT_H = 0.25           # Pfeilhoehe des stumpfen Bogens je Spannweite (wie wohnhaus_zwerg_s23)


_SC = [0.0]               # Mitte (Wandkoordinate) des Giebels, der gerade gebaut wird (fuer die Richtung nach innen in zinnenkopf)


def treppengiebel_z(h, w, sc, *a, **kw):
    _SC[0] = sc
    return _TREPPENGIEBEL(h, w, sc, *a, **kw)


_TREPPENGIEBEL = TL.treppengiebel


def setup():
    """Die gemeinsame Teile-Datei auf den hellen Werkstein der Zwerge umstellen (nur im laufenden Blender-Prozess; die Datei bleibt unveraendert)."""
    TL.WERK = LICHT
    TL.fiale = zinnenkopf
    TL.treppengiebel = treppengiebel_z


# ── Zinnen, Kragsteine ───────────────────────────────────────────────────────────────────────────────────────────────

def zinnenkopf(h, w, s, raus, z, hoch=0.32, helm=0.36, b=0.13, tief=None, band=None):
    """Statt der Fiale (gleiche Aufrufe aus treppengiebel): kleiner Zinnenkopf auf der Deckplatte an der Stufenecke (s liegt an der Kante: der Kopf
    rueckt um 0,20 zur Giebelmitte, damit er auf der Stufe steht); b >= 0,17: Kopf der Spitze (groesser, auf der Mitte). Sockel 12 cm, drei Zinnen
    0,12 breit mit 4 cm Luecke."""
    band = band or LICHT
    tief = tief or 0.20
    gross = b >= 0.17
    kk = lambda s0, s1, z0, z1: TL.wkasten(h, w, s0, s1, raus, raus - tief, z0, z1, band, ohne_streckung=True, laengs="z")
    if not gross:
        s = s + (0.20 if s < _SC[0] else -0.20)
        TL.wkasten(h, w, s - 0.22, s + 0.22, raus, raus - tief, z, z + 0.12, band, ohne_streckung=True, laengs="x")
        for k in (-1, 0, 1):
            kk(s + k * 0.16 - 0.06, s + k * 0.16 + 0.06, z + 0.12, z + 0.40)
        return
    TL.wkasten(h, w, s - 0.40, s + 0.40, raus, raus - tief, z, z + 0.12, band, ohne_streckung=True, laengs="x")
    for k in (-2, -1, 0, 1, 2):
        kk(s + k * 0.17 - 0.065, s + k * 0.17 + 0.065, z + 0.12, z + 0.62)


def zinnenkranz(h, w, s0, s1, z, tief, raus=0.04, merlon=0.40, luecke=0.40, hoch=0.50, bruestung=0.26, band=None, ende_links=True, ende_rechts=True):
    """Bruestung (durchgehend, `bruestung` hoch) mit Zinnen (`merlon` breit, `hoch` hoch) auf der Oberkante z einer Wand w zwischen s0 und s1.
    Die Zinnen ruecken gleichmaessig auseinander, an beiden Enden steht eine (ende_links/ende_rechts=False: dort keine Eckzinne). tief = Dicke."""
    band = band or LICHT
    L = s1 - s0
    n = max(2, int(round((L + luecke) / (merlon + luecke))))
    gap = (L - n * merlon) / (n - 1)
    if bruestung > 0:
        TL.wkasten(h, w, s0, s1, raus, raus - tief - 0.04, z, z + bruestung, band, laengs=w.laengs, ohne=("-z",))
    for k in range(n):
        a = s0 + k * (merlon + gap)
        if (k == 0 and not ende_links) or (k == n - 1 and not ende_rechts): continue
        TL.wkasten(h, w, a, a + merlon, raus, raus - tief - 0.04, z + bruestung, z + bruestung + hoch, band, laengs="z", ohne=("-z",), ohne_streckung=True)


def sockelgesims(h, w, s0, s1, z0, z1, vor=0.08, band=None, luecken=()):
    """Sockelgesims ohne Unterseite (von der Kamera aus nie zu sehen; mehrere Gesimse treffen sich an Ecken und Risaliten: keine deckungsgleichen Flaechen).
    `luecken` = [(a, b), ...] in Wandkoordinaten: dort laeuft das Gesims nicht durch (Tuer- und Toroeffnungen samt Gewaende, frei bis zum Boden)."""
    stuecke = [(s0, s1)]
    for a, b in luecken:
        neu = []
        for p, q in stuecke:
            if b <= p or a >= q:
                neu.append((p, q))
                continue
            if a > p + 1e-6: neu.append((p, a))
            if b < q - 1e-6: neu.append((b, q))
        stuecke = neu
    for p, q in stuecke:
        TL.wkasten(h, w, p, q, 0.0, vor, z0, z1, band or LICHT, laengs=w.laengs, ohne=("-z",))


def kragsteine(h, w, s0, s1, z, abstand=0.80, band=None, tief=0.18, breit=0.20, hoch=0.22):
    """Kragsteinfries: Deckband (6 cm) und einfache Kragsteine alle `abstand` Meter unter dem Gesims-Unterkante z (Hoehe der Konsolen `hoch`)."""
    band = band or LICHT
    TL.wkasten(h, w, s0, s1, 0.0, 0.06, z - 0.06, z, band, laengs=w.laengs, ohne_streckung=True)
    n = max(2, int((s1 - s0) / abstand))
    rand = (s1 - s0 - (n - 1) * abstand) / 2
    for k in range(n):
        sm = s0 + rand + k * abstand
        TL.wkasten(h, w, sm - breit / 2, sm + breit / 2, 0.0, tief, z - 0.06 - hoch, z - 0.06, band, ohne=("+z",), ohne_streckung=True)


# ── stumpfer Bogen ───────────────────────────────────────────────────────────────────────────────────────────────────

def segment_form(licht):
    """(Pfeil, Radius, Hoehe des Mittelpunkts ueber dem Kaempfer) des Kreissegments ueber der Spannweite `licht`."""
    s = SEGMENT_H * licht
    r = (licht * licht / 4 + s * s) / (2 * s)
    return s, r, s - r


def segment_punkte(xm, zs, licht, n=8, zuschlag=0.0):
    """Punkte des Kreissegments vom linken Kaempfer (xm - licht/2, zs) ueber den Scheitel zum rechten Kaempfer; `zuschlag` weitet den Radius (aeusserer Ring)."""
    s, r, dz = segment_form(licht)
    alpha = math.asin(min(0.999, (licht / 2) / r))
    zc = zs + dz
    rr = r + zuschlag
    return [(xm + rr * math.cos(math.pi / 2 + alpha - 2 * alpha * k / n), zc + rr * math.sin(math.pi / 2 + alpha - 2 * alpha * k / n)) for k in range(n + 1)]


def segment_hoehe(x, xm, zs, licht):
    s, r, dz = segment_form(licht)
    return zs + dz + math.sqrt(max(r * r - (x - xm) ** 2, 0.0))


def _uv(h, band):
    v0, v1, m = h.baender[band]
    return lambda x, z: (x / m, v0 + (v1 - v0) * (0.2 + 0.6 * ((z * 1.7) % 1)))


def segment_ring(h, w, xm, zs, licht, breite=0.12, tiefe=0.07, band=None, n=6, pfeiler=0.0, boden=0.0):
    """Stumpfer Bogen als Relief an der Wand: Ring ueber der Spannweite `licht` (lichtes Mass), Kaempfer in zs, Ringbreite `breite`, steht `tiefe` vor.
    pfeiler > 0: darunter zwei Pfeiler bis zur Hoehe zs - pfeiler (Portal)."""
    band = band or LICHT
    uv = _uv(h, band)
    innen = segment_punkte(xm, zs, licht, n)
    aussen = segment_punkte(xm, zs, licht, n, zuschlag=breite)
    hinten = w.P(xm, zs, -1.0)
    v0 = h.baender[band][0]
    for k in range(n):
        q = [aussen[k], aussen[k + 1], innen[k + 1], innen[k]]
        h.vieleck(STEIN, [w.P(a, b, tiefe) for a, b in q], [uv(a, b) for a, b in q], weg_von=hinten)
        for (a0, b0), (a1, b1), nach in ((aussen[k], aussen[k + 1], 1), (innen[k + 1], innen[k], -1)):
            pts = [w.P(a0, b0, 0.0), w.P(a1, b1, 0.0), w.P(a1, b1, tiefe), w.P(a0, b0, tiefe)]
            mt = w.P((a0 + a1) / 2 - nach * (a0 + a1 - 2 * xm) * 0.1, (b0 + b1) / 2 - nach * ((b0 + b1) / 2 - zs) * 0.1, tiefe / 2)
            h.vieleck(STEIN, pts, [(0, v0), (0.1, v0), (0.1, v0 + 0.02), (0, v0 + 0.02)], weg_von=mt)
    if pfeiler > 0:
        z0 = zs - pfeiler
        for s0, s1 in ((xm - licht / 2 - breite, xm - licht / 2), (xm + licht / 2, xm + licht / 2 + breite)):
            TL.wkasten(h, w, s0, s1, 0.0, tiefe, z0, zs, band, ohne=("-z",), laengs="z")


def fenster_bauen_z(h, f, band=None):
    """Fenster der Zwerge (Stufe 3: Holzpfosten statt Steinsaeule): Gewaendepfosten aus Haustein, bei einem Paar ein Mittelpfosten aus Holz (25 x 10 cm),
    Sohlbank, Sturz, Kreuzstock aus Haustein und ein stumpfer Bogen (Entlastungsbogen) ueber dem Sturz."""
    band = band or LICHT
    if f.ohne_gewaende: return
    w, spannen, z0, z1 = f.w, f.spannen, f.z0, f.z1
    links, rechts = spannen[0][0], spannen[-1][1]
    for a, b in ((links - 0.13, links), (rechts, rechts + 0.13)):
        TL.wkasten(h, w, a, b, 0.0, 0.05, z0 - 0.02, z1 + 0.02, band, ohne=("-z", "+z"), laengs="z")
    for i in range(len(spannen) - 1):
        mitte = (spannen[i][1] + spannen[i + 1][0]) / 2
        TL.wkasten(h, w, mitte - 0.125, mitte + 0.125, 0.0, 0.10, z0 - 0.005, z1 + 0.005, "balken_c", stoff=HOLZ, laengs="z")
    TL.wkasten(h, w, links - 0.17, rechts + 0.17, 0.0, 0.08, z0 - 0.11, z0 - 0.005, band, laengs=w.laengs)
    TL.wkasten(h, w, links - 0.17, rechts + 0.17, 0.0, 0.06, z1 + 0.005, z1 + 0.17, band, laengs=w.laengs)
    if not f.ohne_kreuz:
        for a, b in spannen:
            TL.kreuzstock(h, w, a, b, z0, z1, band)
    spann = rechts - links + 0.26
    segment_ring(h, w, (links + rechts) / 2, z1 + 0.17, spann, breite=0.11, tiefe=0.05, band=band, n=5)


# ── Portal, Tunnel, Fallgitter ───────────────────────────────────────────────────────────────────────────────────────

def portal_segment(h, w, sm, licht, z_boden, z_kaempfer, band=None, stufen=3, ring=0.18, tiefe_ring=0.09, doppel=False, mit_tuer=True,
                   tuer_tief=0.12, stufe_band=None):
    """Portal mit stumpfem Bogen an der Wand `w` bei sm: lichte Breite `licht`, Boden z_boden, Kaempfer z_kaempfer (Scheitel + 0,25 x licht). Liefert die
    Oeffnung (s0, s1, z0, z1), die in die Mauer geschnitten werden muss (bis zum Scheitel); die Zwickel zwischen Bogen und Rechteck, Gewaende (Ring mit
    Pfeilern), Laibung, Tuerblatt (doppel: zwei Fluegel; Bretter, Eisenbaender, Nagelkoepfe) und die Stufen baut diese Funktion."""
    band = band or LICHT
    stufe_band = stufe_band or LICHT
    s0, s1 = sm - licht / 2, sm + licht / 2
    pf, r, dz = segment_form(licht)
    z_top = z_kaempfer + pf
    n = 8
    bogen = segment_punkte(sm, z_kaempfer, licht, n)
    uvb = _uv(h, band)
    innen = w.innen(z_kaempfer)
    for ecke, kurve in (((s0, z_top), bogen[:n // 2 + 1]), ((s1, z_top), bogen[n // 2:][::-1])):
        pts2 = [ecke] + kurve
        for (a, c), (a2, c2) in zip(pts2[1:-1], pts2[2:]):
            h.vieleck(STEIN, [w.P(*ecke, 0.0), w.P(a, c, 0.0), w.P(a2, c2, 0.0)], [uvb(*ecke), uvb(a, c), uvb(a2, c2)], weg_von=innen)
    for (a0, c0), (a1, c1) in zip(bogen[:-1], bogen[1:]):
        pts = [w.P(a0, c0, 0.0), w.P(a1, c1, 0.0), w.P(a1, c1, -w.tiefe), w.P(a0, c0, -w.tiefe)]
        h.vieleck(STEIN, pts, [uvb(a0, c0), uvb(a1, c1), uvb(a1, c1 + 0.03), uvb(a0, c0 + 0.03)], weg_von=w.P(sm, z_boden + 0.5, -w.tiefe / 2))
    for s_, nach in ((s0, 1), (s1, -1)):
        pts = [w.P(s_, z_boden, 0.0), w.P(s_, z_kaempfer, 0.0), w.P(s_, z_kaempfer, -w.tiefe), w.P(s_, z_boden, -w.tiefe)]
        h.vieleck(STEIN, pts, [uvb(0, 0), uvb(0, 0.2), uvb(0.3, 0.2), uvb(0.3, 0)], zu=w.P(sm, (z_boden + z_kaempfer) / 2, -w.tiefe / 2))
    segment_ring(h, w, sm, z_kaempfer, licht, breite=ring, tiefe=tiefe_ring, band=band, n=n, pfeiler=z_kaempfer - z_boden + 0.02)
    TL.wkasten(h, w, sm - 0.10, sm + 0.10, 0.0, tiefe_ring + 0.03, z_top + ring * 0.9 + 0.01, z_top + ring + 0.10, band, laengs="z")            # Schlussstein
    if not mit_tuer:
        return (s0, s1, z_boden, z_top)
    tief = tuer_tief
    v0, v1, mm = h.baender["planken"]
    fluegel = [(s0, s1)] if not doppel else [(s0, sm - 0.02), (sm + 0.02, s1)]
    for fa, fb in fluegel:
        fach = max(3, int(round((fb - fa) / 0.24)))
        for i in range(fach):
            a, b = fa + i * (fb - fa) / fach, fa + (i + 1) * (fb - fa) / fach
            top = lambda x: segment_hoehe(x, sm, z_kaempfer, licht)
            pts = [w.P(a, z_boden, -tief), w.P(b, z_boden, -tief), w.P(b, top(b), -tief), w.P(a, top(a), -tief)]
            u = (i * 0.29) % 1
            h.vieleck(HOLZ, pts, [(u, v1), (u, v0), (u + (top(a) - z_boden) / mm, v0), (u + (top(b) - z_boden) / mm, v1)][:4], zu=w.P(sm, z_boden + 1, 1.0))
        for z in (z_boden + 0.40, z_boden + 0.95, z_kaempfer - 0.05):
            h.rechteck(STEIN, w.P(fa + 0.03, z - 0.05, -tief + 0.012), w.ev, EZ, fb - fa - 0.06, 0.10, "eisen", zu=w.P(sm, z, 1.0))
        for k in range(4 if doppel else 3):                                                    # Nagelkoepfe auf dem mittleren Band
            xn = fa + 0.16 + k * ((fb - fa - 0.32) / (3 if doppel else 2))
            TL.wkasten(h, w, xn - 0.025, xn + 0.025, -tief + 0.014, -tief + 0.045, z_boden + 0.95 - 0.025, z_boden + 0.95 + 0.025, "eisen", ohne=("-z",))
    if doppel:                                   # Mittelfuge und Ringgriffe
        h.rechteck(STEIN, w.P(sm - 0.02, z_boden, -tief + 0.014), w.ev, EZ, 0.04, z_kaempfer + pf * 0.7 - z_boden, "eisen", zu=w.P(sm, z_boden + 1, 1.0))
        for sx in (-0.18, 0.18):
            TL.wkasten(h, w, sm + sx - 0.05, sm + sx + 0.05, -tief + 0.01, -tief + 0.05, z_boden + 0.88, z_boden + 0.98, "eisen", ohne=("-z",))
    else:
        h.rechteck(STEIN, w.P(s1 - 0.28, z_boden + 0.65, -tief + 0.012), w.ev, EZ, 0.14, 0.15, "eisen", zu=w.P(sm, z_boden + 1, 1.0))
    for k in range(stufen):
        TL.wkasten(h, w, s0 - 0.25 - 0.08 * k, s1 + 0.25 + 0.08 * k, 0.0, 0.30 * (k + 1), z_boden * (stufen - k - 1) / stufen, z_boden * (stufen - k) / stufen,
                   stufe_band, ohne=("-z",), laengs=w.laengs)
    return (s0, s1, z_boden, z_top)


def tunnel_segment(h, w, sm, licht, z_boden, z_kaempfer, laenge, band=None, boden_band=None):
    """Durchfahrt hinter einem Portal mit stumpfem Bogen (mit_tuer=False): Pfostenwaende in Lagen des dunklen Quaders, Gewoelbe, Pflaster."""
    band = band or DUNKEL
    boden_band = boden_band or LICHT
    r = licht / 2
    v0, v1, m = h.baender[band]
    mitte = w.P(sm, z_boden + 1.0, -laenge / 2)
    kurs = (v1 - v0) * m
    for s_ in (sm - r, sm + r):
        z = z_boden
        while z < z_kaempfer - 1e-4:
            zn = min(z + kurs, z_kaempfer)
            vv = v1 - (zn - z) / kurs * (v1 - v0)
            pts = [w.P(s_, z, -w.tiefe), w.P(s_, z, -laenge), w.P(s_, zn, -laenge), w.P(s_, zn, -w.tiefe)]
            u = (z * 3.1) % 1
            h.vieleck(STEIN, pts, [(u, v1), (u + (laenge - w.tiefe) / m, v1), (u + (laenge - w.tiefe) / m, vv), (u, vv)], zu=mitte)
            z = zn
    bogen = segment_punkte(sm, z_kaempfer, licht, 8)
    for k, ((a0, c0), (a1, c1)) in enumerate(zip(bogen[:-1], bogen[1:])):
        pts = [w.P(a0, c0, -w.tiefe), w.P(a0, c0, -laenge), w.P(a1, c1, -laenge), w.P(a1, c1, -w.tiefe)]
        u = (k * 0.17) % 1
        h.vieleck(STEIN, pts, [(u, v1 - 0.1 * (v1 - v0)), (u + (laenge - w.tiefe) / m, v1 - 0.1 * (v1 - v0)), (u + (laenge - w.tiefe) / m, v0 + 0.1 * (v1 - v0)),
                               (u, v0 + 0.1 * (v1 - v0))], zu=mitte)
    b0, b1, bm = h.baender[boden_band]
    pts = [w.P(sm - r, z_boden, -w.tiefe), w.P(sm + r, z_boden, -w.tiefe), w.P(sm + r, z_boden, -laenge), w.P(sm - r, z_boden, -laenge)]
    h.vieleck(STEIN, pts, [(0, b1), (2 * r / bm, b1), (2 * r / bm, b0), (0, b0)], zu=w.P(sm, z_boden + 5, -laenge / 2))


def fallgitter(h, w, sm, licht, z_kaempfer, z_unten, tief=0.28):
    """Fallgitter im Torbogen, halb gehoben: Eisenstaebe alle 0,17 m von der Bogenhoehe bis z_unten (spitze Enden: Staebe enden in kleinen Pyramiden), drei
    Querstaebe. Steht `tief` hinter der Torflaeche."""
    n = int(licht / 0.17)
    x0 = sm - licht / 2 + (licht - (n - 1) * 0.17) / 2
    for k in range(n):
        x = x0 + k * 0.17
        top = segment_hoehe(x, sm, z_kaempfer, licht) + 0.05
        TL.wkasten(h, w, x - 0.02, x + 0.02, -tief, -tief - 0.04, z_unten + 0.10, top, "eisen", stoff="Eisen", ohne=("-z", "+z"), laengs="z")
        p = [w.P(x - 0.02, z_unten + 0.10, -tief), w.P(x + 0.02, z_unten + 0.10, -tief), w.P(x + 0.02, z_unten + 0.10, -tief - 0.04), w.P(x - 0.02, z_unten + 0.10, -tief - 0.04)]
        sp = w.P(x, z_unten - 0.04, -tief - 0.02)
        for i in range(4):
            h.vieleck("Eisen", [p[i], p[(i + 1) % 4], sp], [(0.1, 0.2), (0.2, 0.2), (0.15, 0.1)], weg_von=w.P(x, z_unten + 0.3, -tief - 0.02))
    for z in (z_unten + 0.25, z_unten + 0.75, z_kaempfer - 0.05):
        TL.wkasten(h, w, sm - licht / 2 + 0.03, sm + licht / 2 - 0.03, -tief + 0.045, -tief - 0.085, z - 0.025, z + 0.025, "eisen", stoff="Eisen", laengs="x", ohne=("-z",))


def hammer_ring(h, w, sm, zm, r, tiefe=0.08, band=None, n=12):
    """Ring (Reliefband, aussen r) mit gekreuztem Schlaegel und Eisen (Stiele 5 cm, Koepfe 9 und 14 cm), die Zeichen der Bergleute; Mitte (sm, zm)."""
    band = band or LICHT
    uv = _uv(h, band)
    ri = r - 0.11
    aussen = [(sm + r * math.cos(2 * math.pi * k / n), zm + r * math.sin(2 * math.pi * k / n)) for k in range(n + 1)]
    innen = [(sm + ri * math.cos(2 * math.pi * k / n), zm + ri * math.sin(2 * math.pi * k / n)) for k in range(n + 1)]
    hinten = w.P(sm, zm, -1.0)
    v0 = h.baender[band][0]
    for k in range(n):
        q = [aussen[k], aussen[k + 1], innen[k + 1], innen[k]]
        h.vieleck(STEIN, [w.P(a, b, tiefe) for a, b in q], [uv(a, b) for a, b in q], weg_von=hinten)
        for (a0, b0), (a1, b1), nach in ((aussen[k], aussen[k + 1], 1), (innen[k + 1], innen[k], -1)):
            pts = [w.P(a0, b0, 0.0), w.P(a1, b1, 0.0), w.P(a1, b1, tiefe), w.P(a0, b0, tiefe)]
            mt = w.P((a0 + a1) / 2 - nach * (a0 + a1 - 2 * sm) * 0.1, (b0 + b1) / 2 - nach * ((b0 + b1) / 2 - zm) * 0.1, tiefe / 2)
            h.vieleck(STEIN, pts, [(0, v0), (0.1, v0), (0.1, v0 + 0.02), (0, v0 + 0.02)], weg_von=mt)
    d = ri * 0.80
    st = lambda a, b, dick: h.stab(STEIN, w.P(a[0], a[1], tiefe * 0.5), w.P(b[0], b[1], tiefe * 0.5), dick, band, breite=dick, kappen=True, oben=w.nv)
    st((sm - d, zm - d), (sm + d, zm + d), 0.05)
    st((sm - d, zm + d), (sm + d, zm - d), 0.05)
    st((sm + d * 0.40, zm + d * 1.05), (sm + d * 1.05, zm + d * 0.40), 0.14)         # Kopf des Schlaegels
    st((sm - d * 0.50, zm + d * 1.00), (sm - d * 1.00, zm + d * 0.50), 0.09)        # Schneide des Eisens


# ── Dach ────────────────────────────────────────────────────────────────────────────────────────────────────────────

LAGE_Z = 0.24


def _zeilen(d, stoff, p0, p1, q0, q1, saat, weg, lage=LAGE_Z, stufe=0.03, band="stroh"):
    """Dachflaeche in Ziegellagen zwischen der Traufkante p0-p1 und der Firstkante q0-q1 (q0 = q1: Dreieck): je Lage eine Flaeche und die schmale Stirn."""
    v0, v1, m = d.baender[band]
    n = max(1, round(((q0 + q1) / 2 - (p0 + p1) / 2).length / lage))
    nrm = (p1 - p0).cross(q0 - p0)
    if nrm.length < 1e-9: nrm = (p1 - p0).cross(q1 - p0)
    nrm = nrm.normalized()
    if nrm.z < 0: nrm = -nrm
    u0 = d.zufall.random()
    hub = nrm * stufe
    for k in range(n):
        t0, t1 = k / n, (k + 1) / n
        a0, b0 = p0.lerp(q0, t0), p1.lerp(q1, t0)
        a1, b1 = p0.lerp(q0, t1), p1.lerp(q1, t1)
        uu = u0 + 0.37 * k
        lu = (b0 - a0).length / m
        if (b1 - a1).length < 1e-6:
            d.vieleck(stoff, [a0 + hub, b0 + hub, a1], [(uu, v1), (uu + lu, v1), (uu + lu / 2, v0 + (v1 - v0) * 0.5)], weg_von=weg)
        else:
            lu2 = (b1 - a1).length / m
            d.vieleck(stoff, [a0 + hub, b0 + hub, b1, a1], [(uu, v1), (uu + lu, v1), (uu + (lu + lu2) / 2, v0), (uu + (lu - lu2) / 2, v0)], weg_von=weg)
        d.vieleck(stoff, [a0, b0, b0 + hub, a0 + hub], [(uu, v1 - (v1 - v0) * 0.5), (uu + lu, v1 - (v1 - v0) * 0.5), (uu + lu, v1 - (v1 - v0) * 0.55), (uu, v1 - (v1 - v0) * 0.55)], weg_von=weg + EZ * 30)


def walmdach(d, x0, x1, y0, y1, zt, neigung, ueber=0.35, dick=0.10, stoff=SCHIEFER, first=FIRST):
    """Walmdach (alle vier Seiten gleich geneigt, `neigung` = tan) ueber der Mauerlinie x0..x1 x y0..y1, Traufhoehe zt (Oberkante der Waende), Ueberstand
    `ueber`. Der First liegt in der Mitte der laengeren Seite (x-Richtung, wenn x laenger). Gibt (z_first, (xa, xb, ym)) zurueck (Firstpunkte)."""
    ym = (y0 + y1) / 2
    hd = (y1 - y0) / 2
    zr = zt + hd * neigung + dick
    ze = zt - ueber * neigung + dick
    ex0, ex1, ey0, ey1 = x0 - ueber, x1 + ueber, y0 - ueber, y1 + ueber
    E = lambda x, y: Vector((x, y, ze))
    R0, R1 = Vector((x0 + hd, ym, zr)), Vector((x1 - hd, ym, zr))
    weg = Vector(((x0 + x1) / 2, ym, zt - 4.0))
    _zeilen(d, stoff, E(ex0, ey0), E(ex1, ey0), R0, R1, 0, weg)                  # vorn
    _zeilen(d, stoff, E(ex1, ey0), E(ex1, ey1), R1, R1, 1, weg)                  # rechts (Dreieck)
    _zeilen(d, stoff, E(ex1, ey1), E(ex0, ey1), R1, R0, 2, weg)                  # hinten (Kante laeuft von rechts nach links)
    _zeilen(d, stoff, E(ex0, ey0), E(ex0, ey1), R0, R0, 3, weg)                  # links (Dreieck)
    # Untersicht des Ueberstands (Bretter) und Stirn der Deckung
    v0p, v1p, _ = d.baender["planken"]
    zw = zt - dick
    for (a, b, c, dd) in ((E(ex0, ey0), E(ex1, ey0), Vector((x1, y0, zt)), Vector((x0, y0, zt))), (E(ex1, ey0), E(ex1, ey1), Vector((x1, y1, zt)), Vector((x1, y0, zt))),
                          (E(ex1, ey1), E(ex0, ey1), Vector((x0, y1, zt)), Vector((x1, y1, zt))), (E(ex0, ey1), E(ex0, ey0), Vector((x0, y0, zt)), Vector((x0, y1, zt)))):
        a_, b_ = a - EZ * dick, b - EZ * dick
        d.vieleck(HOLZ, [a_, b_, c, dd], [(0, v1p), (1.5, v1p), (1.5, v0p), (0, v0p)], zu=Vector(((x0 + x1) / 2, ym, zt - 6.0)))
        d.vieleck(stoff, [a_, b_, b, a], [(0, 0.24), (2, 0.24), (2, 0.25), (0, 0.25)], weg_von=Vector(((x0 + x1) / 2, ym, ze)))
    # Firstblech: First und vier Grate als schlanke Prismen
    fb = lambda a, b, dicke, breite: d.stab(first, a + EZ * 0.04, b + EZ * 0.04, dicke, "stroh", breite=breite, oben=EZ)
    fb(R0, R1, 0.18, 0.28)
    for e, r in ((E(ex0, ey0), R0), (E(ex1, ey0), R1), (E(ex1, ey1), R1), (E(ex0, ey1), R0)):
        p = e.lerp(r, 0.04)
        fb(p, r, 0.14, 0.20)
    return zr, (R0.x, R1.x, ym)


def pultdach(d, x0, x1, y0, y1, z_vorn, z_hinten, ueber=0.30, dick=0.10, stoff=SCHIEFER, first=FIRST):
    """Pultdach: Traufe vorn (y0, Hoehe z_vorn = Oberkante der Vorderwand) und Anschluss hinten (y1, z_hinten = Oberkante der Rueckwand); seitlicher
    Ueberstand `ueber`. Flaeche in Ziegellagen von vorn nach hinten, vorn ueberstehend."""
    zs = (z_hinten - z_vorn) / (y1 - y0)
    zf = lambda y: z_vorn + (y - y0) * zs + dick
    P = lambda x, y: Vector((x, y, zf(y)))
    weg = Vector(((x0 + x1) / 2, (y0 + y1) / 2, z_vorn - 4.0))
    ya = y0 - ueber
    _zeilen(d, stoff, P(x0 - ueber, ya), P(x1 + ueber, ya), P(x0 - ueber, y1 + 0.1), P(x1 + ueber, y1 + 0.1), 0, weg)
    v0p, v1p, _ = d.baender["planken"]
    a, b = P(x0 - ueber, ya) - EZ * dick, P(x1 + ueber, ya) - EZ * dick
    c, e = Vector((x1 + ueber, y0, z_vorn)), Vector((x0 - ueber, y0, z_vorn))
    d.vieleck(HOLZ, [a, b, c, e], [(0, v1p), (1.5, v1p), (1.5, v0p), (0, v0p)], zu=Vector(((x0 + x1) / 2, (y0 + y1) / 2, z_vorn - 6.0)))
    d.vieleck(stoff, [a, b, P(x1 + ueber, ya), P(x0 - ueber, ya)], [(0, 0.24), (2, 0.24), (2, 0.25), (0, 0.25)], weg_von=Vector(((x0 + x1) / 2, (y0 + y1) / 2, z_vorn)))
    # Seitenstirn (Dachkante an den Enden): Prisma entlang der Schraege
    for xs in (x0 - ueber, x1 + ueber):
        p0, p1 = P(xs, ya), P(xs, y1 + 0.1)
        d.stab(first, p0 - EZ * 0.05, p1 - EZ * 0.05, 0.10, "stroh", breite=0.10, oben=EZ)
    d.stab(first, P(x0 - ueber, y1 + 0.1) + EZ * 0.02, P(x1 + ueber, y1 + 0.1) + EZ * 0.02, 0.12, "stroh", breite=0.30, oben=EZ)
    return zf(y1)


# ── Turm (Risalit) ──────────────────────────────────────────────────────────────────────────────────────────────────

def eckquader(h, W, z0, z1, gurte=(), nur=("vorn", "hinten", "links", "rechts"), sperr=(), lage=0.45, band=None):
    """Eckquader (Laeufer und Binder im Wechsel, 4 cm vor der Mauer) an den Ecken der Waende W ({"vorn", "hinten", "links", "rechts"} -> Wand) zwischen
    z0 und z1; auf den Gurten stehen keine Quader (deckungsgleiche Flaechen). `sperr`: Eckzeichen ("vorn_links", ...), an denen keiner steht."""
    band = band or LICHT
    z, i = z0, 0
    while z < z1 - 0.30:
        zn = min(z + lage, z1 - 0.20)
        if any(z < zg + 0.09 and zn > zg - 0.06 for zg in gurte):
            z, i = zn, i + 1
            continue
        lang = 0.55 if i % 2 == 0 else 0.28
        kurz = 0.28 if i % 2 == 0 else 0.55
        for name in ("vorn", "hinten"):
            if name not in nur: continue
            w = W[name]
            for links in (True, False):
                if f"{name}_{'links' if links else 'rechts'}" in sperr: continue
                a, b = (0.0, lang) if links else (w.breite - lang, w.breite)
                TL.wkasten(h, w, a, b, 0.0, 0.04, z + 0.01, zn - 0.01, band, laengs=w.laengs)
        for name in ("links", "rechts"):
            if name not in nur: continue
            w = W[name]
            for vorn in (True, False):
                if f"{name}_{'vorn' if vorn else 'hinten'}" in sperr: continue
                a, b = (0.04, kurz) if vorn else (w.breite - kurz, w.breite - 0.04)
                TL.wkasten(h, w, a, b, 0.0, 0.04, z + 0.01, zn - 0.01, band, laengs=w.laengs)
        z, i = zn, i + 1


def eckturm(H, x0, x1, y0, y1, traufe, sockel, gurte, schlitze, sperr=()):
    """Quadratischer Turm (Risalit) mit Sockel, Eckquadern, Gurten, Schiessscharten (je (Wandname, Mitte s, z0, z1)), Kragsteinfries und Zinnenkranz mit
    Plattform. Haengt seine Flaechen an die Teile Haus (H.h) und baut Scheiben fuer die Schlitze; Rueckgabe: dict der vier Waende."""
    h = H.h
    b, t = x1 - x0, y1 - y0
    W = {"vorn": Wand((x0, y0), (1, 0), b, (0, -1)), "hinten": Wand((x0, y1), (1, 0), b, (0, 1)),
         "links": Wand((x0, y0), (0, 1), t, (-1, 0)), "rechts": Wand((x1, y0), (0, 1), t, (1, 0))}
    for name, w in W.items():
        oeff = []
        for (n_, sm, z0, z1) in schlitze:
            if n_ == name: oeff.append((sm - 0.09, sm + 0.09, z0, z1))
        TL.steinwand(h, w, -0.10, sockel, [], band=DUNKEL, kurs=None, laibung=False)
        TL.steinwand(h, w, sockel, traufe, oeff, band=DUNKEL, kurs=None, laibung=True)
        sockelgesims(h, w, -0.04, w.breite + 0.04, sockel - 0.14, sockel, vor=0.08, band=LICHT)
        for zg in gurte:
            TL.gesims(h, w, -0.04, w.breite + 0.04, zg - 0.06, zg + 0.09, vor=0.06, band=LICHT)
        kragsteine(h, w, -0.04, w.breite + 0.04, traufe - 0.02, abstand=0.62)
        for (n_, sm, z0, z1) in schlitze:
            if n_ == name:
                from wohnhaus_s45_teile import Fenster
                H.fenster.append(("eckturm", Fenster(w, [(sm - 0.09, sm + 0.09)], z0, z1, "fenster", ohne_gewaende=True, ohne_kreuz=True, tief=0.11)))
                TL.wkasten(h, w, sm - 0.17, sm - 0.09, 0.0, 0.04, z0 - 0.04, z1 + 0.04, LICHT, laengs="z", ohne=("-z", "+z"))
                TL.wkasten(h, w, sm + 0.09, sm + 0.17, 0.0, 0.04, z0 - 0.04, z1 + 0.04, LICHT, laengs="z", ohne=("-z", "+z"))
                TL.wkasten(h, w, sm - 0.17, sm + 0.17, 0.0, 0.05, z1 + 0.0, z1 + 0.10, LICHT, laengs="x")
                TL.wkasten(h, w, sm - 0.17, sm + 0.17, 0.0, 0.05, z0 - 0.10, z0 - 0.0, LICHT, laengs="x")
    eckquader(h, W, sockel, traufe - 0.40, gurte, sperr=sperr)
    # Plattform und Zinnenkranz (Kragsteine tragen die Bruestung: aussen 18 cm vor)
    v0, v1, m = h.baender[LICHT]
    h.vieleck(STEIN, [(x0, y0, traufe), (x1, y0, traufe), (x1, y1, traufe), (x0, y1, traufe)],
              [(0, v1), (b / m, v1), (b / m, v1 - (v1 - v0) * 0.9), (0, v1 - (v1 - v0) * 0.9)], zu=(x0, y0, traufe + 9))
    for name, w in W.items():
        zinnenkranz(h, w, -0.04 if name in ("vorn", "hinten") else 0.28, w.breite + 0.04 if name in ("vorn", "hinten") else w.breite - 0.28, traufe, 0.28, raus=0.04)
    return W
