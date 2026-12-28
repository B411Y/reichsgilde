"""Kirchenbedarf: Formen für Sculta (Geometrie). Farbe, Verschattung und Export macht ../schmiedewaren/bau.py --satz=kirchen.

Maße in Zentimetern, X quer, Y Tiefe (vorn = -Y), Z hoch. Ursprung unten in der Mitte.
Zuordnung der Farbe:
  ('tafel', streifen, achse, (u0, u1), (v0, v1))     ebenes Bild entlang der Achse; v0 liegt oben im Bild; bei 'y' und 'x' steht das Bild hinten bzw. links gedreht statt gespiegelt
  ('quader', oben, vorn, (b, t, z0, z1))             Stapel: Deckfläche und vier Seiten
  ('mantel', streifen, achse, (a, b), q0, q1, ende)  Rundes entlang der Achse: vorn (oder oben) das Bild, hinten gespiegelt
  ('buch', l, b, h)                                  Einband
  ('dachbild',)                                      Dachfläche des Reliquiars
Aufruf: python3 kirchenform.py <sculta> <ablage>; jeder Lauf legt darin einen neuen Ordner an (letzte Zeile FORMORDNER …)
"""
import math, os, random, sys
sys.dont_write_bytecode = True
HIER = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HIER]+[os.path.join(HIER, '..', w) for w in ('schmiedewaren', 'holzwaren', 'arzneiwaren')]
from form import bahn, bauen, dreh, exportiert, fase, fertig, kreis, loft, platte, um_x, um_y, pi, sin, cos  # noqa: E402,F401 (fertig und exportiert nutzt bau.py)
from holzform import zuordnen as holz_zuordnen  # noqa: E402
from kirchenstreifen import BLATT, DACH, FRONT, SEITE, im  # noqa: E402

STOFF = 'Kirchenware_'
VERDECKT = ('kerze', 'reliquiar', 'psalter', 'stundenbuch')      # Waren, bei denen bau.py ganz im Inneren liegende Flächen weglässt
WEITE = dict(papier=.02, kerze=.03, lehrschrift=.02, hetzschrift=.01, psalter=.02, stundenbuch=.02, reliquiar=.009)      # Reichweite der Verschattung in m


def um_h(t): return t+' | rot(-90,0,0)'      # Achse Z -> +Y
def rechteck(b, t, x=0, y=0): return [(x-b, y-t), (x+b, y-t), (x+b, y+t), (x-b, y+t)]
def rand(b, t, n, m, zittern, q):
    """Umriss b x t (halbe Maße), n Punkte längs, m quer, mit unruhigem Rand."""
    P = [(-b+2*b*i/n, -t) for i in range(n)]+[(b, -t+2*t*i/m) for i in range(m)]+[(b-2*b*i/n, t) for i in range(n)]+[(-b, t-2*t*i/m) for i in range(m)]
    return [(x+q.uniform(-zittern, zittern), y+q.uniform(-zittern, zittern)) for x, y in P]
def blatt(X, vorn, hinten, hoch, dick, S=(0, .2, .5, .8, 1)):
    """Dünner Bogen: je x ein Schnitt von vorn(x) bis hinten(x), Unterseite hoch(x, y)."""
    st = []
    for x in X:
        Y = [vorn(x)+(hinten(x)-vorn(x))*s for s in S]; st.append((x, [(-hoch(x, y), y) for y in Y]+[(-hoch(x, y)-dick, y) for y in Y[::-1]]))
    return um_x(loft(st))
def zurueck(quad, p):
    """Bildpunkt in das Feld (u, v) eines schräg gemalten Rechtecks."""
    u = v = .5
    for _ in range(30):
        a = im(quad, u, v); du = [(im(quad, u+1e-4, v)[i]-a[i])/1e-4 for i in (0, 1)]; dv = [(im(quad, u, v+1e-4)[i]-a[i])/1e-4 for i in (0, 1)]
        D = du[0]*dv[1]-du[1]*dv[0]; r = (p[0]-a[0], p[1]-a[1]); u += (r[0]*dv[1]-r[1]*dv[0])/D; v += (du[0]*r[1]-du[1]*r[0])/D
    return u, v
def strang(streifen, P, d, n=5, zu=False, ende=1): return (bahn(kreis(d, n), P, zu, ende=ende), ('stange', streifen, P+P[:1] if zu else P, None))
def kasten(streifen, l): return ('kasten', streifen, l)


# ---------------------------------------------------------------- die Waren
def papier(fern=False):
    """Stapel Hadernpapier 30 x 22 x 10 cm mit unruhigem Rand, Hanfschnur über Kreuz, oben ein aufgebogener Bogen."""
    q = random.Random(7); A = ('quader', 'bogen', 'stapel', (15, 11, 0, 9)); d = .2
    if fern:
        return [(loft([(-.04, rechteck(14.9, 10.9)), (9.2, rechteck(14.9, 10.9))]), A),
                strang('schnur', [(-15, .3, 9.2), (15, .3, 9.2), (15, .3, .31), (-15, .3, .31)], .3, 3, True), strang('schnur', [(-.6, -11, 9.25), (-.6, 11, 9.25), (-.6, 11, .31), (-.6, -11, .31)], .3, 3, True),
                (f'icosphere(.55,subdiv=0) | scale(1.3,1.3,1.4) | move(-0.6,0.3,10.075)', kasten('schnur', 6))]
    st = [(0, rand(14.5, 10.5, 7, 5, .2, q))]
    for i in range(10): z = i*.9; st += [(z+.42, rand(14.95-.25*(i % 3 == 1), 10.95-.2*(i % 4 == 2), 7, 5, .16, q)), (z+.88, rand(14.55, 10.55, 7, 5, .2, q))]
    X = [-15, -13.2, -10.5, -7.5, -4, -.6, 3, 6.5, 9, 10.8, 12.3, 13.6, 14.7]; U = {x: (q.uniform(-.25, .25), q.uniform(-.25, .25)) for x in X}
    def hoch(x, y): k = max(0, (x-8.5)/6.2+(-y-5)/6-.55); return 8.9+1.3*min(1.2, k)**1.6
    t = [(loft(st), A), (blatt(X, lambda x: -10.8+U[x][0]+max(0, x-11)*.35, lambda x: 10.8+U[x][1], hoch, .12, (0, .1, .22, .5, 1)), A)]
    u, o = .15, 9.12+d
    for P in ([(-14.6, .3, o), (-5, .3, o), (-.6, .3, o+.12), (6, .3, o), (14.5, .3, o), (15.15, .3, 8.8), (15.15, .3, 4.5), (15.15, .3, .5), (14.6, .3, u), (-14.6, .3, u), (-15.15, .3, .5), (-15.15, .3, 4.5), (-15.15, .3, 8.8)],
              [(-.6, -10.6, o), (-.6, -4, o), (-.6, .3, o+.3), (-.6, 4, o), (-.6, 10.6, o), (-.6, 11.15, 8.8), (-.6, 11.15, .5), (-.6, 10.6, u), (-.6, -10.6, u), (-.6, -11.15, .5), (-.6, -11.15, 8.8)]): t.append(strang('schnur', P, d, 5, True))
    t.append(strang('schnur', [(-.6+.55*cos(a)*(1+.25*sin(3*a)), .3+.55*sin(a), o+.28+.16*sin(2*a)) for a in [2*pi*i/10 for i in range(10)]], .24, 5, True))
    for s in (-1, 1): t.append(strang('schnur', [(-.6, .3, o+.45), (-.6+s*1.3, .3-s*.7, o+.3), (-.6+s*3.1, .3-s*1.5, o+.12)], d, 5, ende=1.25))
    return t


def _kerze(fern, q):
    """Kerze stehend von z = 0 bis 26, unten 2,6 cm dick; gibt Körper und Docht als Formen zurück."""
    n = 6 if fern else 11
    st = [(z, [(r*(1+(0 if fern else q.uniform(-.045, .045)))*cos(2*pi*i/n), r*(1+(0 if fern else q.uniform(-.045, .045)))*sin(2*pi*i/n)) for i in range(n)]) for z, r in (((0, 1.27), (22.9, 1.05), (24.4, .3)) if fern else ((0, 1.2), (.25, 1.28), (4.5, 1.27), (9, 1.24), (13.5, 1.2), (18, 1.14), (22.6, 1.02), (23.7, .8), (24.5, .32)))]
    return loft(st), bahn(kreis(.2, 3 if fern else 5), [(0, 0, 24.2), (.06, .03, 25.1), (-.05, -.02, 26)] if not fern else [(0, 0, 24.2), (0, 0, 26)])


def kerze(fern=False):
    k, d = _kerze(fern, random.Random(3)); return [(k, ('mantel', 'wachs', 'z', (0, 0), 24.4, 0, 'kuppe')), (d, kasten('docht', 3))]


def buendel(fern=False):
    """Sieben Kerzen, unten vier, oben drei, mit einem Leinenband; die Dochte zeigen nach hinten."""
    q = random.Random(5); t = []
    if fern:
        H = [(-5.15, .5), (-4.6, 0), (4.6, 0), (5.15, .5), (5.15, 1.9), (3.5, 5.0), (-3.5, 5.0), (-5.1, 1.8)]
        for x, z in [(-3.9, 1.27), (-1.3, 1.27), (1.3, 1.27), (3.9, 1.27), (-2.6, 3.52), (0, 3.52), (2.6, 3.52)]:
            t.append((um_h(loft([(-13, kreis(1.27, 5)), (10.2, kreis(1.12, 5)), (13, kreis(.2, 5))]))+f' | move({x},0,{z})', ('mantel', 'wachs', 'y', (x, z), 11.4, -13, None)))
    else:
        H = [(-5.35, 1.3), (-5.05, .4), (-4.2, 0), (4.2, 0), (5.05, .4), (5.35, 1.3), (5, 2.3), (4, 4.1), (3.2, 4.9), (2.3, 5.08), (-2.3, 5.08), (-3.2, 4.9), (-4, 4.1), (-5, 2.3)]
        for x, z in [(-3.9, 1.3), (-1.3, 1.3), (1.3, 1.3), (3.9, 1.3), (-2.6, 3.56), (0, 3.56), (2.6, 3.56)]:
            v = q.uniform(-.5, .5); k, d = _kerze(False, q); o = f' | rot(0,0,{q.uniform(0, 360):.1f}) | move(0,0,{-13+v:.3f})'
            t += [(um_h(k+o)+f' | move({x},0,{z})', ('mantel', 'wachs', 'y', (x, z), 11.4+v, -13+v, 'kuppe')), (um_h(d+o)+f' | move({x},0,{z})', kasten('docht', 3))]
    return t+[(um_y(platte(H, 0, 2.8))+' | move(0,1.4,0)', kasten('leinen', 5))]


def dornbrett(fern=False):
    """Brett 44 cm mit vier Eisendornen und Tellern; die Kerzen stehen auf z = 7,2."""
    q = random.Random(9); w = lambda a: 0 if fern else q.uniform(-a, a)
    X = (-22, 22) if fern else (-22, -21.6, -13, -5, 4, 13, 21.6, 22); t = []
    P = lambda x: rechteck(2, 3.95) if fern else [(a+w(.07), b+w(.1)) for a, b in fase(0, 0, 1.98-.25*(abs(x) == 22), 4-.3*(abs(x) == 22), .13)]
    t.append((um_x(loft([(x, P(x)) for x in X]))+' | move(0,0,2)', ('tafel4', 'brett', 22, 4, 4)))
    for x in (-15, -5, 5, 15):
        D = [(0, 3.6), (.55, 3.6), (.6, 6.5), (1.6, 6.6), (1.6, 7.2), (0, 7.2)] if fern else [(0, 3.4), (.5, 3.4), (.5, 4.2), (.72, 6.2), (1.1, 6.45), (1.6, 6.55), (1.68, 6.9), (1.55, 7.2), (0, 7.2)]
        t.append((dreh(D, 5 if fern else 9)+f' | move({x},0,0)', kasten('eisen', 3)))
    if not fern:
        for x in (-19.6, 19.6): t.append((um_y(platte(fase(x, 2.1, .22, .75, .3), 3.8, 4.12)), kasten('brett', 9)))
    return t


def lehrschrift(fern=False, schleife=True):
    """Pergamentrolle 23 cm lang, 5,5 cm dick, liegt längs Y, mit Lederriemen; oben die Schleife."""
    R = 2.75; r = .16; A = ('mantel', 'pergament', 'y', (0, R+r), 11.5, -11.5, 'spirale'); zm = R+r
    if fern:
        zm -= .115      # die flache Seite liegt auf
        t = [(um_h(loft([(-11.5, kreis(2.94, 8)), (11.5, kreis(2.94, 8))]))+f' | move(0,0,{zm})', A)]
        t.append((um_h(loft([(-.5, kreis(3.06, 8)), (.5, kreis(3.06, 8))]))+f' | move(0,0,{zm})', kasten('riemen', 9)))
        return t+([(f'icosphere(.8,subdiv=0) | scale(1.6,1.2,0.6) | move(0,0,{2*R+2*r+.2})', kasten('riemen', 9))] if schleife else [])
    q = random.Random(11); n = 52; W = 2.35; U = [2*pi*W*i/n for i in range(n+1)]; dick = .22
    def ra(a): return R-(a/(2*pi))*.62-.05*sin(a*1.7)*(a > 1)-.29*max(0, 1-a/1.1)**2      # die äußere Kante liegt an
    aussen = [(ra(a)*cos(a+1.75), ra(a)*sin(a+1.75)) for a in U]; innen = [((ra(a)-dick)*cos(a+1.75), (ra(a)-dick)*sin(a+1.75)) for a in U[::-1]]
    t = [(um_h(platte(aussen+innen, -11.5, 11.5))+f' | move(0,0,{zm})', A)]
    t.append((um_h(dreh([(0, -9.6), (1.45, -9.6), (1.45, 9.6), (0, 9.6)], 10))+f' | move(0,0,{zm})', kasten('pergament', 9)))      # Grund der Rolle, liegt innen im Dunkeln
    for y in (-.42, .28): t.append(strang('riemen', [((R+.02)*sin(a), y+.05*sin(2*a), zm+(R+.02)*cos(a)) for a in [2*pi*i/18 for i in range(18)]], .24, 4, True))
    if schleife:
        zo = 2*zm-.05
        t.append((f'sphere(.42,segs=7,rings=5) | scale(1,1.2,0.8) | move(0,-0.05,{zo+.05})', kasten('riemen', 5)))
        for s in (-1, 1): t.append(strang('riemen', [(0, -.05, zo+.1), (s*.8, .45, zo+.4), (s*1.7, 1.05, zo+.42), (s*2.45, 1.3, zo+.1), (s*2.75, .95, zo-.15), (s*2.4, .45, zo-.12), (s*1.6, .1, zo+.05), (s*.7, -.1, zo+.12)], .23, 4, True))
        for s, e in ((-1, 2.4), (1, 1.9)): t.append(strang('riemen', [(s*.1, -.15, zo+.05), (s*.7, -1.1, zo-.02), (s*e*.62, -e, zo-.22-.1*e)], .22, 4))
    return t


RISS = [(.86, .0), (.89, .055), (.885, .1), (.93, .125), (1.0, .175)]      # abgerissene Ecke rechts oben (u, v)
def hetzschrift(fern=False):
    """Ein Blatt billiges Papier 16 x 12 cm, zweimal gefaltet gewesen, eine Ecke abgerissen."""
    A = ('tafel', 'schrift', 'z', (-8, 8), (6, -6)); q = random.Random(21)
    if fern: return [(platte([(-8, -6), (8, -6), (8, 3.9), (5.8, 6), (-8, 6)], 0, .16), A)]
    X = [-8, -7.2, -5.8, -4.2, -2.6, -1, -.2, .6, 2, 3.4, 4.8, 5.76, 6.24, 6.9, 8]; U = {x: (q.uniform(-.14, .14), q.uniform(-.14, .14)) for x in X}
    hinten = lambda x: 6+U[x][1] if x < 5.77 else {6.24: 5.34, 6.9: 4.5, 8: 3.9}[x]
    st = []
    for x in X:       # Unterseite eben, oben der Falz als feiner Grat
        a, b = -6+U[x][0], hinten(x); Y = [a, a+.35, -2.6, -.25, .15, 2.4, b-.3, b]; h = [.05 if i in (0, 7) else .11+.05*(i in (3, 4))+.05*(x in (-.2, .6))+q.uniform(-.012, .012) for i in range(8)]
        st.append((x, [(0, a), (0, b)]+[(-z, y) for y, z in zip(Y[::-1], h[::-1])]))
    return [(um_x(loft(st)), A)]


def _buch(L, B, H, td, fern, blattname, deckel, bogen):
    """Buch, Rücken bei -X, Schnitt mit Schließe bei +X; L = Länge längs Y, B = Breite, H = Dicke ohne Beschläge, td = Deckel."""
    b, l = B/2, L/2; n = 3 if fern else 8; xr = -b+bogen
    def C(o):
        A = [(xr-(bogen-o)*sin(pi*i/n), H/2-(H/2-o)*cos(pi*i/n)) for i in range(n+1)]; i = td-o*.6
        I = [(xr-(bogen-td)*sin(pi*k/n), H/2+(H/2-i)*cos(pi*k/n)) for k in range(n+1)]
        return [(b-o-.12, o), *A, (b-o-.12, H-o), (b-o, H-o-.12), (b-o, H-i), *I, (b-o, i), (b-o, o+.12)]
    if fern: return [(um_y(loft([(y, [(b, 0), *[(xr-bogen*sin(pi*i/3), H/2-H/2*cos(pi*i/3)) for i in range(4)], (b, H)][::-1]) for y in (-l, 0, l)])), ('buch', L, B, H, True))]
    t = [(um_y(loft([(-l, C(.12)), (-l+.18, C(0)), (-l/2, C(0)), (0, C(0)), (l/2, C(0)), (l-.18, C(0)), (l, C(.12))])), ('buch', L, B, H, False))]
    q = random.Random(L); s = .32      # Buchblock: leicht gewellter Schnitt, eine Spur kleiner als die Deckel
    k = 5; Z = [td-.05+(H-2*td+.1)*i/k for i in range(k+1)]
    t.append((loft([(z, [(x+q.uniform(-.05, .05), y+q.uniform(-.05, .05)) for x, y in rechteck((b-s-xr)/2, l-s, (b-s+xr)/2, 0)]) for z in Z]), ('quader', blattname, blattname, (b, l, td, H-td))))
    return t


def buckel(x, y, z, r, h, streifen='nagel'): return (dreh([(0, -.1), (r*.96, -.1), (r, h*.3), (r*.72, h*.8), (0, h)], 9)+f' | move({x},{y},{z})', ('tafel', streifen, 'z', (x-r, x+r), (y+r, y-r)))


def psalter(fern=False):
    """Psalter 20 x 14 x 5,5 cm: rotbraunes Leder, drei Bünde, vier Nägel, zwei Messingschließen. Auf den Nägeln liegt das nächste Buch."""
    H = 5.15; t = _buch(20, 14, H, .6, fern, 'blatt', 'deckel', 1.5)
    N = [(x, y) for x in (-5.1, 6.35) for y in (-9.3, 9.3)]
    if fern: return t+[(platte(rechteck(.55, .55, x, y), H-.05, H+.35), kasten('messing', 3)) for x, y in N]+[(um_y(platte([(3, H-.1), (3, H+.3), (7.25, H+.3), (7.25, .8), (6.5, .8), (6.5, H-.1)], y-.7, y+.7)), kasten('bund', 9)) for y in (-4.6, 4.6)]
    for y in (-5.6, 0, 5.6):       # Bünde
        P = [(-5.5-1.6*sin(w), y, H/2-(H/2-.02)*cos(w)) for w in [pi*(1/6+i/9*2/3) for i in range(10)]]; P = [(-4.9, y, .4)]+P+[(-4.9, y, H-.4)]
        t.append((bahn(kreis(.34, 6), P), ('stange', 'bund', P, (-1, 0, 0))))
    for x, y in N: t.append(buckel(x, y, H, .55, .35))
    klee = [(-.1, -.4), (.42, -.42), (.38, -.85), (.7, -1.12), (1.06, -1.0), (1.18, -.6), (1.55, -.5), (1.85, -.2), (1.85, .2), (1.55, .5), (1.18, .6), (1.06, 1.0), (.7, 1.12), (.38, .85), (.42, .42), (-.1, .4)]
    for y in (-4.6, 4.6):       # Riemen um den Vorderschnitt, Kleeblatt, Scharnier, Zunge
        t.append((um_y(platte([(3.9, H-.05), (3.9, H+.14), (7.0, H+.14), (7.3, H-.1), (7.36, H-.5), (7.36, .75), (7.12, .75), (7.12, H-.6), (6.9, H-.1)], y-.62, y+.62)), kasten('bund', 9)))
        t.append((platte([(3.1-a, y+c) for a, c in klee][::-1], H-.05, H+.16), kasten('messing', 3)))
        t.append((um_y(dreh([(0, -.62), (.2, -.62), (.2, .62), (0, .62)], 7))+f' | move(3.3,{y},{H+.13})', kasten('messing', 3)))
        t.append((platte([(3.4, y-.36), (4.7, y-.42), (5.1, y-.2), (5.8, y-.3), (6.1, y), (5.8, y+.3), (5.1, y+.2), (4.7, y+.42), (3.4, y+.36)], H+.08, H+.27), kasten('messing', 3)))
        t.append((um_x(platte(fase(-1.5, y, .75, .62, .3), 7.2, 7.5)), kasten('messing', 3)))
    return t


def stundenbuch(fern=False):
    """Stundenbuch 16 x 10 x 5 cm: blauer Samt, Goldschnitt, durchbrochene vergoldete Ecken, eine Schließe, rotes Leseband nach vorn."""
    H = 4.8; XE = {1: 5.03, -1: 4.0}; t = _buch(16, 10, H, .5, fern, 'blatt', 'deckel', 1.3)
    ecke = [(0, 0), (2.75, 0), (2.7, .42), (2.05, .75), (1.9, 1.2), (1.75, 1.95), (1.15, 2.2), (.85, 2.75), (.4, 3.4), (0, 3.45)]; loch = ([(.5, .45), (1.75, .42), (1.35, .95)], [(.42, 1.0), (1.0, 1.55), (.42, 2.5)])
    band = [(-1.6, -7.2, 2.5), (-1.7, -8.15, 2.45), (-1.9, -8.5, 1.5), (-2.1, -9.0, .5), (-2.5, -9.8, .2), (-3.1, -11, .16)]
    if fern:
        t += [(platte([(a*(XE[a]-x), c*(8.02-y)) for x, y in ((0, 0), (2.75, 0), (0, 3.4))][::a*c], H-.05, H+.2), kasten('gold', 3)) for a in (-1, 1) for c in (-1, 1)]
        t.append((um_y(platte([(2.4, H-.1), (2.4, H+.2), (5.3, H+.2), (5.3, .8), (4.6, .8), (4.6, H-.1)], -.6, 1)), kasten('gold', 3)))
        return t+[(um_x(loft([(x, [(-z, y) for _, y, z in ((0, -7.95, 2.45), band[3], band[5])]+[(-z-.15, y-.1) for _, y, z in (band[5], band[3], (0, -7.95, 2.45))]) for x in (-2.9, -1.7)])), kasten('band', 4))]
    for a in (-1, 1):
        for c in (-1, 1):
            f = lambda P: [(a*(XE[a]-x), c*(8.03-y)) for x, y in P][::a*c]
            t.append((platte(f(ecke), H-.05, H+.17)+''.join(f' | cut({platte(f(P), H-.2, H+.3)})' for P in loch), ('ecke', a, c)))
            t.append((f'sphere(.3,segs=7,rings=5) | scale(1,1,0.75) | move({a*(XE[a]-.31):.3f},{c*7.72},{H+.08})', kasten('gold', 3)))
    y = -.35; S = ('tafel', 'schliesse', 'z', (.9, 4.1), (y+1.45, y-1.45))
    t.append((platte([(.9, y), (1.35, y-.3), (1.7, y-.95), (2.5, y-1.35), (3.5, y-1.25), (4.1, y-1.3), (4.1, y+1.3), (3.5, y+1.25), (2.5, y+1.35), (1.7, y+.95), (1.35, y+.3)], H-.05, H+.17), S))
    t.append((um_y(dreh([(0, -1.35), (.24, -1.35), (.24, -.5), (.2, -.45), (.2, .45), (.24, .5), (.24, 1.35), (0, 1.35)], 8))+f' | move(4.25,{y},{H+.1})', kasten('gold', 3)))
    t.append((um_y(platte([(4.2, H-.04), (4.2, H+.12), (4.95, H+.1), (5.3, H-.3), (5.36, H-.8), (5.3, .7), (5.1, .7), (5.14, H-.8), (4.9, H-.15)], -y-.85, -y+.85)), kasten('gold', 3)))
    st = []
    for (x, yy, z), k in zip(band, (0, 1, 2, 3, 4, 5)):       # Band: Querschnitt längs des Laufs
        a, e = band[max(0, k-1)], band[min(5, k+1)]; ty, tz = e[1]-a[1], e[2]-a[2]; m = math.hypot(ty, tz); st.append((x, yy, z, -tz/m*.07, ty/m*.07))
    ob = [(x, y+p, z+r) for x, y, z, p, r in st]; un = [(x, y-p, z-r) for x, y, z, p, r in st]
    prof = lambda w: [(-(z), y) for _, y, z in ob]+[(-(z), y) for _, y, z in un[::-1]]
    t.append((um_x(loft([(-.62, prof(0)), (0, prof(0)), (.62, prof(0))]))+' | move(-2.1,0,0)', ('tafel', 'band', 'lauf', (-7.2, -11), (-2.72, -1.48))))
    return t


# ---------------------------------------------------------------- Reliquiar
HB, HT, Z0, Z1, HD, HF, TR = 10.6, 5.2, 4.9, 14.4, 11.6, 21.2, 6.5      # Haus halbe Breite und Tiefe, Unterkante, Traufe, Dach halbe Länge, First, Traufe Tiefe
DL = math.hypot(TR, HF-Z1); DW = math.degrees(math.atan2(HF-Z1, TR))
def fr(p): u, v = zurueck(FRONT, p); return (u-.5)*2*HB, Z1-v*(Z1-Z0)
def da(p): u, v = zurueck(DACH, p); return (u-.5)*2*HD, (1-v)*DL
def se(p): u, v = zurueck(SEITE, p); return (u-.5)*2*HT, HF-v*(HF-Z0)
EICHE = [(0, .1), (.15, .2), (.21, .64), (.37, .34), (.5, 1), (.7, .42), (1, 0)]
def laub(f, fuss, spitze, w):
    a, b = f(fuss), f(spitze); d = (b[0]-a[0], b[1]-a[1]); l = math.hypot(*d); e = (d[0]/l, d[1]/l); k = w*.0285/2
    return [(a[0]+d[0]*s-e[1]*q*k*z, a[1]+d[1]*s+e[0]*q*k*z) for z, P in ((-1, EICHE), (1, EICHE[-2::-1])) for s, q in P]
L_FRONT = [((378, 606), (377, 503), 58), ((370, 668), (413, 602), 40), ((368, 665), (343, 604), 34), ((352, 742), (413, 686), 36),
           ((497, 606), (496, 503), 56), ((482, 668), (524, 604), 40), ((480, 665), (462, 608), 32), ((468, 742), (522, 696), 34),
           ((655, 566), (655, 470), 88), ((648, 625), (584, 566), 50), ((662, 625), (727, 562), 50), ((648, 705), (582, 648), 50), ((662, 705), (725, 648), 50),
           ((838, 606), (838, 503), 58), ((846, 668), (805, 610), 42), ((850, 665), (872, 612), 34), ((868, 742), (805, 696), 36),
           ((953, 606), (953, 503), 58), ((942, 668), (985, 604), 42), ((938, 665), (920, 610), 34), ((925, 742), (984, 698), 36)]
STIELE = [[(378, 610), (372, 670), (350, 746)], [(497, 610), (483, 670), (466, 746)], [(655, 570), (655, 746)], [(838, 610), (848, 670), (872, 746)], [(953, 610), (940, 670), (922, 746)]]
L_DACH = [((452, 326), (516, 206), 94), ((436, 332), (380, 312), 42), ((466, 330), (543, 294), 47), ((688, 312), (750, 202), 99), ((662, 326), (596, 312), 45), ((708, 322), (797, 292), 50),
          ((928, 318), (988, 186), 99), ((906, 330), (855, 308), 42), ((944, 326), (1023, 290), 47)]
STEINE_D = [((427, 360), 'rot'), ((671, 347), 'blau'), ((914, 356), 'rot')]
L_SEITE = [((1128, 484), (1127, 348), 66), ((1122, 566), (1076, 480), 46), ((1134, 566), (1174, 478), 46), ((1122, 662), (1070, 586), 46), ((1134, 662), (1181, 574), 46), ((1122, 738), (1080, 690), 34), ((1134, 736), (1172, 684), 34)]
SAEULEN = (313, 437, 543, 778, 896, 1013)


def spitzbogen(x0, x1, zs, zt, n):
    """Weg von (x0, zs) über die Spitze (Mitte, zt) nach (x1, zs), zwei Kreisbögen."""
    w, h = (x1-x0)/2, zt-zs; r = (w*w+h*h)/2/w; a = math.asin(min(1, h/r)); L = [(x0+r-r*cos(a*i/n), zs+r*sin(a*i/n)) for i in range(n+1)]; return L+[(x0+x1-x, z) for x, z in L[-2::-1]]


def reliquiar(fern=False):
    """Vergoldetes Häuschen 24 x 13 x 24 cm: Säulen, Spitzbögen, Eichenlaub, runde Steine, Laubkamm. Kein Kreuz, keine Figuren (KB-2)."""
    F, S, D, G = ('tafel', 'front', 'y', (-HB, HB), (Z1, Z0)), ('tafel', 'seite', 'x', (-HT, HT), (HF, Z0)), ('dachbild',), kasten('gold', 9); H2 = ' | rot(0,0,180)'
    H = ('haus',); t = []
    t.append((loft([(z, rechteck(HB+a, HT+a)) for z, a in (((2.6, .6), (4.9, .6)) if fern else ((2.5, .5), (2.65, .75), (3.0, .75), (3.12, .4), (4.42, .4), (4.55, .75), (4.8, .75), (4.95, .3)))]), ('sockel',)))
    t.append((loft([(4.8, rechteck(HB, HT)), (Z1+.2, rechteck(HB, HT))]), H))
    t.append((um_x(platte([(-Z1-.05, -TR), (-HF, 0), (-Z1-.05, TR), (-Z1+.3, TR-.35), (-Z1+.3, -TR+.35)], -HD+.35, HD-.35)), ('haus',)))
    for a in (-1, 1):
        for b in (-1, 1):       # Füße, unten nach außen geschwungen
            Zf = ((0, 1.0, .55), (.45, 1.0, .5), (1.5, .75, .1), (2.6, 1.35, -.5)) if not fern else ((0, 1.0, .5), (2.7, 1.15, -.2))
            t.append((loft([(z, rechteck(r, r, a*(HB-.35+v), b*(HT-.35+v))) for z, r, v in Zf]), kasten('fuss', 3)))
    if fern:
        for s in (-1, 1): t.append((platte(rechteck(.35, .35, s*(HD-.6), 0), HF-.4, 24), G))
        return t+[(um_y(platte([(-HD+.6, HF-.3), (HD-.6, HF-.3), (7, 22.4), (5.2, 23.3), (3.4, 22.2), (1.6, 22.2), (0, 23.4), (-1.6, 22.2), (-3.4, 22.2), (-5.2, 23.3), (-7, 22.4)], -.18, .18)), G)]
    def vorne(p, z0, z1, m, art=F): t.append((um_y(platte(p, z0, z1))+m, art))
    for m in ('', H2):
        zs, zu = fr((543, 505))[1], fr((543, 768))[1]
        X = [fr((x, 600))[0] for x in SAEULEN]; X = [(a-b)/2 for a, b in zip(X, X[::-1])]
        tuer = [(X[2]+.45, zu+.05), (X[3]-.45, zu+.05)]+[(x*.86, z) for x, z in spitzbogen(X[2], X[3], zs, Z1-.35, 3)[::-1]]
        vorne(tuer, HT-.1, HT+.12, m)
        for i, (a, b) in enumerate(zip(X, X[1:])):
            P = spitzbogen(a, b, zs, Z1-.12-(.1 if i != 2 else 0), 4 if i == 2 else 3); r = .26 if i == 2 else .2
            t.append((bahn(kreis(r, 4), [(x, -HT-.16, z) for x, z in P])+m, F))
        for x in X:
            t.append((dreh([(0, zu-.1), (.52, zu-.1), (.5, zu+.4), (.28, zu+.8), (.28, zs-1.3), (.42, zs-1.15), (.3, zs-.9), (.58, zs-.1), (.56, zs+.15), (0, zs+.15)], 6)+f' | move({x},{-HT-.2},0)'+m, F))
        for l in L_FRONT:
            h = .3 if 540 < l[0][0] < 760 else .2; vorne(laub(fr, *l), HT-.1, HT+h, m)
        for l in STIELE:
            h = HT+(.14 if 540 < l[0][0] < 760 else .02); P = [(fr(p)[0], -h, fr(p)[1]) for p in l]; t.append((bahn(kreis(.13, 3), P)+m, F))
        # Dach: Rahmen, drei Bögen, Laub, Steine
        um = f' | rot({DW:.3f},0,0) | move(0,{-TR},{Z1})'+m
        for l in L_DACH: t.append((platte(laub(da, *l), -.1, .24)+um, D))
        for a, b, zt, xm in ((335, 512, 178, 522), (512, 785, 170, 752), (785, 1000, 160, 985)):
            u0, u1 = da((a, 392))[0], da((b, 392))[0]; P = spitzbogen(max(u0, -HD+.6), min(u1, HD-.6), 2.2, DL-.75, 3); P = [(P[0][0], .3)]+P+[(P[-1][0], .3)]
            t.append((bahn(kreis(.2, 4), [(x, y, .08) for x, y in P])+um, D))
        for p, c in STEINE_D:
            x, y = da(p); t += [(dreh([(0, -.1), (.86, -.1), (.86, .16), (.68, .3), (0, .3)], 9)+f' | move({x:.3f},{y:.3f},0)'+um, G), (f'sphere(.62,segs=8,rings=6) | scale(1,1,0.7) | move({x:.3f},{y:.3f},0.3)'+um, ('stein', c, m, x))]
        t.append((bahn([(-.3, -.22), (.3, -.22), (.3, .22), (-.3, .22)], [(-HD, -TR+.1, Z1), (HD, -TR+.1, Z1)])+m, G))
        for x, c in ((-9.6, 'rot'), (0, 'blau'), (9.6, 'rot')):       # Steine am Sockel
            t += [(um_y(dreh([(0, 0), (.8, 0), (.8, .3), (.64, .42), (0, .42)], 9))+f' | move({x},{-HT-.35},3.77)'+m, G), (f'sphere(.58,segs=8,rings=6) | scale(1,0.7,1) | move({x},{-HT-.75},3.77)'+m, ('stein_v', c, m, x))]
        for s in (-1, 1):       # Ranken zwischen den Steinen
            P = [(s*1.0, 3.6), (s*2.6, 4.1), (s*4.2, 3.95), (s*5.8, 3.45), (s*7.6, 3.6)]; t.append((bahn(kreis(.16, 4), [(x, -HT-.42, z) for x, z in P], ende=.4)+m, G))
            for f, sp, w in (((s*3.4, 4.0), (s*5.2, 4.3), 36), ((s*4.6, 3.8), (s*2.9, 3.35), 34), ((s*6.0, 3.5), (s*7.4, 4.1), 30)): vorne(laub(lambda p: p, f, sp, w), HT+.3, HT+.58, m, G)
        # Giebelseiten
        q = m+' | rot(0,0,90)'
        for l in L_SEITE: t.append((um_y(platte(laub(se, *l), HB-.1, HB+.2))+q, S))
        t.append((bahn(kreis(.12, 3), [(0, -HB-.02, se((1128, 490))[1]), (0, -HB-.02, Z0+.2)])+q, S)); P = spitzbogen(-HT+.5, HT-.5, se((1128, 500))[1], se((1128, 306))[1], 4)
        t.append((bahn(kreis(.24, 4), [(P[0][0], -HB-.12, Z0+.1)]+[(x, -HB-.12, z) for x, z in P]+[(P[-1][0], -HB-.12, Z0+.1)])+q, S))
        for s in (-1, 1): t.append((bahn([(-.3, -.26), (.3, -.26), (.3, .26), (-.3, .26)], [(s*(TR+.05), -HD+.05, Z1-.15), (0, -HD+.05, HF+.05)])+q, G))
    for z in (6.4, 10.4): t.append((dreh([(0, z-.55), (.24, z-.55), (.24, z+.55), (0, z+.55)], 7)+f' | move({X[2]+.42:.3f},{-HT-.28},0)', G))
    xs = X[3]-.55; t.append((um_y(platte(fase(xs, 7.4, .55, .6, .2), HT+.25, HT+.7)), G))
    t.append(strang('gold', [(xs-.32, -HT-.48, 7.9), (xs-.32, -HT-.48, 8.7), (xs, -HT-.48, 9.05), (xs+.32, -HT-.48, 8.7), (xs+.32, -HT-.48, 7.9)], .1, 4)); t.append((um_y(platte(fase(xs, 8.95, .2, .2, .3), HT-.1, HT+.62)), G))
    # Laubkamm auf dem First
    t.append((bahn([(-.24, -.2), (.24, -.2), (.24, .2), (-.24, .2)], [(-HD, 0, HF+.1), (HD, 0, HF+.1)]), G))
    for s in (-1, 1): t.append((dreh([(0, HF-.3), (.34, HF-.3), (.34, HF+.9), (.52, HF+1.2), (.3, HF+1.45), (.38, HF+1.7), (.58, HF+2.05), (.52, HF+2.45), (.28, 24), (0, 24)], 7)+f' | move({s*(HD-.4)},0,0)', G))
    e = lambda p: p
    for x in (-5.3, 0, 5.3):
        t.append((um_y(platte(laub(e, (x, HF+.2), (x, 23.5), 62), -.14, .14)), kasten('laub', 4)))
        for s in (-1, 1): t.append((um_y(platte(laub(e, (x+s*.55, HF+.22), (x+s*2.0, HF+1.35), 40), -.12, .12)), kasten('laub', 4)))
    for x in (-8.6, -2.65, 2.65, 8.6): t.append(strang('gold', [(x+(1.0+.1*abs(x)/9)*cos(a), 0, HF+.8+.62*sin(a)) for a in [2*pi*i/10 for i in range(10)]], .17, 4, True))
    return t


def alle():
    def k(name, f, *a): return [(name, f(False, *a), None), (name+'_Fern', f(True, *a), None)]
    return dict(papier=k('Papier', papier), kerze=k('Kerze', kerze)+k('Kerzenbuendel', buendel)+k('Dornbrett', dornbrett), lehrschrift=k('Lehrschrift', lehrschrift)+k('Lehrschrift_Unten', lehrschrift, False),
                hetzschrift=k('Hetzschrift', hetzschrift), psalter=k('Psalter', psalter), stundenbuch=k('Stundenbuch', stundenbuch), reliquiar=k('Reliquiar', reliquiar))


def szenen(): return {w: [f'k{ki}_t{ti} = {t[0]}' for ki, k in enumerate(K) for ti, t in enumerate(k[1])] for w, K in alle().items()}


def zuordnen(P, N, C, a, LAGE, np):
    art = a[0]; n = len(P); x, y, z = P.T; name = np.empty(n, object); u = np.zeros(n); v = np.zeros(n); ganz = np.ones(n, bool); tri = lambda q: np.abs((q+1) % 2-1)
    def setze(m, s, uu, vv): name[m] = s; u[m] = np.clip(np.broadcast_to(uu, n)[m], 0, 1); v[m] = np.clip(np.broadcast_to(vv, n)[m], 0, 1)
    def bild(m, s, h, r0, r1, w, t0, t1): setze(m, s, (h-r0)/(r1-r0), (w-t0)/(t1-t0))
    vz = np.where(C[:, 1] < 0, 1., -1.); sz = np.where(C[:, 0] > 0, 1., -1.)
    if art == 'tafel':
        _, s, achse, (u0, u1), (v0, v1) = a
        if achse == 'lauf': bild(ganz, s, y-z*0, u0, u1, x, v0, v1)
        else: bild(ganz, s, {'y': x*vz, 'x': y*sz, 'z': x}[achse], u0, u1, y if achse == 'z' else z, v0, v1)
    elif art == 'tafel4':      # Vierkant längs X
        _, s, l, t, h = a; setze(ganz, s, x/l/2+.5, np.where(np.abs(N[:, 1]) > .7, 1-z/h, y/t/2+.5)); m = np.abs(N[:, 0]) > .8; setze(m, s, tri(y/22+.4), 1-z/h)
    elif art == 'quader':
        _, o, s, (b, t, z0, z1) = a; k = np.abs(N[:, 0]) > np.abs(N[:, 1]); h = np.where(k, y/t, x/b); f = np.abs(x).min() > b/2; setze(ganz, s, h/2+.5 if f else tri(h*np.where(k, t/b, 1)), 1-(z-z0)/(z1-z0)); m = np.abs(N[:, 2]) > .9; setze(m, o, x/b/2+.5 if f else 1-np.abs(x)/b, y/t/2+.5 if f else 1-np.abs(y)/t)      # f = nur Eckpunkte am Rand, dann ohne Spiegelung
    elif art == 'mantel':
        _, s, achse, (p, q), q0, q1, ende = a; l = z if achse == 'z' else y; w = np.arctan2(x-p, -(y-q) if achse == 'z' else z-q)/pi; setze(ganz, s, (l-q0)/(q1-q0), tri(w+.5))
        if ende == 'kuppe': m = (C[:, 2] if achse == 'z' else C[:, 1]) > q0-1.6; setze(m, 'kuppe', 1-(l-q0+1.6)/1.6, tri(w+.5))
        elif ende: m = np.abs(N[:, 1]) > .8; r = 2.9; setze(m, ende, (x-p)/r/2+.5, .5-(z-q)/r/2)
        if achse == 'z' or ende != 'spirale': m = (np.abs(N[:, 2]) if achse == 'z' else np.abs(N[:, 1])) > .95; setze(m, s, tri(x/9+.9), tri((y if achse == 'z' else z)/2.6))
    elif art == 'buch':
        _, L, B, H, fern = a; psalter = 'ruecken' in LAGE; s = 'ruecken' if psalter else 'samt'; r = 'bund' if psalter else 'samt'
        setze(ganz, s, tri((y/L+.5)*(2 if fern else 4)), 1-z/H); m = (np.abs(N[:, 0]) > .8) & (C[:, 0] > 0) | (np.abs(N[:, 1]) > .8); setze(m, r, tri(np.where(np.abs(N[:, 1]) > .8, x, y)/7), tri(z/1.2))
        m = (np.abs(N[:, 2]) > .9) & ((C[:, 2] > H-.05) | (C[:, 2] < .05))
        if psalter: setze(m, 'deckel', 1-np.abs(y)/L*2, .5-x/B)
        else: setze(m, 'deckel', x/B+.5, np.abs(y)/L*2)
        if fern:       # massiver Block: Schnitt in der Mitte der Dicke, Deckel als Streifen oben und unten
            m = (np.abs(N[:, 1]) > .8) | (N[:, 0] > .8); setze(m, 'blatt', tri(np.where(np.abs(N[:, 1]) > .8, x, y)/L*2), 1-z/H)
    elif art == 'ecke': setze(ganz, 'ecke', ((5.03 if a[1] > 0 else 4.0)-a[1]*x)/2.95, (8.03-a[2]*y)/3.65)
    elif art == 'haus':
        k = np.abs(N[:, 0]) > .7; bild(~k, 'front', x*vz, -HB, HB, z, Z1, Z0); bild(k, 'seite', y*sz, -HT, HT, z, HF, Z0); m = N[:, 2] > .4; o = a[0] and np.abs(C[:, 1]) < TR
        s = ((TR-np.abs(y))*TR+(z-Z1)*(HF-Z1))/DL; setze(m & o, 'dach', x*vz/HD/2+.5, 1-s/DL)
    elif art == 'dachbild': s = ((TR-np.abs(y))*TR+(z-Z1)*(HF-Z1))/DL; setze(ganz, 'dach', x*vz/HD/2+.5, 1-s/DL)
    elif art == 'sockel': k = np.abs(N[:, 0]) > .7; setze(ganz, 'sockel', np.where(k, y*sz, x*vz)/(HB+.75)/2+.5, 1-(z-2.5)/2.45); m = np.abs(N[:, 2]) > .8; setze(m, 'gold', tri(x/9), tri(y/2))
    elif art in ('stein', 'stein_v'):
        xm = a[3]*(-1 if a[2] else 1); h = z-C[:, 2]*0
        if art == 'stein_v': setze(ganz, a[1], (x-xm)*vz/1.2+.5, .5-(z-3.77)/1.2)
        else: s = ((TR-np.abs(y))*TR+(z-Z1)*(HF-Z1))/DL; sm = (s.max()+s.min())/2; setze(ganz, a[1], (x-xm)*vz/1.3+.5, .5-(s-sm)/1.3)
    else: return holz_zuordnen(P, N, C, a, LAGE, np)
    return name, u, v


if __name__ == '__main__': bauen(*sys.argv[1:3], szenen())
