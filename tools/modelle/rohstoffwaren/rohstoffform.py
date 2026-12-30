"""Rohstoffe: Formen für Sculta (Geometrie). Farbe, Verschattung und Export macht ../schmiedewaren/bau.py --satz=rohstoff.

Maße in Zentimetern, X quer, Y Tiefe (vorn = -Y), Z hoch, Ursprung unten in der Mitte. Scheit, Barren und Kräuterbunde liegen längs Y.
Zuordnung der Farbe (alles Übrige in ../speiswaren/speisform.py und ../arzneiwaren/arzneiform.py):
  ('scheit', r)                       Rinde längs um den Stamm, viermal gespiegelt; Stirn von vorn und hinten
  ('stein', streifen, versatz)        Würfelprojektion mit eigenem Versatz je Stein
  ('garbe', unten, oben, zb, H)       Halme unter und über dem Band, je das Bild von vorn, hinten gespiegelt
  ('barren',) / ('lagen', streifen)   Eisenbarren je Seite; Tuchlage: oben und unten oder rundum
Aufruf: python3 rohstoffform.py <sculta> <ablage>; jeder Lauf legt darin einen neuen Ordner an (letzte Zeile FORMORDNER …)
"""
import math, os, random, sys
sys.dont_write_bytecode = True
HIER = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HIER]+[os.path.join(HIER, '..', w) for w in ('schmiedewaren', 'holzwaren', 'arzneiwaren', 'speiswaren')]
from form import bahn, bauen, dreh, exportiert, fertig, kreis, loft, oval, platte, um_x, um_y, pi, sin, cos  # noqa: E402,F401 (fertig und exportiert nutzt bau.py)
import arzneiform, speisform  # noqa: E402
from rohstoffstreifen import BLUETE, JASMIN, KRAUT, LAVENDEL, RAND  # noqa: E402

STOFF = 'Rohstoff_'
VERDECKT = ('gestein', 'garbe', 'kraut', 'edelmetall', 'stoff'); RAND_INNEN = dict.fromkeys(('kraut', 'edelmetall', 'stoff'), 1e-5)
SCHATTEN = dict(garbe=(.62, .44))      # Stroh lässt Licht durch: Verschattung (Grundwert, Anteil) weicher als sonst (.38, .70)
SCHATTEN_FERN = dict(garbe=(.68, .20))      # die Fernform hat keine Fugen, so ist sie im Mittel gleich hell wie die Nahform
WEITE = dict(holz=.05, gestein=.08, garbe=.05, eisen=.03, stoff=.03, wachs=.04, kraut=.02, edelmetall=.03)
arzneiform.LINIEN.update(RAND)


def strang(s, P, d, n=5, zu=False, ende=1): return (bahn(kreis(d, n), P, zu, ende=ende), ('stange', s, P+P[:1] if zu else P, None))
def naechst(P, q):
    """Nächster Punkt zu q auf dem Streckenzug P."""
    B = []
    for a, b in zip(P, P[1:]):
        v = [j-i for i, j in zip(a, b)]; f = max(0, min(1, sum((k-i)*j for i, j, k in zip(a, v, q))/(sum(j*j for j in v) or 1))); m = tuple(i+j*f for i, j in zip(a, v)); B.append((math.dist(m, q), m))
    return min(B)[1]


def innen(U, p):
    """Liegt p mit 1,5 Bildpunkten Abstand zum Rand im Umriss U?"""
    f = sum((a[1] > p[1]) != (b[1] > p[1]) and p[0] < (b[0]-a[0])*(p[1]-a[1])/(b[1]-a[1])+a[0] for a, b in zip(U, U[1:]+U[:1])); return f % 2 == 1 and math.dist(naechst(U+U[:1], p), p) > 1.5


def stielchen(P, o, r, n):
    """Kurzes Stück vom Zweig P zum Ansatz o, damit Blatt und Blüte wirklich daran hängen."""
    m = naechst(P, o); return [strang('j_stiel', [m, o], r, n)] if math.dist(m, o) > .05 else []


def lage(t, p, d):
    """Stück mit Achse Z so drehen, dass es von p in Richtung d zeigt."""
    l = math.hypot(*d); return t+f' | rot(0,{math.degrees(math.acos(max(-1, min(1, d[2]/l)))):.3f},0) | rot(0,0,{math.degrees(math.atan2(d[1], d[0])):.3f}) | move({p[0]:.4f},{p[1]:.4f},{p[2]:.4f})'


# ---------------------------------------------------------------- am Boden
def scheit(fern=False):
    """Eichenscheit mit Rinde, 60 cm lang, 14 cm dick, liegt längs Y."""
    q = random.Random(3); n = 8 if fern else 20; B = [q.uniform(-.42, 0) for _ in range(n)]; st = []
    for z in ((-30, 30) if fern else (-30, -29.4, -10, 11, 29.4, 30)):
        e = .22 if abs(z) == 30 and not fern else 0; st.append((z, [(((6.79 if fern else 7.0)+(0 if fern else B[i]+q.uniform(-.16, 0))-e)*cos(2*pi*i/n), ((6.79 if fern else 7.0)+(0 if fern else B[i]+q.uniform(-.16, 0))-e)*sin(2*pi*i/n)) for i in range(n)]))
    return [(um_y(loft(st))+' | move(0,0,7)', ('scheit', 7.0))]


def brocken(q, a, b, c, fern=False, neig=20):
    """Kantiger Brocken mit den halben Maßen a, b, c: gedrehter Körper als Text und sein tiefster Punkt."""
    n = 4 if fern else q.choice((4, 5, 5)); w0 = q.uniform(0, 6); st = []; ku = (q.uniform(-.3, .3), q.uniform(-.3, .3))
    W = [w0+2*pi*(i+q.uniform(-.2, .2))/n for i in range(n)]; F = [q.uniform(.88, 1.2) for _ in W]
    for h, r in (((-1, .85), (.3, 1.0), (1, .66)) if fern else ((-1, .8), (-.35, 1.03), (.45, .97), (.86, .8), (1, .62))):
        g = max(0, h); st.append((h*c, [((r*f*q.uniform(.95, 1.05)*cos(w)+ku[0]*g)*a, (r*f*q.uniform(.95, 1.05)*sin(w)+ku[1]*g)*b) for w, f in zip(W, F)]))
    R = [q.uniform(-neig, neig), q.uniform(-neig, neig), q.uniform(0, 360)]; cx, sx, cy, sy = cos(math.radians(R[0])), sin(math.radians(R[0])), cos(math.radians(R[1])), sin(math.radians(R[1]))
    tief = min(-x*sy+(y*sx+z*cx)*cy for z, P in st for x, y in P); return loft(st)+f' | rot({R[0]:.2f},{R[1]:.2f},{R[2]:.2f})', tief


# x, y, Höhe des tiefsten Punkts, halbe Maße; die ersten neun trägt auch die Fernform
BRUCH = [(-19, -8, 0, 10.5, 7.5, 5.4), (0, -12.5, 0, 11, 8, 6.6), (19, -8, 0, 10, 8, 6.2), (13, 12, 0, 11.5, 8.5, 6.4), (-12, 12, 0, 12, 8.5, 6.6), (-10, -3, 11.0, 11, 8.5, 7), (10, -2, 11.2, 10.5, 9, 7.2), (0, 9.5, 11.8, 10, 7.5, 6.6), (.5, .5, 24.2, 12, 9, 7.2),
         (0, 1, 0, 11, 9, 6), (-10, -16.5, 0, 5.2, 4.6, 3.6), (10.5, -17, 0, 5.6, 4.4, 3.4), (24.5, 3, 0, 5, 6.5, 4.4), (-24.5, 3.5, 0, 5, 6, 4.6), (-19, -2, 10.4, 5, 4.4, 3.4), (18.5, 5, 11.2, 5.4, 4.6, 3.6),
         (-27.5, -11, 0, 2.2, 1.9, 1.5), (3, -21.6, 0, 2.5, 1.8, 1.4), (-17, -19.8, 0, 2, 1.7, 1.3), (27.2, -9, 0, 2, 2.3, 1.5), (18.6, -19, 0, 1.6, 1.4, 1.1)]


def haufen(B, H, name, saat, fern=False):
    """Steinhaufen B cm breit, H cm hoch: unten ein Kranz, darüber kleinere Lagen; jeder Stein sitzt auf den unteren."""
    q = random.Random(saat); k = B/60; h = H/40; t = []
    for i, (x, y, z, a, b, c) in enumerate(BRUCH[:9] if fern else BRUCH):
        r = random.Random(saat*100+i); s, tief = brocken(r, a*k*(1.12 if fern else 1), b*k*(1.12 if fern else 1), c*h, fern, 8 if z else 18); m = (x*k, y*k, z*h-tief); t.append((s+f' | move({m[0]:.3f},{m[1]:.3f},{m[2]:.3f})', ('stein', name+str(1+i % 3), m, 27*k)))
    return t


def garbe(art, fern=False):
    """Garbe mit Strohband, oben breit aufgefächert. Gerste: 1,0 m, Ähren hängen über, lange Grannen. Roggen: 1,1 m, Ähren aufrecht, kurze Grannen, einzelne Blätter."""
    g = art == 'gerste'; p = 'g_' if g else 'r_'; q = random.Random(art); zb = 44 if g else 47; H = 100 if g else 110; A = ('garbe', p+'unten', p+'oben', zb, H)
    K = [(1.6, 13.5), (20, 9.6), (36, 6.9), (zb, 5.9), (54, 7.6), (64, 10.6), (71, 13.2), (76, 11.8), (81, 7), (83, 2)] if g else [(1.6, 14.3), (20, 10.5), (38, 7.4), (zb, 6.3), (58, 8.2), (70, 11.6), (78, 13.4), (83, 11.8), (88, 7), (90, 2)]
    def rumpf(z): return next(b+(d-b)*(z-a_)/(c_-a_) for (a_, b), (c_, d) in zip(K, K[1:]) if z <= c_)-1.3      # knapp unter der Oberfläche
    def halm(a, c, dz=0):      # Halm im Winkel a, c = 0 innen bis 1 außen: Weg des Halms, Richtung der Ähre
        u = lambda r, z: (r*cos(a), r*sin(a), z)
        if g: zt = 95.6-18*c**2+dz; z = 72-13*c; return [u(min(3+8*c, rumpf(z)), z), u(4+13*c, zt-5), u(6.5+14.5*c, zt)], u(.8, .3-1.0*c)
        z = 79-11*c; return [u(min(3+8*c, rumpf(z)), z), u(4+15.5*c, 96-19*c**2+dz)], u(.08+.72*c, .95-.2*c)
    norm = lambda d: tuple(v/math.hypot(*d) for v in d)
    if fern:
        n = 8; fdz, fb = (2.5, 1.2) if g else (0, 1.15); r = lambda z, h: (h, [(z*cos(2*pi*i/n), z*sin(2*pi*i/n)) for i in range(n)]); fz = .242 if g else .196; O = [(fz, 16), (zb-2, 6.4), (zb+2, 6.4), (H*.74, 14.4), (H*.83, 5)]
        t = [(loft([r(b, a) for a, b in O[:3]]), A), (loft([r(b, a) for a, b in O[2:]]), A), (loft([r(7.2, zb-2.2), r(7.2, zb+2.2)]), ('kasten', p+'seil', 8))]; N = 18 if g else 15
        for i in range(N):
            c = max(.2, 1.12*math.sqrt((i+.5)/N)); P, d = halm(i*2.39996, c, fdz); P = P[:1]+[(x*fb, y*fb, z) for x, y, z in P[1:]]; d = norm(d); s = P[-1]; E = [tuple(a-b*1.5 for a, b in zip(s, d)), tuple(a+b*(14 if g else 15.5) for a, b in zip(s, d))]; L = math.dist(*E)
            t.append((lage(loft([(0, kreis(.7, 4)), (L*.4, kreis(3.3, 4)), (L, kreis(.25, 4))]), E[0], d), ('stange', p+'aehre', E, None))); t.append(strang(p+'halm', [P[0], tuple(a+b*.6 for a, b in zip(s, d))], .6, 3))
        return t
    n = 24; t = [(loft([(z, [((r*(1+.05*(-1)**i)+q.uniform(-.12, .12))*cos(2*pi*i/n), (r*(1+.05*(-1)**i)+q.uniform(-.12, .12))*sin(2*pi*i/n)) for i in range(n)]) for z, r in K]), A)]
    for i in range(22):      # Halme unten, stehen auf dem Boden
        a = 2*pi*(i+q.uniform(-.3, .3))/22; r = (16.2 if g else 17.4)*q.uniform(.82, 1.0); v = q.uniform(-.12, .12); P = [((5.4)*cos(a-v), 5.4*sin(a-v), zb), (.64*r*cos(a-v*.4), .64*r*sin(a-v*.4), 20), (r*cos(a+v*.3), r*sin(a+v*.3), .45)]; t.append(strang(p+'halm', P, .74 if g else .84, 3))
    N = 53 if g else 54
    for i in range(N):
        c = max(.12, 1.15*math.sqrt((i+.5)/N)); P, d = halm(i*2.39996+q.uniform(-.2, .2), c, q.uniform(-5, 3)); L = 12 if g else 13.5
        t.append(strang(p+'halm', P, .6, 3)); d = norm(d); s = P[-1]; o = tuple(b-e*.6 for b, e in zip(s, d)); E = [o, tuple(b+e*L for b, e in zip(o, d))]
        k = lambda r, w: [(r*(1.15 if j % 2 else .8)*cos(2*pi*j/5+w), r*.8*(1.15 if j % 2 else .8)*sin(2*pi*j/5+w)) for j in range(5)]
        t.append((lage(loft([(0, k(.5, 0))]+[(L*b, k(r*1.3, w)) for b, r, w in ((.2, 1.22, 0), (.5, 1.22, .22), (.78, .98, 0))]+[(L, k(.14, 0))]), o, d), ('stange', p+'aehre', E, None)))
        for j in range(3 if c > .66 else 1):      # Grannen
            w = 2*pi*j/3+i; m = tuple(o[m_]+d[m_]*L*(.45+.1*j) for m_ in range(3)); s_ = (cos(w)*.35, sin(w)*.35, 0); x = 14 if g else 7
            t.append(strang(p+'halm', [m, tuple(m[m_]+(d[m_]+s_[m_])*x-(0, 0, 1.6 if g else 0)[m_] for m_ in range(3))], .15, 3, ende=.25))
    for i in range(0 if g else 9):      # Blätter, biegen sich nach außen
        a = 2*pi*(i+q.uniform(-.25, .25))/9; z = q.uniform(66, 76); u = lambda r, h: (r*cos(a), r*sin(a), h); P = [u(11, z), u(18, z+9), u(22, z+8), u(24.5, z+3)]; t.append((bahn(oval(0, 0, .14, .75, 4), P, ende=.15), ('stange', p+'halm', P, None)))
    R = lambda r, z, s: [(r*cos(2*pi*i/14), r*sin(2*pi*i/14), z+s*sin(2*pi*i/14)) for i in range(14)]
    for z, s in ((zb-1.7, .3), (zb, -.35), (zb+1.7, .25)): t.append(strang(p+'seil', R(7.0 if g else 7.5, z, s), .97, 4, True))
    v = 8.2 if g else 8.7; t.append((f'sphere(1.75,segs=7,rings=4) | scale(1.2,.8,1) | move(1.5,{-v},{zb})', ('kasten', p+'seil', 6)))
    for dx, dz in ((4.2, -6.5), (2.4, -8)): t.append(strang(p+'seil', [(1.8, -v, zb-.6), (1.8+dx*.6, -v-1.2, zb+dz*.45), (1.8+dx, -v-1.0, zb+dz)], .64, 4))
    return t


def barren(fern=False):
    """Geschmiedeter Eisenbarren 60 x 7 x 3,5 cm, liegt längs Y."""
    q = random.Random(9); st = []
    if fern: return [('box(7,60,3.5) | move(0,0,1.75)', ('barren',))]
    for y in (-30, -29.6, -16, 0, 15, 29.6, 30):
        e = .3 if abs(y) == 30 else 0; b, h, c = 3.5-e-q.uniform(0, .09), 1.75-e, .32; j = lambda: q.uniform(-.05, .05)
        st.append((y, [(-b, -h+c), (-b+c, -h), (b-c, -h), (b, -h+c), (b+j(), h-c+j()), (b-c+j(), h-abs(j())), (0, h-abs(j())), (-b+c+j(), h-abs(j())), (-b+j(), h-c+j())]))
    return [(loft([(z, [(x, y) for x, y in P]) for z, P in st])+' | rot(90,0,0) | move(0,0,1.75)', ('barren',))]


# ---------------------------------------------------------------- auf dem Tisch
def stoff(fern=False):
    """Vier gefaltete Tuchlagen übereinander, 36 x 28 x 22 cm: Leinen, rot, blau, Leinen. Vorn die runde Falte, rechts sieht man die Lagen."""
    q = random.Random(2); t = []; h = 5.5
    for i, s in enumerate(('leinen', 'rot', 'blau', 'leinen')):
        z = i*h; b, d, v = 18-.3*(i % 2)-.2*i*(i == 3), 14-.25*((i+1) % 2), q.uniform(-.4, .4)
        if fern: t.append((loft([(z, [(-b+.4+v, -d+1), (b-.4+v, -d+1), (b-.4+v, d), (-b+.4+v, d)]), (z+h*.5, [(-b+v, -d), (b+v, -d), (b+v, d), (-b+v, d)]), (z+h, [(-b+.4+v, -d+1), (b-.4+v, -d+1), (b-.4+v, d), (-b+.4+v, d)])]), ('lagen', s))); continue
        def lage_(H, D, dick, tiefe, X):      # ein U aus Tuch: Rücken vorn rund, hinten offen
            st = []
            for x in X:
                a, w, e = q.uniform(-.4, .4), .16*sin(x*.33+i*2)+(.3*sin(x*.21+1) if i == 3 else 0), .25 if abs(x) == max(map(abs, X)) else 0; m = z+h/2; o = H/2-e*.3
                bogen_ = [(-D+o*1.0-o*1.0*cos(f)+a, m+o*sin(f)+w*max(0, sin(f))) for f in [pi/2*(k/4) for k in range(4, -5, -1)]]
                i_ = o-dick; innen = [(-D+o-i_*cos(f)+a, m+i_*sin(f)) for f in [-pi/2*(1-k/2) for k in range(0, 5)]]
                hin = tiefe+a*2; P = [(hin, m+o+w*.5), (hin*.5, m+o-w*.6), (0, m+o+w)]+bogen_+[(0, m-o), (hin, m-o), (hin-.3, m-o+dick)]+[(0, m-i_)]+innen+[(0, m+i_+w), (hin*.5, m+i_-w*.6), (hin-.3, m+i_+w*.5)]; st.append((x+v, [(-zz, y) for y, zz in P][::-1]))
            return um_x(loft(st))
        X = (-b, -b+.4, -b*.72, -b*.42, -b*.12, b*.2, b*.5, b*.78, b-.4, b); t.append((lage_(h-.02, d, 1.25, d, X), ('lagen', s))); X = (-b+.5, -b+.8, 0, b-1.0, b-.6); t.append((lage_(h-2.62, d-1.9, 1.2, d-.5, X), ('lagen', s)))
    return t


def wachs(fern=False):
    """Wachskuchen 24 cm breit, 8 cm hoch, aus der Schale gestürzt, oben eingesunken."""
    q = random.Random(8); n = 8 if fern else 22; w = [2*pi*i/n for i in range(n)]; j = [q.uniform(-.25, .1)*(not fern) for _ in w]; k = lambda z, r, f=1: (z, [((r+f*(j[i]+q.uniform(-.1, .1)*(not fern)))*cos(a), (r+f*(j[i]+q.uniform(-.1, .1)*(not fern)))*sin(a)) for i, a in enumerate(w)])
    S = [k(0, 11.5), k(3.9, 10.9), k(7.6, 8.4), k(8, 6.6)] if fern else [k(0, 11.5), k(.5, 11.9), k(2.2, 11.6), k(4.4, 10.7), k(6.4, 9.4), k(7.5, 8.2), k(7.95, 7.1)]
    if fern: return [(loft(S), ('gebaeck', 'seite', 'oben', 7.6, 7.6, 8.3))]
    return [(loft(S)+' | cut(sphere(1,segs=16,rings=8) | scale(6.4,6.4,.75),at=(0,0,8.05))', ('gebaeck', 'seite', 'oben', 7.6, 7.6, 8.3))]


def kuchen(art, fern=False):
    """Roh gegossener Metallkuchen: Silber 10 cm breit und 3 cm dick, Gold 7 cm breit und 2 cm dick."""
    s = art == 'silber'; r, h = (5, 3) if s else (3.5, 2); q = random.Random(art); n = 8 if fern else 24; w = [2*pi*i/n for i in range(n)]; j = [q.uniform(-.05, 0)*(not fern) for _ in w]
    k = lambda z, f, u=.02: (z*h, [(r*(f+j[i]+q.uniform(-u, u)*(not fern))*cos(a), r*(f+j[i]+q.uniform(-u, u)*(not fern))*sin(a)) for i, a in enumerate(w)])
    S = [k(0, .9), k(.45, 1), k(1, .7)] if fern else [k(0, .9), k(.42, 1.0), k(.66, .955, .03), k(.8, .86, .035), k(.93, .6), k(1, .25)]
    return [(loft(S), ('gebaeck', art+'rand', art, h*(.46 if fern else .8), h*(.55 if fern else .8), r*(1.0 if fern else .88)))]


def kasten(b, t_, h, tuch, fern=False):
    """Flacher Holzkasten mit gezinkten Ecken; für das Gold liegt ein Tuch darin."""
    d = 1.0; t = []; Br = lambda x0, x1, y0, y1, z0, z1, la: (f'box({x1-x0:.3f},{y1-y0:.3f},{z1-z0:.3f})'+('' if fern else ' | bevel(all,.09)')+f' | move({(x0+x1)/2:.3f},{(y0+y1)/2:.3f},{(z0+z1)/2:.3f})', ('holz', 'brett', la, 30, 4.2, x0 if la == 0 else y0, 0))
    B, T = b/2, t_/2; t.append(Br(-B+.5, B-.5, -T+.5, T-.5, .15, .95, 0))
    if fern: t += [Br(-B, B, s*T-d*(s > 0), s*T+d*(s < 0), 0, h, 0) for s in (-1, 1)]+[Br(s*B-d*(s > 0), s*B+d*(s < 0), -T+d-.03, T-d+.03, 0, h-.02, 1) for s in (-1, 1)]
    else:
        m = h/4
        for s in (-1, 1):      # Zinken: vorn und hinten vier Lagen, abwechselnd lang und kurz; die Seiten greifen dazwischen
            y0, y1 = s*T-d*(s > 0), s*T+d*(s < 0); t.append(Br(-B+d-.05, B-d+.05, y0, y1, 0, h, 0)); x0, x1 = s*B-d*(s > 0), s*B+d*(s < 0); t.append(Br(x0, x1, -T+d-.05, T-d+.05, .02, h-.02, 1))
            for e in (-1, 1):
                for i in range(4):
                    a, c = e*B-d*(e > 0), e*B+d*(e < 0); f = .05 if i % 2 else 0; g = 0 if i % 2 else .05
                    t.append(Br(a-.0+f*(e < 0)-.2*(e > 0), c-f*(e > 0)+.2*(e < 0), y0+g*(s < 0), y1-g*(s > 0), i*m+.01, (i+1)*m-.01, 0 if i % 2 == 0 else 1))
    if tuch:
        X, Y = B-d-.05, T-d-.05; g = lambda x, y: 1.08+(.0 if max(abs(x)/X, abs(y)/Y) < .8 else (.28+.3*sin(x*1.3+y*.9)+.2*sin(y*2.1))*min(1, (max(abs(x)/X, abs(y)/Y)-.8)/.12))
        XX = (-X, X) if fern else [X*f for f in (-1, -.9, -.8, -.3, .3, .8, .9, 1)]; YY = (-Y, Y) if fern else [Y*f for f in (-1, -.9, -.8, 0, .8, .9, 1)]; g = (lambda x, y: 1.08) if fern else g
        t.append((um_x(loft([(x, [(-.7, y) for y in YY]+[(-g(x, y), y) for y in YY[::-1]]) for x in XX])), ('oben', 'tuch', (0, 0, 1, 1), .5, .5, max(b, t_))))
    return t


# ---- Bunde: flache Blätter mit dem Umriss aus dem Bild, in Stufen übereinander
KB = [(1310, 630), (1285, 585), (1300, 540), (1262, 490), (1225, 462), (1208, 432), (1240, 395), (1218, 345), (1235, 300), (1255, 255), (1300, 235), (1345, 250), (1390, 245), (1402, 300), (1430, 335), (1432, 390), (1430, 440), (1395, 490), (1372, 540), (1352, 600), (1350, 630)]
KT = [      # Umriss, Ansatz, Höhe des Ansatzes, Neigung nach oben
    ([(1328, 245), (1312, 215), (1290, 200), (1286, 185), (1300, 180), (1298, 160), (1307, 150), (1318, 165), (1328, 158), (1330, 190), (1345, 172), (1354, 167), (1353, 182), (1362, 184), (1355, 200), (1345, 220), (1334, 245)], (1331, 250), .95, 7),
    ([(1262, 268), (1235, 262), (1224, 254), (1210, 242), (1213, 232), (1226, 228), (1213, 212), (1212, 194), (1228, 198), (1245, 215), (1250, 200), (1262, 198), (1274, 212), (1272, 240)], (1265, 270), .8, 9),
    ([(1270, 395), (1245, 372), (1222, 377), (1212, 360), (1185, 362), (1186, 342), (1210, 330), (1225, 330), (1207, 310), (1205, 298), (1218, 280), (1232, 290), (1243, 300), (1248, 320), (1258, 300), (1268, 318), (1272, 345), (1262, 360)], (1270, 395), 1.2, 5),
    ([(1290, 520), (1262, 488), (1240, 500), (1215, 498), (1195, 488), (1205, 458), (1230, 460), (1215, 445), (1190, 446), (1180, 430), (1205, 425), (1203, 398), (1225, 405), (1235, 420), (1250, 405), (1285, 403), (1262, 440), (1268, 480), (1300, 520)], (1295, 520), 1.3, 3),
    ([(1402, 330), (1420, 290), (1440, 260), (1470, 235), (1487, 233), (1477, 262), (1450, 303), (1425, 325), (1405, 335)], (1404, 334), .9, 8),
    ([(1265, 285), (1270, 250), (1283, 243), (1295, 262), (1304, 300), (1296, 325), (1284, 340), (1272, 315)], (1286, 340), 1.35, 9),
    ([(1405, 400), (1435, 380), (1455, 352), (1448, 340), (1462, 345), (1475, 330), (1470, 318), (1481, 322), (1484, 309), (1494, 315), (1485, 328), (1482, 336), (1465, 355), (1470, 361), (1455, 362), (1440, 385), (1452, 388), (1432, 390), (1410, 408)], (1407, 404), 1.15, 8),
    ([(1395, 340), (1391, 302), (1382, 295), (1395, 287), (1387, 264), (1401, 285), (1406, 262), (1413, 250), (1400, 239), (1415, 243), (1416, 229), (1421, 238), (1425, 220), (1407, 216), (1424, 210), (1410, 196), (1421, 200), (1417, 191), (1427, 197), (1431, 191), (1432, 205), (1427, 215), (1446, 227), (1430, 223), (1424, 245), (1416, 262), (1434, 265), (1413, 272), (1421, 285), (1407, 295), (1402, 320)], (1398, 338), 1.35, 10),
    ([(1275, 375), (1276, 345), (1290, 310), (1320, 285), (1352, 275), (1373, 281), (1365, 300), (1340, 335), (1320, 365), (1310, 400), (1303, 412), (1292, 395)], (1303, 410), 1.75, 7),
    ([(1370, 560), (1395, 520), (1425, 490), (1450, 465), (1478, 465), (1498, 474), (1493, 499), (1463, 519), (1438, 541), (1401, 556), (1362, 581), (1349, 606)], (1352, 602), 1.3, 3),
    ([(1324, 605), (1310, 585), (1275, 565), (1250, 545), (1225, 542), (1215, 562), (1207, 567), (1205, 545), (1222, 521), (1255, 511), (1290, 523), (1312, 555), (1318, 580)], (1315, 586), 1.55, 3),
    ([(1345, 595), (1360, 550), (1346, 540), (1362, 543), (1375, 500), (1410, 465), (1435, 435), (1468, 416), (1461, 406), (1479, 405), (1478, 396), (1498, 388), (1494, 400), (1482, 410), (1483, 424), (1470, 420), (1462, 435), (1440, 445), (1415, 475), (1390, 500), (1370, 550), (1355, 595)], (1350, 595), 1.8, 4),
    ([(1308, 440), (1315, 410), (1340, 385), (1370, 368), (1386, 371), (1375, 385), (1374, 425), (1365, 465), (1345, 491), (1326, 496), (1313, 475)], (1330, 496), 2.1, 8)]


def bund(st, x0, y0, k, zb, hell_, strang_, enden, ringe, schwaenze, fern, dick=(1.25, 1.0)):
    """Stiele vom Band bis zu den Enden, Band und Schnurenden."""
    X = lambda p, z: ((p[0]-x0)*k, -(p[1]-y0)*k, z); t = []; mitte = X(zb, dick[1]); q = random.Random(st)
    if fern: a = X(enden[0], 0); b = X(enden[-1], 0); u = min(X(e, 0)[1] for e in enden); return [(um_y(loft([(-mitte[1]-2.2, oval(mitte[0], .95, .95, .9, 5)), (-u, oval((a[0]+b[0])/2, .75, abs(b[0]-a[0])/2, .7, 5))])), ('stange', st, [(mitte[0], mitte[1], .9), (mitte[0], u, .8)], (0, 0, 1))),
                              (um_y(loft([(-mitte[1]-.9, oval(mitte[0], dick[1], dick[0]+.1, dick[1], 6)), (-mitte[1]+.9, oval(mitte[0], dick[1], dick[0]+.1, dick[1], 6))])), ('kasten', 'schnur', 4))]
    for i, e in enumerate(enden):
        f = (i+.5)/len(enden)*2-1; P = [(mitte[0]+f*dick[0]*.6, mitte[1]+1.6, dick[1]+.25*(-1)**i), (mitte[0]+f*dick[0]*.62, mitte[1]-.6, dick[1]+.3*(-1)**i), X(e, .3+.55*(i % 3))]; t.append(strang(st, P, strang_*1.08, 4))
    for i in range(ringe): y = mitte[1]+(i-(ringe-1)/2)*.52; t.append(strang('schnur', [(mitte[0]+dick[0]*cos(w), y+.12*sin(w+i*2), dick[1]+(dick[1]-.27)*sin(w)) for w in [2*pi*j/10 for j in range(10)]], .28, 4, True))
    kn = X(schwaenze[0], 2*dick[1]+.04); t.append((f'sphere(.43,segs=6,rings=4) | move({kn[0]:.3f},{kn[1]:.3f},{kn[2]:.3f})', ('kasten', 'schnur', 2)))
    for e in schwaenze[1:]: a = X(e, .2); t.append(strang('schnur', [kn, (kn[0]*.55+a[0]*.45, kn[1]*.65+a[1]*.35, 1.1), a], .18, 3))
    return t


def buschen(U, strei, feld, x0, y0, k, Z):
    """Laubkörper eines Bundes: gewölbtes Kissen mit dem Umriss aus dem Bild. Z = [(Höhe, Größe)]."""
    P = [((x-x0)*k, -(y-y0)*k) for x, y in U]; cx, cy = sum(p[0] for p in P)/len(P), sum(p[1] for p in P)/len(P)
    if sum(a[0]*b[1]-b[0]*a[1] for a, b in zip(P, P[1:]+P[:1])) < 0: P = P[::-1]
    return (loft([(z, [(cx+(x-cx)*f, cy+(y-cy)*f) for x, y in P]) for z, f in Z]), ('oben', strei, feld, x0, y0, k))


def kraeuter(fern=False):
    """Bund aus Salbei, Petersilie und Thymian, 30 cm lang; liegt, die Stiele zeigen nach vorn."""
    k = 30/645; x0, y0 = 1335, 472; F = KRAUT; e = [(1288, 755), (1303, 788), (1318, 768), (1328, 780), (1350, 790), (1353, 762)]
    if fern: return [buschen([(1310, 630), (1262, 520), (1205, 480), (1195, 350), (1220, 240), (1300, 175), (1390, 225), (1465, 260), (1455, 400), (1440, 520), (1352, 630)], 'kraut', F, x0, y0, k, [(.1, .85), (1.1, 1), (2.6, .5)])]+bund('k_stiel', x0, y0, k, (1330, 658), 0, .3, e, 3, None, True)
    t = [buschen(KB, 'kraut', F, x0, y0, k, [(0, .8), (.45, 1), (1.0, .92), (1.45, .55)])]
    for U, o, z, n in KT: t.append(speisform.blatt('kraut', F, U, o, k, 0, -90+n, 0, ((o[0]-x0)*k, -(o[1]-y0)*k, z), .05))
    for U, o, z, n in KT:
        c = [sum(p[i] for p in U)/len(U) for i in (0, 1)]; v = next((v for v in ([o[i]+(c[i]-o[i])*g for i in (0, 1)] for g in (.2, .15, .1, .05, 0, .25, .35, .45, .6)) if innen(U, v)), [o[i]+(c[i]-o[i])*.2 for i in (0, 1)]); H = lambda p, h: ((p[0]-x0)*k, -(p[1]-y0)*k, h); f = -(v[1]-o[1])*k*sin(math.radians(n)); m = ((v[0]+1330)/2, (v[1]+640)/2)
        t.append(strang('k_stiel', [H((1330, 640), 1.0), H(m, .8+z*.3), H(v, z+f)], .165, 3))
    return t+bund('k_stiel', x0, y0, k, (1330, 658), 0, .3, e, 4, [(1350, 670), (1390, 747), (1404, 728)], False)


DOLDEN = [((184, 95), (195, 246), 1.9), ((275, 140), (246, 240), 1.5), ((325, 185), (270, 298), 1.1), ((345, 290), (266, 432), .8), ((275, 315), (245, 396), 1.9), ((124, 190), (152, 300), 1.2), ((60, 228), (140, 346), .8), ((160, 255), (189, 382), 2.0), ((240, 205), (228, 332), 2.2)]
LL = [([(97, 357), (125, 370), (155, 400), (175, 440), (188, 500), (200, 580), (190, 580), (178, 500), (160, 450), (135, 400), (112, 380)], (195, 580), 1.2, 1), ([(99, 418), (125, 427), (150, 455), (175, 500), (192, 560), (180, 560), (165, 510), (140, 465), (115, 440)], (186, 560), 1.0, 0),
      ([(313, 450), (285, 455), (262, 475), (240, 510), (225, 570), (236, 570), (248, 530), (268, 490), (290, 468)], (230, 570), 1.2, 1), ([(273, 506), (255, 520), (240, 550), (230, 590), (240, 588), (250, 550), (268, 520)], (235, 589), 1.4, 0)]


def lavendelbund(fern=False):
    """Lavendelbund 30 cm lang mit gedämpft violetten Ähren; liegt, die Stiele zeigen nach vorn."""
    k = 30/790; x0, y0 = 202, 490; X = lambda p, z: ((p[0]-x0)*k, -(p[1]-y0)*k, z); e = [(155, 820), (172, 858), (200, 880), (218, 855), (238, 870), (262, 840), (165, 745)]; b = X((214, 575), 1.0); t = []
    for i, (s, w, z) in enumerate(DOLDEN if not fern else [DOLDEN[j] for j in (0, 2, 6, 7, 3)]):
        p, o = X(w, z), X(s, z+.25); d = tuple(u-v for u, v in zip(o, p)); L = math.hypot(*d); q = random.Random(i)
        if fern: t.append((lage(loft([(0, kreis(.7, 4)), (L*.4, kreis(.95, 4)), (L, kreis(.15, 4))]), p, d), ('stange', 'dolde', [p, o], (0, 0, 1)))); t.append(strang('l_stiel', [(b[0], b[1], .9), p], .3, 3)); continue
        k_ = lambda r, v: [(r*(1.12 if j % 2 else .74)*cos(2*pi*j/6+v), r*(1.12 if j % 2 else .74)*sin(2*pi*j/6+v)) for j in range(6)]; n = max(3, round(L/1.15)); st = [(0, k_(.2, 0))]
        for j in range(n): f = j/n; r = (.86-.38*f)*q.uniform(.92, 1.08); st += [(L*(f+.42/n), k_(r, j*.4)), (L*(f+.86/n), k_(r*.62, j*.4))]
        t.append((lage(loft(st+[(L, k_(.1, 0))]), p, d), ('stange', 'dolde', [p, o], (0, 0, 1)))); f = (i-4)/9; t.append(strang('l_stiel', [(b[0]+f*1.1, b[1]-.6, 1.0+.3*(-1)**i), ((b[0]+f*1.4+p[0]*.0)*.55+p[0]*.45, b[1]*.5+p[1]*.5, z*.6+.45), p], .185, 3))
    if not fern:
        for U, o, z, n in LL: t.append(speisform.blatt('laub', LAVENDEL, U, o, k, 0, -90+n, 0, X(o, z), .05)); c = [sum(p[i] for p in U)/len(U) for i in (0, 1)]; t.append(strang('l_stiel', [b, X([(o[i]*.85+c[i]*.15) for i in (0, 1)], z)], .13, 4))
    t += bund('l_stiel', x0, y0, k, (214, 603), 0, .24, e, 3, [(216, 616), (252, 735), (283, 700)], fern, (1.1, .95)); return [(a[0]+' | move(0,0,.06)', *a[1:]) for a in t] if fern else t


JST = [([(705, 600), (693, 545), (690, 480), (696, 400), (706, 300), (724, 215), (734, 130), (752, 128), (770, 110)], -.6), ([(700, 600), (676, 530), (640, 450), (608, 372), (565, 315), (528, 272), (508, 235), (490, 200)], .8), ([(745, 600), (758, 520), (785, 440), (825, 385), (870, 340), (925, 290), (975, 255), (1015, 212)], .9),
       ([(680, 595), (650, 562), (610, 535), (565, 505), (535, 480), (500, 465)], -1.6), ([(770, 595), (800, 545), (840, 510), (890, 490), (930, 465), (985, 435), (1025, 415)], -1.7), ([(728, 600), (732, 520), (742, 450), (762, 390), (780, 340), (795, 325)], -2.4)]       # Bildpunkte, Tiefe am Ende
JL = [([(525, 273), (510, 258), (480, 254), (455, 262), (438, 282), (428, 307), (445, 292), (475, 282), (505, 278)], 1), ([(594, 343), (589, 315), (600, 290), (625, 278), (647, 274), (640, 295), (625, 318), (603, 335)], 1), ([(608, 385), (585, 374), (560, 376), (540, 390), (526, 415), (550, 405), (580, 393)], 1), ([(728, 172), (718, 150), (700, 130), (675, 123), (655, 128), (675, 140), (700, 155)], 0),
      ([(727, 215), (740, 190), (760, 172), (790, 167), (816, 182), (790, 188), (765, 200)], 0), ([(705, 270), (708, 245), (695, 225), (675, 214), (657, 214), (668, 230), (680, 252)], 0), ([(762, 390), (766, 365), (750, 340), (725, 333), (706, 350), (730, 358), (745, 374)], 5), ([(790, 340), (775, 348), (770, 368), (785, 385), (800, 365)], 5), ([(741, 458), (735, 440), (712, 430), (685, 432), (663, 464), (690, 455), (715, 460)], 5),
      ([(889, 322), (897, 300), (880, 270), (855, 260), (833, 274), (855, 278), (870, 300)], 2), ([(906, 496), (920, 488), (938, 486), (957, 489), (974, 502), (984, 520), (986, 540), (983, 551), (966, 535), (944, 522), (920, 514)], 4), ([(592, 522), (575, 522), (550, 530), (535, 545), (531, 560), (560, 545), (585, 535)], 3), ([(512, 472), (480, 474), (455, 482), (435, 505), (460, 493), (485, 485)], 3)]
STERN = [(542, 178), (553, 195), (554, 213), (570, 203), (590, 202), (583, 215), (560, 228), (578, 240), (586, 256), (568, 253), (550, 238), (543, 255), (525, 267), (523, 250), (540, 230), (522, 229), (500, 219), (518, 210), (540, 218), (533, 200)]
JB = [((773, 108), 0, .5, 0), ((512, 243), 1, .45, 30), ((952, 270), 2, .45, -20), ((985, 435), 4, .45, 15), ((517, 471), 3, .4, 50)]
JK = [((702, 53), (734, 130), 0), ((772, 20), (745, 128), 0), ((475, 150), (492, 205), 1), ((433, 193), (492, 205), 1), ((1000, 187), (985, 245), 2), ((1038, 170), (1013, 214), 2), ((1053, 215), (985, 245), 2), ((822, 295), (793, 328), 5), ((1055, 385), (1022, 417), 4), ((480, 412), (500, 465), 3), ((452, 422), (500, 465), 3)]


def jasmin(fern=False):
    """Jasminzweige in einem Krug aus rotem Ton, zusammen 40 cm hoch, Krug 17 cm."""
    k = 1/24.007; hz = 1.088 if fern else 1      # fern fehlen die Knospen, dafür sind die Zweige etwas höher
    X = lambda p, y=0: ((p[0]-737)*k, y, (980-p[1])*k if (980-p[1])*k < 17 else 17+((980-p[1])*k-17)*hz); A = ('gefaess', 'krug', 'krug', .01); P = [((b-a)/2*k, z) for z, _, a, b in RAND['krug']]
    H = [X(p) for p in ((800, 636), (830, 612), (868, 602), (905, 625), (915, 665), (902, 712), (880, 757), (858, 792))]
    tief = lambda j, x: JST[j][1]*2.2*max(0, min(1, (600-x)/420))*(-1 if False else 1)        # je Zweig wächst die Tiefe mit der Höhe
    pf = [[X(p, tief(j, p[1])) for p in S] for j, (S, _) in enumerate(JST)]
    if fern:
        pf = [[p[0][:2]+(14.4,), p[len(p)//2], p[-1]] for p in pf]
        t = [(dreh([(0, 0), (P[1][0], 0)]+[P[i] for i in (4, 6, 9, 12, 15)]+[(2.9, 16.4), (2.6, 14.5), (0, 14.5)], 8), A), speisform.henkel([H[0], H[2], H[4], H[7]], .7, .5, 4)]
        for j, p in enumerate(pf): t.append(strang('j_stiel', p, .2, 3))
        for U, j in [JL[i] for i in (0, 1, 2, 4, 9, 10)]: t.append(speisform.blatt('j_laub', JASMIN, [U[i] for i in (0, len(U)//3, len(U)//2+1, len(U)-1)], U[0], k, 0, 0, 0, X(U[0], tief(j, U[0][1])), .06)); o = X(U[0], tief(j, U[0][1])); t += stielchen(pf[j], o, .15, 3)
        for (c, j, s, w) in JB: t.append(speisform.blatt('bluete', BLUETE, [STERN[i] for i in (0, 2, 4, 6, 8, 10, 12, 14, 16, 18)], (547, 225), k, w, -8, 0, X(c, tief(j, c[1])-.45), .1)); o = X(c, tief(j, c[1])-.45); t += stielchen(pf[j], (o[0], o[1]-.05, o[2]), .15, 3)
        return t
    t = [(dreh([(0, 0), (P[0][0]-.2, 0)]+P[1:]+[(P[-1][0]-.15, 16.6), (3.3, 16.75), (3.0, 16.5), (2.85, 15.6), (3.0, 13.6), (0, 13.4)], 20), A), speisform.henkel(H, .78, .55, 6)]
    for z, r in ((10.6, P[8][0]+.12), (8.4, P[7][0]+.1), (5.4, P[5][0]+.02)): t.append((bahn(oval(0, 0, .1, .22, 4), [(r*cos(2*pi*i/20), r*sin(2*pi*i/20), z) for i in range(20)], True), A))
    for j, p in enumerate(pf): t.append(strang('j_stiel', speisform.glatt([(p[0][0]*.8, p[0][1], 13.3)]+p, 2), .205, 4, ende=.6))
    for i, (U, j) in enumerate(JL): t.append(speisform.blatt('j_laub', JASMIN, U, U[0], k, 0, 12*(-1)**i, 14*(-1)**(i//2), X(U[0], tief(j, U[0][1])), .045)); o = X(U[0], tief(j, U[0][1])); t += stielchen(pf[j], o, .11, 3)
    for c, j, s, w in JB:
        o = X(c, tief(j, c[1])-.42); t.append(speisform.blatt('bluete', BLUETE, STERN, (547, 225), k*1.05, w, -8, w*.3, o, .07)); t.append((f'sphere(.2,segs=5,rings=3) | move({o[0]:.3f},{o[1]-.1:.3f},{o[2]:.3f})', ('fleck', 'bluete', .5, .52)))
        a = X(min(JST[j][0], key=lambda q: math.dist(q, c)), tief(j, c[1])); t.append(strang('j_stiel', [a, (o[0], o[1]+.05, o[2]-.05)], .13, 4))
    for s, b, j in JK:
        p, o = X(b, tief(j, b[1])), X(s, tief(j, s[1])); L = math.dist(p, o); l = min(1.9, L*.72); m = tuple(v+(u-v)*(1-l/L) for u, v in zip(o, p)); d = tuple(u-v for u, v in zip(o, p))
        t.append(strang('j_stiel', [p, tuple(v+(u-v)*.1 for u, v in zip(o, m))], .12, 3)); t.append((lage(loft([(0, kreis(.14, 5)), (l*.3, kreis(.37, 5)), (l*.62, kreis(.39, 5)), (l, kreis(.05, 5))]), m, d), ('stange', 'knospe', [m, o], (0, -1, 0))))
    return t


# ---------------------------------------------------------------- alle Knoten
def alle():
    paar = lambda n, f, *a: [(n, f(*a), None), (n+'_Fern', f(*a, True), None)]
    return {'holz': paar('Scheit', scheit), 'gestein': paar('Bruchstein', haufen, 60, 40, 'kalk', 4)+paar('Granit', haufen, 50, 35, 'granit', 11), 'garbe': paar('Gerste', garbe, 'gerste')+paar('Roggen', garbe, 'roggen'), 'eisen': paar('Barren', barren), 'stoff': paar('Stoff', stoff), 'wachs': paar('Wachs', wachs),
            'kraut': paar('Kraeuter', kraeuter)+paar('Lavendel', lavendelbund)+paar('Jasmin', jasmin), 'edelmetall': paar('Silber', kuchen, 'silber')+paar('Gold', kuchen, 'gold')+paar('Silberkasten', kasten, 28, 25, 4, False)+paar('Goldkasten', kasten, 20, 19, 3.6, True)}


def szenen(): return {w: [f'k{ki}_t{ti} = {t[0]}' for ki, k in enumerate(K) for ti, t in enumerate(k[1])] for w, K in alle().items()}


def zuordnen(P, N, C, a, LAGE, np):
    art = a[0]; n = len(P); x, y, z = P.T; name = np.empty(n, object); u = np.zeros(n); v = np.zeros(n); alle = np.ones(n, bool); tri = lambda q: np.abs((q+1) % 2-1); K = np.abs(N).argmax(1)
    def setze(m, s, uu, vv): name[m] = s; u[m] = np.broadcast_to(uu, n)[m]; v[m] = np.broadcast_to(vv, n)[m]
    def winkel(p, q, cp, cq): w0 = np.arctan2(cq, cp)/(2*pi); w = np.arctan2(q, p)/(2*pi); return w0+(w-w0+.5) % 1-.5
    if art == 'scheit': setze(alle, 'rinde', (y+30)/60, tri(winkel(x, z-7, C[:, 0], C[:, 2]-7)*4)); m = np.abs(N[:, 1]) > .8; setze(m, 'stirn', x/14.4+.5, .5-(z-7)/14.4)
    elif art == 'stein':      # das Bild liegt einmal über dem ganzen Stein, keine Umkehr mitten in einer Fläche
        _, s, m, l = a; p, q = np.select([K == 0, K == 1], [y-m[1], x-m[0]], x-m[0]), np.select([K == 0, K == 1], [z-m[2], z-m[2]], y-m[1]); setze(alle, s, .5+p/l, .5-q/l)
    elif art == 'garbe':
        w = winkel(-y, x, -C[:, 1], C[:, 0])*2; w = np.where(w > .5, 1-w, np.where(w < -.5, -1-w, w))+.5; m = C[:, 2] < a[3]; setze(m, a[1], np.clip((a[3]-z)/(a[3]-1), 0, 1), w); setze(~m, a[2], np.clip((z-a[3])/(a[4]*.42), 0, 1), w)
    elif art == 'barren': setze(alle, 'oben', (y+30)/60, x/7+.5); setze(K == 0, 'seite', (y+30)/60, 1-z/3.5); setze(K == 1, 'stirn', x/7+.5, 1-z/3.5)
    elif art == 'lagen':
        s = a[1]; l = s == 'leinen'; setze(alle, s, tri(x/36+.5), tri((y+14)/(28 if l else 9))); m = K != 2; setze(m, 'leinen2' if l else s, np.where(K == 0, tri(y/36+.5), tri(x/36+.5)), tri(z/5.5))
    elif art == 'gebaeck':
        _, s, o, zg, zo, r = a; w = winkel(-y, x, -C[:, 1], C[:, 0])*2; w = np.where(w > .5, 1-w, np.where(w < -.5, -1-w, w))+.5
        if s == 'seite': setze(alle, s, np.clip(1-z/8, 0, 1), w)
        else: setze(alle, s, tri(w*4), np.clip(1-z/zg, 0, 1))
        m = (C[:, 2] > zo) | (s == 'seite') & (np.hypot(C[:, 0], C[:, 1]) < 6) & (N[:, 2] > .3); setze(m, o, x/r/2+.5, .5-y/r/2)
    elif art == 'oben': _, s, (x0, y0, x1, y1), ox, oy, k = a; setze(alle, s, (ox+x/k-x0)/(x1-x0), (oy-y/k-y0)/(y1-y0))
    elif art == 'fleck': setze(alle, a[1], a[2]+N[:, 0]*.01, a[3]+N[:, 2]*.01)
    else: return speisform.zuordnen(P, N, C, a, LAGE, np)
    return name, u, v


if __name__ == '__main__': bauen(*sys.argv[1:3], szenen())
