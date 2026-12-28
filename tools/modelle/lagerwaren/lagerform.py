"""Lager der Marktstände: ein gemeinsamer Satz Behälter, der kleine Karren und die Feuerstelle (Formen für Sculta).

Farbe, Verschattung und Export macht ../schmiedewaren/bau.py --satz=lager; alles kommt in eine Datei mit einem Farbbild.
Maße in Zentimetern, X quer, Y Tiefe (vorn = -Y), Z hoch, Ursprung unten in der Mitte. Der Karren liegt längs X, die Holme zeigen nach +X.
Zuordnung der Farbe (alles Übrige in ../speiswaren/speisform.py):
  ('brett', streifen, achse, mitte, größe, länge, versatz)   Maserung entlang der Achse, jede Seite zeigt eine ganze Brettbreite
  ('daube', liegt)        drei Dauben im Wechsel; liegt = Höhe der Fassachse oder None
  ('rundum', streifen, z0, z1)    Bild von vorn, hinten gespiegelt
  ('plan', streifen, b, t)        von oben, gespiegelt fortgesetzt
  ('felge', y, z)         Bild rings um das Rad
Aufruf: python3 lagerform.py <sculta> <ablage>; jeder Lauf legt darin einen neuen Ordner an (letzte Zeile FORMORDNER …)
"""
import math, os, random, sys
sys.dont_write_bytecode = True
HIER = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HIER]+[os.path.join(HIER, '..', w) for w in ('schmiedewaren', 'holzwaren', 'arzneiwaren', 'speiswaren')]
from form import bahn, bauen, dreh, exportiert, fertig, kreis, loft, oval, platte, um_x, um_y, pi, sin, cos  # noqa: E402,F401
import speisform  # noqa: E402

STOFF = 'Lagerware_'
WEITE = dict(lager=.12)
WEICH = ('rundum', 'plan', 'korb', 'feld1', 'feld2', 'topf')
VERDECKT = ('lager',); RAND_INNEN = dict(lager=1e-5)


def ort(t, x, y, z): return t+f' | move({x:.3f},{y:.3f},{z:.3f})'
_n = [0]
def diele(x0, x1, y0, y1, z0, z1, achse, s, fern=False, L=80, kante=.45):
    """Brett mit gebrochenen Kanten; jedes trägt ein anderes Stück der Maserung."""
    b, t, h = x1-x0, y1-y0, z1-z0; c = ((x0+x1)/2, (y0+y1)/2, (z0+z1)/2); _n[0] += 1
    return (ort(f'box({b:.3f},{t:.3f},{h:.3f})'+('' if fern or not kante else f' | bevel(all,{kante})'), *c), ('brett', s, achse, c, (b, t, h), L, (_n[0]*.37) % 1))
def nagel(x, y, z, r=.9, d=.55, zu='y-'):
    """Geschmiedeter Nagelkopf auf einer Fläche."""
    t = dreh([(0, -.3), (r, -.3), (r*.75, d*.7), (0, d)], 6); t += {'y-': ' | rot(90,0,0)', 'y+': ' | rot(-90,0,0)', 'z+': '', 'x+': ' | rot(0,90,0)', 'x-': ' | rot(0,-90,0)'}[zu]
    return (ort(t, x, y, z), ('kasten', 'eisen', 8))
def halme(q, n, flaeche, z, L=(9, 16), r=.16):
    """Einzelne Halme, die halb in der Strohfläche liegen."""
    t = []
    for _ in range(n):
        x, y = flaeche(q); w = q.uniform(0, 2*pi); l = q.uniform(*L)/2; k = q.uniform(-.12, .22); h = z(x, y)
        a, b = (x-l*cos(w), y-l*sin(w), h-l*k+.1), (x+l*cos(w), y+l*sin(w), h+l*k+.1); t.append((bahn(kreis(r, 3), [a, b]), ('stange', 'stroh', [a, b], (0, 0, 1))))
    return t


# ---------------------------------------------------------------- Kiste
def kiste(fern=False):
    """Bretterkiste 78 x 62 x 42 cm mit Eckleisten, zwei Bändern und Schloss; auf 71 % verkleinert ist sie die kleine Kiste."""
    if fern: return [diele(-37.4, 37.4, -29.6, 29.6, 0, 37.4, 0, 'kb1', True), diele(-39, 39, -31, 31, 37.4, 42, 0, 'kb3', True), *[diele(x-2.6, x+2.6, -31.4, 31.4, 2, 42.5, 2, 'band', True) for x in (-23, 23)], diele(-6, 6, -30.6, -29, 19, 33, 0, 'schloss', True)]
    t = [diele(-36, 36, -28, 28, .4, 2.6, 0, 'kb3')]
    for i, (z0, z1) in enumerate(((0, 6.6), (6.8, 17.6), (17.8, 27.0), (27.2, 37.2))):
        for y in (-1, 1): t.append(diele(-37, 37, *sorted((y*29.2, y*27)), z0, z1, 0, ('kb2', 'kb1', 'kb3', 'kb1')[i]))
        for x in (-1, 1): t.append(diele(*sorted((x*37, x*34.8)), -27, 27, z0, z1, 1, ('kb2', 'kb3', 'kb1', 'kb3')[i]))
    for x in (-1, 1):
        for y in (-1, 1):
            t += [diele(*sorted((x*37.6, x*32.2)), *sorted((y*30.3, y*29)), 0, 37, 2, 'leiste', L=37), diele(*sorted((x*38.1, x*36.8)), *sorted((y*30.3, y*25)), 0, 37, 2, 'leiste', L=37)]
    for i, (y0, y1) in enumerate(((-31, -10.6), (-10.4, 10.4), (10.6, 31))): t.append(diele(-39, 39, y0, y1, 37.2, 41.8, 0, ('kb1', 'kb3', 'kb1')[i], kante=.7))
    for x in (-23, 23):       # Bänder laufen vorn hoch, über den Deckel und hinten herunter
        for y in (-1, 1): t += [diele(x-2.4, x+2.4, *sorted((y*29.9, y*29)), .6, 36.8, 2, 'band', L=37, kante=.2), diele(x-2.4, x+2.4, *sorted((y*31.6, y*30.7)), 36.6, 42.5, 2, 'band', L=37, kante=.2)]
        t.append(diele(x-2.4, x+2.4, -31.6, 31.6, 41.7, 42.5, 1, 'band', L=37, kante=.2))
        for z in (4, 14, 24, 33): t.append(nagel(x, -29.9, z))
        for y in (-24, -8, 8, 24): t.append(nagel(x, y, 42.5, zu='z+'))
    t += [diele(-6, 6, -30.4, -29.1, 17, 32, 0, 'schloss', kante=.25), diele(-2.4, 2.4, -31.9, -30.2, 30, 41, 2, 'band', L=37, kante=.3), (ort(um_x(dreh([(0, -4.5), (1, -4.5), (1, 4.5), (0, 4.5)], 8)), 0, -31.5, 40.6), ('kasten', 'eisen', 12))]
    for x in (-1, 1):
        P = [(x*36.8, -7, 26), (x*39, -7, 25.4), (x*39.6, -6.4, 20), (x*39.6, 0, 18.6), (x*39.6, 6.4, 20), (x*39, 7, 25.4), (x*36.8, 7, 26)]; t.append((bahn(kreis(.65, 5), P), ('stange', 'eisen', P, None)))
    return t


# ---------------------------------------------------------------- Fass
PROFIL = [(0, 19.0), (5, 20.4), (16, 22.0), (30, 22.6), (44, 22.0), (55, 20.4), (60, 19.0)]
def bauch(z):
    for (a, r), (b, q) in zip(PROFIL, PROFIL[1:]):
        if a <= z <= b: return r+(q-r)*(z-a)/(b-a)


def fassleib(unten, oben, fern):
    """Dauben mit Fuge; unten und oben = Tiefe, um die der Boden zurückspringt. Achse Z, 60 cm lang."""
    n = 12 if fern else 32; s = lambda r: [(r*(1 if fern or i % 2 else .982)*cos(2*pi*i/n), r*(1 if fern or i % 2 else .982)*sin(2*pi*i/n)) for i in range(n)]
    P = [PROFIL[0], PROFIL[3], PROFIL[6]] if fern else PROFIL; S = [(z, s(r)) for z, r in P]
    k = 10 if fern else 16; mulde = lambda z0, z1: f' | cut({loft([(z0, kreis(17.5, k)), (z1, kreis(17.5, k))])})'
    return loft(S)+(mulde(60-oben, 61) if oben else '')+(mulde(-1, unten) if unten else '')


def reifen(fern):
    t = []
    for z in ((4.6,), (55.4,)) if fern else ((3.1,), (5.7,), (54.3,), (56.9,)):
        z = z[0]
        if fern: r = bauch(z)+.7; t.append((loft([(z-2.6, kreis(r, 12)), (z+2.6, kreis(r, 12))]), ('stangenring', z))); continue
        r = bauch(z)+.35; P = [(r*cos(2*pi*i/20), r*sin(2*pi*i/20), z) for i in range(20)]; t.append((bahn([(-.55, -1.2), (.75, -.8), (.95, 0), (.75, .8), (-.55, 1.2)], P, True), ('stangenring', z)))
    return t


def wickel():
    t = []
    for z, w in ((4.4, -1.15), (55.6, -1.15), (4.4, 1.5), (55.6, 1.5)): r = bauch(z)+.9; t.append((f'box(1.5,4.4,5.6) | bevel(all,.5) | rot(0,0,{math.degrees(w):.2f}) | move({r*cos(w):.3f},{r*sin(w):.3f},{z})', ('kasten', 'wickel', 6)))
    return t


def deckel(z, ab=1):
    """Boden aus drei Brettern."""
    t = []; R = 17.55; q = lambda x: math.sqrt(R*R-x*x)
    for i, (a, b) in enumerate(((-17.2, -6.1), (-5.9, 5.9), (6.1, 17.2))):
        X = [a+(b-a)*k/5 for k in range(6)]; U = [(x, -q(x)) for x in X]+[(x, q(x)) for x in X[::-1]]; t.append((platte(U, z-1.8*ab, z+.2*(i == 1)), ('boden', z)))
    return t


def stehend(t): return t
def fass_zu(fern=False):
    """Fass mit Deckel, 45 cm dick, 60 cm hoch, Weidenreifen."""
    if fern: return [(fassleib(0, 0, True), ('daube', None))]+reifen(True)
    return [(fassleib(0, 2.2, False), ('daube', None))]+reifen(False)+wickel()+deckel(58.6)


def fass_offen(fern=False):
    """Offenes Fass, bis 5 cm unter den Rand mit Stroh gefüllt; die Ware steckt im Stand darin."""
    if fern: return [(fassleib(0, 3, True), ('daube', None))]+reifen(True)+[(loft([(56, kreis(17.4, 12)), (57.4, kreis(16.8, 12))]), ('plan', 'stroh', 40, 16))]
    q = random.Random(3); t = [(fassleib(0, 48, False), ('daube', None))]+reifen(False)+wickel()
    t.append((loft([(52.6, kreis(17.6, 16)), (54.6, kreis(17.2, 16)), (56, kreis(12, 16)), (56.8, kreis(5, 16))]), ('plan', 'stroh', 26, 12)))
    def f(q): r, w = 14*math.sqrt(q.random()), q.uniform(0, 2*pi); return r*cos(w), r*sin(w)
    return t+halme(q, 34, f, lambda x, y: 57-.012*(x*x+y*y), (5, 9))


AL = 28.0       # Höhe der Achse des liegenden Fasses
def fass_liegend(fern=False):
    """Liegendes Fass auf zwei Sätteln, Holzhahn nach vorn, Spund oben. Machart wie das Festbierfass, ohne Hopfen."""
    L = f' | rot(90,0,0) | move(0,30,{AL})'; um = lambda T: [(s+L, ('liegt', a)) for s, a in T]
    t = um([(fassleib(0, 0, True), ('daube', None))]+reifen(True)) if fern else um([(fassleib(2.2, 2.2, False), ('daube', None))]+reifen(False)+wickel()+deckel(1.6, -1)+deckel(58.4))
    # der Hahn sitzt vorn: örtlich oben (z = 60) wird y = -30
    for s, a in speisform.festbier(fern):
        if a[:2] == ('kasten', 'hahn'): t.append((ort(s, 0, -6.6 if not fern else -7.2, AL-speisform.A-3.4), a))
    if not fern: t.append((ort(dreh([(0, -1), (2.2, -1), (1.9, 1.6), (0, 1.8)], 8), 0, 0, AL+22.5), ('kasten', 'hahn', 7)))
    ru = 21.9 if fern else 22.15; k = 4 if fern else 10; B = [(ru*sin(w), AL-ru*cos(w)) for w in [-.72+1.44*i/k for i in range(k+1)]]
    U = [(-18, 0), (18, 0), (16.2, 11.4)]+B[::-1]+[(-16.2, 11.4)]
    for y in (-14, 18): t.append((ort(um_y(platte(U, -4, 0)), 0, y, 0), ('kasten', 'bock', 22)))
    if not fern:
        for x in (-12, 12): t.append(diele(x-1.4, x+1.4, -20, 20, 1.2, 4.4, 1, 'holm', kante=.3))
    return t


# ---------------------------------------------------------------- Kornsack
def sackring(z, a, b, n, eck=0., q=None, u=.35, falten=0., k=8):
    P = []
    for i in range(n):
        w = 2*pi*(i+.5)/n; e = 1+eck*sin(2*w)**2+(q.uniform(-u, u)/20 if q else 0)+falten*(1 if i % 2 else -1); P.append((a*e*cos(w), b*e*sin(w)))
    return z, P


def sack_zu(fern=False):
    """Zugebundener Kornsack 45 x 40 x 70 cm."""
    q = None if fern else random.Random(5); n = 8 if fern else 20
    S = [(0, 18, 15.5, .20), (3, 21, 18, .17), (10, 21.8, 19, .08), (24, 22, 19.2, .03), (38, 21.4, 18.8, .01), (48, 18.6, 16.4, 0), (54, 13, 11.6, 0), (57.5, 6.6, 6.2, 0)]
    if fern: S = [S[0], S[3], S[5], S[7]]
    t = [(loft([sackring(z, a, b, n, e, q, falten=.05 if 47 < z < 57 and not fern else 0) for z, a, b, e in S]), ('rundum', 'sack', 0, 57.5))]
    if fern: return t+[(loft([sackring(57, 5, 5, 6), sackring(69, 9.5, 9, 6)]), ('rundum', 'krause', 57, 69))]
    K = [(57, 5.4, 5.2, .02), (60, 5.8, 5.6, .06), (64.5, 8.4, 7.9, .11), (69, 11.2, 10.4, .14)]; I = [(61, 3, 2.8, .05), (64.5, 7.2, 6.7, .11), (69.5, 10.5, 9.7, .14)]
    R = lambda T: loft([sackring(z, a, b, 16, 0, None, falten=f) for z, a, b, f in T]); t.append((R(K)+f' | cut({R(I)})', ('rundum', 'krause', 57, 69)))
    for z, r in ((57.2, 6.7), (58.9, 6.6)): P = [(r*cos(2*pi*i/12), r*sin(2*pi*i/12), z) for i in range(12)]; t.append((bahn(kreis(.85, 5), P, True), ('stange', 'seil', P+P[:1], (0, 0, 1))))
    P = [(.6, -7.0, 58), (1.2, -8.6, 55.6), (1.8, -12.2, 51.6), (2.0, -15.2, 48.6)]; t.append((bahn(kreis(.55, 5), P), ('stange', 'seil', P, (0, 0, 1))))
    return t


def sack_offen(korn, fern=False):
    """Offener Kornsack mit umgeschlagenem Rand, 46 cm hoch, randvoll."""
    q = None if fern else random.Random(9); n = 8 if fern else 20
    S = [(0, 18.5, 16, .20), (3, 21.5, 18.4, .17), (12, 21.6, 19, .07), (26, 20.8, 18.4, .03), (38, 19.4, 17.4, 0), (42, 18, 16, 0)]
    if fern: S = [S[0], S[3], S[5]]
    t = [(loft([sackring(z, a, b, n, e, q) for z, a, b, e in S]), ('rundum', 'sack', 0, 60))]
    if fern: return t+[(loft([sackring(37.5, 21.6, 19.4, 8), sackring(44.5, 20.4, 18.2, 8)]), ('rundum', 'rolle', 37.5, 44.5, 1)), (loft([sackring(44, 17.6, 15.6, 8), sackring(47, 7, 6, 8)]), ('plan', korn, 36, 32))]
    r = random.Random(2); P = []
    for i in range(20): w = 2*pi*i/20; e = r.uniform(-.5, .5); P.append(((18.6+e)*cos(w), (16.6+e)*sin(w), 41.4+r.uniform(-.6, .6)+.5*sin(2*w)))
    t.append((bahn([(1.9*cos(a), 3.6*sin(a)) for a in [2*pi*(i+.5)/7 for i in range(7)]], P, True), ('rundum', 'rolle', 37.8, 45.2, 1)))
    t.append((loft([sackring(40.5, 17.6, 15.6, 16), sackring(43.6, 16.6, 14.8, 16), sackring(46, 11, 9.6, 16, 0, r), sackring(47.2, 4, 3.6, 16)]), ('plan', korn, 35, 31)))
    for _ in range(46):       # einzelne Körner, halb eingesunken
        e, w = math.sqrt(r.random()), r.uniform(0, 2*pi); x, y = 14.5*e*cos(w), 12.8*e*sin(w); z = 47.25-3.3*e**2.2
        t.append((f'sphere(1,segs=5,rings=3) | scale(1.2,.46,.4) | rot(0,{r.uniform(-18, 18):.1f},{r.uniform(0, 180):.1f}) | move({x:.3f},{y:.3f},{z:.3f})', ('kasten', korn, 12)))
    return t


# ---------------------------------------------------------------- Korb
def korb(fern=False):
    """Weidenkorb, oben 45 x 36 cm, 26 cm hoch, mit zwei Griffen."""
    n, m = (10, 1) if fern else (28, 9); H = 26; f = lambda z: .78+.22*(z/H)**.8
    def ring_(z, k, i): return z, [((22.5*f(z)-k+(0 if fern else .38*(1 if (j//2+i) % 2 else -1)))*cos(2*pi*j/n), (18*f(z)-k+(0 if fern else .38*(1 if (j//2+i) % 2 else -1)))*sin(2*pi*j/n)) for j in range(n)]
    k = 10 if fern else 20; hohl = loft([(z, [((22.5*f(min(z, H))-1.7)*cos(2*pi*j/k), (18*f(min(z, H))-1.7)*sin(2*pi*j/k)) for j in range(k)]) for z in (2, H+1)])
    t = [(loft([ring_(H*i/m, 0, i) for i in range(m+1)])+f' | cut({hohl})', ('korb', H))]
    if fern: return t
    for z, d, k in ((H, 1.35, 20), (.9, .9, 20)): P = [((22.5*f(z)-.5)*cos(2*pi*i/k), (18*f(z)-.5)*sin(2*pi*i/k), z) for i in range(k)]; t.append((bahn(kreis(d, 6), P, True), ('ringband', 'zopf', d)))
    for x in (-1, 1):
        P = [(x*21.6, -6, H-3), (x*22.2, -5.6, H+3), (x*22.6, -3, H+6.4), (x*22.6, 3, H+6.4), (x*22.2, 5.6, H+3), (x*21.6, 6, H-3)]; t.append((bahn(kreis(1.05, 6), P), ('stange', 'zopf', P, (1, 0, 0))))
    return t


# ---------------------------------------------------------------- Kassette
def kassette(offen=True, fern=False):
    """Kassette 52 x 30 cm, Kasten 11 cm hoch, Deckel 6 cm; zwei Fächer mit Leinen."""
    t = []; F = fern
    if fern: t += [diele(-26, 26, -15, -13.6, 0, 11, 0, 'kb1', F), diele(-26, 26, 13.6, 15, 0, 11, 0, 'kb1', F), diele(-26, -24.6, -14, 14, 0, 11, 1, 'kb1', F), diele(24.6, 26, -14, 14, 0, 11, 1, 'kb1', F), diele(-.7, .7, -14, 14, 1, 10, 1, 'kb1', F), diele(-25, 25, -14, 14, .4, 6.1, 0, 'leinen', F)]
    else:
        for i, (z0, z1) in enumerate(((0, 3.4), (3.5, 7.2), (7.3, 11))):
            for y in (-1, 1): t.append(diele(-26, 26, *sorted((y*15, y*13.6)), z0, z1, 0, ('kb2', 'kb1', 'kb3')[i], L=60, kante=.22))
            for x in (-1, 1): t.append(diele(*sorted((x*25.9, x*24.5)), -13.7, 13.7, z0, z1, 1, ('kb2', 'kb3', 'kb1')[i], L=60, kante=.22))
            for x in (-23.6, 23.6): t.append((ort(dreh([(0, -.3), (.55, -.3), (.4, .25), (0, .35)], 6)+' | rot(90,0,0)', x, -15, (z0+z1)/2), ('kasten', 'holm', 10)))
        t += [diele(-.7, .7, -13.7, 13.7, 1, 10.4, 1, 'kb2', L=60, kante=.2), (ort('box(49.4,27.4,5.6)', 0, 0, 3.3), ('plan', 'leinen', 26, 12.6))]
        for x in (-1, 1):      # Leinen steigt an den Wänden hoch
            for a in ((x*12.65, -13.5, 23.2, .24), (x*12.65, 13.5, 23.2, .24)): t.append((ort(f'box({a[2]},{a[3]},4.6)', a[0], a[1], 7.6), ('kasten', 'leinen', 26)))
            t.append((ort('box(.24,26.8,4.6)', x*24.4, 0, 7.6), ('kasten', 'leinen', 26)))
        t.append(diele(-2.9, 2.9, -15.5, -14.7, 3.2, 10.4, 0, 'schloss', kante=.15))
    D = []
    if fern: D = [diele(-26, 26, -15, 15, 4.4, 6, 0, 'kb3', F), diele(-26, 26, -15, -13.6, 0, 4.4, 0, 'kb1', F), diele(-26, 26, 13.6, 15, 0, 4.4, 0, 'kb1', F)]
    else:
        D = [diele(-26, 26, -15, -.1, 4.6, 6, 0, 'kb3', L=60, kante=.25), diele(-26, 26, .1, 15, 4.6, 6, 0, 'kb1', L=60, kante=.25)]
        for y in (-1, 1): D.append(diele(-26, 26, *sorted((y*15, y*13.6)), 0, 4.7, 0, 'kb2', L=60, kante=.22))
        for x in (-1, 1): D.append(diele(*sorted((x*25.9, x*24.5)), -13.7, 13.7, 0, 4.7, 1, 'kb2', L=60, kante=.22))
        D.append(diele(-1.6, 1.6, -15.7, -14.8, -1.6, 5.4, 2, 'band', L=37, kante=.15))
    if offen: D = [(s+' | move(0,-15,0) | rot(-98,0,0) | move(0,15.2,11.1)', ('deckel', a)) for s, a in D]
    else: D = [(s+' | move(0,0,11.05)', ('hoch', a, 11.05)) for s, a in D]
    if not fern: D += [(ort(um_x(dreh([(0, -2.6), (.75, -2.6), (.75, 2.6), (0, 2.6)], 7)), x, 15.2, 11.0), ('kasten', 'eisen', 8)) for x in (-17, 17)]
    return t+D


# ---------------------------------------------------------------- Kleiner Karren
RAD = 33.0; BODEN = 44.4        # Höhe der Ladefläche
def kranz(r0, r1, d, n, y):
    """Ring um die Radachse, innen r0, außen r1, halbe Breite d."""
    m, h = (r0+r1)/2, (r1-r0)/2; return bahn([(-d, -h), (d, -h), (d, h), (-d, h)], [(-5+m*cos(2*pi*i/n), y, RAD+m*sin(2*pi*i/n)) for i in range(n)], True)
def rad(y, s, fern):
    """Rad 66 cm mit zehn Speichen; s = außen."""
    L = lambda t, dz=0: ort(um_y(t), -5, y, RAD); t = []
    if fern:
        t.append((kranz(27, 33, 2.2, 11, y), ('felge', -5, RAD)))
        for i in range(4): t.append((ort(f'box(3.4,2.4,56) | rot(0,{45*i+9},0)', -5, y, RAD), ('kasten', 'holm', 50)))
        return t+[(L(dreh([(0, -7), (5, -7), (5, 7), (0, 7)], 6)), ('kasten', 'nabe', 14))]
    t.append((kranz(26.4, 32.3, 2.35, 28, y), ('felge', -5, RAD)))
    t.append((kranz(32.1, 33, 2.75, 28, y), ('reif', -5, RAD)))
    for i in range(10):
        w = 36*i+18; t.append((f'loft([(5,{[(round(a, 3), round(b, 3)) for a, b in oval(0, 0, 1.9, 1.5, 6)]}),(27,{[(round(a, 3), round(b, 3)) for a, b in oval(0, 0, 1.45, 1.25, 6)]})]) | rot(0,{w},0) | move(-5,{y},{RAD})', ('stange', 'speiche', [(-5+5*sin(math.radians(w)), y, RAD+5*cos(math.radians(w))), (-5+27*sin(math.radians(w)), y, RAD+27*cos(math.radians(w)))], (0, -1, 0))))
    P = [(0, -7), (4.6, -7), (5.4, -5), (6.6, -2.6), (6.6, 2.6), (5.6, 4), (5.2, 6.4), (4.6, 7), (2.4, 7.2), (2.4, 9.6), (0, 9.8)]
    t.append((L(dreh(P, 12)+('' if s < 0 else ' | rot(180,0,0)')), ('nabe', y, s)))
    for a in (5.6, -5.4): t.append((kranz(4.4, 5.75, .6, 12, y+a*s), ('reif', -5, RAD)))
    return t


def karren(fern=False):
    """Kleiner zweirädriger Handkarren aus dicken Brettern: 2,4 m lang mit Holmen, 1,1 m breit, Ladefläche 128 x 70 cm."""
    F = fern; t = []
    if fern:
        t += [diele(-70, 70, -36, 36, 42, BODEN, 0, 'karre', F)]+[diele(-70, 70, *sorted((s*37.6, s*35.4)), 42, 66, 0, 'karre2', F, 60) for s in (-1, 1)]+[diele(*sorted((s*69.6, s*67)), -35.4, 35.4, 42, 66, 1, 'karre2', F, 60) for s in (-1, 1)]
        t.append(diele(-8, -2, -46, 46, 30, 36, 1, 'holm', F))
        for y in (-27, 27): P = [(-60, y, 39.2), (60, y, 39.2), (170, y, 52)]; t += [(bahn(kreis(3.2, 4), P), ('stange', 'holm', P, (0, 0, 1))), diele(101.5, 107, y-2.7, y+2.7, 0, 45, 2, 'holm', F, 90)]
        return t+rad(-44.5, -1, True)+rad(44.5, 1, True)
    for i in range(5): t.append(diele(-68, 68, -35.2+i*14.1, -21.3+i*14.1, 42, BODEN-.15*(i % 2), 0, ('karre', 'karre2')[i % 2], L=90, kante=.3))
    for z0, z1 in ((41.6, 53.6), (53.8, 65.6)):
        for s in (-1, 1): t += [diele(-70, 70, *sorted((s*37.8, s*35.3)), z0, z1, 0, 'karre2' if s < 0 else 'karre', L=62), diele(*sorted((s*66.6, s*64.2)), -35.2, 35.2, z0, z1, 1, 'karre2', L=62)]
    for x in (-1, 1):
        for y in (-1, 1): t.append(diele(*sorted((x*71, x*66.4)), *sorted((y*35.4, y*30.2)), 40.6, 67.8, 2, 'holm', L=90, kante=.6))
        for y in (-1, 1): t += [nagel(x*68.6, y*37.8, z, 1.05, .7, 'y-' if y < 0 else 'y+') for z in (47.6, 59.7)]
    t.append(diele(-8.4, -1.6, -40, 40, 29.6, 36.6, 1, 'holm', L=90, kante=.5))
    for y in (-27, 27):
        P = [(-62, y, 39.2), (0, y, 39.2), (60, y, 39.3), (85, y, 41.6), (105, y, 45), (135, y, 49.4), (170, y, 52)]; q = [(2.7, -2.75), (2.7, 2.75), (-2.7, 2.75), (-2.7, -2.75)]
        t += [(bahn([(2.8, -1.6), (2.8, 1.6), (1.6, 2.8), (-1.6, 2.8), (-2.8, 1.6), (-2.8, -1.6), (-1.6, -2.8), (1.6, -2.8)], P, ende=.72), ('holm', P[-1][0])), diele(102.2, 107.8, y-2.8, y+2.8, 0, 43.6, 2, 'holm', L=90, kante=.5)]
        t += [diele(-48+i*85, -43+i*85, y-3.1, y+3.1, 36.4, 42.1, 0, 'eisen', L=30, kante=.2) for i in (0, 1)]      # Eisenbänder halten Holm und Kasten
    t.append(diele(103, 107, -25, 25, 13, 17, 1, 'holm', L=90, kante=.5))
    return t+rad(-44.5, -1, False)+rad(44.5, 1, False)


def karrenstroh(fern=False):
    """Strohbett im Karren: 126 x 68 cm, in der Mitte 6 cm tief eingedrückt, am Rand höher. Unterkante liegt auf der Ladefläche."""
    q = random.Random(12); n = 4 if fern else 12; k = 3 if fern else 10
    h = lambda x, y: 7+5.5*min(1, max(0, abs(x)/62-.70)*3.4+max(0, abs(y)/34-.72)*3)+(0 if fern else .55*sin(x*.55+y*.3)*cos(y*.42-x*.17))
    S = []
    for i in range(n+1): x = -63.6+127.2*i/n; Y = [-34.8+69.6*j/k for j in range(k+1)]; S.append((x, [(-0., -34.8), (-0., 34.8)]+[(-h(x, y)*(1 if 0 < i < n else .86), y) for y in Y[::-1]]))
    t = [(um_x(loft(S)), ('plan', 'stroh', 44, 20))]
    if fern: return t
    def f(q): return q.uniform(-53, 53), q.uniform(-25, 25)
    return t+halme(q, 80, f, h, (9, 17), .2)


def karrenbretter(fern=False):
    """Zwei Trennbretter: drei Fächer für Bruchstein, Granit und Eisen."""
    b = .6 if fern else 1.3      # fern dünner, damit die groben Steine sie nicht schneiden
    return [diele(x-b, x+b, -35.1, 35.1, 0, 17.5, 1, 'karre2', fern, 62) for x in (-15.0, 28.5)]


# ---------------------------------------------------------------- Fernformen vorhandener Modelle aus innen/, die selbst keine haben (gleicher Ursprung, gleiches Maß)
def beschlag_fern():
    P = [(16, 0), (12.6, 2.3), (10.6, 1.6), (10, 4.9), (7.8, 4.6), (8, 1.9), (0, .95)]; Q = P+[(-x, y) for x, y in P[-2::-1]]; Q += [(x, -y) for x, y in Q[-2:0:-1]]
    return [(loft([(0, Q), (.6, Q)]), ('kasten', 'eisen', 10))]


def holzzapfen_fern():
    R = [(-5.15-(5.3 if i % 2 else 4.6)*sin(2*pi*i/12+pi/12)*.97, (5.8 if i % 2 else 5.0)*cos(2*pi*i/12+pi/12)) for i in range(12)][::-1]      # Punkte als (-z, y)
    return [(um_x(loft([(-17, R), (17, R)])), ('kasten', 'weide', 14))]


def eisenbuendel_fern():
    t = [diele(-39+(i % 2), 39-(i % 2)*1.4, y-3.5, y+3.5, 2, 16.6-(i % 3)*.3, 0, 'band', True, 80) for i, y in enumerate((-11.6, -4.2, 3.2, 10.6))]
    return t+[diele(x-3, x+3, -14, 13, 0, 2.1, 1, 'karre2', True, 62) for x in (-26, 26)]+[diele(x-1.8, x+1.8, -15.6, 14.4, 1.8, 17.6, 1, 'seil', True, 30) for x in (-22, 22)]


# ---------------------------------------------------------------- Kessel über der Feuerstelle
WB = [math.radians(w) for w in (-158, -38, 82)]; ZT = 126.0
def kesselkoerper(fern, voll):
    n = 10 if fern else 24; t = []; Z0 = 37.0
    P = [(0, 0), (8, .6), (14, 4.2), (17.6, 10), (18.4, 15.4), (17.2, 20.4), (15.6, 23.4), (16.6, 25), (16.4, 26), (15.2, 25.6), (14.4, 23), (15.8, 18), (15, 12), (0, 9)]
    if fern: P = [(0, 0), (13, 3.4), (18.4, 14), (16, 25.6), (14, 25.6), (14, 20), (0, 20)]
    t.append((ort(dreh(P, n), 0, 0, Z0), ('rundum', 'topf', Z0, Z0+26)))
    if not fern:
        for i in range(10): w = 2*pi*(i+.5)/10; t.append((f'{dreh([(0, -.3), (.75, -.3), (.5, .4), (0, .5)], 6)} | rot(0,90,0) | rot(0,0,{math.degrees(w):.2f}) | move({16.9*cos(w):.3f},{16.9*sin(w):.3f},{Z0+21})', ('kasten', 'eisen', 8)))
        for x in (-1, 1): R = [(x*16.6+2*cos(a), 0, Z0+22.6+2*sin(a)) for a in [2*pi*i/8 for i in range(8)]]; t.append((bahn(kreis(.6, 4), R, True), ('stange', 'eisen', R+R[:1], None)))
    B = [(18*cos(a), 0, Z0+23.6+19*sin(a)) for a in [pi*i/(4 if fern else 10) for i in range(5 if fern else 11)]]; t.append((bahn(kreis(.75, 3 if fern else 6), B), ('stange', 'eisen', B, (0, -1, 0))))
    if voll: t.append((ort(dreh([(0, 0), (15, 0), (15, .5), (6, 1.1), (0, .7)] if not fern else [(0, 0), (15, 0), (15, .8), (0, .9)], n), 0, 0, Z0+(19 if not fern else 20)), ('plan', 'brei', 14, 14)))
    if voll and not fern:
        L = [(3, 1, Z0+17), (8, 3.2, Z0+24), (17.5, 7.2, Z0+38), (22, 9, Z0+45)]; t.append((bahn(kreis(1.15, 7), L), ('stange', 'loeffel', L, (0, -1, 0))))
    return t, Z0+42.6


def kessel(voll=True, fern=False):
    """Kessel an der Kette unter einem Dreibein aus Eisenstangen, darunter ein Kranz aus Feldsteinen mit Holz und Glut; 1,3 m hoch."""
    t, zb = kesselkoerper(fern, voll); q = random.Random(21)
    for w in WB:
        c, s = cos(w), sin(w); P = [(47*c, 47*s, 0), (24*c, 24*s, 63), (2.4*c, 2.4*s, ZT)]
        if fern: P = [P[0], P[2]]
        t.append((bahn(kreis(1.35, 4 if fern else 7), P), ('stange', 'eisen', P, (0, -1, 0))))
        if not fern:
            t.append((ort(dreh([(0, 0), (3.6, 0), (3.3, 1), (1.4, 1.8), (0, 1.8)], 9), 47*c, 47*s, 0), ('kasten', 'eisen', 9)))
            R = [(3.2*c+2.5*cos(a)*c, 3.2*s+2.5*cos(a)*s, ZT+1.6+2.7*sin(a)) for a in [2*pi*i/9 for i in range(9)]]; t.append((bahn(kreis(.85, 5), R, True), ('stange', 'eisen', R+R[:1], None)))
    if not fern: R = [(5.4*cos(2*pi*i/14), 5.4*sin(2*pi*i/14), ZT+1.4) for i in range(14)]; t.append((bahn(kreis(.95, 5), R, True), ('stange', 'eisen', R+R[:1], None)))
    # Kette vom Ring zum Bügel
    if fern: P = [(0, 0, zb), (0, 0, ZT)]; t.append((bahn(kreis(.9, 3), P), ('stange', 'eisen', P, None)))
    else:
        O, U = ZT+.2, zb-.9; n = 7; l = (O-U)/(n-.32*(n-1))/2; X = [(-5.4, 0, ZT+1.4), (5.4, 0, ZT+1.4)]; t.append((bahn(kreis(.8, 5), X), ('stange', 'eisen', X, None)))      # Steg im Ring trägt die Kette
        d = (O+1.6-U-2*l)/(n-1)
        for i in range(n):
            z = U+l+i*d; R = [((1.35*cos(a), 0) if i % 2 else (0, 1.35*cos(a)))+(z+(l+.35)*sin(a),) for a in [2*pi*k/10 for k in range(10)]]; t.append((bahn(kreis(.48, 4), R, True), ('stange', 'eisen', R+R[:1], None)))
    k = 7 if fern else 11
    for i in range(k):
        w = 2*pi*(i+q.uniform(-.1, .1))/k; r = 23.5; a, b, c = (8.6, 6.4, 6) if fern else (q.uniform(6.2, 7.4), q.uniform(4.9, 5.8), q.uniform(4.6, 5.8))
        t.append((f'sphere(1,segs={5 if fern else 9},rings={3 if fern else 6}) | scale({a:.2f},{b:.2f},{c:.2f}) | rot(0,{q.uniform(-10, 10):.1f},{math.degrees(w)+90:.1f}) | move({r*cos(w):.3f},{r*sin(w):.3f},{c*.96:.3f})', ('kasten', f'feld{1+i % 2}', 13)))
    t.append((dreh([(0, 0), (20, 0), (19, 1.6), (10, 3.2), (0, 3.8)], n := 8 if fern else 18), ('plan', 'glut', 40, 40) if voll else ('plan', 'asche', 16, 9)))
    if not fern:
        for i, w in enumerate((-100, -20, 55, 130, 200) if voll else (-70, 80)):      # gespaltene Scheite lehnen gegeneinander
            a = math.radians(w); l = 21 if voll else 14; r = 9.4 if voll else 8; U = [(-2.6, -1.7), (2.6, -1.9), (2.2, 1.2), (.2, 2.6), (-2.1, 1.1)]
            t.append((f'loft([(0,{U}),({l},{[(round(x*.86, 2), round(y*.86, 2)) for x, y in U]})]) | rot(0,{-(58 if voll else 82)},0) | rot(0,0,{w}) | move({(r+6)*cos(a):.3f},{(r+6)*sin(a):.3f},{4.6 if voll else 4.2})', ('kasten', 'scheit', 16)))
    return t


# ---------------------------------------------------------------- Schatullen der Ketten
SCHATULLE = dict(gold=(32, 26, 5.4, 2.6, 'rot', 'm'), silber=(26, 20, 4.7, 2.3, 'blau', 'e'))      # Breite, Tiefe, Kasten, Deckel, Stoff, Beschlag
STOFFHOEHE = 2.7        # so hoch liegt die Kette über dem Tisch
def niete(x, y, z, s, r=.3, zu='y-'):
    t = dreh([(0, -.12), (r, -.12), (r*.72, .1), (0, .16)], 6); return (ort(t+{'y-': ' | rot(90,0,0)', 'z+': '', 'z-': ' | rot(180,0,0)'}[zu], x, y, z), ('kasten', s, 2.5))


def eckblech(x, y, z, seite, sx, sz, s, k=1.):
    """Kleeblattförmiges Eckblech; seite 'y' = Vorderseite, 'x' = linke oder rechte Seite, 'z' = oben."""
    Q = [(0, 0), (2.3, 0), (2.65, .45), (2.35, .95), (1.5, 1.05), (1.45, 1.5), (.95, 2.35), (.45, 2.65), (0, 2.3)]; Q = [(a*sx*k, b*sz*k) for a, b in Q]; Q = Q if sx*sz > 0 else Q[::-1]
    f = {'y': ' | rot(90,0,0)', 'z': ''}.get(seite) if seite != 'x' else ' | rot(90,0,0) | rot(0,0,90)' if x > 0 else ' | rot(90,0,0) | rot(0,0,-90)'
    return (ort(loft([(-.06, Q), (.14, Q)])+f, x, y, z), ('kasten', s, 6))


def schatulle(art, offen=True, fern=False):
    W, D, H, h, stoff, b = SCHATULLE[art]; w, d = W/2, D/2; band, schloss, zunge = b+'_band', b+'_schloss', b+'_zunge'; k = W/32; xb = W*.34; t = []; F = fern
    if fern and not offen: return [diele(-w, w, -d, d, 0, H, 0, 'nuss1', True, W), diele(-w, w, -d, d, H+.05, H+h, 0, 'nuss2', True, W), diele(-1.8*k, 1.8*k, -d-.25, -d+.1, .7, 4.2*k, 0, schloss, True)]
    m = dict(fern=F, L=W, kante=.22); g = 1.2
    t += [diele(-w, w, -d, -d+g, 0, H, 0, 'nuss1', **m), diele(-w, w, d-g, d, 0, H, 0, 'nuss2', **m)]+[diele(*sorted((x*(w-.04), x*(w-g))), -d+g-.05, d-g+.05, 0, H, 1, 'nuss2', **m) for x in (-1, 1)]
    t.append((ort(f'box({W-2*g+.1:.3f},{D-2*g+.1:.3f},{STOFFHOEHE-.2:.3f})', 0, 0, .1+(STOFFHOEHE-.2)/2+.1), ('plan', stoff, W-2*g+.2, D-2*g+.2)))
    t.append(diele(-1.8*k, 1.8*k, -d-.25, -d+.1, .7, 4.2*k, 0, schloss, F, kante=0))
    if not F:
        z0, z1 = STOFFHOEHE-.4, H-.45
        for y in (-1, 1): t.append((ort(f'box({W-2*g:.3f},.3,{z1-z0:.3f})', 0, y*(d-g-.1), (z0+z1)/2), ('kasten', stoff, 26)))
        for x in (-1, 1): t.append((ort(f'box(.3,{D-2*g:.3f},{z1-z0:.3f})', x*(w-g-.1), 0, (z0+z1)/2), ('kasten', stoff, 26)))
        for x in (-xb, xb):
            t += [diele(x-.75*k, x+.75*k, -d-.17, -d+.08, .06, H-.06, 2, band, L=4, kante=0), niete(x, -d-.2, .9, band), niete(x, -d-.2, H-.9, band)]
            t.append((ort(um_x(dreh([(0, -1), (.42, -1), (.42, 1), (0, 1)], 7)), x, d+.22, H+.02), ('kasten', band, 4)))
        for x in (-1, 1):
            for z, sz in ((0.05, 1), (H-.05, -1)): t += [eckblech(x*w, -d, z, 'y', -x, sz, band, .8*k), eckblech(x*w, -d, z, 'x', x, sz, band, .8*k)]
            for z, y in ((1.0*k, 0), (H-1.0*k, 0)): t.append(niete(x*(w-.8*k), -d-.16, z, band, .22))
    T = [diele(-w, w, -d, d, h-1, h, 0, 'nuss1', **m)] if F else [diele(-w, w, y0, y1, h-1, h, 0, q, **m) for y0, y1, q in ((-d, -d*.3, 'nuss1'), (-d*.3, d*.35, 'nuss2'), (d*.35, d, 'nuss1'))]      # Deckel, geschlossen gedacht: 0 = Oberkante des Kastens
    if F: T.append((ort(f'box({W-2:.3f},{D-2:.3f},.5)', 0, 0, h-1.2), ('plan', stoff, W-2, D-2)))
    else:
        T += [diele(-w, w, -d, -d+1, .05, h-.95, 0, 'nuss2', **m), diele(-w, w, d-1, d, .05, h-.95, 0, 'nuss1', **m)]+[diele(*sorted((x*(w-.04), x*(w-1))), -d+.95, d-.95, .05, h-.95, 1, 'nuss2', **m) for x in (-1, 1)]
        for x in (-xb, xb): T += [diele(x-.75*k, x+.75*k, -d-.12, d+.12, h-.06, h+.14, 1, band, L=4, kante=0), *[niete(x, y, h+.17, band, zu='z+') for y in (-d*.8, 0, d*.8)]]
        for x in (-1, 1): T.append(eckblech(x*w, -d, h, 'z', -x, 1, band, k))
        if offen:
            T.append((ort(f'box({W-1.9:.3f},{D-1.9:.3f},.35)', 0, 0, h-1.12), ('plan', stoff, W-1.8, D-1.8))); zi = h-1.4
            for x in (-xb, xb):      # Langband mit Lanzenspitze auf dem Stoff
                y0, y1 = d+.1, -d+5*k; B = [(x-.62*k, y0), (x-.45*k, y1), (x-.85*k, y1-.5*k), (x, y1-2.6*k), (x+.85*k, y1-.5*k), (x+.45*k, y1), (x+.62*k, y0)]
                T.append((loft([(zi-.05, B), (zi+.2, B)]), ('brett', band, 1, (x, (y0+y1-2.6*k)/2, zi), (1.7*k, y0-y1+2.6*k, .25), 4, 0)))
                T += [niete(x, y, zi-.08, band, .26, 'z-') for y in (d-2.6, 0, y1+.4)]
            T += [diele(-1.0*k, 1.0*k, -d+.4, -d+5.2*k, zi-.3, zi+.05, 1, zunge, L=5, kante=0), diele(-1.0*k, 1.0*k, -d-.14, -d+1.1, -.12, .1, 1, band, L=4, kante=0), diele(-1.0*k, 1.0*k, -d+.95, -d+1.2, -.1, zi, 2, band, L=4, kante=0)]      # Überwurf nach innen geklappt
        else: T.append(diele(-1.0*k, 1.0*k, -d-.5, -d-.05, -2.3*k, h-.2, 2, zunge, L=5, kante=.1))
    if offen: return t+[(s+f' | move(0,{-d},0) | rot(-104,0,0) | move(0,{d+.25:.3f},{H+.1:.3f})', ('auf', a, d+.25, H+.1, 104)) for s, a in T]
    return t+[(s+f' | move(0,0,{H+.05:.3f})', ('hoch', a, H+.05)) for s, a in T]


def karrenplane(fern=False):
    """Zusammengelegte Wagenplane 66 x 48 x 17 cm und ein aufgeschossenes Hanfseil daneben; liegt auf der Ladefläche."""
    xm, xs = -28, 34
    if fern: return [diele(xm-33, xm+33, -24, 24, 0, 16.6, 0, 'leinen', True, 40), (ort(dreh([(0, 0), (17.2, 0), (15.6, 10.4), (0, 10.4)], 9), xs, 0, 0), ('kasten', 'seil', 12))]
    t = []
    for i, (z, h, b) in enumerate(((0, 4.6, 24), (4.5, 4.4, 22.6), (8.8, 4.2, 23.6), (12.9, 3.9, 21.6))):
        st = []
        for x in (-33, -32, -20, -6, 9, 22, 32, 33):
            e = .8 if abs(x) == 33 else 0; w = 0 if abs(x) > 31 else .35*sin(x*.21+i*1.7); o = h/2-e; m_ = z+h/2
            R = [(-b-w+o-o*cos(f), m_+o*sin(f)) for f in (pi/2, pi/4, 0, -pi/4, -pi/2)]
            P = [(b+w, m_+o), (b*.3, m_+o+(w if i == 3 else 0)), (-b*.4, m_+o-(w*.7 if i == 3 else 0))]+R+[(b+w, m_-o), (b+w-.3, m_-.25), (b-3, m_-.15), (b-3, m_+.15), (b+w-.3, m_+.25)]; st.append((x*(1-.012*i)+(.9, -.8, .7, -.5)[i], [(-zz, y) for y, zz in P][::-1] if i % 2 == 0 else [(-zz, -y) for y, zz in P]))
        t.append((um_x(loft(st))+f' | move({xm},0,0)', ('brett', 'leinen', 0, (xm, 0, z+h/2), (67, 2*b, h*4), 40, i*.3)))
    for r, z, dx in ((15.6, 1.3, 0), (12.8, 1.35, .3), (15.0, 3.8, -.4), (12.3, 3.9, .3), (14.6, 6.3, .5), (12.0, 6.4, -.3), (13.6, 8.8, .2)):
        P = [(xs+dx+r*cos(2*pi*i/14), r*.96*sin(2*pi*i/14), z+.35+.25*sin(4*pi*i/14+r)) for i in range(14)]; t.append((bahn(kreis(1.35, 5), P, True), ('stange', 'seil', P+P[:1], None)))
    P = [(xs+17.2, -1, 1.4), (xs+17.5, 0, 6), (xs+15.6, .6, 11), (xs+11.2, .4, 11), (xs+9.6, -.4, 5), (xs+9.2, -1, 1.5)]; t.append((bahn(kreis(1.2, 5), P), ('stange', 'seil', P, None)))      # Ende um den Kranz geschlagen
    return t


def alle():
    _n[0] = 0; T = [('Kiste', kiste, ()), ('Fass_Zu', fass_zu, ()), ('Fass_Offen', fass_offen, ()), ('Fass_Liegend', fass_liegend, ()), ('Sack_Zu', sack_zu, ()), ('Sack_Gerste', sack_offen, ('gerste',)), ('Sack_Roggen', sack_offen, ('roggen',)),
         ('Korb', korb, ()), ('Kassette', kassette, (True,)), ('Kassette_Zu', kassette, (False,)), ('Karren', karren, ()), ('Karrenstroh', karrenstroh, ()), ('Karrenbretter', karrenbretter, ()), ('Kessel', kessel, (True,)), ('Kessel_Leer', kessel, (False,)),
         ('Schatulle_Gold', schatulle, ('gold',)), ('Schatulle_Gold_Zu', schatulle, ('gold', False)), ('Schatulle_Silber', schatulle, ('silber',)), ('Schatulle_Silber_Zu', schatulle, ('silber', False)), ('Karrenplane', karrenplane, ())]
    return {'lager': [(n+e, f(*a, fern=q), None) for n, f, a in T for e, q in (('', False), ('_Fern', True))]+[('Beschlag_Fern', beschlag_fern(), None), ('Holzzapfen_Fern', holzzapfen_fern(), None), ('Eisenbuendel_Fern', eisenbuendel_fern(), None)]}


def szenen(): return {w: [f'k{ki}_t{ti} = {t[0]}' for ki, k in enumerate(K) for ti, t in enumerate(k[1])] for w, K in alle().items()}


def zuordnen(P, N, C, a, LAGE, np):
    art = a[0]; n = len(P); x, y, z = P.T; name = np.empty(n, object); u = np.zeros(n); v = np.zeros(n); alle_ = np.ones(n, bool); tri = lambda q: np.abs((q+1) % 2-1)
    def setze(m, s, uu, vv): name[m] = s; u[m] = np.broadcast_to(uu, n)[m]; v[m] = np.broadcast_to(vv, n)[m]
    def winkel(p, q, cp, cq): w0 = np.arctan2(cq, cp)/(2*pi); w = np.where(np.hypot(p, q) < 1e-6, w0, np.arctan2(q, p)/(2*pi)); return w0+(w-w0+.5) % 1-.5       # Umlauf 0..1 ohne Sprung in der Fläche
    def quer(): w = winkel(x, y, C[:, 0], C[:, 1])*2+.5; return tri(np.where(w > 1, w-2, w)+.5)      # 0 links, .5 vorn, 1 rechts, hinten gespiegelt
    if art == 'liegt': return zuordnen(np.c_[x, z-AL, 30-y], np.c_[N[:, 0], N[:, 2], -N[:, 1]], np.c_[C[:, 0], C[:, 2]-AL, 30-C[:, 1]], a[1], LAGE, np)
    if art == 'hoch': return zuordnen(P-[0, 0, a[2]], N, C-[0, 0, a[2]], a[1], LAGE, np)
    if art == 'deckel':
        w = math.radians(98); R = lambda Q: np.c_[Q[:, 0], Q[:, 1]*cos(w)-Q[:, 2]*sin(w), Q[:, 1]*sin(w)+Q[:, 2]*cos(w)]; o = np.array([0, 15.2, 11.1]); return zuordnen(R(P-o)+[0, 15, 0], R(N), R(C-o)+[0, 15, 0], a[1], LAGE, np)
    if art == 'auf':      # aufgeklappter Deckel einer Schatulle: Drehpunkt hinten oben am Kasten
        w = math.radians(a[4]); R = lambda Q: np.c_[Q[:, 0], Q[:, 1]*cos(w)-Q[:, 2]*sin(w), Q[:, 1]*sin(w)+Q[:, 2]*cos(w)]; o = np.array([0, a[2], a[3]]); return zuordnen(R(P-o)+[0, a[2], 0], R(N), R(C-o)+[0, a[2], 0], a[1], LAGE, np)
    if art == 'kasten':      # gedreht liegende Teile kommen hier an, sonst macht es bau.py
        k = np.abs(N).argmax(1); setze(alle_, a[1], tri(np.select([k == 0], [y], x)/a[2]+.13), tri(np.select([k == 2], [y], z)/a[2]*LAGE[a[1]][4]+.21)); return name, u, v
    if art == 'brett':
        _, s, ach, c, g, L, du = a; k = np.abs(N).argmax(1); q = P-np.array(c)+np.array(g)/2
        if 'schloss' in s: setze(alle_, s, q[:, 0]/g[0], 1-q[:, 2]/g[2]); return name, u, v
        uu = tri(q[:, ach]/L+du)
        for i in range(3):
            m = k == i
            if i == ach: b, c_ = [j for j in range(3) if j != ach]; setze(m, s, tri(q[:, b]/L+du), np.clip(q[:, c_]/max(g[c_], g[b]), 0, 1)); continue
            j = 3-ach-i; f = g[j]/max(g[t] for t in range(3) if t != ach); vv = q[:, j]/g[j]; setze(m, s, uu, vv if f > .55 else .5+(vv-.5)*max(f*1.4, .16))
    elif art == 'daube':
        w = winkel(x, y, C[:, 0], C[:, 1])*16; i = np.floor(winkel(C[:, 0], C[:, 1], C[:, 0], C[:, 1])*16)
        for g, s in enumerate(('daube', 'daube2', 'daube3')): setze((i*2+(i > 7)) % 3 == g, s, np.where(i % 2 > .5, 1-z/60, z/60), np.clip(w-i, 0, 1))
        m = np.abs(N[:, 2]) > .8; setze(m, 'daube', tri(np.hypot(x, y)/9), np.clip(w-i, 0, 1))
        m &= np.abs(np.hypot(C[:, 0], C[:, 1])) < 16.5; setze(m, 'deckel', x/36+.5, y/36+.5)
    elif art == 'boden': setze(alle_, 'deckel', x/35.4+.5, y/35.4+.5)
    elif art == 'stangenring': setze(alle_, 'weide', tri(winkel(x, y, C[:, 0], C[:, 1])*3), np.clip((z-a[1])/2.6+.5, 0, 1) if np.ptp(z) < 4 else np.clip((z-a[1])/5.4+.5, 0, 1)); m = np.abs(N[:, 2]) > .9; m &= np.ptp(z) > 4; setze(m, 'deckel', x/41+.5, y/41+.5)
    elif art == 'rundum' and len(a) > 4: setze(alle_, a[1], quer(), 1-np.clip((z-a[2])/(a[3]-a[2]), 0, 1))      # Streifen läuft um den Körper
    elif art == 'rundum': setze(alle_, a[1], np.clip((z-a[2])/(a[3]-a[2]), 0, 1), quer()); m = N[:, 2] < -.9; setze(m, a[1], .15+.1*tri(x/20), .4+.2*tri(y/20))
    elif art == 'plan': setze(alle_, a[1], tri(x/a[2]+.5), 1-tri(y/a[3]+.5))
    elif art == 'korb':
        innen = N[:, 0]*C[:, 0]+N[:, 1]*C[:, 1] < 0; setze(alle_, 'korb', z/a[1], quer()); setze(innen, 'korbinnen', tri(winkel(x, y, C[:, 0], C[:, 1])*3), 1-z/a[1]); m = np.abs(N[:, 2]) > .8; setze(m, 'korbinnen', tri(x/30), tri(y/9))
    elif art == 'ringband':
        w = winkel(x/22.5, y/18, C[:, 0]/22.5, C[:, 1]/18); rr = np.hypot(x/22.5, y/18); setze(alle_, 'zopf', tri(w*6), tri((np.arctan2(z-C[:, 2].mean(), (rr-rr.mean())*20)/pi+1)))
    elif art == 'felge':
        w = winkel(z-a[2], x-a[1], C[:, 2]-a[2], C[:, 0]-a[1]) % 1; w = np.where((winkel(C[:, 2]-a[2], C[:, 0]-a[1], C[:, 2]-a[2], C[:, 0]-a[1]) < 0) & (w < .25), 1, w); r = np.hypot(x-a[1], z-a[2]); setze(alle_, 'felge', w, np.clip((32.4-r)/6, 0, 1))
        m = np.abs(N[:, 1]) < .5; setze(m, 'felge', w, .5+(y-C[:, 1].mean())/9); setze(m & (np.hypot(C[:, 0]-a[1], C[:, 2]-a[2]) > 30.5), 'eisen', tri(w*6), .5+(y-C[:, 1].mean())/8)
    elif art == 'reif': setze(alle_, 'eisen', tri(winkel(z-a[2], x-a[1], C[:, 2]-a[2], C[:, 0]-a[1])*6), .5+(y-C[:, 1].mean())/7)
    elif art == 'nabe':
        setze(alle_, 'holm', tri((y-a[1])/40+.3), tri(winkel(x+5, z-RAD, C[:, 0]+5, C[:, 2]-RAD)*4)); m = np.abs(N[:, 1]) > .7; setze(m, 'nabe', .5+(x+5)/13.6, .5-(z-RAD)/13.6)
    elif art == 'holm': setze(alle_, 'holm', np.clip((x+62)/232, 0, 1), np.where(np.abs(N[:, 1]) > .6, .5, tri((y+27.5+100)/6)))
    else: return speisform.zuordnen(P, N, C, a, LAGE, np)
    return name, u, v


if __name__ == '__main__': bauen(*sys.argv[1:3], szenen())
