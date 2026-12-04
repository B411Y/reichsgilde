"""Bauteile der Halblinge fuer Stufe 4 und 5 - Erweiterung zu wohnhaus_s45_teile.py (die gemeinsame Datei bleibt unveraendert).

Was der Halbling anders macht (Blatt trim_s3_halbling): Das Hauptdach liegt im Band „stroh_franse“ (blauer Schiefer), das Band „stroh“ ist
oben Efeu, unten Kupfer (v 0,125 bis 0,1875): Kupfer und Gruenspan nur dort. Darum
  * dach_band(band)          stellt die Lagen von sattel_dach um (Standard stroh_franse; Scheune: planken = Holzschindeln),
  * rundkappe                Halbkuppel aus Werkstein auf den Stufenecken des Giebels (statt der Fialen der Menschen),
  * rundgiebel               Treppengiebel (Backstein) mit Rundkappen auf den Ecken und der Krone,
  * ochsenauge               rundes Giebelfenster: Werksteinring und Glasscheibe,
  * kupfer_vordach           Pultvordach aus Kupfer ueber dem Portal,
  * ladenpaar                Fensterlaeden (Hausfarbe) neben einem Fenster.
Alle Funktionen arbeiten an `Wand` und `netzbau.Teil` wie die gemeinsamen.
"""
import math

from mathutils import Vector

import wohnhaus_s45_teile as TL
from wohnhaus_s45_teile import Wand, WERK, ROH, STEIN, HOLZ, FIRST, EZ

KUPFER_V = (0.130, 0.185)           # Kupfer im Band „stroh“ des Blatts trim_s3_halbling (trimsheet_halbling.KUPFER_STUFE3)
DACHBAND = ["stroh_franse"]

_alt_dachlagen = TL._dachlagen


def _dachlagen(d, stoff, unten, oben, ys, saat, weg, lage=TL.LAGE_DACH, stufe=0.03, band=None):
    return _alt_dachlagen(d, stoff, unten, oben, ys, saat, weg, lage, stufe, DACHBAND[0])


TL._dachlagen = _dachlagen          # sattel_dach liest _dachlagen aus dem Namensraum der gemeinsamen Datei


def dach_band(band):
    DACHBAND[0] = band


def rundkappe(h, w, s, raus, z, r=0.15, band=WERK):
    """Halbkuppel (Radius r) auf einer Stufenecke bei s, aussen an der Wandflaeche (raus), Fuss in z."""
    p = w.P(s, z, raus - r)
    prof = [(r, 0.0), (0.92 * r, 0.38 * r), (0.70 * r, 0.72 * r), (0.38 * r, 0.93 * r), (0.0, r)]
    v0, v1, m = h.baender[band]
    h.dreh(STEIN, (p.x, p.y, z), prof, band, seiten=8, deckel=False, u_bereich=(0.0, 2 * math.pi * r / m), glatt=False)


def rundgiebel(h, w, sc, zt, stufen, hoehe, breiten, dicke, kappen=True, r_kappe=0.15, **kw):
    """Treppengiebel (TL.treppengiebel, ohne Fialen) mit Rundkappen aus Werkstein auf den Ecken der Stufen und auf der Krone."""
    ohne_fuss = kw.get("ohne_fuss_seite", (False, False))
    erg = TL.treppengiebel(h, w, sc, zt, stufen, hoehe, breiten, dicke, fialen=False, **kw)
    if kappen:
        deck = kw.get("deckplatte", 0.08)
        for k in range(stufen - 1):
            for sx in (-1, 1):
                if k == 0 and ohne_fuss[0 if sx < 0 else 1]: continue
                rundkappe(h, w, sc + sx * (breiten[k] - 0.02 - r_kappe * 0.4), 0.0, zt + (k + 1) * hoehe + deck, r_kappe)
        rundkappe(h, w, sc, 0.0, zt + stufen * hoehe + deck, r_kappe * 1.35)
    return erg


def ochsenauge(h, sch, w, sm, zm, r=0.28, ring=0.10, tief=0.05, n=12, band=WERK):
    """Rundes Giebelfenster ohne Loch in der Mauer: Werksteinring (Breite `ring`, `tief` vor der Wand) und dunkle Glasscheibe 1,5 cm vor der Wand."""
    innen = w.P(sm, zm, -2.0)
    pts = [(sm + r * math.cos(2 * math.pi * k / n), zm + r * math.sin(2 * math.pi * k / n)) for k in range(n)]
    sch.vieleck("Fenster", [w.P(a, c, 0.015) for a, c in pts], [(0.5 + 0.5 * math.cos(2 * math.pi * k / n), 0.5 + 0.5 * math.sin(2 * math.pi * k / n)) for k in range(n)],
                weg_von=innen)
    v0, v1, m = h.baender[band]
    ra = r + ring
    aussen = [(sm + ra * math.cos(2 * math.pi * k / n), zm + ra * math.sin(2 * math.pi * k / n)) for k in range(n)]
    for k in range(n):
        k2 = (k + 1) % n
        u = k * 0.21
        h.vieleck(STEIN, [w.P(*aussen[k], tief), w.P(*aussen[k2], tief), w.P(*pts[k2], tief), w.P(*pts[k], tief)],
                  [(u, v1), (u + 0.15, v1), (u + 0.15, v0 + 0.5 * (v1 - v0)), (u, v0 + 0.5 * (v1 - v0))], weg_von=innen)
        h.vieleck(STEIN, [w.P(*aussen[k], 0.0), w.P(*aussen[k2], 0.0), w.P(*aussen[k2], tief), w.P(*aussen[k], tief)],
                  [(u, v1), (u + 0.15, v1), (u + 0.15, v1 - 0.01), (u, v1 - 0.01)], weg_von=w.P(sm, zm, tief / 2))
        h.vieleck(STEIN, [w.P(*pts[k], 0.0), w.P(*pts[k2], 0.0), w.P(*pts[k2], tief), w.P(*pts[k], tief)],
                  [(u, v1), (u + 0.15, v1), (u + 0.15, v1 - 0.01), (u, v1 - 0.01)], zu=w.P(sm, zm, tief / 2))


def kupfer_vordach(d, w, sm, breite, tief, z_vorn, z_wand, stoff=FIRST):
    """Pultvordach aus Kupfer (zwei Seitendreiecke offen, Vorderkante z_vorn, an der Wand z_wand), Mitte sm: Dachflaeche, Untersicht (Bretter), Stirn.
    Liegt mit 5 cm Luft vor der Wand (keine deckungsgleichen Flaechen)."""
    k0, k1 = KUPFER_V
    s0, s1 = sm - breite / 2, sm + breite / 2
    a, b = w.P(s0, z_vorn, tief), w.P(s1, z_vorn, tief)
    c, e = w.P(s1, z_wand, 0.05), w.P(s0, z_wand, 0.05)
    weg = w.P(sm, z_vorn - 3.0, tief * 0.5)
    d.vieleck(stoff, [a, b, c, e], [(0, k0), (breite / 4, k0), (breite / 4, k1), (0, k1)], weg_von=weg)
    dick = 0.04
    a2, b2 = a - EZ * dick, b - EZ * dick
    c2, e2 = c - EZ * dick, e - EZ * dick
    v0p, v1p, _ = d.baender["planken"]
    d.vieleck(HOLZ, [a2, b2, c2, e2], [(0, v1p), (breite / 4, v1p), (breite / 4, v0p), (0, v0p)], weg_von=w.P(sm, z_vorn + 3.0, tief * 0.5))     # Untersicht zeigt nach unten
    d.vieleck(stoff, [a, a2, b2, b], [(0, k0), (breite / 4, k0), (breite / 4, k0 + 0.004), (0, k0 + 0.004)], weg_von=w.P(sm, z_vorn, -2.0))     # Stirn zeigt nach aussen
    for (p, p2, q, q2) in ((a, a2, e, e2), (b, b2, c, c2)):
        d.vieleck(stoff, [p, q, q2, p2], [(0, k0), (0.3, k0), (0.3, k0 + 0.004), (0, k0 + 0.004)], weg_von=w.P(sm, z_vorn, tief * 0.5))


def ladenpaar(h, w, s0, s1, z0, z1, breite=0.26, links=True, rechts=True, abstand=0.03, gewaende=0.13, farbe=(1.0, 1.0, 1.0, 1.0)):
    """Fensterlaeden (offen, flach neben dem Fenster an der Wand, Stoff Hausfarbe im Band farbholz) links und/oder rechts des Fensters s0..s1."""
    for ok, a, b in ((links, s0 - gewaende - abstand - breite, s0 - gewaende - abstand), (rechts, s1 + gewaende + abstand, s1 + gewaende + abstand + breite)):
        if not ok: continue
        TL.wkasten(h, w, a, b, 0.0, 0.03, z0 - 0.02, z1 + 0.02, "farbholz", stoff="Hausfarbe", laengs="z", farbe=farbe)
