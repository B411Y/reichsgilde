"""Bauteile fuer Wohnhaus Stufe 4 (Stadtpalais) und Stufe 5 (Stadthof) - volksuebergreifend, reines Netzwerk-Handwerk auf `netzbau.Teil`.


Alle Bauteile arbeiten an einer `Wand` (Ursprung, Richtung, Breite, Normale nach aussen) und kennen weder Masse noch Volk: wer ein Haus
baut (wohnhaus_<volk>_s45.py), legt Waende an und ruft die Teile mit Mass und Band. Koordinaten wie bei allen Bauskripten: X rechts,
Y nach hinten (Gasse bei -Y), Z oben; UV auf den Baendern des Trim-Sheets (trimsheet.BAENDER_AUSSEN), keine neuen Stoffe:
Stoffnamen sind schon die endgueltigen der Huelle (Haustein, Fachwerk, Schiefer, Firstblech) - Bruchstein/Dachziegel der Stufe 3
entfallen als Zwischenschritt.

Was drin ist (Aufruf siehe LIESMICH.md):
  Wand, wkasten            Wandpunkte und Kaesten an der Wand (Rueckseite zur Wand entfaellt von selbst)
  steinwand                Mauer in Quaderlagen mit Oeffnungen (nur die Lagen mit Loch werden zerteilt: wenig Dreiecke)
  fenster_gewaende         Werksteingewaende um ein Fenster oder ein Fensterpaar (Mittelsaeule), Kreuzstock aus Stein
  portal_rundbogen         Rundbogenportal mit Gewaende, Tuerblatt, Stufen
  treppengiebel            Treppengiebel aus Haustein: Stufen, Abdeckplatten, Fialen, Fenster, Rueckseite
  fiale                    Fiale (Schaft und Pyramidenhelm)
  sattel_dach              Satteldach (Schiefer in Lagen) mit Ortgang, Firstblech, Traufbrettern, Sparrenkoepfen
  kehle                    Kehlblech zwischen zwei Daechern
  pyramidendach, kegeldach Walm auf rechteckigem Grundriss bzw. Kegel ueber dem Achteck
  utlucht                  Utlucht (Koelner Erker) auf Konsolen mit Pyramidendach
  turm_achteck             Treppenturm: Achteck aus Haustein in Lagen mit Gesims und Kegeldach
  schlot                   Schornstein aus Haustein
  mauer                    Mauer mit Pfeilern und Abdeckplatten
  brunnen                  Brunnen mit Steinkranz, Pfosten, Querbalken
"""
import math

import bpy                                                       # noqa: F401  (nur damit der Import ausserhalb von Blender sofort scheitert)
from mathutils import Vector

EZ = Vector((0, 0, 1))
STEIN, HOLZ, SCHIEFER, FIRST = "Haustein", "Fachwerk", "Schiefer", "Firstblech"
WERK, ROH = "putz", "bruchstein"          # Baender: Werkstein-Quader (0,45 m je Lage) und Bruchstein (Sockel, Mauern)
WERK_LAGE = 0.45
RUECKSEITE = {(0, -1): "+y", (0, 1): "-y", (1, 0): "-x", (-1, 0): "+x"}      # Seite des Kastens, die an der Wand liegt


class Wand:
    """Senkrechte Wandlinie: `o` Ursprung (x, y), `e` Richtung der Breite (Einheitsvektor entlang einer Achse), `n` Normale nach aussen."""

    def __init__(self, o, e, breite, n, tiefe=0.22):
        self.o, self.e, self.n = (float(o[0]), float(o[1])), (int(e[0]), int(e[1])), (int(n[0]), int(n[1]))
        self.breite, self.tiefe = breite, tiefe

    def P(self, s, z, raus=0.0):
        return Vector((self.o[0] + self.e[0] * s + self.n[0] * raus, self.o[1] + self.e[1] * s + self.n[1] * raus, z))

    @property
    def nv(self):
        return Vector((self.n[0], self.n[1], 0.0))

    @property
    def ev(self):
        return Vector((self.e[0], self.e[1], 0.0))

    @property
    def laengs(self):
        return "x" if self.e[0] else "y"

    def innen(self, z=1.0, tief=3.0):
        return self.P(self.breite / 2, z, -tief)

    def teil(self, s0, s1, raus=0.0, tiefe=None):
        """Ausschnitt dieser Wand von s0 bis s1, um `raus` nach aussen gerueckt (gleiche Richtung und Normale)."""
        p = self.P(s0, 0.0, raus)
        return Wand((p.x, p.y), self.e, s1 - s0, self.n, self.tiefe if tiefe is None else tiefe)

    def seite(self, s, raus, links):
        """Seitenwand senkrecht zu dieser, bei s, laeuft von der Wandflaeche (raus 0) nach aussen bis `raus`; Normale nach links/rechts."""
        p = self.P(s, 0.0, 0.0)
        e = self.n
        n = (-self.e[0], -self.e[1]) if links else (self.e[0], self.e[1])
        return Wand((p.x, p.y), e, raus, n, self.tiefe)


def wkasten(h, w, s0, s1, r0, r1, z0, z1, band, stoff=STEIN, **kw):
    """Kasten an der Wand: von s0 bis s1 entlang, von r0 bis r1 nach aussen. Liegt er mit r0 = 0 an der Wand, entfaellt die Rueckseite."""
    a, b = w.P(s0, z0, r0), w.P(s1, z1, r1)
    ohne = list(kw.pop("ohne", ()))
    if abs(r0) < 1e-9 and r1 > 0 and not kw.pop("mit_ruecken", False):
        ohne.append(RUECKSEITE[w.n])
    kw.setdefault("laengs", None)
    if kw["laengs"] is None: kw.pop("laengs")
    h.kasten(stoff, (min(a.x, b.x), min(a.y, b.y), min(a.z, b.z)), (max(a.x, b.x), max(a.y, b.y), max(a.z, b.z)), band, ohne=tuple(ohne), **kw)


def steinwand(h, w, z0, z1, oeff, band=WERK, kurs=WERK_LAGE, stoff=STEIN, laibung=True, laibung_band=None, u_start=0.0, mitte=None):
    """Mauer in Lagen von `kurs` Metern (jede Lage fuellt das Band, keine Streckung) mit den Oeffnungen `oeff` = [(s0, s1, za, zb), ...].
    Nur Lagen, die ein Loch schneiden, werden zerteilt - alle anderen sind ein Vieleck. Die Laibung (4 Flaechen, Tiefe w.tiefe) liegt
    in der Wand."""
    v0, v1, bm = h.baender[band]
    kurs = kurs or (v1 - v0) * bm
    mitte = Vector(mitte) if mitte is not None else w.innen(0.5 * (z0 + z1))
    z = z0
    while z < z1 - 1e-4:
        zn = min(z + kurs, z1)
        hs = [(a, b, max(c, z), min(d, zn)) for a, b, c, d in oeff if d > z + 1e-4 and c < zn - 1e-4]
        ss = sorted({0.0, w.breite} | {x for a, b, _c, _d in hs for x in (a, b)})
        zs = sorted({z, zn} | {t for _a, _b, c, d in hs for t in (c, d)})
        u_o = w.P(-((z * 3.7 + u_start) % 1.0) * 1.0, 0.0)
        for i in range(len(ss) - 1):
            for j in range(len(zs) - 1):
                sm, zm = (ss[i] + ss[i + 1]) / 2, (zs[j] + zs[j + 1]) / 2
                if any(a < sm < b and c < zm < d for a, b, c, d in hs): continue
                pts = [w.P(ss[i], zs[j]), w.P(ss[i + 1], zs[j]), w.P(ss[i + 1], zs[j + 1]), w.P(ss[i], zs[j + 1])]
                h.welt(stoff, pts, band, u_o, w.ev, z, kurs, weg_von=mitte)
        z = zn
    if laibung:
        lb = laibung_band or band
        for s0, s1, za, zb in oeff:
            if za < z0 - 1e-6 or zb > z1 + 1e-6: continue
            m = w.P((s0 + s1) / 2, (za + zb) / 2, -w.tiefe / 2)
            for p, r, l in ((w.P(s0, za), w.ev, s1 - s0), (w.P(s0, zb), w.ev, s1 - s0), (w.P(s0, za), EZ, zb - za), (w.P(s1, za), EZ, zb - za)):
                h.rechteck(stoff, p, r, -w.nv, l, w.tiefe, lb, zu=m, anteil=(0.0, 0.6))


def bodenplatte(h, ecken, band=ROH, stoff=STEIN, z=0.03, saat=0.0):
    """Waagerechte Flaeche (Hof, Vorplatz) aus einem Rechteck (x0, y0, x1, y1) auf dem Band."""
    x0, y0, x1, y1 = ecken
    v0, v1, m = h.baender[band]
    h.vieleck(stoff, [(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)],
              [(saat, v1), (saat + (x1 - x0) / m, v1), (saat + (x1 - x0) / m, v1 - (v1 - v0) * 0.9), (saat, v1 - (v1 - v0) * 0.9)], zu=(x0, y0, z + 9))


# ── Fenster ────────────────────────────────────────────────────────────────────────────────────────────────────────

def kreuzstock(h, w, s0, s1, z0, z1, band=WERK):
    """Steinerner Kreuzstock in der Mitte der Wand (innen und aussen dasselbe Holz bzw. derselbe Stein)."""
    P = lambda s, z: w.P(s, z, -w.tiefe / 2)
    sm, zm = (s0 + s1) / 2, (z0 + z1) / 2
    h.stab(STEIN, P(sm, z0 + 0.04), P(sm, z1 - 0.04), 0.055, band, breite=0.045, oben=w.nv)
    h.stab(STEIN, P(s0 + 0.04, zm), P(s1 - 0.04, zm), 0.06, band, breite=0.045, oben=w.nv)


def fenster_gewaende(h, w, spannen, z0, z1, band=WERK, saeule=True, sohlbank=True):
    """Werksteingewaende um ein Fenster oder ein Fensterpaar (`spannen`: [(s0, s1), ...] nebeneinander, gleiche Hoehe z0..z1): zwei Pfosten
    aussen, bei einem Paar ein Mittelpfosten mit Steinsaeule (Basis, achteckiger Schaft, Kapitell), Sohlbank und Sturz. Alles liegt
    an der Oeffnung an und steht hoechstens 8 cm vor."""
    links, rechts = spannen[0][0], spannen[-1][1]
    for a, b in ((links - 0.13, links), (rechts, rechts + 0.13)):
        wkasten(h, w, a, b, 0.0, 0.05, z0 - 0.02, z1 + 0.02, band, ohne=("-z", "+z"), laengs="z")
    for i in range(len(spannen) - 1):
        a_, b_ = spannen[i][1] - 0.04, spannen[i + 1][0] + 0.04
        wkasten(h, w, a_, b_, 0.0, 0.03, z0 - 0.005, z1 + 0.005, band, laengs="z")
        if not saeule: continue
        sm = (a_ + b_) / 2
        for za, zb, br in ((z0 - 0.005, z0 + 0.10, 0.11), (z1 - 0.13, z1 + 0.005, 0.12)):
            wkasten(h, w, sm - br, sm + br, 0.03, 0.16, za, zb, band, laengs="z")
        h.dreh(STEIN, w.P(sm, z0 + 0.10, 0.095), [(0.055, 0.0), (0.05, (z1 - 0.13) - (z0 + 0.10))], band, seiten=8, deckel=False)
    if sohlbank:
        wkasten(h, w, links - 0.17, rechts + 0.17, 0.0, 0.08, z0 - 0.11, z0 - 0.005, band, laengs=w.laengs)
    wkasten(h, w, links - 0.17, rechts + 0.17, 0.0, 0.06, z1 + 0.005, z1 + 0.17, band, laengs=w.laengs)


class Fenster:
    """Ein Fenster der Huelle: Wand, Spannen (ein Licht oder ein Paar), Hoehe, Kennzeichen. Sammelt, was Scheiben und Leerstand brauchen."""

    def __init__(self, w, spannen, z0, z1, art="fenster", tief=None, ohne_gewaende=False, ohne_kreuz=False):
        self.w, self.spannen, self.z0, self.z1, self.art = w, spannen, z0, z1, art
        self.tief = w.tiefe / 2 if tief is None else tief
        self.ohne_gewaende, self.ohne_kreuz = ohne_gewaende, ohne_kreuz

    def loecher(self):
        return [(a, b, self.z0, self.z1) for a, b in self.spannen]


def fenster_paar(mitte, licht=0.74, pfeiler=0.17, anzahl=2):
    """Spannen eines Fensterpaars (oder Einzellichts bei anzahl = 1) um die Wandkoordinate `mitte`."""
    gesamt = anzahl * licht + (anzahl - 1) * pfeiler
    s = mitte - gesamt / 2
    return [(s + k * (licht + pfeiler), s + k * (licht + pfeiler) + licht) for k in range(anzahl)]


def fenster_bauen(h, f, band=WERK):
    """Gewaende und Kreuzstoecke eines Fensters (die Oeffnung selbst steckt in der Mauer, siehe steinwand)."""
    if not f.ohne_gewaende:
        fenster_gewaende(h, f.w, f.spannen, f.z0, f.z1, band, saeule=len(f.spannen) > 1)
    if not f.ohne_kreuz:
        for a, b in f.spannen:
            kreuzstock(h, f.w, a, b, f.z0, f.z1, band)


def scheiben_bauen(s, fenster):
    """Glas (Fenster) und Bleinetz fuer alle Lichter: Flaechen in der halben Wandtiefe (bzw. f.tief)."""
    for f in fenster:
        if f.art not in ("fenster", "erker"): continue
        for a, b in f.spannen:
            pts = [f.w.P(a, f.z0, -f.tief), f.w.P(b, f.z0, -f.tief), f.w.P(b, f.z1, -f.tief), f.w.P(a, f.z1, -f.tief)]
            s.vieleck("Fenster", pts, [(0, 1), (b - a, 1), (b - a, 1 - (f.z1 - f.z0)), (0, 1 - (f.z1 - f.z0))], weg_von=f.w.innen())
            pts2 = [p + f.w.nv * 0.006 for p in pts]
            s.vieleck("Bleinetz", pts2, [(0, 1), (b - a, 1), (b - a, 1 - (f.z1 - f.z0)), (0, 1 - (f.z1 - f.z0))], weg_von=f.w.innen())


# ── Bogen, Portal ───────────────────────────────────────────────────────────────────────────────────────────────────

def halbkreis(xm, zs, r, n):
    """Punkte des Halbkreises vom linken Kaempfer (xm - r, zs) ueber den Scheitel zum rechten Kaempfer."""
    return [(xm - r * math.cos(math.pi * k / n), zs + r * math.sin(math.pi * k / n)) for k in range(n + 1)]


def _uvband(h, band, mult=1.0):
    v0, v1, m = h.baender[band]
    return lambda x, z: (x / m, v0 + (v1 - v0) * (0.2 + 0.6 * ((z * 1.7) % 1)))


def bogen_ring(h, w, xm, z_kaempfer, r_aussen, breite_ring, tiefe, band=WERK, seiten=8, pfeiler=0.0, boden=0.0):
    """Rundbogen als Relief an der Wand: Ring (Halbkreis, aussen r_aussen, Ringbreite breite_ring), auf Wunsch darunter zwei Pfeiler bis zum
    Boden (pfeiler > 0: Hoehe unter dem Kaempfer). Vorderflaeche in `tiefe`, Seitenflaechen aussen und innen."""
    uv = _uvband(h, band)
    ri = r_aussen - breite_ring
    aussen = halbkreis(xm, z_kaempfer, r_aussen, seiten)
    innen = halbkreis(xm, z_kaempfer, ri, seiten)
    P = lambda s, z, r_: w.P(s, z, r_)
    hinten = P(xm, z_kaempfer, -1.0)
    for k in range(seiten):
        q = [aussen[k], aussen[k + 1], innen[k + 1], innen[k]]
        h.vieleck(STEIN, [P(a, b, tiefe) for a, b in q], [uv(a, b) for a, b in q], weg_von=hinten)
        for (a0, b0), (a1, b1), nach in ((aussen[k], aussen[k + 1], 1), (innen[k + 1], innen[k], -1)):
            pts = [P(a0, b0, 0.0), P(a1, b1, 0.0), P(a1, b1, tiefe), P(a0, b0, tiefe)]
            mt = P((a0 + a1) / 2 - nach * (a0 + a1 - 2 * xm) * 0.1, (b0 + b1) / 2 - nach * ((b0 + b1) / 2 - z_kaempfer) * 0.1, tiefe / 2)
            h.vieleck(STEIN, pts, [(0, h.baender[band][0]), (0.1, h.baender[band][0]), (0.1, h.baender[band][0] + 0.02), (0, h.baender[band][0] + 0.02)], weg_von=mt)
    if pfeiler > 0:
        z0 = z_kaempfer - pfeiler
        for x0, x1 in ((xm - r_aussen, xm - ri), (xm + ri, xm + r_aussen)):
            wkasten(h, w, x0, x1, 0.0, tiefe, z0, z_kaempfer, band, ohne=("-z",), laengs="z")


def portal_rundbogen(h, w, sm, licht, z_boden, z_kaempfer, band=WERK, stufen=3, ring=0.20, tiefe_ring=0.09, tuer_band="planken", stufe_band=ROH, mit_tuer=True):
    """Rundbogenportal an der Wand `w` bei sm: lichte Breite `licht`, Boden z_boden, Kaempfer z_kaempfer (Scheitel +licht/2).
    Liefert die Oeffnung (s0, s1, z0, z1), die in die Mauer geschnitten werden muss (bis zum Scheitel); die Zwickel zwischen Bogen und
    Rechteck, das Gewaende (Ring mit Pfeilern), die Laibung des Bogens, das Tuerblatt (Bretter, Eisenbaender) und die Stufen baut diese
    Funktion."""
    r = licht / 2
    s0, s1 = sm - r, sm + r
    z_top = z_kaempfer + r
    bogen = halbkreis(sm, z_kaempfer, r, 8)
    uvb = _uvband(h, band)
    innen = w.innen(z_kaempfer)
    # Zwickel in der Mauerflaeche (Faecher von der oberen Ecke)
    for ecke, kurve in (((s0, z_top), bogen[:5]), ((s1, z_top), bogen[4:][::-1])):
        pts2 = [ecke] + (kurve if ecke[0] == s0 else kurve)
        for (a, c), (a2, c2) in zip(pts2[1:-1], pts2[2:]):
            h.vieleck(STEIN, [w.P(*ecke, 0.0), w.P(a, c, 0.0), w.P(a2, c2, 0.0)], [uvb(*ecke), uvb(a, c), uvb(a2, c2)], weg_von=innen)
    # Laibung des Bogens und der Pfosten (Tiefe der Wand)
    for (a0, c0), (a1, c1) in zip(bogen[:-1], bogen[1:]):
        pts = [w.P(a0, c0, 0.0), w.P(a1, c1, 0.0), w.P(a1, c1, -w.tiefe), w.P(a0, c0, -w.tiefe)]
        h.vieleck(STEIN, pts, [uvb(a0, c0), uvb(a1, c1), uvb(a1, c1 + 0.03), uvb(a0, c0 + 0.03)], weg_von=w.P(sm, z_boden + 0.5, -w.tiefe / 2))
    for s_, nach in ((s0, 1), (s1, -1)):
        pts = [w.P(s_, z_boden, 0.0), w.P(s_, z_kaempfer, 0.0), w.P(s_, z_kaempfer, -w.tiefe), w.P(s_, z_boden, -w.tiefe)]
        h.vieleck(STEIN, pts, [uvb(0, 0), uvb(0, 0.2), uvb(0.3, 0.2), uvb(0.3, 0)], zu=w.P(sm, (z_boden + z_kaempfer) / 2, -w.tiefe / 2))
    # Gewaende: Ring mit Pfeilern bis zum Boden
    bogen_ring(h, w, sm, z_kaempfer, r + ring, ring, tiefe_ring, band, seiten=8, pfeiler=z_kaempfer - z_boden + 0.02)
    # Schlussstein
    wkasten(h, w, sm - 0.10, sm + 0.10, 0.0, tiefe_ring + 0.03, z_kaempfer + r + 0.01, z_kaempfer + r + ring + 0.14, band, laengs="z")
    if not mit_tuer:
        return (s0, s1, z_boden, z_top)
    # Tuerblatt: Rechteck plus Halbkreis, Bretter senkrecht, zwei Eisenbaender
    tief = 0.12
    v0, v1, mm = h.baender[tuer_band]
    fach = max(3, int(round(licht / 0.24)))
    for i in range(fach):
        a, b = s0 + i * licht / fach, s0 + (i + 1) * licht / fach
        top = lambda x: z_kaempfer + math.sqrt(max(r * r - (x - sm) ** 2, 0.0))
        pts = [w.P(a, z_boden, -tief), w.P(b, z_boden, -tief), w.P(b, top(b), -tief), w.P(a, top(a), -tief)]
        u = (i * 0.29) % 1
        h.vieleck(HOLZ, pts, [(u, v1), (u, v0), (u + (top(a) - z_boden) / mm, v0), (u + (top(b) - z_boden) / mm, v1)][:4], zu=w.P(sm, z_boden + 1, 1.0))
    ei = h.baender["eisen"]
    for z in (z_boden + 0.45, z_kaempfer + 0.15):
        h.rechteck(STEIN, w.P(s0 + 0.03, z - 0.04, -tief + 0.012), w.ev, EZ, licht - 0.06, 0.08, "eisen", zu=w.P(sm, z, 1.0))
    h.rechteck(STEIN, w.P(s1 - 0.28, z_boden + 0.95, -tief + 0.012), w.ev, EZ, 0.14, 0.15, "eisen", zu=w.P(sm, z_boden + 1, 1.0))
    # Stufen vor dem Portal
    for k in range(stufen):       # k = 0 oberste Stufe (schmal, nah), die unterste ragt am weitesten vor
        wkasten(h, w, s0 - 0.25 - 0.08 * k, s1 + 0.25 + 0.08 * k, 0.0, 0.30 * (k + 1), z_boden * (stufen - k - 1) / stufen, z_boden * (stufen - k) / stufen, stufe_band, ohne=("-z",), laengs=w.laengs)
    return (s0, s1, z_boden, z_top)


def tunnel(h, w, sm, licht, z_boden, z_kaempfer, laenge, band=WERK, boden_band=ROH):
    """Durchfahrt hinter einem Rundbogenportal (mit_tuer=False): Pfostenwaende, Tonnengewoelbe und Boden von der Wandflaeche (raus 0) `laenge` nach
    innen. Die Waende werden in Lagen gemauert (keine Streckung)."""
    r = licht / 2
    v0, v1, m = h.baender[band]
    mitte = w.P(sm, z_boden + 1.0, -laenge / 2)
    kurs = (v1 - v0) * m
    z = z_boden
    for s_ in (sm - r, sm + r):
        z = z_boden
        while z < z_kaempfer - 1e-4:
            zn = min(z + WERK_LAGE, z_kaempfer)
            pts = [w.P(s_, z, -w.tiefe), w.P(s_, z, -laenge), w.P(s_, zn, -laenge), w.P(s_, zn, -w.tiefe)]
            u = (z * 3.1) % 1
            h.vieleck(STEIN, pts, [(u, v1), (u + (laenge - w.tiefe) / m, v1), (u + (laenge - w.tiefe) / m, v0), (u, v0)], zu=mitte)
            z = zn
    bogen = halbkreis(sm, z_kaempfer, r, 8)
    for k, ((a0, c0), (a1, c1)) in enumerate(zip(bogen[:-1], bogen[1:])):
        pts = [w.P(a0, c0, -w.tiefe), w.P(a0, c0, -laenge), w.P(a1, c1, -laenge), w.P(a1, c1, -w.tiefe)]
        u = (k * 0.17) % 1
        h.vieleck(STEIN, pts, [(u, v1 - 0.1 * (v1 - v0)), (u + (laenge - w.tiefe) / m, v1 - 0.1 * (v1 - v0)), (u + (laenge - w.tiefe) / m, v0 + 0.1 * (v1 - v0)), (u, v0 + 0.1 * (v1 - v0))], zu=mitte)
    b0, b1, bm = h.baender[boden_band]
    pts = [w.P(sm - r, z_boden, -w.tiefe), w.P(sm + r, z_boden, -w.tiefe), w.P(sm + r, z_boden, -laenge), w.P(sm - r, z_boden, -laenge)]
    h.vieleck(STEIN, pts, [(0, b1), (2 * r / bm, b1), (2 * r / bm, b0), (0, b0)], zu=w.P(sm, z_boden + 5, -laenge / 2))


def holzwand(h, w, z0, z1, oeff=(), achsen=None, kurs=None, band="planken"):
    """Bretterwand mit sichtbarem Fachwerkrahmen (Schwelle, Rahm, Staender im Raster `achsen`, Stoff Fachwerk): fuer Stall und Schuppen."""
    v0, v1, m = h.baender[band]
    steinwand(h, w, z0, z1, list(oeff), band=band, kurs=kurs or (v1 - v0) * m, stoff=HOLZ, laibung=False)
    n3 = w.nv
    h.brett(HOLZ, w.P(-0.04, z0 + 0.10), w.P(w.breite + 0.04, z0 + 0.10), 0.20, n3, "balken_c", tiefe=0.07)
    h.brett(HOLZ, w.P(-0.04, z1 - 0.09), w.P(w.breite + 0.04, z1 - 0.09), 0.18, n3, "balken_b", tiefe=0.06)
    for s_ in (achsen or [0.08, w.breite - 0.08]):
        h.brett(HOLZ, w.P(s_, z0 + 0.20), w.P(s_, z1 - 0.18), 0.16, n3, "balken_a", laengs="v", tiefe=0.06)


# ── Giebel ──────────────────────────────────────────────────────────────────────────────────────────────────────────

def fiale(h, w, s, raus, z, hoch=0.32, helm=0.36, b=0.13, tief=None, band=WERK):
    """Fiale auf der Deckplatte bei s: Schaft (Kasten) und Pyramidenhelm; `raus` ist die aussere Kante des Schafts an der Wandflaeche."""
    tief = tief or b
    a0, a1 = w.P(s - b / 2, z, raus), w.P(s + b / 2, z + hoch, raus - tief)
    mn, mx = (min(a0.x, a1.x), min(a0.y, a1.y), z), (max(a0.x, a1.x), max(a0.y, a1.y), z + hoch)
    h.kasten(STEIN, mn, mx, band, ohne=("-z",), laengs="z")
    cx, cy = (mn[0] + mx[0]) / 2, (mn[1] + mx[1]) / 2
    sp = Vector((cx, cy, z + hoch + helm))
    ec = [Vector((mn[0] - 0.02, mn[1] - 0.02, z + hoch)), Vector((mx[0] + 0.02, mn[1] - 0.02, z + hoch)),
          Vector((mx[0] + 0.02, mx[1] + 0.02, z + hoch)), Vector((mn[0] - 0.02, mx[1] + 0.02, z + hoch))]
    v0, v1, _m = h.baender[band]
    mt = Vector((cx, cy, z + hoch + 0.05))
    for i in range(4):
        h.vieleck(STEIN, [ec[i], ec[(i + 1) % 4], sp], [(0, v1), (0.2, v1), (0.1, v0)], weg_von=mt)


def treppengiebel(h, w, sc, zt, stufen, hoehe, breiten, dicke, kurs_je_stufe=2, band=WERK, fenster=None, fialen=True, rueck=True,
                  deckplatte=0.08, fiale_hoch=0.32, fiale_helm=0.36, innen_ecke=(False, False), ohne_fuss_seite=(False, False)):
    """Treppengiebel aus Haustein: vor der Wand `w` (Wandflaeche = Aussenseite des Giebels, Mauer geht `dicke` nach innen), Mitte bei sc.
    `breiten[k]` halbe Breite der Stufe k, `hoehe` Stufenhoehe; jede Stufe aus `kurs_je_stufe` Lagen (Band-Hoehe gestaucht, damit die
    Fugen mit den Schultern fluchten). `fenster` = Liste von Loechern (s0, s1, z0, z1) in der Mauer (mit Laibung und Gewaende; Scheiben macht der Aufrufer). `ohne_fuss_seite` laesst bei der untersten Stufe die Seitenflaeche links/rechts weg (dort
    stoesst ein zweiter Giebel an). Bei `innen_ecke` traegt der Nachbargiebel die gemeinsame Fiale."""
    gl = []
    for k in range(stufen):
        za, zb = zt + k * hoehe, zt + (k + 1) * hoehe
        wk = breiten[k]
        sw = w.teil(sc - wk, sc + wk, 0.0, tiefe=dicke)                      # Wand der Stufe (Wandkoordinaten ab links)
        lo = []
        for a0, a1, c0, c1 in (fenster or []):
            if c1 > za and c0 < zb: lo.append((a0 - (sc - wk), a1 - (sc - wk), c0, c1))
        steinwand(h, sw, za, zb, lo, band=band, kurs=hoehe / kurs_je_stufe, laibung=False, mitte=w.P(sc, (za + zb) / 2, -3.0))
        # Seitenflaechen der Stufe
        for sx in (-1, 1):
            if k == 0 and ohne_fuss_seite[0 if sx < 0 else 1]: continue
            s_ = sc + sx * wk
            pts = [w.P(s_, za, 0.0), w.P(s_, zb, 0.0), w.P(s_, zb, -dicke), w.P(s_, za, -dicke)]
            v0, v1, m = h.baender[band]
            h.vieleck(STEIN, pts, [(0, v1), (0, v0), (dicke / m, v0), (dicke / m, v1)], weg_von=w.P(sc, (za + zb) / 2, -dicke / 2))
        # Rueckseite
        if rueck:
            v0, v1, m = h.baender[band]
            pts = [w.P(sc - wk, za, -dicke), w.P(sc + wk, za, -dicke), w.P(sc + wk, zb, -dicke), w.P(sc - wk, zb, -dicke)]
            h.vieleck(STEIN, pts, [(0, v1), (2 * wk / m, v1), (2 * wk / m, v0), (0, v0)], zu=w.P(sc, (za + zb) / 2, -dicke - 3.0))
        # Abdeckplatten
        for sx in (-1, 1):
            if k == 0 and ohne_fuss_seite[0 if sx < 0 else 1]:
                # Kehle: dort stoesst der Nachbargiebel an. Die Deckplatte ueber dem Spalt zwischen beiden Stufen 1 baut nur der linke Giebel (sx = 1),
                # ueber die Grenze hinweg (sonst blickt man in den offenen Kasten der Stufe 0: schwarzer Schlitz in der Kehle)
                if sx > 0 and k + 1 < stufen:
                    _platte(h, w, sc + breiten[1] - 0.02, sc + 2 * wk - breiten[1] + 0.02, 0.05, -dicke - 0.03, zb, zb + deckplatte, band)
                continue
            nach_aussen = breiten[k + 1] if k + 1 < stufen else 0.0
            if k + 1 < stufen:
                a, b = sorted((sc + sx * (nach_aussen - 0.02), sc + sx * (wk + 0.05)))
            else:
                a, b = sc - wk - 0.05, sc + wk + 0.05
            if k + 1 == stufen and sx == 1: continue
            _platte(h, w, a, b, 0.05, -dicke - 0.03, zb, zb + deckplatte, band)
        if fialen and k + 1 < stufen:
            for sx in (-1, 1):
                seite = 0 if sx < 0 else 1
                if k != 0 or not (ohne_fuss_seite[seite] or innen_ecke[seite]):
                    fiale(h, w, sc + sx * (wk - 0.02), 0.0 - 0.04, zb + deckplatte, hoch=fiale_hoch, helm=fiale_helm, tief=dicke + 0.04)
    zob = zt + stufen * hoehe
    if fialen:
        fiale(h, w, sc, -0.04, zob + deckplatte, hoch=fiale_hoch * 1.35, helm=fiale_helm * 1.45, b=0.17, tief=dicke + 0.04)
    for a0, a1, c0, c1 in (fenster or []):
        m = w.P((a0 + a1) / 2, (c0 + c1) / 2, -dicke / 2)
        for p, r_, l in ((w.P(a0, c0), w.ev, a1 - a0), (w.P(a0, c1), w.ev, a1 - a0), (w.P(a0, c0), EZ, c1 - c0), (w.P(a1, c0), EZ, c1 - c0)):
            h.rechteck(STEIN, p, r_, -w.nv, l, dicke, band, zu=m, anteil=(0.0, 0.6))
        fenster_gewaende(h, w, [(a0, a1)], c0, c1, band, saeule=False)
        kreuzstock(h, Wand(w.o, w.e, w.breite, w.n, tiefe=dicke), a0, a1, c0, c1, band)
    return fenster


def _platte(h, w, s0, s1, r0, r1, z0, z1, band):
    """Abdeckplatte: Kasten von der Aussenkante (r0, ueber die Wandflaeche) bis r1 (nach innen, negativ)."""
    a, b = w.P(s0, z0, r0), w.P(s1, z1, r1)
    h.kasten(STEIN, (min(a.x, b.x), min(a.y, b.y), min(a.z, b.z)), (max(a.x, b.x), max(a.y, b.y), max(a.z, b.z)), band, laengs=w.laengs)


def gesims(h, w, s0, s1, z0, z1, vor=0.10, band=WERK, stoff=STEIN):
    """Waagerechtes Gesims an der Wand: Kasten von s0 bis s1, Hoehe z0..z1, steht `vor` vor der Flaeche."""
    wkasten(h, w, s0, s1, 0.0, vor, z0, z1, band, stoff=stoff, laengs=w.laengs)


# ── Dach ────────────────────────────────────────────────────────────────────────────────────────────────────────────

LAGE_DACH = 0.25


def _dachlagen(d, stoff, unten, oben, ys, saat, weg, lage=LAGE_DACH, stufe=0.03, band="stroh"):
    v0, v1, m = d.baender[band]
    y0, y1 = ys
    a, b = unten(y0), oben(y0)
    n = max(1, round((b - a).length / lage))
    hang = (b - a).normalized()
    normale = (unten(y1) - a).normalized().cross(hang)
    if normale.z < 0: normale = -normale
    u0 = d.zufall.random()
    for k in range(n):
        t0, t1 = k / n, (k + 1) / n
        p0, p1 = a.lerp(b, t0), a.lerp(b, t1)
        q0, q1 = unten(y1).lerp(oben(y1), t0), unten(y1).lerp(oben(y1), t1)
        hub = normale * stufe
        uu = u0 + 0.37 * k
        lu = (q0 - p0).length / m
        d.vieleck(stoff, [p0 + hub, q0 + hub, q1, p1], [(uu, v1), (uu + lu, v1), (uu + lu, v0), (uu, v0)], weg_von=weg)
        d.vieleck(stoff, [p0, q0, q0 + hub, p0 + hub], [(uu, v1 - 0.002), (uu + lu, v1 - 0.002), (uu + lu, v1 - 0.01), (uu, v1 - 0.01)], weg_von=weg + EZ * 30)


def sattel_dach(d, T, a0, a1, b0, b1, z_traufe, neigung, ueber=(0.38, 0.38), ortgang=(0.0, 0.0), dick=0.10, stoff=SCHIEFER, first=FIRST,
                ortgang_brett=(True, True), sparren=5, stirn_ende=(True, True), weg=None):
    """Satteldach ueber dem Rechteck a0..a1 (entlang des Firsts) x b0..b1 (quer), Traufhoehe `z_traufe` (Oberkante der Waende), `neigung` =
    tan(Winkel). `T(a, b, z)` setzt die Koordinaten in die Welt (Frame des Daches: First entlang a). `ueber`: Dachueberstand quer an den
    beiden Traufen (b0-Seite, b1-Seite; 0 an einer Kehle); `ortgang`: Ueberstand an den beiden Enden (a0, a1). Die Flaechen zeigen von
    `weg` weg (Standard: ein Punkt unter dem First)."""
    bm = (b0 + b1) / 2
    hw = (b1 - b0) / 2
    zf = z_traufe + hw * neigung
    ya0, ya1 = a0 - ortgang[0], a1 + ortgang[1]
    weg = Vector(weg) if weg is not None else T((a0 + a1) / 2, bm, z_traufe - 3.0)
    Zd = lambda b: z_traufe + (hw - abs(b - bm)) * neigung          # Unterseite der Dachhaut an der Querstelle b
    for i, (seite, ue) in enumerate(((-1, ueber[0]), (1, ueber[1]))):
        be = bm + seite * (hw + ue)
        unten = lambda a, be=be: T(a, be, Zd(be) + dick)
        oben = lambda a: T(a, bm, zf + dick)
        _dachlagen(d, stoff, unten, oben, (ya0, ya1), saat=seite, weg=weg)
        # Untersicht (Bretter) und Stirn der Deckung an der Traufe
        v0p, v1p, _ = d.baender["planken"]
        d.vieleck(HOLZ, [T(ya0, be, Zd(be)), T(ya1, be, Zd(be)), T(ya1, bm, zf), T(ya0, bm, zf)],
                  [(0, v1p), ((ya1 - ya0) / 4, v1p), ((ya1 - ya0) / 4, v0p), (0, v0p)], zu=weg)
        d.vieleck(stoff, [T(ya0, be, Zd(be)), T(ya1, be, Zd(be)), unten(ya1), unten(ya0)], [(0, 0.24), (2, 0.24), (2, 0.25), (0, 0.25)], weg_von=weg)
        for j, (aa, aussen) in enumerate(((ya0, -1), (ya1, 1))):
            if stirn_ende[j]:
                d.vieleck(stoff, [T(aa, be, Zd(be)), unten(aa), oben(aa), T(aa, bm, zf)], [(0, 0.24), (0.2, 0.24), (0.2, 0.25), (0, 0.25)], weg_von=T(aa - aussen, bm, 4))
            if ortgang_brett[j] and ortgang[j] > 0:
                d.brett(HOLZ, T(aa + aussen * (0.01 + 0.005 * (seite > 0)), be + seite * 0.02, Zd(be) - 0.06),
                        T(aa + aussen * (0.01 + 0.005 * (seite > 0)), bm, zf - 0.06), 0.20, (T(aussen, 0, 0) - T(0, 0, 0)), "balken_c", tiefe=0.04)
        # Sparrenkoepfe unter der Traufe (Holzakzent)
        if ue > 0:
            for jj in range(sparren):
                aa = ya0 + 0.4 + jj * (ya1 - ya0 - 0.8) / max(sparren - 1, 1)
                bi, bo = bm + seite * (hw + 0.08), bm + seite * (hw + ue - 0.06)
                d.stab(HOLZ, T(aa, bi, Zd(bi) - 0.07), T(aa, bo, Zd(bo) - 0.07), 0.12, "balken_c", breite=0.10)
    # First: Firstblech als flaches Prisma
    zfl = zf + dick
    for seite in (-1, 1):
        a_, b_ = T(ya0 - 0.02, bm, zfl + 0.11), T(ya1 + 0.02, bm, zfl + 0.11)
        c_, e_ = T(ya1 + 0.02, bm + seite * 0.17, zfl - 0.17 * neigung + 0.06), T(ya0 - 0.02, bm + seite * 0.17, zfl - 0.17 * neigung + 0.06)
        v0, v1, mm = d.baender["stroh"]
        d.vieleck(first, [e_, c_, b_, a_], [(0, v1), ((ya1 - ya0) / mm, v1), ((ya1 - ya0) / mm, v1 - 0.03), (0, v1 - 0.03)], weg_von=weg)
    for aa, aussen in ((ya0 - 0.02, -1), (ya1 + 0.02, 1)):
        d.vieleck(first, [T(aa, bm - 0.17, zfl - 0.17 * neigung + 0.06), T(aa, bm + 0.17, zfl - 0.17 * neigung + 0.06), T(aa, bm, zfl + 0.11)],
                  [(0.1, 0.18), (0.2, 0.18), (0.15, 0.16)], weg_von=T(aa - aussen, bm, zfl))
    return zf


def kehle(d, T, a0, a1, b_mitte, z, breite=0.5, band="stroh", stoff=FIRST, neigung=1.19):
    """Kehlblech: V-foermiges Blech in der Rinne zwischen zwei Daechern bei b_mitte, Hoehe z der Rinnensohle, entlang a0..a1."""
    v0, v1, m = d.baender[band]
    tief = breite / 2 * neigung * 0.5
    for seite in (-1, 1):
        p0, p1 = T(a0, b_mitte, z + 0.12), T(a1, b_mitte, z + 0.12)
        q0, q1 = T(a0, b_mitte + seite * breite / 2, z + 0.12 + tief), T(a1, b_mitte + seite * breite / 2, z + 0.12 + tief)
        d.vieleck(stoff, [p0, p1, q1, q0], [(0, v1), ((a1 - a0) / m, v1), ((a1 - a0) / m, v1 - 0.04), (0, v1 - 0.04)], zu=T((a0 + a1) / 2, b_mitte, z + 5))


def kegeldach(d, mitte, r, z0, z1, seiten=8, ueber=0.25, stoff=SCHIEFER, band="stroh", ring=True):
    """Kegel ueber dem Vieleck um `mitte` (Radius r am Fuss in z0, Spitze in z1), mit Dachueberstand `ueber` am Rand."""
    mitte = Vector(mitte)
    v0, v1, m = d.baender[band]
    r2 = r + ueber
    ringe = [mitte + Vector((r2 * math.cos(2 * math.pi * k / seiten), r2 * math.sin(2 * math.pi * k / seiten), z0)) for k in range(seiten)]
    spitze = mitte + Vector((0, 0, z1))
    l = (ringe[0] - ringe[1]).length
    for k in range(seiten):
        d.vieleck(stoff, [ringe[k], ringe[(k + 1) % seiten], spitze], [(0, v1), (l / m, v1), (l / 2 / m, v0)], weg_von=mitte + Vector((0, 0, z0 - 2)))
    if ring:
        v0h, v1h, _ = d.baender["planken"]
        inn = [mitte + Vector((r * math.cos(2 * math.pi * k / seiten), r * math.sin(2 * math.pi * k / seiten), z0 - 0.02)) for k in range(seiten)]
        for k in range(seiten):
            k2 = (k + 1) % seiten
            d.vieleck(HOLZ, [inn[k], inn[k2], ringe[k2], ringe[k]], [(0, v1h), (0.3, v1h), (0.3, v0h), (0, v0h)], zu=mitte + Vector((0, 0, z0 - 5)))


def pyramidendach(d, x0, y0, x1, y1, z0, z1, ueber=0.18, stoff=SCHIEFER, band="stroh"):
    """Walm (Pyramide) ueber dem Rechteck x0..x1 x y0..y1 mit Fusshoehe z0 und Spitze in z1."""
    v0, v1, m = d.baender[band]
    ax0, ay0, ax1, ay1 = x0 - ueber, y0 - ueber, x1 + ueber, y1 + ueber
    sp = Vector(((x0 + x1) / 2, (y0 + y1) / 2, z1))
    ec = [Vector((ax0, ay0, z0)), Vector((ax1, ay0, z0)), Vector((ax1, ay1, z0)), Vector((ax0, ay1, z0))]
    for i in range(4):
        a, b = ec[i], ec[(i + 1) % 4]
        l = (a - b).length
        d.vieleck(stoff, [a, b, sp], [(0, v1), (l / m, v1), (l / 2 / m, v0)], weg_von=sp - Vector((0, 0, 6)))
    d.vieleck(HOLZ, ec[::-1], [(0, 0.78), (0.3, 0.78), (0.3, 0.70), (0, 0.70)], zu=sp + Vector((0, 0, 9)))


# ── Anbauten ────────────────────────────────────────────────────────────────────────────────────────────────────────

def utlucht(h, d, w, sm, breite, tief, z0, z1, f_vorn, f_seite=None, dach_hoehe=0.75, band=WERK, konsolen=3, mauer=0.15):
    """Utlucht (Koelner Erker): Kasten vor der Wand `w` (Mitte sm, `breite`, `tief`), von z0 (Unterkante, ueber den Konsolen) bis z1, aus Haustein in
    Lagen, mit Fenstern in der Vorderseite (`f_vorn` = Fenster auf der Vorderwand der Utlucht, Spannen in deren Wandkoordinaten, Liste von
    (spannen, za, zb)) und je einem kleinen Fenster in den Seiten (`f_seite` = (za, zb, licht)); Pyramidendach `dach_hoehe`; die Oeffnung in der
    Hauptwand bleibt offen. Rueckgabe: Liste der `Fenster` (fuer Scheiben)."""
    s0, s1 = sm - breite / 2, sm + breite / 2
    vorn = w.teil(s0, s1, tief, tiefe=mauer)
    links, rechts = w.seite(s0, tief, True), w.seite(s1, tief, False)
    erg = []
    lo = [(a, b, za, zb) for spannen, za, zb in f_vorn for a, b in spannen]
    steinwand(h, vorn, z0, z1, lo, band=band, kurs=WERK_LAGE, laibung=True, mitte=w.P(sm, (z0 + z1) / 2, tief / 2))
    for spannen, za, zb in f_vorn:
        f = Fenster(vorn, spannen, za, zb, "fenster")
        erg.append(f)
    for sw_ in (links, rechts):
        lo2 = []
        if f_seite:
            za, zb, licht = f_seite
            lo2 = [(tief / 2 - licht / 2, tief / 2 + licht / 2, za, zb)]
        steinwand(h, sw_, z0, z1, lo2, band=band, kurs=WERK_LAGE, laibung=True, mitte=w.P(sm, (z0 + z1) / 2, tief / 2))
        if f_seite:
            erg.append(Fenster(sw_, [(tief / 2 - licht / 2, tief / 2 + licht / 2)], za, zb, "fenster"))
    # Unterseite und Konsolen
    h.vieleck(STEIN, [w.P(s0, z0, 0.0), w.P(s1, z0, 0.0), w.P(s1, z0, tief), w.P(s0, z0, tief)],
              [(0, 0.9), (breite / 4, 0.9), (breite / 4, 0.86), (0, 0.86)], zu=w.P(sm, z0 - 5, tief / 2))
    for k in range(konsolen):
        sc = s0 + 0.25 + k * (breite - 0.5) / max(konsolen - 1, 1)
        for i, (hh, vor) in enumerate(((0.20, 1.0), (0.20, 0.72), (0.20, 0.42))):
            wkasten(h, w, sc - 0.13, sc + 0.13, 0.0, tief * vor, z0 - 0.20 * (i + 1), z0 - 0.20 * i, band, laengs="y" if w.e[0] else "x", ohne=("+z",) if i else ())
    # Gesims und Dach
    gesims_z = (z1 - 0.05, z1 + 0.07)
    wkasten(h, w, s0 - 0.07, s1 + 0.07, 0.0, tief + 0.07, gesims_z[0], gesims_z[1], band, laengs=w.laengs, ohne=("-z",))
    halbwalm(h, w, sm, s0 - 0.12, s1 + 0.12, tief + 0.12, gesims_z[1], gesims_z[1] + dach_hoehe)
    return erg


def halbwalm(d, w, sm, s0, s1, tief, z0, z1, stoff=SCHIEFER, band="stroh"):
    """Halber Walm an der Wand: drei Flaechen (vorn, links, rechts) von der Traufe in z0 zur Spitze an der Wandflaeche (Mitte sm, Hoehe z1)."""
    v0, v1, m = d.baender[band]
    sp = w.P(sm, z1, 0.0)
    for a, b in ((w.P(s0, z0, tief), w.P(s1, z0, tief)), (w.P(s0, z0, 0.0), w.P(s0, z0, tief)), (w.P(s1, z0, tief), w.P(s1, z0, 0.0))):
        l = (a - b).length
        d.vieleck(stoff, [a, b, sp], [(0, v1), (l / m, v1), (l / 2 / m, v0)], weg_von=w.P(sm, z0 - 3.0, tief * 0.3))


def turm_achteck(h, d, mx, my, r, z0, z1, kegel, seiten=8, band=WERK, schlitze=((2.2, 0.55), (4.6, 0.55), (7.0, 0.55)), ueber_kegel=0.25):
    """Treppenturm: Achteck um (mx, my) mit Umkreisradius r aus Haustein in Lagen (WERK_LAGE), Gesims, Kegeldach `kegel` hoch. `schlitze`:
    (Hoehe, Laenge) schmaler Fenster; Rueckgabe: Liste (p0, p1, z0, z1, normale) der Schlitze (fuer die Scheiben)."""
    v0, v1, m = h.baender[band]
    umfang = 2 * r * math.sin(math.pi / seiten) * seiten
    z = z0
    k = 0
    while z < z1 - 1e-4:
        zn = min(z + WERK_LAGE, z1)
        u0 = (k * 0.37) % 1
        h.dreh(STEIN, (mx, my, z), [(r, 0.0), (r, zn - z)], band, seiten=seiten, deckel=False, u_bereich=(u0, u0 + umfang / m), glatt=False)
        z = zn
        k += 1
    # Gesims am Kopf
    h.dreh(STEIN, (mx, my, z1 - 0.12), [(r + 0.10, 0.0), (r + 0.10, 0.12)], band, seiten=seiten, deckel=False, u_bereich=(0.0, umfang / m), glatt=False)
    h.dreh(STEIN, (mx, my, z1), [(r + 0.10, 0.0), (r + 0.02, 0.0)], band, seiten=seiten, deckel=False, u_bereich=(0.0, 0.2), glatt=False)
    kegeldach(d, (mx, my, 0), r + 0.10, z1 + 0.0, z1 + kegel, seiten=seiten, ueber=ueber_kegel)
    out = []
    for hoehe, laenge in schlitze:
        for ang in (0.5 * 2 * math.pi / seiten + 2 * math.pi * 3 / seiten, ):
            pass
    return out


def schlot(h, x0, x1, y0, y1, z_unten, z_oben, band=ROH, stoff=STEIN, kurs=None):
    """Schornstein aus Haustein/Bruchstein in Lagen, mit Deckplatte und dunklem Zug oben."""
    v0, v1, m = h.baender[band]
    kurs = kurs or (v1 - v0) * m
    z = z_unten
    while z < z_oben - 1e-3:
        zn = min(z + kurs, z_oben)
        h.kasten(stoff, (x0, y0, z), (x1, y1, zn), band, ohne=("-z", "+z"), laengs="x")
        z = zn
    h.kasten(stoff, (x0 - 0.05, y0 - 0.05, z_oben), (x1 + 0.05, y1 + 0.05, z_oben + 0.12), band, laengs="x")
    h.rechteck(stoff, (x0 + 0.08, y0 + 0.08, z_oben + 0.125), (1, 0, 0), (0, 1, 0), x1 - x0 - 0.16, y1 - y0 - 0.16, "eisen", zu=(0, 0, 99), anteil=(0.0, 0.2))


def mauer(h, w, z0, z1, s0, s1, band=ROH, kurs=None, pfeiler=None, pfeiler_breite=0.55, platte=0.08, dicke=0.40, oeff=(), enden=(True, True)):
    """Mauer an der Wand `w` zwischen s0 und s1 (Wandkoordinaten), Hoehe z0..z1, Dicke `dicke` nach innen; Pfeiler an den Enden und alle
    `pfeiler` Meter (0.35 Mehrdicke), Abdeckplatten aus Werkstein. Gibt nichts zurueck."""
    sub = w.teil(s0, s1, 0.0, tiefe=dicke)
    steinwand(h, sub, z0, z1, [(a - s0, b - s0, c, d) for a, b, c, d in oeff], band=band, kurs=kurs, laibung=bool(oeff))
    _platte(h, w, s0 - 0.04, s1 + 0.04, 0.04, -dicke - 0.04, z1, z1 + platte, WERK)
    # Oberseite/Unterseiten schliessen: Stirnflaechen der Enden
    v0, v1, m = h.baender[band]
    for s_, sg in ((s0, -1), (s1, 1)):
        if not enden[0 if sg < 0 else 1]: continue
        pts = [w.P(s_, z0, 0.0), w.P(s_, z1, 0.0), w.P(s_, z1, -dicke), w.P(s_, z0, -dicke)]
        h.vieleck(STEIN, pts, [(0, v1), (0, v0), (dicke / m, v0), (dicke / m, v1)], weg_von=w.P((s0 + s1) / 2, (z0 + z1) / 2, -dicke / 2))
    # Rueckseite der Mauer (nach innen)
    rueck = w.teil(s0, s1, -dicke, tiefe=dicke)
    ro = Wand(rueck.o, rueck.e, rueck.breite, (-w.n[0], -w.n[1]), dicke)
    ro_inv = Wand(w.P(s1, 0, -dicke)[:2], (-w.e[0], -w.e[1]), s1 - s0, (-w.n[0], -w.n[1]), dicke)
    steinwand(h, ro_inv, z0, z1, [(s1 - b, s1 - a, c, d) for a, b, c, d in oeff], band=band, kurs=kurs, laibung=False)
    if pfeiler:
        n = max(int(round((s1 - s0) / pfeiler)), 1)
        for k in range(n + 1):
            sc = s0 + k * (s1 - s0) / n
            a, b = max(sc - pfeiler_breite / 2, s0 - 0.0), min(sc + pfeiler_breite / 2, s1 + 0.0)
            if k == 0: a = s0 - 0.03
            if k == n: b = s1 + 0.03
            wkasten(h, w, a, b, 0.0, 0.12, z0, z1 + 0.20, WERK, laengs="z", ohne=("-z",))
            wkasten(h, w, a - 0.05, b + 0.05, 0.0, 0.17, z1 + 0.20, z1 + 0.28, WERK, laengs=w.laengs, ohne=("-z",))


def brunnen(h, mx, my, r=0.62, hoehe=0.85, band=ROH, mit_gestell=True):
    """Brunnen: Steinkranz (Achteck, aussen r, 0,2 dick) in Lagen, dunkler Wasserspiegel, zwei Pfosten mit Querbalken und Eimer am Seil."""
    v0, v1, m = h.baender[band]
    kurs = (v1 - v0) * m
    umf = 2 * r * math.sin(math.pi / 10) * 10
    z = 0.0
    k = 0
    while z < hoehe - 1e-3:
        zn = min(z + kurs, hoehe)
        u0 = (k * 0.31) % 1
        h.dreh(STEIN, (mx, my, z), [(r, 0.0), (r, zn - z)], band, seiten=10, deckel=False, u_bereich=(u0, u0 + umf / m), glatt=False)
        for kk in range(10):         # Innenseite des Kranzes (zeigt zur Achse)
            a0_, a1_ = 2 * math.pi * kk / 10, 2 * math.pi * (kk + 1) / 10
            ri = r - 0.2
            pts = [Vector((mx + ri * math.cos(a0_), my + ri * math.sin(a0_), z)), Vector((mx + ri * math.cos(a1_), my + ri * math.sin(a1_), z)),
                   Vector((mx + ri * math.cos(a1_), my + ri * math.sin(a1_), zn)), Vector((mx + ri * math.cos(a0_), my + ri * math.sin(a0_), zn))]
            uu = u0 + kk * umf / 10 / m
            h.vieleck(STEIN, pts, [(uu, v1), (uu + umf / 10 / m, v1), (uu + umf / 10 / m, v0 + (v1 - v0) * (1 - (zn - z) / kurs)), (uu, v0 + (v1 - v0) * (1 - (zn - z) / kurs))], zu=Vector((mx, my, z + 0.3)))
        z = zn
        k += 1
    h.dreh(STEIN, (mx, my, hoehe), [(r - 0.2, 0.0), (r + 0.04, 0.0)], band, seiten=10, deckel=False, u_bereich=(0.0, umf / m), glatt=False)
    h.dreh(STEIN, (mx, my, hoehe - 0.3), [(r - 0.2, 0.0), (0.0, 0.0)], "eisen", seiten=10, deckel=False, anteil=(0.0, 0.3))
    if mit_gestell:
        for sx in (-1, 1):
            h.stab(HOLZ, (mx + sx * (r - 0.08), my, hoehe), (mx + sx * (r - 0.08), my, hoehe + 1.35), 0.12, "balken_a")
        h.stab(HOLZ, (mx - r + 0.0, my, hoehe + 1.40), (mx + r + 0.0, my, hoehe + 1.40), 0.12, "balken_b")
        h.stab(HOLZ, (mx, my, hoehe + 1.33), (mx, my, hoehe + 0.35), 0.02, "eisen")
        h.dreh(HOLZ, (mx, my, hoehe + 0.10), [(0.11, 0.0), (0.14, 0.15), (0.12, 0.25)], "planken", seiten=8, deckel=False, gedreht=True)
