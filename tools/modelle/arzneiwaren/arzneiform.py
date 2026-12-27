"""Arzneiwaren: Formen für Sculta (Geometrie). Farbe, Verschattung und Export macht ../schmiedewaren/bau.py --satz=arznei.

Maße in Zentimetern, X quer, Y Tiefe (vorn = -Y), Z hoch. Jedes Gefäß hat den Ursprung unten in der Mitte.
Zuordnung der Farbe:
  ('gefaess', streifen, umriss, ab, teil)   Drehkörper um Z: Länge folgt dem Umriss aus arzneistreifen.py, quer die Vorderseite, hinten gespiegelt;
                                      über der Höhe ab nur die linke Bildhälfte (davon der Anteil teil), weil rechts Schnur, Zweig oder Anhänger gemalt sind
  ('scheibe', streifen, r, 0)         ebene Scheibe von oben; mit 1 als halbes Rund abgewickelt (Länge = Winkel, quer = Halbmesser) und gespiegelt
Aufruf: python3 arzneiform.py <sculta> <ablage>; jeder Lauf legt darin einen neuen Ordner an (letzte Zeile FORMORDNER …)
"""
import math, os, random, sys
sys.dont_write_bytecode = True
HIER = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HIER]+[os.path.join(HIER, '..', w) for w in ('schmiedewaren', 'holzwaren')]
from form import an, bahn, bauen, dreh, exportiert, fertig, kreis, liste, loft, oval, um_y, pi, sin, cos  # noqa: E402,F401 (fertig und exportiert nutzt bau.py)
from holzform import zuordnen as holz_zuordnen  # noqa: E402
from arzneistreifen import HAUBE, RAND  # noqa: E402

STOFF = 'Arzneiware_'
WEITE = dict(farbe=.03, kraeuterschnaps=.03, heilsalbe=.02, rosenwasser=.03, gegengift=.02, theriak=.03, zinnober=.03)      # Reichweite der Verschattung in m


def profil(n, breit, unten=0):
    """Halbmesser aus dem Umriss im Bild; breit = größte Breite in cm."""
    Z = RAND[n]; k = breit/max(b-a for _, _, a, b in Z); return [((b-a)/2*k, max(unten, z)) for z, _, a, b in Z]


def rund(P, n, art, dicht=True):
    return (dreh(([(0, P[0][1])] if P[0][0] else [])+P+([(0, P[-1][1])] if P[-1][0] and dicht else []), n), art)


def haube(n, k, falten, tief, fern, ueber=1.0):
    """Tuch über der Öffnung: unten ein gefältelter Saum, an der Schnur eingezogen, oben rund. Voll, damit es dicht ist."""
    Z = HAUBE[n]; m = 8 if fern else 20; q = random.Random(n); ph = q.uniform(0, 6); st = []
    G = [(z, (b-a)/2*k) for z, _, a, b in Z]
    if not fern: G = [G[0], G[1], G[2], G[3], (G[4][0]*.75+G[3][0]*.25, G[4][1]*.7+G[3][1]*.3), (G[4][0], G[4][1]*.72)]
    else: G = [G[0], G[2], G[3], G[4]]
    for i, (z, r) in enumerate(G):
        w = 0 if fern else tief*(1, .4, .12, .1, .05, 0)[i]
        st.append((z, [(r*(1+w*(sin(falten*a+ph)+.4*sin(falten*2.3*a)))*cos(a), r*(1+w*(sin(falten*a+ph)+.4*sin(falten*2.3*a)))*sin(a)) for a in [2*pi*j/m for j in range(m)]]))
    return (loft(st), ('gefaess', 'haube', 'haube_'+n, 0))


def ring(r, z, d, fern=False, n=12): return (bahn(kreis(d, 4 if fern else 5), [(r*cos(2*pi*i/n), r*sin(2*pi*i/n), z+.12*sin(4*pi*i/n)) for i in range(n)], True), ('stange', 'schnur', [(r*cos(2*pi*i/8), r*sin(2*pi*i/8), z) for i in range(9)], None))
def faden(P, d, n=6, ende=1): return (bahn(kreis(d, n), P, ende=ende), ('stange', 'schnur', P, None))
def knoten(x, y, z, r): return (f'sphere({r},segs=6,rings=4) | move({x},{y},{z})', ('kasten', 'schnur', 6))


# ---------------------------------------------------------------- die Waren
def farbe(fern=False):
    """Offener Tontopf 14 cm hoch, 15 cm breit, mit gedämpftem Blau."""
    n = 9 if fern else 28; P = profil('farbe', 15); A = ('gefaess', 'topf', 'farbe', 0)
    if fern: return [rund([P[0], P[2], P[4], P[5], (5.9, 12.2), (6.5, 13.4), (6.1, 14), (5.6, 12.6)], n, A), (dreh([(0, 12), (5.7, 12), (5.7, 12.7), (0, 12.7)], n), ('scheibe', 'blau', 5.8, 0))]
    P = [(P[0][0]-.3, 0), (P[0][0], .3)]+P[1:-1]+[(6.05, 11.2), (5.85, 12.0), (6.1, 12.7), (6.5, 13.1), (6.62, 13.5), (6.45, 13.9), (6.1, 14), (5.75, 13.75), (5.5, 13.1), (5.45, 12.2)]
    return [rund(P, n, A), (dreh([(0, 11.9), (5.6, 11.9), (5.62, 12.45), (4.9, 12.6), (4.2, 12.5), (3.2, 12.66), (2.4, 12.54), (1.2, 12.7), (0, 12.62)], 24), ('scheibe', 'blau', 5.75, 0))]


ZWEIG = [(808, 212), (800, 262), (776, 282), (782, 292), (800, 285), (806, 300), (770, 310), (758, 335), (770, 345), (764, 372), (785, 360), (800, 340), (812, 350), (806, 380), (818, 390), (808, 425), (822, 430), (830, 448), (846, 425), (858, 440), (868, 470), (880, 482), (892, 494), (893, 450), (905, 440), (922, 437), (905, 412), (915, 405), (900, 388), (878, 372), (876, 342), (878, 336), (864, 313), (845, 300), (828, 296), (822, 262), (820, 214)]
SPITZE = [(835, 185), (840, 150), (843, 120), (851, 126), (855, 98), (868, 107), (874, 86), (889, 72), (894, 78), (890, 97), (908, 98), (917, 108), (904, 123), (893, 130), (906, 146), (903, 156), (884, 153), (877, 168), (856, 163), (846, 184)]


def kraeuterschnaps(fern=False):
    """Steinzeugflasche 24 cm hoch, 13 cm breit; Leinen, Schnur, Holzpflock, Kräuterzweig."""
    P = profil('kraeuterschnaps', 13); A = ('gefaess', 'krug', 'kraeuterschnaps', -1)
    if fern: return [rund([(P[0][0], 0)]+[P[i] for i in (2, 4, 6, 8, 11)]+[(1.9, 19)], 8, A), haube('kraeuterschnaps', .0285, 0, 0, True), (loft([(22.5, oval(0, 0, .9, .9, 6)), (24, oval(0, 0, .9, .9, 6))]), ('kasten', 'pflock', 3))]
    n = 20; fuss = [(0, 3.55), (.35, 3.95), (.8, 3.85), (1.5, 3.75)]      # Wellenfuß
    t = [(loft([(z, [(r*(1+(.035 if z < .9 else .01)*cos(13*a))*cos(a), r*(1+(.035 if z < .9 else .01)*cos(13*a))*sin(a)) for a in [2*pi*i/39 for i in range(39)]]) for z, r in fuss]), A),
         rund([(3.7, 1.4)]+P[2:4]+P[5:8]+P[9::2]+[(1.95, 20)], n, A), haube('kraeuterschnaps', .0285, 7, .085, False),
         (loft([(22.5, oval(0, 0, .8, .8, 9)), (23.9, oval(0, 0, .92, .92, 9)), (24, oval(0, 0, .8, .8, 9))]), ('kasten', 'pflock', 3))]
    for z in (19.75, 20.25): t.append(ring(2.02, z, .24))
    t.append(knoten(.95, -1.95, 20.0, .46)); t.append(knoten(1.05, -2.38, 19.75, .44)); t.append(faden([(1.0, -2.05, 20), (1.6, -2.5, 18.9), (2.3, -2.75, 17.6), (2.9, -3.0, 16.6)], .21, 5))
    e = lambda p, k=.030: ((p[0]-820)*k, (p[1]-215)*k)
    # Zweig: flaches Stück mit dem Umriss aus dem Bild, liegt schräg auf dem Bauch; Neigung wie die Flasche
    for U, w, x, y, z in ((ZWEIG, 27, .95, -2.62, 19.6), (SPITZE, -14, .75, -2.4, 19.0)):
        Q = [e(p) for p in U]; k = f'extrude2d({liste([(a, -b) for a, b in Q])},-.11,.11)'
        t.append((um_y(k).replace('rot(90,0,0)', f'rot({90-w},0,0)')+f' | rot(0,0,14) | move({x},{y},{z})', ('zweig', x, y, z, w)))
    return t


def dosenleib(fern):
    P = profil('dose', 9); n = 9 if fern else 24; A = ('gefaess', 'dose', 'dose', 1.6)
    if fern: return P, n, A, [P[0], P[2], P[4], (4.1, 5.4)]
    return P, n, A, [(P[0][0]-.1, 0), (P[1][0]-.25, .12), P[1], P[2], P[3], (4.48, 3.5), (4.36, 4.7), (4.2, 5.35), (4.1, 5.4)]


def heilsalbe(fern=False):
    """Gedrechselte Holzdose 7 cm hoch, 9 cm breit, geschlossen."""
    P, n, A, Q = dosenleib(fern); D = ('scheibe', 'deckel', 3.87, 1)
    if fern: return [rund(Q, n, A), (dreh([(0, 5.4), (4.15, 5.4), (4.05, 6.15), (0, 6.25)], n), D), (dreh([(0, 6.1), (.6, 6.3), (.5, 7), (0, 7)], 5), ('kasten', 'holz', 8))]
    return [rund(Q, n, A), (dreh([(0, 5.36), (4.0, 5.36), (4.14, 5.5), (4.14, 5.95), (4.0, 6.12), (3.65, 6.16), (3.52, 6.11), (3.38, 6.18), (0, 6.26)], n), D),
            (dreh([(0, 6.2), (.5, 6.2), (.42, 6.38), (.62, 6.55), (.64, 6.75), (.45, 6.95), (0, 7)], 9), ('kasten', 'holz', 8))]


def heilsalbe_offen(fern=False):
    """Dieselbe Dose offen, mit graugrüner Salbe; der Deckel lehnt rechts."""
    P, n, A, Q = dosenleib(fern); Q = Q[:-1]+[(4.2, 5.35), (4.1, 5.42), (3.8, 5.42), (3.7, 5.3), (3.7, 4.6)] if not fern else Q+[(3.75, 5.4), (3.75, 4.7)]
    t = [rund(Q, n, A), (dreh([(0, 4.4), (3.78, 4.4), (3.78, 4.85), (0, 4.95)], n) if fern else dreh([(0, 4.4), (3.78, 4.4), (3.78, 4.8), (3.0, 4.95), (2.2, 4.87), (1.2, 5.05), (0, 5.1)], 20), ('scheibe', 'salbe', 3.85, 0))]
    w = 66; lage = f' | rot(0,{w},0) | move(4.97,-.7,{4.15*sin(w*pi/180):.4f})'      # Deckel steht auf der Kante und lehnt am Dosenrand
    if fern: return t+[(dreh([(0, -.1), (4.1, -.1), (4.1, .6), (0, .7)], n)+lage, ('deckel_lage', w))]
    return t+[(dreh([(0, -.1), (4.0, -.1), (4.14, .05), (4.14, .5), (4.0, .67), (3.65, .71), (3.52, .66), (3.38, .73), (0, .81)], n)+lage, ('deckel_lage', w)),
              (dreh([(0, .75), (.5, .75), (.42, .93), (.62, 1.1), (.64, 1.3), (.45, 1.5), (0, 1.55)], 9)+lage, ('kasten', 'holz', 8))]


def rosenwasser(fern=False):
    """Waldglas 22 cm hoch, 10 cm breit: langer Hals, Leinen, Rosenknospe am Faden."""
    P = profil('rosenwasser', 10); A = ('gefaess', 'glas', 'rosenwasser', 0)
    if fern: return [rund([(P[0][0], 0)]+[P[i] for i in (3, 5, 7, 8, 10)]+[(1.05, 18.5)], 8, A), haube('rosenwasser', .0268, 0, 0, True)]
    t = [rund([(P[0][0]-.25, 0)]+P[:8]+P[8::2]+[(1.05, 19.4)], 20, A), haube('rosenwasser', .0268, 8, .07, False), ring(1.73, 19.55, .2), ring(1.73, 19.95, .2), knoten(.95, -1.5, 19.75, .38)]
    F = [(.95, -1.6, 19.7), (1.75, -1.9, 18.6), (2.05, -1.9, 16.8), (2.1, -1.85, 15.4)]; t.append(faden(F, .1, 4))
    t.append((f'revolve({liste([(0, 13.0), (.45, 13.05), (.85, 13.6), (.95, 14.2), (.75, 14.9), (.35, 15.35), (0, 15.5)])},segs=8) | move(2.1,-1.85,0)', ('knospe', 2.1, -1.85)))
    for i in range(4):      # Kelchblätter
        a = 2*pi*i/4+.4; c, s = cos(a), sin(a); t.append((bahn([(.26, 0), (0, .09), (-.26, 0), (0, -.09)], [(2.1+.3*c, -1.85+.3*s, 15.4), (2.1+.85*c, -1.85+.85*s, 14.9), (2.1+1.08*c, -1.85+1.08*s, 14.2)], ende=.15), ('knospe', 2.1, -1.85)))
    return t


def gegengift(fern=False):
    """Kugelflasche 14 cm hoch, 9 cm breit, dunkelgrünes Glas; Leinen, rotes Wachs, Silberplättchen mit Schlange."""
    P = profil('gegengift', 9); A = ('gefaess', 'glas', 'gegengift', 4.6, .70)
    if fern: return [rund([(P[0][0], 0)]+[P[i] for i in (2, 5, 7, 9, 10)]+[(1.05, 11.5)], 9, A), (dreh([(0, 11.2), (2.0, 11.2), (1.8, 13.4), (1.2, 14), (0, 14)], 7), ('gefaess', 'wachs', 'wachs', 0)), (um_y(dreh([(0, -.06), (1.27, -.06), (1.27, .14), (0, .14)], 7))+' | rot(-27,0,0) | move(0,-3.95,6.55)', ('scheibe_v', 'silber', 0, 6.55, 1.29))]
    t = [rund([(P[0][0]-.2, 0)]+P[1:10]+[P[11], (1.05, 11.9)], 22, A)]
    m = 18; q = random.Random(3); saum = lambda r, w: [(r*(1+w*sin(6*a+1)+w*.6*sin(11*a))*cos(a), r*(1+w*sin(6*a+1)+w*.6*sin(11*a))*sin(a)) for a in [2*pi*i/m for i in range(m)]]
    t.append((loft([(10.75, saum(2.15, .11)), (11.5, saum(1.85, .05)), (12.1, saum(1.6, .02))]), ('kasten', 'leinen', 4)))
    t.append((loft([(z, saum(r, w)) for z, r, w in ((11.65, 1.88, .05), (12.0, 1.98, .04), (12.6, 1.82, .02), (13.4, 1.8, .012), (13.85, 1.6, .012), (14, 1.2, .01))]), ('gefaess', 'wachs', 'wachs', 0)))
    for a, l in ((-2.25, 1.5), (-1.05, 1.9), (.6, 1.0), (1.9, 1.5), (3.3, .9)):      # Tropfen
        x, y = 1.93*cos(a), 1.93*sin(a); z = 12.0; t.append((loft([(z-l, oval(x*1.03, y*1.03, .16, .16, 6)), (z-l+.2, oval(x*1.05, y*1.05, .27, .27, 6)), (z+.3, oval(x*.96, y*.96, .32, .32, 6))]), ('gefaess', 'wachs', 'wachs', 0)))
    # Plättchen liegt auf der Kugel an, Faden vom Hals
    n = 20; w = 27; lage = lambda s: s+f' | rot({-w},0,0) | move(0,-3.95,6.55)'
    t.append((lage(um_y(dreh([(0, -.06), (1.2, -.06), (1.27, 0), (1.27, .14), (1.2, .2), (1.12, .14), (0, .14)], n))), ('scheibe_v', 'silber', 0, 6.55, 1.29)))
    S = [(.42, .75), (.1, .84), (-.2, .66), (-.12, .42), (.3, .34), (.52, .12), (.2, -.08), (-.4, -.1), (-.62, -.3), (-.3, -.5), (.3, -.42), (.58, -.62), (.2, -.8), (-.12, -.95), (.1, -1.02)]      # Schlange als Relief
    t.append((lage(bahn(kreis(.075, 4), [(x, -.17, z) for x, z in S], ende=.6)), ('scheibe_v', 'silber', 0, 6.55, 1.29)))
    for s in (-1, 1): t.append(faden([(s*1.32, -.35, 9.75), (s*1.0, -1.25, 9.45), (s*.5, -2.35, 8.85), (0, -3.05, 8.25)], .12, 5))
    t += [faden([(1.32*cos(a), 1.32*sin(a), 9.75) for a in [-.25+(pi+.5)*i/8 for i in range(9)]], .12, 5), knoten(0, -3.1, 8.2, .24), faden([(0, -3.1, 8.2), (0, -3.45, 7.75)], .13, 5)]
    return t


def theriak(fern=False):
    """Fayencegefäß 24 cm hoch, 11 cm breit, weiß mit blauem Rankenwerk; Pergament mit roter Schnur."""
    P = profil('theriak', 10.4); A = ('gefaess', 'fayence', 'theriak', 16.0)
    if fern: return [rund([(P[0][0], 0)]+[P[i] for i in (2, 5, 8, 13)]+[(4.4, 19.4)], 9, A), haube('theriak', .0288, 0, 0, True)]
    t = [rund([(P[0][0]-.25, 0), (P[0][0], .3)]+P[1:]+[(4.0, 20.2)], 22, A), haube('theriak', .0288, 9, .05, False), ring(4.0, 20.9, .24, n=16), knoten(1.7, -3.75, 20.85, .55)]
    for F in ([(1.6, -3.9, 20.8), (1.75, -4.95, 19.6), (1.8, -5.3, 18.2), (1.8, -5.25, 16.9)], [(1.9, -3.9, 20.8), (2.35, -4.75, 19.5), (2.65, -4.85, 18.3)]):
        t.append(faden(F, .2, 5)); x, y, z = F[-1]; t.append((loft([(z-1.0, oval(x, y, .3, .3, 6)), (z-.35, oval(x, y, .3, .3, 6)), (z, oval(x, y, .26, .26, 6)), (z+.2, oval(x, y, .16, .16, 6))]), ('kasten', 'schnur', 6)))
    return t


def zinnober(fern=False):
    """Flache Holzschale 14 cm breit, 5 cm hoch, mit rotem Pulver und einem Brocken."""
    P = profil('schale', 13.9); n = 10 if fern else 30; A = ('gefaess', 'schale', 'schale', 0); t = []
    if fern: return [rund([(P[0][0], 0), P[1], P[3], (7, 5), (6.4, 5), (5.4, 3.1)], n, A), (dreh([(0, 2.95), (5.4, 2.95), (5.6, 3.35), (0, 4.0)], n), ('scheibe', 'pulver', 5.6, 1)), ('icosphere(1,subdiv=0) | scale(1.4,1.2,.8) | move(.2,.3,4.2)', ('kasten', 'brocken', 4))]
    q = random.Random(6); t = [rund([(P[0][0]-.2, 0), (P[0][0], .2), P[1], (P[1][0]-.05, .85), P[2], (5.15, 2.2), P[3], (6.65, 4.0), (6.95, 4.65), (6.98, 4.85), (6.85, 5), (6.6, 5), (6.45, 4.85), (6.0, 3.9), (5.45, 3.1)], n, A)]
    W = [2*pi*i/22 for i in range(22)]; t.append((loft([(z, [(r*(1+q.uniform(-.02, .02))*cos(a), r*(1+q.uniform(-.02, .02))*sin(a)) for a in W]) for z, r in ((2.95, 5.2), (3.3, 5.55), (3.55, 4.4), (3.78, 3.0), (3.95, 1.6))]), ('scheibe', 'pulver', 5.6, 1)))
    B = [(3.5, .95), (3.75, 1.45), (4.25, 1.35), (4.7, .95), (5.0, .45)]; t.append((loft([(z, [((r*(1+q.uniform(-.13, .13)))*1.1*cos(a)+.25, (r*(1+q.uniform(-.13, .13)))*sin(a)+.35) for a in [2*pi*i/7+.2*k for i in range(7)]]) for k, (z, r) in enumerate(B)]), ('kasten', 'brocken', 4)))
    return t


# ---------------------------------------------------------------- alle Knoten
def alle():
    W = {w: [(n, f(), None), (n+'_Fern', f(True), None)] for w, n, f in (('farbe', 'Farbe', farbe), ('kraeuterschnaps', 'Kraeuterschnaps', kraeuterschnaps), ('heilsalbe', 'Heilsalbe', heilsalbe), ('rosenwasser', 'Rosenwasser', rosenwasser), ('gegengift', 'Gegengift', gegengift), ('theriak', 'Theriak', theriak), ('zinnober', 'Zinnober', zinnober))}
    W['heilsalbe'] += [('Heilsalbe_Offen', heilsalbe_offen(), None), ('Heilsalbe_Offen_Fern', heilsalbe_offen(True), None)]
    return W


def szenen(): return {w: [f'k{ki}_t{ti} = {t[0]}' for ki, k in enumerate(K) for ti, t in enumerate(k[1])] for w, K in alle().items()}


LINIEN = dict(RAND, wachs=[(11.4, 238, 655, 870), (12.6, 195, 664, 868), (13.4, 160, 670, 866), (14, 136, 705, 830)], **{'haube_'+k: v for k, v in HAUBE.items()})


def zuordnen(P, N, C, a, LAGE, np):
    art = a[0]; n = len(P); x, y, z = P.T; name = np.empty(n, object); u = np.zeros(n); v = np.zeros(n)
    def setze(m, s, uu, vv): name[m] = s; u[m] = np.broadcast_to(uu, n)[m]; v[m] = np.broadcast_to(vv, n)[m]
    alle = np.ones(n, bool); tri = lambda q: np.abs((q+1) % 2-1)
    def quer():      # 0 links, .5 vorn, 1 rechts; hinten gespiegelt; je Fläche ohne Sprung
        w = np.arctan2(x, -y)/pi; w0 = np.arctan2(C[:, 0], -C[:, 1])/pi; w = np.where(np.hypot(x, y) < 1e-6, w0, w); w = w0+(w-w0+1) % 2-1
        return np.where(w > .5, 1.5-w, np.where(w < -.5, -.5-w, w+.5))
    if art == 'gefaess':
        Z = LINIEN[a[2]]; L = [0]
        for p, q in zip(Z, Z[1:]): L.append(L[-1]+math.hypot(q[1]-p[1], q[2]-p[2]))
        uu = np.interp(z, [p[0] for p in Z], [q/L[-1] for q in L]); vv = quer(); vv = np.where(C[:, 2] > a[3], (.5-np.abs(vv-.5))*(a[4] if len(a) > 4 else 1), vv) if a[3] or a[1] == 'haube' else vv
        setze(alle, a[1], uu, vv)
        m = np.abs(N[:, 2]) > .97; setze(m, a[1], tri(x/9+.45)*.5+.2, tri(y/9+.4)*.5+.2)      # Boden und ebene Deckel
        if a[1] == 'haube': m = (N[:, 2] > .6) & (C[:, 2] > Z[3][0]); setze(m, 'haube', .82-.1*np.hypot(x, y)/3, .3+y/24)
    elif art == 'scheibe':
        w = np.arctan2(y, x); w0 = np.arctan2(C[:, 1], C[:, 0]); w = np.where(np.hypot(x, y) < 1e-6, w0, w); w = w0+(w-w0+pi) % (2*pi)-pi
        if a[3]: setze(alle, a[1], tri(w/pi), np.hypot(x, y)/a[2])
        else: setze(alle, a[1], .5+x/a[2]/2, .5-y/a[2]/2)
        if a[1] == 'deckel': setze((np.abs(N[:, 2]) < .6), 'holz', tri(np.arctan2(y, x)*4.1/8), tri(z/2.2)); setze(alle & (N[:, 2] < -.8), 'holz', tri(x/8), tri(y/2.2))
    elif art == 'deckel_lage':
        w = math.radians(a[1]); G = lambda Q, d: np.c_[(Q[:, 0]-d*4.97)*cos(w)-(Q[:, 2]-d*4.15*sin(w))*sin(w), Q[:, 1]+d*.7, (Q[:, 0]-d*4.97)*sin(w)+(Q[:, 2]-d*4.15*sin(w))*cos(w)]
        return zuordnen(G(P, 1), G(N, 0), G(C, 1), ('scheibe', 'deckel', 3.87, 1), LAGE, np)
    elif art == 'scheibe_v': setze(alle, a[1], (x-a[2])/a[4]/2+.5, .5-(z-a[3])/a[4]/2)
    elif art == 'zweig':
        w = math.radians(a[4]); c, s = cos(math.radians(14)), sin(math.radians(14)); X, Y, Zz = x-a[1], y-a[2], z-a[3]; X, Y = X*c+Y*s, Y*c-X*s; h = Zz*cos(w)+Y*sin(w)
        setze(alle, 'kraut', (X/.030+820-750)/180, (-h/.030+215-60)/440)
    elif art == 'knospe': setze(alle, 'rose', np.clip((z-13)/2.5, 0, 1), np.arctan2(x-a[1], -(y-a[2]))/pi*.5+.5)
    else: return holz_zuordnen(P, N, C, a, LAGE, np)
    return name, u, v


if __name__ == '__main__': bauen(*sys.argv[1:3], szenen())
