"""Duftwaren: Formen für Sculta (Geometrie). Farbe, Verschattung und Export macht ../schmiedewaren/bau.py --satz=duft.

Maße in Zentimetern, X quer, Y Tiefe (vorn = -Y), Z hoch. Gefäße haben den Ursprung unten in der Mitte, die Dolche liegen längs X, die Spitze zeigt nach +X.
Zuordnung der Farbe (alles Übrige in ../speiswaren/speisform.py und ../arzneiwaren/arzneiform.py):
  ('sektor', streifen, n, phase, umriss)      Drehkörper aus n gleichen Feldern: Länge folgt dem Umriss, quer ein Feld; phase = Winkel der Feldgrenze ab vorn
  ('spange', winkel, halb, umriss)            schmale Leiste auf dem Bauch, halb = halbe Breite in cm
  ('petal', streifen, richtung, L, W, ort)    Blütenblatt: Länge längs, quer die Breite an dieser Stelle
  ('oben', streifen, (x0, x1), HW, ym)        liegendes Stück von oben: längs X, quer die Breite HW = [(x, halbe Breite)] an dieser Stelle
Aufruf: python3 duftform.py <sculta> <ablage>; jeder Lauf legt darin einen neuen Ordner an (letzte Zeile FORMORDNER …)
"""
import math, os, sys
sys.dont_write_bytecode = True
HIER = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HIER]+[os.path.join(HIER, '..', w) for w in ('schmiedewaren', 'holzwaren', 'arzneiwaren', 'speiswaren')]
from form import bahn, bauen, dreh, exportiert, fertig, kreis, liste, loft, oval, platte, um_x, um_y, pi, sin, cos  # noqa: E402,F401 (fertig und exportiert nutzt bau.py)
import arzneiform, speisform  # noqa: E402
from duftstreifen import RAND  # noqa: E402

STOFF = 'Duftware_'
VERDECKT = ('blume',)
WEITE = dict(politur=.03, fechterduft=.02, blume=.02, moschusduft=.015, heiligenduft=.015, giftdolch=.012, schattendolch=.012)
arzneiform.LINIEN.update(RAND)


def profil(n, breit, bezug=None):
    """Halbmesser aus dem Umriss im Bild; breit = größte Breite in cm im Umriss bezug."""
    k = breit/max(b-a for _, _, a, b in RAND[bezug or n]); return [((b-a)/2*k, z) for z, _, a, b in RAND[n]]
def naechst(P, q):
    """Nächster Punkt zu q auf dem Streckenzug P."""
    B = []
    for a, b in zip(P, P[1:]):
        v = [j-i for i, j in zip(a, b)]; f = max(0, min(1, sum((k-i)*j for i, j, k in zip(a, v, q))/sum(j*j for j in v))); m = tuple(i+j*f for i, j in zip(a, v)); B.append((math.dist(m, q), m))
    return min(B)[1]


def rund(P, n, art): return (dreh(([(0, P[0][1])] if P[0][0] else [])+P+([(0, P[-1][1])] if P[-1][0] else []), n), art)
def strang(s, P, d, n=5, zu=False, ende=1): return (bahn(kreis(d, n), P, zu, ende=ende), ('stange', s, P+P[:1] if zu else P, None))
def ring(s, r, z, d, n=14, k=5, schraeg=0): return strang(s, [(r*cos(2*pi*i/n), r*sin(2*pi*i/n), z+schraeg*sin(2*pi*i/n)) for i in range(n)], d, k, True)
def wert(T, x):
    for (a, p), (b, q) in zip(T, T[1:]):
        if a <= x <= b: return p+(q-p)*(x-a)/(b-a)
    return T[0][1] if x < T[0][0] else T[-1][1]
def kugel(s, r, p, seg=8, h=5, l=2): return (f'sphere({r},segs={seg},rings={h}) | move({p[0]:.3f},{p[1]:.3f},{p[2]:.3f})', ('kasten', s, l))
def auf(r, a, z): return (r*sin(a), -r*cos(a), z)       # Winkel a ab vorn, nach rechts


# ---------------------------------------------------------------- Gefäße
KAEMME = [[(500, 430), (560, 365), (700, 345)], [(650, 450), (720, 385), (850, 345), (950, 290), (945, 250)], [(520, 290), (700, 240), (790, 175)], [(400, 330), (430, 380)]]


def politur(fern=False):
    """Gedrechselter Holznapf 15 cm breit, 7 cm hoch, mit Wachs und einem Leinenlappen über dem Rand."""
    A = ('gefaess', 'napf', 'napf', 0); n = 12 if fern else 32
    if fern: t = [rund([(5.9, 0), (7.1, 1.7), (7.05, 5.2), (7.5, 5.8), (7.45, 7), (6.7, 7), (6.6, 5.7)], n, A), (dreh([(0, 5), (6.65, 5), (6.65, 5.8), (0, 5.95)], n), ('scheibe', 'wachs', 6.7, 0))]
    else:
        t = [rund([(5.7, 0), (6.15, .25), (6.7, 1), (7.02, 1.5), (7.22, 1.62), (7.22, 1.78), (6.98, 1.98), (6.9, 3.4), (6.98, 5.1), (7.15, 5.35), (7.42, 5.6), (7.5, 6.1), (7.45, 6.75), (7.25, 7), (6.85, 7), (6.62, 6.75), (6.5, 5.3)], n, A)]
        K = [[((x-740)/420*6.3, -(y-335)/182*6.3) for x, y in L] for L in KAEMME]
        def ab(x, y, a, b): l = (b[0]-a[0])**2+(b[1]-a[1])**2; f = max(0, min(1, ((x-a[0])*(b[0]-a[0])+(y-a[1])*(b[1]-a[1]))/l)); return math.hypot(x-a[0]-f*(b[0]-a[0]), y-a[1]-f*(b[1]-a[1]))
        def hoch(x, y): d = min(ab(x, y, a, b) for L in K for a, b in zip(L, L[1:])); return 5.8+.34*math.exp(-(d/.62)**2)*min(1, max(0, (6.5-math.hypot(x, y))/1.2))
        X = [6.58*sin(pi/2*(i/9-1)) for i in range(19)]; X[0], X[-1] = -6.5, 6.5; st = []
        for x in X: b = math.sqrt(6.6**2-x*x); Y = [-b+2*b*i/12 for i in range(13)]; st.append((x, [(-5.4, y) for y in Y]+[(-hoch(x, y), y) for y in Y[::-1]]))
        t.append((um_x(loft(st)), ('scheibe', 'wachs', 6.7, 0)))
    # Lappen: Bahn über den Rand, je Stelle quer (q) ein Schnitt vom Wachs bis zum Zipfel; Falten nur nach außen
    Q = (-2.6, 0, 2.6) if fern else [-2.6+5.2*i/14 for i in range(15)]; st = []
    U = [(-2.6, 2.7), (-1.7, 1.5), (-1.1, .7), (-.4, 1.9), (.2, 2.3), (1.0, 1.2), (1.7, .55), (2.6, 2.2)]
    for q in Q:
        e = wert(U, q) if not fern else 1.4; f = 0 if fern else .24*(1+sin(q*2.9+.6)); H = lambda r: -math.sqrt(r*r-q*q); d = .16
        W = [(H(5.0+.3*sin(q*2)*(not fern)), 6.12), (H(6.2), 6.72+f*.25), (H(6.9), 7.03+f*.4), (H(7.45)-f*.2, 6.95+f*.3), (H(7.56)-f*.6, 6.0), (H(7.5)-f*1.0, 4.4), (H(7.4)-f*1.2, e)]
        if fern: W = [W[0], W[2], W[3], W[6]]
        a = [(d*.3, d), (d*.4, d), (-d*.2, d), (-d*.8, d*.6), (-d, 0), (-d, 0), (-d, -.05)]; a = [a[0], a[2], a[3], a[6]] if fern else a
        st.append((q, [(-z, y) for y, z in W]+[(-(z+j), y+i) for (y, z), (i, j) in zip(W[::-1], a[::-1])]))
    return t+[(um_x(loft(st))+' | rot(0,0,52)', ('lappen',))]


def fechterduft(fern=False):
    """Rubinrotes Rippenglas 13 cm hoch, 6 cm breit; Lederkragen, Faden, Schlaufe und gedrechselter Holzstopfen."""
    b = lambda n: profil(n, 6*(RAND[n][0] is not None), 'fechter'); G, L, H, S = b('fechter'), b('leder'), b('hals'), b('knauf'); k = 6/(938-566); N = 10; ph = -pi/N*.85
    A = ('sektor', 'glas', N, ph, 'fechter')
    if fern: return [rund([(1.4, 0)]+[G[i] for i in (2, 5, 7, 9, 11)], 10, A), rund([(L[0][0]+.1, 7.9), L[3], (1.12, 10.7)], 8, ('gefaess', 'leder', 'leder', 0)), rund([(1.05, 10.6), (1.3, 11.5)], 8, ('gefaess', 'hals', 'hals', 0)),
                     rund([(1.1, 11.4), S[0], S[2], (.5, 13)], 8, ('gefaess', 'knauf', 'knauf', 0)), strang('riemen', [(1.0, 0, 10.35), (2.25, 0, 9.7)], .13, 3), strang('riemen', [(2.2, 0, 9.8), (2.45, 0, 7.7), (3.3, 0, 6.6), (3.6, 0, 7.8)], .13, 3, True)]
    def rippen(r, z, h): return (z, [(q*sin(a), -q*cos(a)) for i in range(N*4) for a, q in [(ph+2*pi*i/N/4+(.12 if i % 4 == 1 else -.12 if i % 4 == 3 else 0)*-1, r*(1+(h if i % 4 == 0 else 0)))]])
    t = [(loft([rippen(1.2, 0, 0), rippen(1.55, .04, .01)]+[rippen(r, z, .045 if z > .2 else .02) for r, z in G[1:]]), A)]
    m = 48; gl = sorted((q, p) for p, q in L); st = []       # Kragen: dünne Hülle, unten acht Bögen mit Spitzen dazwischen
    for i in range(m+1):
        f = (i/6) % 1; zb = 7.86+.62*math.sqrt(max(0, 1-(2*f-1)**2)); st.append([auf(min(wert(gl, z)+(.1 if z < 9.3 else -.03), wert(sorted((q, p) for p, q in G), z)+.2), 2*pi*i/m, z) for z in (zb, zb+(9.2-zb)*.5, 9.2, 9.9, 10.6)])
    t.append((f'sheet([{",".join(liste(r) for r in zip(*st[:-1]))}],t=.14,closed=true)', ('gefaess', 'leder', 'leder', 0)))
    t += [rund([H[0], (H[1][0], 11.15), (1.24, 11.27), (1.31, 11.42), (1.24, 11.57), (1.0, 11.6)], 20, ('gefaess', 'hals', 'hals', 0))]
    def kannel(r, z, f): return (z, [(r*(1-f*(i % 2))*sin(2*pi*i/28), -r*(1-f*(i % 2))*cos(2*pi*i/28)) for i in range(28)])
    t.append((loft([kannel(1.05, 11.55, .02), kannel(1.36, 11.88, .06), kannel(1.47, 12.3, .09), kannel(1.16, 12.66, .09), kannel(.6, 12.92, .06), kannel(.2, 13, 0)]), ('gefaess', 'knauf', 'knauf', 0)))
    for z, s in ((10.55, .02), (10.38, -.05), (9.8, .04), (9.64, 0), (10.1, .3), (10.1, -.3)): t.append(ring('schnur', 1.2 if z > 9.9 else 1.26, z, .085, 14, 4, s))
    P = [((x-752)*k, 0, (952-y)/70.2) for x, y in ((893, 285), (897, 335), (905, 400), (925, 458), (962, 487), (990, 470), (993, 425), (978, 375), (945, 325), (908, 283))]
    t.append((bahn(oval(0, 0, .2, .085, 6), [(1.0, 0, 10.35), (1.5, 0, 10.45), (1.85, 0, 10.2), (2.32, 0, 9.62)]), ('stange', 'riemen', [(1.0, 0, 10.35), (1.85, 0, 10.2), (2.2, 0, 9.6)], (0, -1, 0))))
    t.append((bahn(oval(0, 0, .2, .085, 6), speisform.glatt(P, 2)[:-1], True), ('stange', 'riemen', P, (0, -1, 0))))
    for i in (0, 1, 2): x = 2.05+.13*i; z = 9.95-.17*i; t.append(strang('schnur', [(x+.27*cos(a)*.75, .27*sin(a), z+.27*cos(a)*.66) for a in [2*pi*j/8 for j in range(8)]], .09, 4, True))
    return t


WB = [(0, .3), (.12, .55), (.3, .92), (.5, 1), (.68, .82), (.82, .42), (.93, .17), (1, .04)]       # Umriss eines Blütenblatts, Anteil der halben Breite
BLUETE = [('petal1', 88, 7.4, 2.5, -1.4), ('petal2', 12, 7.9, 2.2, 1.4), ('petal3', -56, 7.4, 2.2, 1.4), ('petal3', -126, 7.6, 2.2, -1.3), ('petal2', 168, 7.8, 2.2, -1.4)]
MITTE = (-.65, -.9, 29.6); NEIGE = -14
LAUB = [(774, 476), (795, 445), (825, 407), (850, 392), (882, 384), (930, 371), (964, 379), (930, 386), (902, 410), (872, 437), (832, 444), (800, 456)]
LAUB2 = [(733, 594), (712, 573), (686, 552), (657, 536), (651, 511), (640, 482), (612, 463), (583, 456), (618, 457), (652, 472), (686, 498), (712, 535), (727, 572)]


def petal(s, w, L, B, dreh_, fern):
    F = (0, .4, .8, 1) if fern else [f for f, _ in WB]; st = []
    for f in F:
        b = B*wert(WB, f); c = dreh_*max(0, f-.7)**2*8; tief = -.13*f*L-.9*max(0, (f-.7)/.3)**2; X = (-1, 0, 1) if fern else (-1, -.55, 0, .55, 1)
        y = lambda q: tief-.55*q*q*b/B+(0 if fern else .13*sin(f*11+q*2)*abs(q)); st.append((f*L, [(c+q*b, y(q)) for q in X]+[(c+q*b, y(q)+.13) for q in X[::-1]]))
    return (loft(st)+f' | rot(0,{90-w},0) | rot({NEIGE},0,0) | move{MITTE}', ('petal', s, w, L, [(f*L, B*wert(WB, f), dreh_*max(0, f-.7)**2*8) for f, _ in WB], MITTE))


def blume(fern=False):
    """Blume der Zwietracht: dunkelrote Blüte mit fünf Blättern und Dornen in einer Steinzeugvase, zusammen 37 cm hoch."""
    P = profil('vase', 9.2); A = ('gefaess', 'vase', 'vase', 0); q = lambda x, y, t=0: ((x-757)/26.1, t, (982-y)/26.1)
    tp = lambda x, y, z: (lambda c, s: (MITTE[0]+x, MITTE[1]+y*c-z*s, MITTE[2]+y*s+z*c))(cos(math.radians(NEIGE)), sin(math.radians(NEIGE)))
    S = [(.5, .3, 9.4)]+[q(*p) for p in ((748, 640, .2), (737, 590, .1), (740, 530, -.1), (760, 478, -.2), (772, 430, -.2), (771, 385, -.1), (756, 335, .1), (740, 292, .2))]+[tp(0, .95, -.35), tp(0, .4, 0)]      # der Stiel endet im Kelch
    if fern:
        t = [rund([(P[0][0], 0)]+[P[i] for i in (2, 5, 8, 10, 12)]+[(1.8, 13.5), (1.6, 11)], 8, A), strang('stiel', [S[0], S[2], S[5], S[8], S[-1]], .24, 3)]
        t.append((f'icosphere(1.35,subdiv=0) | move{tp(0, -.5, 0)}', ('kapsel',)))
        for U, s, r, o in ((LAUB, 'laub', (778, 364, 966, 474), (774, 476)), (LAUB2, 'laub2', (582, 450, 740, 600), (733, 594))): t.append(speisform.blatt(s, r, [U[i] for i in ((0, 3, 6, 9) if s == 'laub' else (0, 4, 7, 10))], o, 1/26.1, 0, 0, 0, q(*o), .06)); t.append(strang('stiel', [naechst([S[0], S[2], S[5], S[8]], q(*o)), q(*o)], .16, 3))
        return t+[petal(*b, True) for b in BLUETE]
    t = [rund([(P[0][0]-.25, 0), (P[0][0], .15)]+P[1:-1]+[(2.42, 13.5), (2.2, 13.72), (1.9, 13.6), (1.72, 13.1), (1.8, 11.8), (2.3, 10.2)], 26, A), strang('stiel', speisform.glatt(S, 2), .235, 6, ende=1.1)]
    for x, y, r in ((758, 322, 1), (752, 353, -1), (775, 404, 1), (752, 482, -1), (741, 552, 1)):
        o = naechst(S, q(x, y)); d = pi/2*r; t.append((loft([(0, kreis(.2, 5)), (.35, kreis(.11, 5)), (.75, [(a+.12, b) for a, b in kreis(.015, 5)])])+f' | rot(0,{62*r},0) | move({o[0]+.12*r:.3f},{o[1]:.3f},{o[2]:.3f})', ('kasten', 'dorn', 1.5)))
    for U, s, r, o, dz, kp in ((LAUB, 'laub', (778, 364, 966, 474), (774, 476), -16, -8), (LAUB2, 'laub2', (582, 450, 740, 600), (733, 594), 14, -8)):
        e = q(*o); t.append(speisform.blatt(s, r, U, o, 1/26.1, 0, kp, dz, (e[0], -.15, e[2]), .07)); t.append(strang('stiel', [naechst(S, e), (e[0], -.15, e[2])], .12, 5))
    t += [petal(*b, False) for b in BLUETE]
    # Samenkapsel mit Rippen und Krone, zeigt nach vorn; Kelch dahinter
    ka = lambda r, h, f: (h, [(r*(1-f*(i % 2))*cos(pi*i/10), r*(1-f*(i % 2))*sin(pi*i/10)) for i in range(20)])
    lage = f' | rot(90,0,0) | rot({NEIGE},0,0) | move{MITTE}'
    t.append((loft([ka(.7, -.1, 0), ka(1.2, .35, .1), ka(1.36, .8, .13), ka(1.15, 1.3, .13), ka(.62, 1.62, .1), ka(.55, 1.72, .1), ka(.72, 1.95, .25), ka(.3, 2.0, .1)])+lage, ('kapsel',)))
    t.append((loft([(-.75, kreis(.24, 8)), (-.35, kreis(.62, 8)), (.05, kreis(.9, 8))])+lage, ('kasten', 'stiel', 6)))
    for i in range(12):
        a = 2*pi*(i+.5)/12; r = 2.35+.25*(i % 2); R = [tp(1.1*cos(a), -.45, 1.1*sin(a)), tp(.75*r*cos(a), -1.05, .75*r*sin(a)), tp(r*cos(a), -1.35, r*sin(a))]
        t += [strang('faden', R, .07, 3), (f'sphere(.19,segs=6,rings=4) | move({R[2][0]:.3f},{R[2][1]:.3f},{R[2][2]:.3f})', ('kasten', 'faden', 1))]
    return t


def spange(n, G, a, halb, dick, Z, s='spange'):
    """Leiste auf dem Bauch, folgt dem Umriss G; je Höhe ein waagerechter Schnitt."""
    st = []
    for z in Z:
        r = wert([(q, p) for p, q in G], z); d = halb/r; st.append((z, [auf(R, a+w, 0)[:2] for R, w in ((r-.18, -d), (r+dick*.8, -d), (r+dick, -d*.7), (r+dick*.6, 0), (r+dick, d*.7), (r+dick*.8, d), (r-.18, d))]))
    return (loft(st), ('spange', a, halb, n))


def bogenfries(n, r, z0, z1, d, a0, s='bogen'):
    """Spitzbögen als feiner Draht auf dem Hals, je Feld einer, an der gemalten Stelle."""
    h = pi/n; F = [(-.94, 0), (-.94, .3), (-.72, .6), (-.4, .83), (0, .99), (.4, .83), (.72, .6), (.94, .3), (.94, 0)]
    return [strang(s, [auf(r, a0+2*h*i+f*h, z0+(z1-z0)*g) for f, g in F], d, 4) for i in range(n)]


def kette(s, P, n, a, b, d):
    t = []; T = speisform.glatt(P, 4); l = [0]
    for p, q in zip(T, T[1:]): l.append(l[-1]+math.dist(p, q))
    for i in range(n):
        x = (i+.5)*l[-1]/n; j = max(k for k in range(len(T)-1) if l[k] <= x); f = (x-l[j])/(l[j+1]-l[j]); p = [u+(v-u)*f for u, v in zip(T[j], T[j+1])]; e = [(v-u)/(l[j+1]-l[j]) for u, v in zip(T[j], T[j+1])]
        N = (0, 1, 0) if i % 2 else (-e[2], 0, e[0]); t.append(strang(s, [tuple(p[k]+e[k]*a*cos(w)+N[k]*b*sin(w) for k in range(3)) for w in [2*pi*m/8 for m in range(8)]], d, 3, True))
    return t


def moschusduft(fern=False):
    """Bernsteinglas in Silberspangen, 11 cm hoch, 7 cm breit; Deckel mit Kugel und Kettchen."""
    G, S = profil('moschus', 7), profil('silberhals', 7, 'moschus'); k = 7/375; A = ('sektor', 'glas', 6, pi/6, 'moschus'); B = ('gefaess', 'silber', 'silberhals', 0); R = 260*k/2
    if fern:
        return [rund([(G[0][0], 0)]+[G[i] for i in (2, 4, 6, 9)], 12, A), rund([(1.42, 7.45), S[2], S[4], S[6], (.4, 10), (.52, 10.5), (.1, 11)], 8, B)]+[spange('moschus', G, pi/6+pi/3*i, .27, .1, [G[j][1] for j in (0, 2, 4, 6, 9)]) for i in range(6)]
    t = [rund([(R-.15, .1)]+G+[(1.42, 7.55)], 36, A), rund([(R-.1, 0), (R+.04, .06), (R+.1, .28), (R+.04, .5), (R-.1, .56)], 30, ('gefaess', 'ring', 'moschus', 0))]
    t[1] = (t[1][0], ('ringband',))
    t.append(rund([(1.4, 7.44), (1.56, 7.48), (1.56, 7.68), (1.45, 7.74), (1.45, 8.72), (1.56, 8.78), (1.56, 8.85), (1.62, 8.88), (1.62, 9.06), (1.5, 9.12), (1.42, 9.3), (1.22, 9.58), (.86, 9.82), (.42, 9.95), (.42, 10.12), (.3, 10.16)], 26, B))
    t.append((f'sphere(.45,segs=14,rings=9) | move(0,0,10.55)', B)); t += bogenfries(8, 1.46, 7.76, 8.66, .055, 0)
    Z = [.4]+[G[j][1] for j in range(1, 9)]+[7.5]
    for i in range(6):
        a = pi/6+pi/3*i; t.append(spange('moschus', G, a, .23, .13, Z)); c = math.degrees(a); p = auf(R+.17, a, .3)
        t.append((f'box(.62,.22,.62) | bevel(all,.05) | rot(0,0,{c:.2f}) | move({auf(R+.06, a, 0)[0]:.3f},{auf(R+.06, a, 0)[1]:.3f},.32)', ('kasten', 'niet', 1.3))); t.append(kugel('niet', .19, p, 7, 5, .8))
    P = [((x-764)*k, 0, (842-y)/60.5) for x, y in ((797, 215), (825, 243), (855, 272), (880, 297), (890, 322), (882, 346), (862, 356), (848, 349))]
    return t+[strang('ring', [(.61+.22*cos(w), 0, 10.35+.22*sin(w)) for w in [2*pi*i/9 for i in range(9)]], .06, 4, True), strang('ring', [(1.62+.17*cos(w), 0, 8.12+.17*sin(w)) for w in [2*pi*i/9 for i in range(9)]], .06, 4, True)]+kette('ring', [(.86, 0, 10.3)]+P[1:-1]+[(1.76, 0, 8.05)], 13, .19, .115, .04)


BLAETTER = [[(792, 0, 5), (758, 0, 9), (715, 0, 17), (660, 0, 31), (605, 0, 35), (555, 0, 26), (515, 0, 13), (490, 0, 1)],
            [(768, 14, 5), (735, 20, 9), (705, 37, 19), (675, 57, 21), (650, 78, 15), (632, 96, 6), (627, 103, 1)], [(782, 24, 2), (765, 33, 8), (748, 48, 12), (733, 64, 10), (720, 78, 5), (711, 88, 1)]]       # y, Mitte ab Feldmitte, halbe Breite (Bildpunkte)


def heiligenduft(fern=False):
    """Milchweißes Glas mit aufgelegten Lilienblättern, 15 cm hoch, 9 cm breit; vergoldeter Hals und Knospe."""
    G, O, K = profil('heiligen', 9), profil('goldhals', 9, 'heiligen'), profil('knospe', 9, 'heiligen'); N = 5; k = 9/372; A = ('sektor', 'glas', N, -pi/N, 'heiligen'); g = [(q, p) for p, q in G]; B = ('gefaess', 'gold', 'goldhals', 0); C = ('gefaess', 'knospe', 'knospe', 0)
    if fern: return [rund([(2.2, 0)]+[G[i] for i in (2, 4, 6, 8, 10)], 10, A), rund([(1.85, 8.05), (1.7, 9.5), (1.8, 10.55)], 8, B), rund([(1.0, 10.5), K[2], K[4], K[6], (.15, 15)], 8, C)]
    t = [rund([(2.0, 0)]+G+[(1.8, 8.2)], 40, A)]
    for i in range(N):
        for j, B_ in enumerate(BLAETTER):
            for s in (1,) if j == 0 else (1, -1):
                st = []
                for y, c, h in B_:
                    z = (808-y)/43.2; r = wert(g, z); a = 2*pi*i/N+s*math.asin(min(.95, c*k/r)); w = math.asin(min(.9, h*k/r)); d = .2 if j == 0 else .16; e = min(1, h/12)
                    st.append((z, [auf(R, a+x, 0)[:2] for R, x in ((r-.22, -w), (r+.03, -w), (r+d*e, -w*.25), (r+d*e, w*.25), (r+.03, w), (r-.22, w))]))
                t.append((loft(st[::1] if st[0][0] < st[-1][0] else st[::-1]), A))
    t.append(rund([(1.75, 8.0), (1.88, 8.08), (1.9, 8.3), (1.84, 8.48), (1.68, 8.55), (1.68, 9.92), (1.84, 10.0), (1.86, 10.3), (1.76, 10.5), (1.2, 10.52)], 26, B)); t += bogenfries(8, 1.69, 8.55, 9.88, .06, 0)
    t.append(rund([(1.1, 10.4), (1.2, 10.55), (1.2, 10.72), (1.05, 10.82), (.8, 10.84)], 22, C))
    # Knospe: innen ein glatter Kern, außen sechs gedrehte Blätter, abwechselnd kurz und lang
    kn = sorted((q, p) for p, q in K); t.append(rund([(.8, 10.7)]+[(wert(kn, z)*.9, z) for z in (11.2, 11.8, 12.5, 13.2, 13.9, 14.5)]+[(.08, 15)], 14, C))
    for i in range(6):
        st = []; hoch = 14.75 if i % 2 else 14.25
        for f in (0, .15, .35, .55, .75, .9, 1):
            z = 10.75+(hoch-10.75)*f; r = wert(kn, z)*1.02+(.1 if f > .8 else 0); a = 2*pi*(i+.5)/6+.5*f; w = .62*sin(pi*(.18+.8*f))**.7+.02
            st.append((z, [auf(R, a+x, 0)[:2] for R, x in ((r*.78, -w), (r*.98, -w), (r*1.07, -w*.35), (r*1.07, w*.35), (r*.98, w), (r*.78, w))]))
        t.append((loft(st), C))
    return t


# ---------------------------------------------------------------- Dolche: liegen in der Scheide, längs X
def schnitt(hw, h, c, F=((1, .16), (.88, .44), (.62, .8), (.3, .97), (0, 1))):
    """Querschnitt für einen Loft längs X: halbe Breite hw, halbe Dicke h, Mitte auf Höhe c."""
    Y = [(-y, f) for y, f in F]+[(y, f) for y, f in F[-2::-1]]; return [(-(c-f*h), y*hw) for y, f in Y]+[(-(c+f*h), y*hw) for y, f in Y[::-1]]
FERN = ((1, .3), (.45, 1))
def hoehe(q, F=((0, 1), (.3, .97), (.62, .8), (.88, .44), (1, .16))): return wert(F, abs(q))


def liegend(H, je, lage):
    """Gemeinsame Hilfen eines Dolchs: H = [(px, halbe Breite px, halbe Dicke cm)] der Scheide, je = Bildpunkte je cm, lage(x) = Höhe der Achse."""
    X = lambda p: (p-765)/je; B = [(X(p), b/je) for p, b, _ in H]; D = [(X(p), d) for p, _, d in H]
    return X, B, D, lambda x, y, plus=0: (x, y, lage(x)+wert(D, x)*hoehe(y/wert(B, x))+plus)


def giftdolch(fern=False):
    """36 cm: rotbraune Lederscheide mit Naht und moosgrünem Band, grüner Griff, gebogene Parierstange, Knauf mit Eichenblatt."""
    je = 1444/36; H = [(526, 97, .74), (548, 90, .74), (700, 85, .62), (900, 74, .52), (1100, 59, .44), (1250, 43, .37), (1366, 31, .32)]; lage = lambda x: .8-.0212*(x+6.7)
    X, B, D, o = liegend(H, je, lage); y0 = 487; yy = lambda y: (y0-y)/je; O = lambda s, a, b, T: ('oben', s, (X(a), X(b)), [(X(p), w/je) for p, w in T], 0)
    F = FERN if fern else ((1, .16), (.88, .44), (.62, .8), (.3, .97), (0, 1)); L = lambda T, m=1: um_x(loft([(X(p), schnitt(w/je*m, d*m, lage(X(p)), F)) for p, w, d in T])); W = [(p, w) for p, w, _ in H]
    Gr = [(190, 40, .78), (240, 47, .85), (330, 56, .92), (420, 55, .88), (474, 50, .82)]; Ort = [(1362, 33, .36), (1375, 32, .36), (1420, 20, .27), (1466, 7, .14)]
    kx = X(108); kz = lage(kx); KN = ('flach', 'knauf', 'z', (kx-1.6, kx+1.6), (-1.85, 1.85), 'zwinge'); bl = lambda y: (489-y)/je
    q = [[(502, 440), (486, 385), (482, 340), (497, 296), (524, 276), (549, 284), (557, 300)], [(500, 535), (512, 580), (506, 628), (483, 662), (455, 670), (437, 652), (438, 634)]]; rolle = ((543, 302), (454, 643))
    if fern:
        t = [(L([H[0], H[3], H[6]]), O('leder', 545, 1362, W)), (L([Ort[0], Ort[3]]), O('ort', 1366, 1486, [(a, b) for a, b, _ in Ort])), (L([(158, 40, .76), Gr[2], Gr[4]]), O('griff', 190, 474, [(a, b) for a, b, _ in Gr]))]
        t.append((f'cyl(1.75,1.3,segs=8) | move({kx:.3f},0,{kz:.3f})', KN)); g = X(498); t.append((f'box(1.6,2.6,1.55) | move({g:.3f},0,{lage(g):.3f})', ('flach', 'block', 'z', (g-.65, g+.65), (-1.3, 1.3), 'zwinge')))
        for Q, r in ((q[0], 1), (q[1], -1)): P = [(X(x), yy(y), lage(X(x))) for x, y in (Q[0], Q[2], Q[4], Q[-1])]; t.append((bahn(kreis(.4, 4), P, ende=.7), ('stange', 'querstange', P, (0, 0, 1))))
        g = X(610); t.append((um_x(loft([(x, schnitt(wert(B, x)+.08, wert(D, x)+.08, lage(x), F)) for x in (X(585), X(635))])), ('kasten', 'band', 3)))
        return t
    t = [(L(H), O('leder', 545, 1362, W)), (um_x(loft([(X(p), schnitt(w/je, d, lage(X(p)))) for p, w, d in ((523, 96, .74), (527, 99, .79), (543, 97, .78), (547, 92, .74))])), O('mund', 523, 547, [(500, 98), (600, 98)])),
         (L(Ort), O('ort', 1366, 1466, [(a, b) for a, b, _ in Ort])), kugel('zwinge', .3, (X(1475), 0, lage(X(1475))+.02), 8, 6, 2), (L(Gr), O('griff', 190, 474, [(a, b) for a, b, _ in Gr]))]
    for s in (-1, 1):      # Naht: einzelne Stiche auf beiden Rändern
        for i in range(24):
            x = X(664+i*28.6); P = [o(x+dx, s*(wert(B, x)-.3+.02), dz) for dx, dz in ((-.24, -.02), (0, .05), (.24, -.02))]; t.append((bahn(oval(0, 0, .075, .06, 3), P), ('kasten', 'naht', 1.2)))
    for s in (-1, 1):      # grünes Band, zweimal schräg über die Oberseite, die Enden laufen um die Kante
        P = []
        for f in (-1.02, -.98, -.8, -.5, 0, .5, .8, .98, 1.02):
            x = X(610)+s*.62*f; P.append((x, f*(wert(B, x)+.04), lage(x)-.12 if abs(f) > 1 else lage(x)+wert(D, x)*hoehe(f)+.05+(.07 if s > 0 else 0)))
        t.append((bahn(oval(0, 0, .07, .3, 6), P), ('stange', 'band', P, (0, 0, 1))))
    g0, g1 = X(200), X(466); n = 60
    for s in (0, pi):      # Wicklung des Griffs
        P = []
        for i in range(n+1):
            x = g0+(g1-g0)*i/n; w = s-(x-g0)/1.9*2*pi; b = wert([(X(p), v/je) for p, v, _ in Gr], x); d = wert([(X(p), v) for p, _, v in Gr], x); e = (abs(cos(w))**1.0); P.append((x, b*cos(w), lage(x)+d*sin(w)*(.9+.12*abs(sin(2*w)))))
        t.append((bahn(kreis(.1, 4), P), O('griff', 190, 474, [(a, b) for a, b, _ in Gr])))
    t.append((um_x(loft([(X(p), schnitt(w/je, d, lage(X(p)))) for p, w, d in ((172, 38, .72), (175, 45, .8), (189, 45, .8), (193, 38, .72))])), O('zwinge', 172, 193, [(100, 45), (250, 45)])))
    # Knauf: flache Scheibe, das Eichenblatt liegt oben auf
    t.append((dreh([(0, -.72), (1.2, -.72), (1.62, -.46), (1.72, 0), (1.62, .46), (1.45, .62), (1.38, .56), (0, .56)], 24)+f' | scale(1,1.06,1) | move({kx:.3f},0,{kz:.3f})', KN))
    e = [(108, 430), (117, 438), (122, 452), (134, 447), (139, 456), (130, 466), (138, 468), (150, 476), (146, 488), (134, 490), (126, 494), (136, 502), (134, 514), (122, 514), (115, 520), (112, 538), (104, 538), (102, 520), (94, 516), (82, 516), (81, 503), (92, 495), (82, 490), (70, 488), (66, 476), (78, 468), (87, 467), (78, 457), (83, 447), (95, 452), (100, 438)]
    U = [((x-108)/je+kx, bl(y)) for x, y in e][::-1]; m = (kx, 0)
    t.append((loft([(kz+.4, U), (kz+.64, U), (kz+.76, [(m[0]+(a-m[0])*.72, b*.86) for a, b in U])]), KN))
    g = X(496); t.append((loft([(z, [(g+a*f, b*f2) for a, b in ((.62, -.55), (.62, .55), (.42, 1.3), (-.42, 1.3), (-.62, .5), (-.62, -.5), (-.42, -1.3), (.42, -1.3))]) for z, f, f2 in ((lage(g)-.8, .72, .8), (lage(g)-.45, 1, 1), (lage(g)+.45, 1, 1), (lage(g)+.84, .66, .72))]), ('flach', 'block', 'z', (g-.65, g+.65), (-1.35, 1.35), 'zwinge')))
    for Q, e in zip(q, rolle): P = [(X(x), yy(y), lage(X(x))) for x, y in Q]; t.append((bahn(oval(0, 0, .44, .46, 8), speisform.glatt([(P[0][0], P[0][1]*.7, P[0][2])]+P, 2), ende=.52), ('stange', 'querstange', P, (0, 0, 1)))); t.append(kugel('zwinge', .38, (X(e[0]), yy(e[1]), P[-1][2]), 9, 6, 2))
    return t


def schattendolch(fern=False):
    """36 cm: schwarze Lederscheide mit Linien und Bögen, Griff aus dunklem Holz mit Draht, gerade Parierstange, geschliffener Knauf."""
    je = 1438/36; H = [(545, 80, .74), (700, 73, .62), (850, 66, .54), (1000, 58, .47), (1150, 48, .41), (1290, 40, .37)]; lage = lambda x: .97-.0225*(x+6.6); my = 508
    X, B, D, o = liegend(H, je, lage); O = lambda s, a, b, T: ('oben', s, (X(a), X(b)), [(X(p), w/je) for p, w in T], 0)
    F = FERN if fern else ((1, .16), (.88, .44), (.62, .8), (.3, .97), (0, 1)); L = lambda T: um_x(loft([(X(p), schnitt(w/je, d, lage(X(p)), F)) for p, w, d in T])); W = [(p, w) for p, w, _ in H]
    Gr = [(156, 38, .8), (220, 52, .95), (290, 61, 1.02), (350, 60, 1.0), (410, 50, .88), (462, 41, .8)]; Ort = [(1262, 46, .43), (1285, 43, .42), (1380, 22, .27), (1460, 7, .14)]; GW = [(a, b) for a, b, _ in Gr]
    g = X(503); lz = lage(g); PA = ('flach', 'querstange', 'y', None, None, None)
    def kn(n): return (um_x(loft([(X(p), [(-lage(X(p))-d*sin(2*pi*(i+.5)/n), w/je*cos(2*pi*(i+.5)/n)) for i in range(n)][::-1]) for p, w, d in ((50, 26, .5), (92, 72, 1.12), (136, 40, .72))])), ('flach', 'knauf', 'z', (X(50), X(136)), (-1.85, 1.85), 'zwinge'))
    def stab(T): return (um_y(loft([(y, [(g-b, lz-h*.55), (g-b*.55, lz-h), (g+b*.55, lz-h), (g+b, lz-h*.55), (g+b, lz+h*.55), (g+b*.55, lz+h), (g-b*.55, lz+h), (g-b, lz+h*.55)]) for y, b, h in T])), ('stab', g, 4.12, .47))
    if fern: return [(L([H[0], H[2], H[5]]), O('leder', 545, 1262, W)), (L([Ort[0], Ort[3]]), O('ort', 1262, 1486, [(a, b) for a, b, _ in Ort])), (L([(128, 38, .7), Gr[2], (492, 41, .8)]), O('holz', 156, 462, GW)), kn(6), (f'box(1.1,8.24,1.35) | move({g:.3f},0,{lz:.3f})', ('stab', g, 4.12, .47)),
                     (um_x(loft([(X(p), schnitt(88/je, .8, lage(X(p)), F)) for p in (520, 552)])), O('mund', 520, 552, [(500, 88), (600, 88)]))]
    t = [(L(H), O('leder', 545, 1262, W)), (L(Ort), O('ort', 1262, 1460, [(a, b) for a, b, _ in Ort])), kugel('zwinge', .34, (X(1471), 0, lage(X(1471))+.04), 9, 6, 2), (L(Gr), O('holz', 156, 462, GW)), kn(8),
         stab([(-4.12, .42, .5), (-4.02, .5, .6), (-3.4, .42, .58), (-1.3, .38, .62), (-.45, .47, .82), (.45, .47, .82), (1.3, .38, .62), (3.4, .42, .58), (4.02, .5, .6), (4.12, .42, .5)])]
    t.append((f'box(1.9,1,.5) | move({g+.25:.3f},0,{lz:.3f})', ('kasten', 'zwinge', 3)))      # verdeckter Kern: verbindet Griff, Stange und Scheide
    for p, w, d in ((524, 88, .8), (539, 88, .8), (141, 41, .82), (153, 41, .82), (463, 42, .84), (475, 42, .84)):
        s = 'mund' if 500 < p < 600 else 'zwinge'; e = 7.5; t.append((um_x(loft([(X(p-e), schnitt(w/je-.12, d-.1, lage(X(p)))), (X(p-e*.5), schnitt(w/je, d, lage(X(p)))), (X(p+e*.5), schnitt(w/je, d, lage(X(p)))), (X(p+e), schnitt(w/je-.12, d-.1, lage(X(p))))])), O(s, p-e, p+e, [(0, w), (1600, w)])))
    P = []; g0, g1 = X(166), X(452); n = 72
    for i in range(n+1): x = g0+(g1-g0)*i/n; w = .5-(x-g0)/1.8*2*pi; b = wert([(X(p), v/je) for p, v, _ in Gr], x); d = wert([(X(p), v) for p, _, v in Gr], x); P.append((x, (b+.02)*cos(w), lage(x)+(d+.02)*sin(w)*(.9+.12*abs(sin(2*w)))))
    t.append((bahn(kreis(.1, 5), P), ('stange', 'draht', P, None)))
    # Linien und Bögen im Leder, erhaben an der gemalten Stelle; oben auf der Scheide
    Q = [[(664, 501), (800, 500), (1000, 503), (1238, 506)], [(664, 516), (800, 516), (1000, 516), (1238, 516)]]
    for s in (1, -1): Q += [[(556, my-s*76), (578, my-s*68), (592, my-s*50), (606, my-s*38), (622, my-s*22), (642, my-s*10), (664, my-s*8)], [(554, my-s*4), (566, my-s*17), (582, my-s*24), (598, my-s*37)]]
    for p in Q: P = [o(X(a), (my-b)/je, .015) for a, b in p]; t.append((bahn(kreis(.055, 4), P), O('leder', 545, 1262, W)))
    for s in (1, -1):
        for a, b in ((612, 46), (624, 54), (624, 40)): c = o(X(a), s*b/je, -.02); t.append((f'sphere(.13,segs=6,rings=4) | move({c[0]:.3f},{c[1]:.3f},{c[2]:.3f})', O('leder', 545, 1262, W)))
    # Zunge des Ortblechs, liegt auf dem Leder
    U = [(1268, 41), (1284, 30), (1272, 20), (1256, 22), (1236, 6), (1236, -6), (1256, -22), (1272, -20), (1284, -30), (1268, -41), (1310, -34), (1310, 34)]; z = lage(X(1280))
    t.append((loft([(z+.2, [(X(a), b/je) for a, b in U]), (z+.43, [(X(a), b/je) for a, b in U]), (z+.47, [(X(a)*.98+X(1290)*.02, b/je*.9) for a, b in U])]), ('ortzunge', X(1236), X(1400))))
    return t


# ---------------------------------------------------------------- alle Knoten
def alle(): return {w: [(n, f(), None), (n+'_Fern', f(True), None)] for w, n, f in (('politur', 'Politur', politur), ('fechterduft', 'Fechterduft', fechterduft), ('blume', 'Blume', blume), ('moschusduft', 'Moschusduft', moschusduft), ('heiligenduft', 'Heiligenduft', heiligenduft), ('giftdolch', 'Giftdolch', giftdolch), ('schattendolch', 'Schattendolch', schattendolch))}


def szenen(): return {w: [f'k{ki}_t{ti} = {t[0]}' for ki, k in enumerate(K) for ti, t in enumerate(k[1])] for w, K in alle().items()}


def zuordnen(P, N, C, a, LAGE, np):
    art = a[0]; n = len(P); x, y, z = P.T; name = np.empty(n, object); u = np.zeros(n); v = np.zeros(n); alle = np.ones(n, bool); tri = lambda q: np.abs((q+1) % 2-1)
    def setze(m, s, uu, vv): name[m] = s; u[m] = np.broadcast_to(uu, n)[m]; v[m] = np.broadcast_to(vv, n)[m]
    def lang(Z):
        L = [0]
        for p, q in zip(Z, Z[1:]): L.append(L[-1]+math.hypot((q[3]-q[2]-p[3]+p[2])/2, q[1]-p[1]))
        return np.interp(z, [p[0] for p in Z], [q/L[-1] for q in L])
    w0 = np.arctan2(C[:, 0], -C[:, 1]); w = np.where(np.hypot(x, y) < 1e-6, w0, np.arctan2(x, -y)); w = w0+(w-w0+pi) % (2*pi)-pi
    if art == 'sektor':
        _, s, k, ph, um = a; i = np.floor((w0-ph)/2/pi*k); setze(alle, s, lang(RAND[um]), np.clip((w-ph)/2/pi*k-i, 0, 1)); m = np.abs(N[:, 2]) > .97; setze(m, s, .45+x/40, .5+y/40)
    elif art == 'spange':
        d = (w-a[1]+pi) % (2*pi)-pi; setze(alle, 'spange', lang(RAND[a[3]]), np.clip(d*np.hypot(x, y)/a[2]/2+.5, 0, 1))
    elif art == 'ringband': setze(alle, 'ring', tri(w/pi*3), np.clip(1-z/.56, 0, 1))
    elif art == 'lappen':
        c, s = cos(math.radians(52)), sin(math.radians(52)); X, Y = x*c+y*s, y*c-x*s; r = -Y; setze(alle, 'lappen', np.clip((X+2.6)/5.2, 0, 1), np.clip(np.where(z > 6.6, (r-5)/2.6*.28, .28+(7-z)/6.4*.72), 0, 1))
    elif art == 'kapsel':
        c, s = cos(math.radians(NEIGE)), sin(math.radians(NEIGE)); X, Y, Z = x-MITTE[0], y-MITTE[1], z-MITTE[2]; Z = Z*c-Y*s; setze(alle, 'kapsel', .5+X/2.9, .5-Z/2.9)
    elif art == 'petal':
        _, s, r, L, W, o = a; c, q = cos(math.radians(NEIGE)), sin(math.radians(NEIGE)); X, Y, Z = x-o[0], y-o[1], z-o[2]; Y, Z = Y*c+Z*q, Z*c-Y*q; t = math.radians(90-r); X, Z = X*cos(t)-Z*sin(t), X*sin(t)+Z*cos(t)
        h = np.interp(Z, [p[0] for p in W], [p[1] for p in W]); m = np.interp(Z, [p[0] for p in W], [p[2] for p in W]); setze(alle, s, np.clip(Z/L, 0, 1), np.clip((X-m)/h/2+.5, 0, 1))
    elif art == 'oben':
        _, s, (x0, x1), W, ym = a; h = np.interp(x, [p[0] for p in W], [p[1] for p in W]); setze(alle, s, np.clip((x-x0)/(x1-x0), 0, 1), np.clip(.5-(y-ym)/h/2, .02, .98))
    elif art == 'stab': setze(alle, 'querstange', .5-y/a[2]/2, np.where(np.abs(N[:, 0]) > .8, .5+(z-C[:, 2].mean())/2.2, .5+(x-a[1])/a[3]/2)); m = np.abs(N[:, 1]) > .8; setze(m, 'querstange', .03+(x-a[1])/40, .5+(z-.9)/2)
    elif art == 'ortzunge': setze(alle, 'ort', np.clip((x-a[1])/(a[2]-a[1])*.55+.02, 0, 1), np.clip(.5-y/2.4, .05, .95))
    else: return speisform.zuordnen(P, N, C, a, LAGE, np)
    return name, u, v


if __name__ == '__main__': bauen(*sys.argv[1:3], szenen())
