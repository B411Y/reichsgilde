"""Speis und Trank: Formen für Sculta (Geometrie). Farbe, Verschattung und Export macht ../schmiedewaren/bau.py --satz=speis.

Maße in Zentimetern, X quer, Y Tiefe (vorn = -Y), Z hoch. Ursprung unten in der Mitte (Henkel zählen nicht mit).
Zuordnungen wie in ../arzneiwaren/arzneiform.py, dazu:
  ('fass', 'daube')                       Dauben eines liegenden Fasses, Achse Y
  ('fassboden', streifen, r)              Boden des Fasses, untere Hälfte gespiegelt, weil dort der Hahn gemalt ist
  ('daube', n)                            stehender Krug aus n Dauben
  ('blatt', streifen, rechteck, ursprung, k, (w, kipp, dreh), ort)   flaches Stück mit dem Umriss aus dem Bild
Aufruf: python3 speisform.py <sculta> <ablage>; jeder Lauf legt darin einen neuen Ordner an (letzte Zeile FORMORDNER …)
"""
import math, os, random, sys
sys.dont_write_bytecode = True
HIER = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HIER]+[os.path.join(HIER, '..', w) for w in ('schmiedewaren', 'holzwaren', 'arzneiwaren')]
from form import an, bahn, bauen, dreh, exportiert, fertig, kreis, liste, loft, oval, platte, um_x, um_y, pi, sin, cos  # noqa: E402,F401
import arzneiform  # noqa: E402
from arzneiform import faden, rund  # noqa: E402
from speisstreifen import RAND  # noqa: E402

STOFF = 'Speisware_'
VERDECKT = ('koernermahlzeit', 'schaedelbrand')      # Waren, bei denen bau.py ganz im Inneren liegende Flächen weglässt
WEITE = dict(festbier=.05, duennbier=.03, starkbier=.03, weingeist=.03, kraeuterlikoer=.03, koernermahlzeit=.03, schaedelbrand=.03)
arzneiform.LINIEN.update(RAND)


def profil(n, breit):
    Z = RAND[n]; k = breit/max(b-a for _, _, a, b in Z); return [((b-a)/2*k, max(0, z)) for z, _, a, b in Z]


def ring(streifen, r, z, d, n=16, k=5, welle=.0): return (bahn(kreis(d, k), [(r*cos(2*pi*i/n), r*sin(2*pi*i/n), z+welle*sin(4*pi*i/n)) for i in range(n)], True), ('stange', streifen, [(r*cos(2*pi*i/8), r*sin(2*pi*i/8), z) for i in range(9)], None))
def glatt(P, k=3):       # Punkte auf einer weichen Kurve dazwischen
    R = []
    for i in range(len(P)-1):
        a, b, c, d = P[max(i-1, 0)], P[i], P[i+1], P[min(i+2, len(P)-1)]
        for j in range(k): f = j/k; R.append(tuple(.5*(2*b[m]+(c[m]-a[m])*f+(2*a[m]-5*b[m]+4*c[m]-d[m])*f*f+(3*b[m]-a[m]-3*c[m]+d[m])*f**3) for m in range(3)))
    return R+[P[-1]]
def henkel(P, breit, dick, n=6, ende=1): Q = P if n < 5 else glatt(P, 2); return (bahn(oval(0, 0, breit, dick, n), Q, ende=ende), ('stange', 'henkel', Q, (0, -1, 0)))


def blatt(streifen, rechteck, U, ursprung, k, w, kipp, dreh_z, ort, dick=.07):
    """Flaches Stück mit Umriss U aus dem Bild; k = cm je Bildpunkt, w dreht im Bild, dann kippen um X und drehen um Z."""
    c, s = cos(math.radians(w)), sin(math.radians(w)); Q = []
    for px, py in U: a, b = (px-ursprung[0])*k, -(py-ursprung[1])*k; Q.append((a*c-b*s, a*s+b*c))
    if sum(p[0]*q[1]-q[0]*p[1] for p, q in zip(Q, Q[1:]+Q[:1])) < 0: Q = Q[::-1]
    return (um_y(platte(Q, -dick, dick))+f' | rot({kipp},0,0) | rot(0,0,{dreh_z}) | move({ort[0]},{ort[1]},{ort[2]})', ('blatt', streifen, rechteck, ursprung, k, (w, kipp, dreh_z), ort))


# ---------------------------------------------------------------- die Waren
LAUB = [(783, 222), (770, 196), (752, 189), (735, 183), (713, 180), (707, 160), (713, 141), (734, 126), (716, 112), (705, 93), (725, 86), (748, 88), (746, 71), (770, 59), (795, 55), (821, 63), (825, 85), (813, 105), (802, 119), (830, 119), (854, 131), (858, 150), (849, 171), (832, 179), (815, 185), (800, 204)]
LAUB2 = [(997, 387), (985, 364), (970, 350), (958, 331), (949, 318), (958, 301), (972, 295), (976, 276), (990, 266), (1005, 273), (1014, 295), (1034, 289), (1051, 293), (1054, 314), (1044, 334), (1028, 342), (1014, 364)]
A = 22.3        # Höhe der Fassachse über dem Tisch
FASS = [(-22.5, 15.9), (-19.5, 17.0), (-14, 18.0), (-7, 18.7), (0, 19.0), (7, 18.7), (14, 18.0), (19.5, 17.0), (22.5, 15.9)]


def fassradius(y):
    for (a, r), (b, q) in zip(FASS, FASS[1:]):
        if a <= y <= b: return r+(q-r)*(y-a)/(b-a)


def festbier(fern=False):
    """Liegendes Fass 45 cm lang, 38 cm dick, auf Lagerholz; Weidenreifen, Holzhahn nach vorn, Hopfenranke."""
    n = 16 if fern else 32; L = FASS if not fern else [FASS[0], FASS[4], FASS[8]]      # fern je Daube zwei Flächen
    def schnitt(r): return [(r*(1 if fern or i % 2 else .985)*cos(2*pi*i/n), r*(1 if fern or i % 2 else .985)*sin(2*pi*i/n)) for i in range(n)]
    t = [(an(um_y(loft([(-y, schnitt(r)) for y, r in L[::-1]])), 0, 0, A), ('fass', 'daube'))]
    for s in () if fern else (-1, 1):       # Boden etwas zurückgesetzt wirkt durch den vorstehenden Reif
        t.append((an(um_y(dreh([(0, 22.4), (14.6, 22.4), (14.6, 22.62), (0, 22.62)], 24)+(' | rot(180,0,0)' if s > 0 else '')), 0, 0, A), ('fassboden', 'boden', 15.0)))
    if fern:
        for y0, y1 in ((-22.7, -16.6), (16.6, 22.7)): t.append((an(um_y(loft([(-y, schnitt(fassradius(max(-22.5, min(22.5, y)))+.7)) for y in (y1, y0)])), 0, 0, A), ('fassreif', 'boden')))      # Reifen als Band, Stirn = Fassboden
    else:
        for s in (-1, 1):
            for y, d, zu in ((22.3, .62, 0), (20.6, .55, 0), (19.2, .55, 0), (17.7, .6, 0)):
                r = fassradius(y)+d*.6; t.append((bahn(kreis(d, 5), [(r*cos(2*pi*i/24), s*y, A+r*sin(2*pi*i/24)) for i in range(24)], True), ('fassreif',)))
            for w in ((.35, 1.57, 2.8, 3.85, 5.55) if s < 0 else (.35, 1.57, 2.8)):       # Wickel um die äußeren Reifen, folgt dem Reif
                r = fassradius(21.5)+.35; q = [(w-.075, .0), (w-.06, 1.0), (w, 1.12), (w+.06, 1.0), (w+.075, .0)]
                t.append((an(um_y(platte([((r+e)*cos(a), (r+e)*sin(a)) for a, e in q], -1.55, 1.55)), 0, s*21.4, A), ('kasten', 'wickel', 5)))
    # Hahn
    def quer(P, k, y): return (an(um_y(dreh(P, k)), 0, y, A-9.2), ('kasten', 'hahn', 7))
    if fern: t += [quer([(0, 0), (1.3, 0), (1.3, 7), (0, 7)], 5, -22.4)]
    else:
        t += [quer([(0, 0), (2.4, 0), (2.4, .9), (1.4, 1.3), (1.25, 3), (1.9, 3.8), (2.0, 5.2), (1.5, 6.1), (1.1, 6.4), (1.1, 8), (.9, 8.2), (0, 8.2)], 10, -22.4),
              (an(dreh([(0, -3.2), (.7, -3.2), (.95, -1.2), (.95, 1.8), (1.25, 2.2), (1.25, 2.8), (.75, 3.4), (.7, 4.6), (1.1, 5.2), (0, 5.4)], 9), 0, -26.9, A-9.2), ('kasten', 'hahn', 7)),
              (an(um_x(loft([(-2.9, oval(0, 0, .4, .45, 7)), (-2.3, oval(0, 0, .75, .75, 7)), (-1.1, oval(0, 0, .55, .6, 7)), (0, oval(0, 0, .8, .8, 7)), (1.1, oval(0, 0, .55, .6, 7)), (2.3, oval(0, 0, .75, .75, 7)), (2.9, oval(0, 0, .4, .45, 7))])), 0, -26.9, A-9.2+5.5), ('kasten', 'hahn', 7))]
    # Lagerholz: zwei Böcke mit Mulde, zwei Leisten durchgesteckt
    ru = 17.0 if fern else 18.15; bogen = [(ru*sin(w), A-ru*cos(w)) for w in [(-.80+1.60*i/(4 if fern else 10)) for i in range(5 if fern else 11)]]
    U = [(-17.6, 0), (-12.2, 0), (-9.8, 2.2), (9.8, 2.2), (12.2, 0), (17.6, 0), (15.6, 9.9)]+bogen[::-1][0:]+[(-15.6, 9.9)]
    if fern: U = [(-17.6, 0), (17.6, 0), (15.6, 9.9)]+bogen[::-1]+[(-15.6, 9.9)]
    for y in (-15.6, 12.6): t.append((an(um_y(platte(U, -3, 0)), 0, y, 0), ('kasten', 'bock', 16)))
    if not fern:
        for x in (-13.6, 13.6): t.append((an('box(1.9,38,2.6) | bevel(all,.25)', x, 0, 4.6), ('kasten', 'leiste', 20)))
    # Hopfenranke auf der rechten Schulter, liegt auf dem Holz
    def auf(y, w, h=.35): r = fassradius(y)+h; return (r*sin(w), y, A+r*cos(w))
    if fern: return t+[blatt('laub', (700, 50, 864, 226), LAUB[::3], (783, 140), .075, 20, -58, 20, auf(-6, .15, .5), .05), blatt('laub2', (944, 260, 1060, 392), LAUB2[::3], (1000, 325), .062, 0, -30, 62, auf(4, .95, .2), .05), blatt('laub2', (944, 260, 1060, 392), LAUB2[::3], (1000, 325), .055, -60, -60, 78, auf(-1, .5, -.4), .05), blatt('laub2', (944, 260, 1060, 392), LAUB2[::3], (1000, 325), .05, 20, -72, -20, auf(-13, -.25, -.75), .05)]
    R = [auf(*p) for p in ((-15, -.35, .6), (-11, -.12, .9), (-6, .08, .7), (-1, .28, .8), (4, .48, .6), (7, .72, .9), (8, .95, .8), (6.5, 1.18, 1.0), (5.2, 1.38, .8))]; t.append((bahn(kreis(.3, 5), R, ende=.5), ('stange', 'ranke', R, None)))
    for st, Q, U, m0, k, w, kipp, z, o in (('laub', (700, 50, 864, 226), LAUB, (783, 140), .075, 15, -68, 10, auf(-6.5, .12, 1.5)), ('laub2', (944, 260, 1060, 392), LAUB2, (1000, 325), .062, -10, -38, 68, auf(5, .85, .5)), ('laub2', (944, 260, 1060, 392), LAUB2, (1000, 325), .05, 160, -72, -20, auf(-14, -.30, .75)), ('laub', (700, 50, 864, 226), LAUB, (783, 140), .04, 200, -60, 40, auf(1, .42, 1.6)),
        ('laub2', (944, 260, 1060, 392), LAUB2, (1000, 325), .046, 40, -74, 60, auf(-11.5, .12, .75)),
        ('laub2', (944, 260, 1060, 392), LAUB2, (1000, 325), .052, -60, -62, 78, auf(-2.2, .48, .8)),
        ('laub2', (944, 260, 1060, 392), LAUB2, (1000, 325), .05, 60, -46, 80, auf(8.6, .66, .9)),
        ('laub2', (944, 260, 1060, 392), LAUB2, (1000, 325), .046, 20, -24, 86, auf(9.4, 1.1, .8)),
        ('laub2', (944, 260, 1060, 392), LAUB2, (1000, 325), .04, 190, -70, -60, auf(-15.5, -.42, .7))):      # die kleinen füllen die Ranke auf
        t.append(blatt(st, Q, U, m0, k, w, kipp, z, o))
    for y, w in ((-9.5, .28), (-2.5, .52), (8.5, 1.12), (5.2, 1.25), (-12.6, .02), (2.6, .72), (7.6, 1.36)):      # Dolden
        x, yy, z = auf(y, w, 1.0); t.append((an(dreh([(0, -1.9), (.75, -1.3), (1.12, -.2), (1.0, .8), (.45, 1.6), (0, 1.75)], 8), x, yy, z), ('dolde', x, yy, z)))
        an_ = min((tuple(a+(b-a)*k/6 for a, b in zip(p, q)) for p, q in zip(R, R[1:]) for k in range(7)), key=lambda p: math.dist(p, (x, yy, z+1.4))); S = [(x, yy, z+.9), an_]      # Stiel bis in die Ranke
        t.append(faden(S, .13, 4)[:1]+(('stange', 'ranke', S, None),))
    return t


def duennbier(fern=False):
    """Krug aus zwölf Dauben, 18 cm hoch; vier Weidenreifen, Holzhenkel, Bier mit Schaum."""
    n = 12 if fern else 24; H = 18; r = lambda z: 7.0-1.55*z/H
    def s(q, f=1): return [(q*(1 if fern or i % 2 else .975)*f*cos(2*pi*i/n), q*(1 if fern or i % 2 else .975)*f*sin(2*pi*i/n)) for i in range(n)]
    aussen = loft([(0, s(r(0)-.2)), (.3, s(r(.3)))]+[(z, s(r(z))) for z in ((17.6,) if fern else (6, 12, 17.7))]+[(18, s(r(18)-.12))])
    t = [(aussen+f' | cut(revolve([(0,15.7),({r(16.2)-.8:.3f},15.7),({r(18)-.75:.3f},19),(0,19)],segs={n}))', ('daube', 12)),
         (dreh([(0, 16.0), (r(16.2)-.7, 16.0), (r(16.2)-.7, 16.55), (3.2, 16.7), (0, 16.6)] if not fern else [(0, 16.0), (r(16.2)-.7, 16.0), (r(16.2)-.7, 16.6), (0, 16.6)], n if fern else 18), ('scheibe', 'bier', r(16.2)-.7, 0))]
    P = [(5.2, 0, 15.9), (7.6, 0, 16.5), (9.6, 0, 16.1), (10.7, 0, 14.3), (10.7, 0, 11.3), (9.9, 0, 8.3), (8.4, 0, 6.2), (6.4, 0, 5.0)]
    if fern: return t+[henkel([P[0], P[2], P[4], P[7]], .9, .8, 4)]
    for z in (1.5, 2.7, 13.5, 14.7): t.append(ring('weide', r(z)+.18, z, .42, 20, 5, .08))
    return t+[henkel(P, .95, .85, 6)]


def starkbier(fern=False):
    """Steinzeugkrug 23 cm hoch mit Wellenfuß und Henkel."""
    P = profil('starkbier', 15.2); G = ('gefaess', 'krug', 'starkbier', 11.2); H = [(4.0, 0, 21.4), (6.2, 0, 22.6), (8.4, 0, 21.9), (9.6, 0, 19.6), (9.5, 0, 16.8), (8.4, 0, 14.2), (6.3, 0, 12.1)]
    if fern: return [rund([(P[0][0], 0)]+[P[i] for i in (3, 5, 7, 9, 11, 14)]+[(4.4, 23), (3.7, 23), (3.6, 21.6)], 9, G), (dreh([(0, 21.3), (3.7, 21.3), (3.7, 21.8), (0, 21.8)], 8), ('scheibe', 'bier', 3.7, 0)), henkel([H[0], (7.4, 0, 22.7), H[4], H[6]], .85, .6, 4)]
    m = 40; w = [2*pi*i/m for i in range(m)]
    fuss = [(z, [(r*(1+f*cos(10*a))*cos(a), r*(1+f*cos(10*a))*sin(a)) for a in w]) for z, r, f in ((0, 4.8, .05), (.5, 5.15, .05), (1.1, 4.95, .03), (1.9, 4.75, .0))]
    return [(loft(fuss), G), rund([(4.5, 1.5)]+P[2:4]+P[4:16:1][::1]+[(4.42, 22.3), (4.42, 22.8), (4.2, 23), (3.85, 22.9), (3.7, 22.4), (3.65, 20.8)], 22, G),
            (dreh([(0, 21.0), (3.75, 21.0), (3.75, 21.7), (2.6, 22.0), (1.2, 21.9), (0, 22.05)], 18), ('scheibe', 'bier', 3.75, 0)), henkel(H, .95, .62, 7)]


def weingeist(fern=False):
    """Helles Glas 17 cm hoch, Leinenrolle als Stopfen, Pergament, Schnur, rotes Siegel."""
    P = profil('weingeist', 9.6); G = ('gefaess', 'glas', 'weingeist', 11.9, .30)
    if fern: return [rund([(P[0][0], 0)]+[P[i] for i in (1, 6, 8, 10)]+[(2.3, 14)], 9, G), (dreh([(0, 13.4), (3.0, 13.4), (2.9, 15.4), (0, 15.4)], 8), ('stange', 'haut', [(3*cos(2*pi*i/8), 3*sin(2*pi*i/8), 14.4) for i in range(9)], None)), (dreh([(0, 15.2), (1.9, 15.2), (1.9, 17), (0, 17)], 7), ('scheibe', 'spirale', 1.95, 0))]
    q = random.Random(5); m = 28; w = [2*pi*i/m for i in range(m)]; z4 = lambda a: .5+.5*cos(4*a+.7)
    s = lambda r, f: [(r*(1+f*z4(a)+.02*sin(9*a))*cos(a), r*(1+f*z4(a)+.02*sin(9*a))*sin(a)) for a in w]
    t = [rund([(P[0][0]-.3, 0)]+P+[(2.4, 15.4)], 24, G),
         (loft([(12.9, s(2.75, .22)), (13.6, s(2.55, .10)), (14.15, s(2.42, .03)), (14.6, s(2.75, .03)), (15.1, s(2.92, .03)), (15.45, s(2.7, .05)), (15.5, s(1.9, 0))]), ('kasten', 'haut', 5)),
         (dreh([(0, 15.2), (1.85, 15.2), (1.92, 15.5), (1.92, 16.7), (1.75, 16.95), (0, 17)], 18), ('stopfen', 1.95)),
         ring('schnur', 2.55, 14.1, .16, 16, 5), ring('schnur', 2.56, 14.42, .16, 16, 5)]
    t.append((an(um_y(dreh([(0, 0), (.55, 0), (.66, .12), (.62, .3), (.42, .34), (.38, .26), (0, .26)], 14)), .35, -2.6, 14.2), ('scheibe_v', 'siegel', .35, 14.2, .68)))
    for x, x1 in ((.2, -.15), (.5, .95)): t.append(faden([(x, -2.62, 13.8), ((x+x1)/2, -2.95, 12.9), (x1, -3.0, 12.0)], .13, 4))
    return t


KRAUT = [(636, 230), (643, 232), (655, 262), (672, 270), (686, 278), (680, 286), (664, 280), (672, 296), (690, 312), (712, 322), (708, 334), (696, 330), (706, 344), (728, 340), (740, 352), (736, 362), (748, 380), (744, 394), (726, 382), (714, 402), (700, 392), (704, 410), (722, 418), (736, 430), (734, 448), (720, 450), (706, 442), (708, 452), (724, 462), (726, 478), (718, 492), (706, 486), (698, 460), (692, 444), (676, 446), (668, 432), (674, 414), (682, 404), (678, 390), (664, 398), (652, 394), (662, 372), (668, 352), (652, 344), (634, 342), (642, 322), (652, 306), (648, 280)]


def kraeuterlikoer(fern=False):
    """Dunkelgrünes Glas 23 cm hoch, langer Hals; Leinenstopfen mit grünem Wachs, Kräuterzweig am Hals."""
    P = profil('kraeuterlikoer', 10); G = ('gefaess', 'glas', 'kraeuterlikoer', -1); W = ('stange', 'wachs', [(1.6*cos(2*pi*i/8), 1.6*sin(2*pi*i/8), 22.3) for i in range(9)], None)
    if fern: return [rund([(P[0][0], 0)]+[P[i] for i in (2, 5, 7, 9, 11, 16, 17)]+[(1.9, 20.6)], 8, G), (dreh([(0, 20.5), (1.75, 20.5), (1.85, 22), (1.3, 23), (0, 23)], 6), W)]
    t = [rund([(P[0][0]-.25, 0), P[0]]+P[1:9]+P[9::2]+[(1.9, 20.7)], 22, G),
         (loft([(20.5, oval(0, 0, 1.5, 1.5, 12)), (20.9, oval(0, 0, 1.78, 1.78, 12)), (21.7, oval(0, 0, 1.82, 1.82, 12)), (22.2, oval(0, 0, 1.6, 1.6, 12))]), ('stange', 'leinen', [(1.8*cos(2*pi*i/8), 1.8*sin(2*pi*i/8), 21.3) for i in range(9)], None)),
         (dreh([(0, 21.6), (1.95, 21.6), (2.0, 22.0), (1.85, 22.5), (1.4, 22.85), (0, 23)], 14), W)]
    for a, l in ((-1.9, 1.9), (-.5, .6), (.8, 1.0), (2.4, 1.4), (3.7, .7)):
        x, y = 1.98*cos(a), 1.98*sin(a); t.append((loft([(21.9-l, oval(x, y, .15, .15, 6)), (21.9-l+.25, oval(x, y, .27, .27, 6)), (22.2, oval(x*.94, y*.94, .3, .3, 6))]), W))
    for z in (18.15, 18.5): t.append(ring('schnur', 1.52, z, .17, 12, 5))
    t.append((f'sphere(.34,segs=6,rings=4) | move(.95,-1.35,18.3)', ('kasten', 'schnur', 6)))
    t.append(blatt('kraut', (632, 215, 752, 495), KRAUT, (639, 230), .0269, -14, -17, 14, (1.0, -1.55, 18.4), .09))
    return t


def koernermahlzeit(fern=False):
    """Gedrechselte Holzschale 18 cm breit, 8 cm hoch, mit Körnerbrei und Holzlöffel."""
    P = profil('schale', 18); n = 10 if fern else 28; G = ('gefaess', 'schale', 'schale', 0); q = random.Random(4)
    L = [(3.2, .8, 6.4), (5.0, 1.4, 8.4), (6.6, 1.9, 10.2), (8.2, 2.4, 12.0)]
    if fern: return [rund([(P[0][0], 0), P[2], P[4], P[6], (9, 8), (8.2, 8), (7.8, 6)], n, G), (dreh([(0, 5.8), (7.9, 5.8), (7.9, 6.4), (0, 7.1)], n), ('brei',)), (bahn(kreis(.5, 4), [L[0], (9.25, 2.73, 13.2)]), ('stange', 'holz', [L[0], (9.25, 2.73, 13.2)], None))]
    t = [(dreh([(0, 0), (P[0][0]-.15, 0)]+P[:7]+[(9, 7.7), (8.85, 8), (8.45, 8), (8.25, 7.7), (7.9, 6.4), (7.3, 5.2), (0, 5.0)], n), G)]
    m = 26; w = [2*pi*i/m for i in range(m)]; t.append((loft([(z+dz, [(r*(1+q.uniform(-.035, .035))*cos(a), r*(1+q.uniform(-.035, .035))*sin(a)) for a in w]) for z, dz, r in ((5.3, 0, 7.2), (6.2, 0, 7.85), (6.55, 0, 7.0), (6.8, 0, 5.4), (6.95, 0, 3.4), (7.0, 0, 1.2))]), ('brei',)))
    for i in range(16):       # einzelne Körner obenauf
        a, r = q.uniform(0, 2*pi), 7*math.sqrt(q.random()); x, y = r*cos(a), r*sin(a)
        if x > 1 and y > -1.5 and r < 5.5: continue
        t.append((f'sphere(1,segs=6,rings=4) | scale(.75,.38,.3) | rot({q.uniform(-15, 15):.0f},{q.uniform(-15, 15):.0f},{q.uniform(0, 180):.0f}) | move({x:.3f},{y:.3f},{7.05-.09*r if r < 6 else 6.55:.3f})', ('brei',)))
    t.append((bahn(oval(0, 0, .52, .42, 7), [(1.6, .3, 6.2)]+L, ende=1.1), ('stange', 'holz', [(1.6, .3, 6.2)]+L, None)))
    t.append((f'sphere(1,segs=12,rings=8) | scale(1.9,1.25,.62) | cut(sphere(1,segs=12,rings=8) | scale(1.6,1.0,.6),at=(0,0,.35)) | rot(0,-38,17) | move(1.6,.35,6.75)', ('kasten', 'holz', 4)))
    d = [L[3][i]-L[2][i] for i in range(3)]; l = math.hypot(*d); d = [v/l for v in d]; e = lambda h: tuple(L[3][i]+d[i]*h for i in range(3))
    t.append((bahn(kreis(.74, 8), [e(-.45), e(-.1)]), ('kasten', 'holz', 4)))
    t.append((f'sphere(1,segs=7,rings=5) | scale(.95,.6,1.05) | rot(0,38,17) | move({e(.75)[0]:.3f},{e(.75)[1]:.3f},{e(.75)[2]:.3f})', ('kasten', 'knauf', 2.4)))
    return t


def schaedelbrand(fern=False):
    """Schwarzer Krug 21 cm hoch mit Henkel, Eisenband und Holzstopfen, darauf ein kleiner Schädel aus Bein."""
    P = profil('schaedelbrand', 14.2); G = ('gefaess', 'krug', 'schaedelbrand', -1); H = [(1.9, 0, 13.6), (3.6, 0, 14.9), (5.4, 0, 15.1), (7.8, 0, 14.0), (9.25, 0, 11.9), (9.25, 0, 9.6), (6.6, 0, 7.2)]
    zs = 19.7; B = ('bein', .0, zs)
    if fern: return [rund([(P[0][0], 0)]+[P[i] for i in (2, 4, 7, 10, 13, 16)]+[(2.4, 16.4)], 9, G), henkel([H[0], H[2], (9.8, 0, 11.9), H[6]], .75, .6, 4), (dreh([(0, 16.2), (1.5, 16.2), (1.55, 18.5), (0, 18.5)], 6), ('kasten', 'holz', 5)), ('icosphere(1,subdiv=1) | scale(1.3,1.25,1.3) | move(0,0,19.7)', B)]
    m = 40; w = [2*pi*i/m for i in range(m)]; s = lambda r, f: [(r*(1-f*abs(cos(5*a))**6)*cos(a), r*(1-f*abs(cos(5*a))**6)*sin(a)) for a in w]
    f = lambda z: .045 if 2 < z < 11.2 else .02 if 1.2 < z < 12 else 0          # zehn flache Rippen am Bauch
    Q = [(P[0][0]-.25, 0)]+P[:3]+P[3:14]+[P[16], (2.36, 15.5), (2.44, 15.8), (2.42, 16.2), (2.25, 16.45), (1.9, 16.5)]
    t = [(loft([(z, s(r, f(z))) for r, z in Q]), G), henkel(H, .82, .62, 8), (dreh([(0, 16.2), (1.42, 16.2), (1.52, 18.25), (1.4, 18.4), (0, 18.45)], 12), ('kasten', 'holz', 5)),
         (dreh([(2.0, 13.95), (2.36, 13.95), (2.42, 14.05), (2.42, 14.75), (2.36, 14.85), (2.0, 14.85)], 22), ('stange', 'eisen', [(2.4*cos(2*pi*i/8), 2.4*sin(2*pi*i/8), 14.4) for i in range(9)], None)),
         (an('box(.95,.35,1.05) | bevel(all,.08)', 0, -2.42, 14.4), ('kasten', 'eisen', 3)), ('sphere(.28,segs=8,rings=5) | move(0,-2.62,14.4)', ('kasten', 'eisen', 3))]
    k = lambda c, r: f'sphere(1,segs=18,rings=12) | scale({r[0]},{r[1]},{r[2]}) | move({c[0]},{c[1]},{c[2]})'
    # Schädel nach dem Bild leicht zur Seite geneigt, Gesicht nach vorn links
    t.append((f'union([{k((.22, .1, zs+.18), (1.14, 1.25, 1.12))},{k((-.42, -.62, zs-.62), (.62, .62, .55))},{k((-.52, -.72, zs-.95), (.52, .5, .34))},{k((-.95, -.55, zs-.15), (.3, .4, .3))},{k((.45, -.75, zs-.35), (.42, .4, .3))}]) | remesh(0.11) | decimate(0.22)'
              + ''.join(f' | cut(sphere({r},segs=10,rings=7),at=({x},{y},{z}))' for x, y, z, r in ((-.78, -1.02, zs+.26, .27), (.12, -1.17, zs-.12, .30), (-.52, -1.28, zs-.34, .15))), B))
    return t


# ---------------------------------------------------------------- alle Knoten
def alle():
    return {w: [(n, f(), None), (n+'_Fern', f(True), None)] for w, n, f in (('festbier', 'Festbier', festbier), ('duennbier', 'Duennbier', duennbier), ('starkbier', 'Starkbier', starkbier), ('weingeist', 'Weingeist', weingeist), ('kraeuterlikoer', 'Kraeuterlikoer', kraeuterlikoer), ('koernermahlzeit', 'Koernermahlzeit', koernermahlzeit), ('schaedelbrand', 'Schaedelbrand', schaedelbrand))}


def szenen(): return {w: [f'k{ki}_t{ti} = {t[0]}' for ki, k in enumerate(K) for ti, t in enumerate(k[1])] for w, K in alle().items()}


def zuordnen(P, N, C, a, LAGE, np):
    art = a[0]; n = len(P); x, y, z = P.T; name = np.empty(n, object); u = np.zeros(n); v = np.zeros(n); alle = np.ones(n, bool); tri = lambda q: np.abs((q+1) % 2-1)
    def setze(m, s, uu, vv): name[m] = s; u[m] = np.broadcast_to(uu, n)[m]; v[m] = np.broadcast_to(vv, n)[m]
    def winkel(p, q, cp, cq):       # Umlauf 0..1 ohne Sprung in der Fläche
        w0 = np.arctan2(cq, cp)/(2*pi); w = np.arctan2(q, p)/(2*pi); return w0+(w-w0+.5) % 1-.5
    if art == 'fass':
        w = winkel(x, z-A, C[:, 0], C[:, 2]-A)*8+.5; i = np.floor(winkel(C[:, 0], C[:, 2]-A, C[:, 0], C[:, 2]-A)*8+.5); setze(alle, 'daube', np.where(i % 2 > .5, (y+22.6)/45.2, 1-(y+22.6)/45.2), np.clip(w-i, 0, 1))
        m = np.abs(N[:, 1]) > .9; setze(m, 'daube', tri(x/30+.3), tri(z/30+.3))
    elif art == 'fassboden': h = np.abs(z-A); setze(alle, 'boden', x/a[2]/2+.5, .5-h/a[2]/2)
    elif art == 'fassreif' and len(a) > 1:       # fern: Band aus Weide, die Stirn zeigt den Fassboden
        w = winkel(x, z-A, C[:, 0], C[:, 2]-A)*4; setze(alle, 'weide', np.clip(w-np.floor(winkel(C[:, 0], C[:, 2]-A, C[:, 0], C[:, 2]-A)*4), 0, 1), .05+.9*np.clip((np.abs(y)-16.6)/6.1, 0, 1))
        setze(np.abs(N[:, 1]) > .9, 'boden', x/36.4+.5, .5-np.abs(z-A)/36.4)
    elif art == 'fassreif': setze(alle, 'weide', tri(winkel(x, z-A, C[:, 0], C[:, 2]-A)*4), tri(y/1.1))
    elif art == 'daube':
        w = winkel(x, y, C[:, 0], C[:, 1])*6; i = np.floor(winkel(C[:, 0], C[:, 1], C[:, 0], C[:, 1])*6); g = i % 2 > .5
        for m, s in ((g, 'daube'), (~g, 'daube2')): setze(m, s, 1-z/18, np.clip(w-i, 0, 1))
        m = np.abs(N[:, 2]) > .8; setze(m, 'daube', tri(np.arctan2(y, x)*1.2), tri(np.hypot(x, y)/3))
    elif art == 'brei': setze(alle, 'brei', tri(x/7+.15), tri(.5-y/12.6))
    elif art == 'dolde': setze(alle, 'dolde', tri(np.arctan2(x-a[1], -(y-a[2]))/pi*1.5+.5), .5-(z-a[3])/3.9)
    elif art == 'stopfen': setze(alle, 'rolle', tri(np.arctan2(x, -y)/pi*1.5+.5), np.clip((17-z)/1.8, 0, 1)); m = N[:, 2] > .6; setze(m, 'spirale', x/a[1]/2+.5, .5-y/a[1]/2)
    elif art == 'blatt':
        _, s, (x0, y0, x1, y1), (ox, oy), k, W, ort = a; w, kipp, dz = (math.radians(q) for q in W); X, Y, Z = x-ort[0], y-ort[1], z-ort[2]
        X, Y = X*cos(dz)+Y*sin(dz), Y*cos(dz)-X*sin(dz); Z = Z*cos(kipp)-Y*sin(kipp); p, q = X*cos(w)+Z*sin(w), Z*cos(w)-X*sin(w)
        setze(alle, s, (ox+p/k-x0)/(x1-x0), (oy-q/k-y0)/(y1-y0))
    elif art == 'bein':      # Gesicht aus dem Bild von vorn, hinten nur die glatte Schädeldecke
        k = 42.9; px, py = 757+(x-a[1])*k, 97-(z-a[2])*k; setze(alle, 'bein', (px-697)/119, (py-39)/119); m = C[:, 1] > .2; setze(m, 'bein', .62+.1*tri(x), .30-.1*tri(z))
    else: return arzneiform.zuordnen(P, N, C, a, LAGE, np)
    return name, u, v


if __name__ == '__main__': bauen(*sys.argv[1:3], szenen())
