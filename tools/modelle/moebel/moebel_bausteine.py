"""Bausteine fuer die Moebel der Stube (Entwurf, Stilprobe 07.12.2026). Setzt auf netzbau.Teil auf (Trim-Sheet-UV, nur die
vorhandenen Baender: bohlen, balken, bruchstein, kleinteile mit Farbfeldern) - kein neues Band, kein neues Material.

Neu gegenueber den bisherigen Kisten: gebrochene Kanten (Fase) an Holz, einzelne Bohlen mit Fuge, Nagelkoepfe, Eisenbaender mit
Spitze, Rundholz, Kettenglieder. Alles gerade und sauber (Nutzer 07.12.2026: kein unebenes Holz).
"""
import math
import os
import sys

from mathutils import Vector

HIER = os.path.dirname(os.path.abspath(__file__))
NEUBAU = os.path.join(os.path.dirname(HIER), "neubau")
sys.path.insert(0, NEUBAU)
from netzbau import Teil          # noqa: E402
from trimsheet import BAENDER_INNEN, FELDER_INNEN   # noqa: E402

S = "Innen"
ACHSEN = {"x": Vector((1, 0, 0)), "y": Vector((0, 1, 0)), "z": Vector((0, 0, 1))}


def feld(name):
    i = FELDER_INNEN.index(name); n = len(FELDER_INNEN)
    return ((i + 0.15) / n, (i + 0.85) / n)


def fkasten(c, mn, mx, band, f=0.005, ohne=(), laengs=None, u0=None):
    """Kasten mit gebrochenen Kanten (45 Grad, Breite f). Kanten an fehlenden Seiten bleiben scharf. Textur laeuft entlang `laengs`."""
    mn, mx = Vector(mn), Vector(mx)
    mitte = (mn + mx) / 2
    da = {a: (mx[i] - mn[i]) for i, a in enumerate("xyz")}
    if laengs is None:
        laengs = max(da, key=lambda a: da[a])
    if u0 is None: u0 = c.zufall.random()
    da_ = lambda a: "xyz".index(a)
    vorhanden = lambda s, a: (s + a) not in ohne
    # Hauptflaechen
    for a in "xyz":
        for s, w in (("-", mn), ("+", mx)):
            if not vorhanden(s, a): continue
            b1, b2 = [x for x in "xyz" if x != a]
            o = Vector(mn); o[da_(a)] = w[da_(a)]
            ins = {}
            for bb in (b1, b2):
                ins[bb] = (f if vorhanden("-", bb) else 0.0, f if vorhanden("+", bb) else 0.0)
            o[da_(b1)] += ins[b1][0]; o[da_(b2)] += ins[b2][0]
            l1 = da[b1] - ins[b1][0] - ins[b1][1]; l2 = da[b2] - ins[b2][0] - ins[b2][1]
            if l1 <= 0 or l2 <= 0: continue
            ri = "u" if (laengs == b1) else "v"
            if laengs not in (b1, b2): ri = "u" if l1 >= l2 else "v"
            c.rechteck(S, o, ACHSEN[b1], ACHSEN[b2], l1, l2, band, laengs=ri, u0=u0, weg_von=mitte)
    # Kantenstreifen: Kante entlang c zwischen den Flaechen a (Seite sa) und b (Seite sb)
    for ca in "xyz":
        a, b = [x for x in "xyz" if x != ca]
        for sa in "-+":
            for sb in "-+":
                if not (vorhanden(sa, a) and vorhanden(sb, b)): continue
                lo = f if vorhanden("-", ca) else 0.0
                hi = f if vorhanden("+", ca) else 0.0
                laenge = da[ca] - lo - hi
                if laenge <= 0: continue
                pa = mn[da_(a)] if sa == "-" else mx[da_(a)]
                pb = mn[da_(b)] if sb == "-" else mx[da_(b)]
                ea = f if sa == "-" else -f          # nach innen
                eb = f if sb == "-" else -f
                # Eckpunkt auf Flaeche a (a = pa, b um eb nach innen) und auf Flaeche b (b = pb, a um ea nach innen)
                p1 = Vector(mn); p1[da_(a)] = pa; p1[da_(b)] = pb + eb; p1[da_(ca)] = mn[da_(ca)] + lo
                p2 = Vector(mn); p2[da_(a)] = pa + ea; p2[da_(b)] = pb; p2[da_(ca)] = mn[da_(ca)] + lo
                d = p2 - p1
                breite = d.length
                c.rechteck(S, p1, ACHSEN[ca], d, laenge, breite, band, laengs="u", u0=u0, weg_von=mitte, anteil=(0.3, 0.6))
    # Ecken: Dreieck aus drei Fasenpunkten
    if not any(("-" + a) in ohne or ("+" + a) in ohne for a in "xyz"):
        for sx in "-+":
            for sy in "-+":
                for sz in "-+":
                    px = mn.x if sx == "-" else mx.x; py = mn.y if sy == "-" else mx.y; pz = mn.z if sz == "-" else mx.z
                    ix = f if sx == "-" else -f; iy = f if sy == "-" else -f; iz = f if sz == "-" else -f
                    pts = [Vector((px + ix, py, pz)), Vector((px, py + iy, pz)), Vector((px, py, pz + iz))]
                    v0, v1, m = c.baender[band]
                    c.vieleck(S, pts, [(u0, v1), (u0 + 0.01, v1), (u0, v0)], weg_von=mitte)


def feldkasten(c, mn, mx, feldname, ohne=()):
    """Einfacher Kasten in einem Farbfeld der Kleinteile (Eisen, Ton, Russ, ...)."""
    mn, mx = Vector(mn), Vector(mx)
    mitte = (mn + mx) / 2
    ub = feld(feldname)
    for a in "xyz":
        for s, w in (("-", mn), ("+", mx)):
            if (s + a) in ohne: continue
            b1, b2 = [x for x in "xyz" if x != a]
            i = "xyz".index
            o = Vector(mn); o[i(a)] = w[i(a)]
            c.rechteck(S, o, ACHSEN[b1], ACHSEN[b2], mx[i(b1)] - mn[i(b1)], mx[i(b2)] - mn[i(b2)], "kleinteile", u_bereich=ub, weg_von=mitte)


def nagel(c, p, n, r=0.011, h=0.008, feldname="eisen"):
    """Nagelkopf: vierseitige flache Pyramide auf der Flaeche mit Normale n."""
    p = Vector(p); n = Vector(n).normalized()
    hilfe = Vector((0, 0, 1)) if abs(n.z) < 0.9 else Vector((1, 0, 0))
    e1 = n.cross(hilfe).normalized(); e2 = n.cross(e1).normalized()
    ub = feld(feldname); v0, v1, _ = BAENDER_INNEN["kleinteile"]
    ring = [p + e1 * r + e2 * r, p - e1 * r + e2 * r, p - e1 * r - e2 * r, p + e1 * r - e2 * r]
    spitze = p + n * h
    uv = (sum(ub) / 2, (v0 + v1) / 2)
    for i in range(4):
        c.vieleck(S, [ring[i], ring[(i + 1) % 4], spitze], [(ub[0], v1), (ub[1], v1), uv], weg_von=p - n * 0.01)


def rundholz(c, a, b, r, band="balken", seiten=6, kappen=True, u0=None):
    """Rundholz (Vieleck-Querschnitt) von a nach b, Textur entlang der Achse."""
    a, b = Vector(a), Vector(b)
    ax = (b - a); L = ax.length; ax.normalize()
    hilfe = Vector((0, 0, 1)) if abs(ax.z) < 0.9 else Vector((0, 1, 0))
    e1 = ax.cross(hilfe).normalized(); e2 = ax.cross(e1).normalized()
    v0, v1, m = c.baender[band]
    if u0 is None: u0 = c.zufall.random()
    ring = [(e1 * math.cos(2 * math.pi * i / seiten) + e2 * math.sin(2 * math.pi * i / seiten)) * r for i in range(seiten)]
    mitte = (a + b) / 2
    for i in range(seiten):
        j = (i + 1) % seiten
        vv0 = v1 - (v1 - v0) * i / seiten; vv1 = v1 - (v1 - v0) * (i + 1) / seiten
        c.vieleck(S, [a + ring[i], b + ring[i], b + ring[j], a + ring[j]], [(u0, vv0), (u0 + L / m, vv0), (u0 + L / m, vv1), (u0, vv1)],
                  weg_von=mitte)
    if kappen:
        for p in (a, b):
            for i in range(1, seiten - 1):
                c.vieleck(S, [p + ring[0], p + ring[i], p + ring[i + 1]], [(u0, v1), (u0 + 0.02, v1), (u0 + 0.01, v0)], weg_von=mitte)


def platte(c, pts, dicke, richtung, band, u0=None, laengs_achse=None):
    """Prisma aus einem konvexen, ebenen Vieleck `pts` (gegen den Uhrzeigersinn gesehen von +richtung) und Dicke in `richtung`."""
    pts = [Vector(p) for p in pts]
    d = Vector(richtung).normalized() * dicke
    n = len(pts)
    mitte = sum(pts, Vector()) / n + d / 2
    v0, v1, m = c.baender[band]
    if u0 is None: u0 = c.zufall.random()
    ax = (pts[1] - pts[0]).normalized() if laengs_achse is None else Vector(laengs_achse).normalized()
    quer = ax.cross(d).normalized()
    ext = [(p - pts[0]).dot(quer) for p in pts]
    q0, q1 = min(ext), max(ext)
    uvf = lambda p: (u0 + (p - pts[0]).dot(ax) / m, v1 - (v1 - v0) * ((p - pts[0]).dot(quer) - q0) / max(q1 - q0, 1e-6))
    for top in (False, True):
        off = d if top else Vector()
        for i in range(1, n - 1):
            tri = [pts[0] + off, pts[i] + off, pts[i + 1] + off]
            c.vieleck(S, tri, [uvf(p - off) for p in tri], weg_von=mitte)
    for i in range(n):
        j = (i + 1) % n
        qd = [pts[i], pts[j], pts[j] + d, pts[i] + d]
        L = (pts[j] - pts[i]).length
        c.vieleck(S, qd, [(u0, v1), (u0 + L / m, v1), (u0 + L / m, v1 - (v1 - v0) * 0.4), (u0, v1 - (v1 - v0) * 0.4)], weg_von=mitte)


def eisenband(c, a, b, breite, dicke, n, spitze=0.0, naegel=0.0, feldname="eisen"):
    """Flaches Eisenband, liegt auf einer Flaeche mit Normale n: von a nach b (Mittellinie), `breite` quer, `dicke` hoch.
    spitze > 0: Ende b laeuft in eine Spitze von dieser Laenge. naegel > 0: Nagelkoepfe im Abstand naegel."""
    a, b, n = Vector(a), Vector(b), Vector(n).normalized()
    ax = b - a; L = ax.length; ax.normalize()
    q = n.cross(ax).normalized()
    ub = feld(feldname); v0, v1, _ = BAENDER_INNEN["kleinteile"]
    w = breite / 2
    Lg = L - spitze
    mitte = (a + b) / 2 - n
    uv4 = [(ub[0], v1), (ub[1], v1), (ub[1], v0), (ub[0], v0)]
    # Oberseite (mit Spitze) und Seitenkanten
    p0, p1 = a - q * w, a + q * w
    p2, p3 = a + ax * Lg + q * w, a + ax * Lg - q * w
    o = n * dicke
    c.vieleck(S, [p0 + o, p1 + o, p2 + o, p3 + o], uv4, weg_von=mitte)
    if spitze > 0:
        c.vieleck(S, [p3 + o, p2 + o, b + o], uv4[:3], weg_von=mitte)
    kanten = [(p0, p3), (p2, p1)]
    for (k0, k1) in kanten:
        c.vieleck(S, [k0, k1, k1 + o, k0 + o], uv4, weg_von=mitte)
    if spitze > 0:
        c.vieleck(S, [p3, b, b + o, p3 + o], uv4, weg_von=mitte)
        c.vieleck(S, [b, p2, p2 + o, b + o], uv4, weg_von=mitte)
    c.vieleck(S, [p1, p0, p0 + o, p1 + o], uv4, weg_von=mitte)
    if naegel > 0:
        t = naegel / 2
        while t < Lg - 0.02:
            nagel(c, a + ax * t + n * dicke, n, r=min(0.011, breite * 0.22), h=0.007, feldname=feldname)
            t += naegel


def dreh_innen(c, mitte, profil, band, seiten=10, u_bereich=None, anteil=(0.0, 1.0), glatt=False):
    """Innenseite einer Schale: wie Teil.dreh, aber die Sichtseite zeigt zur Achse bzw. nach oben (Schalen, Becher, Kessel).
    `profil` aufsteigend in der Hoehe (von der Mitte zum Rand)."""
    mitte = Vector(mitte)
    v0, v1, m = c.baender[band]
    ua, ub = u_bereich if u_bereich else (0.0, 1.0)
    hges = max(profil[-1][1] - profil[0][1], 1e-4)
    vu = v1 - anteil[0] * (v1 - v0); vo = v1 - anteil[1] * (v1 - v0)
    ring = lambda r, z: [mitte + Vector((r * math.cos(2 * math.pi * k / seiten), r * math.sin(2 * math.pi * k / seiten), z)) for k in range(seiten)]
    oben = mitte + Vector((0, 0, 5.0))
    for (r0, z0), (r1, z1) in zip(profil[:-1], profil[1:]):
        a, b = ring(r0, z0), ring(r1, z1)
        t0 = vu + (vo - vu) * (z0 - profil[0][1]) / hges; t1 = vu + (vo - vu) * (z1 - profil[0][1]) / hges
        for k in range(seiten):
            k2 = (k + 1) % seiten
            x0 = ua + (ub - ua) * k / seiten; x1 = ua + (ub - ua) * (k + 1) / seiten
            pts = [a[k], a[k2], b[k2], b[k]]; uvs = [(x0, t0), (x1, t0), (x1, t1), (x0, t1)]
            if r0 < 1e-5: pts, uvs = [a[k], b[k2], b[k]], [uvs[0], uvs[2], uvs[3]]
            c.vieleck(S, pts, uvs, zu=oben, glatt=glatt)
