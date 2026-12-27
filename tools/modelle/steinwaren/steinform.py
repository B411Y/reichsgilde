"""Steinwaren: Formen für Sculta (Geometrie) mit den Angaben, welches Stück aus dem Vorlagebild auf welches Teil kommt.

Alle Maße in Zentimetern. Achsen wie in Blender: X quer, Y Tiefe (vorn = -Y), Z hoch. Hilfsfunktionen, Prüfung und Bau kommen aus ../schmiedewaren und ../holzwaren.
Zusätzliche UV-Angaben (die übrigen stehen in ../schmiedewaren/form.py und ../holzwaren/holzform.py):
  ('stein', streifen, L, H, u0, v0[, oben])  Würfelprojektion; L und H = Zentimeter je Bildbreite und Bildhöhe, gespiegelt fortgesetzt; oben = eigenes Bild für waagrechte Flächen
  ('block', vorn, oben, stirn, (l, b, h))    Quader, jede Seite trägt ihr eigenes Bild
  ('acht', innen)                            achteckiger Körper: jede Seite wird nach vorn gedreht und bekommt die Angabe innen
  ('lage', winkel, (x, y, z), innen)         Teil ist vorn gebaut, dann um Z gedreht und verschoben; innen gilt vor dem Drehen
  ('umriss', streifen, pfad, L, tiefe)       Kante, die einem Umriss (x, z) folgt, quer über die Tiefe
  ('strahl', streifen, winkel, r0, r1)       Feld des Mühlsteins, vom Auge zum Rand
  ('muehle', nah), ('stuetze', …), ('taufwand', …), ('grab', …), ('grabwand', …)   nur für das jeweilige Stück
Aufruf: python3 steinform.py <sculta> <ablage>; jeder Lauf legt darin einen neuen Ordner an (letzte Zeile FORMORDNER …)
"""
import math, os, random, sys
O = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
sys.path[:0] = [os.path.join(O, 'schmiedewaren'), os.path.join(O, 'holzwaren')]
sys.dont_write_bytecode = True
from form import an, bahn, bauen, dreh, exportiert, fase, fertig, kreis, liste, loft, oval, platte, um_x, um_y, z as zahl, pi, sin, cos  # noqa: F401 (fertig und exportiert nutzt bau.py)
from holzform import zuordnen as holz_zuordnen

STOFF = 'Steinware_'
WEITE = dict(schleifziegel=.02, grabstein=.05, muehlstein=.06, saeule=.06, taufbecken=.09, steinfigur=.035, grabmal=.08)      # Reichweite der Verschattung in m
C8 = cos(pi/8)


# ---------------------------------------------------------------- Grundformen
def stelle(teil, w=0., d=(0, 0, 0)):
    """Vorn gebautes Teil um Z drehen (Grad) und verschieben."""
    t, uv = teil; return (t+(f' | rot(0,0,{w:.4f})' if w else '')+f' | move({zahl(d[0])},{zahl(d[1])},{zahl(d[2])})', ('lage', w, tuple(d), uv))


def klein(P, m, k): return [(m[0]+(x-m[0])*k, m[1]+(y-m[1])*k) for x, y in P]


def rechteck(x0, x1, z0, z1): return [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]
def wulst(P, y, r, uv, n=5): return (bahn(oval(0, 0, r, r, n), [(x, y, q) for x, q in P]), uv)


# ---------------------------------------------------------------- Schleifziegel, 24 x 8 x 6
def schleifziegel(fern=False):
    uv = ('block', 'vorn', 'oben', 'stirn', (24, 8, 6))
    if fern: return [(an('box(24,8,6)', 0, 0, 3), uv)]
    q = random.Random(5); st = []
    for x, k in ((-12, .93), (-11.65, 1), (-6, 1), (-1.5, 1), (4, 1), (8.5, 1), (11.65, 1), (12, .93)):
        P = fase(0, 0, 3*k, 4*k, .09); P = [(a+(0 if abs(a) > 2.99*k and a > 0 else q.uniform(-.05, .05)), b+q.uniform(-.06, .06)) for a, b in P]
        st.append((x, [(a-3, b) for a, b in P]))
    return [(um_x(loft(st)), uv)]


# ---------------------------------------------------------------- Grabstein, 90 x 52 x 14
def grabstein(fern=False):
    n = 5 if fern else 14; bogen = [(26*cos(pi*i/n), 64+26*sin(pi*i/n)) for i in range(n+1)]
    seiten = [(-26, 40), (-26, 18), (-26, 0)] if not fern else [(-26, 0)]
    P = bogen+seiten+[(-x, q) for x, q in seiten[::-1]]; U = [(26, 0)]+bogen+[(-26, 0)]; bild = ('blech', 'vorn', 0, (-26, 26), 2, (90, 0)); rand = ('umriss', 'seite', U, 78, 14)
    if fern: return [(um_y(platte(P, -6.8, 6.6)), rand), (um_y(platte(klein(P, (0, 45), .999), 6.55, 7)), bild)]
    q = random.Random(9); t = []
    rauh = [(x+(q.uniform(-.7, .1) if x > 0 else q.uniform(-.1, .7)), max(0, z+(q.uniform(-.7, .1) if z > 64 else 0))) for x, z in P]
    fein = [(x+(q.uniform(-.5, .1) if x > 0 else q.uniform(-.1, .5)), max(0, z+(q.uniform(-.5, .1) if z > 64 else 0))) for x, z in P]
    t.append((um_y(loft([(-7, klein(P, (0, 45), .985)), (-6.5, P), (-2.5, rauh), (2, fein), (5.2, P), (5.6, klein(P, (0, 45), .99))])), rand))
    # Vorderseite: Feld, erhabener Rand, roher Fuß
    F = [(24.6*cos(pi*i/n), 64+24.6*sin(pi*i/n)) for i in range(n+1)]+[(-24.6, 40), (-24.6, 13.5), (24.6, 13.5), (24.6, 40)]
    t.append((um_y(loft([(5.4, F), (6.1, klein(F, (0, 52), .97)), (6.12, klein(F, (0, 52), .8))])), bild))
    R = [(25.1, 13)]+[(25.1*cos(pi*i/n), 64+25.1*sin(pi*i/n)) for i in range(n+1)]+[(-25.1, 13)]
    t.append((bahn([(.85, -.5), (.6, .75), (-.55, .75), (-.95, -.5)], [(x, -6.2, z) for x, z in R]), bild))
    st = []; X = [-25.8+51.6*i/11 for i in range(12)]
    for z, d in ((0, 5.9), (1.2, 7), (5, 7.1), (8, 6.9), (11, 7.1), (13.2, 6.9), (14.6, 5.9)):
        st.append((z, [(-25.9, -4), *[(x, -(d+(q.uniform(-.75, .35) if 0 < z < 14 else 0))) for x in X], (25.9, -4)]))
    t.append((loft(st), bild))
    # Kreuz auf drei Stufen
    def erhaben(P, I, h): t.append((um_y(loft([(5.8, P), (6+h*.55, P), (6+h, I)])), bild))
    def stab(x0, x1, z0, z1, h): erhaben(rechteck(x0, x1, z0, z1), rechteck(x0+.5, x1-.5, z0+.4, z1-.4), h)
    stab(-.5, 2.2, 26.8, 80, 1.3); erhaben([(-12, 67.9), (13, 66.9), (13, 69.3), (-12, 70.3)], [(-12, 68.3), (13, 67.3), (13, 68.9), (-12, 69.9)], 1.22)
    for i, (x, z) in enumerate(((1, 81.4), (-1.2, 79.8), (2.9, 79.7), (-12.7, 71), (-12.7, 67.6), (-14.7, 69.2), (13.4, 70), (13.5, 66.7), (15.6, 68.2))):
        K = [(x+a, z+b) for a, b in kreis(1.9, 10)]; erhaben(K, klein(K, (x, z), .78), 1.36+.04*(i % 3))
    for a, b, z0, z1, h in ((-9, 10.3, 19.3, 21.9, 1.9), (-6.5, 7.7, 21.8, 24.5, 1.6), (-4, 5.2, 24.4, 27.2, 1.45)): stab(a, b, z0, z1, h)
    return t


# ---------------------------------------------------------------- Mühlstein, 90 cm, 20 cm dick; steht auf der Kante
def muehlstein(fern=False):
    R, A, M = 45., 9., 45.; t = []; q = random.Random(4)
    if fern:
        t.append((an(um_y(dreh([(9, -10), (45, -10), (45, 10), (9, 10)], 14)), 0, 0, M), ('muehle', 0)))
    else:
        n = 44; W = [2*pi*i/n for i in range(n)]
        def ring(k, u): return [((R*k+q.uniform(-u, u*.3))*cos(w), (R*k+q.uniform(-u, u*.3))*sin(w)) for w in W]
        aussen = [(-10, ring(.978, .2)), (-9.2, ring(1, .2)), (-4.5, ring(1, 1.1)), (0, ring(1, 1.2)), (4.5, ring(1, 1.1)), (8.0, ring(1, .3)), (8.6, ring(.992, .15))]
        aussen = [(s, [(x, max(z, -R)) for x, z in P]) for s, P in aussen]
        t.append((um_y(loft(aussen))+f' | cut(cyl({A},40,24,axis=y)) | move(0,0,{M})', ('muehle', 1)))
        # Mahlfläche: 20 Felder, dazwischen die Furchen; zwei Taschen für das Mühleisen
        N, b, v = 20, .62, 2.6      # halbe Furchenbreite; Furchen laufen seitlich am Mittelpunkt vorbei
        def furche(i, s):
            """Kante der Furche i (s = -1 oder 1): Punkte vom Auge zum Rand."""
            w = 2*pi*(i+.5)/N; d, e = (cos(w), sin(w)), (-sin(w), cos(w)); o = v+s*b
            return [(d[0]*g+e[0]*o, d[1]*g+e[1]*o) for r in (9.9, 16, 24, 33, 40, 44.2) for g in [math.sqrt(r*r-o*o)]]
        for i in range(N):
            l, m = furche(i, 1), furche(i+1, -1); w0, w1 = math.atan2(l[-1][1], l[-1][0]), math.atan2(m[-1][1], m[-1][0]); w1 += 2*pi*(w1 < w0)
            P = l+[(44.2*cos(w0+(w1-w0)*f), 44.2*sin(w0+(w1-w0)*f)) for f in (.33, .67)]+m[::-1]; w = 2*pi*(i+1)/N
            mitte = (sum(p[0] for p in P)/len(P), sum(p[1] for p in P)/len(P))
            s = um_y(loft([(8.3, P), (9.6, P), (10, klein(P, mitte, .965))]))
            for x, k in ((-15.2, N//2-1), (15.2, N-1)):
                if (i-k+1) % N < 3: s += f' | cut(box(9.5,3.6,5.4),at=({x},-10.1,0))'
            t.append((an(s, 0, 0, M), ('strahl', 'feld', w, 9.9, 44.2)))
    # Stützhölzer: Rundhölzer, die von beiden Seiten gegen den Rand drücken
    for s in (-1, 1):
        w = 45*pi/180; a = (s*(R-.4)*cos(w), M-(R-.4)*sin(w)); L = 15; e = (a[0]+s*L*cos(w), a[1]-L*sin(w)); n = 5 if fern else 9
        y0, y1 = (2, -7); pf = [(e[0], y1, max(e[1], 3.0)), ((a[0]+e[0])/2, (y0+y1)/2, (a[1]+e[1])/2+.2), (a[0], y0, a[1])]
        t.append((bahn(oval(0, 0, 3.1, 3.1, n), pf if not fern else pf[::2], ende=.92), ('stuetze', 'holz', 'hirn', pf)))
    return t


# ---------------------------------------------------------------- Säule, 150 cm hoch
def saeule(fern=False):
    t = []; ax = lambda z0, z1: [(0, 0, z0), (0, 0, z1)]; q = random.Random(2)
    def quad(b, z0, z1, uv, f=.6):
        if fern: return t.append((an(f'box({2*b},{2*b},{z1-z0})', 0, 0, (z0+z1)/2), uv))
        E = lambda k: [(x+q.uniform(-.12, .12), y+q.uniform(-.12, .12)) for s in range(4) for x0, y0, x1, y1 in [[(k, -k*.96, k, k*.96), (k*.96, k, -k*.96, k), (-k, k*.96, -k, -k*.96), (-k*.96, -k, k*.96, -k)][s]] for x, y in [(x0, y0), (x0*.4+x1*.6, y0*.4+y1*.6), (x1, y1)]]
        t.append((loft([(z0, E(b-f)), (z0+f, E(b)), (z1-f, E(b)), (z1, E(b-f))]), uv))
    quad(17, 0, 12.5, ('stein', 'sockel', 35, 14, -17.5, -.5, 'oben')); quad(18, 144.5, 150, ('stein', 'platte', 37, 6, -18.5, 144.2, 'oben'))
    n = 7 if fern else 18
    B = [(0, 12.2), (15.6, 12.2), (16.3, 14), (15.6, 16), (13.6, 17.2), (13, 18.6), (13.4, 20), (14, 21.2), (13.4, 22.6), (11.6, 23.6), (10.7, 25.6), (0, 25.6)]
    t.append((dreh(B if not fern else [B[0], B[1], B[3], B[8], B[10], B[11]], n), ('stange', 'fuss', ax(12.2, 25.6), (0, -1, 0))))
    S = [(25.4, 10.5), (32, 10.45), (50, 10.4), (72, 10.2), (95, 9.95), (112, 9.75), (122.6, 9.6)]
    if fern: S = [S[0], S[-1]]
    t.append((loft([(h, [(x*(1+q.uniform(-.012, .012)), y*(1+q.uniform(-.012, .012))) for x, y in kreis(r, n)] if not fern else kreis(r, n)) for h, r in S]), ('stange', 'schaft', ax(25.4, 122.6), (0, -1, 0))))
    if not fern: t.append((dreh([(0, 122.2), (10, 122.2), (11.1, 123), (11.3, 123.9), (10.8, 124.8), (10, 125.4), (0, 125.4)], n), ('stange', 'ring', ax(122.2, 125.4), (0, -1, 0))))
    K = [(125.2, 10.3), (128, 10.9), (131.5, 12), (135, 13.3), (138.5, 14.6), (142, 16), (144.7, 17.2)]; kap = ('stange', 'kapitell' if fern else 'kelch', ax(125.2, 144.7), (0, -1, 0)); blatt = ('stange', 'blatt', ax(120, 150), (0, -1, 0))
    kr = lambda h: K[0][1]+(h-125.2)/19.5*6.9
    t.append((dreh([(0, 125.2 if not fern else 122.6)]+[(r, h) for h, r in (K if not fern else [(122.6, 9.7), K[0], K[-1]])]+[(0, 144.7)], n), kap))
    if fern: return t
    def drauf(P, w, h, hoch, m=None, mitte=.55):
        """Blatt oder Knospe auf dem Kelch: Umriss (x, z) um (0, 0), Höhe hoch, Winkel w (Grad, 0 = vorn, + nach rechts)."""
        neig = math.degrees(math.atan2(6.9, 19.5)); r = kr(h)-.25
        t.append((um_y(loft([(-.5, P), (hoch*.45, P), (hoch, klein(P, m or (0, 0), mitte))]))+f' | rot({neig:.2f},0,0) | move(0,{-r:.4f},{h:.4f}) | rot(0,0,{w:.3f})', blatt))
    EFEU = [(.28, -3.4), (.3, -1.5), (1.5, -2.1), (2.1, -1.3), (3.5, -.4), (2.3, .5), (1.2, .8), (.9, 2.0), (0, 3.2), (-.9, 2.0), (-1.2, .8), (-2.3, .5), (-3.5, -.4), (-2.1, -1.3), (-1.5, -2.1), (-.3, -1.5), (-.28, -3.4)]      # drei große Lappen mit Stiel
    BLATT = [-76, -29, 23, 70, 110, 157, 209, 256]; KNOSPE = [-90, -64, -28, 20, 63, 90, 117, 160, 208, 244]
    for i, w in enumerate(BLATT): c, d = cos(.32*(-1)**i), sin(.32*(-1)**i); drauf([(x*c-z*d, x*d+z*c) for x, z in EFEU], w, 140.0+(.4 if i % 2 else 0), 1.2, (0, -.3), .5)
    for w in KNOSPE:
        drauf([(1.1*cos(a)*1.15, 1.9*sin(a)*(1.15 if sin(a) > 0 else .9)) for a in [2*pi*(i+.5)/8 for i in range(8)]], w, 132.6, 1.35, (0, -.2), .45)
        drauf([(-.3, -1.9), (.3, -1.9), (.3, 1.3), (-.3, 1.3)], w, 129.2, .5, None, .8)
        for s in (-1, 1): drauf([(0, -1.7), (s*1.7, -.4), (s*1.9, .9), (s*.6, .3)][::s], w, 128.7, .6, (s*.9, 0), .5)
    P = []
    for i in range(32): w = 2*pi*i/32; h = 135.9+.75*sin(4*w+.6); r = kr(h)+.1; P.append((r*sin(w), -r*cos(w), h))
    t.append((bahn(kreis(.42, 5), P, True), blatt))
    return t


# ---------------------------------------------------------------- Taufbecken, achteckig, 92 cm hoch, 80 cm breit
def taufbecken(fern=False):
    acht = lambda p: dreh([(r/C8, h) for r, h in p], 8)+' | rot(0,0,22.5)'
    G = ('acht', ('stein', 'glatt', 36, 17, -18, 26)); t = []
    if fern:
        t.append((acht([(0, 0), (34, 0), (34, 8), (27.5, 17), (20.8, 26), (20.8, 43), (0, 43)]), G))
        t.append((acht([(0, 42), (23, 42), (39.5, 52.5), (39.5, 87), (0, 87)]), ('acht', ('taufwand', 'wand', 'glatt'))))
        t.append((acht([(0, 86.5), (40.6, 86.5), (40.6, 92), (0, 92)])+' | cut(cone(22,32.5,24,12),at=(0,0,80))', G)); return t
    t.append((acht([(0, 0), (33.7, 0), (34, .4), (34, 7.2), (33.2, 8.2), (31.2, 9.6), (31, 10), (31, 13.8), (27.7, 16.3), (27.5, 16.7), (27.5, 19), (22.8, 24.8), (20.9, 26), (20.7, 27), (20.7, 41), (0, 41)]), G))
    t.append((acht([(0, 40.8), (20.9, 40.8), (22.6, 41.6), (23.1, 43), (22.6, 44.6), (23.4, 45.6), (39.2, 52.3), (39.5, 53), (39.5, 54.2), (37.6, 54.4), (37.6, 87.6), (0, 87.6)])+' | cut(revolve([(0,60),(14,61),(25,65),(30,72),(31.5,80),(31.5,100),(0,100)],segs=24))', G))
    t.append((acht([(0, 86.6), (39.5, 86.6), (40.4, 87.2), (41, 88.4), (40.4, 89.4), (39.9, 89.8), (39.9, 91.6), (39.5, 92), (0, 92)])+' | cut(revolve([(0,80),(31.5,80),(31.7,90.9),(32.5,92.05),(33,100),(0,100)],segs=24))', G))
    halb = 39.5*math.tan(pi/8); V = 1.15; zz = lambda h: 52.5+h*V      # Seitenbild 33 x 30 auf 32,7 x 34,5 cm
    r = [(13.9, 2.4), (13.9, 13), (13.0, 16.5), (10.6, 19.2), (7.2, 20.5), (4.5, 20.0), (5.6, 22), (5.0, 24), (3.0, 25.7), (0, 26.9)]
    loch = r+[(-x, h) for x, h in r[-2::-1]]; loch = [(x*halb/16.5, zz(h)) for x, h in loch]; wand = ('blech', 'wand', 0, (-halb, halb), 2, (87, 52.5))
    aussen = [(halb-.02, 53.4), (halb-.02, 68), (halb-.02, 87), (0, 87), (-halb+.02, 87), (-halb+.02, 68), (-halb+.02, 53.4), (0, 53.4)]
    W = [(15.1, 1.6), (15.1, 13), (13.9, 17.4), (11.2, 21.2), (7.3, 24.3), (3.4, 26.8), (0, 28.2)]; W = W+[(-x, h) for x, h in W[-2::-1]]; W = [(x*halb/16.5, zz(h)) for x, h in W]
    for i in range(8):
        t.append(stelle((um_y(f'extrude2d({liste(aussen)},37.2,39.35,holes=[{liste(loch)}])'), wand), 45*i))
        t.append(stelle((um_y(loft([(37.3, loch), (37.75, klein(loch, (0, 68), .95)), (37.8, klein(loch, (0, 68), .74))])), wand), 45*i))
        t.append(stelle(wulst(W, -39.2, .55, wand, 5), 45*i))
    return t


# ---------------------------------------------------------------- Grabmal, 180 x 72 x 78
TEIL = 25.5      # Abstand der Säulchen
def grabmal(fern=False):
    t = []; ZF = 54/56; zz = lambda h: 12+h*ZF
    q4 = lambda a, b, e=0: [(a, -b+e), (a, b-e), (a-e, b), (-a+e, b), (-a, b-e), (-a, -b+e), (-a+e, -b), (a-e, -b)] if e else [(-a, -b), (a, -b), (a, b), (-a, b)]
    def lang(a, b, X=(-60, -25, 10, 45, 75), Y=(-14, 14)):      # Rechteck mit Zwischenpunkten für den Kantenschatten
        return [(-a, -b)]+[(x, -b) for x in X]+[(a, -b)]+[(a, y) for y in Y]+[(a, b)]+[(x, b) for x in X[::-1]]+[(-a, b)]+[(-a, y) for y in Y[::-1]]
    sockel = ('grab', 'sockel', (0, 13)); deckel = ('grab', 'deckel', (69, 78))
    if fern:
        t.append((loft([(0, q4(90, 36)), (9, q4(90, 36)), (13, q4(84, 31))]), sockel)); t.append((an('box(162,60,56)', 0, 0, 40), ('grabwand', 'bogen', TEIL, 12, 54)))
        t.append((loft([(66, q4(83, 31)), (68.6, q4(83, 31))]), ('grab', 'gold', (66, 68.6)))); t.append((loft([(68.5, q4(86, 32)), (71, q4(90, 36)), (73.5, q4(90, 36)), (78, q4(81, 27))]), deckel)); return t
    t.append((loft([(0, lang(89.6, 35.6)), (.4, lang(90, 36)), (8.6, lang(90, 36)), (9.2, lang(89.4, 35.4)), (11.2, lang(85.6, 32.2)), (13.2, lang(85.2, 31.8)), (13.6, lang(84.6, 31.4))]), sockel))
    t.append((an('box(160,56,54)', 0, 0, 40), ('stein', 'glatt', 40, 40, 0, 0)))
    t.append((loft([(65.4, lang(82.4, 30.4)), (65.9, lang(84, 32)), (66.9, lang(84.7, 32.7)), (68, lang(84, 32)), (68.6, lang(82.4, 30.4))]), ('grab', 'gold', (65.4, 68.6))))
    t.append((loft([(68.4, lang(85.4, 31.8)), (71, lang(89.4, 35.4)), (71.5, lang(90, 36)), (73.3, lang(90, 36)), (73.9, lang(89.4, 35.4)), (77.6, lang(81.6, 27.6)), (78, lang(80.8, 26.8))]), deckel))
    r = [(9.7, 1.6), (9.7, 18), (9.7, 36), (8.8, 38.6), (6.4, 40.9), (2.5, 41.2), (4.7, 42.8), (5.5, 45.3), (4.3, 47.1), (2.9, 47.0), (2.5, 49), (0, 50.4)]; loch = r+[(-x, h) for x, h in r[-2::-1]]; loch = [(x, zz(h)) for x, h in loch]
    W = [(12.3, 35.6), (11.5, 40.2), (9.0, 45.2), (5.2, 49.9), (0, 53.4)]; W = [(x, zz(h)) for x, h in W]; W = W+[(-x, h) for x, h in W[-2::-1]]; T2 = TEIL/2
    bild = ('blech', 'bogen', 0, (-T2, T2), 2, (66, 12)); aussen = [(T2, 12.8), (T2, 40), (T2, 66.2), (0, 66.2), (-T2, 66.2), (-T2, 40), (-T2, 12.8), (0, 12.8)]
    def reihe(w, tief, anzahl):      # Bogenreihe an der Wand mit Abstand tief von der Mitte
        for i in range(anzahl):
            x = (i-(anzahl-1)/2)*TEIL; c, s = cos(w*pi/180), sin(w*pi/180); d = (x*c, x*s, 0)
            t.append(stelle((um_y(f'extrude2d({liste(aussen)},{tief-2.3:.3f},{tief:.3f},holes=[{liste(loch)}])'), bild), w, d))
            t.append(stelle((um_y(loft([(tief-2.2, loch), (tief-1.6, klein(loch, (0, 38), .94)), (tief-1.55, klein(loch, (0, 38), .7))])), bild), w, d)); t.append(stelle(wulst(W, -tief-.1, .8, bild), w, d))
        p = [(0, 12.9), (2.1, 12.9), (2.1, 15.2), (1.5, 16.2), (1.9, 16.9), (1.3, 17.8), (1.25, 41.6), (1.9, 42.2), (1.5, 43.2), (2.3, 44.8), (2.3, 46.2), (0, 46.6)]
        for i in range(anzahl+1):
            x = (i-anzahl/2)*TEIL; c, s = cos(w*pi/180), sin(w*pi/180); t.append(stelle((an(dreh(p, 7), 0, -tief-.5, 0), ('blech', 'saeulchen', 0, (-2.4, 2.4), 2, (47, 12))), w, (x*c, x*s, 0)))
    for w in (0, 180): reihe(w, 30, 6)
    for w in (90, 270): reihe(w, 82, 2)
    for x in (-1, 1):      # Eckpfosten
        for y in (-1, 1): t.append((an(loft([(12.8, fase(0, 0, 2.95, 2.3, .15)), (39, fase(0, 0, 2.95, 2.3, .15)), (66.2, fase(0, 0, 2.95, 2.3, .15))]), x*79.35, y*27.95, 0), ('stein', 'glatt', 40, 56, 0, 12)))
    return t


# ---------------------------------------------------------------- Steinfigur, sitzender Löwe, 75 cm mit Platte 49 x 26
def kugel(x, y, z, a, b, c, rot=(0, 0, 0)): return f'sphere(1,segs=20,rings=12) | scale({a},{b},{c}) | rot({rot[0]},{rot[1]},{rot[2]}) | move({x},{y},{z})'
def strang(P, a, b, n=10):
    """Glied aus Ringen: P = [(x, y, z, Halbmesser quer, Halbmesser tief)], waagrechte Schnitte."""
    return loft([(z, oval(x, y, r, s, n)) for x, y, z, r, s in P])


def steinfigur(fern=False):
    U = ('stein', 'stein', 27, 12.6, .4, .7); t = []; q = random.Random(8)
    if fern: t.append((an('box(26,49,7)', 0, 0, 3.5), ('stein', 'platte', 50, 8, -25, -.4, 'stein')))
    else:
        E = lambda a, b: [(x+q.uniform(-.25, .25), y+q.uniform(-.25, .25)) for x, y in [(-a+.8, -b), (-a*.3, -b), (a*.4, -b), (a-.8, -b), (a, -b+.8), (a, -b*.4), (a, b*.3), (a, b-.8), (a-.8, b), (a*.3, b), (-a*.4, b), (-a+.8, b), (-a, b-.8), (-a, b*.3), (-a, -b*.4), (-a, -b+.8)]]
        t.append((loft([(0, E(12.6, 24.1)), (.6, E(13, 24.5)), (3.4, E(12.8, 24.3)), (6.3, E(13, 24.5)), (7, E(12.4, 23.9))]), ('stein', 'platte', 50, 8, -25, -.4, 'stein')))
    # Leib aus einzelnen Massen, danach zu einer Haut verschmolzen
    L = [kugel(0, 2, 32, 9.3, 17.5, 11, (-40, 0, 0)), kugel(0, -8, 41, 10, 9.5, 13), kugel(0, 13.5, 18.5, 10.3, 9, 11.8), kugel(0, -9, 52, 9.5, 8.5, 14)]
    for s in (-1, 1):
        L += [strang([(s*6.4, -15.5, 8.2, 3.1, 3.1), (s*6.3, -15.2, 13, 2.9, 2.9), (s*6.2, -14.6, 22, 3.2, 3.3), (s*6.1, -13.6, 31, 3.9, 4.3), (s*5.8, -11.5, 40, 4.6, 5.6), (s*4.6, -9, 46, 4, 5)], 0, 0),
              kugel(s*6.5, -18.2, 9.3, 3.9, 4.8, 2.7), kugel(s*8.6, 9.5, 21.5, 4.6, 9.6, 11.5, (-24, 0, 0)), kugel(s*9.3, 2.5, 11.5, 2.9, 7.2, 3.4, (-12, 0, 0)), kugel(s*9.6, -4.2, 9.2, 3.6, 5.0, 2.6)]
        for i in range(4):      # Zehen
            L += [kugel(s*6.5+(i-1.5)*1.85, -21.6+.45*abs(i-1.5), 8.7, 1.0, 2.0, 1.75), kugel(s*9.6+(i-1.5)*1.7, -7.7+.45*abs(i-1.5), 8.5, .92, 1.9, 1.6)]
    kopf = [kugel(0, -14.5, 61.5, 7.2, 7.6, 8.4), kugel(0, -20.2, 57.4, 4.3, 4.6, 3.4), kugel(-1.95, -22.0, 56.7, 2.7, 2.5, 2.1), kugel(1.95, -22.0, 56.7, 2.7, 2.5, 2.1), kugel(0, -20.3, 53.7, 3.1, 3.0, 1.9),
            kugel(0, -19.8, 61.4, 2.2, 2.8, 4.6, (-24, 0, 0)), kugel(0, -23.4, 59.3, 2.2, 1.3, 1.2), kugel(-3.6, -18.6, 65.3, 2.7, 2, 1.1, (0, 10, 0)), kugel(3.6, -18.6, 65.3, 2.7, 2, 1.1, (0, -10, 0)), kugel(-3.9, -17.2, 59.2, 2.9, 3.0, 3.4), kugel(3.9, -17.2, 59.2, 2.9, 3.0, 3.4), kugel(-1.8, -19.4, 63.8, 2, 2, 2), kugel(1.8, -19.4, 63.8, 2, 2, 2)]
    if fern:
        t.append(('union(['+', '.join(L[:9]+L[17:22]+kopf[:2]+[kugel(0, -8.5, 54, 12.6, 11.6, 18)])+']) | remesh(1.6) | decimate(0.1)', U)); return t
    t.append(('union(['+', '.join(L)+']) | remesh(0.75) | decimate(0.2)', U)); t.append(('union(['+', '.join(kopf)+']) | remesh(0.5) | decimate(0.28)', U))
    for s in (-1, 1):      # Augen mit Lidern, Ohren
        t.append((kugel(s*3.35, -20.05, 62.9, 1.45, 1.0, 1.0).replace('sphere(1,segs=20,rings=12)', 'sphere(1,segs=10,rings=6)'), U))
        for k, r in ((1, .42), (-1, .3)): t.append((bahn(kreis(r, 5), [(s*(3.35+1.8*cos(w)), -20.35+.55*cos(w)**2*(1 if cos(w) > 0 else .6), 62.85+k*1.12*sin(w)) for w in [pi*i/6 for i in range(7)]]), U))
        t.append((f'sphere(1,segs=12,rings=8) | scale(2.4,1.4,2.7) | cut(sphere(1,segs=12,rings=8) | scale(1.6,1.1,1.8),at=({s*.2},-1.2,.1)) | rot(-8,0,{s*22}) | move({s*7.6},-13.6,68.6)', U))
    t.append((bahn([(.35, 0), (0, .3), (-.35, 0), (0, -.3)], [(-4.0, -20.4, 55.6), (-3.2, -21.8, 55.0), (-1.8, -23.0, 54.8), (-.6, -23.1, 55.2), (0, -23.0, 56.0), (.6, -23.1, 55.2), (1.8, -23.0, 54.8), (3.2, -21.8, 55.0), (4.0, -20.4, 55.6)]), ('stein', 'dunkel', 13, 13, 0, 0)))
    # Mähne: Locken in Reihen, die oberen liegen über den unteren
    mx, my, mz, ma, mb, mc = 0, -8, 55, 12.2, 11.2, 18.4
    def haut(w, h, d=0):      # Punkt auf dem Mähnenkörper, w = Winkel (0 = vorn), h = Höhe
        f = max(0, 1-((h-mz)/mc)**2)**.5 if h > mz else 1-.2*((mz-h)/18)**1.5; return ((ma*f+d)*sin(w), my-(mb*f+d)*cos(w), h)
    t.append((loft([(h, [haut(2*pi*i/16, h, -.2)[:2] for i in range(16)]) for h in (38, 43, 49, 55, 60, 64, 67.5, 70, 71.8, 72.9)]), U))
    def locke(w, h, lang, breit, s, dick=1.0):
        R = []
        for i, (f, b) in enumerate(((0, .55), (.22, .95), (.45, 1), (.68, .72), (.87, .36), (1, .06))):
            hh = h-lang*f; ww = w+s*.13*sin(f*4.6); d = .2+1.5*sin(min(1, f*1.25)*pi*.62); k = breit/2*b/max(5, ma*(max(.3, 1-((hh-mz)/mc)**2)**.5 if hh > mz else 1-.2*((mz-hh)/18)**1.5))
            k = max(k, .03); d = max(d, .25)
            S = [haut(ww-k, hh, d-.5), haut(ww-k*.42, hh, d+.35), haut(ww, hh, d+.02), haut(ww+k*.42, hh, d+.45), haut(ww+k, hh, d-.5), haut(ww+k*.5, hh, d-1.3*dick), haut(ww-k*.5, hh, d-1.3*dick)]
            R.append((hh, [(x, y) for x, y, _ in S]))
        t.append((loft(R[::-1]), U))
    for j, (h, n, lang) in enumerate(((44.5, 9, 9.5), (49.5, 11, 9.5), (54.5, 12, 9.5), (59.5, 12, 9.5), (64.5, 11, 9), (69, 9, 8.5), (72.4, 6, 7))):
        for i in range(n):
            w = 2*pi*(i+.5*(j % 2)+.25*(j == 6))/n; w = (w+pi) % (2*pi)-pi
            if h > 53 and abs(w) < (.85 if h < 66 else .62 if h < 71 else .3): continue
            locke(w+q.uniform(-.05, .05), h+q.uniform(-.6, .6), lang*q.uniform(.92, 1.08), 7.4 if h < 66 else 6, 1 if (i+j) % 2 else -1)
    for s in (-1, 1):      # Locken neben dem Gesicht und auf der Stirn
        for h, w, l in ((67.5, .72, 8.5), (62, .92, 8.5), (56.5, .88, 8)): locke(s*w, h, l, 5, s)
        locke(s*.2, 53.6, 8.5, 6, s); locke(s*.62, 54.2, 9, 6, -s); locke(s*.28, 72.2, 5.5, 4.6, s); locke(s*.55, 70.8, 6, 4.6, s)
    # Schwanz: hinten hoch, über den Schenkel nach vorn, Quaste
    S = [(1, 21.5, 8.6), (6, 23.2, 9.5), (9.2, 21.5, 14), (10.2, 19, 21), (9.6, 17.5, 28), (9.4, 14, 34), (10.6, 9.5, 35.8), (12.1, 6.4, 33), (12.6, 5.4, 29.5)]
    t.append((bahn(oval(0, 0, 1.35, 1.35, 8), S, ende=.8), U))
    for i, (dy, dz) in enumerate(((-2.8, -8.5), (-.7, -10), (1.4, -8.6))): t.append((bahn(oval(0, 0, 1.45, 1.0, 6), [(12.6, 5.6+dy*.1, 30.5), (13.1, 5.2+dy*.5, 27.6), (13.0, 4.9+dy*.8, 24.5), (12.4, 3.9+dy, 30.5+dz)], ende=.15), U))
    return t


# ---------------------------------------------------------------- alle Knoten
def alle():
    return {w: [(n, f(), None), (n+'_Fern', f(True), None)] for w, n, f in (('schleifziegel', 'Schleifziegel', schleifziegel), ('grabstein', 'Grabstein', grabstein), ('muehlstein', 'Muehlstein', muehlstein), ('saeule', 'Saeule', saeule), ('taufbecken', 'Taufbecken', taufbecken), ('steinfigur', 'Steinfigur', steinfigur), ('grabmal', 'Grabmal', grabmal))}


def szenen():
    return {ware: [f'k{ki}_t{ti} = {t[0]}' for ki, (_, teile, _) in enumerate(knoten) for ti, t in enumerate(teile)] for ware, knoten in alle().items()}


def zuordnen(P, N, C, a, LAGE, np):
    """Zuordnungen nur dieser Waren; None = Angabe gehört zu den gemeinsamen in ../schmiedewaren/bau.py."""
    art = a[0]; n = len(P); name = np.empty(n, object); u = np.zeros(n); v = np.zeros(n); tri = lambda q: np.abs((q+1) % 2-1); x, y, z = P.T
    def setze(m, s, uu, vv): name[m] = s; u[m] = np.broadcast_to(uu, n)[m]; v[m] = np.broadcast_to(vv, n)[m]
    def gedreht(Q, w): w = np.radians(w); c, s = np.cos(w), np.sin(w); return np.c_[Q[:, 0]*c+Q[:, 1]*s, -Q[:, 0]*s+Q[:, 1]*c, Q[:, 2]]
    alle = np.ones(n, bool); K = np.abs(N).argmax(1)
    def stein(m, s, L, H, u0, v0, oben=None):
        setze(m, s, tri((np.where(K == 0, y, x)-u0)/L), tri((np.where(K == 2, y, z)-v0)/H))
        if oben: setze(m & (K == 2), oben, tri((x-u0)/L), tri((y-u0)/L))
    if art == 'stein': stein(alle, *a[1:])
    elif art == 'block':
        _, vorn, oben, stirn, (l, b, h) = a; setze(K == 1, vorn, np.where(N[:, 1] < 0, x, -x)/l+.5, 1-z/h); setze(K == 2, oben, x/l+.5, .5-y/b*np.sign(N[:, 2])); setze(K == 0, stirn, np.sign(N[:, 0])*y/b+.5, 1-z/h)
    elif art == 'acht':      # jede Seite nach vorn (-Y) drehen
        w = np.round(np.degrees(np.arctan2(N[:, 0], -N[:, 1]))/45)*45; w[np.hypot(N[:, 0], N[:, 1]) < .05] = 0; name, u, v = zuordnen(gedreht(P, w), gedreht(N, w), gedreht(C, w), a[1], LAGE, np); r = np.hypot(C[:, 0], C[:, 1]); m = (z > 59.9) & (C[:, 2] < 91.8) & (r < 31.9) & (N[:, 2] > -.5)
        q = np.degrees(np.arctan2(x, -y)); q0 = np.degrees(np.arctan2(C[:, 0], -C[:, 1])); q = q0+(q-q0+180) % 360-180; setze(m, 'glatt', tri(q/60), tri((z-60)/17)); setze(m & (C[:, 2] < 66), 'glatt', tri((x+18)/36), tri(y/17)); return name, u, v
    elif art == 'lage':
        _, w, d, innen = a; w = np.full(n, float(w)); d = np.array(d); return zuordnen(gedreht(P-d, w), gedreht(N, w), gedreht(C-d, w), innen, LAGE, np)
    elif art == 'umriss':
        _, s, pfad, L, tief = a; p = np.array(pfad, float); A, D = p[:-1], np.diff(p, axis=0); l = np.linalg.norm(D, axis=1); s0 = np.r_[0, np.cumsum(l)]; q = np.c_[x, z]
        t = np.clip(((q[:, None]-A)*D).sum(2)/l**2, 0, 1); k = np.linalg.norm(q[:, None]-A-t[..., None]*D, axis=2).argmin(1); setze(alle, s, tri((s0[k]+t[np.arange(n), k]*l[k])/L), y/tief+.5)
        m = K == 1; setze(m, 'rueck', tri((x+26)/52), tri((90-z)/45))
    elif art == 'muehle':
        X, Z = x, z-45; r = np.hypot(X, Z); w = np.arctan2(X, -Z)/np.pi; w = np.where(np.arctan2(C[:, 0], -(C[:, 2]-45)) < -2.6, np.where(w > 0, w-2, w), np.where(np.arctan2(C[:, 0], -(C[:, 2]-45)) > 2.6, np.where(w < 0, w+2, w), w))
        flach = np.abs(N[:, 1]) > .7; innen = ~flach & (np.hypot(C[:, 0], C[:, 2]-45) < 15)
        setze(alle, 'rand', tri(w*3), y/20+.5); setze(innen, 'feld', tri((y+10)/30), tri(w*2)); setze(flach, 'flaeche', X/92+.5, .5-Z/92); setze(flach & (N[:, 1] < 0) & (a[1] == 1), 'furche', r/45, tri(w*6))
        if a[1] == 0: setze(flach & (N[:, 1] < 0), 'bild', X/90+.5, .5-Z/90)
    elif art == 'strahl':
        _, s, w, r0, r1 = a; X, Z = x, z-45; c, d = np.cos(w), np.sin(w); g = X*c+Z*d; q = -X*d+Z*c; halb = np.pi/20*np.hypot(X, Z); setze(alle, s, (g-r0)/(r1-r0), .5-(q-2.6)/np.maximum(2*halb, 2))
        setze(np.abs(N[:, 1]) < .5, 'furche', tri(g/45), tri(y/3))
    elif art == 'stuetze':
        _, s, kopf, pf = a; A, B = np.array(pf[0]), np.array(pf[-1]); l = np.linalg.norm(B-A); T = (B-A)/l; e = np.cross(T, (0, 1, 0)); e /= np.linalg.norm(e); f = np.cross(T, e); d = P-A; w = np.arctan2(d@f, d@e)/np.pi
        setze(alle, s, d@T/l, tri(w*2)); m = np.abs(N@T) > .8; setze(m, kopf, d@e/6.4+.5, d@f/6.4+.5)
    elif art == 'taufwand':      # Fernform: Seitenflächen tragen das Bild mit dem Bogen
        m = np.abs(N[:, 1]) > .9; stein(alle, a[2], 36, 17, -18, 26); setze(m, a[1], x/32.8+.5, (87-z)/34.5)
    elif art == 'grab':
        _, s, (z0, z1) = a; lg = np.abs(N[:, 1]) >= np.abs(N[:, 0]); q = np.where(lg, x, y); setze(alle, 'deckelkante' if s == 'deckel' else s, tri((q+90)/180), 1-(z-z0)/(z1-z0))
        if s == 'deckel': setze((N[:, 2] > .9) & (C[:, 2] > 77.9), 'deckel', (x+82)/164, .5-y/56)
    elif art == 'grabwand':      # Fernform: sechs bzw. zwei Bögen, Netz ist an den Säulchen nicht geteilt, darum eigenes Reihenbild
        _, s, T, z0, h = a; lg = K == 1; setze(alle, 'glatt', tri(x/40), tri(y/40)); setze(lg, 'reihe', x/162+.5, 1-(z-z0)/h); setze(K == 0, 'reihe', .5+(y)/162, 1-(z-z0)/h)
    else: return holz_zuordnen(P, N, C, a, LAGE, np)
    return name, u, v


if __name__ == '__main__': bauen(*sys.argv[1:3], szenen())
