"""Verkaufswagen für Arzneien und Duftwaren: ein gemeinsames Modell, zwei Dächer und zwei Sorten Bündel (Formen für Sculta).

Farbe, Verschattung und Export macht ../schmiedewaren/bau.py --satz=wagen. Punkte für Teile, Waren und Figuren macht punkte.py.
Maße in Zentimetern, X längs, Y Tiefe (vorn, zum Kunden hin = -Y), Z hoch, Ursprung am Boden unter der Mitte. Die Tür liegt bei -X.
Knoten: Wagen (immer), Dach_Arznei / Dach_Duft, Offen (Laden, obere Klappe, Stützen, Leiter, Kundentritt) oder Zu (Klappen und Riegel),
Buendel_Arznei / Buendel_Duft (nur offen), Tritt (innen, nur für Zwerg und Halbling als Verkäufer). Jeweils mit _Fern.
Eigene Zuordnung der Farbe, alles Übrige in ../lagerwaren/lagerform.py:
  ('lage', rx, rz, ort, maß, zuordnung)   Teil wurde skaliert, um X und Z gedreht und verschoben: erst zurückrechnen, dann zuordnen
  ('schindel', streifen, x0, x1, länge)   eine Reihe Schindeln eines Farbfelds, im Maß der Dachfläche
Aufruf: python3 wagenform.py <sculta> <ablage>
"""
import math, os, random, sys
sys.dont_write_bytecode = True
HIER = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HIER]+[os.path.join(HIER, '..', w) for w in ('lagerwaren', 'schmiedewaren', 'holzwaren', 'arzneiwaren', 'speiswaren')]
import lagerform  # noqa: E402
from lagerform import diele, ort  # noqa: E402
from form import bahn, bauen, dreh, exportiert, fertig, kreis, loft, um_x, pi, sin, cos  # noqa: E402,F401

STOFF = 'Verkaufswagen_'
WEITE = dict(wagen=.45); SCHATTEN = dict(wagen=(.46, .62)); SCHATTEN_FERN = dict(wagen=(.46, .62))
WEICH = ('rundum', 'plan')
VERDECKT = ('wagen',); RAND_INNEN = dict(wagen=1e-5)
PARTNER = {'Wagen': ('Dach_Arznei',), 'Dach_Arznei': ('Wagen',), 'Dach_Duft': ('Wagen',), 'Offen': ('Wagen', 'Dach_Arznei'), 'Zu': ('Wagen', 'Dach_Arznei'), 'Buendel_Arznei': (), 'Buendel_Duft': (), 'Tritt': (), 'Deichsel': (), 'Kundentritt': (), 'Unterlage': ()}
PARTNER.update({k+'_Fern': tuple(q+'_Fern' for q in v) for k, v in list(PARTNER.items())})

# ---------------------------------------------------------------- Maße
KX, KY = 150, 75                    # Kasten 3,0 x 1,5 m
DX, DY = 169, 86                    # Dach 3,4 x 1,8 m
BODEN, STAND = 55, 30               # Wagenboden, tiefer Standboden des Verkäufers
SX, SY = 76, 66                     # halbe Größe des Standbodens, zwischen den Achsen
LADEN, LUKE, LX = 115, 228, 143     # Ladentisch = mittlere Schulterhöhe der Passanten, Oberkante und halbe Breite der Luke
TIEF, HOCH = 59, 54                 # Länge der unteren und der oberen Klappe
BORD, KISTE = 152, 112              # Oberkante des Regals und des Bords für die Kiste
KIPP = 22                           # so weit steht die obere Klappe hoch
WAND, NEIG = 256, .8                # Unterseite des Dachs über der Wand, Steigung
AX, RAD = 100, 45                   # Achsen, Halbmesser der Räder
ALPHA = math.degrees(math.atan(NEIG)); LANG = DY/cos(math.radians(ALPHA)); REIHEN = 5; FELDER = 7
def unter(y): return WAND+(KY-abs(y))*NEIG
H = ('b1', 'b2', 'b3', 'b5')        # Bretter im Wechsel
UNTEN = 8                           # so weit reichen Leiter und Kundentritt in den Boden, für geneigte Plätze
TB, TH = 45, 40                     # Kundentritt: Breite einer Stufe, Tiefe


def lege(teil, rx=0, rz=0, p=(0, 0, 0), s=(1, 1, 1)):
    t, a = teil; t += '' if s == (1, 1, 1) else f' | scale({s[0]:.5f},{s[1]:.5f},{s[2]:.5f})'; t += f' | rot({rx:.4f},0,0)' if rx else ''; t += f' | rot(0,0,{rz:.4f})' if rz else ''
    return ort(t, *p), ('lage', rx, rz, p, s, a)


def tafel(x0, x1, P, s, k=0, L=170):
    """Brett in der Ebene YZ mit schrägem Ende, Maserung senkrecht."""
    Y, Z = [p[0] for p in P], [p[1] for p in P]; c = ((x0+x1)/2, (min(Y)+max(Y))/2, (min(Z)+max(Z))/2)
    return um_x(loft([(x0, [(-z, y) for y, z in P]), (x1, [(-z, y) for y, z in P])])), ('brett', s, 2, c, (x1-x0, max(Y)-min(Y), max(Z)-min(Z)), L, (k*.37) % 1)


def band(x0, x1, y0, y1, z0, z1, achse):
    """Eisenband: das Bild mit seinen Nägeln läuft genau einmal über die Länge."""
    t, a = diele(x0, x1, y0, y1, z0, z1, achse, 'band', kante=0); g = a[4]; return t, (*a[:5], g[achse], 0)


def rad(x, s, fern):
    """Rad 0,9 m; Form und Bild wie am kleinen Karren."""
    f = RAD/33; p = (x, s*82, RAD); T = []
    if fern: T = [(lagerform.kranz(27, 33, 2.2, 8, 0), ('felge', -5, 33))]+[(ort(f'box(3.4,2.4,56) | rot(0,{w},0)', -5, 0, 33), ('kasten', 'holm', 50)) for w in (0, 60, 120)]+[(ort('box(10,13,10)', -5, 0, 33), ('kasten', 'holm', 14))]
    else: T = lagerform.rad(0, s, False)
    return [lege((t+' | move(5,0,-33)', ('lage', 0, 0, (5, 0, -33), (1, 1, 1), a)), 0, 0, p, (f, 1, f)) for t, a in T]


def stuhl(x, y, s, fern, z=LADEN-3, t=17, h=22):
    """Knagge unter einem Brett: s = Richtung, in die sie ragt."""
    if fern: return []
    P = [(y, z), (y+s*t, z), (y+s*(t-1), z-4), (y+s*4.5, z-h), (y, z-h)]; P = P if s < 0 else P[::-1]
    return [tafel(x-3, x+3, P, 'pf', x, 60)]


# ---------------------------------------------------------------- Wagen
def wagen(fern=False):
    F = fern; t = []; A = dict(fern=F, L=170); k = 0
    # Fahrgestell
    for s in (-1, 1): t.append(diele(-KX+2, KX-2, *sorted((s*67, s*74.6)), 44, 52, 0, 'b2', **A))
    for x in (-AX, AX):
        t.append(diele(x-5, x+5, -81, 81, 40, 50, 1, 'pf', **A)); t += [q for s in (-1, 1) for q in rad(x, s, F)]
        if not F: t += [diele(x-7, x+7, *sorted((s*66, s*76)), 34, 44, 0, 'pf', L=60) for s in (-1, 1)]
    # Keile am vorderen Radpaar
    if not F:
        for x, s in ((-AX, -1), (AX, 1)):
            P = [(-80, -0.), (-94, -0.), (-94, 0.), (-80, 0.)]; a, b = x+s*22, x+s*42; K = [(min(a, b), .4 if s < 0 else 11), (max(a, b), 11 if s < 0 else .4)]
            t.append((um_x(loft([(xx, [(-0., -94), (-0., -80), (-h, -80), (-h, -94)]) for xx, h in K])), ('brett', 'pf', 0, ((a+b)/2, -87, 5), (20, 14, 11), 60, 0)))
    # Böden: an den Enden auf Wagenhöhe, dazwischen der tiefe Standboden
    n = 1 if F else 3
    for s in (-1, 1):
        for i in range(n): b = 72/n; x = s*(SX+b*(i+.5)); t.append(diele(x-b/2+.1, x+b/2-.1, -72, 72, 52, BODEN, 1, H[i % 3], **A))
    for s in (-1, 1): t.append(diele(-SX, SX, *sorted((s*SY, s*72)), 52, BODEN, 0, 'b2', **A))
    n = 1 if F else 5
    for i in range(n): b = 2*SY/n; t.append(diele(-SX+2.4, SX-2.4, max(-SY+b*i+.1, 2.4-SY), min(-SY+b*(i+1)-.1, SY-2.4), STAND-3, STAND, 0, H[i % 3], **A))
    for s in (-1, 1): t += [diele(-SX, SX, *sorted((s*SY, s*(SY-2.5))), STAND-5, 52.2, 0, 'b3', **A), diele(*sorted((s*SX, s*(SX-2.5))), -SY+2.6, SY-2.6, STAND-5, 52.2, 1, 'b3', **A)]
    if not F: t += [diele(x-3, x+3, -SY-1, -SY+.5, STAND-6, 46, 2, 'pf', L=60, kante=.3) for x in (-SX+3, SX-3)]
    # Ecken und Türstock
    for x in (-1, 1):
        for y in (-1, 1): t.append(diele(*sorted((x*(KX+1), x*(KX-7))), *sorted((y*(KY+1), y*(KY-7))), 46, 256.4, 2, 'pf', **A))
    # Längswände
    n = 1 if F else 12
    for i in range(n): b = 286/n; x = -143+b*i; t.append(diele(x+.1, x+b-.1, 72.4, KY, 50, 256.4, 2, H[(i*3) % 4], **A))
    for i, (z0, z1) in enumerate(((50, LADEN-3),) if F else ((50, 70.6), (70.9, 91.3), (91.6, LADEN-3))): t.append(diele(-143, 143, -KY, -72.4, z0, z1, 0, H[i % 3], **A))
    t.append(diele(-LX, LX, -KY, -72.4, LUKE+.1, 256.4, 0, 'b1', **A))
    t.append(diele(-LX, LX, -KY+.3, -65, LADEN-2.6, LADEN, 0, 'b2', **A))
    if not F: t += [diele(-143, 143, *sorted((s*68, s*72.3)), 246, 257, 0, 'pf', **A) for s in (-1, 1)]
    # Stirnwände: Bretter bis unter das Dach, links die Tür
    n = 2 if F else 6; b = 2*72/n
    for s in (-1, 1):
        for i in range(n):
            y0, y1 = -72+b*i+.1, -72+b*(i+1)-.1; h0, h1 = unter(y0)-.4, unter(y1)-.4
            if s < 0 and not F and i in (1, 2, 3, 4): z = 238
            else: z = 50
            P = [(y0, z), (y1, z), (y1, h1), (y0, h0)]; t.append(tafel(*sorted((s*KX, s*(KX-2.6))), P[::-1] if False else P, H[(i+s) % 4], i))
        if not F: t.append(diele(*sorted((s*(KX+1.6), s*KX)), -68, 68, 242, 252, 1, 'pf', **A))
    if not F:
        for y in (-49, 45): t.append(diele(-KX-1.6, -KX+2.9, y, y+4, 52, 242, 2, 'pf', **A))
        for i in range(4): t.append(diele(-KX+.3, -KX+2.4, -44.8+22.45*i, -22.55+22.45*i, 57, 238, 2, H[(i*3+1) % 4], **A))
        t.append(diele(-KX-3, -KX+2, -45, 45, 51.5, 56.5, 1, 'pf', **A))
        for z in (92, 204): t += [band(-KX-.5, -KX+.4, -44, 8, z, z+7, 1), (ort(dreh([(0, -6), (1.5, -6), (1.5, 6), (0, 6)], 7), -KX-1, -46, z+3.5), ('kasten', 'eisen', 8))]
        t += [band(-KX-.6, -KX+.4, 14, 44, 146, 151, 1), diele(-KX-2.2, -KX-1.2, 40, 52, 147, 150, 1, 'eisen', kante=.2), diele(-KX-2.4, -KX-.2, 40, 41.6, 145, 152, 2, 'eisen', kante=.2)]
    # Regal, Bord für die Kiste
    t.append(diele(-140, 140, 54, 72.3, BORD-2.4, BORD, 0, 'b2', **A)); t.append(diele(-84, -16, 25, 72.3, KISTE-2.4, KISTE, 0, 'b1', **A))
    for x in (-112, 8, 112): t += stuhl(x, 72.4, -1, F, BORD-2.4, 15, 14)
    for x in (-76, -26): t += stuhl(x, 72.4, -1, F, KISTE-2.4, 40, 20)
    return t


# ---------------------------------------------------------------- Dach
def dach(farben, fern=False):
    F = fern; t = []; q = random.Random(5); c, s = cos(math.radians(ALPHA)), sin(math.radians(ALPHA)); d = 2.2
    fb = 2*DX/FELDER; e = LANG/REIHEN; first = unter(0)
    def auf(teil, seite): return lege(teil, ALPHA-90, 0 if seite < 0 else 180, (0, 0, first))      # lokal: Z zum First hin, -Y nach außen
    for seite in (-1, 1):
        n = 1 if F else 5
        for i in range(n): b = (LANG-2)/n; t.append(auf(diele(-DX+1, DX-1, -d, 0, -2-b*(i+1)+.1, -2-b*i-.1, 0, H[i % 4], F, 170), seite))
        if not F: t += [auf(diele(x-2.2, x+2.2, -d-3.4, 1.6, -LANG-.6, -1.5, 2, 'pf', F, 170), seite) for x in (-DX+1.4, DX-1.4)]      # Ortgang
        for f in range(FELDER):
            x0 = -DX+fb*f; sf = farben[f % 2]
            if F: t.append(auf((loft([(-LANG-1, [(x0, -d-3), (x0+fb, -d-3), (x0+fb, -d+.2), (x0, -d+.2)]), (0, [(x0, -d-1), (x0+fb, -d-1), (x0+fb, -d+.2), (x0, -d+.2)])]), ('schindel', sf, x0, x0+fb, LANG)), seite)); continue
            for r in range(REIHEN):
                T = [0, .22+q.uniform(-.02, .02), .48+q.uniform(-.02, .02), .75+q.uniform(-.02, .02), 1]
                for a, b in zip(T, T[1:]):
                    a, b = x0+fb*a+.22, x0+fb*b-.22; u = -(r+1)*e-1.2+q.uniform(-.7, .7); o = min(-r*e+3.2, -.2); j = q.uniform(-.15, .2); k = q.uniform(.9, 1.7)
                    S = lambda x, y, n0, n1: [(x, -d-n1), (y, -d-n1), (y, -d-n0), (x, -d-n0)]
                    t.append(auf((loft([(u, S(a+k, b-k, 2.1+j, 3.3+j)), (u+1.1, S(a, b, 2.0+j, 3.5+j)), (o, S(a, b, 0, 1.4))]), ('schindel', sf, x0, x0+fb, e)), seite))
    for f in range(FELDER):      # Firstkappe
        x0 = -DX+fb*f+(.1 if not F else 0); x1 = -DX+fb*(f+1)-(.1 if not F else 0); w, h = 15, (3.0 if F else 3.4)
        O = [(-w*c, -w*s+h+1.2), (-2.2, h+3.0-1.6), (2.2, h+3.0-1.6), (w*c, -w*s+h+1.2)]; U = [(w*c-.4, -w*s+h-.5), (0, h-.9), (-w*c+.4, -w*s+h-.5)]
        P = [(-(z+first+d), y) for y, z in O+U]
        t.append((um_x(loft([(x0, P), (x1, P)])), ('kappe', farben[f % 2], x0, x1, w)))
    return t


# ---------------------------------------------------------------- Klappen
def bretter(n, laenge, fern, z0=0, z1=3, s='b'):
    """Klappe in der Ebene XY, von y = 0 (Band) nach -laenge, Bretter quer zum Band."""
    n = 4 if fern else n; b = 2*(LX-.6)/n; return [diele(-LX+.6+b*i+.1, -LX+.6+b*(i+1)-.1, -laenge, 0, z0, z1, 1, H[(i*3) % 4], fern, 170) for i in range(n)]


def offen(fern=False):
    F = fern; t = []
    # Ladentisch
    t += [lege(q, 0, 0, (0, -KY-.2, LADEN-3)) for q in bretter(12, TIEF, F)]
    if not F:
        for x in (-95, 95): t.append(band(x-3.4, x+3.4, -KY-45, -KY-.4, LADEN-3.5, LADEN-2.8, 1))      # außen, offen also an der Unterseite
        for x in (-134, -45, 45, 134):
            P = [(-KY-1.4, LADEN-3.05), (-KY-1.4, LADEN-32), (-KY-7, LADEN-32), (-KY-42, LADEN-7.5), (-KY-42, LADEN-3.05)]; t.append(tafel(x-3.2, x+3.2, P[::-1], 'pf', x, 60))
    # obere Klappe
    K = (0, -KY-.6, LUKE); t += [lege(q, -KIPP, 0, K) for q in bretter(12, HOCH, F)]
    if not F:
        t += [lege(diele(-LX+4, LX-4, -y-3.5, -y+3.5, -2.4, .1, 0, 'pf', L=170), -KIPP, 0, K) for y in (HOCH-6,)]
        for x in (-95, 95): t.extend(lege(band(x-4.2, x+4.2, -45, -.4, *z, 1), -KIPP, 0, K) for z in ((2.8, 3.5), (-.6, .2)))
    w = math.radians(KIPP); e = HOCH-13 if not F else HOCH-10; oben = (-KY-.6-e*cos(w), LUKE+e*sin(w)-.4)
    for x in (-LX-2, LX+2):
        xo = x-math.copysign(6, x); P = [(x, -KY-3.6, 172), (xo, *oben)]; t.append((bahn([(2.4, -2), (2.4, 2), (-2.4, 2), (-2.4, -2)], P), ('stange', 'pf', P, (0, 0, 1))))
        if not F: t.append(diele(x-3.6, x+3.6, -KY-7.5, -KY-1, 163, 171.5, 0, 'pf', L=60, kante=.8))
    # Leine der Bündel
    P = [(-LX-4.6, -66.5, 222), (0, -66.5, 219.5), (LX+4.6, -66.5, 222)]; t.append((bahn(kreis(.6, 3 if F else 5), P), ('stange', 'seil', P, None)))
    # Leiter an der Tür
    a, b = (-KX-3.6, 58), (-KX-46, 0)
    for y in (-26, 26):
        Q = [(b[0]-4-UNTEN*.73, -UNTEN), (b[0]+5-UNTEN*.73, -UNTEN), (a[0]+0, a[1]-6), (a[0]+0, a[1]), (a[0]-7, a[1])]; t.append((ort(f"loft([(-2,{[(round(x, 3), round(z, 3)) for x, z in Q]}),(2,{[(round(x, 3), round(z, 3)) for x, z in Q]})]) | rot(90,0,0)", 0, y, 0), ('lage', 0, 0, (0, 0, 0), (1, 1, 1), ('schraeg', 'pf', b, a, y))))
    for i in (range(1, 4) if not F else (2,)):
        z = 14.5*i; x = b[0]+(a[0]-b[0])*z/58; t.append(diele(x-6.5, x+6.5, -23.9, 23.9, z-1.4, z+1.4, 1, H[i % 3], F, 170, .4))
    return t


def zu(fern=False):
    """Beide Klappen geschlossen, die Bänder außen, davor der Riegel."""
    F = fern; t = []; m = LADEN+TIEF
    def hoch(q, z): return lege(q, -90, 0, (0, -KY-3.4, z))
    t += [hoch((s+' | move(0,0,0)', a), LADEN-2.7) for s, a in bretter(12, TIEF+2.5, F)]
    t += [lege(q, 90, 0, (0, -KY-.4, LUKE-.2)) for q in bretter(12, HOCH-.4, F)]
    if not F:
        for x in (-95, 95): t += [band(x-3.4, x+3.4, -KY-3.9, -KY-3.2, LADEN-2, LADEN+46, 2), band(x-3.4, x+3.4, -KY-3.9, -KY-3.2, LUKE-44, LUKE-1, 2)]
        t += [(ort(um_x(dreh([(0, -5), (1.6, -5), (1.6, 5), (0, 5)], 7)), x, -KY-4, z), ('kasten', 'eisen', 8)) for x in (-95, 95) for z in (LADEN-2.5, LUKE-.5)]
    t.append(diele(-52, 52, -KY-9, -KY-5.4, m-3.5, m+3.5, 0, 'pf', F, 170, .7))
    for x in (-38, 38): t.append(diele(x-4, x+4, -KY-11, -KY-3.2, m-8, m+8, 2, 'pf', F, 60, 1))
    return t


def tritt(fern=False):
    """Tritt im Wagen, 22 cm, nur wenn ein Zwerg oder Halbling verkauft; Ursprung in der Mitte auf dem Standboden."""
    if fern: return [diele(-30, 30, -20, 20, 0, 22, 0, 'b1', True, 170)]
    return [diele(-30, 30, -20+13.4*i, -6.8+13.4*i, 19, 22, 0, H[i], L=170) for i in range(3)]+[diele(x-1.5, x+1.5, -18.5, 18.5, 0, 18.9, 1, 'b2', L=170) for x in (-26, 26)]+[diele(-24.4, 24.4, -1.3, 1.3, 6, 18.8, 0, 'b3', L=170)]


def deichsel(fern=False):
    """Deichsel, ausgehängt am Boden unter dem Wagen; Ursprung unter ihr auf dem Boden, sie neigt sich mit ihm."""
    F = fern; t = []
    h = 2.9 if F else 5; P = [(-52, 0, h), (92, 0, h)]; t.append((bahn(kreis(4, 4 if F else 8), P), ('stange', 'holm', P, (0, 0, 1))))
    if not F:
        for s in (-1, 1): P = [(-46, 0+s*2, 5), (-58, 0+s*9, 5), (-68, 0+s*12, 5), (-84, 0+s*11, 5)]; t.append((bahn(kreis(3.4, 7), P, ende=.8), ('stange', 'holm', P, (0, 0, 1))))
        for i in range(4): P = [(-46+i*3.2, 0+4.8*cos(2*pi*j/10), 5.0+4.8*sin(2*pi*j/10)) for j in range(10)]; t.append((bahn(kreis(1.1, 5), P, True), ('stange', 'seil', P+P[:1], None)))
    return t


def kundentritt(fern=False):
    """Zwei Stufen vor dem rechten Ende, 22 cm für Zwerge, 44 cm für Halblinge; Ursprung zwischen den Stufen auf dem Boden, die Füße reichen UNTEN cm hinein."""
    F = fern; t = []
    for x0, h in ((0, 22), (-TB, 44)):
        y0, y1 = -TH/2, TH/2; x1 = x0+TB
        if F: t.append(diele(x0, x1, y0, y1, -UNTEN, h, 0, 'b1', True, 170)); continue
        for i in range(3): b_ = TH/3; t.append(diele(x0+.1, x1-.1+(1.5 if h == 22 else 0), y0-1+b_*i+.1, y0-1+b_*(i+1)-.1, h-3, h, 0, H[(i+h) % 3], L=170))
        for i in range(1 if h == 22 else 2):
            z0, z1 = (1+i*20, 20.8+i*20) if h == 44 else (1, h-3.1); z0 = z0 if i else 1-UNTEN
            t += [diele(x0+3, x1-3, *sorted((y, y+2.2)), z0, z1+(.1 if h == 44 and i else 0), 0, H[(i+1) % 3], L=170) for y in (y0+1, y1-5)]
        t += [diele(x, x+2.2, y0+4, y1-6, 1-UNTEN, h-3.1, 1, 'b3', L=170) for x in (x0+.6, x1-2.8)]
        for x in (x0+2.6, x1-2.6): t += [diele(x-2.5, x+2.5, y-2.4, y+2.4, -UNTEN, h-3.1, 2, 'pf', L=170) for y in (y0+2.4, y1-4.4)]
    return t


def unterlage(fern=False):
    """Bretterstapel unter einem Rad samt Keil, Oberkante auf Radhöhe: am Hang schaut nur so viel heraus, wie der Boden tiefer liegt."""
    if fern: return [diele(-45, 45, -13, 13, -16.3, -.3, 0, 'b1', True, 170)]
    t = []
    for i, (a, b) in enumerate(((0, 0), (1.4, -.8), (-1.2, .7), (.8, .4), (-.6, -.6))): t.append(diele(-45+a, 45+a, -13+b, 13+b, -3.4-3.2*i, -.3-3.2*i, 0, H[i % 4], L=170))
    return t


# ---------------------------------------------------------------- Bündel an der Leine
def buendel(art, fern=False):
    t = []
    for i, x in enumerate((-98, -42, 14, 70, 126)):
        z = 221.8-2.4*(1-abs(x)/LX); q = random.Random(i*7+3); y = -66.5
        if fern:
            t.append((ort(dreh([(0, -21), (5, -17), (3.4, -8), (.8, 0), (0, .2)], 4), x, y, z-.4), ('buendel', 'kraut' if art == 'arznei' else 'lavendel', x, y, z, 21))); continue
        P = [(x+1.5*cos(2*pi*j/6), y+1.5*sin(2*pi*j/6), z-3) for j in range(6)]; t.append((bahn(kreis(.55, 4), P, True), ('stange', 'seil', P+P[:1], None)))
        P = [(x, y, z-3), (x, y, z+.9)]; t.append((bahn(kreis(.45, 4), P), ('stange', 'seil', P, None)))
        n = 11 if art == 'arznei' else 13
        for j in range(n):
            w = 2*pi*j*.382; r = math.sqrt((j+.5)/n)*(6.2 if art == 'arznei' else 5.4); l = q.uniform(15, 19)-r*.35; a = (x+.5*cos(w), y+.5*sin(w), z+1.6*(1-r/8)); m_ = (x+r*.45*cos(w), y+r*.45*sin(w), z-l*.45); u = (x+r*cos(w), y+r*sin(w), z-l)
            P = [a, m_, u]; t.append((bahn(kreis(.28, 3), P), ('buendel', 'stiel', x, y, z, 21)))
            if art == 'duft':
                Q = [tuple(m_[k]+(u[k]-m_[k])*f for k in range(3)) for f in (.1, 1.25)]; t.append((bahn(kreis(1.05, 5), Q, ende=.45), ('buendel', 'lavendel', x, y, z, 21)))
            else:
                for f, g in ((.2, 1), (.9, -1)):      # Blätter: flache Rauten am Stiel
                    p = [m_[k]+(u[k]-m_[k])*f for k in range(3)]; dx, dy = -sin(w)*g, cos(w)*g; h = q.uniform(5, 6.5)
                    B = [(p[2]-h, [(p[0]+dx*1.6-.12, p[1]+dy*1.6-.12), (p[0]+dx*1.6+.12, p[1]+dy*1.6-.12), (p[0]+dx*1.6+.12, p[1]+dy*1.6+.12), (p[0]+dx*1.6-.12, p[1]+dy*1.6+.12)]), (p[2]-h*.45, None), (p[2]+.4, None)]
                    e1 = (-dy*.12, dx*.12); weit = lambda c, b_: [(p[0]+dx*c-dx*b_-e1[0], p[1]+dy*c-dy*b_-e1[1]), (p[0]+dx*c+dx*b_-e1[0], p[1]+dy*c+dy*b_-e1[1]), (p[0]+dx*c+dx*b_+e1[0], p[1]+dy*c+dy*b_+e1[1]), (p[0]+dx*c-dx*b_+e1[0], p[1]+dy*c-dy*b_+e1[1])]
                    t.append((loft([(p[2]-h, weit(1.9, .25)), (p[2]-h*.45, weit(1.2, 1.35)), (p[2]+.4, weit(0, .3))]), ('buendel', 'kraut', x, y, z, 21)))
    return t


ARZNEI, DUFT = ('gelb', 'weiss'), ('violett', 'rosa')
def alle():
    K = [('Wagen', wagen, ()), ('Dach_Arznei', dach, (ARZNEI,)), ('Dach_Duft', dach, (DUFT,)), ('Offen', offen, ()), ('Zu', zu, ()), ('Buendel_Arznei', buendel, ('arznei',)), ('Buendel_Duft', buendel, ('duft',)), ('Tritt', tritt, ()), ('Deichsel', deichsel, ()), ('Kundentritt', kundentritt, ()), ('Unterlage', unterlage, ())]
    return {'wagen': [(n+e, f(*a, fern), None) for n, f, a in K for e, fern in (('', False), ('_Fern', True))]}
def szenen(): return {w: [f'k{ki}_t{ti} = {t[0]}' for ki, k in enumerate(K) for ti, t in enumerate(k[1])] for w, K in alle().items()}


def zurueck(P, N, C, a, np):
    """Ein mit lege() verschobenes Teil zurückrechnen; liefert Punkte, Normalen, Mitten und die Zuordnung am ursprünglichen Ort."""
    _, rx, rz, p, s, b = a; cz, sz, cx, sx = cos(math.radians(rz)), sin(math.radians(rz)), cos(math.radians(rx)), sin(math.radians(rx))
    def zur(Q): x, y, z = Q.T; x, y = x*cz+y*sz, -x*sz+y*cz; return np.c_[x, y*cx+z*sx, -y*sx+z*cx]
    return zur(P-np.array(p))/np.array(s), zur(N), zur(C-np.array(p))/np.array(s), b


def zuordnen(P, N, C, a, LAGE, np):
    art = a[0]; n = len(P)
    x, y, z = P.T
    if art == 'schindel':
        _, s, x0, x1, L = a; r = np.floor(np.clip(-C[:, 2]-1, 0, 1e9)/L); v = np.clip((-z-r*L)/(L+1.2), 0, 1); u = (x-x0)/(x1-x0); B = np.where((r.astype(int)+(int(round(x0)) // 48)) % 2 == 0, '1', '2')
        kante = np.abs(N[:, 1]) < .5; v = np.where(kante, np.clip(v, .93, .98), v); name = np.array([s+q for q in B], object); return name, u, v
    if art == 'kappe':
        _, s, x0, x1, w = a; return np.full(n, s+'1', object), (x-x0)/(x1-x0), np.clip(np.abs(y)/w*.8+.12, 0, 1)
    if art == 'schraeg':
        _, s, b, o, y0 = a; d = np.array([o[0]-b[0], o[1]-b[1]], float); l = np.hypot(*d); d /= l; q = np.c_[x-b[0], z-b[1]]; return np.full(n, s, object), np.clip(q @ d/l, 0, 1), np.where(np.abs(N[:, 1]) > .6, np.clip((q @ np.array([-d[1], d[0]]))/9+.5, 0, 1), np.clip((y-y0)/4+.5, 0, 1))
    if art == 'buendel':
        _, s, bx, by, bz, l = a; w = np.arctan2(y-by, x-bx)/pi; return np.full(n, s, object), np.abs(w), np.clip((bz-z)/l, 0, 1)
    return lagerform.zuordnen(P, N, C, a, LAGE, np)


if __name__ == '__main__': bauen(*sys.argv[1:3], szenen())
