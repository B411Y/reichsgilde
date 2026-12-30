"""Holzwaren: Formen für Sculta (Geometrie) mit den Angaben, welches Stück aus dem Vorlagebild auf welches Teil kommt.

Alle Maße in Zentimetern. Achsen wie in Blender: X quer, Y Tiefe (vorn = -Y), Z hoch. Hilfsfunktionen, Prüfung und Bau kommen aus ../schmiedewaren.
Zusätzliche UV-Angaben (die übrigen stehen in ../schmiedewaren/form.py):
  ('holz', streifen, achse, L, H, u0, v0[, stirn])  Maserung läuft der Achse nach; L und H = Zentimeter je Bildbreite und Bildhöhe, gespiegelt fortgesetzt
  ('blech', streifen, achse_u, (a0, a1), achse_v, (b0, b1))   ebene Projektion, a0 und b0 liegen bei 0
  ('band', streifen, pfad, x0, breite, L)           läuft einem Pfad in der YZ-Ebene nach, quer über X
  ('deckel', streifen, x0, L, pfad)                 Maserung in X, quer dem Querschnitt vom Scheitel nach vorn und hinten nach
  ('ecklauf', streifen, x0, x1, pfad, h)            Eckbeschlag, der einem Pfad in der YZ-Ebene folgt
  ('bein', streifen, kopf, a, b, z_oben)            Rundholz; die Fläche oben trägt den Zapfenkopf
  ('eibe', streifen, halb, mitte)                   Armbrustbogen: außen helles, innen rotes Holz
Aufruf: python3 holzform.py <sculta> <ablage>; jeder Lauf legt darin einen neuen Ordner an (letzte Zeile FORMORDNER …)
"""
import math, os, random, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'schmiedewaren'))
sys.dont_write_bytecode = True
from form import an, bahn, bauen, exportiert, fase, fertig, kreis, loft, oval, platte, um_x, um_y, pi, sin, cos  # noqa: F401 (fertig und exportiert nutzt bau.py)

STOFF = 'Holzware_'
WEITE = dict(schrank=.12, truhe=.10, prunktruhe=.05, schemel=.10, gehstock=.03, armbrust=.015)      # Reichweite der Verschattung in m
Q4 = [(-1, -1), (1, -1), (1, 1), (-1, 1)]


# ---------------------------------------------------------------- Grundformen
def quader(x0, x1, y0, y1, z0, z1, uv, f=.25, fern=False):
    """Brett oder Balken; Kanten längs der längsten Seite gebrochen."""
    g = (x1-x0, y1-y0, z1-z0); m = ((x0+x1)/2, (y0+y1)/2, (z0+z1)/2)
    f = min(f, .3*min(g))
    k = g.index(max(g)); a0, a1 = ((x0, x1), (-y1, -y0), (z0, z1))[k]; kn = []      # Knicke: dort kehrt die gespiegelte Maserung um, das Netz braucht einen Schnitt
    if uv[0] == 'holz' and uv[2] == k:
        u, L = (uv[5] if k != 1 else -uv[5]), uv[3]; kn = [u+i*L for i in range(math.ceil((a0-u)/L), int((a1-u)//L)+1) if a0+1 < u+i*L < a1-1]
    if (fern or not f) and not kn: return (an(f'box({g[0]:.3f},{g[1]:.3f},{g[2]:.3f})', *m), uv)
    if fern: f = 0
    a = f*.45; lang = g[k]; b = [g[o] for o in (0, 1, 2) if o != k]; q = [min(5, lang*.2)] if lang > 24 and max(b) > 3 and f else []
    e2 = (lambda A, B, f: ecken(A, B, f, max(b) > 4)) if q else ecken if f else (lambda A, B, f: [(A, -B), (A, B), (-A, B), (-A, -B)])      # Zwischenpunkte: sonst zieht der Kantenschatten über die ganze Fläche
    H = lambda u, v: sorted(([(u, a), (v, a)] if f else [])+[(u+a, 0), (v-a, 0)]+[(w, 0) for w in [u+c for c in q]+[v-c for c in q] if all(abs(w-c) > 1 for c in kn)]+[(w, 0) for w in kn])
    if k == 2: t = loft([(h, [(m[0]+px, m[1]+py) for px, py in e2(g[0]/2-e, g[1]/2-e, f)]) for h, e in H(z0, z1)])
    elif k == 0: t = um_x(loft([(h, [(px-m[2], py+m[1]) for px, py in e2(g[2]/2-e, g[1]/2-e, f)]) for h, e in H(x0, x1)]))
    else: t = um_y(loft([(h, [(m[0]+px, m[2]+py) for px, py in e2(g[0]/2-e, g[2]/2-e, f)]) for h, e in H(-y1, -y0)]))
    return (t, uv)


def ecken(a, b, f, fein=False):
    P = [(a, -b+f), (a, b-f), (a-f, b), (-a+f, b), (-a, b-f), (-a, -b+f), (-a+f, -b), (a-f, -b)]
    if not fein: return P
    k = 1 if b > a else 3; q = lambda i: ((P[i-1][0]+P[i][0])/2, (P[i-1][1]+P[i][1])/2)      # Mitte der beiden breiten Seiten
    return P[:k]+[q(k)]+P[k:k+4]+[q(k+4)]+P[k+4:]
def blech(P, y, d, uv): return (um_y(platte(P, -y, -y+d)), uv)           # Umriss (x, z), liegt mit der Rückseite auf y, d nach vorn
def blech_hinten(P, y, d, uv): return (um_y(platte(P, -y-d, -y)), uv)
def blech_seite(P, x, d, uv):                                           # Umriss (y, z) an der Seite x, d nach außen (Vorzeichen von x)
    a, b = (x, x+d) if x > 0 else (x-d, x); return (um_x(platte([(-z, y) for y, z in P][::-1], a, b)), uv)


def nagel(x, y, z, r, h, uv, achse='y', n=6):
    """Nagelkopf: flacher Kegelstumpf nach vorn (y), nach hinten (h), zur Seite (x+, x-) oder nach oben (z)."""
    P = lambda k, cx=0, cy=0: oval(cx, cy, r*k, r*k, n)
    if achse == 'z': return (an(loft([(-.15, P(1)), (h*.45, P(.9)), (h, P(.35))]), x, y, z), uv)
    if achse in 'yh': return (an(um_y(loft([(-.15, P(1)), (h*.45, P(.9)), (h, P(.35))] if achse == 'y' else [(-h, P(.35)), (-h*.45, P(.9)), (.15, P(1))])), x, y, z), uv)
    return (an(um_x(loft([(-.15, P(1)), (h*.45, P(.9)), (h, P(.35))] if achse == 'x+' else [(-h, P(.35)), (-h*.45, P(.9)), (.15, P(1))])), x, y, z), uv)


def ring(x, y, z, a, b, r, uv, seite=False, n=14, m=6):
    P = [(x, y+a*cos(w), z+b*sin(w)) if seite else (x+a*cos(w), y, z+b*sin(w)) for w in [2*pi*i/n for i in range(n)]]
    return (bahn(kreis(r, m), P, True), ('stange', uv, P+[P[0]], None))


def spitzbogen(m, h, kaempfer, spitze, n):
    """Punkte des Spitzbogens von rechts unten nach links unten, ohne die Fußpunkte."""
    H = spitze-kaempfer; R = (h*h+H*H)/(2*h); w1 = math.asin(min(1, H/R)); r = [(m+h-R+R*cos(w1*i/n), kaempfer+R*sin(w1*i/n)) for i in range(n+1)]
    return r+[(2*m-x, q) for x, q in r[-2::-1]]


def dreipass(m, h, kaempfer, spitze):
    """Spitzbogen mit zwei Nasen (Dreipass), rechts unten nach links unten."""
    H = spitze-kaempfer; r = [(h, 0), (h*.96, H*.18), (h*.74, H*.33), (h*.46, H*.36), (h*.56, H*.50), (h*.52, H*.68), (h*.30, H*.84), (0, H)]
    return [(m+a, kaempfer+b) for a, b in r]+[(m-a, kaempfer+b) for a, b in r[-2::-1]]


def kamm(x0, x1, z0, z1, B):
    """Platte mit Bögen, die unten offen sind (dort liegt die Leiste)."""
    P = [(x1, z0), (x1, z1), (x0, z1), (x0, z0)]
    for b in B: P += [(b[-1][0], z0)]+b[::-1]+[(b[0][0], z0)]
    return P


# ---------------------------------------------------------------- Schrank, 92 x 48 x 162
def schrank(fern=False):
    ROT = lambda a, L=130, H=4.5, u=0., v=0.: ('holz', 'rot' if a == 2 else 'rot_q', a, L if a == 2 else 52, H, u, v); t = []
    V, S = -22., 42.          # Vorderseite, halbe Breite des Korpus
    Q = lambda *a, f=.35: t.append(quader(*a, f=f, fern=fern))
    # Kranz: Platte mit Kehle darunter
    K = [(150.5, 42.2, 0), (153.5, 42.6, .4), (156.2, 45.3, 1.6), (157.6, 45.6, 1.7), (158.2, 46, 2), (161.6, 46, 2), (162, 45.6, 1.8)]
    if fern: K = [K[0], K[2], K[6]]
    t.append((loft([(h, [(-b, V-v), (b, V-v), (b, 23.6), (-b, 23.6)]) for h, b, v in K]), ('holz', 'rot_q', 0, 93, 13, -46.5, 153)))
    # Korpus: Pfosten, Seitenbretter, Rückwand, Boden
    for s in (-1, 1):
        a, b = sorted((s*S, s*(S-5.2))); Q(a, b, V, V+5, 13 if not fern else 3, 151, ROT(2, v=a))
        Q(a, b, 19, 23.5, 0, 151, ROT(2, v=a, u=30))
        W = 1 if fern else 3
        for i in range(W):
            y0 = V+5+(19-V-5)*i/W; a, b = sorted((s*(S-.6), s*(S-2.6))); Q(a, b, y0, y0+(19-V-5)/W-(0 if fern else .12), 7, 151, ('holz', 'gruen', 2, 132, 12, 8+i*9, y0), f=.4)
    W = 1 if fern else 4
    for i in range(W): x0 = -36.8+73.6*i/W; Q(x0, x0+73.6/W-(0 if fern else .15), 21, 23, 7, 151, ('holz', 'roh', 2, 95, 18.4, i*21-7, x0), f=.4)
    if not fern: t.append(quader(-39.6, 39.6, V+3.4, 21.2, 9, 150, ('holz', 'gruen', 2, 132, 12, 0, 0), f=0))      # dunkler Kern hinter den Fugen
    # Sockel mit zwei Bögen
    bogen = lambda m: [(m+15.2, 0), (m+14.6, 5.4), (m+11.2, 9.2), (m+5, 10.6), (m-5, 10.6), (m-11.2, 9.2), (m-14.6, 5.4), (m-15.2, 0)]
    if fern: t.append(quader(-42.4, 42.4, V-.4, V+3, 3, 14, ROT(0)))
    else:
        t.append(blech([(42.4, 0), (42.4, 14), (0, 14), (0, 0)]+bogen(19.4)[::-1], V+3, 3.4, ROT(0, H=14))); t.append(blech([(0, 0), (0, 14), (-42.4, 14), (-42.4, 0)]+bogen(-19.4)[::-1], V+3, 3.4, ROT(0, H=14)))
    # Türen: je drei Bretter, das mittlere trägt die gemalte Ranke
    for s, n in ((-1, 'l'), (1, 'r')):
        for a, b, st in ((36.7, 27.3, 'gruen'), (27.2, 9.8, 'ranke_'+n), (9.7, .15, 'gruen')):
            if fern: a, b = a+.05, b-.05
            x0, x1 = sorted((s*a, s*b)); uv = ('holz', 'gruen', 2, 125.5, 9.4, 14, x0) if st == 'gruen' else ('blech', st, 2, (139.8, 14.2), 0, (x0, x1))
            Q(x0, x1, V+.8, V+3.4, 14.2, 139.8, uv, f=.45)
    # Fries mit acht Blendbögen
    if fern: t.append(quader(-36.9, 36.9, V, V+3, 139.8, 151, ('blech', 'fries', 0, (-36.9, 36.9), 2, (151, 140))))
    else:
        t.append(quader(-36.9, 36.9, V+1.4, V+3.4, 139.9, 151, ('holz', 'rot_t', 0, 52, 9, 0, 140), f=0))
        for h in (0, 1): t.append(blech(kamm(-36.8+36.8*h, 36.8*h, 141.4, 151, [spitzbogen(-32.2+9.2*i, 3.5, 144.4, 149.6, 4) for i in range(h*4, h*4+4)]), V+1.5, 1.5, ('holz', 'rot_q', 0, 52, 11, 0, 140)))
        t.append(quader(-36.8, 36.8, V-.25, V+1.5, 140, 141.5, ROT(0, H=2, v=140), f=.2))
    if fern:
        for s in (-1, 1):
            for h in (126.6, 36.2): t.append(quader(*sorted((s*37, s*17)), V+.35, V+.9, h-1.5, h+1.5, ('holz', 'eisen', 0, 18, 3.2, 0, h)))
        t.append(quader(1, 8.4, V+.35, V+.9, 74, 86.5, ('blech', 'schloss', 0, (1, 8.4), 2, (86.5, 74)))); return t
    # Beschläge: Umriss im Vorlagebild abgenommen
    U = [(633, 191), (668, 193), (704, 196.5), (726, 196), (737, 185.5), (756.5, 181), (752, 194), (739, 203.5), (752, 212), (757, 228.5), (738, 222), (726, 210.5), (704, 208.5), (668, 210), (633, 212)]
    for s in (-1, 1):
        for h in (126.6, 36.2):
            f = lambda x, z: (s*(37.4-(x-633)/5.35), h-(z-204)/5.35); P = [f(*p) for p in U]; P = P if s > 0 else P[::-1]
            t.append(blech(P, V+.85, .5, ('blech', 'angel', 0, (s*(37.4+13/5.35), s*(37.4-124/5.35)), 2, (h+29/5.35, h-28/5.35))))
            for i, (dz, r) in enumerate(((-3.4, .95), (0, 1.02), (3.4, .95))): t.append((an(loft([(-1.6, oval(0, 0, r, r, 7)), (1.6, oval(0, 0, r, r, 7))]), s*38.3, V-.15, h+dz), ('holz', 'eisen', 0, 18, 3.2, i, 0)))
            for x in (647, 678, 718): p = f(x, 202.5); t.append(nagel(p[0], V+.35, p[1], .55, .3, ('holz', 'eisen', 0, 18, 3.2, x, 0)))
    t.append(blech([(1, 74), (8.4, 74), (8.4, 86.5), (1, 86.5)], V+.85, .55, ('blech', 'schloss', 0, (1, 8.4), 2, (86.5, 74))))
    for x in (1.9, 7.5):
        for z in (75, 85.5): t.append(nagel(x, V+.3, z, .5, .3, ('holz', 'eisen', 0, 18, 3.2, x, z)))
    t.append((bahn(kreis(.42, 5), [(4.6, V+.6, 75.6), (4.6, V-.8, 75.7), (4.6, V-1.1, 74.8), (4.6, V-.3, 74.2), (4.6, V+.6, 74.6)]), ('holz', 'eisen', 2, 18, 3.2, 0, 0)))
    t.append(ring(4.6, V-.72, 71.1, 3.1, 3.5, .48, 'ring', n=16))
    # Holznägel an den Verbindungen, die Eckzapfen des Frieses
    for s in (-1, 1):
        for z, d in ((145.5, 0), (137, 0), (16.6, 0), (9.8, .4)): t.append(quader(s*39.4-.75, s*39.4+.75, V-.3-d, V+.5-d, z-.75, z+.75, ('holz', 'rot', 2, 130, 4.5, z, 0), f=.2))
    t.append(quader(-.75, .75, V-.7, V, 11.2, 12.7, ('holz', 'rot', 2, 130, 4.5, 0, 0), f=.2))
    return t


# ---------------------------------------------------------------- Truhe, 90 x 48 x 56
def truhe(fern=False):
    t = []; B = 25.; Q = lambda *a, f=.4: t.append(quader(*a, f=f, fern=fern))
    P = lambda a, z0, u=0: ('holz', 'brett_m' if a % 2 else 'brett_u', 0, 2*B-5, 15.2, -B+2.5+u, z0)
    n = 1 if fern else 3; h = 45/n
    for i in range(n):
        z0 = 5+h*i; k = 0 if fern else .13
        Q(-36, 36, -21, -18.6, z0+k, z0+h-k, P(i+1, z0)); Q(-36, 36, 18.6, 21, z0+k, z0+h-k, P(i, z0, 17))
        for s in (-1, 1):
            x = sorted((s*42, s*39.6)); st = 'brett_u' if i % 2 else 'brett_m'; Q(*x, -16, 16, z0+k, z0+h-k, ('holz', st, 1, 2*B-5, 15.2, -B+9*i+s*8, z0))
    if not fern: t.append(quader(-40, 40, -19, 19, 5.3, 49.8, ('holz', 'brett_u', 0, 45, 15, 0, 0), f=0))
    for sx in (-1, 1):
        for sy in (-1, 1): Q(*sorted((sx*43, sx*35.4)), *sorted((sy*22, sy*15.4)), 0, 50, ('holz', 'pfosten', 2, 50, 7.4, 0, 0 if sx+sy else 3), f=.7)
    # Deckel: zwei Bretter, vorn und hinten bis 24
    if fern: Q(-45, 45, -24, 24, 50.6, 56, ('holz', 'deckel', 0, 2*B-5, 24, -B+2.5, -24, 'kante'))
    else:
        for y0, y1, u in ((-24, -.12, 0), (.12, 24, 11)): Q(-45, 45, y0, y1, 50.6, 55.6, ('holz', 'deckel', 0, 2*B-5, 24, -B+2.5+u, y0, 'kante'), f=1.1)
    E = lambda u, a=0: ('holz', 'eisen', a, 14, 4.8, u, u)
    for s in (-1, 1):
        x0, x1 = s*B-2.4, s*B+2.4
        if fern: t.append(quader(x0, x1, -24.4, 24.4, 50.6, 56.3, ('holz', 'band', 1, 44, 4.8, 0, x0))); t.append(quader(x0, x1, -21.5, 21.5, 5, 49, ('holz', 'band', 2, 44, 4.8, 5, x0))); continue
        a, d = [(-24, 50.4), (-24, 54.6), (-22.9, 55.6), (22.9, 55.6), (24, 54.6), (24, 50.4)], .42
        aus = [(-24-d, 50.4), (-24-d, 54.8), (-23.1, 55.6+d), (23.1, 55.6+d), (24+d, 54.8), (24+d, 50.4)]
        t.append((um_x(platte([(-z, y) for y, z in a+aus[::-1]], x0, x1)), ('band', 'band_d', aus, x0, 4.8, 27)))
        t.append(quader(x0, x1, -21.45, -20.9, 5.2, 48.6, ('blech', 'band', 2, (49, 5), 0, (x0, x1)), f=.12)); t.append(quader(x0, x1, 20.9, 21.45, 5.2, 48.6, ('blech', 'band', 2, (5, 49), 0, (x0, x1)), f=.12))
        for z in (45.2, 33.3, 21.2, 8.8): t.append(nagel(s*B, -21.4, z, 1.05, .8, E(z))); t.append(nagel(s*B, 21.4, z, 1.05, .8, E(z), 'h'))
        for y in (-19.5, -9.5, 0, 9.5, 19.5): t.append(nagel(s*B, y, 55.95, 1.05, .55, E(y), 'z'))
        # Ringgriff an der Seite
        t.append(blech_seite([(-4.6, 35), (4.6, 35), (4.6, 39.4), (-4.6, 39.4)][::1], s*41.9, .5, ('blech', 'griffblech', 1, (-4.6, 4.6), 2, (39.4, 35))))
        for y in (-3.4, 3.4): t.append(nagel(s*42.35, y, 37.2, .8, .55, E(y, 1), 'x+' if s > 0 else 'x-'))
        t.append((bahn(oval(0, 0, .32, 1.1, 6), [(s*42.2, 0, 38.2), (s*43.2, 0, 38.1), (s*43.85, 0, 36.9), (s*43.2, 0, 35.6), (s*42.2, 0, 35.5)]), E(3, 2)))
        t.append(ring(s*43.1, 0, 32.1, 4.1, 5.1, .62, 'ring', True, 16, 6))
        for sy in (-1, 1):
            for z in (41.6, 23, 8.2):
                t.append(nagel(s*39, sy*21.9, z, 1.0, .55, ('blech', 'zapfen', 0, (s*39-1, s*39+1), 2, (z+1, z-1)), 'y' if sy < 0 else 'h', 7)); t.append(nagel(s*42.9, sy*18.7, z+(3 if z > 9 else 1.5), 1.0, .55, ('blech', 'zapfen', 1, (sy*18.7-1, sy*18.7+1), 2, (z+4, z+1)), 'x+' if s > 0 else 'x-', 7))
    if fern: t.append(quader(-4.7, 4.7, -21.6, -20.9, 36, 48.3, ('blech', 'schloss', 0, (-4.7, 4.7), 2, (48.3, 36)))); return t
    # Schloss mit Überwurf
    t.append(blech([(-4.7, 36), (4.7, 36), (4.7, 48.3), (-4.7, 48.3)], -20.9, .6, ('blech', 'schloss', 0, (-4.7, 4.7), 2, (48.3, 36))))
    for x in (-3.7, 3.7):
        for z in (37.1, 47.2): t.append(nagel(x, -21.45, z, .7, .5, E(z)))
    H = [(-24.05, 53.6), (-24.05, 50.8), (-22.6, 48.8), (-21.75, 47.6), (-21.75, 45.2)]; A = [(y-.45, z) for y, z in H]; A[1] = (-24.5, 50.6); A[2] = (-23, 48.6)
    t.append((um_x(platte([(-z, y) for y, z in H+A[::-1]], -1.4, 1.4)), ('band', 'ueberwurf', A, -1.4, 2.8, 9.6)))
    t.append((an(um_x(loft([(-2.9, oval(0, 0, .85, .85, 8)), (2.9, oval(0, 0, .85, .85, 8))])), 0, -24.45, 53.4), E(1)))
    return t


# ---------------------------------------------------------------- Prunktruhe, 62 x 38 x 42
def tonne(w, a, h): c = cos(w); return math.copysign(a*abs(c)**.72, c), 31+h*sin(w)**.85


def prunktruhe(fern=False):
    t = []; V = -18.4; S = 30.4; B = 16.5; Q = lambda *a, f=.2: t.append(quader(*a, f=f, fern=fern)); N = lambda a, L=27, H=6, u=0., v=0.: ('holz', 'nuss', a, L, H, u, v)
    for sx in (-1, 1):
        for sy in (-1, 1): Q(*sorted((sx*30, sx*24.6)), *sorted((sy*18, sy*13)), 0, 3.6, N(0, u=sx), f=.3)
    if fern:
        t.append(quader(-S, S, V, -V, 3.5, 28.2, N(0, 61, 25, -S, 3.5), fern=True))
        for x0, x1, u in ((-S, -21.4, (0, .36)), (-21.4, -12.3, (.36, 0)), (-12.3, 12.3, (0, 1)), (12.3, 21.4, (0, .36)), (21.4, S, (.36, 0))):      # Bogenfeld als Bild; außen ohne das Schloss in der Bildmitte
            t.append(quader(x0, x1, V-.05, V+.3, 3.6, 28.1, ('blech', 'front', 0, (x0-u[0]*(x1-x0)/(u[1]-u[0]), x0+(1-u[0])*(x1-x0)/(u[1]-u[0])), 2, (28.1, 3.6)), fern=True))
    else:
        t.append(quader(-S+.9, S-.9, V+1.2, -V-.9, 3.5, 28.2, N(0, 27, 12, 0, 3), f=0))
        for s in (-1, 1):
            Q(*sorted((s*(S+.1), s*26.6)), V, V+3, 3.5, 28.2, ('holz', 'zinken', 2, 24.7, 4, 3.5, s*30.55)); Q(*sorted((s*(S+.1), s*26.6)), -V-3, -V, 3.5, 28.2, ('holz', 'zinken', 2, 24.7, 4, 3.5, s*30.55))
            Q(*sorted((s*(S+.1), s*(S-1))), V+3, -V-3, 24.6, 28.2, N(1)); Q(*sorted((s*(S+.1), s*(S-1))), V+3, -V-3, 3.5, 7, N(1, u=9))
        Q(-26.6, 26.6, V, V+1.3, 24.8, 28.2, N(0, H=3.6, v=24.8)); Q(-26.6, 26.6, V, V+1.3, 3.5, 7, N(0, H=3.6, u=8, v=3.5)); Q(-26.6, 26.6, -V-1.3, -V, 24.8, 28.2, N(0, H=3.6, u=5, v=24.8)); Q(-26.6, 26.6, -V-1.3, -V, 3.5, 7, N(0, H=3.6, u=12, v=3.5))
        M = [-22.7, -10.35, -3.45, 3.45, 10.35, 22.7]; W = 2.75
        for h in (0, 1):
            x = (-26.55+26.55*h, 26.55*h, 7, 24.75); t.append(blech(kamm(*x, [spitzbogen(m, W, 16.2, 23.3, 5) for m in M[h*3:h*3+3]]), V+1.1, .95, N(0, H=18, v=7))); t.append(blech(kamm(*x, [dreipass(m, W-.38, 14.8, 21.9) for m in M[h*3:h*3+3]]), V+1.1, .5, N(0, H=18, v=7)))
        Q(-26.5, 26.5, V+.95, V+2, 6.9, 24.9, N(0, 27, 18, 5, 7)); Q(-26.5, 26.5, -V-2, -V-.55, 6.9, 24.9, N(0, 27, 18, 9, 7))
        for s in (-1, 1): Q(*sorted((s*(S-.45), s*(S-1.6))), V+2.8, -V-2.8, 6.9, 24.7, N(1, 27, 18, 7, 7))
        for m in sorted({round(m+k*3.45, 2) for m in M for k in (-1, 1)}):      # Säulchen vor den Stegen, mit Kapitell und Fuß
            if abs(abs(m)-B) < 3: m = math.copysign(abs(m)+(.55 if abs(m) > B else -.55), m)
            t.append((an(loft([(7, oval(0, 0, .75, .6, 6)), (7.7, oval(0, 0, .7, .55, 6)), (8, oval(0, 0, .42, .4, 6)), (15.7, oval(0, 0, .42, .4, 6)), (16, oval(0, 0, .78, .6, 6)), (16.7, oval(0, 0, .82, .62, 6))]), m, V+.12, 0), N(2, 27, 3)))
        t.append(quader(-26.5, 26.5, V-.3, V+.5, 6.6, 7.4, N(0, H=2, u=4), f=.2))
    # Deckel: Tonne
    n = 6 if fern else 16; seg = [(18.5, 28.7), (18.5, 31)]+[(tonne(w, 18.5, 10.6)) for w in [pi*(i+.5)/(n+1) for i in range(n+1)]]+[(-18.5, 31), (-18.5, 28.7)]
    vorn = [(0, 41.7)]+[(abs(y), z) for y, z in seg[len(seg)//2:]]
    D = lambda s, k=0.: [(-z+(k if z > 31 else 0), y*(1-k/18.5)) for y, z in s]
    t.append((um_x(loft([(-30.8, D(seg, .3)), (-30.5, D(seg)), (-14, D(seg)), (14, D(seg)), (30.5, D(seg)), (30.8, D(seg, .3))] if not fern else [(-30.8, D(seg)), (-14, D(seg)), (14, D(seg)), (30.8, D(seg))])), ('deckel', 'deckel', -B+2.5, 28, vorn)))
    if not fern:
        for y in (V-.25, -V-.3): t.append(quader(-30.9, 30.9, y, y+.55, 28.8, 30.6, N(0, H=2.2, u=3, v=28.8), f=.2))
    # Goldbänder über Deckel und Korpus, mit erhöhten Rändern
    bogenpfad = [(-18.55, 28.7), (-18.55, 31)]+[(-y, z) for y, z in (tonne(w, 18.55, 10.65) for w in [pi*(i+.5)/(n+1) for i in range(n+1)])]+[(18.55, 31), (18.55, 28.7)]
    for s in (-1, 1):
        x = s*B
        # Bahn als Loft über die Pfadpunkte: Querschnitt in X und in Richtung der Pfadnormalen
        t.append((bandkoerper(bogenpfad, x, 2.4, .5, fern), ('band', 'band', bogenpfad, x-2.4, 4.8, 25)))
        for sy in (-1, 1):
            q = [(sy*18.35, 28.1), (sy*18.35, 3.6)][::sy]; t.append((bandkoerper(q, x, 2.4, .5, fern), ('band', 'band', q, x-2.4, 4.8, 25)))
    if fern: t.append(quader(-4, 4, V-.6, V+.1, 20, 32, ('blech', 'schloss', 0, (-4.7, 4.7), 2, (32.6, 19.6)))); return t
    # Eckbeschläge: Umriss im Vorlagebild abgenommen (rechts unten)
    U = [(1350, 754), (1350, 645), (1341, 668), (1322, 688), (1316, 714), (1299, 721), (1286, 737), (1269, 744), (1264, 766), (1300, 762)]; c = 13.4
    for sx in (-1, 1):
        for z0, k in ((3.45, 1), (28.25, -1)):
            for sy in (-1, 1):
                y = V-.02; f = lambda x, z: (30.85-(1350-x)/c, z0+k*(766-z)/c); P = [f(*p) for p in U]
                P = [(sx*a, b) for a, b in P]; P = P if sx*k < 0 else P[::-1]; uv = ('blech', 'ecke', 0, (sx*(30.85-86/c), sx*30.85), 2, (z0+k*121/c, z0))
                t.append(blech(P[::-1], y, .38, uv) if sy < 0 else blech_hinten(P[::-1], -y, .38, uv))
                P = [((-V+.38-(1350-p[0])/c)*sy, f(*p)[1]) for p in U]; P = P if sy*k > 0 else P[::-1]
                t.append(blech_seite(P, sx*30.5, .38, ('blech', 'ecke', 1, (sy*(-V+.38-86/c), sy*(-V+.38)), 2, (z0+k*121/c, z0))))
    # am Deckel folgen die Eckbeschläge der Wölbung
    lauf = [(y, z) for y, z in bogenpfad[::-1][:9]]; S0 = [(0, 7.6), (.67, 6.4), (2.1, 5.2), (2.6, 3.7), (3.8, 3.2), (4.8, 2.1), (6, 1.6), (6.4, .5)]; laenge = [0]
    for p, q in zip(lauf, lauf[1:]): laenge.append(laenge[-1]+math.dist(p, q))
    def auf(l):
        i = max(0, min(len(lauf)-2, sum(g <= l for g in laenge)-1)); f = (l-laenge[i])/(laenge[i+1]-laenge[i]); return tuple(lauf[i][k]+(lauf[i+1][k]-lauf[i][k])*f for k in (0, 1))
    def dicke(l, d):
        a, b = auf(max(l-.4, 0)), auf(l+.4); n = math.dist(a, b); y, z = auf(l); return y+(b[1]-a[1])/n*d, z-(b[0]-a[0])/n*d
    for sx in (-1, 1):
        for sy in (-1, 1):
            st = []
            for d, h in S0:
                L = [h*i/6 for i in range(7)]; st.append((sx*(30.9-d), [(-z, sy*y) for y, z in [dicke(l, -.1) for l in L]+[dicke(l, .38) for l in L[::-1]]]))
            st.sort(key=lambda q: q[0]); t.append((um_x(loft(st)), ('ecklauf', 'ecke', sx*30.9, sx*(30.9-6.45), lauf, 7.9)))
            P = [(auf(h)[0]+.38-d, auf(h)[1]) for d, h in S0]; P = [(lauf[0][0]+.38, 28.75)]+[(auf(3)[0]+.38, auf(3)[1]), (auf(5.2)[0]+.38, auf(5.2)[1])]+P+[(lauf[0][0]-6, 28.75)]
            t.append(blech_seite([(sy*y, z) for y, z in P], sx*30.75, .38, ('blech', 'ecke', 1, (sy*(18.93-6.45), sy*18.93), 2, (28.75+7.9, 28.75))))
    # Schloss: Vierpass mit Überwurf
    U = [(873, 372), (926, 372), (926, 412), (934, 432), (956, 438), (970, 458), (968, 486), (950, 502), (931, 506), (933, 526), (918, 544), (900, 550), (880, 543), (866, 526), (866, 506), (846, 502), (828, 484), (828, 458), (842, 440), (866, 434), (873, 412)]
    P = [((x-899)/15.6, 32.6-(z-320)/17.7) for x, z in U]
    t.append(blech(P[::-1], V-.1, .75, ('blech', 'schloss', 0, (-74/15.6, 74/15.6), 2, (32.6, 19.6))))
    t.append(blech([(-2.2, 30.2), (2.2, 30.2), (2.2, 32.4), (-2.2, 32.4)], V-.1, .6, ('blech', 'schloss', 0, (-74/15.6, 74/15.6), 2, (32.6, 19.6))))
    t.append((an(um_x(loft([(-2.5, oval(0, 0, .62, .62, 8)), (2.5, oval(0, 0, .62, .62, 8))])), 0, V-.75, 30.3), ('blech', 'schloss', 0, (-74/15.6, 74/15.6), 2, (32.6, 19.6))))
    # Bügelgriffe
    for s in (-1, 1):
        t.append(blech_seite([(-5, 21.3), (-4, 20.2), (4, 20.2), (5, 21.3), (4.6, 23), (3, 22.4), (-3, 22.4), (-4.6, 23)], s*30.4, .4, ('holz', 'gold', 1, 9, 2.8, 0, 20)))
        for y in (-3.7, 3.7): t.append(nagel(s*30.8, y, 21.4, .85, 1.2, ('holz', 'gold', 1, 9, 2.8, y, 0), 'x+' if s > 0 else 'x-', 8))
        P = [(s*31.35, -3.7, 21.4), (s*31.55, -4.1, 19), (s*31.6, -3.9, 16.2), (s*31.6, -2.4, 14.3), (s*31.6, 0, 13.6), (s*31.6, 2.4, 14.3), (s*31.6, 3.9, 16.2), (s*31.55, 4.1, 19), (s*31.35, 3.7, 21.4)]
        t.append((bahn(kreis(.58, 7), P), ('stange', 'buegel', P, (s, 0, 0))))
    return t


def bandkoerper(pfad, x, b, d, fern):
    """Blechband der Breite 2b über einen Pfad (y, z); Ränder um d erhöht, dazwischen halb so hoch."""
    N = []
    for i in range(len(pfad)):
        a, e = pfad[max(i-1, 0)], pfad[min(i+1, len(pfad)-1)]; l = math.dist(a, e); N.append((-(e[1]-a[1])/l, (e[0]-a[0])/l))
    prof = [(-b, -.1), (-b, d), (b, d), (b, -.1)] if fern else [(-b, -.1), (-b, d), (-b+.42, d), (-b+.6, d*.55), (b-.6, d*.55), (b-.42, d), (b, d), (b, -.1)]
    # Loft längs X: ein Schnitt je Profilpunkt geht nicht (Rücksprung), deshalb drei Platten je Lage: Grund und zwei Ränder
    def lage(x0, x1, h): return um_x(platte([(-(p[1]-n[1]*.1), p[0]-n[0]*.1) for p, n in zip(pfad, N)]+[(-(p[1]+n[1]*h), p[0]+n[0]*h) for p, n in zip(pfad[::-1], N[::-1])], x0, x1))
    if fern: return lage(x-b, x+b, d)
    k = [(-b, d*.8), (-b+.08, d), (-b+.42, d), (-b+.6, d*.5), (b-.6, d*.5), (b-.42, d), (b-.08, d), (b, d*.8)]
    return um_x(loft([(x+u, [(-(p[1]-n[1]*.1), p[0]-n[0]*.1) for p, n in zip(pfad, N)]+[(-(p[1]+n[1]*h), p[0]+n[0]*h) for p, n in zip(pfad[::-1], N[::-1])]) for u, h in k]))


# ---------------------------------------------------------------- Schemel, 45 hoch, Sitz 34
def schemel(fern=False):
    t = []; z = random.Random(5); n = 10 if fern else 28
    def rand(r, u): return [(px+z.uniform(-u, u), py+z.uniform(-u, u)) for px, py in oval(0, 0, r, r, n)]
    st = [(40.6, rand(15.6, 0)), (41.4, rand(16.8, .12)), (43.9, rand(17, .1)), (44.7, rand(16.6, .12)), (45, rand(15.9, .1))]
    t.append((loft([st[0], st[2], st[4]] if fern else st), ('holz', 'sitz', 0, 34, 17, -17, -17, 'sitzrand')))
    for i in range(3):
        w = pi*(.5+2*i/3); a, b = (10.4*cos(w), 10.4*sin(w), 45.12), (17.6*cos(w), 17.6*sin(w), 0); q = lambda h: (b[0]+(a[0]-b[0])*h/45.12, b[1]+(a[1]-b[1])*h/45.12)
        H = ((0, 2.25), (42, 2.2)) if fern else ((0, 2.05), (.4, 2.4), (14, 2.62), (27, 2.45), (38, 2.15), (40.7, 2.1), (45.12, 2.1))
        t.append((loft([(h, [(px+(0 if fern else z.uniform(-.1, .1)), py+(0 if fern else z.uniform(-.1, .1))) for px, py in oval(*q(h), r, r, 5 if fern else 8)]) for h, r in H]), ('bein', 'bein', 'zapfen', b, a, 45)))
        if not fern: t.append((f'box(.55,3.7,.6) | rot(0,0,{math.degrees(w)+90:.2f}) | move({a[0]:.3f},{a[1]:.3f},44.95)', ('holz', 'keil', 0, 8, 2, 0, 0)))
    return t


# ---------------------------------------------------------------- Gehstock, 92 lang, Quergriff 13; Ursprung in der Griffmitte
def gehstock(fern=False):
    t = []; n = 5 if fern else 9
    G = [(-6.5, -.75, 1.15), (-6.2, -.7, 1.5), (-5, -.45, 1.62), (-2.6, -.05, 1.6), (0, .1, 1.68), (2.6, -.05, 1.6), (5, -.45, 1.62), (6.2, -.7, 1.5), (6.5, -.75, 1.15)]
    G = [G[1], G[4], G[7]] if fern else G
    t.append((um_x(loft([(x, [(-c+px, py) for px, py in oval(0, 0, r, r*.95, n)]) for x, c, r in G])), ('stange', 'griff', [(x, 0, c) for x, c, _ in G], (0, -1, 0))))
    AST = (-14.5, -37, -64.5); m = lambda h: (.45*sin(h/13+.6)*sin(-pi*h/92)+.12*sin(h/5.2), .3*sin(h/10)*sin(-pi*h/92))
    H = (-90.3, -45, -.6) if fern else (-90.3, -90, -84, -76, -69, -64.5, -60, -52, -44, -37, -31, -24, -18.5, -14.5, -10.5, -5, -1.7, -.4)
    st = []
    for h in H:
        k = 1.12+.24*(h+90.3)/90+(.3*max(0, *[1-abs(h-a)/3.5 for a in AST])); k = k+.25 if h > -2 else k*.86 if h == -90.3 else k; st.append((h, oval(*(m(h) if h < -2 else (0, 0)), k, k, n)))
    t.append((loft(st), ('stange', 'schaft', [(*m(h), h) for h in H], (0, -1, 0))))
    return t


# ---------------------------------------------------------------- Armbrust, 78 lang, Bogen 66; Ursprung in der Griffmitte, Bügel oben (+Z), Sehnenseite vorn (-Y)
def armbrust(fern=False):
    t = []; F = 39.; seil = lambda P, zu=True, r=.34, v=0.: t.append((bahn(kreis(r, 4), P, zu), ('stange', 'seil', P+([P[0]] if zu else []), None)))
    # Säule
    A = [(-33, 1.0, 1.15), (-32.4, 1.35, 1.45), (-20, 1.5, 1.65), (-6, 1.75, 1.9), (3, 1.95, 2.1), (13, 1.95, 2.1), (24, 1.9, 2.05), (F-.4, 1.85, 2.0), (F, 1.6, 1.75)]
    if fern: A = [A[1], A[4], A[8]]
    t.append((loft([(h, [(px, py) for px, py in ([(a*c, b*d) for c, d in Q4] if fern else fase(0, 0, a, b, .22))]) for h, a, b in A]), ('holz', 'saeule', 2, 62, 4, F, -2)))
    # Bogen aus Eibe: Mitte bei z = 35.2, Spitzen gehen zur Sehne zurück
    zb = lambda x: 35.2-13.2*(abs(x)/32)**1.9
    X = [-33, -20, 0, 20, 33] if fern else [-33, -32.6, -30, -25, -19, -12, -5, 0, 5, 12, 19, 25, 30, 32.6, 33]
    st = []
    for x in X:
        f = abs(x)/33; d, h = 1.35-.75*f, 1.8-.95*f; k = .8 if abs(x) == 33 else 1; ne = (zb(x+.1)-zb(x-.1))/.2; e = d*math.sqrt(1+ne*ne)
        st.append((x, [(-zb(x)+px, py) for px, py in ([(a*e*k, b*h*k) for a, b in Q4] if fern else fase(0, 0, e*k, h*k, .3))]))
    t.append((um_x(loft(st)), ('eibe', 'bogen', 33, [(x, 0, zb(x)) for x in X])))
    # Steigbügel aus Eisen
    B = [(-1.95, 0, 31.5), (-2.1, 0, 37.5), (-2.6, 0, 39.6), (-4.6, 0, 41.8), (-4.3, 0, 43.6), (-2.2, 0, 44.5), (0, 0, 44.7), (2.2, 0, 44.5), (4.3, 0, 43.6), (4.6, 0, 41.8), (2.6, 0, 39.6), (2.1, 0, 37.5), (1.95, 0, 31.5)]
    if fern: B = [B[1], B[3], B[5], B[7], B[9], B[11]]
    t.append((bahn([(.26, .65), (-.26, .65), (-.26, -.65), (.26, -.65)], B), ('stange', 'eisen', B, (0, -1, 0))))
    zs = zb(31.2); Y = -2.42
    S = [(-31.2, -.75, zs), (-2.6, Y, zs), (2.6, Y, zs), (31.2, -.75, zs)]
    t.append((bahn(kreis(.36 if fern else .3, 3 if fern else 6), S), ('stange', 'sehne', S, None)))
    if fern:
        t.append((an('box(5.4,5.6,7)', 0, 0, 34.8), ('stange', 'seil', [(-2.7, 0, 34.8), (2.7, 0, 34.8)], None))); t.append((an('box(2.2,1.6,3)', 0, -2.3, 8), ('blech', 'horn', 0, (-1.1, 1.1), 2, (9.5, 6.5))))
        P = [(0, 2, 6), (0, 4.4, 0), (0, 5.2, -21)]; t.append((bahn([(.45, .3), (-.45, .3), (-.45, -.3), (.45, -.3)], P), ('stange', 'abzug', P, (0, 1, 0)))); return t
    # Bindung: Lagen um die Säule und über Kreuz um den Bogen
    q = random.Random(3)
    for i in range(4): h = 37.9-i*.62; a = 2.75; b = 2.45; seil([(a*u, b*v, h+q.uniform(-.12, .12)) for u, v in ((1, -.7), (1, .7), (.65, 1), (-.65, 1), (-1, .7), (-1, -.7), (-.65, -1), (.65, -1))])
    for i in range(4): h = 32.6-i*.62; a = 2.35; b = 2.5; seil([(a*u, b*v, h+q.uniform(-.12, .12)) for u, v in ((1, -.7), (1, .7), (.65, 1), (-.65, 1), (-1, .7), (-1, -.7), (-.65, -1), (.65, -1))])
    for s in (-1, 1):
        for i in range(4):
            d = (i-1.5)*.68; y = 2.55+(.3 if s > 0 else 0)+.12*(i % 2)
            seil([(s*(-3.2+d*.7), -y*.55, 37.2+d*.5), (s*(-1.6+d*.7), -y, 36.3+d*.6), (s*(1.6+d*.7), -y, 33.6+d*.6), (s*(3.1+d*.6), -y*.6, 32.5+d*.5), (s*(3.1+d*.6), y*.6, 32.5+d*.5), (s*(1.6+d*.7), y, 33.6+d*.6), (s*(-1.6+d*.7), y, 36.3+d*.6), (s*(-3.2+d*.7), y*.55, 37.2+d*.5)])
    for s in (-1, 1):       # Sehnenschlaufen an den Bogenspitzen
        for i in range(3):
            x = s*(30.4+i*.6); d, h = 1.15, 1.25+.05*i; seil([(x+.25*cos(w)*s, h*sin(w), zb(x)+d*cos(w)) for w in [2*pi*k/8 for k in range(8)]], r=.3)
    # Nuss aus Geweih: quer liegende Rolle, in die Säule versenkt, Schlitz für die Sehne
    for a, b, r in ((-1.1, -.32, 1.5), (-.4, .4, 1.0), (.32, 1.1, 1.5)): t.append((an(um_x(loft([(a, oval(0, 0, r, r, 12)), (b, oval(0, 0, r, r, 12))])), 0, -1.5, 8), ('blech', 'horn', 0, (-1.5, 1.5), 2, (9.5, 6.5))))
    for x in (-1.5, 1.5): t.append(quader(x-.32, x+.32, -2.35, -1.6, 5.6, 10.4, ('holz', 'saeule', 2, 62, 4, F, 0), f=.12))      # Backen neben der Nuss
    # Langer Abzug unter der Säule
    P = [(0, 1.6, 6.4), (0, 2.9, 5.2), (0, 3.7, 2.6), (0, 4.0, -3), (0, 4.4, -12), (0, 5.4, -18.6), (0, 5.8, -21), (0, 5.4, -22.2)]
    t.append((bahn([(.5, .24), (-.5, .24), (-.5, -.24), (.5, -.24)], P), ('stange', 'abzug', P, (1, 0, 0))))
    for s in (-1, 1): t.append(nagel(s*1.95, .9, 6.2, .6, .35, ('holz', 'eisen', 2, 18, 2, 0, 0), 'x+' if s > 0 else 'x-'))
    return t


# ---------------------------------------------------------------- alle Knoten
def alle():
    return {w: [(n, f(), None), (n+'_Fern', f(True), None)] for w, n, f in (('schrank', 'Schrank', schrank), ('truhe', 'Truhe', truhe), ('prunktruhe', 'Prunktruhe', prunktruhe), ('schemel', 'Schemel', schemel), ('gehstock', 'Gehstock', gehstock), ('armbrust', 'Armbrust', armbrust))}


def szenen():
    return {ware: [f'k{ki}_t{ti} = {t[0]}' for ki, (_, teile, _) in enumerate(knoten) for ti, t in enumerate(teile)] for ware, knoten in alle().items()}


def zuordnen(P, N, C, a, LAGE, np):
    """Zuordnungen nur dieser Waren; None = Angabe gehört zu den gemeinsamen in ../schmiedewaren/bau.py."""
    art = a[0]; n = len(P); name = np.empty(n, object); u = np.zeros(n); v = np.zeros(n); tri = lambda q: np.abs((q+1) % 2-1); K = np.abs(N).argmax(1); r = np.arange(n)
    def setze(m, s, uu, vv): name[m] = s; u[m] = np.broadcast_to(uu, n)[m]; v[m] = np.broadcast_to(vv, n)[m]
    alle = np.ones(n, bool)
    def weg(pfad, Y, Z):
        p = np.array(pfad, float); A, D = p[:-1], np.diff(p, axis=0); l = np.linalg.norm(D, axis=1); s0 = np.r_[0, np.cumsum(l)]; q = np.c_[Y, Z]
        t = np.clip(((q[:, None]-A)*D).sum(2)/np.maximum(l**2, 1e-9), 0, 1); e = np.linalg.norm(q[:, None]-A-t[..., None]*D, axis=2); k = e.argmin(1); return s0[k]+t[r, k]*l[k], s0[-1]
    if art == 'holz':
        _, s, la, L, H, u0, v0, *stirn = a; quer = np.array([[o for o in (0, 1, 2) if o not in (la, k)][-1 if k != la else 0] for k in range(3)])      # Achse quer zur Maserung, je Flächenrichtung
        w = P[r, quer[K]]; setze(alle, s, tri((P[:, la]-u0)/L), tri((w-v0)/H)); m = K == la
        q1, q2 = [o for o in (0, 1, 2) if o != la]; setze(m, stirn[0] if stirn else s, tri((P[:, q1]-u0)/L), tri((P[:, q2]-v0)/H))
        if stirn: setze((K == 1) & (la == 0) if la == 0 else m, stirn[0], tri((P[:, la]-u0)/L), tri((P[:, 2]-P[:, 2].min())/max(1, P[:, 2].max()-P[:, 2].min())))
    elif art == 'blech':
        _, s, ua, (a0, a1), va, (b0, b1) = a; setze(alle, s, (P[:, ua]-a0)/(a1-a0), (P[:, va]-b0)/(b1-b0))
    elif art == 'band':
        _, s, pfad, x0, br, L = a; q, ganz = weg(pfad, P[:, 1], P[:, 2]); setze(alle, s, tri(q/L), (P[:, 0]-x0)/br)
    elif art == 'deckel':
        _, s, x0, L, pfad = a; q, ganz = weg(pfad, np.abs(P[:, 1]), P[:, 2]); setze(alle, s, tri((P[:, 0]-x0)/L), q/ganz); m = np.abs(N[:, 0]) > .7; setze(m, 'nuss', tri((P[:, 1]-3)/L), tri((P[:, 2]-28)/14))
    elif art == 'ecklauf':
        _, s, x0, x1, pfad, h = a; q, _ = weg([p for p in pfad], np.abs(P[:, 1]), P[:, 2]); setze(alle, s, 1-(P[:, 0]-x0)/(x1-x0), 1-q/h)
    elif art == 'bein':
        _, s, kopf, b, o, zo = a; b, o = np.array(b, float), np.array(o, float); T = (o-b)/np.linalg.norm(o-b); aus = np.array([b[0], b[1], 0]); aus /= np.linalg.norm(aus); quer = np.cross(T, aus); d = P-b; q = d@T; w = np.arctan2(((d-q[:, None]*T)@quer), ((d-q[:, None]*T)@aus))/math.pi
        w = np.where(w > .5, 1.5-w, np.where(w < -.5, -.5-w, w+.5)); setze(alle, s, 1-q/np.linalg.norm(o-b), w)
        m = (N[:, 2] > .8) & (C[:, 2] > zo); setze(m, kopf, (P[:, 0]-o[0])/4.6+.5, .5-(P[:, 1]-o[1])/4.6)
    elif art == 'eibe':
        _, s, halb, pf = a; pf = np.array(pf, float); mz = np.interp(P[:, 0], pf[:, 0], pf[:, 2]); f = np.abs(P[:, 0])/halb; d = 1.6-.8*f; setze(alle, s, f, .5-(P[:, 2]-mz)/d*.42)
    else: return None
    return name, u, v


if __name__ == '__main__': bauen(*sys.argv[1:3], szenen())
