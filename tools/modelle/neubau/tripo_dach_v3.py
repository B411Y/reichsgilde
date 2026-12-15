"""Tripo-Strohdach 1:1 auf unser Zeilenhaus, Weg v3 (Nutzer 07.12.2026: Dach muss ueberstehen wie das alte, keine Luecken, Fachwerk-Wandkopf sichtbar).

    blender -b --python tools/modelle/neubau/tripo_dach_v3.py -- [--satz=mensch_s1] [--modul=k_g6] [--ohne-export]

Wie v2 (tripo_dach_v2.py): das Dach der Rohdatei als EIN Stueck, nur verschoben und achsweise gestreckt, Ecken, Dreiecke, UV, Normalen der Rohdatei.
Anders:
  * Der Saum (die gerade Kante des Strohs, Mittel der Streifen entlang Traufe und Ortgang) liegt auf dem Rand des alten Dachs: Traufe 6 cm von der
    Parzellengrenze (Ueberstand 19 cm ueber die Wand wie beim alten Dach), Ortgang 0,30 m ueber die Wand vorn und hinten. Nicht mehr die aeussersten
    Halmspitzen (v2: Saum nur 15 cm ueber der Wand).
  * Hoehe: das Dach sitzt auf unseren Bohlen (Unterseite des Dachs, 2. Perzentil der Ecken, auf der Bohlenebene), nicht darunter; der Wandkopf mit dem
    obersten Fachwerkbalken bleibt sichtbar wie beim alten Haus.
  * Der Tripo-Schornstein faellt weg (unser Bruchstein-Schornstein des Moduls bleibt). Die Luecke im Stroh darunter schliesst ein Flicken aus kopierten
    Dreiecken der Nachbarschaft (gleiche Ebene, gleiche UV), das Dach bleibt sonst unveraendert.
Mit `--fassung=v3c` (Teamleiter 07.12.2026, nach dem Prueferurteil zu v3b): zusaetzlich wird das Stroh an beiden Ortgaengen mit einer geraden Ebene parallel zur
Giebelwand abgeschnitten (Schnitt 2 cm ausserhalb des alten Dachrands, Ueberstand 0,32 m ueber die Wand statt 0,30 m alt; das Brett steht 5 cm davor) und die Schnittkante mit einem Ortgangbrett
aus Holz verdeckt, das dem Umriss des Querschnitts folgt (von der Unterkante des Strohs bis ueber den First, kein Kasten); Traufe, Flaeche, Textur und Polygonform sonst
unveraendert.

Mit --fassung=v3i: geschlossene Hülle mit umlaufender Traufwulst, Gesims und zwei separat abgetasteten Detailstufen.

Schreibt `strohdach_<satz>_v3.glb` (Knoten `<modul>_dach`, `<modul>_dach_fern`); mit `--fassung=v3b` (Teamleiter 07.12.2026) zusaetzlich:
  * der Firstbalken endet mit dem Saum (graue Dreiecke des Tripo-Firsttroges ausserhalb des Saums fallen weg, kein dunkler Klotz vor dem Giebel);
  * am Ortgang bleibt das Stroh ueber der Oberkante der Giebelwand (Strohecken, die tiefer als die Wandkante + 5 cm haengen, werden auf diese Linie gehoben):
    der oberste Giebelbalken und das Fachwerk im Giebel bleiben sichtbar wie beim alten Dach;
  * Stirnbretter und Deckel mit dem dunklen Holz der Tripo-Textur belegt (Holzbrett statt gekacheltem Stroh, Ausschnitt je Stueck verschoben).
"""
import math
from dataclasses import dataclass
import os
import sys

import numpy as np

HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HIER)
import tripo_dach as T                                    # noqa: E402
import tripo_dach_v2 as V2                                # noqa: E402

HEM_X = 0.02            # Saum der Traufe: Abstand zur Parzellengrenze (alt: 0,064; die Bohlenkante liegt bei 0,064, der Saum muss ueber sie hinausreichen)
GERADE = False         # v3c: Oberkante des Ortgangbretts gerade (Dachlinie plus fester Zuschlag)
HEM_Y_C = 0.45          # v3c
HEM_Y_G = 0.14          # v3g: Dach weiter vor als v3f; gemessen fester Rand der Wulst rund 0,58 bis 0,60 m vor der Wand, Gesims rund 0,47 m
HEM_Y_F = 0.0           # v3f: Saum der Originalkante auf der alten Dachkante (0,30 m), Wulst davor: aeusserster fester Rand rund 0,40 m
HEM_Y = 0.12            # Saum des Ortgangs: Zugabe ueber das alte Dach (alt: Ortgang 0,30 ueber die Wand; die Bohlenkante liegt dort)
LIFT_PERZ = 2           # Perzentil der Ecken, das auf der Bohlenebene liegt
DECKEL_ABSTAND = 0.30   # Normalabstand des Deckels ueber den Bohlen (m)
DECKEL_BREITE = 0.9     # Breite des Deckels hangaufwaerts bzw. am Ortgang nach innen (m)
BOHLEN_ABSTAND = 0.01   # m ueber dem Wandkopf


def saum(P, achse, vorzeichen, mitte=0.0, breite=0.04):
    """Saum des Strohs: je Streifen (Breite `breite`) quer zur Achse die aeusserste Ecke in Richtung `vorzeichen`, davon der Median.
    Rueckgabe: (Median, naechste Spitze, weiteste Spitze) als Koordinaten auf der Achse; `mitte` trennt die beiden Seiten."""
    q = P[vorzeichen * (P[:, achse] - mitte) > 0]
    quer = 1 - achse
    bins = np.arange(q[:, quer].min(), q[:, quer].max(), breite)
    h = []
    for bn in bins:
        m = (q[:, quer] >= bn) & (q[:, quer] < bn + breite)
        if m.sum() > 3: h.append(q[m, achse].max() if vorzeichen > 0 else q[m, achse].min())
    h = np.array(h)
    return float(np.median(h)), float(h.min() if vorzeichen > 0 else h.max()), float(h.max() if vorzeichen > 0 else h.min())



def holz_feld(px, uv, sel, trim_pfad, breite=512, hoehe=256, rand=10):
    """v3d: ein Feld mit UNSERER Balkentextur (Band balken_c des Trim-Atlas, Fachwerkholz) in einer freien Stelle der Tripo-Textur (nicht von Dachdreiecken belegt).
    Rueckgabe: neues Bild (h, w, 3), Rechteck (u0, u1, v0, v1) in UV."""
    import bpy
    h, w = px.shape[:2]
    belegt = np.zeros((h, w), bool)
    for t in np.where(sel)[0]:
        q = uv[t] * np.array([w, h])
        x0, x1 = int(q[:, 0].min()) - 2, int(q[:, 0].max()) + 3
        y0, y1 = int(q[:, 1].min()) - 2, int(q[:, 1].max()) + 3
        gx, gy = np.meshgrid(np.arange(max(x0, 0), min(x1, w)), np.arange(max(y0, 0), min(y1, h)))
        a, b, c = q
        d = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if abs(d) < 1e-9:
            belegt[gy, gx] = True; continue
        l1 = ((b[1] - c[1]) * (gx - c[0]) + (c[0] - b[0]) * (gy - c[1])) / d
        l2 = ((c[1] - a[1]) * (gx - c[0]) + (a[0] - c[0]) * (gy - c[1])) / d
        m = (l1 >= -0.05) & (l2 >= -0.05) & (1 - l1 - l2 >= -0.05)
        belegt[gy[m], gx[m]] = True
    ii = np.zeros((h + 1, w + 1), np.int64)
    ii[1:, 1:] = belegt.cumsum(0).cumsum(1)
    best = None
    for y in range(0, h - hoehe - 2 * rand, 16):
        for x in range(0, w - breite - 2 * rand, 16):
            n = ii[y + hoehe + 2 * rand, x + breite + 2 * rand] - ii[y, x + breite + 2 * rand] - ii[y + hoehe + 2 * rand, x] + ii[y, x]
            if n == 0: best = (x + rand, y + rand); break
        if best: break
    if best is None: raise RuntimeError("kein freies Feld fuer die Balkentextur")
    x, y = best
    atlas = bpy.data.images.load(trim_pfad)
    aw, ah = atlas.size
    a = np.empty(aw * ah * 4, dtype=np.float32); atlas.pixels.foreach_get(a)
    a = a.reshape(ah, aw, 4)[..., :3]
    z0 = 13000                                                    # Zeilen des Bands balken_c (von unten gezaehlt: 12288 bis 14335)
    crop = a[z0:z0 + hoehe, 0:breite].copy()
    crop *= np.array([0.52, 0.32, 0.22], np.float32)              # in der Helligkeit und im Ton an das Fachwerkholz im Spiel angeglichen
    neu = px.copy(); neu[y:y + hoehe, x:x + breite] = np.clip(crop, 0, 1)
    print("HOLZFELD x %d y %d, mittlere Farbe %s" % (x, y, np.round(crop.reshape(-1, 3).mean(0), 3)))
    return neu, ((x + 4) / w, (x + breite - 4) / w, (y + 4) / h, (y + hoehe - 4) / h)


def fenster_passend(px, ziel, breite=0.10, hoehe=0.07, raster=0.02):
    """Strohfenster der Tripo-Textur, dessen mittlere Farbe der des Dachstrohs (ziel) am naechsten kommt, ohne Grau (Stein, Holz, dunkle Zellen)."""
    h, w = px.shape[:2]
    sat = (px.max(2) - px.min(2)) / np.maximum(px.max(2), 1e-3)
    grau = ((sat < 0.45) | (px.max(2) < 0.38)).astype(np.float32)
    best = None
    for grenze in (0.02, 0.05, 0.10, 0.2, 0.4):
      for v0 in np.arange(0.0, 1.0 - hoehe, raster):
        for u0 in np.arange(0.0, 1.0 - breite, raster):
            sl = (slice(int(v0 * h), int((v0 + hoehe) * h)), slice(int(u0 * w), int((u0 + breite) * w)))
            g = grau[sl].mean()
            if g > grenze: continue
            d = float(np.abs(px[sl].reshape(-1, 3).mean(0) - ziel).sum())
            if best is None or d < best[0]: best = (d, u0, v0)
      if best is not None: break
    d, u0, v0 = best
    print("STROHROLLE Fenster u %.2f v %.2f, Farbabstand zum Dachstroh %.3f" % (u0, v0, d))
    return (u0, u0 + breite, v0, v0 + hoehe)


@dataclass(frozen=True)
class Dachraster:
    ecke: int
    laengs: int
    quer: int
    raster: float           # entlang der Fasern
    abstand: float          # quer zu den Fasern
    first: int
    fern: bool
    saum: str               # rundum, giebel, strasse, traufe, ecke, querbau
    unterseite: int = 0


def huelle_v3i(vorlage, name, w, y0, y1, first, tg, fern, *, rasterung=None, zuschnitt=None):
    """Gemeinsame Haut für Deckung, Wulst und Gesims. Fernstufe direkt aus dem Relief."""
    import bpy
    from mathutils import Vector
    from mathutils.geometry import delaunay_2d_cdt
    from mathutils.bvhtree import BVHTree

    vorlage.calc_loop_triangles()
    punkte = np.array([v.co[:] for v in vorlage.vertices])
    tris = np.array([t.vertices[:] for t in vorlage.loop_triangles])
    baum = BVHTree.FromPolygons(punkte.tolist(), tris.tolist(), all_triangles=True)

    def treffer(x, y):
        return baum.ray_cast((x, y, first + 3), (0, 0, -1))

    # Rand gegen den Uhrzeigersinn, mit gemeinsamen Viertelkreisen an den vier Ecken.
    rand = []
    mitte = w / 2
    links, rechts = .25, w - .25
    # Rundung knapp vor dem Bohlenende beginnen, der Rand überdeckt die Ecke.
    y0, y1 = y0 - .003, y1 + .003
    ecken = [(rechts, y0), (rechts, y1), (links, y1), (links, y0)]
    g = rasterung or (Dachraster(6, 48, 38, .149, .149, 37, True, 'rundum', 16) if fern else
                      Dachraster(10, 94, 70, .121, .121, 93, False, 'rundum', 16))
    raster = g.raster
    for i, (x, y) in enumerate(ecken):
        a = (i - 1) * math.pi / 2
        for b in np.linspace(a, a + math.pi / 2, g.ecke, endpoint=False):
            rand.append((x, y, math.cos(b), math.sin(b)))
        u, v = ecken[(i + 1) % 4]
        n = g.laengs if i % 2 == 0 else g.quer
        for t in np.arange(n) / n:
            # Leicht versetzte Bündel, First und Ecken bleiben fest.
            if rasterung and i % 2 and n >= 4 and abs(abs(t - .5) * n - 1) < 1e-6 and w >= 2.:
                # Ein Stützpunkt auf jeder Schulter, auch bei weitem Randraster.
                t = .5 + math.copysign(min(.34 / abs(u - x), 1 / n), t - .5)
            elif t != 0 and (i % 2 == 0 or t != .5):
                t += .18 * math.sin(t * n * 2.137) / n
            rand.append((x + t * (u - x), y + t * (v - y), round(math.cos(a + math.pi / 2)), round(math.sin(a + math.pi / 2))))
    rand = np.array(rand)
    basis, normal = rand[:, :2], rand[:, 2:]
    n = len(rand)
    # Pro Zelle bevorzugt einen sichtbaren Originalpunkt, sonst einen Rasterpunkt.
    innen = {}
    zufall = np.random.default_rng(1160)
    for y in np.arange(y0 - .075, y1 + .10, g.abstand):
        for x in np.arange(mitte, rechts + .115, raster):
            for u in (x, w - x):
                innen[round((u - mitte) / raster), round(y / g.abstand)] = (u, y + zufall.uniform(-.009, .009))
    for x, y, z in punkte:
        if links - .105 < x < rechts + .105 and y0 - .105 < y < y1 + .105:
            k = round((x - mitte) / raster), round(y / g.abstand)
            if k[0] and k in innen:
                p = treffer(x, y)[0]
                if p and abs(p.z - z) < .004:
                    innen[k] = (x, y)
    ansatz = .1705
    saum = basis + ansatz * normal

    innen = [p for p in innen.values() if abs(p[0] - mitte) > .55]
    ablagen = [0, .12, .27, .45] if fern else [0, .06, .13, .22, .33, .45]
    if rasterung:
        ablagen = [0, .34] if g.fern else [0, .18, .45]
    ys = np.linspace(y0 - .098, y1 + .098, g.first)
    if rasterung and g.abstand > 1:
        # Der Rand selbst trägt schon die Enden der Firstlinie.
        ys = ys[1:-1]
    reihen = [(mitte + d, y) for y in ys for d in [-a for a in ablagen[:0:-1]] + ablagen]
    # Größere Dreiecke zwischen den Bündeln, feinere Schultern und Ecken.
    # Der äußere Ring bleibt für die gemeinsame Alpha-Kontur unverändert.
    if not fern and not rasterung:
        for u, v in list(innen):
            dist = min(u - links, rechts - u)
            ende = min(v - y0, y1 - v)
            if dist < .45 or ende < .62:
                u += math.copysign(raster / 2, mitte - u)
                v += math.copysign(raster / 2, (y0 + y1) / 2 - v)
                if abs(u - mitte) > .53:
                    reihen.append((u, v))
    xy = np.vstack([saum, np.asarray(innen).reshape(-1, 2), reihen])
    kanten = []
    if rasterung:
        # Am dünnen Raster würde die Delaunay-Diagonale teils die Kuppe
        # unterqueren. Die parallelen Linien halten die Rundung durchgehend.
        spalten = 2 * len(ablagen) - 1
        beginn = n + len(innen)
        kanten = [(i, i + spalten) for i in range(beginn, len(xy) - spalten)]
        enden = np.flatnonzero(abs(saum[:, 0] - mitte) < 1e-6)
        for ende in enden:
            reihe = beginn if saum[ende, 1] < y0 else len(xy) - spalten
            kanten.append((int(ende), reihe + spalten // 2))
    vs, _, fs, _, _, _ = delaunay_2d_cdt([Vector(v) for v in xy], kanten, [list(range(n))], 1, .003)
    xy, decke = np.array(vs), np.array(fs)
    assert np.allclose(xy[:n], saum, atol=1e-6)
    x, y = xy.T
    z0 = first - abs(x - mitte) * tg
    hoehen = [treffer(u, v)[0] for u, v in xy]
    h = np.array([p.z if p else 0 for p in hoehen]) - z0
    h = np.where((h < .22) | (h > .9), .52, h)
    # Einzelne Ausreißer der Vorlage bilden sonst Falten zwischen nahen
    # Rasterpunkten. Nur die Reliefhöhe filtern, das Gefälle bleibt erhalten.
    roh = h.copy()
    for i in range(0, len(xy), 96):
        feld = slice(i, i + 96)
        dist2 = (x[feld, None] - x)**2 + (y[feld, None] - y)**2
        gewicht = np.exp(-dist2 / (2 * .068**2))
        h[feld] = (gewicht * roh).sum(axis=1) / gewicht.sum(axis=1)

    # Die Dachfläche läuft über eine weiche Schulter bis in die Rundung.
    # An den Ecken überlagern sich beide Schultern. Die Mitte behält das gefilterte Relief.
    def weich(t):
        t = np.clip(t, 0, 1)
        return t * t * (3 - 2 * t)

    dx = abs(x - mitte)
    traufe = weich((dx - (mitte - .69)) / .60)
    ortgang = weich((.54 - np.minimum(y - y0, y1 - y)) / .68)
    ecke = traufe * ortgang
    randanteil = 1 - (1 - traufe) * (1 - ortgang)
    welle = (.034 * np.sin(12 * y + 8 * x) + .022 * np.cos(29 * x - 25 * y)
             + .021 * np.sin(42 * x + 51 * y))
    mantel = .601 + .10 * traufe + .076 * ortgang + .066 * ecke + .55 * welle
    h += (mantel - h) * randanteil
    # Die Oberseite trägt mehr Reet, besonders über Traufe und Ortgang.
    # Überlappende Schultern werden an den Ecken nur einmal aufgedickt.
    # Am Ortgang wächst der Randzuschlag von 12,8 auf 17,92 cm.
    h += .138 + .128 * (randanteil + .4 * ortgang)
    # Zwischen versetzten Bündeln liegen flache Mulden. Die Werte hängen
    # nur vom Ort ab, damit beide Detailstufen dieselben Lagen zeigen.
    def versatz(u, v, seed):
        gitter = np.random.default_rng(seed).uniform(-1., 1., (64, 64))
        a, b = np.floor(u).astype(int), np.floor(v).astype(int)
        s, t = weich(u - a), weich(v - b)
        zeile = (1 - s) * gitter[a, b] + s * gitter[a + 1, b]
        folge = (1 - s) * gitter[a, b + 1] + s * gitter[a + 1, b + 1]
        return (1 - t) * zeile + t * folge

    hang = x - mitte
    zug = y + .083 * np.sin(3.9 * hang + 2.8 * y) + .042 * np.cos(7.5 * y - 2. * hang)
    lagen = hang + .065 * np.sin(4.5 * y + hang)
    ruecken = versatz(zug / .32, lagen / .68, 871)
    senke = versatz(zug / .59, lagen / .37, 882)
    fein = versatz(zug / .21, lagen / .38, 893)
    mulde = versatz(zug / .87, lagen / .91, 926)
    # Zwei versetzte Lagen pro 1,85 m entlang des Gefälles. Die weiche
    # Vertiefung und ihr Schatten im Albedo teilen dieselbe Bogenlänge.
    schritte = hang[:, None] * ((np.arange(24) + .5) / 24)
    steigung = tg * schritte / np.hypot(schritte, .325)
    bogen = hang * np.sqrt(1 + steigung ** 2).mean(axis=1)
    hub = .155 * versatz(zug / .46, lagen / .86, 962)
    hub += .064 * versatz(zug / .22, lagen / .45, 969)
    bogen += hub * weich(dx / .64)
    abstand = np.abs((bogen + .4625) % .925 - .4625) - .4625
    kehle = np.exp(-(abstand / .10) ** 2)
    kehle *= .74 + .51 * versatz(zug / .55, lagen / .52, 954)
    sprung = .102 * ruecken + .047 * senke + .023 * fein + .033 * mulde
    sprung += (.025 - .109 * kehle) * weich(dx / .60)
    h += sprung * (1 - .39 * randanteil)
    # First mit breiterem Radius und sanfter Welle in Längsrichtung.
    zmax = first + .752 + .035 * ortgang
    zmin = first - (mitte - .25) * tg - .222115135
    radius = .325 + .035 * ortgang
    krone = zmax - tg * (np.hypot(dx, radius) - radius)
    krone += .052 * versatz(y / .45, np.zeros_like(y), 904) + .25 * sprung * weich(dx / .40)
    oben = z0 + h
    oben += (krone - oben) * weich((1.02 - dx) / .68)
    top = np.column_stack([xy, oben])
    innen_unten = [(mitte + u, v) for u in (-2.32, -1.16, 0, 1.16, 2.32) if abs(u) < mitte - .25
                    for v in np.linspace(y0 + .072, y1 - .072, g.unterseite)]
    grund = np.vstack([saum, np.asarray(innen_unten).reshape(-1, 2)])
    # Zwei ebene Sparrenflächen brauchen nur die gemeinsame Firstkante.
    # Bei Walm und Kehle bleiben Stützpunkte unter den schrägen Schnitten.
    naht = [] if innen_unten else [np.flatnonzero(abs(saum[:, 0] - mitte) < 1e-6).tolist()]
    unten, _, sohle, _, _, _ = delaunay_2d_cdt([Vector(v) for v in grund], naht, [list(range(n))], 1, .003)
    unten = np.array(unten)
    assert np.allclose(unten[:n], saum, atol=1e-6)
    boden = np.column_stack([unten, first + .01 - abs(unten[:, 0] - mitte) * tg])
    sohle = np.array(sohle)[:, ::-1]
    pos = [top, boden]
    flaechen = [decke, len(xy) + sohle]

    # Meter über das gerundete Gefälle integrieren. Ein UV-Paar pro Punkt,
    # auch auf der Firstlinie. U entlang des Firsts, V in Faserrichtung.
    # Zum Ortgang hin die Fasern schon vor der Traufe auffächern.
    seite = np.sign(y - (y0 + y1) / 2)
    faecher = weich((1.10 - np.minimum(y - y0, y1 - y)) / 1.30)
    haut = np.column_stack([y - seite * faecher * weich((dx - 1.85) / 1.23) * .23, bogen])
    unter_uv = np.column_stack([unten[:, 1], (unten[:, 0] - mitte) * np.hypot(1, tg)])
    textur = [haut[decke], unter_uv[sohle]]

    # Gemeinsamer Rand mit wenigen Profilstreifen. Die Normalmap zeichnet die Halme.
    x, y = basis.T
    quer = abs(normal[:, 0])
    k = np.arange(n)
    folge = (k + 1) % n
    schritt = np.linalg.norm(saum - np.roll(saum, 1, axis=0), axis=1)
    bogen = np.cumsum(schritt)
    buendel = .5 + .27 * np.sin(bogen * 18) + .15 * np.cos(bogen * 34) + .08 * np.sin(bogen * 59)
    # Unabhängig vom feineren Dachraster die 7b-Kontur der Halmenden halten.
    alt = .178 if fern else .118
    reihen_alt = len(np.arange(y0 - .075, y1 + .10, alt))
    spalten_alt = len(np.arange(mitte, rechts + .115, alt))
    randzufall = np.random.default_rng(1160)
    randzufall.bit_generator.advance(2 * reihen_alt * spalten_alt)
    spitzen = randzufall.random(n) ** 2
    franse = .68 * buendel + .32 * spitzen
    breite = .384 + .152 * franse - quer * (.083 + .051 * franse)
    breite += .012 * np.sin(96 * bogen) + .008 * np.cos(137 * bogen)
    breite += ecke[:n] * (.076 - .065 * quer + .039 * np.sin(141 * bogen))
    breite = .56 * breite + .22 * (np.roll(breite, -1) + np.roll(breite, 1))
    # Äußerste Halme innerhalb derselben Hüllmaße wie im ersten Fix.
    for i, (u, v, r) in enumerate([(links, 2.4, .425724134), (rechts, 5.3, .416974545),
                                   (mitte + 1.3, y0, .73716099 if fern else .740059683),
                                   (mitte - 1.6, y1, .808745834)]):
        dist = (x - u) ** 2 + (y - v) ** 2
        breite += (r - breite) * np.exp(-(dist - dist.min()) / (.048 if i < 2 else .072))
    grenze = np.where(x < mitte, .425724134, .416974545)
    breite = np.minimum(breite, grenze / np.maximum(quer, .1))
    # Die zackige Tiefenlinie liegt vor der zurückgesetzten Unterseite.
    fuss = boden[:n, 2]
    tief = np.maximum(zmin, fuss + .061 - .21 * franse - .054 * ecke[:n])
    tief = np.where(quer > .98, zmin + .134 * (1 - franse), tief)
    tief = .72 * tief + .14 * (np.roll(tief, -1) + np.roll(tief, 1))
    tief -= tief.min() - zmin
    # Zwei zusätzliche Flächenzüge bilden eine schmale Falte. Unter den
    # transparenten Halmenden läuft das geschlossene, deckende Profil weiter.
    profil = [(.56, .075), (.90, .276), (.98, .65), (1., 1.), (.90, .68),
              (.75, .845), (.12, None), (0., None)]
    # Durchlaufende Bogenlänge, ganze Wiederholungen, keine Naht zur ersten Ecke.
    kontur = basis + normal * breite[:, None]
    strecke = np.linalg.norm(np.diff(np.vstack([kontur, kontur[0]]), axis=0), axis=1)
    # Am Nachbarn gehen die beiden Alpha-Streifen in das deckende
    # Profil über. Beide Enden der Falte bleiben mit der Hülle vernäht.
    sichtbar = {
        'rundum': np.ones(n, dtype=bool),
        'giebel': abs(normal[:, 1]) > .7,
        'strasse': normal[:, 1] < -.7,
        'traufe': quer > .7,
        'ecke': (normal[:, 0] > .7) | (normal[:, 1] < -.7),
        'querbau': normal[:, 1] < .7,
    }[g.saum]
    maske = []
    ringe = range(8) if not rasterung else ((1, 2, 3, 4, 7) if g.fern else (0, 2, 3, 4, 5, 7))
    teile = np.zeros(3, dtype=int)  # Ortgang, Traufe, Alpha-Saum
    u = np.r_[0., np.cumsum(strecke)] / strecke.sum() * round(strecke.sum() / 1.85)
    streifen = np.column_stack([u[:-1], u[:-1], u[1:], u[1:]])
    a = k
    vorher = top[:n]
    alt = haut[:n]
    richtung = normal[:, ::-1].copy()
    richtung[:, 0] *= .83
    richtung[:, 0] -= .16 * quer * seite[:n] * faecher[:n]
    for j in ringe:
        anteil, fall = profil[j]
        if j == len(profil) - 1:
            b = len(xy) + k
        else:
            abstand = ansatz + (breite - ansatz) * anteil
            ring = basis + normal * abstand[:, None]
            hoehe = fuss + .087 if fall is None else oben[:n] + (tief - oben[:n]) * fall
            b = sum(map(len, pos)) + k
            pos.append(np.column_stack([ring, hoehe]))
        if j in (3, 4):
            b = np.where(sichtbar, b, a)
        quad = np.column_stack([a, b, b[folge], a[folge]])
        schnitt = [[0, 1, 2], [0, 2, 3]]
        if j == 4:
            schnitt = [[0, 1, 3], [1, 2, 3]]
        dreiecke = quad[:, schnitt].reshape(-1, 3)
        aktiv = (dreiecke != np.roll(dreiecke, 1, axis=1)).all(axis=1)
        flaechen.append(dreiecke[aktiv])

        # Über die Rundung abwickeln. An den Ecken drehen die Randnormalen
        # stetig mit. Die einzige Schnittlinie liegt an der Unterseite.
        jetzt = boden[:n] if j == len(profil) - 1 else pos[-1]
        if j in (3, 4):
            jetzt = np.where(sichtbar[:, None], jetzt, vorher)
        weg = np.linalg.norm(jetzt - vorher, axis=1)
        weg = (.5 * weg + .25 * (np.roll(weg, -1) + np.roll(weg, 1)))
        neu = alt + richtung * weg[:, None]
        feld = np.stack([alt, neu, neu[folge], alt[folge]], axis=1)
        if j in (3, 4):
            # A der Albedo, Zeilen 736 bis 992. Beide Seiten nutzen dieselbe
            # Maske und Diagonale, auch über die vier gerundeten Ecken.
            v = np.array([288, 32, 32, 288]) / 1024
            if j == 4:
                v = v[[1, 0, 3, 2]]
            band = np.stack([streifen, np.broadcast_to(v, streifen.shape)], axis=2)
            maske.append(band[:, schnitt].reshape(-1, 3, 2)[aktiv])
            teile[2] += aktiv.sum()
        else:
            ort = np.repeat(quer < .7, 2)
            teile[:2] += [(aktiv & ort).sum(), (aktiv & ~ort).sum()]
        textur.append(feld[:, schnitt].reshape(-1, 3, 2)[aktiv])
        if j == 4:
            neu = ansatz_uv
        if j == 2:
            ansatz_uv = neu
        a, vorher, alt = b, jetzt, neu

    mesh = bpy.data.meshes.new(vorlage.name.removesuffix('_vorlage'))
    punkte = np.vstack(pos)
    if zuschnitt:
        zuschnitt(punkte, flaechen, textur, len(xy), len(boden))
    mesh.from_pydata(punkte.tolist(), [], np.vstack(flaechen).tolist())
    mesh.materials.append(vorlage.materials[0])
    mesh.uv_layers.new(name=vorlage.uv_layers.active.name).data.foreach_set('uv', (np.vstack(textur) / 1.85).astype('f').ravel())
    # Zweite UV nur für den Saum. (0, 1) wird im GLB zu (0, 0).
    # Die erste UV bleibt bis über den Ansatz der Fransen hinweg stetig.
    uv2 = np.zeros((len(mesh.polygons), 3, 2), dtype='f')
    uv2[:, :, 1] = 1.
    start = len(decke) + len(sohle) + ringe.index(3) * 2 * n
    uv2[start:start + teile[2]] = np.vstack(maske)
    mesh.uv_layers.new(name='Saum').data.foreach_set('uv', uv2.ravel())
    mesh.uv_layers.active_index = 0
    farbe = mesh.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER')
    rgba = np.ones((len(mesh.loops), 4), dtype='f')
    # Lineare Tönung je Bündel. Der Saum erbt den Wert der Dachkante,
    # die Unterseite bleibt neutral. Gleicher Wert an geteilten UVs.
    licht = .22 * ruecken + .13 * senke + .121 * mulde - .28 * kehle * weich(dx / .60)
    waerme = .085 * versatz(zug / .47, lagen / .64, 915)
    ton = np.column_stack([licht + waerme, licht, licht - waerme]) + .5
    ton = np.clip(ton, .04, .96)
    bodenton = np.full((len(boden), 3), .5)
    bodenton[:n] = ton[:n]
    werte = np.vstack([ton, bodenton] + [ton[:n]] * (len(ringe) - 1))
    rgba[:, :3] = werte[np.vstack(flaechen).ravel()]
    farbe.data.foreach_set('color', rgba.ravel())
    mesh.color_attributes.active_color = farbe
    mesh.color_attributes.default_color_name = 'Col'
    glatt = np.ones(len(mesh.polygons), dtype=bool)
    mesh.polygons.foreach_set('use_smooth', glatt)
    assert len(mesh.polygons) <= (9000 if fern else 18000)
    mesh.update()
    mesh.set_sharp_from_angle(angle=math.radians(52))
    firstband = int((dx[decke].mean(axis=1) <= .45).sum()) if 'hinterhaus' not in name else 0
    ort, trauf, fransen = teile
    print(name, len(mesh.polygons), 'Dreiecke', 'Feld', len(decke) - firstband, 'Fransen', fransen,
          'First', firstband, 'Ortgang', ort, 'Traufe', trauf, 'Unterseite', len(sohle))
    return mesh


def main():
    import bpy, bmesh
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    opt = dict((a[2:].split("=", 1) + ["1"])[:2] for a in args if a.startswith("--"))
    satz, modul = opt.get("satz", "mensch_s1"), opt.get("modul", "k_g6")
    fassung = opt.get("fassung", "v3")
    v3d = fassung == "v3d"
    v3i = fassung == "v3i"  # v3i mit geschlossenem Saum und durchgehenden CC0-UVs
    v3h = fassung in ("v3h", "v3i")                      # v3h: wie v3g, Fransen deutlich mehr und laenger (bis 0,45 m), weiter aus der Wulst heraus, keine nach oben
    v3g = fassung in ("v3g", "v3h", "v3i")             # v3g: wie v3f, Dach weiter vor (Gesims 0,47 m, Wulst 0,59 m), dickerer Wulst, unregelmaessige Heu-Fransen
    v3f = fassung in ("v3f", "v3g", "v3h", "v3i")                      # v3f: wie v3e, dazu Holzgesims am Giebel, runder fuelliger Strohabschluss mit Fransen, Giebelueberstand 0,35 m
    v3e = fassung in ("v3e", "v3f", "v3g", "v3h", "v3i")             # v3e: Originalkante des Tripo-Dachs am Ortgang, kein Holz, nur Stroh
    v3c = fassung in ("v3c", "v3d")
    v3b = fassung in ("v3b", "v3c", "v3d", "v3e", "v3f", "v3g", "v3h", "v3i")
    firstende = []
    holz_tris = []
    STROH_ROLLE = None
    HOLZ = None
    neu_px = None
    quelle = opt.get("quelle", T.QUELLE)
    v, f, uv, bild = T.lade_roh(quelle)
    px = T.bild_farben(bild)
    os.environ["TRIPO_OHNE_SCHORNSTEIN"] = "1"
    if v3b: V2.SCHORNSTEIN_H = -0.08      # v3b: auch der Fuss des Tripo-Schornsteins im Stroh faellt weg (graues Hakenstueck neben dem Schornstein), die Luecke fuellt der Flicken
    sel, rahmen, kamin = V2.auswaehlen(v, f, uv, px)
    print("DREIECKE Quelle gesamt", len(f), "Dach", int(sel.sum()), "Tripo-Schornstein entfernt", int(kamin.sum()))
    if v3b:
        # Firsttrog: graue Dreiecke (Holz) nahe dem First, die ausserhalb des Saums liegen, fallen weg
        p_, c_, n_, a_ = T.dreiecksdaten(v, f)
        k_, nn_, e_, u_, o_ = rahmen[1]
        h_, w_ = px.shape[:2]
        uc_ = uv.mean(1)
        col_ = px[np.clip((uc_[:, 1] * h_).astype(int), 0, h_ - 1), np.clip((uc_[:, 0] * w_).astype(int), 0, w_ - 1)]
        sat_ = (col_.max(1) - col_.min(1)) / np.maximum(col_.max(1), 1e-3)
        Ph0 = v[np.unique(f[sel].ravel())]
        hv_ = saum(Ph0, 1, 1)[0]; hv0_ = saum(Ph0, 1, -1)[0]
        weg = sel & (sat_ < 0.3) & (np.abs(c_[:, 0]) < 0.06) & ((c_[:, 1] > hv_ - 0.005) | (c_[:, 1] < hv0_ + 0.005))
        print("FIRSTENDE: graue Dreiecke des Firsttrogs ausserhalb des Saums (bekommen Strohtextur statt Holz):", int(weg.sum()))
        firstende = np.where(weg)[0]
        if (v3d or v3f) and not v3i:
            trog_ = sel & ((sat_ < 0.45) | (col_.max(1) < 0.38)) & (np.abs(c_[:, 0]) < 0.07) & ~weg
            holz_tris = np.where(trog_)[0]
            ziel_ = col_[sel & ~((sat_ < 0.45) | (col_.max(1) < 0.38))].mean(0)
            STROH_ROLLE = fenster_passend(px, ziel_)
            neu_px, HOLZ = holz_feld(px, uv, sel, os.path.join(T.ZIEL_TEX, "haeuser_ebenen_albedo.png"))
            print("HOLZ: Dreiecke am Firsttrog mit Balkentextur:", len(holz_tris))
            if v3f: holz_tris = []       # v3f: Firsttrog bleibt Stroh, das Holzfeld dient nur dem Gesims
        if v3e:
            grau_ = sel & ((sat_ < 0.45) | (col_.max(1) < 0.38))      # auch der Firsttrog: kein Holz, nur Stroh
            print("STROH: graue und dunkle Dreiecke (einschliesslich Firsttrog), bekommen Strohtextur:", int(grau_.sum()), "von", int(sel.sum()))
            ziel_ = col_[sel & ~grau_].mean(0)
            if not v3i:
                STROH_ROLLE = fenster_passend(px, ziel_, breite=0.06, hoehe=0.045)
            sel = sel & ~weg                       # Trogende ueber den Saum hinaus (der flache Klotz an der Giebelspitze) faellt weg
            firstende = np.where(grau_ & sel)[0]
        if v3c:
            # v3c: auch die dunklen und grauen Zellen des Saums (Holz und Stein der Tripo-Textur neben dem Stroh) zeigen einen Strohausschnitt: am Ortgang und an der Traufe
            # lagen dunkle Zungen und Flecken im Strohsaum, die wie Fehler im Dach aussahen (Trog am First bleibt wie er ist)
            grau_ = sel & ((sat_ < 0.45) | (col_.max(1) < 0.38)) & (np.abs(c_[:, 0]) >= 0.07)
            print("SAUM: graue und dunkle Dreiecke im Stroh, bekommen Strohtextur:", int(grau_.sum()), "von", int(sel.sum()))
            firstende = np.where(weg | grau_)[0]
    idx_v = np.unique(f[sel].ravel()); P = v[idx_v]
    # Saeume im Rohmass
    hem_r = saum(P, 0, 1)[0]; hem_l = saum(P, 0, -1)[0]
    hem_h = saum(P, 1, 1)[0]; hem_v = saum(P, 1, -1)[0]
    print("SAUM roh: rechts %.3f links %.3f hinten %.3f vorn %.3f" % (hem_r, hem_l, hem_h, hem_v))
    import zeile_module as Z
    Z.stil(satz)
    w = T.BAUM[modul]
    y0, y1, rand, z_fuss, breite = Z.giebel_dach_masse(w)
    tg = Z.S["tg"]; dick = Z.S["dick"]; ez = Z.EIN
    zf = Z.S["z_traufe"] + (w / 2 - ez) * tg + dick / math.cos(math.radians(Z.S["neig_g"]))
    ang = 0.5 * (abs(rahmen[1][0][0]) + abs(rahmen[-1][0][0]))
    zr = 0.5 * (rahmen[1][0][2] + rahmen[-1][0][2])
    sx = (w - 2 * HEM_X) / (hem_r - hem_l)
    hem_y = HEM_Y_C if v3c else ((HEM_Y_G if v3g else HEM_Y_F) if v3f else HEM_Y)      # v3c: der ausgefranste Strohsaum liegt ausserhalb des Schnitts, am Schnitt ist das Stroh geschlossen
    sy = (y1 - y0 + 2 * hem_y) / (hem_h - hem_v)
    sz = sx * tg / ang
    cx = 0.5 * (hem_r + hem_l)        # Mitte der Saeume in x (Rohmass)
    cy_lo = hem_v                     # Saum vorn (y) im Rohmass
    # Objekt neu laden, Nicht-Dach loeschen
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=quelle)
    o = [x for x in bpy.data.objects if x.type == "MESH"][0]
    me = o.data
    bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
    if v3b and not v3i:
        # Firstende: die grauen Holzdreiecke des Firsttrogs, die ueber den Strohsaum hinausstehen, zeigen einen Strohausschnitt (kein dunkler Klotz vor dem Giebel)
        uvl0 = bm.loops.layers.uv.active
        sw = STROH_ROLLE if v3e else T.strohfenster(px, breite=0.06, hoehe=0.045, raster=0.01)
        for i in firstende:
            for lp in bm.faces[i].loops:
                uu_, vv_ = lp[uvl0].uv
                lp[uvl0].uv = (sw[0] + (sw[1] - sw[0]) * ((uu_ * 37.0) % 1.0), sw[2] + (sw[3] - sw[2]) * ((vv_ * 37.0) % 1.0))
    if v3d:
        # Firsttrog (Holz): unsere Balkentextur in Kacheln von 0,05 x 0,06 Rohmass (rund 0,4 x 0,6 m), Ecken je Kachel begrenzt
        uvl1 = bm.loops.layers.uv.active
        tx_, ty_ = 0.05, 0.06
        for i in holz_tris:
            fc_ = bm.faces[i]
            cx_ = sum(lp.vert.co.x for lp in fc_.loops) / 3.0; cy_ = sum(lp.vert.co.y for lp in fc_.loops) / 3.0
            ix_, iy_ = math.floor(cx_ / tx_), math.floor(cy_ / ty_)
            for lp in fc_.loops:
                lu = min(max((lp.vert.co.y - iy_ * ty_) / ty_, 0.0), 1.0); lv = min(max((lp.vert.co.x - ix_ * tx_) / tx_, 0.0), 1.0)
                lp[uvl1].uv = (HOLZ[0] + (HOLZ[1] - HOLZ[0]) * lu, HOLZ[2] + (HOLZ[3] - HOLZ[2]) * lv)
    bmesh.ops.delete(bm, geom=[bm.faces[i] for i in range(len(f)) if not sel[i]], context="FACES")
    bmesh.ops.delete(bm, geom=[vt for vt in bm.verts if not vt.link_faces], context="VERTS")
    # lose Inseln unter 4 Dreiecken
    from mathutils.kdtree import KDTree
    bm.verts.ensure_lookup_table(); bm.faces.ensure_lookup_table()
    kd = KDTree(len(bm.verts))
    for i, vt in enumerate(bm.verts): kd.insert(vt.co, i)
    kd.balance()
    elter = list(range(len(bm.verts)))
    def find(a):
        while elter[a] != a:
            elter[a] = elter[elter[a]]; a = elter[a]
        return a
    for i, vt in enumerate(bm.verts):
        for co, j, d in kd.find_range(vt.co, 0.0001): elter[find(i)] = find(j)
    for fc in bm.faces:
        a_, b_, c_ = [vt.index for vt in fc.verts][:3]
        elter[find(a_)] = find(b_); elter[find(b_)] = find(c_)
    from collections import Counter
    gr = Counter(find(fc.verts[0].index) for fc in bm.faces)
    inseln = [fc for fc in bm.faces if gr[find(fc.verts[0].index)] < 4]
    print("INSELN entfernt", len(inseln), "Dreiecke")
    bmesh.ops.delete(bm, geom=inseln, context="FACES")
    bmesh.ops.delete(bm, geom=[vt for vt in bm.verts if not vt.link_faces], context="VERTS")
    bm.to_mesh(me); bm.free(); me.update()
    # Abbildung: Rohmass -> Modul (x: Saummitte auf w/2, y: vorderer Saum auf y0, z: Ebene am First auf zf)
    o.scale = (sx, sy, sz)
    o.location = (w / 2 - cx * sx, y0 - hem_y - cy_lo * sy, zf - zr * sz)
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    # Hoehe: Das Dach sitzt so, dass seine Unterseite an der Wand nicht unter den Wandkopf reicht (Wandkopf mit dem obersten Fachwerkbalken bleibt
    # sichtbar wie beim alten Haus): 2. Perzentil der z-Werte der Ecken ueber den Wandlinien (x = 0,25 und w - 0,25, +-0,1 m) auf Wandkopfhoehe.
    E = np.array([c.co[:] for c in me.vertices])
    band = (np.abs(E[:, 0] - ez) < 0.1) | (np.abs(E[:, 0] - (w - ez)) < 0.1)
    z_t = Z.S["z_traufe"]
    unten = np.percentile(E[band, 2], LIFT_PERZ)
    lift_z = max(0.0, z_t + BOHLEN_ABSTAND - unten)
    print("LIFT: Unterseite an der Wand (P%d) bei z %.3f, Wandkopf %.2f -> Dach um %.3f m angehoben" % (LIFT_PERZ, unten, z_t, lift_z))
    for vt in me.vertices: vt.co.z += lift_z
    me.update()
    if v3b:
        # Ortgang: das Stroh bleibt ueber der Oberkante der Giebelwand (Wandkopf + Schraege + 5 cm); die Giebelwand ist bei y = -KRAG und y = TIEFE
        zt_ = Z.S["z_traufe"]; ez_ = Z.EIN; krag_ = Z.S["krag"]
        def wandkante(x): return zt_ + 0.1 + (min(x, w - x) - ez_) * tg
        # Das Stroh am Ortgang wird nicht flachgedrueckt (das gab gleich geformte Flecken entlang der Giebelkante), sondern als Ganzes ein Stueck angehoben:
        # je Giebelende um den groessten Fehlbetrag, mit weichem Auslauf (Glaettungskurve) ueber 1 m ins Dach hinein
        n_k = 0
        fehl_end = {}
        def kurve(t): t = max(0.0, min(1.0, t)); return t * t * (3 - 2 * t)
        for y_w, richtung in ((-krag_, 1), (Z.TIEFE, -1)):
            defizite = []
            for vt in me.vertices:
                d_ = richtung * (vt.co.y - y_w)            # Abstand von der Giebelwand ins Hausinnere (negativ: davor)
                if d_ < 0.05: defizite.append(wandkante(vt.co.x) + 0.05 - vt.co.z)
            fehl = max(0.0, float(np.percentile(defizite, 90)))        # 90. Perzentil: wenige tiefe Spitzen bleiben dem Rest ueberlassen (Restklemme unten)
            for vt in me.vertices:
                d_ = richtung * (vt.co.y - y_w)
                wgt = 1.0 - kurve((d_ - 0.05) / 1.0)
                if wgt > 0 and fehl > 0: vt.co.z += fehl * wgt; n_k += 1
            fehl_end[y_w] = fehl
            print("ORTGANG: Anhebung am Giebel y = %.1f: %.3f m" % (y_w, fehl))
        n_r = 0
        for vt in me.vertices:            # Rest: Ecken, die trotz Anhebung noch unter der Giebelkante haengen, auf die Kante
            if vt.co.y < -krag_ + 0.05 or vt.co.y > Z.TIEFE - 0.05:
                zl = wandkante(vt.co.x) + 0.05
                if vt.co.z < zl: vt.co.z = zl; n_r += 1
        print("ORTGANG-REST: Ecken auf die Giebelkante gehoben:", n_r)
        print("ORTGANG-KLEMME: Ecken auf die Wandkante gehoben:", n_k)
        n_t = 0
        for vt in me.vertices:            # Traufe: das Stroh haengt nicht unter die Oberkante der Seitenwand (der oberste Balken am Wandkopf bleibt sichtbar)
            if (vt.co.x < ez_ + 0.1 or vt.co.x > w - ez_ - 0.1) and vt.co.z < zt_ + 0.02:
                vt.co.z = zt_ + 0.02; n_t += 1
        print("TRAUFE-KLEMME: Ecken auf Wandkopfhoehe gehoben:", n_t)
        me.update()
    o.name = f"{modul}_dach"; me.name = f"{modul}_dach"
    mat = bpy.data.materials.new("Strohdach")
    me.materials.clear(); me.materials.append(mat)
    # Flicken ueber der Luecke des Tripo-Schornsteins: von oben die Treffer prufen, Luecken mit Nachbardreiecken fuellen
    dg = bpy.context.evaluated_depsgraph_get()
    bvh = BVHTree.FromObject(o, dg)
    miss = []
    for x in np.arange(0.5, w - 0.49, 0.05):
        for y in np.arange(y0 + 0.5, y1 - 0.49, 0.05):
            if bvh.ray_cast(Vector((x, y, zf + 4.0)), Vector((0, 0, -1)))[0] is None: miss.append((x, y))
    print("LUECKEN von oben (Flaeche):", len(miss))
    if miss:
        mx = np.array(miss)
        bx0, bx1, by0, by1 = mx[:, 0].min() - 0.5, mx[:, 0].max() + 0.5, mx[:, 1].min() - 0.5, mx[:, 1].max() + 0.5
        print("LUECKE Kasten x %.2f..%.2f y %.2f..%.2f" % (bx0, bx1, by0, by1))
        dy = (by1 - by0) + 0.15
        bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
        spender = [fc for fc in bm.faces if bx0 <= fc.calc_center_median().x <= bx1 and by0 + dy <= fc.calc_center_median().y <= by1 + dy]
        kopie = bmesh.ops.duplicate(bm, geom=spender)
        neue_v = [g for g in kopie["geom"] if isinstance(g, bmesh.types.BMVert)]
        bmesh.ops.translate(bm, vec=(0, -dy, 0), verts=neue_v)
        print("FLICKEN: %d Dreiecke kopiert und um %.2f m verschoben" % (len(spender), dy))
        bm.to_mesh(me); bm.free(); me.update()
    if v3i:
        me.name = o.name + "_vorlage"
        fern = o.copy()
        fern.name = o.name + "_fern"
        bpy.context.scene.collection.objects.link(fern)
        for obj in (o, fern):
            obj.data = huelle_v3i(me, obj.name, w, y0, y1, z_t + (w / 2 - ez) * tg, tg, obj == fern)
        if opt.get("ohne-export") is None:
            T.exportieren([o, fern], os.path.join(T.ZIEL_GLB, f"strohdach_{satz}_{fassung}.glb"))
        return
    if v3c:
        # Schnitt an beiden Ortgaengen und Ortgangbrett (Holz) am Schnitt
        bm = bmesh.new(); bm.from_mesh(me)
        y_vorn, y_hint = y0 - 0.02, y1 + 0.02
        for y_c, rein in ((y_vorn, True), (y_hint, False)):
            geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
            bmesh.ops.bisect_plane(bm, geom=geom, plane_co=(0, y_c, 0), plane_no=(0, 1, 0), dist=1e-5, clear_inner=rein, clear_outer=not rein)
        bmesh.ops.delete(bm, geom=[vt for vt in bm.verts if not vt.link_faces], context="VERTS")
        # lose Inseln unter 4 Dreiecken nach dem Schnitt
        schnitte = {}
        for y_c in (y_vorn, y_hint):
            schnitte[y_c] = [vt.co.copy() for vt in bm.verts if abs(vt.co.y - y_c) < 0.02]       # auch Punkte knapp vor dem Schnitt (Firstrolle liegt nicht genau auf der Ebene)
        print("SCHNITT: Schnittpunkte vorn %d hinten %d" % (len(schnitte[y_vorn]), len(schnitte[y_hint])))
        uvl_c = bm.loops.layers.uv.active
        farbl_c = bm.loops.layers.color.get("Col") or bm.loops.layers.color.new("Col")
        import random as _r0
        zuf_r = _r0.Random(5)
        def brettflaeche(p0, p1, p2, p3, ho_u, ho_v):
            fl = bm.faces.new([bm.verts.new(p) for p in (p0, p1, p2, p3)])
            for lp, (uu, vv) in zip(fl.loops, ((0, 0), (1, 0), (1, 1), (0, 1))):
                lp[uvl_c].uv = (ho_u + 0.004 * uu, ho_v + 0.003 * vv)
                lp[farbl_c] = (0.95 + 0.0, 0.62, 0.40, 1.0)
            return fl
        schritt = 0.12
        xs = np.arange(rand, w - rand + 1e-6, schritt)
        for y_c, aussen in ((y_vorn, -1), (y_hint, 1)):
            pts = np.array([[p.x, p.z] for p in schnitte[y_c]])
            lo_, hi_ = min(pts[:, 0].min(), rand - 0.15), max(pts[:, 0].max(), w - rand + 0.15)
            xs = np.linspace(lo_, hi_, int(np.ceil((hi_ - lo_) / schritt)) + 1)         # ganze Breite einschliesslich Traufueberstand und abgerundeter Strohecken
            ober, unter = [], []
            for x in xs:
                m_ = np.abs(pts[:, 0] - x) < schritt * 0.75
                if m_.sum() == 0: ober.append(None); unter.append(None); continue
                ober.append(float(pts[m_, 1].max()) + 0.03); unter.append(float(pts[m_, 1].min()) - 0.02)
            # Oberkante des Bretts: glatte Huelle ueber den Strohbuckeln des Schnitts (laufendes Maximum ueber +-0,24 m, danach Mittelwert, nie unter dem Stroh)
            roh_o = np.array([(float(pts[np.abs(pts[:, 0] - x) < schritt * 0.75, 1].max()) + 0.03) if (np.abs(pts[:, 0] - x) < schritt * 0.75).any() else np.nan for x in xs])
            fehl_ = np.isnan(roh_o)
            if fehl_.any(): roh_o[fehl_] = np.interp(np.where(fehl_)[0], np.where(~fehl_)[0], roh_o[~fehl_])
            gv_ = np.where(~fehl_)[0]
            for i in range(len(xs)):                                                      # ausserhalb des Strohs (abgerundete Ecken): Oberkante faellt mit der Dachneigung zur Traufe
                if i < gv_[0]: roh_o[i] = roh_o[gv_[0]] - (xs[gv_[0]] - xs[i]) * tg
                elif i > gv_[-1]: roh_o[i] = roh_o[gv_[-1]] - (xs[i] - xs[gv_[-1]]) * tg
            # Oberkante: Dachlinie mit Neigung tg durch die Strohspitze am First (scharfe Spitze), dazu ein sanft ansteigender Zuschlag, der die Strohbuckel und das angehobene Stroh deckt
            apex = max(float(zz) for xx, zz in pts if abs(float(xx) - w / 2) < 0.12) + 0.03
            linie = np.array([apex - tg * abs(float(x) - w / 2) for x in xs])
            res = np.zeros(len(xs))
            for i, x in enumerate(xs):
                m_ = np.abs(pts[:, 0] - x) < schritt * 0.75
                if m_.any(): res[i] = max(0.0, float(pts[m_, 1].max()) + 0.03 - linie[i])
            kn = 9
            lauf = np.array([res[max(0, i - kn):i + kn + 1].max() for i in range(len(xs))])
            weich = np.array([lauf[max(0, i - 5):i + 6].mean() for i in range(len(xs))])
            kappe_ = np.array([0.25 + 0.25 * abs(float(x) - w / 2) for x in xs])        # am First nur wenig Zuschlag: die Firstrolle ragt etwas ueber das Brett, die Spitze bleibt spitz
            ober = list(linie + kappe_) if GERADE else list(linie + np.minimum(np.maximum(weich, res), kappe_))
            gueltig = [i for i, v in enumerate(unter) if v is not None]
            for i in range(len(xs)):                                                      # Luecken und Ecken ausserhalb des Strohs: Oberkante folgt der Dachneigung
                if unter[i] is not None: continue
                j = min(gueltig, key=lambda k: abs(k - i))
                unter[i] = unter[j] - abs(xs[j] - xs[i]) * tg * (1 if (i < j and xs[i] < w / 2) or (i > j and xs[i] > w / 2) else -1)
            unter = [min(u, wandkante(float(x)) - 0.10) for u, x in zip(unter, xs)]        # unten bis auf die Wandkante, wie das alte Windbrett
            unter = [max(u, zt_ - 0.25) for u in unter]                                    # am Traufende nicht unter die Bohlenunterkante hinabhaengen (kein Lappen)
            ober = [max(o, u + 0.25) for o, u in zip(ober, unter)]
            if v3d:
                # Strohwulst statt Brett: der Querschnitt des Strohs rollt am Schnitt mit einer runden, dicken Woelbung nach aussen und unten (wie im Tripo-Original),
                # Ellipse mit Halbachse ry nach aussen und der halben Strohdicke senkrecht, geschlossen (Rueckwand am Schnitt, Kappen an den Enden), Strohtextur
                ry, nb = 0.17, 8
                swr = STROH_ROLLE
                vk = {}
                def pv(x, y, z):
                    k_ = (round(x, 4), round(y, 4), round(z, 4))
                    if k_ not in vk: vk[k_] = bm.verts.new((x, y, z))
                    return vk[k_]
                def bogen(i, k):
                    th = math.pi / 2 - math.pi * k / nb
                    zc = 0.5 * (ober[i] + unter[i]); rz = 0.5 * (ober[i] - unter[i])
                    return (xs[i], y_c + aussen * ry * math.cos(th), zc + rz * math.sin(th))
                neu_f = []
                for i in range(len(xs) - 1):
                    ua = swr[0] + (swr[1] - swr[0]) * 0.5 * zuf_r.random(); da = (swr[1] - swr[0]) * 0.5
                    for k in range(nb):
                        p = [bogen(i, k), bogen(i + 1, k), bogen(i + 1, k + 1), bogen(i, k + 1)]
                        fl = bm.faces.new([pv(*q) for q in p]); neu_f.append(fl)
                        for lp, (uu, vv) in zip(fl.loops, ((0, k), (1, k), (1, k + 1), (0, k + 1))):
                            lp[uvl_c].uv = (ua + da * uu, swr[2] + (swr[3] - swr[2]) * vv / nb)
                    deckel = bm.faces.new([bm.verts.new((xs[i], y_c, ober[i])), bm.verts.new((xs[i + 1], y_c, ober[i + 1])), bm.verts.new((xs[i + 1], y_c - aussen * 0.06, ober[i + 1] - 0.01)), bm.verts.new((xs[i], y_c - aussen * 0.06, ober[i] - 0.01))])   # schmaler Streifen nach innen: schliesst den Schlitz zwischen Wulst und Strohoberflaeche
                    for lp in deckel.loops: lp[uvl_c].uv = (swr[0], swr[2])
                    neu_f.append(deckel)
                    rueck = bm.faces.new([bm.verts.new((xs[i], y_c, unter[i])), bm.verts.new((xs[i + 1], y_c, unter[i + 1])), bm.verts.new((xs[i + 1], y_c, ober[i + 1])), bm.verts.new((xs[i], y_c, ober[i]))])
                    for lp in rueck.loops: lp[uvl_c].uv = (swr[0], swr[2])
                    neu_f.append(rueck)
                for i in (0, len(xs) - 1):
                    kappe = bm.faces.new([bm.verts.new(bogen(i, k)) for k in range(nb + 1)]); neu_f.append(kappe)
                    for lp in kappe.loops: lp[uvl_c].uv = (swr[0], swr[2])
                bmesh.ops.recalc_face_normals(bm, faces=neu_f)
                for fl in neu_f[:]:
                    fl.smooth = True
                continue
            dick_b = 0.05
            for i in range(len(xs) - 1):
                a_, b_ = xs[i], xs[i + 1]
                ho_u = 0.480 + 0.002 * ((i * 3) % 5); ho_v = 0.462 + 0.002 * (i % 4)      # ganz im glatten dunkelbraunen Feld (u 0,476 bis 0,494, v 0,459 bis 0,478) der Tripo-Textur, ohne Strohzellen
                # Vorderseite des Bretts (zeigt nach aussen), Oberkante und Unterkante
                y_f = y_c + aussen * dick_b
                brettflaeche((a_, y_f, unter[i]), (b_, y_f, unter[i + 1]), (b_, y_f, ober[i + 1]), (a_, y_f, ober[i]), ho_u, ho_v)
                brettflaeche((a_, y_f, ober[i]), (b_, y_f, ober[i + 1]), (b_, y_c - aussen * 0.04, ober[i + 1]), (a_, y_c - aussen * 0.04, ober[i]), ho_u, ho_v)       # Oberkante, 4 cm nach innen auf das Stroh gelegt
                brettflaeche((a_, y_c, unter[i]), (b_, y_c, unter[i + 1]), (b_, y_f, unter[i + 1]), (a_, y_f, unter[i]), ho_u, ho_v)     # Unterkante
                brettflaeche((a_, y_c, unter[i]), (b_, y_c, unter[i + 1]), (b_, y_c, ober[i + 1]), (a_, y_c, ober[i]), ho_u, ho_v)         # Rueckseite am Schnitt: Brett ist ein geschlossener Koerper
                if i == 0: brettflaeche((a_, y_c, unter[i]), (a_, y_f, unter[i]), (a_, y_f, ober[i]), (a_, y_c, ober[i]), ho_u, ho_v)                      # Stirn am Ende
                if i == len(xs) - 2: brettflaeche((b_, y_f, unter[i + 1]), (b_, y_c, unter[i + 1]), (b_, y_c, ober[i + 1]), (b_, y_f, ober[i + 1]), ho_u, ho_v)
        bm.to_mesh(me); bm.free(); me.update()
        print("ORTGANGBRETT: Schnitt bei y = %.2f und %.2f, Brettdicke 0,05 m" % (y_vorn, y_hint))
    if v3f:
        # Messung des Strohsaums (Originalkante) vor den Zusaetzen und Oberkante des Strohs am Giebel (je Seite, in 0,12-m-Streifen)
        Pm = np.array([vt.co[:] for vt in me.vertices])
        hv_m = saum(Pm, 1, -1)[0]; hh_m = saum(Pm, 1, 1)[0]
        print("GIEBELSAUM Original: vorn y %.3f hinten y %.3f; Ueberstand ueber die Wand (Wand bei y0+0,30 und y1-0,30): vorn %.3f hinten %.3f" % (hv_m, hh_m, (y0 + 0.30) - hv_m, hh_m - (y1 - 0.30)))
        env = {}
        xs_e = np.linspace(rand - 0.05, w - rand + 0.05, int(round((w - 2 * rand + 0.1) / 0.12)) + 1)
        for nm, y_e, lo, hi in (("vorn", hv_m, -0.15, 0.55), ("hinten", hh_m, -0.55, 0.15)):
            sm = (Pm[:, 1] > y_e + lo) & (Pm[:, 1] < y_e + hi)
            roh = np.full(len(xs_e), np.nan)
            for i, x in enumerate(xs_e):
                mm = sm & (np.abs(Pm[:, 0] - x) < 0.09)
                if mm.any(): roh[i] = Pm[mm, 2].max()
            ok = ~np.isnan(roh)
            roh = np.interp(np.arange(len(xs_e)), np.where(ok)[0], roh[ok])
            glatt = np.array([roh[max(0, i - 2):i + 3].mean() for i in range(len(roh))])
            env[nm] = (y_e, glatt - 0.06)
    # Stirnbretter und Deckel: zwischen der Oberseite unserer Bohlen und der Unterseite des Strohsaums bleibt an Traufe und Ortgang ein Schlitz, durch den man
    # von aussen (flach von unten) und von schraeg oben (durch die Luecken im Saum) auf die Bohlen und in den Dachraum sieht. Ein senkrechtes Stirnbrett an der
    # Bohlenkante schliesst ihn nach aussen, ein Deckel parallel zur Dachflaeche (0,47 m ueber den Bohlen, 0,9 m breit, im Stroh) nach oben. Beide sind in Stuecke
    # von 0,6 m geteilt und mit einem kleinen Strohausschnitt der Tripo-Textur belegt (Textur wiederholt sich).
    fenster = STROH_ROLLE if v3e else T.strohfenster(px, breite=0.06, hoehe=0.045, raster=0.01)
    import random as _r
    zuf = _r.Random(7)
    bm = bmesh.new(); bm.from_mesh(me)
    uvl = bm.loops.layers.uv.active
    farbl = bm.loops.layers.color.get("Col") or bm.loops.layers.color.new("Col")
    for fc_ in bm.faces:
        for lp_ in fc_.loops: lp_[farbl] = (1.0, 1.0, 1.0, 1.0)
    if v3c and not v3d:
        for fi_, fc_ in enumerate(bm.faces):       # Ortgangbretter (liegen vor dem Schnitt, y ausserhalb der alten Dachkante): Holzton
            if any(vt.co.y < y0 - 0.04 or vt.co.y > y1 + 0.04 for vt in fc_.verts):
                ton_ = 0.85 + 0.15 * ((fi_ * 7) % 5) / 4.0      # leichte Bandung wie Maserung
                for lp_ in fc_.loops: lp_[farbl] = (0.85 * ton_, 0.55 * ton_, 0.35 * ton_, 1.0)
    u0, u1, v0, v1 = fenster
    def flaeche(p0, p1, q0, q1, teile=None):
        """Streifen zwischen den Kanten p0-p1 und q0-q1, entlang der Kante in Stuecken von 0,6 m."""
        lg = (Vector(p1) - Vector(p0)).length
        n = max(1, int(round(lg / 0.6)))
        for k in range(n):
            t0, t1 = k / n, (k + 1) / n
            pts = [Vector(p0).lerp(Vector(p1), t0), Vector(p0).lerp(Vector(p1), t1), Vector(q0).lerp(Vector(q1), t1), Vector(q0).lerp(Vector(q1), t0)]
            fl = bm.faces.new([bm.verts.new(p) for p in pts])
            for lp, (uu, vv) in zip(fl.loops, ((0, 0), (1, 0), (1, 1), (0, 1))):
                lp[farbl] = (0.62, 0.40, 0.30, 1.0) if (v3b and not v3d and not v3e) else (1.0, 1.0, 1.0, 1.0)      # Holzton (wirkt mit vertex_tint im Shader)
                if v3b and not v3e:      # dunkles Holz der Tripo-Textur (gleichmaessig dunkelbraune Flaeche links der Mitte, u 0,44 bis 0,52, v 0,44 bis 0,48), Ausschnitt je Stueck verschoben: kein Wiederholmuster
                    if v3d:
                        ho = HOLZ[0] + (HOLZ[1] - HOLZ[0]) * 0.5 * zuf.random(); hv = HOLZ[2] + (HOLZ[3] - HOLZ[2]) * 0.5 * zuf.random()
                        lp[uvl].uv = (ho + (HOLZ[1] - HOLZ[0]) * 0.45 * uu, hv + (HOLZ[3] - HOLZ[2]) * 0.45 * vv)
                    elif v3c:
                        ho = 0.480 + 0.002 * ((k * 3 + zuf.randint(0, 3)) % 5); hv = 0.462 + 0.002 * zuf.randint(0, 3)
                        lp[uvl].uv = (ho + 0.004 * uu, hv + 0.003 * vv)
                    else:
                        ho = 0.44 + 0.015 * ((k * 3 + zuf.randint(0, 3)) % 5); hv = 0.44 + 0.01 * zuf.randint(0, 3)
                        lp[uvl].uv = (ho + 0.06 * uu, hv + 0.02 * vv)
                else:
                    lp[uvl].uv = (u0 + (u1 - u0) * uu, v0 + (v1 - v0) * vv)
    cz = math.cos(math.radians(Z.S["neig_g"])); sz_ = math.sin(math.radians(Z.S["neig_g"]))
    z_b = z_fuss - dick / cz                                              # Unterkante der Bohlen am Traufrand
    z_r = zf - dick / cz                                                  # und am First
    h_d = DECKEL_ABSTAND / cz                                             # senkrechter Abstand des Deckels ueber den Bohlen (Normalabstand / cos)
    for x_t, r in ((rand, 1), (w - rand, -1)):                            # Traufen
        flaeche((x_t, y0, z_b), (x_t, y1, z_b), (x_t, y0, z_b + h_d), (x_t, y1, z_b + h_d))                              # Stirnbrett
        flaeche((x_t, y0, z_b + h_d), (x_t, y1, z_b + h_d), (x_t + r * DECKEL_BREITE * cz, y0, z_b + h_d + DECKEL_BREITE * sz_), (x_t + r * DECKEL_BREITE * cz, y1, z_b + h_d + DECKEL_BREITE * sz_))   # Deckel
    for y_g, ri in (() if v3c else ((y0, 1), (y1, -1))):                  # Ortgaenge (v3c: Ortgangbrett am Schnitt statt Stirnbrett und Deckel)
        hh = h_d + (fehl_end.get(-krag_ if ri > 0 else Z.TIEFE, 0.0) if v3b else 0.0)     # das Stroh am Ortgang ist angehoben: Brett und Deckel steigen mit
        for x_t, r in ((rand, 1), (w - rand, -1)):
            a_ = (x_t, y_g, z_b); b_ = (w / 2, y_g, z_r)
            # Brett und Deckel in zwei Stuecken: bis 85 % der Schraege volle Hoehe, danach laeuft die Zusatzhoehe aus (ragt sonst am First als Klotz ueber das Stroh)
            m_ = (a_[0] + (b_[0] - a_[0]) * 0.85, y_g, a_[2] + (b_[2] - a_[2]) * 0.85)
            flaeche(a_, m_, (a_[0], a_[1], a_[2] + hh), (m_[0], m_[1], m_[2] + hh))
            flaeche(m_, b_, (m_[0], m_[1], m_[2] + hh), (b_[0], b_[1], b_[2] + h_d))
            if True:
                flaeche((a_[0], a_[1], a_[2] + hh), (m_[0], m_[1], m_[2] + hh), (a_[0], a_[1] + ri * DECKEL_BREITE, a_[2] + hh), (m_[0], m_[1] + ri * DECKEL_BREITE, m_[2] + hh))
                flaeche((m_[0], m_[1], m_[2] + hh), (b_[0], b_[1], b_[2] + h_d), (m_[0], m_[1] + ri * DECKEL_BREITE, m_[2] + hh), (b_[0], b_[1] + ri * DECKEL_BREITE, b_[2] + h_d))
    if v3f:
        zf_r = _r.Random(23)
        def neu_flaeche(punkte, uvs, grau=None):
            fl = bm.faces.new([bm.verts.new(p) for p in punkte])
            for k_, (lp, uvk) in enumerate(zip(fl.loops, uvs)):
                g_ = 1.0 if grau is None else grau[k_]                  # v3i: Grauwert je Ecke (Schatten unter den Fransen), tönt im Shader mit vertex_tint
                lp[uvl].uv = uvk; lp[farbl] = (g_, g_, g_, 1.0)
            return fl
        def wandk(x): return zt_ + 0.1 + (min(x, w - x) - ez_) * tg + 0.05
        # ---- Holzgesims: gerades Brett (Fachwerk-Balkentextur) entlang der Giebelkante, Gerade je Dachseite, an der Spitze genau gemeinsam
        GD, G_UNTEN, G_OBEN = (0.12, -0.14, 0.24) if v3g else (0.06, -0.12, 0.20)
        wu0, wu1, wv0, wv1 = HOLZ
        for nm, aussen in (("vorn", -1), ("hinten", 1)):
            y_e = env[nm][0]
            y_f = y_e + aussen * 0.03 if False else (y0 - hem_y - 0.03 if aussen < 0 else y1 + hem_y + 0.03)
            y_b = y_f - aussen * GD                                  # Rueckseite des Bretts (zur Wand hin)
            for seite in (0, 1):
                xa, xb = (rand, w / 2) if seite == 0 else (w - rand, w / 2)
                n_s = max(1, int(round(abs(xb - xa) / 0.25)))
                for k in range(n_s):
                    x0_ = xa + (xb - xa) * k / n_s; x1_ = xa + (xb - xa) * (k + 1) / n_s
                    u0_ = wu0 + (wu1 - wu0) * 0.5 * zf_r.random(); du_ = (wu1 - wu0) * 0.45
                    v0_ = wv0 + (wv1 - wv0) * 0.5 * zf_r.random(); dv_ = (wv1 - wv0) * 0.45
                    uvq = ((u0_, v0_), (u0_ + du_, v0_), (u0_ + du_, v0_ + dv_), (u0_, v0_ + dv_))
                    lo0, lo1 = wandk(x0_) + G_UNTEN, wandk(x1_) + G_UNTEN
                    hi0, hi1 = wandk(x0_) + G_OBEN, wandk(x1_) + G_OBEN
                    neu_flaeche([(x0_, y_f, lo0), (x1_, y_f, lo1), (x1_, y_f, hi1), (x0_, y_f, hi0)], uvq, (1.0, 1.0, 0.85, 0.85) if v3i else None)   # Vorderseite (v3i: oben im Schatten der Fransen)
                    neu_flaeche([(x0_, y_f, hi0), (x1_, y_f, hi1), (x1_, y_b, hi1), (x0_, y_b, hi0)], uvq)                       # Oberseite
                    neu_flaeche([(x0_, y_b, lo0), (x1_, y_b, lo1), (x1_, y_f, lo1), (x0_, y_f, lo0)], uvq)                       # Unterseite
                    neu_flaeche([(x0_, y_b, hi0), (x1_, y_b, hi1), (x1_, y_b, lo1), (x0_, y_b, lo0)], uvq)                       # Rueckseite
                xe = xa
                neu_flaeche([(xe, y_b, wandk(xe) + G_UNTEN), (xe, y_f, wandk(xe) + G_UNTEN), (xe, y_f, wandk(xe) + G_OBEN), (xe, y_b, wandk(xe) + G_OBEN)], uvq)   # Stirn am Traufende
        # ---- Strohwulst ueber dem Gesims (rund, fuellig) mit Fransen
        ry, nb, T_ = (0.26, 10, 0.70) if v3g else (0.20, 8, 0.50)
        T_MIN = T_
        for nm, aussen in (("vorn", -1), ("hinten", 1)):
            y_e, ober = env[nm]
            y_c = y_e - aussen * (0.14 if v3g else 0.10)                                # Achse der Wulst 0,10 m hinter dem Saum, sie ragt damit 0,10 m darueber hinaus
            xs_r = xs_e
            # v3g: die Wulst reicht von knapp unter der Gesimsoberkante bis zur Strohoberkante (mindestens T_MIN dick), nicht nur ein fester Streifen
            dick_i = [max(T_MIN, ober[i] - (wandk(xs_r[i]) + G_OBEN - 0.02)) if v3g else T_ for i in range(len(xs_r))]
            if v3g: print("WULST %s: Dicke senkrecht min %.2f mittel %.2f max %.2f m, Radius y %.2f m" % (nm, min(dick_i), sum(dick_i) / len(dick_i), max(dick_i), ry))
            # v3i: unregelmaessige Kontur: Radius, Ausladung und Hoehe der Wulst wechseln weich von Stueck zu Stueck (kein glattes Rohr)
            if v3i:
                _n = len(xs_r)
                def _glatt(a, b_, c_):
                    w0 = [zf_r.uniform(a, b_) for _ in range(_n // 4 + 3)]
                    return [w0[int(i_ / 4)] + (w0[int(i_ / 4) + 1] - w0[int(i_ / 4)]) * (i_ / 4 - int(i_ / 4)) + zf_r.uniform(-c_, c_) for i_ in range(_n)]
                rf_i = _glatt(0.80, 1.25, 0.06); yo_i = _glatt(-0.05, 0.07, 0.015); zo_i = [max(0.0, z_) for z_ in _glatt(-0.02, 0.06, 0.01)]
            else:
                rf_i = [1.0] * len(xs_r); yo_i = [0.0] * len(xs_r); zo_i = [0.0] * len(xs_r)
            def bg(i, kk):
                th = math.pi / 2 - math.pi * kk / nb
                zc = ober[i] - dick_i[i] / 2 + zo_i[i]
                return (xs_r[i], y_c + aussen * (ry * rf_i[i] * math.cos(th) + yo_i[i]), zc + (dick_i[i] / 2) * math.sin(th))
            for i in range(len(xs_r) - 1):
                ua = STROH_ROLLE[0] + (STROH_ROLLE[1] - STROH_ROLLE[0]) * 0.5 * zf_r.random(); da = (STROH_ROLLE[1] - STROH_ROLLE[0]) * 0.5
                for kk in range(nb):
                    pk = [bg(i, kk), bg(i + 1, kk), bg(i + 1, kk + 1), bg(i, kk + 1)]
                    gk = lambda k_: 1.0 if k_ <= 4 else 1.0 - 0.10 * (k_ - 4) / (nb - 4)      # v3i: untere Wulsthaelfte liegt im Schatten
                    fl = neu_flaeche(pk, [(ua + da * a_, STROH_ROLLE[2] + (STROH_ROLLE[3] - STROH_ROLLE[2]) * b_ / nb) for a_, b_ in ((0, kk), (1, kk), (1, kk + 1), (0, kk + 1))],
                                     (gk(kk), gk(kk), gk(kk + 1), gk(kk + 1)) if v3i else None)
                    fl.smooth = True
            for i in (0, len(xs_r) - 1):                             # Kappen an den Enden
                neu_flaeche([bg(i, kk) for kk in range(nb + 1)], [(STROH_ROLLE[0], STROH_ROLLE[2])] * (nb + 1))
            if v3g and not os.environ.get("OHNE_FRANSEN"):
                # Heu-Fransen: Buescheln aus 2 bis 6 Halmen, sehr verschiedene Laengen (viele kurze, wenige lange), Breiten und Richtungen (meist nach unten, dazu
                # seitlich geneigt, waagerecht nach aussen und einzelne nach oben ueber die Wulst), jeder Halm leicht geknickt (zwei Flaechen), Luecken dazwischen
                for i in range(len(xs_r) - 1):
                    if zf_r.random() < (0.03 if v3i else (0.10 if v3h else 0.25)): continue
                    for _b in range(zf_r.choice((3, 4, 4, 5)) if v3i else (zf_r.choice((2, 2, 3)) if v3h else zf_r.choice((1, 1, 2)))):
                        fx0 = zf_r.random(); kk0 = zf_r.randint(4, nb - 2) if v3i else (zf_r.randint(3, nb - 2) if v3h else zf_r.randint(1, nb - 1))
                        art = zf_r.random(); neig0 = zf_r.uniform(-0.6, 0.6); lb = 0.20 + 0.30 * zf_r.random()      # v3i: lb = Laenge des Buendels
                        for _h in range(zf_r.randint(7, 12) if v3i else (zf_r.randint(5, 10) if v3h else zf_r.randint(2, 6))):
                            fx = min(0.999, max(0.0, fx0 + zf_r.uniform(-0.05 if v3i else -0.12, 0.05 if v3i else 0.12))); kk = min(nb - 1, max(1, kk0 + zf_r.choice((-1, 0, 0, 1))))
                            th = math.pi / 2 - math.pi * kk / nb
                            xb_ = xs_r[i] + (xs_r[i + 1] - xs_r[i]) * fx
                            zc_ = (ober[i] + (ober[i + 1] - ober[i]) * fx) - dick_i[i] / 2
                            _a = lambda L: L[i] + (L[i + 1] - L[i]) * fx
                            pb = (xb_, y_c + aussen * (ry * _a(rf_i) * math.cos(th) + _a(yo_i)), zc_ + _a(zo_i) + (dick_i[i] / 2) * math.sin(th))
                            L_ = min(0.5, lb * (0.75 + 0.5 * zf_r.random())) if v3i else (0.08 + 0.37 * zf_r.random() ** 1.5) if v3h else (0.04 + 0.30 * zf_r.random() ** 2.2)          # viele kurze, wenige lange
                            bw = (0.030 + 0.060 * zf_r.random()) if v3i else 0.010 + 0.040 * zf_r.random() ** 1.5
                            if v3i:
                                rich = (neig0 + zf_r.uniform(-0.3, 0.3), 0.35 + 0.4 * zf_r.random(), -0.7 - 0.6 * zf_r.random()) if art < 0.8 else (neig0 + zf_r.uniform(-0.4, 0.4), 0.9, -0.3 * zf_r.random())   # v3i: haengt ueber den Wulstrand nach unten und aussen
                            elif v3h:
                                rich = (neig0 + zf_r.uniform(-0.45, 0.45), 0.55 + 0.45 * zf_r.random(), -0.15 - 0.85 * zf_r.random()) if art < 0.7 else (neig0 + zf_r.uniform(-0.5, 0.5), 1.0, -0.4 * zf_r.random())   # v3h: weit nach aussen und unten, nie nach oben
                            elif art < 0.62:   rich = (neig0 + zf_r.uniform(-0.35, 0.35), 0.25 + 0.5 * zf_r.random(), -1.0)         # haengt nach unten
                            elif art < 0.88: rich = (neig0 + zf_r.uniform(-0.5, 0.5), 1.0, -0.35 * zf_r.random())                # steht nach aussen
                            else:            rich = (neig0 + zf_r.uniform(-0.5, 0.5), 0.6 + 0.4 * zf_r.random(), 0.5 + 0.8 * zf_r.random())   # ragt nach oben und aussen
                            ln = math.sqrt(rich[0] ** 2 + rich[1] ** 2 + rich[2] ** 2)
                            d = (rich[0] / ln, aussen * rich[1] / ln, rich[2] / ln)
                            knick = (zf_r.uniform(-0.35, 0.35), aussen * zf_r.uniform(-0.15, 0.25), zf_r.uniform(-0.45, 0.0 if v3i else 0.1))     # Halm biegt sich ab dem halben Weg (Schwerkraft)
                            mid = (pb[0] + d[0] * L_ * 0.5, pb[1] + d[1] * L_ * 0.5, pb[2] + d[2] * L_ * 0.5)
                            tip = (mid[0] + (d[0] + knick[0]) * L_ * 0.5, mid[1] + (d[1] + knick[1]) * L_ * 0.5, mid[2] + (d[2] + knick[2]) * L_ * 0.5)
                            if v3i:                                          # v3i: nie tiefer als knapp ueber die Unterkante des Gesimses (Wandkopf bleibt frei)
                                zmin_ = wandk(xb_) - 0.10
                                mid = (mid[0], mid[1], max(mid[2], zmin_)); tip = (tip[0], tip[1], max(tip[2], zmin_))
                            phi = zf_r.uniform(-0.5, 0.5) if v3i else zf_r.uniform(-1.0, 1.0)                    # Drehung der Halmflaeche, damit nicht alle von vorn gleich breit sind
                            bx, by = math.cos(phi), aussen * math.sin(phi)
                            dua = 0.028 if v3i else 0.012                    # v3i: breiter Ausschnitt der Strohtextur, damit die Karten Maserung zeigen
                            ua = STROH_ROLLE[0] + (STROH_ROLLE[1] - STROH_ROLLE[0] - dua) * zf_r.random()
                            uvb = [(ua, STROH_ROLLE[2]), (ua + dua, STROH_ROLLE[2]), (ua + dua, 0.5 * (STROH_ROLLE[2] + STROH_ROLLE[3])), (ua, 0.5 * (STROH_ROLLE[2] + STROH_ROLLE[3]))]
                            neu_flaeche([(pb[0] - bx * bw / 2, pb[1] - by * bw / 2, pb[2]), (pb[0] + bx * bw / 2, pb[1] + by * bw / 2, pb[2]),
                                         (mid[0] + bx * bw * 0.3, mid[1] + by * bw * 0.3, mid[2]), (mid[0] - bx * bw * 0.3, mid[1] - by * bw * 0.3, mid[2])], uvb,
                                         (0.90, 0.90, 0.97, 0.97) if v3i else None)       # v3i: am Ansatz dunkel (Schatten), zur Spitze heller
                            neu_flaeche([(mid[0] - bx * bw * 0.3, mid[1] - by * bw * 0.3, mid[2]), (mid[0] + bx * bw * 0.3, mid[1] + by * bw * 0.3, mid[2]), tip],
                                        [uvb[3], uvb[2], (ua + dua / 2, STROH_ROLLE[3])], (0.97, 0.97, 1.0) if v3i else None)
            for i in range(0 if v3g else (0 if os.environ.get("OHNE_FRANSEN") else len(xs_r) - 1)):      # OHNE_FRANSEN=1: nur zum Messen des festen Randes
                for _ in range(6):
                    kk = zf_r.randint(1, nb - 1); fx = zf_r.random()
                    th = math.pi / 2 - math.pi * kk / nb
                    xb_ = xs_r[i] + (xs_r[i + 1] - xs_r[i]) * fx
                    zc_ = (ober[i] + (ober[i + 1] - ober[i]) * fx) - dick_i[i] / 2
                    pb = (xb_, y_c + aussen * ry * math.cos(th), zc_ + (dick_i[i] / 2) * math.sin(th))
                    L_ = 0.10 + 0.14 * zf_r.random(); bw = 0.025 + 0.03 * zf_r.random()
                    dy = aussen * (0.6 + 0.4 * zf_r.random()) * L_; dz = (-0.5 - 0.5 * zf_r.random()) * L_ + 0.3 * math.sin(th) * L_
                    tip = (pb[0] + (zf_r.random() - 0.5) * 0.08, pb[1] + dy, pb[2] + dz)
                    ua = STROH_ROLLE[0] + (STROH_ROLLE[1] - STROH_ROLLE[0]) * zf_r.random()
                    neu_flaeche([(pb[0] - bw / 2, pb[1], pb[2]), (pb[0] + bw / 2, pb[1], pb[2]), tip], [(ua, STROH_ROLLE[2]), (ua + 0.01, STROH_ROLLE[2]), (ua + 0.005, STROH_ROLLE[3])])
    bm.to_mesh(me); bm.free(); me.update()
    if me.color_attributes.get("Col") is not None:
        me.color_attributes.active_color = me.color_attributes["Col"]; me.color_attributes.default_color_name = "Col"
    fern = o.copy(); fern.data = me.copy(); fern.name = f"{modul}_dach_fern"
    bpy.context.scene.collection.objects.link(fern)
    md = fern.modifiers.new("Halbieren", "DECIMATE"); md.ratio = 0.5
    bpy.context.view_layer.objects.active = fern
    bpy.ops.object.modifier_apply(modifier="Halbieren")
    E = np.array([c.co[:] for c in me.vertices])
    print("DREIECKE Ziel", len(me.polygons), "fern", len(fern.data.polygons))
    print("STRECKUNG sx %.3f sy %.3f sz %.3f" % (sx, sy, sz))
    print("HUELLE x %.3f..%.3f y %.3f..%.3f z %.3f..%.3f" % (E[:, 0].min(), E[:, 0].max(), E[:, 1].min(), E[:, 1].max(), E[:, 2].min(), E[:, 2].max()))
    if v3d and opt.get("ohne-export") is None:
        h_, w_ = neu_px.shape[:2]
        bi = bpy.data.images.new("holztextur", w_, h_, alpha=False)
        bi.pixels.foreach_set(np.concatenate([neu_px, np.ones((h_, w_, 1), np.float32)], axis=2).ravel())
        bi.filepath_raw = os.path.join(T.ZIEL_TEX, "strohdach_tripo_albedo_v3d.jpg"); bi.file_format = "JPEG"
        bi.save()                                          # nicht save_render: das wendet die Anzeigetransformation an und hellt das Bild auf
        print("TEXTUR geschrieben", bi.filepath_raw)
    if opt.get("ohne-export") is None:
        T.exportieren([o, fern], os.path.join(T.ZIEL_GLB, f"strohdach_{satz}_{fassung}.glb"))


if __name__ == "__main__":
    main()
