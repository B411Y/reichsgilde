"""Neubau der Gebaeude, Probe: Wohnhaus Mensch, Stufe 1 (Gemeiner), Grundform 1 (schmal und hoch) - aussen und innen.

    ~/werkzeuge/blender/blender.sh -b --python tools/modelle/neubau/wohnhaus_mensch_s1_g1.py -- [--bilder=<ordner>] [--ohne-ao]

Schreibt
    game/assets/modelle/gebaeude/neubau/wohnhaus_mensch_s1_g1.glb         Huelle: Knoten Haus, Dach, Scheiben, Anker_Tuer, Anker_Schornstein
    game/assets/modelle/gebaeude/neubau/wohnhaus_mensch_s1_g1_innen.glb   Innenraum (im Spiel der Knoten InteriorRoot): Raum, Glas, fuenf Moebel-Cluster
    game/assets/texturen/neubau/wohnhaus_mensch_s1_g1_ao.png, ..._innen_ao.png   gebackene Verdeckung auf UV2 (512 x 512)

Regeln aus dem Style-Guide (3D-Asset-Pipeline, November 2026): Budget 1.500-3.500 Dreiecke, Alpha-Cards an Traufe, First und
Giebel, Dach in drei ueberlappenden Stufen, Sockel eingelassen, UV1 auf dem Trim-Sheet (trimsheet.py), UV2 ueberlappungsfrei
(Smart UV Project, Rand 0,02) mit gebackener Verdeckung, Eckenfarbe Rot auf den Fensterlaeden.
Fuers Spiel (Stadtansicht.Modelle.cs, .Brandschaden.cs, .Neubau.cs): Vorderseite bei -Y (im Spiel +Z), Grundflaeche 6 x 5,6 m
(x -3..3, y -3..2,6) wie das bisherige fachwerkhaus.glb; Materialnamen "Stroh", "Strohkante", "Fachwerk", "Lehmputz",
"Bruchstein", "Fenster" - nach ihnen greifen Brandschaden, Fensterlicht, Traufen und Kaminrauch.
Innen und aussen entstehen aus denselben Massen (MASSE, FENSTER): gleiche Waende, Fenster und Tuer an derselben Stelle.
"""
import math
import os
import sys

import bpy
from mathutils import Vector

HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HIER)
import netzbau                                                   # noqa: E402
from netzbau import ROT, Teil                                      # noqa: E402
from trimsheet import BAENDER_AUSSEN, BAENDER_INNEN, FELDER_INNEN  # noqa: E402
import holzlage                                                    # noqa: E402  (echtes Fachwerk: eine Holzlage je Wand, Nutzer 21.11.2026)

GIEBEL_LAGEN = []          # gebaute Holzlagen der Giebel: (Punkt x=0 der Giebelebene, Normale, Traufe, First, Lage)
LAGEN = []                 # gebaute Holzlagen der Waende: (Punkt s=0 der Wand, Normale, z0, z1, Lage) – fuer die Laeden (nur auf freiem Gefach)
OHNE_SPITZE = [None]       # Giebel mit dem Ochsenauge der Halblinge: ueber dieser Hoehe keine Hoelzer (Spitzsaeule, Hahnenbalken, Streben)
SCHLOT_TRIPO = None   # (z, x0) des Schlot-Anfangs, wenn der Tripo-Kamin steht (setzt __main__)
TRIPO_MOEBEL = False        # Moebel der Stube aus Tripo-Teilen (tools/modelle/moebel/moebel_s1.py); nur der Einstieg dieser Datei schaltet es ein, die
                           # anderen Grundformen und Voelker, die diese Datei einbinden, bauen ihre Moebel weiter selbst (Nutzer 08.12.2026)
FACHWERK_ECHT = False      # echtes Fachwerk (buendig, geschlossen, Spalt 0); setzen die Einstiege der Menschen und Halblinge der Stufe 1
TIEFE_HOLZ = 0.05

WURZEL = os.path.dirname(os.path.dirname(os.path.dirname(HIER)))
NAME = "wohnhaus_mensch_s1_g1"
ZIEL_MODELL = os.path.join(WURZEL, "game", "assets", "modelle", "gebaeude", "neubau")
ZIEL_TEXTUR = os.path.join(WURZEL, "game", "assets", "texturen", "neubau")

# ── Masse (Meter) ────────────────────────────────────────────────────────────────────────────────────────────────────
BX = 2.2                    # halbe Breite des Erdgeschosses (aussen)
VORN, HINTEN = -2.6, 2.4    # Erdgeschoss aussen; die Grundflaeche (mit Dachueberstand und Stufe) reicht von -3,0 bis 2,6
T = 0.22                    # Wandstaerke
KRAG = 0.22                 # Auskragung des Obergeschosses nach vorn und zu den Seiten
Z_BODEN = 0.15              # Fussboden innen
Z_SOCKEL = 0.45             # Oberkante des Bruchsteinsockels
Z_OG = 2.55                 # Unterkante Obergeschoss (Schwelle)
LICHT_UNTER_OG = 0.55       # Grundlicht Licht_Raum so weit unter Z_OG, 0,35 m unter den Deckenbalken (2,35 m): in 3,4-3,6 m stand es
                            # ueber der Galerie, deren Unterseite und die Balken bekamen kein direktes Licht (12c, 18.11.2026)
Z_TRAUFE = 4.85             # Oberkante der Seitenwaende
NEIGUNG = math.tan(math.radians(52))
UEBER = 0.38                # Dachueberstand an der Traufe (waagerecht)
DACH_VORN, DACH_HINTEN = -3.0, 2.6
STROH = 0.28                # Dicke der Strohdeckung (senkrecht)
OX = BX + KRAG              # halbe Breite des Obergeschosses
OVORN = VORN - KRAG
Z_FIRST = Z_TRAUFE + OX * NEIGUNG          # Unterseite des Dachs am First
PFETTE = 0.14               # Fusspfette unter den Sparrenfuessen: so weit steht sie vor der Traufwand
GALERIE_AB = 0.6            # die Schlafgalerie liegt ueber dem hinteren Teil (y ab hier)
KAMIN = (1.38, 1.98, -0.30, 0.40)         # Schlot (x0, x1, y0, y1): innen an der rechten Wand hinter der Raummitte (die Tuer bleibt frei), oben durchs Dach
Z_HAUBE = 1.95                            # Unterkante der Herdhaube: 1,80 m ueber dem Fussboden
TUER_HOCH = 2.00                          # lichte Hoehe der Haustuer ueber dem Fussboden (Figur 1,75 m)
OG_FENSTER = (3.50, 4.30)                 # Bruestung 0,83 m ueber dem Galerieboden

# ── Konstruktionsregel Fachwerk (Rueckmeldung des Nutzers 14.11.2026, wie Stufe 2: wohnhaus_mensch_s23_masse.py) ─────────
#    Jede Fachwerkwand eines Geschosses: Schwelle unten, Raehm oben, Staender (Eckstaender buendig an den Enden) in einem
#    REGELMAESSIGEN Raster mit Achsabstand um RASTER_ZIEL; dazwischen die Gefache. Eine Oeffnung fuellt genau ein Gefach:
#    zwischen zwei Staendern (Breite = Achsabstand minus Staenderbreite) und zwischen Brustriegel und Sturzriegel, die in einer
#    Hoehe durch das Geschoss laufen (gleiche Fenster je Geschoss und Seite). Gefache ohne Oeffnung: Brust- und Sturzriegel; die
#    Eckgefache tragen spiegelgleiche Streben. Giebel: dasselbe Achsraster bis unter die Giebelsparren, die Oeffnung im mittleren
#    Gefach, der Kehlbalken ist ihr Sturz, darueber Hahnenbalken und Spitzsaeule bis zum First; alles spiegelgleich zur Giebelachse.
BW = 0.17                       # Staenderbreite
RIEGEL = 0.14                   # Hoehe der Riegel
RASTER_ZIEL = 0.95              # Achsabstand, um den das Raster gelegt wird
# Zahl der Gefache, wo sie von der naechsten ganzen Zahl abweicht: die Traufseiten des Obergeschosses (5,22 m) bekommen sechs
# Gefache (Achsabstand 0,84 statt 1,01), damit das Fenster rechts frei vom Schlot und nicht im Eckgefach liegt.
RASTER_N = {"links_og": 6, "rechts_og": 6}


def raster(laenge, n=None, ziel=RASTER_ZIEL, b=BW):
    """Achsen der Staender einer Wand der Laenge `laenge` (ab ihrem Ursprung): Eckstaender buendig an den Enden, dazwischen
    gleiche Abstaende (n Gefache, sonst die ganze Zahl, die dem Ziel am naechsten kommt). Gibt (Achsen, Achsabstand) zurueck."""
    n = n or max(1, round((laenge - b) / ziel))
    a = (laenge - b) / n
    return [b / 2 + k * a for k in range(n + 1)], a


def gefach(start, laenge, k, n=None):
    """Lichte Weite (a0, a1) des Gefachs k einer Wand, die bei `start` (Weltkoordinate entlang der Wand) beginnt."""
    achsen, _ = raster(laenge, n)
    return (start + achsen[k] + BW / 2, start + achsen[k + 1] - BW / 2)


_v = lambda k: gefach(-OX, 2 * OX, k)                              # Giebelseiten des Obergeschosses: fuenf Gefache (0,93 m)
_s = lambda k: gefach(OVORN, HINTEN - OVORN, k, RASTER_N["links_og"])   # Traufseiten: sechs Gefache (0,84 m)
# Ladeluke im mittleren Gefach des vorderen Giebels: steht auf der Giebelschwelle, der Kehlbalken (1,45 ueber der Traufe, auf
# derselben Hoehe wie die Kehlbalken des Dachstuhls innen) ist ihr Sturz
LUKE = (_v(2), (Z_TRAUFE + 0.17, Z_TRAUFE + 1.45 - 0.08))

# Oeffnungen: Wand, (a0, a1) entlang der Wand in Weltkoordinaten (x bei vorn/hinten, y bei links/rechts), (z0, z1), Art
FENSTER = [
    ("vorn_eg", (0.62, 1.58), (Z_BODEN, Z_BODEN + TUER_HOCH), "tuer"),
    ("vorn_eg", (-1.35, -0.35), (1.05, 2.00), "fenster"),
    ("links_eg", (-0.50, 0.40), (1.10, 1.95), "fenster"),
    # Obergeschoss (Fachwerk): je ein Gefach; zur Gasse spiegelgleich das zweite und vierte, hinten das mittlere
    ("vorn_og", _v(1), OG_FENSTER, "fenster"),
    ("vorn_og", _v(3), OG_FENSTER, "fenster"),
    ("links_og", _s(1), OG_FENSTER, "fenster"),
    ("rechts_og", _s(4), OG_FENSTER, "fenster"),
    ("hinten_og", _v(2), OG_FENSTER, "fenster"),
]
# Waende: Name -> (Ursprung aussen, Richtung, Breite, Normale nach aussen); innen liegt dieselbe Wand um T nach innen versetzt
WAENDE = {
    "vorn_eg": ((-BX, VORN), (1, 0), 2 * BX, (0, -1)),
    "hinten_eg": ((-BX, HINTEN), (1, 0), 2 * BX, (0, 1)),
    "links_eg": ((-BX, VORN), (0, 1), HINTEN - VORN, (-1, 0)),
    "rechts_eg": ((BX, VORN), (0, 1), HINTEN - VORN, (1, 0)),
    "vorn_og": ((-OX, OVORN), (1, 0), 2 * OX, (0, -1)),
    "hinten_og": ((-OX, HINTEN), (1, 0), 2 * OX, (0, 1)),
    "links_og": ((-OX, OVORN), (0, 1), HINTEN - OVORN, (-1, 0)),
    "rechts_og": ((OX, OVORN), (0, 1), HINTEN - OVORN, (1, 0)),
}
MITTE = Vector((0, 0, 3.0))


def loecher(wand):
    """Oeffnungen einer Wand in Wandkoordinaten (s ab dem Ursprung der Wand)."""
    (ox, oy), (ex, ey), _, _ = WAENDE[wand]
    start = ox if ex else oy
    return [(a0 - start, a1 - start, z0, z1, art) for w, (a0, a1), (z0, z1), art in FENSTER if w == wand]


def punkt(wand, s, z, raus=0.0):
    (ox, oy), (ex, ey), _, (nx, ny) = WAENDE[wand]
    return Vector((ox + ex * s + nx * raus, oy + ey * s + ny * raus, z))


def dach_z(x, oben=False):
    """Hoehe des Dachs (Unterseite, mit `oben` die Oberkante der Deckung ohne Stufen) ueber der Stelle x."""
    return Z_FIRST - abs(x) * NEIGUNG + (STROH if oben else 0.0)


def _bauen(h, lage, P, n3, name, wand=None):
    """Prueft (Ueberlappung, Spalt 0) und baut die Holzlage; P(s, z) liegt auf der Wand, n3 zeigt nach aussen."""
    befunde = lage.pruefen()
    if befunde: print("HOLZLAGE", name, befunde[:3])
    nv = Vector(n3)
    lage.bauen(h, lambda s_, z_, r_: Vector(P(s_, z_)) + nv * r_, nv, tiefe=TIEFE_HOLZ, wand=wand)


def fachwerk_wand_lage(h, P, breite, n3, z0, z1, oeffnungen, n=None, raehm=True, riegel=True, z_fenster=OG_FENSTER, stoss=None):
    """Wie fachwerk_wand, aber als eine Holzlage (Nutzer 21.11.2026 „sauberer bauen“): alle Hoelzer buendig in einer Ebene, zu einem
    Netz vereinigt, Streben auf ihr Gefach zugeschnitten. stoss 'kappe': Schwelle, Raehm und Eckstaender laufen um die Holztiefe ueber
    die Ecke (decken die Nachbarwand), 'buendig': enden an der Ecke."""
    b, r = BW, RIEGEL
    achsen, _ = raster(breite, n)
    gefache = [(achsen[k] + b / 2, achsen[k + 1] - b / 2) for k in range(len(achsen) - 1)]
    belegt = {}
    for s0, s1, za, zb, art in oeffnungen:
        k = next((k for k, (g0, g1) in enumerate(gefache) if abs(s0 - g0) < 0.01 and abs(s1 - g1) < 0.01), None)
        if k is None: raise SystemExit(f"Oeffnung {s0:.3f}..{s1:.3f} liegt in keinem Gefach (Raster {[round(a, 3) for a in achsen]})")
        belegt[k] = (za, zb, art)
    for g0, g1 in gefache:
        if not (0.30 - 1e-6 <= g1 - g0 <= 1.30 + 1e-6): print("HOLZLAGE Gefach", f"{g1 - g0:.2f} m")
    e = TIEFE_HOLZ if stoss == "kappe" else 0.0
    lage = holzlage.Holzlage()
    tueren = sorted(gefache[k] for k, (_, _, art) in belegt.items() if art == "tuer")
    kanten = [-e] + [x for g0, g1 in tueren for x in (g0, g1)] + [breite + e]
    for a, c in zip(kanten[0::2], kanten[1::2]):
        if c - a > 0.02: lage.holz((a, z0 + 0.10), (c, z0 + 0.10), 0.20, "balken_c", 0, gerade=True)          # Schwelle
    if raehm:
        lage.holz((-e, z1 - 0.09), (breite + e, z1 - 0.09), 0.18, "balken_b", 0, gerade=True)                 # Raehm
    oben = z1 - (0.18 if raehm else 0.0)
    for i, s_ in enumerate(achsen):
        a, c = s_ - b / 2 - (e if i == 0 else 0.0), s_ + b / 2 + (e if i == len(achsen) - 1 else 0.0)
        unten = z0 if any(abs(g1 - (s_ - b / 2)) < 1e-6 or abs(g0 - (s_ + b / 2)) < 1e-6 for g0, g1 in tueren) else z0 + 0.20
        lage.holz(((a + c) / 2, unten), ((a + c) / 2, oben), c - a, "balken_a", 0, gerade=True)
    if riegel:
        for k, (g0, g1) in enumerate(gefache):
            if k in belegt:
                za, zb, art = belegt[k]
                if art != "tuer": lage.holz((g0, za - r / 2), (g1, za - r / 2), r, "balken_b", 2, gerade=True)   # Brustriegel
                if zb + r < oben: lage.holz((g0, zb + r / 2), (g1, zb + r / 2), r, "balken_b", 2, gerade=True)  # Sturzriegel
                continue
            if k in (0, len(gefache) - 1) and len(gefache) > 2 and g1 - g0 >= 0.45:               # Eckgefach: Strebe
                aussen, innen = (g0, g1) if k == 0 else (g1, g0)
                lage.holz((aussen, z0 + 0.20), (innen, oben), 0.13, "balken_a", 1, zuschnitt=holzlage.kasten(g0, g1, z0 + 0.20, oben))
                continue
            lage.holz((g0, z_fenster[0] - r / 2), (g1, z_fenster[0] - r / 2), r, "balken_b", 2, gerade=True)
            lage.holz((g0, z_fenster[1] + r / 2), (g1, z_fenster[1] + r / 2), r, "balken_b", 2, gerade=True)
    _bauen(h, lage, P, n3, "wand", wand=(0.0, breite))
    LAGEN.append((Vector(P(0.0, 0.0)), Vector(n3), z0, z1, lage))


class _Verschoben:
    """Eine Giebel-Holzlage (Koordinate x) in den Wandkoordinaten s = x - dx eines Fensters (fuer laeden_frei)."""

    def __init__(self, lage, dx):
        object.__setattr__(self, "_lage", lage)
        object.__setattr__(self, "_dx", dx)
        object.__setattr__(self, "hoelzer", [([(x - dx, z) for x, z in poly],) + tuple(rest) for poly, *rest in lage.hoelzer])
        object.__setattr__(self, "laeden", getattr(lage, "laeden_v", {}).get(round(dx, 4), []))

    def __setattr__(self, name, wert):
        if name == "laeden":
            if not hasattr(self._lage, "laeden_v"): self._lage.laeden_v = {}
            self._lage.laeden_v[round(self._dx, 4)] = wert
        object.__setattr__(self, name, wert)


def lage_von(p0, n3, z):
    """Die Holzlage der Wand mit dem Ursprung p0 und der Normale n3, die die Hoehe z umfasst (oder None). Giebel (Normale +-y) sind in
    x gebaut: sie werden auf den Ursprung der Fensterwand verschoben."""
    p0, n3 = Vector(p0), Vector(n3)
    for q, n, z0, z1, lage in LAGEN:
        if (q - p0).length < 1e-4 and (n - n3).length < 1e-4 and z0 - 1e-4 <= z <= z1 + 1e-4: return lage
    for q, n, z0, z1, lage in GIEBEL_LAGEN:
        if abs(q.y - p0.y) < 0.06 and (n - n3).length < 1e-4 and z0 - 1e-4 <= z <= z1 + 1e-4: return _Verschoben(lage, p0.x)
    return None


def laeden_frei(lage, s0, s1, t0, t1, breite, haelfte=True):
    """Offene Laeden nur auf freiem Gefach (Nutzer 21.11.2026): das freie Stueck Wand neben dem Fenster in Fensterhoehe (zwischen den
    Hoelzern); der Laden ist so breit wie das halbe Fenster, hoechstens so breit wie das freie Stueck (mindestens 0,22 m)."""
    sperren = [(min(q[0] for q in poly), max(q[0] for q in poly)) for poly, *_ in lage.hoelzer
               if max(q[1] for q in poly) > t0 - 0.02 and min(q[1] for q in poly) < t1 + 0.02]
    sperren.append((s0 - 0.04, s1 + 0.04))
    sperren.sort()
    frei, x = [], 0.0
    for a, e in sperren:
        if a > x: frei.append((x, a))
        x = max(x, e)
    if x < breite: frei.append((x, breite))
    halb = (s1 - s0) / 2 if haelfte else (s1 - s0) * 0.55
    aus = []
    links = [f for f in frei if f[1] <= s0 + 1e-6]
    rechts = [f for f in frei if f[0] >= s1 - 1e-6]
    if links:
        a, e = links[-1]; w = min(halb, e - a - 0.04)
        if w >= 0.22: aus.append((e - 0.02 - w, e - 0.02))
    if rechts:
        a, e = rechts[0]; w = min(halb, e - a - 0.04)
        if w >= 0.22: aus.append((a + 0.02, a + 0.02 + w))
    # ein freies Feld traegt hoechstens einen Laden (zwischen zwei Fenstern sonst zwei uebereinander)
    belegt = getattr(lage, "laeden", [])
    aus = [(a, e) for a, e in aus if not any(min(e, e2) - max(a, a2) > -0.02 and max(t0, u0) < min(t1, u1) for a2, e2, u0, u1 in belegt)]
    lage.laeden = belegt + [(a, e, t0, t1) for a, e in aus]
    return aus


def fachwerk_wand(h, P, breite, n3, z0, z1, oeffnungen, n=None, raehm=True, riegel=True, z_fenster=OG_FENSTER, stoss=None):
    """Fachwerk einer Geschosswand nach der Konstruktionsregel (auch fuer wohnhaus_mensch_s1.py): Schwelle (an Tueren
    unterbrochen), Raehm, Staender im regelmaessigen Raster; jede Oeffnung (s0, s1, za, zb, art; Wandkoordinaten) fuellt genau ein
    Gefach – Fenster zwischen Brust- und Sturzriegel, Tueren unter dem Sturzriegel. Gefache ohne Oeffnung: Brust- und Sturzriegel
    auf der Hoehe der Fenster (`z_fenster`), in den beiden Eckgefachen statt dessen spiegelgleiche Streben (vom Eckstaender unten
    nach innen oben). Ohne `riegel` (Kniestock) nur Schwelle, Raehm und Staender. P(s, z): Punkt auf der Wand."""
    if FACHWERK_ECHT:
        return fachwerk_wand_lage(h, P, breite, n3, z0, z1, oeffnungen, n, raehm, riegel, z_fenster, stoss)
    holz, b, r = "Fachwerk", BW, RIEGEL
    achsen, _ = raster(breite, n)
    gefache = [(achsen[k] + b / 2, achsen[k + 1] - b / 2) for k in range(len(achsen) - 1)]
    belegt = {}
    for s0, s1, za, zb, art in oeffnungen:
        k = next((k for k, (g0, g1) in enumerate(gefache) if abs(s0 - g0) < 0.01 and abs(s1 - g1) < 0.01), None)
        if k is None: raise SystemExit(f"Oeffnung {s0:.3f}..{s1:.3f} liegt in keinem Gefach (Raster {[round(a, 3) for a in achsen]})")
        belegt[k] = (za, zb, art)
    tueren = sorted(gefache[k] for k, (_, _, art) in belegt.items() if art == "tuer")

    def ende(tiefe):
        """Enden von Schwelle und Raehm an den Ecken: 'kappe' laeuft um die eigene Tiefe ueber die Ecke (deckt die Balken der
        Nachbarwand) und bekommt Stirnflaechen, 'buendig' endet an der Ecke – so decken sich die Balken zweier Waende an der Ecke
        nicht (deckungsgleiche Flaechen backen schwarz). Ohne Angabe wie bisher 5 cm ueber die Ecke."""
        return {"kappe": tiefe, "buendig": 0.0}.get(stoss, 0.05)

    def stirn(s, zm, hoehe, tiefe, aussen):
        o = Vector(P(s, zm - hoehe / 2))
        h.rechteck(holz, o, n3, (0, 0, 1), tiefe, hoehe, "balken_c", weg_von=Vector(P(s - aussen, zm)))
    e = ende(0.07)
    kanten = [-e] + [x for g0, g1 in tueren for x in (g0, g1)] + [breite + e]
    for a, c in zip(kanten[0::2], kanten[1::2]):
        h.brett(holz, P(a, z0 + 0.10), P(c, z0 + 0.10), 0.20, n3, "balken_c", tiefe=0.07)          # Schwelle
    if stoss == "kappe":
        stirn(-e, z0 + 0.10, 0.20, 0.07, -1); stirn(breite + e, z0 + 0.10, 0.20, 0.07, 1)
    e = ende(0.06)
    if raehm:
        h.brett(holz, P(-e, z1 - 0.09), P(breite + e, z1 - 0.09), 0.18, n3, "balken_b", tiefe=0.06)
        if stoss == "kappe": stirn(-e, z1 - 0.09, 0.18, 0.06, -1); stirn(breite + e, z1 - 0.09, 0.18, 0.06, 1)
    oben = z1 - (0.18 if raehm else 0.0)
    for s in achsen:
        h.brett(holz, P(s, z0 + 0.20), P(s, oben), b, n3, "balken_a", laengs="v")
    if not riegel: return
    for k, (g0, g1) in enumerate(gefache):
        if k in belegt:
            za, zb, art = belegt[k]
            if art != "tuer": h.brett(holz, P(g0, za - r / 2), P(g1, za - r / 2), r, n3, "balken_b", tiefe=0.045)   # Brustriegel
            if zb + r < oben: h.brett(holz, P(g0, zb + r / 2), P(g1, zb + r / 2), r, n3, "balken_b", tiefe=0.045)  # Sturzriegel
            continue
        if k in (0, len(gefache) - 1) and len(gefache) > 2:                                   # Eckgefach: Strebe
            aussen, innen = (g0, g1) if k == 0 else (g1, g0)
            h.brett(holz, P(aussen, z0 + 0.22), P(innen, oben - 0.02), 0.13, n3, "balken_a", tiefe=0.045)
            continue
        h.brett(holz, P(g0, z_fenster[0] - r / 2), P(g1, z_fenster[0] - r / 2), r, n3, "balken_b", tiefe=0.045)
        h.brett(holz, P(g0, z_fenster[1] + r / 2), P(g1, z_fenster[1] + r / 2), r, n3, "balken_b", tiefe=0.045)


def giebel_fachwerk_lage(h, y, aussen, ox, zt, zf, neigung, oeffnung, z_oeffnung, n=None):
    """Wie giebel_fachwerk, aber als eine Holzlage (buendig, geschlossen, zugeschnitten, Spalt 0), spiegelgleich zur Giebelachse."""
    b, r = BW, RIEGEL
    xk = lambda z: ox - (z - zt) / neigung
    achsen = [s_ - ox for s_ in raster(2 * ox, n)[0]]
    z_br, z_kb = z_oeffnung
    oben_schwelle = min(zt + 0.17, z_br)
    zk = z_kb + 0.08
    zh = zk + 0.55 * (zf - zk)
    x0 = ox + 0.02
    innen = holzlage.kasten(-x0, x0, zt, zf + 1.0)              # unter den Giebelsparren (Mittellinie bis zum First, 0,16 breit)
    for sg in (-1, 1):
        ax, az, bx, bz = sg * x0, zt - 0.02, 0.0, zf - 0.02
        dx, dz = bx - ax, bz - az
        l = math.hypot(dx, dz); dx, dz = dx / l, dz / l
        nx, nz = (dz, -dx)
        if nz > 0: nx, nz = -nx, -nz
        innen = holzlage.schneide(innen, (ax + nx * 0.08, az + nz * 0.08), (nx, nz))
    lage = holzlage.Holzlage(achse=0.0, umriss=[(-x0 - 0.3, zt - 0.01), (x0 + 0.3, zt - 0.01), (0.0, zf + 0.3)])
    # ab der Traufhoehe (darunter liegt das Raehm der Wand in derselben Ebene: nicht deckungsgleich)
    lage.holz((-x0, (zt + oben_schwelle) / 2), (x0, (zt + oben_schwelle) / 2), oben_schwelle - zt, "balken_c", 0, gerade=True)
    for sg in (-1, 1):
        lage.holz((sg * x0, zt - 0.02), (0.0, zf - 0.02), 0.16, "balken_c", 0, zuschnitt=holzlage.kasten(-x0 - 1.0, x0 + 1.0, zt, zf))   # Giebelsparren
    lage.holz((-x0, zk), (x0, zk), 0.16, "balken_b", 1, zuschnitt=innen)                                     # Kehlbalken
    spitze = OHNE_SPITZE[0] is None
    if spitze:
        lage.holz((-x0, zh), (x0, zh), 0.15, "balken_b", 1, zuschnitt=innen)                                 # Hahnenbalken
        lage.holz((0.0, zk), (0.0, zf), b, "balken_a", 0, zuschnitt=holzlage.schnitt(innen, holzlage.kasten(-x0, x0, zk + 0.08, zf + 1.0)))  # Spitzsaeule
    unter_kehl = holzlage.schnitt(innen, holzlage.kasten(-x0, x0, zt, zk - 0.08))     # Staender enden unter dem Kehlbalken
    innen_x = []
    for x in achsen:
        if abs(x) < 1e-6: continue
        feld = unter_kehl if abs(x) < xk(zk) else innen
        if not holzlage.schnitt(holzlage.kasten(x - b / 2, x + b / 2, oben_schwelle, oben_schwelle + 0.35), feld): continue
        lage.holz((x, oben_schwelle), (x, zf), b, "balken_a", 0, zuschnitt=feld)                               # Staender
        if 0 < x < xk(zk): innen_x.append(x)
    x_bis = max(innen_x) if innen_x else 0.0
    if z_br - oben_schwelle >= 0.25 and x_bis > b:
        lage.holz((-(x_bis - b / 2), z_br - r / 2), (x_bis - b / 2, z_br - r / 2), r, "balken_b", 2, gerade=True)   # Brustriegel
    for sg in (-1, 1):
        # keine Strebe zum Sparren in den schmalen Randfeldern (lag fast am Staender, wirkte krumm; Bildpruefung 21.11.2026)
        if spitze:
            lage.holz((sg * (xk(zk) - 0.15), zk + 0.08), (sg * (b / 2), zh - 0.075), 0.12, "balken_a", 1,
                      zuschnitt=holzlage.schnitt(innen, holzlage.kasten(-x0, x0, zk + 0.08, zh - 0.075)))            # Strebe ueber dem Kehlbalken
    for k in range(len(achsen) - 1):                                                                         # Gefachbreite (lichte)
        g0, g1 = achsen[k] + b / 2, achsen[k + 1] - b / 2
        if g1 - g0 > 1.30 + 1e-6: print("HOLZLAGE Gefach Giebel", f"{g1 - g0:.2f} m")
    _bauen(h, lage, lambda s_, z_: (s_, y, z_), (0, aussen, 0), "giebel", wand=(-ox, ox))
    GIEBEL_LAGEN.append((Vector((0.0, y, 0.0)), Vector((0, aussen, 0)), zt, zf, lage))
    return zk


def giebel_fachwerk(h, y, aussen, ox, zt, zf, neigung, oeffnung, z_oeffnung, n=None):
    """Giebelfachwerk nach der Konstruktionsregel (auch fuer wohnhaus_mensch_s1.py): dasselbe Staenderraster wie die Wand darunter
    (Breite 2 * ox, Mitte x = 0), Giebelschwelle, die Oeffnung (x0, x1) im mittleren Gefach zwischen Schwelle bzw. Brustriegel und
    Kehlbalken (der Kehlbalken ist ihr Sturz), Staender bis unter den Kehlbalken bzw. die Giebelsparren, darueber Hahnenbalken
    und Spitzsaeule bis zum First, Streben ueber dem Kehlbalken; Giebelsparren am Ortgang; alles spiegelgleich zur Giebelachse.
    `oeffnung` None: der Giebel ohne Oeffnung hat dieselben Hoehen (`z_oeffnung`) wie der gegenueberliegende."""
    if FACHWERK_ECHT:
        return giebel_fachwerk_lage(h, y, aussen, ox, zt, zf, neigung, oeffnung, z_oeffnung, n)
    holz, b, r = "Fachwerk", BW, RIEGEL
    n3 = (0, aussen, 0)
    xk = lambda z: ox - (z - zt) / neigung
    dach = lambda x: zf - abs(x) * neigung - 0.10                  # Unterkante der Giebelsparren an der Stelle x
    achsen = [s - ox for s in raster(2 * ox, n)[0]]
    z_br, z_kb = z_oeffnung
    oben_schwelle = min(zt + 0.17, z_br)                           # steht die Oeffnung (fast) auf der Schwelle, ist diese ihr Brustriegel
    zk = z_kb + 0.08                                               # Kehlbalken (0,16 hoch), Unterkante = Sturz der Oeffnung
    zh = zk + 0.55 * (zf - zk)                                     # Hahnenbalken
    h.brett(holz, (-ox - 0.02, y, (zt - 0.01 + oben_schwelle) / 2), (ox + 0.02, y, (zt - 0.01 + oben_schwelle) / 2), oben_schwelle - zt + 0.01, n3, "balken_c", tiefe=0.07)   # Giebelschwelle
    # Wo sich Hoelzer kreuzen oder ueberlappen, liegt eines 5 mm vor dem anderen (gleiche Tiefe hiesse deckungsgleiche Flaechen,
    # die flackern und schwarz backen): Giebelsparren vor der Schwelle, der rechte vor dem linken, Hahnenbalken vor der Spitzsaeule.
    for s in (-1, 1):
        h.brett(holz, (s * (ox + 0.02), y, zt - 0.02), (s * 0.02, y, zf - 0.02), 0.16, n3, "balken_c", tiefe=0.075 if s < 0 else 0.08)   # Giebelsparren (Ortgang)
    h.brett(holz, (-xk(zk), y, zk), (xk(zk), y, zk), 0.16, n3, "balken_b")                                        # Kehlbalken
    h.brett(holz, (-xk(zh), y, zh), (xk(zh), y, zh), 0.15, n3, "balken_b", tiefe=0.055)                           # Hahnenbalken
    h.brett(holz, (0.0, y, zk + 0.08), (0.0, y, zf - 0.05), b, n3, "balken_a", laengs="v")                       # Spitzsaeule
    innen = []
    for x in achsen:
        if abs(x) < 1e-6 or dach(x) - oben_schwelle < 0.35: continue
        st_oben = min(dach(x), zk - 0.08) if abs(x) < xk(zk) else dach(x)
        h.brett(holz, (x, y, oben_schwelle), (x, y, st_oben), b, n3, "balken_a", laengs="v")               # Staender
        if 0 < x < xk(zk): innen.append(x)
    x_bis = max(innen) if innen else 0.0
    if z_br - oben_schwelle >= 0.25:                                                                         # Brustriegel unter der Oeffnung
        h.brett(holz, (-(x_bis - b / 2), y, z_br - r / 2), (x_bis - b / 2, y, z_br - r / 2), r, n3, "balken_b", tiefe=0.045)
    for s in (-1, 1):
        # aeussere Gefache: Strebe vom Staender unten nach aussen oben bis unter den Sparren
        for x in achsen:
            if x > x_bis + 1e-6 and dach(x) - oben_schwelle >= 0.35:
                x2 = x + 0.55
                h.brett(holz, (s * (x - b / 2), y, oben_schwelle + 0.06), (s * x2, y, dach(x2) - 0.08), 0.12, n3, "balken_a", tiefe=0.04)
        # ueber dem Kehlbalken: Strebe von dessen Ende zur Spitzsaeule unter dem Hahnenbalken
        h.brett(holz, (s * (xk(zk) - 0.15), y, zk + 0.10), (s * (b / 2), y, zh - 0.10), 0.12, n3, "balken_a", tiefe=0.04)
    return zk


# ═══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
#  Aussen
# ═══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════

def fensterstock(teil, stoff, wand, s0, s1, z0, z1, band):
    """Echter Fensterstock in der Oeffnung: Holzrahmen rundum (5 cm breit, 7 cm tief) und Holzkreuz in der Mitte (4,5 x 5,5 cm),
    mittig in der Wand – von aussen und von innen dasselbe Holz; das Glas liegt in der Mitte dahinter bzw. davor."""
    _, _, _, n = WAENDE[wand]
    n3 = (n[0], n[1], 0)
    P = lambda s, z: punkt(wand, s, z, -T / 2)
    sm, zm = (s0 + s1) / 2, (z0 + z1) / 2
    for a, b in ((P(s0, z0 + 0.025), P(s1, z0 + 0.025)), (P(s0, z1 - 0.025), P(s1, z1 - 0.025)), (P(s0 + 0.025, z0 + 0.05), P(s0 + 0.025, z1 - 0.05)), (P(s1 - 0.025, z0 + 0.05), P(s1 - 0.025, z1 - 0.05))):
        teil.stab(stoff, a, b, 0.07, band, breite=0.05, oben=n3)
    teil.stab(stoff, P(sm, z0 + 0.05), P(sm, z1 - 0.05), 0.055, band, breite=0.045, oben=n3)
    teil.stab(stoff, P(s0 + 0.05, zm), P(s1 - 0.05, zm), 0.055, band, breite=0.045, oben=n3)


def baue_haus():
    h = Teil("Haus", BAENDER_AUSSEN, saat=11)
    lehm, holz, stein = "Lehmputz", "Fachwerk", "Bruchstein"
    umfang = 0.0
    for wand in ("vorn_eg", "rechts_eg", "hinten_eg", "links_eg"):
        (ox, oy), (ex, ey), breite, n = WAENDE[wand]
        o, eu = (ox, oy, 0), (ex, ey, 0)
        l = [x[:4] for x in loecher(wand)]
        # Sockel aus Bruchstein, 12 cm in den Boden eingelassen (keine Unterseite)
        tuer = [x for x in l if x[2] < Z_SOCKEL]
        h.wand(stein, o, eu, breite, -0.12, Z_SOCKEL, "bruchstein", loecher=[(a, b, c, min(d, Z_SOCKEL + 1)) for a, b, c, d in tuer], hoehe=Z_SOCKEL + 0.12, zbasis=-0.12, weg_von=MITTE, u_start=umfang)
        h.wand(lehm, o, eu, breite, Z_SOCKEL, Z_OG, "putz", loecher=l, zbasis=Z_SOCKEL, laibung=(holz, "balken_c"), laibung_tiefe=T, weg_von=MITTE, u_start=umfang)
        umfang += breite
    for wand in ("vorn_og", "rechts_og", "hinten_og", "links_og"):
        (ox, oy), (ex, ey), breite, n = WAENDE[wand]
        l = [x[:4] for x in loecher(wand)]
        h.wand(lehm, (ox, oy, 0), (ex, ey, 0), breite, Z_OG, Z_TRAUFE, "putz", loecher=l, zbasis=Z_OG, hoehe=Z_TRAUFE - Z_OG, laibung=(holz, "balken_c"), laibung_tiefe=T, weg_von=MITTE, u_start=umfang)
        umfang += breite
    # Giebel vorn und hinten: Trapez bis zum Kehlbalken (Sturz der Ladeluke), darueber das Dreieck
    zk = LUKE[1][1] + 0.08
    xk = OX - (zk - Z_TRAUFE) / NEIGUNG
    for y, n in ((OVORN, -1), (HINTEN, 1)):
        o, eu = (-OX, y, 0), (1, 0, 0)
        h.welt(lehm, [(-OX, y, Z_TRAUFE), (OX, y, Z_TRAUFE), (xk, y, zk), (-xk, y, zk)], "putz", o, eu, Z_TRAUFE, zk - Z_TRAUFE, weg_von=MITTE)
        h.welt(lehm, [(-xk, y, zk), (xk, y, zk), (0, y, Z_FIRST)], "putz", o, eu, zk, Z_FIRST - zk, weg_von=MITTE)
    # Untersicht der Auskragung (Bretter) und Balkenkoepfe unter der Schwelle
    for (a, b) in (((-OX, OVORN), (OX, VORN)), ((-OX, VORN), (-BX, HINTEN)), ((BX, VORN), (OX, HINTEN))):
        lx, ly = b[0] - a[0], b[1] - a[1]
        h.rechteck(holz, (a[0], a[1], Z_OG), (1, 0, 0), (0, 1, 0), lx, ly, "balken_c", laengs="u" if lx > ly else "v", zu=(0, 0, 0))
    for i in range(6):
        x = -OX + 0.2 + i * (2 * OX - 0.4) / 5
        h.kasten(holz, (x - 0.08, OVORN - 0.02, Z_OG - 0.17), (x + 0.08, VORN + 0.02, Z_OG), "balken_c", ohne=("+z", "+y"), laengs="y")
    for seite in (-1, 1):
        for i in range(4):
            y = VORN + 0.5 + i * 1.4
            h.kasten(holz, (min(seite * BX, seite * (OX + 0.02)), y - 0.08, Z_OG - 0.17), (max(seite * BX, seite * (OX + 0.02)), y + 0.08, Z_OG), "balken_c", ohne=("+z", "-x" if seite > 0 else "+x"), laengs="x")

    # ── Fachwerk des Obergeschosses und der Giebel nach der Konstruktionsregel (fachwerk_wand, giebel_fachwerk) ─────────
    for wand in ("vorn_og", "rechts_og", "hinten_og", "links_og"):
        _, _, breite, n = WAENDE[wand]
        fachwerk_wand(h, lambda s, z, w=wand: punkt(w, s, z), breite, (n[0], n[1], 0), Z_OG, Z_TRAUFE, loecher(wand), n=RASTER_N.get(wand),
                      stoss="kappe" if wand.startswith(("vorn", "hinten")) else "buendig")
    (lx0, lx1), (lz0, lz1) = LUKE
    for y, aussen in ((OVORN, -1), (HINTEN, 1)):
        giebel_fachwerk(h, y, aussen, OX, Z_TRAUFE, Z_FIRST, NEIGUNG, (lx0, lx1) if aussen < 0 else None, (lz0, lz1))
    # Ladeluke im mittleren Gefach des vorderen Giebels (zwei Fluegel in der Akzentfarbe)
    for xa, xb in ((lx0, 0.0), (0.0, lx1)):
        h.brett("Fachwerk", ((xa + xb) / 2, OVORN, lz0), ((xa + xb) / 2, OVORN, lz1), xb - xa - 0.01, (0, -1, 0), "farbholz", tiefe=0.06, farbe=ROT)

    # ── Tuer, Fensterkreuze, Laeden ──────────────────────────────────────────────────────────────────────────────────
    for wand, (a0, a1), (z0, z1), art in FENSTER:
        (ox, oy), (ex, ey), breite, n = WAENDE[wand]
        n3 = Vector((n[0], n[1], 0))
        start = ox if ex else oy
        s0, s1 = a0 - start, a1 - start
        P = lambda s, z, raus=0.0: punkt(wand, s, z, raus)
        eg = wand.endswith("_eg")
        if art == "tuer":
            # Tuerblatt 8 cm zurueckgesetzt, Rahmen und Sturz, zwei Eisenbaender, Steinstufe davor
            for i in range(3):   # drei Bahnen zu je zwei Brettern, Maserung senkrecht
                h.rechteck(holz, P(s0 + i * (s1 - s0) / 3, z0, -0.08), (ex, ey, 0), (0, 0, 1), (s1 - s0) / 3, z1 - z0, "planken", laengs="v", weg_von=MITTE)
            for s in (s0 - 0.07, s1 + 0.07):
                h.brett(holz, P(s, z0), P(s, z1 + 0.14), 0.14, n3, "balken_c", laengs="v")
            h.brett(holz, P(s0 - 0.2, z1 + 0.08), P(s1 + 0.2, z1 + 0.08), 0.17, n3, "balken_c", tiefe=0.07)
            for z in (z0 + 0.45, z1 - 0.4):
                h.rechteck(stein, P(s0 + 0.03, z - 0.035, -0.07), (ex, ey, 0), (0, 0, 1), 0.62, 0.07, "eisen", weg_von=MITTE)
            h.kasten(stein, (a0 - 0.15, VORN - 0.36, -0.12), (a1 + 0.15, VORN, Z_BODEN), "bruchstein", ohne=("-z", "+y"))
            continue
        # Rahmen (unten Fensterbank), Fensterkreuz in der Wandmitte
        # Fensterbank 5 mm unter der Oeffnung: sonst liegt ihre Oberseite in einer Ebene mit der des Brustriegels (deckungsgleich)
        lage = lage_von(punkt(wand, 0.0, 0.0), n3, (z0 + z1) / 2) if FACHWERK_ECHT else None
        if lage is None or isinstance(lage, _Verschoben):   # echtes Fachwerk: der Brustriegel ist die Bank (im Giebel bleibt die Bank)
            h.brett(holz, P(s0 - 0.12, z0 - 0.055), P(s1 + 0.12, z0 - 0.055), 0.10, n3, "balken_c", tiefe=0.08)
        if eg and lage is None:
            h.brett(holz, P(s0 - 0.12, z1 + 0.06), P(s1 + 0.12, z1 + 0.06), 0.12, n3, "balken_c", tiefe=0.06)
            for s in (s0 - 0.06, s1 + 0.06):
                h.brett(holz, P(s, z0), P(s, z1), 0.12, n3, "balken_c", laengs="v")
        fensterstock(h, holz, wand, s0, s1, z0, z1, "balken_c")   # Rahmen und Kreuz als Kantholz, kein aufgelegtes Kreuz
        # Laeden: vorn zwei Fluegel, sonst einer; offen an der Wand, Eckenfarbe Rot = Akzentfarbe je Haus
        lb = (s1 - s0) / 2
        fluegel = [(s0 - lb - 0.03, s0 - 0.03), (s1 + 0.03, s1 + lb + 0.03)] if wand.startswith("vorn") else [(s1 + 0.03, s1 + 2 * lb * 0.55 + 0.03)]
        if lage is not None:   # nur auf freiem Gefach (Nutzer 21.11.2026)
            frei = laeden_frei(lage, s0, s1, z0, z1, breite, haelfte=wand.startswith("vorn"))
            fluegel = frei if wand.startswith("vorn") else frei[-1:]
        for f0, f1 in fluegel:
            if f0 < 0.02 or f1 > breite - 0.02: continue
            vor = (0.085 if not eg else 0.04) if lage is None else TIEFE_HOLZ * 0.3
            za_ = z0 - 0.02 if not FACHWERK_ECHT else z0 + 0.005   # echtes Fachwerk: zwischen Brust- und Sturzriegel (Bildpruefung)
            ze_ = z1 + 0.02 if not FACHWERK_ECHT else z1 - 0.005
            h.rechteck(holz, P(f0, za_, vor), (ex, ey, 0), (0, 0, 1), f1 - f0, ze_ - za_, "farbholz", laengs="v", weg_von=MITTE, farbe=ROT)
            for z in (z0 + 0.12, z1 - 0.12):
                h.rechteck(stein, P(f0, z - 0.03, vor + 0.006), (ex, ey, 0), (0, 0, 1), f1 - f0, 0.06, "eisen", weg_von=MITTE)

    # ── Eckquader im Erdgeschoss (Bruchstein schaut unter dem Putz hervor), Knaggen unter der Auskragung, Bank neben der Tuer ──
    for sx in (-1, 1):
        for y, sy in ((VORN, -1), (HINTEN, 1)):
            hoehen = [(Z_SOCKEL, 0.95, 0.42), (0.95, 1.40, 0.26), (1.40, 1.92, 0.38), (1.92, Z_OG - 0.17, 0.24)]
            for i, (za, zb, lang) in enumerate(hoehen):
                lx, ly = (lang, 0.2) if i % 2 == 0 else (0.2, lang)
                h.rechteck(stein, (sx * BX - (lx if sx > 0 else 0), y + sy * 0.022, za), (1, 0, 0), (0, 0, 1), lx, zb - za, "bruchstein", weg_von=MITTE, anteil=(0.05 + 0.2 * (i % 3), 0.5 + 0.2 * (i % 3)))
                h.rechteck(stein, (sx * (BX + 0.022), y - (ly if sy > 0 else 0), za), (0, 1, 0), (0, 0, 1), ly, zb - za, "bruchstein", weg_von=MITTE, anteil=(0.05 + 0.2 * (i % 3), 0.5 + 0.2 * (i % 3)))
    for sx in (-1, 1):
        for y in (VORN + 0.12, HINTEN - 0.12):       # Knaggen an den Seiten
            a, b, c = Vector((sx * BX, y, Z_OG - 0.62)), Vector((sx * BX, y, Z_OG - 0.17)), Vector((sx * (OX - 0.02), y, Z_OG - 0.17))
            for dy in (-0.07, 0.07):
                h.vieleck(holz, [a + Vector((0, dy, 0)), b + Vector((0, dy, 0)), c + Vector((0, dy, 0))], [(0.1, 0.49), (0.1, 0.43), (0.2, 0.43)], weg_von=(a + c) / 2)
            h.vieleck(holz, [a + Vector((0, -0.07, 0)), a + Vector((0, 0.07, 0)), c + Vector((0, 0.07, 0)), c + Vector((0, -0.07, 0))], [(0.3, 0.49), (0.3, 0.44), (0.45, 0.44), (0.45, 0.49)], weg_von=b)
        a, b, c = Vector((sx * (BX - 0.12), VORN, Z_OG - 0.62)), Vector((sx * (BX - 0.12), VORN, Z_OG - 0.17)), Vector((sx * (BX - 0.12), OVORN + 0.02, Z_OG - 0.17))
        for dx in (-0.07, 0.07):
            h.vieleck(holz, [a + Vector((dx, 0, 0)), b + Vector((dx, 0, 0)), c + Vector((dx, 0, 0))], [(0.1, 0.49), (0.1, 0.43), (0.2, 0.43)], weg_von=(a + c) / 2)
        h.vieleck(holz, [a + Vector((-0.07, 0, 0)), a + Vector((0.07, 0, 0)), c + Vector((0.07, 0, 0)), c + Vector((-0.07, 0, 0))], [(0.3, 0.49), (0.3, 0.44), (0.45, 0.44), (0.45, 0.49)], weg_von=b)
    # Bank unter dem Fenster an der Gasse
    h.kasten(holz, (-1.5, VORN - 0.38, 0.42), (-0.2, VORN - 0.06, 0.48), "balken_b", laengs="x")
    for x in (-1.36, -0.34):
        h.kasten(holz, (x - 0.05, VORN - 0.34, 0.0), (x + 0.05, VORN - 0.10, 0.42), "balken_c", ohne=("-z", "+z"), laengs="z")
    # Scheitholz an der rechten Seitenwand unter der Auskragung, Regenfass an der linken vorderen Ecke; Achsabstand 0,18 m = 1 cm Fuge
    # (vorher 2 cm: durch die Fugen sah man 0,6 m tief bis an die Hauswand, luecken_pruefung „Durchblick“; Mensch-Nachtrag 16.11.2026)
    for i, (y, z) in enumerate([(0.55 + 0.18 * k, 0.09) for k in range(5)] + [(0.64 + 0.18 * k, 0.26) for k in range(4)] + [(0.73 + 0.18 * k, 0.43) for k in range(3)]):
        h.stab(holz, (BX + 0.03, y, z), (BX + 0.62, y + 0.008 * (i % 3 - 1), z), 0.17, "balken_a", kappen=False)   # schraeg, ohne sich zu durchdringen
        h.rechteck(holz, (BX + 0.62, y - 0.085, z - 0.085), (0, 1, 0), (0, 0, 1), 0.17, 0.17, "farbholz", weg_von=MITTE, anteil=(0.1, 0.9), u_bereich=(0.1 + 0.07 * i, 0.14 + 0.07 * i))
    h.dreh(holz, (-BX - 0.36, VORN + 0.45, 0.0), [(0.25, 0.0), (0.31, 0.3), (0.31, 0.5), (0.26, 0.8)], "planken", seiten=10, deckel=False, gedreht=True)
    h.dreh(stein, (-BX - 0.36, VORN + 0.45, 0.72), [(0.255, 0.0), (0.0, 0.0)], "eisen", seiten=8, deckel=False, anteil=(0.0, 0.3))
    for z in (0.18, 0.62):
        h.dreh(stein, (-BX - 0.36, VORN + 0.45, z), [(0.305 if z < 0.5 else 0.30, 0.0), (0.305 if z < 0.5 else 0.295, 0.05)], "eisen", seiten=8, deckel=False)
    # Tuerring
    tx = next(f for f in FENSTER if f[3] == "tuer")[1]
    h.rechteck(stein, (tx[0] + 0.12, VORN + 0.072, 1.05), (1, 0, 0), (0, 0, 1), 0.1, 0.14, "eisen", weg_von=MITTE)

    # ── Schornstein ueber dem Dach (innen laeuft der Schlot in derselben Lage) ───────────────────────────────────────
    x0, x1, y0, y1 = KAMIN
    zu, zo = dach_z(x1, True) - 0.25, Z_FIRST - 0.35
    z = zu
    while z < zo - 1e-3:
        zn = min(z + 0.5, zo)
        h.kasten(stein, (x0, y0, z), (x1, y1, zn), "bruchstein", ohne=("-z", "+z"), laengs="x")
        z = zn
    h.kasten(stein, (x0 - 0.05, y0 - 0.05, zo), (x1 + 0.05, y1 + 0.05, zo + 0.12), "bruchstein", laengs="x")
    h.rechteck(stein, (x0 + 0.1, y0 + 0.1, zo + 0.125), (1, 0, 0), (0, 1, 0), x1 - x0 - 0.2, y1 - y0 - 0.2, "eisen", zu=(0, 0, 99), anteil=(0.0, 0.2))
    return h


def baue_dach():
    d = Teil("Dach", BAENDER_AUSSEN, saat=23)
    xe = OX + UEBER                                   # Traufe
    laenge = DACH_HINTEN - DACH_VORN
    stufen, felder = 3, 7                             # drei ueberlappende Stufen, entlang des Firsts in sieben Felder geteilt
    dick_unten, dick_oben = 0.30, 0.15                # jede Stufe ist ein Keil: unten dick, oben duenn (dort deckt die naechste)
    ey = Vector((0, 1, 0))
    ys = [DACH_VORN + laenge * j / felder for j in range(felder + 1)]
    v0, v1, m = BAENDER_AUSSEN["stroh"]
    f0, f1, fm = BAENDER_AUSSEN["stroh_franse"]
    for seite in (-1, 1):
        def P(a, hoch, y=0.0):
            """Punkt auf der Dachseite: a = 0 an der Traufe, 1 am First; `hoch` senkrecht ueber der Unterseite."""
            x = seite * xe * (1 - a)
            return Vector((x, y, dach_z(x) + hoch))
        # Untersicht (von innen die Decke): Stroh, dunkel durch den oberen Rand des Bandes
        d.vieleck("Stroh", [P(0, 0, DACH_VORN), P(0, 0, DACH_HINTEN), P(1, 0, DACH_HINTEN), P(1, 0, DACH_VORN)],
                  [(0, 0.02), (laenge / 4, 0.02), (laenge / 4, 0.07), (0, 0.07)], zu=(0, 0, 0))
        hang = (P(0, 0) - P(1, 0)).normalized() * 0.75 + Vector((0, 0, -0.25))
        for k in range(stufen):
            a0, a1 = k / stufen, min(1.0, (k + 1) / stufen + 0.02)     # die Stufe reicht etwas unter die naechste
            u0 = d.zufall.random()
            # die Schnittkante ist nicht schnurgerade: je Feld etwas hoeher oder tiefer, etwas vor oder zurueck
            wellen = [(d.zufall.uniform(-0.022, 0.022), d.zufall.uniform(-0.006, 0.006)) for _ in ys]
            unten = [P(a0 + da, dick_unten + dz, y) for y, (dz, da) in zip(ys, wellen)]
            oben = [P(a1, dick_oben, y) for y in ys]
            fuss = [P(a0 + da, 0.0 if k == 0 else dick_oben - 0.01, y) for y, (dz, da) in zip(ys, wellen)]
            for j in range(felder):
                ua, ub = u0 + (ys[j] - DACH_VORN) / m, u0 + (ys[j + 1] - DACH_VORN) / m
                d.vieleck("Stroh", [unten[j], unten[j + 1], oben[j + 1], oben[j]], [(ua, v1), (ub, v1), (ub, v0), (ua, v0)], weg_von=MITTE)
                # Stirn der Stufe (Schnittkante des Strohs)
                d.vieleck("Stroh", [fuss[j], fuss[j + 1], unten[j + 1], unten[j]], [(ua, v0 + 0.01), (ub, v0 + 0.01), (ub, v0 + 0.035), (ua, v0 + 0.035)], weg_von=MITTE + Vector((0, 0, 1)))
            for j, aussen in ((0, -1), (felder, 1)):       # Giebelseiten
                sl = (oben[j] - unten[j]).length
                d.vieleck("Stroh", [P(a0, 0, ys[j]), P(a1, 0, ys[j]), oben[j], unten[j]],
                          [(u0, v0 + 0.03), (u0 + sl / m, v0 + 0.03), (u0 + sl / m, v0 + 0.06), (u0, v0 + 0.085)], weg_von=(0, ys[j] - aussen, 5))
            # Alpha-Cards unter der Stufenkante: haengen steiler als das Dach, unten ausgefranst (zwei Karten je Reihe)
            tief = 0.27 if k == 0 else 0.21
            for ja, jb in ((0, 4), (4, felder)):
                ka, kb = unten[ja] + Vector((0, 0, -0.03)), unten[jb] + Vector((0, 0, -0.03))
                ua, ub = u0 + (ys[ja] - DACH_VORN) / fm, u0 + (ys[jb] - DACH_VORN) / fm
                d.vieleck("Strohkante", [ka, kb, kb + hang * tief, ka + hang * tief], [(ua, f0), (ub, f0), (ub, f1), (ua, f1)], weg_von=MITTE)
            if k == 0:   # zweite Reihe an der Traufe, etwas zurueckgesetzt und versetzt
                k2a, k2b = P(0.035, dick_unten * 0.5, DACH_VORN), P(0.035, dick_unten * 0.5, DACH_HINTEN)
                d.vieleck("Strohkante", [k2a, k2b, k2b + hang * 0.3, k2a + hang * 0.3],
                          [(u0 + 0.37, f0), (u0 + 0.37 + laenge / fm, f0), (u0 + 0.37 + laenge / fm, f1), (u0 + 0.37, f1)], weg_von=MITTE)
        # Alpha-Cards am Ortgang (Giebelkante): haengen aussen herunter
        for y, aussen in ((DACH_VORN, -1), (DACH_HINTEN, 1)):
            a, b = P(0, dick_unten * 0.8, y), P(1, dick_oben, y)
            ab = Vector((0, aussen * 0.05, -0.22))
            sl = (b - a).length
            d.vieleck("Strohkante", [a, b, b + ab, a + ab], [(0.2, f0), (0.2 + sl / fm, f0), (0.2 + sl / fm, f1), (0.2, f1)], weg_von=(0, y - aussen, 5))
        # Sparrenkoepfe unter der Traufe
        for j in range(6):
            y = DACH_VORN + 0.45 + j * (laenge - 0.9) / 5
            x_innen, x_aussen = seite * (OX + 0.01), seite * (xe - 0.07)
            for dy in (-0.05, 0.05):
                d.vieleck("Fachwerk", [(x_innen, y + dy, dach_z(x_innen) - 0.13), (x_aussen, y + dy, dach_z(x_aussen) - 0.13), (x_aussen, y + dy, dach_z(x_aussen) - 0.005), (x_innen, y + dy, dach_z(x_innen) - 0.005)],
                          [(0.1, 0.43), (0.2, 0.43), (0.2, 0.47), (0.1, 0.47)], weg_von=(x_innen, y, 0))
            d.vieleck("Fachwerk", [(x_innen, y - 0.05, dach_z(x_innen) - 0.13), (x_aussen, y - 0.05, dach_z(x_aussen) - 0.13), (x_aussen, y + 0.05, dach_z(x_aussen) - 0.13), (x_innen, y + 0.05, dach_z(x_innen) - 0.13)],
                      [(0.3, 0.43), (0.4, 0.43), (0.4, 0.47), (0.3, 0.47)], zu=(x_innen, y, 0))
    # First: Wulst aus zwei Flaechen ueber der obersten Stufe (in Feldern, leicht durchhaengend), mit Fransen nach beiden Seiten
    zf = Z_FIRST + dick_oben
    sack = [0.0, -0.02, -0.045, -0.055, -0.05, -0.035, -0.015, 0.0]
    for seite in (-1, 1):
        kamm = [Vector((0, y + (-0.02 if j == 0 else 0.02 if j == felder else 0), zf + 0.20 + sack[j])) for j, y in enumerate(ys)]
        rand = [Vector((seite * 0.42, k.y, zf - 0.42 * NEIGUNG + 0.16 + sack[j])) for j, k in enumerate(kamm)]
        for j in range(felder):
            ua, ub = 0.5 + (ys[j] - DACH_VORN) / m, 0.5 + (ys[j + 1] - DACH_VORN) / m
            d.vieleck("Stroh", [rand[j], rand[j + 1], kamm[j + 1], kamm[j]], [(ua, v0 + 0.06), (ub, v0 + 0.06), (ub, v0 + 0.11), (ua, v0 + 0.11)], weg_von=MITTE)
        ab = Vector((seite * 0.10, 0, -0.17))
        d.vieleck("Strohkante", [rand[0], rand[-1], rand[-1] + ab, rand[0] + ab], [(0.6, f0), (0.6 + laenge / fm, f0), (0.6 + laenge / fm, f1), (0.6, f1)], weg_von=MITTE)
        for j, aussen in ((0, -1), (felder, 1)):
            # Firstkappe am Ortgang bis ins Stroh der obersten Stufe hinab (Feinschliff 17.11.2026): zwischen Wulst und Dachflaeche blieben
            # 2-3 cm Loch (luecken_pruefung, Pruefung 16)
            fuss = Vector((seite * 0.42, kamm[j].y, dach_z(seite * 0.42) + 0.10))
            d.vieleck("Stroh", [fuss, rand[j], kamm[j], Vector((0, kamm[j].y, zf - 0.05))], [(0.1, v0 + 0.02), (0.1, v0 + 0.03), (0.2, v0 + 0.03), (0.15, v0 + 0.06)],
                      weg_von=(0, kamm[j].y - aussen, 5))
    # Windbretter: am Giebel gekreuzte Bretter ueber dem First (halten das Stroh am Ortgang)
    for y in (DACH_VORN - 0.03, DACH_HINTEN + 0.03):
        for seite in (-1, 1):
            # das zweite Brett liegt vor dem ersten (sonst decken sich beide in der Kreuzung: flackert, backt schwarz)
            vor = Vector((0, (-1 if y < 0 else 1) * (0.025 if seite == 1 else 0.0), 0))
            a = Vector((seite * 0.45, y, dach_z(0.45) + dick_oben + 0.06)) + vor; b = Vector((-seite * 0.16, y, zf + 0.42)) + vor
            d.brett("Fachwerk", a, b, 0.09, (0, -1 if y < 0 else 1, 0), "balken_c", tiefe=0.025)
            d.brett("Fachwerk", a, b, 0.09, (0, 1 if y < 0 else -1, 0), "balken_c", tiefe=0.0, seiten=False)
    return d


def scheibe(teil, stoff, wand, a0, a1, z0, z1, raus, **kw):
    """Scheibe in der Oeffnung; UV in Metern (x entlang der Wand ab der linken Kante der Oeffnung, y ab der Fensterbank):
    Danach teilt der Butzen-Shader die Scheibe – innen und aussen gleich, weil beide dieselbe Wandkoordinate benutzen."""
    (ox, oy), (ex, ey), _, _ = WAENDE[wand]
    start = ox if ex else oy
    b, hoch = a1 - a0, z1 - z0
    pts = [punkt(wand, a0 - start, z0, raus), punkt(wand, a1 - start, z0, raus), punkt(wand, a1 - start, z1, raus), punkt(wand, a0 - start, z1, raus)]
    teil.vieleck(stoff, pts, [(0, 1), (b, 1), (b, 1 - hoch), (0, 1 - hoch)], **kw)   # objekt() spiegelt v: im Spiel ist UV.y die Hoehe ueber der Bank


def baue_scheiben():
    """Die Scheiben mit dem Material „Fenster“ (Fensterlicht bei Nacht, Fensterstellen fuer den Brand) und davor das Bleinetz der
    Butzenscheiben: eigener Knoten, den die Innenansicht ausblendet (von innen zeichnet das Glas der Innenansicht dieselbe Teilung)."""
    s = Teil("Scheiben", BAENDER_AUSSEN, saat=5)
    for wand, (a0, a1), (z0, z1), art in FENSTER:
        if art != "fenster": continue
        scheibe(s, "Fenster", wand, a0, a1, z0, z1, -T / 2, weg_von=MITTE)
        scheibe(s, "Bleinetz", wand, a0, a1, z0, z1, -T / 2 + 0.006, weg_von=MITTE)
    return s


# ═══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
#  Innen
# ═══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════

IX, IV, IH = BX - T, VORN + T, HINTEN - T             # Erdgeschoss innen
JX, JV = OX - T, OVORN + T                            # Obergeschoss innen
RAUM = Vector((0, -0.3, 1.6))
Z_GALERIE = Z_OG + 0.12                               # Oberkante der Galeriebohlen
LEITER_X, LEITER_LAUF = -1.0, 0.77                    # Mitte der Leiter; waagerechter Lauf vom Fuss bis zur Galeriekante


def feld(name):
    """UV.x-Bereich eines Farbfelds im Band „kleinteile“ (mit Rand, damit nichts vom Nachbarn hereinblutet)."""
    i = FELDER_INNEN.index(name); n = len(FELDER_INNEN)
    return ((i + 0.15) / n, (i + 0.85) / n)


def baue_raum():
    r = Teil("Raum", BAENDER_INNEN, saat=31)
    S = "Innen"
    innen = {"vorn_eg": ((-IX, IV), (1, 0), 2 * IX), "hinten_eg": ((-IX, IH), (1, 0), 2 * IX), "links_eg": ((-IX, IV), (0, 1), IH - IV), "rechts_eg": ((IX, IV), (0, 1), IH - IV),
             "vorn_og": ((-JX, JV), (1, 0), 2 * JX), "hinten_og": ((-JX, IH), (1, 0), 2 * JX), "links_og": ((-JX, JV), (0, 1), IH - JV), "rechts_og": ((JX, JV), (0, 1), IH - JV)}
    zw = dach_z(JX)                                    # die Seitenwaende reichen innen bis unter das Dach
    for wand, ((ox, oy), (ex, ey), breite) in innen.items():
        (ax, ay), _, _, _ = WAENDE[wand]
        versatz = (ox - ax) if ex else (oy - ay)       # die Innenwand beginnt um T (bzw. 0) spaeter als die Aussenwand
        l = [(a - versatz, b - versatz, c, d) for a, b, c, d, _ in loecher(wand)]
        eg = wand.endswith("_eg")
        z0, z1 = (Z_BODEN, Z_OG) if eg else (Z_OG, zw if "links" in wand or "rechts" in wand else Z_TRAUFE)
        r.wand(S, (ox, oy, 0), (ex, ey, 0), breite, z0, z1, "lehmwand", loecher=l, zbasis=z0, hoehe=2.4, zu=RAUM + Vector((0, 0, 0 if eg else 2.2)))
    # Giebel innen bis unter das Dach
    for y in (JV, IH):
        r.welt(S, [(-JX, y, Z_TRAUFE), (JX, y, Z_TRAUFE), (JX, y, zw), (0, y, Z_FIRST), (-JX, y, zw)][:4], "lehmwand", (-JX, y, 0), (1, 0, 0), Z_TRAUFE, 3.4, zu=RAUM + Vector((0, 0, 3)))
        r.welt(S, [(-JX, y, zw), (0, y, Z_FIRST), (-JX, y, Z_TRAUFE)], "lehmwand", (-JX, y, 0), (1, 0, 0), Z_TRAUFE, 3.4, zu=RAUM + Vector((0, 0, 3)))
    # Absatz zwischen Erd- und Obergeschoss (die Wand springt um die Auskragung nach aussen): Balkenlage von oben
    for (a, b) in (((-JX, JV), (JX, IV)), ((-JX, IV), (-IX, IH)), ((IX, IV), (JX, IH))):
        r.rechteck(S, (a[0], a[1], Z_OG), (1, 0, 0), (0, 1, 0), b[0] - a[0], b[1] - a[1], "balken", laengs="u" if b[0] - a[0] > b[1] - a[1] else "v", zu=(0, 0, 99))
    # Boden: gestampfter Lehm, zwei Binsenmatten
    r.rechteck(S, (-IX, IV, Z_BODEN), (1, 0, 0), (0, 1, 0), 2 * IX, IH - IV, "lehmboden", zu=(0, 0, 99), u0=0.0)
    for (x0, y0, lx, ly) in ((-0.6, -1.7, 1.5, 1.6), (-0.4, 0.95, 1.5, 1.0)):
        r.rechteck(S, (x0, y0, Z_BODEN + 0.012), (1, 0, 0), (0, 1, 0), lx, ly, "stroh", zu=(0, 0, 99))
    # Fenster von innen: Rahmen und Bank auf der Innenwand; der Fensterstock mit dem Holzkreuz (fensterstock, in der Huelle) ist von innen derselbe
    for wand, (a0, a1), (z0, z1), art in FENSTER:
        if art != "fenster": continue
        (ox, oy), (ex, ey), _, (nx, ny) = WAENDE[wand]
        start = ox if ex else oy
        s0, s1 = a0 - start, a1 - start
        sm, zm = (s0 + s1) / 2, (z0 + z1) / 2
        ziel = punkt(wand, sm, zm, -2.0)                                        # ein Punkt im Raum vor dem Fenster
        n_innen = (-nx, -ny, 0)
        for a, b, breite in ((punkt(wand, s0 - 0.10, z0 - 0.04, -T), punkt(wand, s1 + 0.10, z0 - 0.04, -T), 0.08),      # Bank
                             (punkt(wand, s0 - 0.10, z1 + 0.04, -T), punkt(wand, s1 + 0.10, z1 + 0.04, -T), 0.08),      # Sturz
                             (punkt(wand, s0 - 0.05, z0, -T), punkt(wand, s0 - 0.05, z1, -T), 0.10),
                             (punkt(wand, s1 + 0.05, z0, -T), punkt(wand, s1 + 0.05, z1, -T), 0.10)):
            r.brett(S, a, b, breite, n_innen, "balken", tiefe=0.035)
    # Haustuer von innen, genau in der Oeffnung der Huelle: Blatt aus sechs Brettern, zwei Querriegel und Strebe aufgedoppelt,
    # eiserne Langbaender an der Bandseite, Riegel mit Griff an der Schlossseite, Rahmen auf der Innenwand
    for wand, (a0, a1), (z0, z1), art in FENSTER:
        if art != "tuer": continue
        yd = VORN + 0.10
        for i in range(3):
            r.rechteck(S, (a0 + i * (a1 - a0) / 3, yd, z0), (1, 0, 0), (0, 0, 1), (a1 - a0) / 3, z1 - z0, "bohlen", laengs="v", zu=RAUM)
        for z in (z0 + 0.35, z1 - 0.35):
            r.brett(S, (a0 + 0.04, yd, z), (a1 - 0.04, yd, z), 0.14, (0, 1, 0), "balken", tiefe=0.035)
        r.brett(S, (a0 + 0.12, yd, z0 + 0.44), (a1 - 0.12, yd, z1 - 0.44), 0.12, (0, 1, 0), "balken", tiefe=0.03)
        ue = feld("eisen")
        for z in (z0 + 0.35, z1 - 0.35):
            r.rechteck(S, (a0 + 0.01, yd + 0.04, z - 0.03), (1, 0, 0), (0, 0, 1), 0.5, 0.06, "kleinteile", u_bereich=ue, zu=RAUM)
        r.kasten(S, (a1 - 0.3, yd, z0 + 1.02), (a1 - 0.02, yd + 0.05, z0 + 1.08), "kleinteile", ohne=("-y",), laengs="x")          # Riegel
        for fl in r.flaechen[-5:]:
            k0, k1, _ = BAENDER_INNEN["kleinteile"]
            fl[1][:] = [(ue[0], k1), (ue[1], k1), (ue[1], k0), (ue[0], k0)]
        r.stab(S, (a1 - 0.2, yd + 0.05, z0 + 1.05), (a1 - 0.2, yd + 0.12, z0 + 1.05), 0.03, "kleinteile", u_bereich=ue, kappen=True)   # Griff
        for sx_ in (a0 - 0.06, a1 + 0.06):
            r.brett(S, (sx_, IV, z0), (sx_, IV, z1 + 0.12), 0.12, (0, 1, 0), "balken", tiefe=0.04)
        r.brett(S, (a0 - 0.12, IV, z1 + 0.06), (a1 + 0.12, IV, z1 + 0.06), 0.12, (0, 1, 0), "balken", tiefe=0.05)
    # Sichtbares Fachwerk innen: Eckstaender, Staender an den Seitenwaenden, Raehm unter dem Absatz
    bw = 0.16
    for sx in (-1, 1):
        for y in (IV, IH):
            sy = 1 if y == IV else -1
            r.kasten(S, (min(sx * IX, sx * (IX - bw)), min(y, y + sy * bw), Z_BODEN), (max(sx * IX, sx * (IX - bw)), max(y, y + sy * bw), Z_OG), "balken", ohne=("-z", "+z"), laengs="z")
        for y in (-0.85, 0.75):
            if sx > 0 and KAMIN[2] - 0.4 < y < KAMIN[3] + 0.4: continue
            r.kasten(S, (min(sx * IX, sx * (IX - 0.07)), y - bw / 2, Z_BODEN), (max(sx * IX, sx * (IX - 0.07)), y + bw / 2, Z_OG), "balken", ohne=("-z", "+z", "+x" if sx > 0 else "-x"), laengs="z")
        # zwischen den Raehmen vorn und hinten (nicht unter ihnen: sonst decken sich die Unterseiten an den Ecken)
        r.kasten(S, (min(sx * IX, sx * (IX - 0.09)), IV + 0.09, Z_OG - 0.18), (max(sx * IX, sx * (IX - 0.09)), IH - 0.09, Z_OG), "balken", ohne=("+z", "+x" if sx > 0 else "-x", "-y", "+y"), laengs="y")
        # Staender im Obergeschoss: auf den Achsen des Fachwerks aussen (Raster der Traufseite), nicht neben einem Fenster, nicht am Schlot
        wand = "links_og" if sx < 0 else "rechts_og"
        offen = [(a0, a1) for w, (a0, a1), _, _ in FENSTER if w == wand]
        achsen = [OVORN + s for s in raster(HINTEN - OVORN, RASTER_N[wand])[0]]
        achsen = [y for y in achsen if JV + 0.2 < y < IH - 0.2 and not any(a0 - 0.3 < y < a1 + 0.3 for a0, a1 in offen)
                  and not (sx > 0 and KAMIN[2] - 0.4 < y < KAMIN[3] + 0.4)]
        for y in [JV + 0.08] + achsen + [IH - 0.08]:
            r.kasten(S, (min(sx * JX, sx * (JX - 0.06)), y - bw / 2, Z_OG), (max(sx * JX, sx * (JX - 0.06)), y + bw / 2, zw - 0.05), "balken", ohne=("-z", "+z", "+x" if sx > 0 else "-x"), laengs="z")
    for y, n in ((IV, 1), (IH, -1)):
        r.kasten(S, (-IX, min(y, y + n * 0.09), Z_OG - 0.18), (IX, max(y, y + n * 0.09), Z_OG), "balken", ohne=("+z", "-x", "+x", "-y" if n > 0 else "+y"), laengs="x")
    # Schlafgalerie: Bohlen auf drei Deckenbalken, Brustholz mit drei Pfosten
    r.kasten(S, (-JX, GALERIE_AB, Z_OG), (JX, IH, Z_GALERIE), "bohlen", ohne=("+y", "-x", "+x"), laengs="x")
    for y in (GALERIE_AB + 0.09, (GALERIE_AB + IH) / 2, IH - 0.2):
        r.kasten(S, (-IX, y - 0.09, Z_OG - 0.2), (IX, y + 0.09, Z_OG), "balken", ohne=("+z", "-x", "+x"), laengs="x")
    for xa, xb in ((-JX, LEITER_X - 0.35), (LEITER_X + 0.35, JX)):          # Brustholz mit Luecke fuer den Austritt der Leiter
        r.stab(S, (xa, GALERIE_AB + 0.06, Z_GALERIE + 0.85), (xb, GALERIE_AB + 0.06, Z_GALERIE + 0.85), 0.08, "balken")
    for x in (-JX + 0.05, LEITER_X - 0.35, LEITER_X + 0.35, 0.75, JX - 0.05):   # Pfosten 9 cm: 5 mm vor dem Brustholz (nicht deckungsgleich)
        r.stab(S, (x, GALERIE_AB + 0.06, Z_GALERIE), (x, GALERIE_AB + 0.06, Z_GALERIE + 0.85), 0.09, "balken")
    # Leiter zur Galerie: lehnt an der Galeriekante, quer zu ihr – man steigt aus dem freien Raum zur Galerie hinauf.
    # 73 Grad, 0,48 m breit, neun Sprossen im Abstand von 26,5 cm, die Holme ragen 0,95 m ueber den Galerieboden (Haltegriff
    # beim Austritt), davor 0,75 m frei bis zur Bank, im Brustholz der Galerie eine Luecke von 0,70 m.
    lx = LEITER_X
    fuss = Vector((lx, GALERIE_AB - 0.03 - LEITER_LAUF, Z_BODEN))
    kante = Vector((lx, GALERIE_AB - 0.03, Z_GALERIE))
    kopf = fuss + (kante - fuss) * ((Z_GALERIE + 0.95 - Z_BODEN) / (Z_GALERIE - Z_BODEN))
    for dx in (-0.24, 0.24):
        r.stab(S, fuss + Vector((dx, 0, 0)), kopf + Vector((dx, 0, 0)), 0.06, "balken", breite=0.09, kappen=True)
    for i in range(1, 10):
        p = fuss + (kante - fuss) * (0.265 * i / (Z_GALERIE - Z_BODEN))
        r.stab(S, p + Vector((-0.24, 0, 0)), p + Vector((0.24, 0, 0)), 0.045, "bohlen")
    # Fusspfette (Nutzer 21.11.2026: die Sparren hingen ohne Auflager an der Wand): ein Balken 14 x 16 cm entlang beider Traufwaende
    # unter den Sparrenfuessen, die Sparren liegen in ihm (Oberkante 3 cm ueber ihrer Unterkante an der Wand). Am Schlot (rechte Wand) unterbrochen
    for sx in (-1, 1):
        for ya, yb in ([(JV, KAMIN[2]), (KAMIN[3], IH)] if sx > 0 else [(JV, IH)]):
            r.kasten(S, (min(sx * JX, sx * (JX - PFETTE)), ya, zw - 0.20), (max(sx * JX, sx * (JX - PFETTE)), yb, zw - 0.04), "balken",
                     ohne=("+x" if sx > 0 else "-x", "-y", "+y"), laengs="y")
    # Dachstuhl: fuenf Sparrenpaare, Firstpfette, zwei Kehlbalken
    for y in (JV + 0.3, -1.45, -0.62, 0.9, IH - 0.3):
        for sx in (-1, 1):
            # der rechte Sparren 1 cm breiter: am First liegen sonst die Seiten beider Sparren in einer Ebene (deckungsgleich)
            r.stab(S, (sx * JX, y, zw - 0.07), (0, y, Z_FIRST - 0.07), 0.12, "balken", breite=0.10 if sx < 0 else 0.11)
    r.stab(S, (0, JV, Z_FIRST - 0.12), (0, IH, Z_FIRST - 0.12), 0.14, "balken")
    for y in (-1.45, 0.9):
        zk = Z_TRAUFE + 1.45
        r.stab(S, (-(OX - 1.45 / NEIGUNG) + 0.1, y, zk), ((OX - 1.45 / NEIGUNG) - 0.1, y, zk), 0.12, "balken")
    # Schlot: Bruchstein von der Herdhaube bis durchs Dach (gleiche Lage wie der Schornstein aussen)
    x0, x1, y0, y1 = KAMIN
    z = Z_HAUBE + 0.2
    zo = dach_z(x0) + 0.05
    if SCHLOT_TRIPO: z, x0 = SCHLOT_TRIPO     # Tripo-Kamin: der Schlot beginnt im Kopf des Rauchfangs (z) und ab dessen Vorderkante (x0)
    while z < zo - 1e-3:
        zn = min(z + 0.6, zo)
        r.kasten(S, (x0, y0, z), (JX if z >= Z_OG else IX, y1, zn), "bruchstein", ohne=("-z", "+z", "+x"), laengs="y")
        z = zn
    return r


def baue_glas():
    g = Teil("Glas", BAENDER_INNEN, saat=7)
    for wand, (a0, a1), (z0, z1), art in FENSTER:
        if art == "fenster": scheibe(g, "Innenglas", wand, a0, a1, z0, z1, -T / 2 - 0.004, zu=RAUM)
    return g


def baue_herd():
    """Herd-Set: offene Bruchstein-Herdstelle mit Dreibein-Kessel. Die Herdstelle liegt an der rechten Wand hinter der Mitte des
    Raums – die Haustuer und der Weg von ihr in den Raum bleiben frei. Unter der Haube steht man aufrecht (1,80 m licht)."""
    c = Teil("Herd_Set", BAENDER_INNEN, saat=41)
    S = "Innen"
    x0, x1, y0, y1 = KAMIN
    hy0, hy1 = y0 - 0.3, y1 + 0.3
    yc = (y0 + y1) / 2
    zh = Z_HAUBE
    c.kasten(S, (1.0, hy0, Z_BODEN), (IX, hy1, 0.5), "bruchstein", ohne=("-z", "+x"), laengs="y")
    c.kasten(S, (x0 - 0.1, hy1 - 0.2, 0.5), (IX, hy1, zh), "bruchstein", ohne=("-z", "+z", "+x"), laengs="z")   # Wange nach hinten (zur Galerie)
    # zur Tuer und zum Raum hin offen: die Haube ruht vorn auf einem Pfosten, so sieht man das Feuer aus dem ganzen Raum
    c.kasten(S, (x0 - 0.12, hy0, 0.5), (x0 + 0.02, hy0 + 0.14, zh), "balken", ohne=("-z", "+z"), laengs="z")
    c.kasten(S, (x0 - 0.16, hy0 - 0.04, zh), (IX, hy1 + 0.04, zh + 0.2), "balken", ohne=("+x",), laengs="y")
    c.rechteck(S, (IX - 0.012, hy0, 0.5), (0, 1, 0), (0, 0, 1), hy1 - hy0 - 0.2, zh - 0.5, "kleinteile", u_bereich=feld("russ"), zu=RAUM)   # verrusste Rueckwand
    ua, ub = feld("glut")
    v0, v1, _ = BAENDER_INNEN["kleinteile"]
    c.vieleck(S, [(1.22, yc - 0.28, 0.512), (1.78, yc - 0.28, 0.512), (1.78, yc + 0.28, 0.512), (1.22, yc + 0.28, 0.512)], [(ua, v1), (ub, v1), (ub, v0), (ua, v0)], zu=(0, 0, 99))
    for a, b in (((1.25, yc - 0.22, 0.56), (1.75, yc + 0.2, 0.58)), ((1.3, yc + 0.25, 0.56), (1.72, yc - 0.2, 0.62)), ((1.15, yc, 0.55), (1.8, yc - 0.02, 0.6))):
        c.stab(S, a, b, 0.09, "balken")
    # Dreibein mit Kessel
    spitze = Vector((1.5, yc, 1.45))
    for w in (90, 210, 330):
        c.stab(S, (1.5 + 0.34 * math.cos(math.radians(w)), yc + 0.34 * math.sin(math.radians(w)), 0.5), spitze, 0.03, "kleinteile", u_bereich=feld("eisen"))
    ue = feld("eisen")
    c.dreh(S, (1.5, yc, 0.78), [(0.0, 0.0), (0.13, 0.03), (0.19, 0.14), (0.17, 0.27), (0.19, 0.30)], "kleinteile", seiten=8, deckel=False, u_bereich=ue)
    c.dreh(S, (1.5, yc, 1.06), [(0.17, 0.0), (0.0, 0.01)], "kleinteile", seiten=8, deckel=False, u_bereich=feld("russ"))
    c.stab(S, (1.5, yc, 1.08), spitze, 0.02, "kleinteile", u_bereich=feld("eisen"))
    hx, hy = HERDSCHEMEL
    zs = Z_BODEN + SITZ_HOEHE
    c.dreh(S, (hx, hy, zs - 0.045), [(0.17, 0.0), (0.17, 0.045)], "bohlen", seiten=8, deckel=True, u_bereich=(0.1, 0.2), anteil=(0.2, 0.7), glatt=False)
    c.dreh(S, (hx, hy, zs - 0.045), [(0.17, 0.0), (0.0, 0.0)], "bohlen", seiten=8, deckel=False, u_bereich=(0.1, 0.2), anteil=(0.2, 0.7), glatt=False)
    for w in (30, 150, 270):
        c.stab(S, (hx + 0.17 * math.cos(math.radians(w)), hy + 0.17 * math.sin(math.radians(w)), Z_BODEN), (hx + 0.09 * math.cos(math.radians(w)), hy + 0.09 * math.sin(math.radians(w)), zs - 0.045), 0.04, "balken")
    return c


def baue_vorrat(zimmertuer_frei=False):
    """Vorrat-Set: Zwiebelzoepfe und Kraeuterbuendel an der rechten Wand zwischen Tuer und Herd, darunter zwei Tonkruege;
    Hackklotz mit Scheiten hinter dem Herd. zimmertuer_frei (nur die Probe mit den Zimmertueren): Hackklotz und Scheite an der Rueckwand,
    damit die rechte Wand unter der Galerie frei bleibt; die Grundformen 2-4 (wohnhaus_mensch_s1.py) behalten die alte Lage."""
    c = Teil("Vorrat_Set", BAENDER_INNEN, saat=59)
    S = "Innen"
    x0, x1, y0, y1 = KAMIN
    hy0, hy1 = y0 - 0.3, y1 + 0.3
    for (y, farbe, n) in ((hy0 - 0.3, "zwiebel_rot", 4), (hy0 - 0.5, "zwiebel_gelb", 4)):
        for i in range(n):
            m = Vector((IX - 0.055 - 0.02 * (i % 2), y + 0.028 * ((i % 2) * 2 - 1), 2.0 - 0.082 * i))
            c.dreh(S, m, [(0.0, -0.045), (0.03, -0.035), (0.046, -0.005), (0.034, 0.028), (0.0, 0.052)], "kleinteile", seiten=5, deckel=False, u_bereich=feld(farbe))
        c.stab(S, (IX - 0.06, y, 2.03), (IX - 0.03, y, 2.25), 0.015, "stroh")
    for y in (hy0 - 0.85, hy0 - 1.1):
        c.dreh(S, (IX - 0.09, y, 1.72), [(0.0, 0.0), (0.085, 0.07), (0.05, 0.3), (0.012, 0.42)], "kleinteile", seiten=5, deckel=False, u_bereich=feld("kraut"))
    if zimmertuer_frei:   # Hackklotz mit Scheiten an der Rueckwand unter der Galerie (rechts davor die Tuer zur Bibliothek)
        c.dreh(S, (1.05, IH - 0.25, Z_BODEN), [(0.23, 0.0), (0.22, 0.42)], "kleinteile", seiten=8, u_bereich=feld("rinde"), glatt=False)
        scheite = (((1.32, IH - 0.08, Z_BODEN + 0.05), (1.92, IH - 0.10, Z_BODEN + 0.05)), ((1.36, IH - 0.20, Z_BODEN + 0.05), (1.93, IH - 0.21, Z_BODEN + 0.05)), ((1.34, IH - 0.14, Z_BODEN + 0.14), (1.90, IH - 0.15, Z_BODEN + 0.14)))
    else:                 # Hackklotz mit Scheiten hinter dem Herd (unter der Galerie)
        c.dreh(S, (1.6, hy1 + 0.42, Z_BODEN), [(0.23, 0.0), (0.22, 0.42)], "kleinteile", seiten=8, u_bereich=feld("rinde"), glatt=False)
        scheite = (((1.25, hy1 + 0.82, Z_BODEN + 0.05), (1.85, hy1 + 0.84, Z_BODEN + 0.05)), ((1.3, hy1 + 0.94, Z_BODEN + 0.05), (1.86, hy1 + 0.97, Z_BODEN + 0.05)), ((1.28, hy1 + 0.88, Z_BODEN + 0.14), (1.84, hy1 + 0.9, Z_BODEN + 0.14)))
    for a, b in scheite:
        c.stab(S, a, b, 0.1, "balken", kappen=True)
    return c


# Esstisch an der linken Wand: Platte, Bank zum Raum hin, Schemel am hinteren Tischende (Masse fuer eine Figur von 1,75 m)
TISCH = (-IX + 0.05, -IX + 0.73, -2.05, -0.95)      # x0, x1, y0, y1 (1,10 m lang: davor bleibt der Aufstieg zur Leiter frei)
TISCH_HOEHE, SITZ_HOEHE = 0.74, 0.44
BANK_X = -0.96                                       # Mitte der Bank
SCHEMEL = (-1.58, -0.66)
HERDSCHEMEL = (0.70, 0.45)                           # ein Schemel am Feuer


def baue_tisch():
    """Esstisch-Set: grober Brettertisch an der Wand mit Bank und Schemel, Tonkrug, Becher und Holzteller."""
    c = Teil("Esstisch_Set", BAENDER_INNEN, saat=43)
    S = "Innen"
    x0, x1, y0, y1 = TISCH
    tx = (x0 + x1) / 2
    zt = Z_BODEN + TISCH_HOEHE
    c.kasten(S, (x0, y0, zt - 0.05), (x1, y1, zt), "bohlen", laengs="y")
    for y in (y0 + 0.22, y1 - 0.22):
        for sx in (-1, 1):
            c.stab(S, (tx + sx * 0.3, y, Z_BODEN), (tx + sx * 0.2, y, zt - 0.05), 0.07, "balken")
        c.stab(S, (tx - 0.25, y, Z_BODEN + 0.3), (tx + 0.25, y, Z_BODEN + 0.3), 0.05, "balken")
    c.stab(S, (tx, y0 + 0.22, Z_BODEN + 0.3), (tx, y1 - 0.22, Z_BODEN + 0.3), 0.05, "balken")
    zs = Z_BODEN + SITZ_HOEHE
    c.kasten(S, (BANK_X - 0.15, y0 + 0.32, zs - 0.045), (BANK_X + 0.15, y1 - 0.05, zs), "bohlen", laengs="y")   # vorn kuerzer: dort steht die Truhe
    for y in (y0 + 0.47, y1 - 0.2):
        for sx in (-1, 1):
            c.stab(S, (BANK_X + sx * 0.14, y, Z_BODEN), (BANK_X + sx * 0.09, y, zs - 0.045), 0.05, "balken")
    sx_, sy_ = SCHEMEL
    c.dreh(S, (sx_, sy_, zs - 0.045), [(0.17, 0.0), (0.17, 0.045)], "bohlen", seiten=8, deckel=True, u_bereich=(0.1, 0.2), anteil=(0.2, 0.7), glatt=False)
    c.dreh(S, (sx_, sy_, zs - 0.045), [(0.17, 0.0), (0.0, 0.0)], "bohlen", seiten=8, deckel=False, u_bereich=(0.1, 0.2), anteil=(0.2, 0.7), glatt=False)
    for w in (30, 150, 270):
        c.stab(S, (sx_ + 0.17 * math.cos(math.radians(w)), sy_ + 0.17 * math.sin(math.radians(w)), Z_BODEN), (sx_ + 0.09 * math.cos(math.radians(w)), sy_ + 0.09 * math.sin(math.radians(w)), zs - 0.045), 0.04, "balken")
    krug = [(0.05, 0.0), (0.075, 0.03), (0.09, 0.09), (0.082, 0.15), (0.05, 0.2), (0.046, 0.235), (0.058, 0.26)]
    c.dreh(S, (tx - 0.16, y0 + 0.13, zt), krug, "kleinteile", seiten=8, deckel=False, u_bereich=feld("ton"))
    c.dreh(S, (tx + 0.2, y0 + 0.12, zt), [(0.036, 0.0), (0.05, 0.035), (0.052, 0.08), (0.047, 0.11)], "kleinteile", seiten=8, deckel=False, u_bereich=feld("ton"))
    for (px, py) in ():   # die Teller sind dem Familienbuch und der Geldkassette gewichen
        c.dreh(S, (px, py, zt), [(0.06, 0.0), (0.1, 0.022)], "bohlen", seiten=7, deckel=True, u_bereich=(0.1, 0.16), anteil=(0.2, 0.6), glatt=False)
    return c


def baue_schlafplatz():
    """Schlafplatz-Set (auf der Galerie): zwei Strohsaecke auf niedrigen Holzgestellen mit Wolldecken."""
    c = Teil("Schlafplatz_Set", BAENDER_INNEN, saat=47)
    S = "Innen"
    z = Z_GALERIE
    for (x0, x1) in ((-2.10, -0.20), (0.20, 2.10)):     # 1,90 m lang
        y0, y1 = 1.2, 2.08
        c.kasten(S, (x0, y0, z), (x1, y1, z + 0.2), "bohlen", ohne=("-z", "+z"), laengs="x")
        for px in (x0 + 0.04, x1 - 0.04):
            for py in (y0 + 0.04, y1 - 0.04):
                # Pfosten 9 cm: stehen 5 mm vor dem Gestell (sonst decken sich ihre Aussenflaechen mit denen des Gestells)
                c.kasten(S, (px - 0.045, py - 0.045, z), (px + 0.045, py + 0.045, z + 0.27), "balken", ohne=("-z",), laengs="z")
        c.kasten(S, (x0 + 0.05, y0 + 0.05, z + 0.12), (x1 - 0.05, y1 - 0.05, z + 0.33), "sackleinen", ohne=("-z",), laengs="x")
        kopf = x0 if x0 < 0 else x1
        r = 1 if x0 < 0 else -1
        c.kasten(S, (min(kopf + r * 0.1, kopf + r * 0.5), y0 + 0.14, z + 0.33), (max(kopf + r * 0.1, kopf + r * 0.5), y1 - 0.14, z + 0.42), "sackleinen", ohne=("-z",), laengs="y")
        c.kasten(S, (min(kopf + r * 0.62, kopf + r * 1.86), y0 + 0.02, z + 0.31), (max(kopf + r * 0.62, kopf + r * 1.86), y1 - 0.02, z + 0.37), "wolle", ohne=("-z",), laengs="x")
        # Stroh quillt am Fussende heraus
        c.rechteck(S, (kopf + r * 1.85 if r > 0 else kopf + r * 1.89, y0 + 0.1, z + 0.2), (1, 0, 0), (0, 1, 0), 0.04, y1 - y0 - 0.2, "stroh", zu=(0, 0, 99))
    return c


def baue_truhe():
    """Truhe (Gegenstand: Einrichtung kaufen): eisenbeschlagene Truhe an der Gassenwand unter dem Fenster, Schloss zum Raum."""
    c = Teil("Gegenstand_Truhe", BAENDER_INNEN, saat=53)
    S = "Innen"
    x0, x1, y0, y1 = -IX + 0.05, -IX + 0.6, 0.80, 1.75
    zb, zk = Z_BODEN + 0.04, Z_BODEN + 0.46
    c.kasten(S, (x0, y0, zb), (x1, y1, zk), "bohlen", ohne=("-z", "+z"), laengs="y")
    # gewoelbter Deckel aus drei Flaechen und zwei Stirnseiten
    xm = (x0 + x1) / 2
    profil = [(x0, zk), (x0 + 0.13, zk + 0.13), (x1 - 0.13, zk + 0.13), (x1, zk)]
    for (ax, az), (bx, bz) in zip(profil[:-1], profil[1:]):
        c.rechteck(S, (ax, y0, az), (0, 1, 0), (bx - ax, 0, bz - az), y1 - y0, math.hypot(bx - ax, bz - az), "bohlen", weg_von=(xm, 0, zb))
    v0, v1, m = BAENDER_INNEN["bohlen"]
    for y, aussen in ((y0, -1), (y1, 1)):
        c.vieleck(S, [(p[0], y, p[1]) for p in profil], [(0.1, v1 - 0.02), (0.13, v0 + 0.1), (0.2, v0 + 0.1), (0.23, v1 - 0.02)], weg_von=(xm, y - aussen, zk))
    # Eisenbaender (vorn und ueber den Deckel) und Schloss
    ue = feld("eisen")
    k0, k1, _ = BAENDER_INNEN["kleinteile"]
    for y in (y0 + 0.14, y1 - 0.14):
        for pts in ([(x1 + 0.006, y - 0.03, zb), (x1 + 0.006, y + 0.03, zb), (x1 + 0.006, y + 0.03, zk), (x1 + 0.006, y - 0.03, zk)],
                    [(x1 - 0.125, y - 0.03, zk + 0.136), (x1 - 0.125, y + 0.03, zk + 0.136), (x1 + 0.006, y + 0.03, zk + 0.004), (x1 + 0.006, y - 0.03, zk + 0.004)],
                    [(x0 + 0.13, y - 0.03, zk + 0.136), (x0 + 0.13, y + 0.03, zk + 0.136), (x1 - 0.13, y + 0.03, zk + 0.136), (x1 - 0.13, y - 0.03, zk + 0.136)]):
            c.vieleck(S, pts, [(ue[0], k1), (ue[1], k1), (ue[1], k0), (ue[0], k0)], weg_von=(xm, y, zb))
    ym = (y0 + y1) / 2
    c.vieleck(S, [(x1 + 0.008, ym - 0.05, zk - 0.13), (x1 + 0.008, ym + 0.05, zk - 0.13), (x1 + 0.008, ym + 0.05, zk + 0.0), (x1 + 0.008, ym - 0.05, zk + 0.0)], [(ue[0], k1), (ue[1], k1), (ue[1], k0), (ue[0], k0)], weg_von=(xm, ym, zb))
    # laengs einer Seitenwand gebaut: um 90 Grad drehen (Schloss zeigt in den Raum) und unter das Fenster stellen
    mx, my = (x0 + x1) / 2, (y0 + y1) / 2
    cx, cy = -0.72, IV + 0.05 + (x1 - x0) / 2
    c.flaechen = [([Vector((cx - (q.y - my), cy + (q.x - mx), q.z)) for q in pts], uvs, stoff_, farbe, glatt) for pts, uvs, stoff_, farbe, glatt in c.flaechen]
    return c


def baue_hausrat():
    """Hausrat-Set: zwei Tonkruege in der Ecke rechts neben der Haustuer, Reisigbesen an der Rueckwand."""
    c = Teil("Hausrat_Set", BAENDER_INNEN, saat=57)
    S = "Innen"
    # Tonkruege in der Ecke rechts neben der Tuer, Besen an der linken Wand unter der Galerie
    c.dreh(S, (IX - 0.24, IV + 0.26, Z_BODEN), [(0.09, 0.0), (0.14, 0.06), (0.17, 0.17), (0.16, 0.28), (0.09, 0.39), (0.08, 0.44), (0.097, 0.48)], "kleinteile", seiten=10, deckel=False, u_bereich=feld("ton"))
    c.dreh(S, (IX - 0.2, IV + 0.62, Z_BODEN), [(0.07, 0.0), (0.105, 0.06), (0.115, 0.15), (0.07, 0.25), (0.062, 0.28), (0.074, 0.31)], "kleinteile", seiten=9, deckel=False, u_bereich=feld("ton"))
    fuss, kopf = Vector((-1.0, IH - 0.24, Z_BODEN + 0.3)), Vector((-1.05, IH - 0.05, Z_BODEN + 1.55))
    c.stab(S, fuss, kopf, 0.03, "balken")
    c.dreh(S, (-1.0, IH - 0.27, Z_BODEN), [(0.13, 0.0), (0.09, 0.2), (0.03, 0.34)], "stroh", seiten=6, deckel=False, u_bereich=(0.0, 0.3))
    return c


# Zimmertueren zu den Raeumen der Stufen 2 und 3 (tools/modelle/raeume/raeume_masse.py): je Raum eine Tuer unter der Galerie,
# Knoten „Zimmertuer_<Raum>“ – im Spiel nur sichtbar, wenn das Haus den Raum hat (Stadtansicht.Wohnraeume.cs)
sys.path.insert(0, os.path.join(os.path.dirname(HIER), "raeume"))
import raeume_masse as RM                                        # noqa: E402
from zimmertuer import zimmertuer                                # noqa: E402


def baue_zimmertueren():
    teile, mitten = [], {}
    k0, k1, _ = BAENDER_INNEN["kleinteile"]
    for raum, (wand, (y0, y1)) in RM.WOHNSTUBE_TUEREN.items():
        c = Teil(f"Zimmertuer_{raum}", BAENDER_INNEN, saat=101 + len(teile))
        x = -IX if wand == "links" else IX
        mitten[raum] = zimmertuer(c, "Innen", "bohlen", "balken", "kleinteile", feld("eisen"), x, y0, y1, Z_BODEN, RM.TUER_H,
                                  1 if wand == "links" else -1, klinke_rechts=(wand == "links"))
        teile.append(c)
    return teile, mitten


def baue_familienbuch():
    """Familienbuch (Gegenstand: Familie): dickes Buch mit Lederdeckel und Schliessen auf dem Tisch, daneben das Tintenhorn."""
    c = Teil("Gegenstand_Familienbuch", BAENDER_INNEN, saat=91)
    S = "Innen"
    x0, x1, y0, y1 = TISCH
    tx, zt = (x0 + x1) / 2, Z_BODEN + TISCH_HOEHE
    bx, by = tx + 0.02, y1 - 0.62
    # Deckel beginnen am Ruecken (nicht in ihm: sonst decken sich ihre Flaechen mit seinen)
    c.kasten(S, (bx - 0.13, by - 0.19, zt), (bx + 0.14, by + 0.19, zt + 0.018), "kleinteile", laengs="y")            # Deckel unten
    c.kasten(S, (bx - 0.13, by - 0.18, zt + 0.018), (bx + 0.125, by + 0.18, zt + 0.075), "sackleinen", ohne=("-z", "+z"), laengs="y")   # Buchblock
    c.kasten(S, (bx - 0.13, by - 0.19, zt + 0.075), (bx + 0.14, by + 0.19, zt + 0.093), "kleinteile", laengs="y")    # Deckel oben
    c.kasten(S, (bx - 0.145, by - 0.19, zt), (bx - 0.13, by + 0.19, zt + 0.093), "kleinteile", ohne=("+x",), laengs="y")   # Ruecken
    ur, k0, k1 = feld("rinde"), BAENDER_INNEN["kleinteile"][0], BAENDER_INNEN["kleinteile"][1]
    for fl in c.flaechen:
        if fl[1][0][1] >= k0 - 1e-6: fl[1][:] = [(ur[0], k1), (ur[1], k1), (ur[1], k0), (ur[0], k0)][:len(fl[1])]
    ue = feld("eisen")
    for dy in (-0.1, 0.1):                                                                                           # Schliessen
        c.kasten(S, (bx + 0.10, by + dy - 0.015, zt + 0.01), (bx + 0.147, by + dy + 0.015, zt + 0.096), "kleinteile", ohne=("-x", "-z"), laengs="z")
        for fl in c.flaechen[-4:]: fl[1][:] = [(ue[0], k1), (ue[1], k1), (ue[1], k0), (ue[0], k0)]
    c.dreh(S, (bx + 0.05, by - 0.3, zt), [(0.025, 0.0), (0.035, 0.03), (0.02, 0.07)], "kleinteile", seiten=6, deckel=True, u_bereich=feld("russ"))   # Tintenhorn
    c.stab(S, (bx + 0.05, by - 0.3, zt + 0.06), (bx + 0.12, by - 0.36, zt + 0.26), 0.008, "stroh")                    # Federkiel
    return c


def baue_bauplan():
    """Bauplan (Gegenstand: Haus – Ausbau und Hauswaechter): Pergament mit dem Riss des Hauses, an die linke Wand genagelt,
    darunter eine Rolle im Wandhalter."""
    c = Teil("Gegenstand_Bauplan", BAENDER_INNEN, saat=93)
    S = "Innen"
    x = -IX + 0.012
    y0, y1, z0, z1 = -0.90, -0.58, 1.28, 1.80
    v0, v1, _ = BAENDER_INNEN["sackleinen"]
    c.vieleck(S, [(x, y0, z0), (x, y1, z0 + 0.02), (x, y1 - 0.01, z1), (x, y0 + 0.015, z1 - 0.02)], [(0.1, v1), (0.26, v1), (0.26, v0), (0.1, v0)], zu=RAUM)
    ur = feld("russ"); k0, k1, _ = BAENDER_INNEN["kleinteile"]
    xl = x + 0.004
    riss = [((y0 + 0.07, z0 + 0.08), (y1 - 0.07, z0 + 0.08)), ((y0 + 0.07, z0 + 0.08), (y0 + 0.07, z0 + 0.28)), ((y1 - 0.07, z0 + 0.08), (y1 - 0.07, z0 + 0.28)),
            ((y0 + 0.05, z0 + 0.28), ((y0 + y1) / 2, z0 + 0.43)), ((y1 - 0.05, z0 + 0.28), ((y0 + y1) / 2, z0 + 0.43)), ((y0 + 0.05, z0 + 0.28), (y1 - 0.05, z0 + 0.28))]
    for (ya, za), (yb, zb) in riss:                                                                                   # der Hausriss in Tinte
        c.brett(S, (xl, ya, za), (xl, yb, zb), 0.012, (1, 0, 0), "kleinteile", tiefe=0.0, seiten=False)
        c.flaechen[-1][1][:] = [(ur[0], k1), (ur[1], k1), (ur[1], k0), (ur[0], k0)]
    ue = feld("eisen")
    for (ya, za) in ((y0 + 0.03, z1 - 0.045), (y1 - 0.03, z1 - 0.03), (y0 + 0.02, z0 + 0.02), (y1 - 0.02, z0 + 0.04)):   # Naegel
        c.kasten(S, (x, ya - 0.008, za - 0.008), (x + 0.012, ya + 0.008, za + 0.008), "kleinteile", ohne=("-x",))
        for fl in c.flaechen[-5:]: fl[1][:] = [(ue[0], k1), (ue[1], k1), (ue[1], k0), (ue[0], k0)]
    c.kasten(S, (x, y0 - 0.02, z0 - 0.2), (x + 0.07, y1 + 0.02, z0 - 0.17), "bohlen", ohne=("-x",), laengs="y")       # Wandbrett
    c.stab(S, (x + 0.035, y0 + 0.02, z0 - 0.138), (x + 0.035, y1 - 0.02, z0 - 0.138), 0.06, "sackleinen", kappen=True)   # Planrolle
    return c


def baue_werkzeug():
    """Werkzeug (Gegenstand: Handwerk – Beruf lernen, Meisterpruefung): Leiste an der linken Wand ueber dem Tisch mit Hammer,
    Zange und Stemmeisen."""
    c = Teil("Gegenstand_Werkzeug", BAENDER_INNEN, saat=95)
    S = "Innen"
    x = -IX
    ya, yb, z = -1.95, -1.25, 1.78
    c.kasten(S, (x, ya, z - 0.035), (x + 0.03, yb, z + 0.035), "bohlen", ohne=("-x",), laengs="y")
    ue = feld("eisen"); k0, k1, _ = BAENDER_INNEN["kleinteile"]
    eisen = lambda n: [fl[1].__setitem__(slice(None), [(ue[0], k1), (ue[1], k1), (ue[1], k0), (ue[0], k0)][:len(fl[1])]) for fl in c.flaechen[-n:]]
    # Hammer
    c.stab(S, (x + 0.05, ya + 0.12, z - 0.02), (x + 0.05, ya + 0.12, z - 0.36), 0.028, "balken")
    c.kasten(S, (x + 0.025, ya + 0.05, z - 0.42), (x + 0.075, ya + 0.19, z - 0.36), "kleinteile", laengs="y"); eisen(6)
    # Zange: zwei gekreuzte Schenkel
    for d in (-1, 1):
        c.stab(S, (x + 0.045, ya + 0.36 + d * 0.035, z - 0.02), (x + 0.045, ya + 0.36 - d * 0.03, z - 0.3), 0.018, "kleinteile", u_bereich=ue)
        c.stab(S, (x + 0.045, ya + 0.36 - d * 0.03, z - 0.3), (x + 0.045, ya + 0.36 - d * 0.012, z - 0.4), 0.02, "kleinteile", u_bereich=ue)
    # Stemmeisen und Beitel
    for dy, lang in ((0.52, 0.3), (0.62, 0.24)):
        c.stab(S, (x + 0.045, ya + dy, z - 0.02), (x + 0.045, ya + dy, z - 0.14), 0.03, "balken")
        c.stab(S, (x + 0.045, ya + dy, z - 0.14), (x + 0.045, ya + dy, z - 0.02 - lang), 0.016, "kleinteile", breite=0.03, u_bereich=ue)
    return c


def baue_geldkassette():
    """Geldkassette (Gegenstand: Geld – Kredit leihen und abloesen): kleine eisenbeschlagene Schatulle auf dem Tisch mit ein
    paar Muenzen davor."""
    c = Teil("Gegenstand_Geld", BAENDER_INNEN, saat=97)
    S = "Innen"
    x0, x1, y0, y1 = TISCH
    tx, zt = (x0 + x1) / 2, Z_BODEN + TISCH_HOEHE
    kx, ky = tx - 0.1, y1 - 0.18          # vorderes Tischende (zum Raum hin)
    c.kasten(S, (kx - 0.1, ky - 0.14, zt), (kx + 0.1, ky + 0.14, zt + 0.13), "bohlen", ohne=("-z",), laengs="y")
    c.kasten(S, (kx - 0.105, ky - 0.145, zt + 0.13), (kx + 0.105, ky + 0.145, zt + 0.16), "bohlen", ohne=("-z",), laengs="y")
    ue = feld("eisen"); k0, k1, _ = BAENDER_INNEN["kleinteile"]
    for dy in (-0.09, 0.09):
        c.kasten(S, (kx - 0.108, ky + dy - 0.015, zt), (kx + 0.108, ky + dy + 0.015, zt + 0.163), "kleinteile", ohne=("-z",), laengs="z")
        for fl in c.flaechen[-5:]: fl[1][:] = [(ue[0], k1), (ue[1], k1), (ue[1], k0), (ue[0], k0)]
    c.kasten(S, (kx + 0.1, ky - 0.02, zt + 0.07), (kx + 0.115, ky + 0.02, zt + 0.12), "kleinteile", ohne=("-x",)); 
    for fl in c.flaechen[-5:]: fl[1][:] = [(ue[0], k1), (ue[1], k1), (ue[1], k0), (ue[0], k0)]
    ug = feld("zwiebel_gelb")
    for (mx_, my_, hoch) in ((kx + 0.21, ky - 0.06, 0.02), (kx + 0.25, ky + 0.02, 0.008), (kx + 0.2, ky + 0.08, 0.012)):   # Muenzen
        c.dreh(S, (mx_, my_, zt), [(0.022, 0.0), (0.022, hoch)], "kleinteile", seiten=6, deckel=True, u_bereich=ug, glatt=False)
    return c


# ═══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
#  Besitz und Zustand aussen (Knotennamen wie bei den bisherigen Haeusern: Stadtansicht.Modelle.cs, Stadtansicht.Fahnen.cs)
# ═══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════

SCHILD = [(-0.34, 0.42), (0.34, 0.42), (0.34, -0.02), (0.0, -0.44), (-0.34, -0.02)]   # Umriss wie bausteine.SCHILD


def prisma(teil, stoff, umriss, o, eu, ev, n, t0, t1, band, farbe_uv=(0.1, 0.2), **kw):
    """Platte mit dem Umriss `umriss` (in der Ebene o + x*eu + y*ev), von t0 bis t1 entlang n: Vorderseite und Rand."""
    o, eu, ev, n = Vector(o), Vector(eu), Vector(ev), Vector(n)
    v0, v1, m = teil.baender[band]
    P = lambda x, y, t: o + eu * x + ev * y + n * t
    mitte = P(0, 0, (t0 + t1) / 2)
    uv = lambda x, y: (farbe_uv[0] + x / m, v1 - (0.5 + y) * 0.5 * (v1 - v0))
    teil.vieleck(stoff, [P(x, y, t1) for x, y in umriss], [uv(x, y) for x, y in umriss], weg_von=P(0, 0, t0), **kw)
    for (ax, ay), (bx, by) in zip(umriss, umriss[1:] + umriss[:1]):
        teil.vieleck(stoff, [P(ax, ay, t0), P(bx, by, t0), P(bx, by, t1), P(ax, ay, t1)], [uv(ax, ay), uv(bx, by), uv(bx, by), uv(ax, ay)], weg_von=mitte, **kw)


WAPPEN_ABSTAND = 0.05     # Mindestabstand des Wappens zu Laden, Fenster, Gewaende, Holz und Vordach (Pruefung 19, wappen_ort)


def _vieleck_trifft(pts2, u0, u1, z0, z1):
    """Schneidet das ebene, konvexe Vieleck (u, z) das Rechteck? Trennende Achsen wie Pruefung 19 (wohnhaus_mensch_messen)."""
    if min(p[0] for p in pts2) >= u1 or max(p[0] for p in pts2) <= u0 or min(p[1] for p in pts2) >= z1 or max(p[1] for p in pts2) <= z0:
        return False
    ecken = ((u0, z0), (u1, z0), (u1, z1), (u0, z1))
    for (ax, ay), (bx, by) in zip(pts2, pts2[1:] + pts2[:1]):
        nx, ny = by - ay, ax - bx
        if abs(nx) + abs(ny) < 1e-9: continue
        a = [nx * x + ny * y for x, y in pts2]; b = [nx * x + ny * y for x, y in ecken]
        if max(a) <= min(b) + 1e-9 or max(b) <= min(a) + 1e-9:
            return False
    return True


def wappen_frei_ruecken(wappen, teile, abstand=WAPPEN_ABSTAND + 0.005):
    """Regel wappen_ort fuer Stufe 1 (Feinschliff 17.11.2026): Haelt das Wappen in der Ansicht seiner Wand nicht `abstand` zu allem, was
    vor der Mauerflucht steht (Laden, Gewaende, Fachwerk, Vordach, Tuer) und zu den Scheiben – dieselbe Rechnung wie Pruefung 19 –, wird
    es so wenig wie moeglich verschoben (bis 0,6 m in der Wand) und nur wenn noetig kleiner (bis zur Haelfte). Liegt es frei, bleibt
    alles, wie es ist. `teile`: Haus, Dach, Scheiben (Teile vor dem Export)."""
    import numpy as np
    pw = [p for fl in wappen.flaechen for p in fl[0]]
    ph = [p for t in teile if t.name == "Haus" for fl in t.flaechen for p in fl[0]]
    ausd = [max(p[i] for p in pw) - min(p[i] for p in pw) for i in (0, 1)]
    ax = 0 if ausd[0] < ausd[1] else 1
    au = 1 - ax
    mitte_h = (max(p[ax] for p in ph) + min(p[ax] for p in ph)) / 2
    s = 1.0 if sum(p[ax] for p in pw) / len(pw) > mitte_h else -1.0
    wand = min(s * p[ax] for p in pw)
    hindernisse = []
    for t in teile:
        for pts, _uv, stoff_, *_ in t.flaechen:
            d = [s * q[ax] for q in pts]
            glas = stoff_ in ("Fenster", "Bleinetz") and abs(sum(d) / len(d) - wand) < 0.4
            vor = max(d) > wand + 0.004 and min(d) < wand + 0.40
            if glas or vor:
                hindernisse.append([(q[au], q.z) for q in pts])
    u0, u1 = min(p[au] for p in pw), max(p[au] for p in pw)
    z0, z1 = min(p.z for p in pw), max(p.z for p in pw)
    uc, zc = (u0 + u1) / 2, (z0 + z1) / 2
    def frei(k, du, dz):
        hu, hz = (u1 - u0) / 2 * k + abstand, (z1 - z0) / 2 * k + abstand
        return not any(_vieleck_trifft(h, uc + du - hu, uc + du + hu, zc + dz - hz, zc + dz + hz) for h in hindernisse)
    if frei(1.0, 0.0, 0.0):
        print("WAPPEN frei, bleibt an seinem Ort")
        return
    boxen = np.array([(min(p[0] for p in h), max(p[0] for p in h), min(p[1] for p in h), max(p[1] for p in h)) for h in hindernisse])
    schritte = np.arange(-0.60, 0.6001, 0.01)
    du_, dz_ = np.meshgrid(schritte, schritte)
    du_, dz_ = du_.ravel(), dz_.ravel()
    reihe = np.argsort(du_ * du_ + dz_ * dz_, kind="stable")
    for k in np.arange(1.0, 0.499, -0.02):
        hu, hz = (u1 - u0) / 2 * k + abstand, (z1 - z0) / 2 * k + abstand
        for i in reihe:
            du, dz = float(du_[i]), float(dz_[i])
            a0, a1, b0, b1 = uc + du - hu, uc + du + hu, zc + dz - hz, zc + dz + hz
            nah = (boxen[:, 0] < a1) & (boxen[:, 1] > a0) & (boxen[:, 2] < b1) & (boxen[:, 3] > b0)
            if any(_vieleck_trifft(hindernisse[j], a0, a1, b0, b1) for j in np.nonzero(nah)[0]):
                continue
            def neu(p):                                   # in der Wandebene verkleinern und schieben; die Tiefe (Achse ax) bleibt
                q = Vector(p)
                q[au] = uc + (p[au] - uc) * k + du
                q.z = zc + (p.z - zc) * k + dz
                return q
            wappen.flaechen = [([neu(p) for p in pts], uv, st, fa, gl) for pts, uv, st, fa, gl in wappen.flaechen]
            print(f"WAPPEN gerueckt: {du * 100:+.0f} cm entlang der Wand, {dz * 100:+.0f} cm in der Hoehe, Groesse x {k:.2f}")
            return
    print("WAPPEN FEHLER: kein freier Ort gefunden")


def baue_wappen():
    """Wappenschild im mittleren Gefach des Obergeschosses, zwischen den beiden Fenstern (dort verdeckt es nichts): Rahmen aus Holz, Schild im Material „Hausfarbe“ (das Spiel
    faerbt es in der Farbe des Besitzers), Eisenhaken. Nur mit Besitzer sichtbar."""
    w = Teil("Wappen", BAENDER_AUSSEN, saat=61)
    # Bruestungsfeld des mittleren Gefachs zur Gasse (zwischen Schwelle und Brustriegel): zwischen den offenen Laeden der
    # Fenster, die je ein ganzes Gefach fuellen, bleiben nur 0,28 m frei; der Haken haengt am Brustriegel.
    # Feinschliff 17.11.2026 (Regel wappen_ort wie bei den Zwergen): 5 cm (+ 5 mm) Abstand zu Schwelle und Brustriegel, das Schild wird
    # kleiner, wo die Hoehe nicht reicht; was dann noch zu nah ist, rueckt wappen_frei_ruecken weg
    unten = Z_OG + 0.20 + WAPPEN_ABSTAND + 0.005                     # Oberkante der Schwelle
    oben = OG_FENSTER[0] - RIEGEL - WAPPEN_ABSTAND - 0.005           # Unterkante des Brustriegels
    g = min(0.62, (oben - unten) / (0.44 * 1.12 + 0.58))
    zw = unten + 0.44 * 1.12 * g
    o = (0.0, OVORN, zw)
    eu, ev, n = (1, 0, 0), (0, 0, 1), (0, -1, 0)
    prisma(w, "Fachwerk", [(x * 1.16 * g, y * 1.12 * g) for x, y in SCHILD], o, eu, ev, n, 0.0, 0.045, "balken_c")
    prisma(w, "Hausfarbe", [(x * g, y * g) for x, y in SCHILD], o, eu, ev, n, 0.045, 0.075, "farbholz", farbe=(1.0, 1.0, 1.0, 1.0))   # weisse Eckenfarbe: Godot multipliziert sie auf die Hausfarbe
    w.kasten("Bruchstein", (-0.02, OVORN - 0.05, zw + 0.47 * g), (0.02, OVORN, zw + 0.58 * g), "eisen", ohne=("+y",))
    return w


def baue_fahne():
    """Fahne des Besitzers auf dem First ueber dem Giebel zur Gasse: Mast „Holz“, Knauf „Eisen“, Tuch „Hausfarbe“ als flaches Prisma
    mit Schwalbenschwanz – genau der Aufbau, den Stadtansicht.Fahnen.cs erwartet (das Spiel ersetzt das Tuch durch ein wehendes)."""
    f = Teil("Fahne", BAENDER_AUSSEN, saat=67)
    x, y, z = 0.0, DACH_VORN + 0.55, Z_FIRST + 0.25
    hoehe = 2.3
    f.stab("Holz", (x, y, z), (x, y, z + hoehe), 0.08, "balken_a")
    f.kasten("Eisen", (x - 0.07, y - 0.07, z + hoehe - 0.02), (x + 0.07, y + 0.07, z + hoehe + 0.12), "eisen")
    tuch = [(0, 0), (1.25, 0.05), (0.98, 0.38), (1.25, 0.72), (0, 0.72)]
    o = Vector((x + 0.04, y, z + hoehe - 0.85))
    for t, sicht in ((-0.015, -1), (0.015, 1)):
        pts = [o + Vector((u, t, v)) for u, v in tuch]
        f.vieleck("Hausfarbe", pts, [(0.1, 0.8)] * 5, weg_von=o + Vector((0.6, -t, 0.36)))
    for (au, av), (bu, bv) in zip(tuch, tuch[1:] + tuch[:1]):
        f.vieleck("Hausfarbe", [o + Vector((au, -0.015, av)), o + Vector((bu, -0.015, bv)), o + Vector((bu, 0.015, bv)), o + Vector((au, 0.015, av))],
                  [(0.1, 0.8)] * 4, weg_von=o + Vector((0.6, 0, 0.36)))
    return f


def dach_hoehe(dach, x, y, ohne=("Strohkante",)):
    """Oberste Hoehe der Dachflaechen (Teil „Dach“, ohne die Alpha-Cards) ueber der Stelle (x, y); None ohne Flaeche."""
    beste = None
    for pts, uv, st, *_ in dach.flaechen:
        if st in ohne: continue
        for i in range(1, len(pts) - 1):
            a, b, c = pts[0], pts[i], pts[i + 1]
            det = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y)
            if abs(det) < 1e-9: continue
            u = ((x - a.x) * (c.y - a.y) - (c.x - a.x) * (y - a.y)) / det
            v = ((b.x - a.x) * (y - a.y) - (x - a.x) * (b.y - a.y)) / det
            if u >= -1e-6 and v >= -1e-6 and u + v <= 1 + 1e-6:
                z = a.z + u * (b.z - a.z) + v * (c.z - a.z)
                beste = z if beste is None else max(beste, z)
    return beste


def fahne_verankern(f, dach):
    """Der Fahnenmast steckt im Dach (Mensch-Nachtrag 16.11.2026, wie bei den Zwergen: bei Stufe 2/3 stand er 4 cm ueber den Ziegeln):
    Der Mast wird bis 10 cm unter die Dachoberflaeche an seiner Stelle verlaengert und bekommt dort eine eiserne Schelle. `f` = Teil
    „Fahne“ (Mast Stoff „Holz“), `dach` = Teil „Dach“ in derselben Lage. Ein zweiter Aufruf aendert nichts (Schelle schon da)."""
    holz = [p for pts, uv, st, *_ in f.flaechen if st == "Holz" for p in pts]
    unten = min(p.z for p in holz)
    if any(p.z < unten + 0.5 for pts, uv, st, *_ in f.flaechen if st == "Eisen" for p in pts):
        return f
    fuss = [p for p in holz if p.z < unten + 1e-4]
    x, y = sum(p.x for p in fuss) / len(fuss), sum(p.y for p in fuss) / len(fuss)
    dz = dach_hoehe(dach, x, y)
    if dz is None:
        raise SystemExit(f"Fahne: keine Dachflaeche unter dem Mast bei ({x:.2f}, {y:.2f})")
    if unten > dz - 0.10:
        f.stab("Holz", (x, y, dz - 0.10), (x, y, unten), 0.08, "balken_a")
    f.kasten("Eisen", (x - 0.07, y - 0.07, dz - 0.03), (x + 0.07, y + 0.07, dz + 0.09), "eisen")      # Schelle am Fuss
    print(f"FAHNE Mast von {unten:.3f} bis auf {min(unten, dz - 0.10):.3f}, Dach bei {dz:.3f}, Schelle {dz - 0.03:.3f}..{dz + 0.09:.3f}")
    return f


def baue_leerstand():
    """Leerstand: Tuer und Fenster mit gekreuzten Brettern vernagelt (Knoten „Leerstand“, im Spiel nur bei leerem Haus sichtbar)."""
    l = Teil("Leerstand", BAENDER_AUSSEN, saat=71)
    for wand, (a0, a1), (z0, z1), art in FENSTER:
        (ox, oy), (ex, ey), _, n = WAENDE[wand]
        start = ox if ex else oy
        s0, s1 = a0 - start, a1 - start
        n3 = (n[0], n[1], 0)
        if art == "tuer":
            for z in (z0 + 0.55, z0 + 1.05, z0 + 1.5):
                l.brett("Fachwerk", punkt(wand, s0 - 0.16, z - 0.06), punkt(wand, s1 + 0.16, z + 0.07), 0.17, n3, "planken", tiefe=0.10)
        else:
            l.brett("Fachwerk", punkt(wand, s0 - 0.1, z0 + 0.05), punkt(wand, s1 + 0.1, z1 - 0.08), 0.15, n3, "planken", tiefe=0.11)
            l.brett("Fachwerk", punkt(wand, s0 - 0.1, z1 - 0.02), punkt(wand, s1 + 0.1, z0 + 0.12), 0.15, n3, "planken", tiefe=0.135)
    return l


def baue_geruest():
    """Baugeruest vor der Gassenseite (Knoten „Geruest“: Ausbau, Sanierung, nach einem Brand): Stangen, zwei Laufebenen, Leiter."""
    g = Teil("Geruest", BAENDER_AUSSEN, saat=73)
    yi, ya = OVORN - 0.22, OVORN - 1.05
    xs = (-OX - 0.1, 0.0, OX + 0.1)
    for x in xs:
        g.stab("Fachwerk", (x, yi, 0), (x, yi, 4.5), 0.09, "balken_a")
        g.stab("Fachwerk", (x, ya, 0), (x, ya, 5.3), 0.09, "balken_a")
    for z in (1.9, 3.9):
        for x in xs:
            g.stab("Fachwerk", (x, yi - 0.05, z - 0.07), (x, ya + 0.05, z - 0.07), 0.08, "balken_b")
        g.kasten("Fachwerk", (xs[0] - 0.15, ya + 0.08, z), (xs[-1] + 0.15, yi - 0.08, z + 0.05), "planken", laengs="x")
        g.stab("Fachwerk", (xs[0], ya, z + 0.95), (xs[-1], ya, z + 0.95), 0.06, "balken_a")
    g.stab("Fachwerk", (xs[0], ya, 0.1), (xs[1], ya, 1.85), 0.07, "balken_c")
    g.stab("Fachwerk", (xs[1], ya, 2.0), (xs[2], ya, 3.85), 0.07, "balken_c")
    fuss, kopf = Vector((1.75, ya - 0.55, 0)), Vector((1.75, ya + 0.02, 2.5))
    for dx in (-0.2, 0.2):
        g.stab("Fachwerk", fuss + Vector((dx, 0, 0)), kopf + Vector((dx, 0, 0)), 0.05, "balken_a")
    for i in range(7):
        p = fuss.lerp(kopf, (i + 0.7) / 7.6)
        g.stab("Fachwerk", p + Vector((-0.2, 0, 0)), p + Vector((0.2, 0, 0)), 0.04, "balken_b")
    return g


# ═══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
#  Einrichtung des Wohnhauses, die man kauft oder hat (game/daten/wirtschaft.json, wohnen.einrichtung): je Stueck ein Knoten
#  „Einrichtung_<Kennung>“, im Spiel erst sichtbar, wenn das Haus das Stueck hat. Hier die drei Stuecke der Stufe 1.
# ═══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════

def baue_hausapotheke():
    """Hausapotheke (hat jedes Haus): Wandbord an der Gassenwand zwischen Fenster und Tuer mit Kraeuterschnaps, Salbentiegeln,
    Moerser und einem Buendel Heilkraut."""
    c = Teil("Einrichtung_Hausapotheke", BAENDER_INNEN, saat=81)
    S = "Innen"
    x0, x1, y = -0.22, 0.48, IV
    for z in (1.38, 1.72):
        c.kasten(S, (x0, y, z), (x1, y + 0.17, z + 0.03), "bohlen", ohne=("-y",), laengs="x")
    for x in (x0 + 0.03, x1 - 0.03):
        c.kasten(S, (x - 0.02, y, 1.20), (x + 0.02, y + 0.15, 1.92), "balken", ohne=("-y",), laengs="z")
    flasche = [(0.036, 0.0), (0.04, 0.09), (0.015, 0.14), (0.015, 0.185), (0.0, 0.19)]
    for i, (x, z, farbe, hoch) in enumerate(((x0 + 0.12, 1.41, "kraut", 1.0), (x0 + 0.26, 1.41, "ton", 0.8), (x0 + 0.54, 1.41, "kraut", 1.15), (x0 + 0.2, 1.75, "ton", 0.7), (x0 + 0.44, 1.75, "zwiebel_gelb", 0.9))):
        c.dreh(S, (x, y + 0.085, z), [(r, h * hoch) for r, h in flasche], "kleinteile", seiten=6, deckel=False, u_bereich=feld(farbe))
    c.dreh(S, (x0 + 0.39, y + 0.09, 1.41), [(0.03, 0.0), (0.055, 0.025), (0.06, 0.07), (0.05, 0.075)], "bruchstein", seiten=7, deckel=True, anteil=(0.2, 0.5), u_bereich=(0.1, 0.16))   # Moerser
    c.stab(S, (x0 + 0.39, y + 0.09, 1.46), (x0 + 0.43, y + 0.11, 1.56), 0.018, "balken")                                                                                       # Stoessel
    c.dreh(S, (x1 + 0.1, y + 0.07, 1.42), [(0.0, 0.0), (0.07, 0.06), (0.045, 0.24), (0.012, 0.34)], "kleinteile", seiten=6, deckel=False, u_bereich=feld("kraut"))               # Heilkraut am Nagel
    c.stab(S, (x1 + 0.1, y + 0.07, 1.76), (x1 + 0.1, y + 0.01, 1.84), 0.012, "stroh")
    return c


def baue_hauswaechter():
    """Hauswaechter (angestellt): sein Platz an der Gassenwand links vom Fenster – Hellebarde in der Ecke, Laterne am Wandhaken,
    Schemel mit Knueppel unter dem Wandbord."""
    c = Teil("Einrichtung_Hauswaechter", BAENDER_INNEN, saat=83)
    S = "Innen"
    ue = feld("eisen")
    k0, k1, _ = BAENDER_INNEN["kleinteile"]
    fuss, kopf = Vector((-IX + 0.16, IV + 0.20, Z_BODEN)), Vector((-IX + 0.05, IV + 0.05, Z_BODEN + 2.15))   # steht in der Ecke hinter dem Tischende
    c.stab(S, fuss, kopf, 0.035, "balken")
    achse = (kopf - fuss).normalized()
    quer = Vector((1, 0, 0))
    blatt = kopf - achse * 0.38
    for pts in ([blatt, blatt + quer * 0.20 + achse * 0.06, blatt + quer * 0.22 + achse * 0.22, blatt + achse * 0.26],     # Beil
                [blatt + achse * 0.08, blatt - quer * 0.10 + achse * 0.12, blatt + achse * 0.17],                           # Haken
                [kopf - achse * 0.1, kopf + achse * 0.22, kopf - achse * 0.1 + quer * 0.035]):                              # Stossklinge
        for vorn in (1, -1):
            versetzt = [p + Vector((0, 0.004 * vorn, 0)) for p in pts]
            c.vieleck(S, versetzt, [(ue[0], k1), (ue[1], k1), (ue[1], k0), (ue[0], k0)][:len(pts)], zu=versetzt[0] + Vector((0, vorn, 0)))
    # Laterne am Wandhaken: Eisenrahmen, Hornscheiben mit Lichtschein
    lx, ly, lz = -1.66, IV + 0.13, 1.52
    c.stab(S, (lx, IV, lz + 0.42), (lx, ly, lz + 0.42), 0.02, "kleinteile", u_bereich=ue)
    c.stab(S, (lx, ly, lz + 0.42), (lx, ly, lz + 0.3), 0.012, "kleinteile", u_bereich=ue)
    c.kasten(S, (lx - 0.06, ly - 0.06, lz + 0.05), (lx + 0.06, ly + 0.06, lz + 0.24), "kleinteile", ohne=("-z", "+z"), laengs="z")
    ug = feld("glut")
    for fl in c.flaechen[-4:]:
        fl[1][:] = [(ug[0], k1), (ug[1], k1), (ug[1], k0), (ug[0], k0)]
    c.kasten(S, (lx - 0.075, ly - 0.075, lz), (lx + 0.075, ly + 0.075, lz + 0.05), "balken")
    c.dreh(S, (lx, ly, lz + 0.24), [(0.085, 0.0), (0.03, 0.06), (0.0, 0.07)], "kleinteile", seiten=4, deckel=False, u_bereich=ue, glatt=False)
    # Schemel und Knueppel unter dem Fenster
    sx, sy = 0.14, IV + 0.27          # unter der Hausapotheke, links neben der Tuer
    c.dreh(S, (sx, sy, Z_BODEN + 0.40), [(0.17, 0.0), (0.17, 0.045)], "bohlen", seiten=8, deckel=True, u_bereich=(0.1, 0.2), anteil=(0.2, 0.7), glatt=False)
    c.dreh(S, (sx, sy, Z_BODEN + 0.40), [(0.17, 0.0), (0.0, 0.0)], "bohlen", seiten=8, deckel=False, u_bereich=(0.1, 0.2), anteil=(0.2, 0.7), glatt=False)
    for w in (30, 150, 270):
        c.stab(S, (sx + 0.17 * math.cos(math.radians(w)), sy + 0.17 * math.sin(math.radians(w)), Z_BODEN), (sx + 0.09 * math.cos(math.radians(w)), sy + 0.09 * math.sin(math.radians(w)), Z_BODEN + 0.40), 0.04, "balken")
    c.stab(S, (sx - 0.2, sy - 0.03, Z_BODEN + 0.475), (sx + 0.24, sy + 0.04, Z_BODEN + 0.48), 0.055, "balken", kappen=True)   # Knueppel quer auf dem Schemel
    return c


def baue_hauswappen():
    """Wappen (gekauft, „Ansehen“): geschnitzter Schild in der Hausfarbe an der Gassenwand, mittig zwischen den beiden Fenstern
    des Obergeschosses, mit Rahmen, gekreuzten Staeben und Tragbalken."""
    c = Teil("Einrichtung_Hauswappen", BAENDER_INNEN, saat=87)
    g = 0.8
    zc = (OG_FENSTER[0] + OG_FENSTER[1]) / 2
    o = (0.0, JV, zc)
    eu, ev, n = (-1, 0, 0), (0, 0, 1), (0, 1, 0)
    prisma(c, "Innen", [(x * 1.2 * g, y * 1.14 * g) for x, y in SCHILD], o, eu, ev, n, 0.0, 0.05, "balken")
    prisma(c, "Hausfarbe", [(x * g, y * g) for x, y in SCHILD], o, eu, ev, n, 0.05, 0.085, "bohlen")
    for sx in (-1, 1):
        c.stab("Innen", (sx * 0.42, JV + 0.03, zc - 0.40), (-sx * 0.42, JV + 0.03, zc + 0.42), 0.035, "balken")
    c.kasten("Innen", (-0.45, JV, zc - 0.47), (0.45, JV + 0.1, zc - 0.40), "balken", ohne=("-y",), laengs="x")
    return c


# ═══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
#  Blender: Materialien, UV2, Verdeckung backen, Export
# ═══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════

def baue_massfigur():
    """Massfiguren von 1,75 m nur fuers Kontrollbild (nicht im Export): vor der Haustuer, innen neben der Tuer, vor der Leiter,
    auf der Galerie und sitzend auf der Bank (Sitzhoehe 0,44 m, Scheitel 1,33 m)."""
    f = Teil("Massfigur", BAENDER_INNEN, saat=99)
    def figur(x, y, z, sitzt=False, blick=(0, -1)):
        if sitzt:
            f.kasten("Massfigur", (x - 0.2, y - 0.16, z), (x + 0.2, y + 0.16, z + 0.60), "balken")          # Rumpf ab Sitzflaeche
            bx, by = blick
            f.kasten("Massfigur", (min(x, x + bx * 0.42) - 0.17 * abs(by), min(y, y + by * 0.42) - 0.17 * abs(bx), z - 0.14), (max(x, x + bx * 0.42) + 0.17 * abs(by), max(y, y + by * 0.42) + 0.17 * abs(bx), z), "balken")   # Oberschenkel
            f.dreh("Massfigur", (x, y, z + 0.63), [(0.0, 0.0), (0.1, 0.05), (0.11, 0.14), (0.08, 0.23), (0.0, 0.26)], "balken", seiten=8, deckel=False)
            return
        f.kasten("Massfigur", (x - 0.15, y - 0.1, z), (x + 0.15, y + 0.1, z + 0.88), "balken")
        f.kasten("Massfigur", (x - 0.22, y - 0.12, z + 0.88), (x + 0.22, y + 0.12, z + 1.46), "balken")
        f.dreh("Massfigur", (x, y, z + 1.49), [(0.0, 0.0), (0.1, 0.05), (0.11, 0.14), (0.08, 0.23), (0.0, 0.26)], "balken", seiten=8, deckel=False)
    tuer = next(t for t in FENSTER if t[3] == "tuer")
    xm = (tuer[1][0] + tuer[1][1]) / 2
    figur(xm, VORN - 0.75, 0.0)                         # auf der Gasse vor der Tuer
    figur(xm, IV + 0.55, Z_BODEN)                       # innen neben der Tuer
    figur(LEITER_X, GALERIE_AB - LEITER_LAUF - 0.42, Z_BODEN)   # vor der Leiter (Aufstieg aus dem freien Raum)
    figur(LEITER_X, GALERIE_AB + 0.3, Z_GALERIE)        # oben am Austritt der Leiter
    figur(BANK_X, TISCH[2] + 0.55, Z_BODEN + SITZ_HOEHE, sitzt=True, blick=(-1, 0))   # auf der Bank am Tisch
    figur(-IX + 0.40, 1.60, Z_BODEN)                    # vor der Tuer zum Hinterzimmer (unter der Galerie)
    figur(IX - 0.40, 1.60, Z_BODEN)                     # vor der Tuer zur Bibliothek
    return f


def stoff(name, blatt=None, farbe=(0.5, 0.5, 0.5), alpha=1.0, schere=False, rauheit=0.8):
    """Material fuer Kontrollbild und Export. Die Trim-Texturen haengen nur fuers Kontrollbild daran; die GLB bekommt keine Bilder
    (das Spiel setzt die Trim-Sheets beim Laden, Stadtansicht.Neubau.cs)."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*farbe, 1.0)
    bsdf.inputs["Roughness"].default_value = rauheit
    bsdf.inputs["Alpha"].default_value = alpha
    if alpha < 1.0: m.surface_render_method = "BLENDED"
    if blatt:
        bild = bpy.data.images.load(os.path.join(ZIEL_TEXTUR, f"{blatt}_albedo.png"), check_existing=True)
        tex = m.node_tree.nodes.new("ShaderNodeTexImage"); tex.image = bild; tex.name = "Trim"
        m.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
        if schere: m.node_tree.links.new(tex.outputs["Alpha"], bsdf.inputs["Alpha"])
    return m


def verschmelzen(obj):
    """Gleiche Ecken zusammenlegen (die Flaechen wurden einzeln gebaut): fuer zusammenhaengende UV2-Inseln."""
    import bmesh
    bm = bmesh.new(); bm.from_mesh(obj.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0005)
    bm.to_mesh(obj.data); bm.free()


def atlas_platz(gruppe, modell):
    """Platz eines Modells im AO-Atlas seiner Gruppe (ao_atlas.json): (Datei, Kante in Pixeln, Zellen je Seite, Spalte, Zeile).
    Alle Haeuser einer Gruppe teilen sich eine AO-Textur – so genuegt im Spiel ein Material je Gruppe (Style-Guide Abschnitt 4)."""
    import json
    daten = json.load(open(os.path.join(HIER, "ao_atlas.json"), encoding="utf-8"))[gruppe]
    nummer = daten["plaetze"][modell]
    n = daten["zellen"]
    return daten["datei"], daten["kante"], n, nummer % n, nummer // n


UEBERABTASTUNG = 4          # die Verdeckung wird in vierfacher Aufloesung gebacken und je 4 x 4 Bildpunkte gemittelt


def abdeckung(objekte, zelle):
    """Bildpunkte der Zelle, deren Mitte in einer UV2-Flaeche der Objekte liegt (UV2 noch 0..1 ueber der Zelle)."""
    import numpy as np
    maske = np.zeros((zelle, zelle), dtype=bool)
    for o in objekte:
        uv2 = o.data.uv_layers["UV2"]
        for p in o.data.polygons:
            pts = [uv2.data[i].uv * zelle for i in p.loop_indices]
            for k in range(1, len(pts) - 1):
                a, b, c = pts[0], pts[k], pts[k + 1]
                x0, x1 = max(int(min(a.x, b.x, c.x)) - 1, 0), min(int(max(a.x, b.x, c.x)) + 2, zelle)
                y0, y1 = max(int(min(a.y, b.y, c.y)) - 1, 0), min(int(max(a.y, b.y, c.y)) + 2, zelle)
                if x0 >= x1 or y0 >= y1: continue
                xx, yy = np.meshgrid(np.arange(x0, x1) + 0.5, np.arange(y0, y1) + 0.5)
                k1 = (b.x - a.x) * (yy - a.y) - (b.y - a.y) * (xx - a.x)
                k2 = (c.x - b.x) * (yy - b.y) - (c.y - b.y) * (xx - b.x)
                k3 = (a.x - c.x) * (yy - c.y) - (a.y - c.y) * (xx - c.x)
                drin = ((k1 >= 0) & (k2 >= 0) & (k3 >= 0)) | ((k1 <= 0) & (k2 <= 0) & (k3 <= 0))
                maske[y0:y1, x0:x1] |= drin
    return maske


def cycles_geraet():
    """Rechner fuer das Backen: CPU, oder die Grafikkarte, wenn die Umgebungsvariable REICHSGILDE_CYCLES sie nennt (CUDA oder OPTIX;
    NAS mit RTX 2000 Ada, 20.11.2026). Laesst sich die Karte nicht einschalten, bleibt es bei der CPU (mit Meldung)."""
    art = os.environ.get("REICHSGILDE_CYCLES", "").upper()
    if art not in ("CUDA", "OPTIX"): return "CPU"
    try:
        ein = bpy.context.preferences.addons["cycles"].preferences
        ein.compute_device_type = art
        ein.get_devices()
        karten = [g for g in ein.devices if g.type == art]
        for g in ein.devices: g.use = g.type == art
        if karten:
            print(f"BACKEN mit {art}: {', '.join(g.name for g in karten)}")
            return "GPU"
    except Exception as fehler:                                            # noqa: BLE001
        print(f"BACKEN {art} nicht verfuegbar ({fehler})")
    print("BACKEN mit der CPU")
    return "CPU"


def uv2_und_ao(gruppen, gruppe, modell, mit_ao=True):
    """UV2 (Smart UV Project, Inselrand 0,003; alle Objekte des Modells in einer Zelle des Atlas) und die Verdeckung dorthin backen (Cycles).
    `gruppen`: Liste aus (Objekte, Verdecker) – jede wird fuer sich gebacken (das Geruest soll das Haus nicht verschatten).
    UV2-Korrektur (Rueckmeldung des Nutzers 15.11.2026, wie das Steinhaus wohnhaus_mensch_s23.uv2_und_ao): mit dem Inselrand 0,02
    presste Smart UV Project bei den vielen Inseln ganze Mauerstuecke auf wenige Bildpunkte (UV2 entartet, Verdeckung schwarz);
    mit 0,003 bleiben rund 4 Bildpunkte zwischen den Inseln, die Dichte steigt auf das Sechs- bis Siebenfache. Weil der Rand
    schmaler ist als Blenders Randfuellung (6 Bildpunkte, sie fuellte beim Backen eines Objekts auch die Inseln der schon
    gebackenen Nachbarn), backt jede Gruppe in einem Zug ohne Randfuellung: die Bildpunkte ausserhalb aller Inseln
    fuellt danach `abdeckung` + Ausweiten aus den Nachbarn (6 Bildpunkte), geglaettet wird nur innerhalb der Inseln. Gebacken wird
    in vierfacher Aufloesung; gemittelt werden nur feine Bildpunkte, deren Mitte in einer Flaeche liegt – schmale Inseln (Leisten,
    Putzstreifen von wenigen Zentimetern, bis hinab zu einem Viertel Bildpunkt) bekamen sonst die Werte, die Cycles am Rand
    ausserhalb der Flaeche rechnet (schwarz).
    Der Rand von 3 Bildpunkten zur Nachbarzelle wird vor dem Backen in die UV2 gelegt (frueher danach: Bild und UV2 lagen bis zu
    3 Bildpunkte gegeneinander verschoben, schmale Flaechen lasen die Verdeckung der Nachbarinsel).
    Pruefung: uv2_pruefung.py (uv2_inseln, schwarze_flaechen)."""
    import numpy as np
    datei, kante, n, spalte, zeile = atlas_platz(gruppe, modell)
    zelle = kante // n
    objekte = [o for objs, _ in gruppen for o in objs]
    bpy.ops.object.select_all(action="DESELECT")
    for o in objekte:
        o.hide_set(False); o.hide_viewport = False
        verschmelzen(o)
        uv2 = o.data.uv_layers.new(name="UV2")
        o.data.uv_layers.active = uv2
        o.select_set(True)
    bpy.context.view_layer.objects.active = objekte[0]
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.003, area_weight=0.0, correct_aspect=True, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    # 3 Bildpunkte Rand zur Nachbarzelle – VOR dem Backen: frueher wurde die UV2 erst nach dem Backen gestaucht, das Bild aber nicht,
    # so lag jede Flaeche im Atlas bis zu 3 Bildpunkte neben ihrer gebackenen Verdeckung (schmale Flaechen lasen die Nachbarinsel)
    rand = 3.0 / zelle
    for o in objekte:
        for d in o.data.uv_layers["UV2"].data:
            d.uv = (rand + d.uv[0] * (1 - 2 * rand), rand + d.uv[1] * (1 - 2 * rand))
    bild = None
    if mit_ao:
        fein = zelle * UEBERABTASTUNG                      # gebacken wird feiner, dann gemittelt (schmale Inseln: Leisten, Bretterkanten)
        bild = bpy.data.images.new("AO-Zelle", fein, fein, alpha=False)
        bild.colorspace_settings.name = "Non-Color"
        bild.generated_color = (1, 1, 1, 1)
        szene = bpy.context.scene
        szene.render.engine = "CYCLES"
        szene.cycles.device = cycles_geraet()
        szene.cycles.samples = 96
        szene.render.bake.margin = 0                       # Randfuellung selbst (unten), sonst ueberschreibt sie Nachbarinseln
        szene.render.bake.use_clear = False
        if szene.world is None: szene.world = bpy.data.worlds.new("Welt")
        szene.world.light_settings.distance = 1.1          # nur Kontaktschatten (Dachueberstand, Balken, Moebel), kein dunkler Raum
        for objs, verdecker in gruppen:
            for o in bpy.data.objects:
                o.hide_render = o not in objs and o not in verdecker
            for o in objs:
                for m in o.data.materials:
                    knoten = m.node_tree.nodes
                    ziel = knoten.get("AO-Ziel") or knoten.new("ShaderNodeTexImage")
                    ziel.name = "AO-Ziel"; ziel.image = bild
                    knoten.active = ziel
            bpy.ops.object.select_all(action="DESELECT")              # die ganze Gruppe in einem Zug
            for o in objs: o.select_set(True)
            bpy.context.view_layer.objects.active = objs[0]
            bpy.ops.object.bake(type="AO", uv_layer="UV2")
        feld = np.empty(fein * fein * 4, dtype=np.float32); bild.pixels.foreach_get(feld)
        f_grau = feld.reshape(fein, fein, 4)[..., 0]
        # nur feine Bildpunkte, deren Mitte in einer Flaeche liegt: an den Raendern rechnet Cycles sonst ausserhalb der Flaeche
        # (in der Nachbarwand) und liefert Schwarz
        f_drin = abdeckung(objekte, fein)
        u = UEBERABTASTUNG
        zahl_f = f_drin.reshape(zelle, u, zelle, u).sum(axis=(1, 3))
        grau = (f_grau * f_drin).reshape(zelle, u, zelle, u).sum(axis=(1, 3)) / np.maximum(zahl_f, 1)
        drin = zahl_f > 0
        # weich zeichnen (nur Kontaktschatten), nur ueber Bildpunkte in den Inseln
        def nachbarn(feld_, maske_):
            summe, zahl = feld_ * maske_, maske_.astype(np.float32)
            for ax, s in ((0, 1), (0, -1), (1, 1), (1, -1)):
                summe = summe + np.roll(feld_ * maske_, s, ax); zahl = zahl + np.roll(maske_, s, ax)
            return summe, zahl
        summe, zahl = nachbarn(grau, drin)
        grau = np.where(drin, summe / np.maximum(zahl, 1), grau)
        # Rand: Bildpunkte ausserhalb der Inseln aus den Nachbarn fuellen (6 Bildpunkte weit, wie zuvor bake.margin)
        gefuellt = drin.copy()
        for _ in range(6):
            summe, zahl = nachbarn(grau, gefuellt)
            neu = ~gefuellt & (zahl > 0)
            grau = np.where(neu, summe / np.maximum(zahl, 1), grau); gefuellt |= neu
        grau = np.clip(np.where(gefuellt, grau, 1.0), 0, 1)
        # in den Atlas legen (vorhandene Zellen anderer Modelle bleiben)
        pfad = os.path.join(ZIEL_TEXTUR, datei)
        if os.path.exists(pfad):
            alt = bpy.data.images.load(pfad); alt.colorspace_settings.name = "Non-Color"
            ganz = np.empty(kante * kante * 4, dtype=np.float32); alt.pixels.foreach_get(ganz)
            ganz = ganz.reshape(kante, kante, 4).copy(); bpy.data.images.remove(alt)
        else:
            ganz = np.ones((kante, kante, 4), dtype=np.float32)
        ganz[zeile * zelle:(zeile + 1) * zelle, spalte * zelle:(spalte + 1) * zelle, :3] = grau[..., None]
        ganz[..., 3] = 1
        atlas = bpy.data.images.new("AO-Atlas", kante, kante, alpha=False)
        atlas.colorspace_settings.name = "Non-Color"
        atlas.pixels.foreach_set(ganz.ravel())
        atlas.filepath_raw = pfad; atlas.file_format = "PNG"; atlas.save()
        print("geschrieben", pfad, "Zelle", spalte, zeile)
    # UV2 in die Zelle des Atlas schieben (Bild und UV2 passen Bildpunkt fuer Bildpunkt aufeinander)
    for o in objekte:
        kanal = o.data.uv_layers["UV2"]
        for d in kanal.data:
            d.uv = ((spalte + d.uv[0]) / n, (zeile + d.uv[1]) / n)
        for m in o.data.materials:
            knoten = m.node_tree.nodes
            if knoten.get("AO-Ziel"): knoten.remove(knoten["AO-Ziel"])
            if knoten.get("Trim"): knoten.active = knoten["Trim"]
        o.data.uv_layers.active = o.data.uv_layers["UVMap"]
    for o in bpy.data.objects: o.hide_render = False


def anker(name, ort, blick=None, **extras):
    """Leerer Knoten. `blick`: Himmelsrichtung, in die eine Figur an diesem Platz schaut ("nord" = ins Haus hinein/nach hinten,
    "sued" = zur Gasse, "west" = zur linken Wand, "ost" = zur rechten) – als Drehung des Knotens (im Spiel schaut −Z dorthin).
    `extras` landen als glTF-extras am Knoten (z. B. haltung="sitzt")."""
    o = bpy.data.objects.new(name, None)
    o.location = ort
    if blick: o.rotation_euler = (0, 0, {"nord": 0.0, "west": math.pi / 2, "sued": math.pi, "ost": -math.pi / 2}[blick])
    for k, v in extras.items(): o[k] = v
    bpy.context.scene.collection.objects.link(o)
    return o


def exportiere(objekte, datei, bilder=False):
    """`bilder`: Farbtexturen mit einbetten (nur die Tripo-Moebel, Material „Moebel_Tripo_*“); sonst keine Bilder in der Datei – das Spiel
    setzt die Trim-Sheets beim Laden. Die Trim-Bilder der uebrigen Materialien werden dann nur fuer den Export abgehaengt."""
    bpy.ops.object.select_all(action="DESELECT")
    for o in objekte: o.select_set(True)
    os.makedirs(os.path.dirname(datei), exist_ok=True)
    abgehaengt = []
    if bilder:
        for o in objekte:
            for m in getattr(o.data, "materials", []) if o.type == "MESH" else []:
                if m is None or m.name.startswith("Moebel_Tripo") or not m.use_nodes: continue
                for k in m.node_tree.nodes:
                    if k.type == "TEX_IMAGE" and k.image is not None: abgehaengt.append((k, k.image)); k.image = None
    bpy.ops.export_scene.gltf(filepath=datei, export_format="GLB", use_selection=True, export_yup=True, export_apply=True,
                              export_texcoords=True, export_normals=True, export_vertex_color="ACTIVE", export_all_vertex_colors=False,
                              export_image_format="AUTO" if bilder else "NONE", export_materials="EXPORT", export_extras=True, export_cameras=False, export_lights=False)
    for k, bild in abgehaengt: k.image = bild
    print("geschrieben", datei, os.path.getsize(datei), "Bytes")


def kontrollbild(datei, auge, ziel, brennweite=35, verbergen=()):
    nur = [t for t in os.environ.get("REICHSGILDE_BILDER", "").split(",") if t]   # z. B. "aussen_vorn,aussen_rechts": nur diese Bilder
    if nur and not any(t in os.path.basename(datei) for t in nur): return
    szene = bpy.context.scene
    kam = bpy.data.objects.get("Kontrollkamera")
    if kam is None:
        kam = bpy.data.objects.new("Kontrollkamera", bpy.data.cameras.new("Kontrollkamera"))
        szene.collection.objects.link(kam)
        sonne = bpy.data.objects.new("Sonne", bpy.data.lights.new("Sonne", "SUN"))
        sonne.data.energy = 3.2; sonne.rotation_euler = (math.radians(52), 0, math.radians(-35))
        szene.collection.objects.link(sonne)
        szene.world.use_nodes = True
        szene.world.node_tree.nodes["Background"].inputs[0].default_value = (0.62, 0.66, 0.72, 1)
        szene.world.node_tree.nodes["Background"].inputs[1].default_value = 0.9
    kam.location = auge
    kam.rotation_euler = (Vector(ziel) - Vector(auge)).to_track_quat("-Z", "Y").to_euler()
    kam.data.lens = brennweite
    szene.camera = kam
    szene.render.engine = "CYCLES"; szene.cycles.device = cycles_geraet(); szene.cycles.samples = 24   # Grafikkarte nur mit REICHSGILDE_CYCLES
    szene.render.resolution_x, szene.render.resolution_y = 1280, 960
    szene.render.filepath = datei
    szene.render.image_settings.file_format = "JPEG"
    for o in bpy.data.objects: o.hide_render = o.name in verbergen
    bpy.ops.render.render(write_still=True)   # die Massfiguren (falls gebaut) sind in den Kontrollbildern zu sehen
    for o in bpy.data.objects: o.hide_render = False


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    opt = dict((a[2:].split("=", 1) + ["1"])[:2] for a in args if a.startswith("--"))
    global ZIEL_MODELL, ZIEL_TEXTUR
    if "ziel" in opt: ZIEL_MODELL = ZIEL_TEXTUR = opt["ziel"]       # --ziel=<Ordner>: Modell und Atlas dorthin (Proben ausserhalb des Repos)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if bpy.context.scene.world is None: bpy.context.scene.world = bpy.data.worlds.new("Welt")

    aussen_stoffe = {
        "Stroh": stoff("Stroh", "trim"), "Strohkante": stoff("Strohkante", "trim", schere=True), "Fachwerk": stoff("Fachwerk", "trim"),
        "Lehmputz": stoff("Lehmputz", "trim"), "Bruchstein": stoff("Bruchstein", "trim"),
        "Fenster": stoff("Fenster", farbe=(0.09, 0.11, 0.14), rauheit=0.2), "Bleinetz": stoff("Bleinetz", farbe=(0.1, 0.1, 0.11), alpha=0.5),
        "Hausfarbe": stoff("Hausfarbe", farbe=(0.55, 0.12, 0.10)), "Holz": stoff("Holz", farbe=(0.30, 0.22, 0.15)), "Eisen": stoff("Eisen", farbe=(0.12, 0.12, 0.13), rauheit=0.5),
    }
    innen_stoffe = {"Innen": stoff("Innen", "innen_trim"), "Innenglas": stoff("Innenglas", farbe=(0.55, 0.62, 0.6), alpha=0.16, rauheit=0.15),
                    "Hausfarbe": aussen_stoffe["Hausfarbe"]}
    huelle = [baue_haus(), baue_dach()]                                            # zaehlt zum Budget des Style-Guides
    scheiben = baue_scheiben()
    zusatz = [baue_wappen(), baue_leerstand(), baue_geruest()]                     # Besitz und Zustand, wie bei den bisherigen Haeusern
    wappen_frei_ruecken(zusatz[0], huelle + [scheiben])                             # Regel wappen_ort: 5 cm frei (Feinschliff 17.11.2026)
    fahne = fahne_verankern(baue_fahne(), huelle[1])
    tripo = None
    if TRIPO_MOEBEL:                                           # Tisch, Bank, Truhe, Kamin mit Kessel von Tripo (moebel_s1.py), Schemel und Sockel gebaut
        sys.path.insert(0, os.path.join(os.path.dirname(HIER), "moebel"))
        import moebel_s1 as MS
        dieses = sys.modules[__name__]
        raum = [baue_raum(), MS.baue_herd(dieses), baue_vorrat(zimmertuer_frei=True), MS.baue_tisch_rest(dieses), baue_schlafplatz(), baue_hausrat()]
        gegenstaende = [baue_familienbuch(), baue_bauplan(), baue_werkzeug(), baue_geldkassette()]
    else:
        raum = [baue_raum(), baue_herd(), baue_vorrat(zimmertuer_frei=True), baue_tisch(), baue_schlafplatz(), baue_hausrat()]
        gegenstaende = [baue_truhe(), baue_familienbuch(), baue_bauplan(), baue_werkzeug(), baue_geldkassette()]   # anklickbar: oeffnen je eine Tafel
    einrichtung = [baue_hausapotheke(), baue_hauswaechter(), baue_hauswappen()]
    zimmertueren, tuer_mitten = baue_zimmertueren()           # sichtbar, wenn das Haus den Raum hat
    einrichtung += zimmertueren
    glas_teil = baue_glas()
    zaehle = lambda teile: {t.name: t.dreiecke() for t in teile}
    print("DREIECKE aussen:", zaehle(huelle + [scheiben]), "Summe", sum(t.dreiecke() for t in huelle + [scheiben]))
    print("DREIECKE Zustand und Besitz:", zaehle(zusatz + [fahne]))
    print("DREIECKE innen:", zaehle(raum + [glas_teil]), "Summe", sum(t.dreiecke() for t in raum + [glas_teil]))
    print("DREIECKE Einrichtung:", zaehle(einrichtung))
    print("DREIECKE Gegenstaende:", zaehle(gegenstaende))
    o_huelle = [t.objekt(aussen_stoffe) for t in huelle]
    o_zusatz = [t.objekt(aussen_stoffe) for t in zusatz]
    o_scheiben = scheiben.objekt(aussen_stoffe, mit_farbe=False)
    o_fahne = fahne.objekt(aussen_stoffe, mit_farbe=False)
    o_raum = [t.objekt(innen_stoffe, mit_farbe=False) for t in raum]
    o_einrichtung = [t.objekt(innen_stoffe, mit_farbe=False) for t in einrichtung + gegenstaende]
    o_glas = glas_teil.objekt(innen_stoffe, mit_farbe=False)
    if TRIPO_MOEBEL:
        tripo = MS.tripo_objekte(opt.get("moebel-v2"))                       # --moebel-v2=voll|reduziert: acht weitere Moebel (M10)
        o_einrichtung.append(tripo["Gegenstand_Truhe"])                      # Gegenstand_Truhe: anklickbar wie zuvor
        o_raum += [v for k, v in tripo.items() if k != "Gegenstand_Truhe"]
        print("DREIECKE Tripo:", {k: sum(len(p.vertices) - 2 for p in v.data.polygons) for k, v in tripo.items()})
    for o in o_zusatz[1:]:                          # Leerstand und Geruest: Zustandsknoten, im Spiel nach Bedarf sichtbar
        o["zustand"] = True; o["sichtbar"] = False
    aussen = o_huelle + [o_scheiben] + o_zusatz + [o_fahne]
    o_mass = baue_massfigur().objekt({"Massfigur": stoff("Massfigur", farbe=(0.85, 0.35, 0.1))}, mit_farbe=False) if "bilder" in opt else None
    if o_mass: o_mass.hide_render = True
    innen = o_raum + o_einrichtung + [o_glas]

    # Boden nur fuers Backen und fuers Kontrollbild
    bpy.ops.mesh.primitive_plane_add(size=40, location=(0, 0, 0))
    boden = bpy.context.active_object; boden.name = "Kontrollboden"
    boden.data.materials.append(stoff("Kontrollboden", farbe=(0.33, 0.3, 0.24)))

    mit_ao = "ohne-ao" not in opt
    if "nur-innen" not in opt:                      # --nur-innen: Huelle und ihr AO-Atlas bleiben, wie sie sind
        uv2_und_ao([(o_huelle, [boden]), (o_zusatz, o_huelle + [boden])], "wohnhaus_mensch", NAME, mit_ao=mit_ao)
    uv2_und_ao([(o_raum, []), (o_einrichtung, o_raum)], "wohnhaus_mensch_innen", NAME, mit_ao=mit_ao and "innen-ao-aus" not in opt)   # --innen-ao-aus: Innenraum nicht neu backen. der Innen-Atlas und die _innen.glb bleiben unveraendert (Folge-Patch 0004: die _innen.glb wird dann nicht mehr geschrieben)

    tuer = next(f for f in FENSTER if f[3] == "tuer")
    x0, x1, y0, y1 = KAMIN
    anker_aussen = [
        anker("Anker_Tuer", ((tuer[1][0] + tuer[1][1]) / 2, VORN - 0.2, Z_BODEN + 0.02)),               # auf der Stufe, Blick ins Haus (+Y)
        anker("Anker_Schornstein", ((x0 + x1) / 2, (y0 + y1) / 2, Z_FIRST - 0.35 + 0.2)),
    ]
    anker_innen = [
        anker("Blick_Auge", (0.3, IH - 0.3, Z_BODEN + 1.60)),                                           # Augenhoehe einer Figur von 1,75 m, hinten unter der Galerie ...
        anker("Blick_Ziel", (0.3, IV, Z_BODEN + 1.50)),                                                # ... Blick zur Gassenwand: links der Herd, geradeaus die Haustuer, rechts Tisch und Leiter
        anker("Licht_Herd", MS.LICHT_HERD if TRIPO_MOEBEL else ((x0 + x1) / 2 - 0.25, (y0 + y1) / 2, 0.95)),
        anker("Licht_Raum", (-0.3, IH - 0.3, Z_OG - LICHT_UNTER_OG)),                                  # unter der Galerie, auf Hoehe (y) des Blickpunkts
        anker("Feuer_Herd", MS.FEUER if TRIPO_MOEBEL else ((x0 + x1) / 2 - 0.18, (y0 + y1) / 2, 0.53)),                               # Fuss der Flamme auf der Herdplatte
        anker("Tuer_Innen", ((tuer[1][0] + tuer[1][1]) / 2, IV, Z_BODEN + TUER_HOCH / 2)),              # Mitte der Haustuer auf der Innenwand (Klick: hinaus)
        # Plaetze der Familie (Stadtansicht.Neubau.cs; Vorbereitung fuer den Figuren-Baukasten): Lage = Fusspunkt am Boden,
        # Drehung = Blickrichtung, extras haltung (sitzt, ruehrt, spielt), rolle und bei Sitzenden die Sitzhoehe
        anker("Platz_Oberhaupt", (BANK_X, TISCH[2] + 0.52, Z_BODEN), "west", haltung="sitzt", rolle="oberhaupt", sitzhoehe=SITZ_HOEHE),
        anker("Platz_Partner", (1.3, y0 - 0.3 - 0.42, Z_BODEN), "nord", haltung="ruehrt", rolle="partner"),   # vor der offenen Stirnseite des Herds
        anker("Platz_Kind_1", (BANK_X, TISCH[2] + 0.90, Z_BODEN), "west", haltung="sitzt", rolle="kind", sitzhoehe=SITZ_HOEHE),
        anker("Platz_Kind_2", (SCHEMEL[0], SCHEMEL[1], Z_BODEN), "sued", haltung="sitzt", rolle="kind", sitzhoehe=SITZ_HOEHE),
        anker("Platz_Kind_3", (*(MS.HERDSCHEMEL if TRIPO_MOEBEL else HERDSCHEMEL), Z_BODEN), "ost", haltung="sitzt", rolle="kind", sitzhoehe=SITZ_HOEHE),
        anker("Platz_Kind_4", (0.2, 1.4, Z_BODEN), "nord", haltung="spielt", rolle="kind"),
    ]
    # Zimmertueren: Klickflaeche im Spiel aus Lage und extras (ziel = Raum, achse x: die Wand steht quer zur X-Achse)
    anker_innen += [anker(f"Tuer_Wohnstube_{raum}", tuple(m), ziel=raum, breite=RM.TUER_B, hoehe=RM.TUER_H, achse="x") for raum, m in tuer_mitten.items()]
    if "nur-innen" not in opt: exportiere(aussen + anker_aussen, os.path.join(ZIEL_MODELL, f"{NAME}.glb"))
    if "innen-ao-aus" not in opt: exportiere(innen + anker_innen, os.path.join(ZIEL_MODELL, f"{NAME}_innen.glb"), bilder=TRIPO_MOEBEL)   # --innen-ao-aus: Innen-GLB bleibt, wie es ist

    if "bilder" in opt:
        o = opt["bilder"]; os.makedirs(o, exist_ok=True)
        namen_innen = [x.name for x in innen]
        namen_innen += ["Leerstand", "Geruest"]
        fest = namen_innen + ["Leerstand", "Geruest"]
        kontrollbild(os.path.join(o, "blender_aussen_vorn.jpg"), (-7.5, -13.0, 7.5), (0.3, 0, 3.4), verbergen=fest)
        kontrollbild(os.path.join(o, "blender_aussen_tuer.jpg"), (3.2, -8.5, 2.2), (0.6, -2.6, 1.6), brennweite=40, verbergen=fest)
        lampe = bpy.data.objects.new("Kontrolllampe", bpy.data.lights.new("Kontrolllampe", "POINT"))
        lampe.data.energy = 260; lampe.location = (-0.3, -0.6, 2.3)
        bpy.context.scene.collection.objects.link(lampe)
        huelle_weg = ["Dach", "Scheiben", "Wappen", "Fahne", "Leerstand", "Geruest"]
        kontrollbild(os.path.join(o, "blender_innen_blick.jpg"), (0.0, IH - 0.3, Z_BODEN + 1.60), (0.45, IV, Z_BODEN + 1.50), brennweite=14, verbergen=huelle_weg)
        kontrollbild(os.path.join(o, "blender_innen_oben.jpg"), (1.2, -2.2, 6.4), (-0.4, 0.3, 1.0), brennweite=16, verbergen=huelle_weg)
        # Zimmertueren unter der Galerie (vom Standpunkt der Raumkamera nach links bzw. rechts gedreht)
        kontrollbild(os.path.join(o, "blender_innen_tuer_hinterzimmer.jpg"), (0.3, IH - 0.3, Z_BODEN + 1.60), (-IX, 1.2, Z_BODEN + 1.1), brennweite=16, verbergen=huelle_weg)
        kontrollbild(os.path.join(o, "blender_innen_tuer_bibliothek.jpg"), (0.3, IH - 0.3, Z_BODEN + 1.60), (IX, 1.2, Z_BODEN + 1.1), brennweite=16, verbergen=huelle_weg)


if __name__ == "__main__":
    FACHWERK_ECHT = True                              # eigener Einstieg der Menschen (Nutzer 21.11.2026)
    TRIPO_MOEBEL = True                               # Tripo-Moebel der Stube (Nutzer 08.12.2026)
    SCHLOT_TRIPO = (0.15 + 2.80 - 0.10, 1.22)          # Tripo-Kamin (Nutzer 09.12.2026): Schlot ab Kopf des Rauchfangs (moebel_s1.SCHLOT_Z, SCHLOT_X0)
    main()
