"""Steinfigur (sitzender Löwe, 75 cm): feine Form in Sculta. loewe_bau.py dünnt sie aus und legt die feinen Linien ins Relief-Bild.

Maße in Zentimetern, X quer, Z hoch; f = Maß nach vorn (f = -Y in Blender). Höhen nach dem Vorlagebild.
Aufruf: python3 loewe_form.py <sculta> <ablage>; letzte Zeile FORMORDNER …
"""
import math, os, random, sys
sys.dont_write_bytecode = True
sys.path[:0] = [os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'schmiedewaren')]
from form import an, bahn, bauen, loft, oval, pi, sin, cos  # noqa: E402

sq = math.sqrt


# ---------------------------------------------------------------- Abstandsfelder für Gesicht und Leib
def ell(p, c, r, rx=0):
    x, f, z = p[0]-c[0], p[1]-c[1], p[2]-c[2]
    if rx: a = math.radians(rx); f, z = f*cos(a)-z*sin(a), f*sin(a)+z*cos(a)
    k0 = sq((x/r[0])**2+(f/r[1])**2+(z/r[2])**2); k1 = sq((x/r[0]**2)**2+(f/r[1]**2)**2+(z/r[2]**2)**2)
    return k0*(k0-1)/k1 if k1 > 1e-6 else -min(r)
def strecke(p, a, b, ra, rb):
    d = [b[i]-a[i] for i in range(3)]; q = [p[i]-a[i] for i in range(3)]; t = max(0, min(1, sum(u*v for u, v in zip(d, q))/sum(u*u for u in d)))
    return math.dist(q, [t*u for u in d])-ra-(rb-ra)*t
def dazu(a, b, k): h = max(k-abs(a-b), 0)/k; return min(a, b)-h*h*k*.25
def weg(a, b, k): return -dazu(-a, b, k)


def gesicht(p):
    """Feld des Kopfs ohne Mähne; x wird gespiegelt."""
    x, f, z = abs(p[0]), p[1], p[2]; p = (x, f, z)
    d = ell(p, (0, 9.5, 62.3), (7.6, 8.5, 8.6))
    d = dazu(d, ell(p, (4.4, 13, 59.6), (3.5, 4.2, 4.6)), 2)          # Wange
    d = dazu(d, ell(p, (0, 13.5, 56.9), (5, 6, 3.3)), 2)              # Kiefer
    # Nasenrücken: Keil mit flachem Dach und Kanten
    t = max(0, min(1, (67-z)/6.6)); dach = 17.9+4.5*t; hb = 1.75+.45*t
    e = 1.1; qx, qf, qz = x-hb+e, f-dach+e, abs(z-63.4)-3.7+e
    d = dazu(d, sq(max(qx, 0)**2+max(qf, 0)**2+max(qz, 0)**2)+min(max(qx, qf, qz), 0)-e if f > 12 else 9, 1.3)
    d = dazu(d, ell(p, (0, 18.6, 58.6), (4.1, 3.9, 2.9)), 1.2)        # Schnauze
    d = dazu(d, ell(p, (1.95, 20.7, 58.35), (2.35, 2.5, 1.95)), .7)     # Lefzen
    d = dazu(d, ell(p, (0, 18.9, 55.5), (2.7, 2.8, 1.75)), .8)        # Kinn
    d = dazu(d, strecke(p, (1.9, 17.7, 66.1), (5.3, 15.2, 66.7), .95, .45), 2.6)      # Brauenwulst, innen tiefer
    d = weg(d, ell(p, (3.75, 19.0, 64.0), (2.1, 2.2, 1.35)), 1.2)      # Augenhöhle
    d = dazu(d, ell(p, (3.7, 16.2, 64.0), (1.9, 1.75, 1.3)), .3)
    # Lider
    for (a, b) in (((2.05, 17.35, 63.75), (3.1, 17.75, 64.75)), ((3.1, 17.75, 64.75), (4.4, 17.2, 64.8)), ((4.4, 17.2, 64.8), (5.4, 16.0, 64.1))): d = dazu(d, strecke(p, a, b, .34, .34), .5)
    for (a, b) in (((2.05, 17.35, 63.7), (3.3, 17.55, 63.05)), ((3.3, 17.55, 63.05), (5.4, 16.0, 64.0))): d = dazu(d, strecke(p, a, b, .26, .26), .5)
    d = weg(d, ell(p, (3.45, 18.0, 63.95), (.42, .4, .45)), .3)         # Augenstern
    # Nasenspiegel: breit, oben mit Kante, nach unten schmal
    b = 2.05*max(.12, min(1, (z-58.9)/1.7)); d = dazu(d, sq(max(x-b+.5, 0)**2+max(abs(z-60.0)-.75, 0)**2+max(abs(f-20.5)-1.9, 0)**2)-.5, 1.0)
    d = weg(d, ell(p, (1.2, 23.2, 59.95), (.55, .9, .36)), .25)           # Nasenloch
    d = weg(d, strecke(p, (0, 23.3, 59.3), (0, 22.9, 57.2), .2, .2), .35)  # Rinne
    for (a, b) in (((0, 22.9, 57.15), (1.7, 22.7, 56.55)), ((1.7, 22.7, 56.55), (3.5, 20.8, 56.75)), ((3.5, 20.8, 56.75), (4.6, 18.2, 56.7))): d = weg(d, strecke(p, a, b, .3, .3), .45)
    for hz, xs in ((59.3, (2.3, 3.1, 3.8)), (58.5, (2.0, 2.8, 3.6)), (57.7, (2.3, 3.2))):      # Bartpunkte
        for q in xs: d += .13*math.exp(-((x-q)**2+(z-hz)**2)/.035) if f > 17 else 0
    return d


def kopf():
    """Senkrechter Loft: je Höhe der Umriss, vorn fein, hinten (unter der Mähne) grob."""
    W = [-1.45+2.9*i/360 for i in range(361)]; W += [1.45+(2*pi-2.9)*i/18 for i in range(1, 18)]; st = []; z = 53.0
    while z <= 71.3:
        R = []
        for w in W:
            s, c = sin(w), cos(w); r = 16.5
            for _ in range(60):
                d = gesicht((r*s, 9+r*c, z))
                if d < .004: break
                r -= d*.8
                if r < .4: r = .4; break
            R.append((r*s, -9-r*c))
        st.append((z, R)); z += .16 if z < 68 else .5
    return st


# ---------------------------------------------------------------- Leib: Massen (Mitte x, f, z; Halbmesser; Neigung), beide Seiten
MASSEN = [((0, 0, 33), (9.2, 11, 17.5), 40), ((0, 7.5, 40), (9.2, 8.6, 12), 0), ((0, -12.5, 18.5), (10, 8.6, 11.6), 0), ((0, -5, 24), (9, 10, 12), 30)]
SEITE = [((8.0, -8.5, 22.5), (4.7, 9.2, 13), 22), ((8.7, -1.8, 13.6), (3.3, 4.9, 8.2), 62), ((8.9, 1.5, 9.6), (3.2, 5.6, 2.7), 0), ((9.1, 5, 9.4), (3.7, 3.6, 2.5), 0),      # Schenkel, Unterschenkel, Fuß
         ((7.0, 9.5, 36.5), (4.6, 6.0, 10), 8), ((6.4, 16.8, 10), (3.8, 4.4, 3.0), 0)]      # Schulter, Pfote
ARM = [(7.6, 6.3, 16.0, 3.0, 2.9), (10, 6.3, 15.6, 3.15, 3.0), (12.5, 6.3, 15.2, 2.9, 2.75), (16, 6.25, 14.9, 2.75, 2.7), (20, 6.2, 14.7, 2.95, 2.95), (24, 6.2, 14.3, 3.3, 3.4), (28, 6.25, 13.7, 3.6, 3.9), (32, 6.4, 12.8, 3.95, 4.5), (36, 6.5, 11.8, 4.2, 5.0), (40, 6.4, 10.8, 4.0, 4.8), (44, 5.8, 10, 3, 3.6)]      # Vorderbein: Höhe, x, f, Halbmesser
def leib(p):
    q = (abs(p[0]), p[1], p[2]); d = 99
    for c, r, w in MASSEN+SEITE: d = dazu(d, ell(q, c, r, w), 1.5)
    return d
def anlegen(p, h):
    """Punkt entlang des Gefälles auf den Abstand h zum Leib schieben."""
    p = list(p)
    for _ in range(12):
        d = leib(p); g = [(leib([p[j]+(.05 if j == i else 0) for j in range(3)])-d)/.05 for i in range(3)]; n = sum(u*u for u in g) or 1
        p = [p[i]-(d-h)*g[i]/n for i in range(3)]
    return p


def kugel(c, r, w=0, n=(28, 18)): return f'sphere(1,segs={n[0]},rings={n[1]}) | scale({r[0]:.3f},{r[1]:.3f},{r[2]:.3f}) | rot({w},0,0) | move({c[0]:.3f},{-c[1]:.3f},{c[2]:.3f})'


# ---------------------------------------------------------------- Mähne: Hülle und Locken
MM = (0, 6.5, 55.5)
def huelle(p, d=0):
    """Punkt vom Mittelpunkt der Mähne aus auf ihre Hülle legen."""
    v = [p[i]-MM[i] for i in range(3)]; lo, hi = .02, 60.
    n = sq(sum(u*u for u in v)); v = [u/n for u in v]
    def F(t):
        x, f, h = [t*u for u in v]; g = (h/17.6)**2 if h > 0 else (-h/20.5)**4
        return (x/12.0)**2+(f/(11.6 if f > 0 else 10))**2+g-1
    for _ in range(40):
        m = (lo+hi)/2
        if F(m) > 0: hi = m
        else: lo = m
    return [MM[i]+(lo+d)*v[i] for i in range(3)]


def kreuz(a, b): return [a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0]]
def eins(a): n = sq(sum(u*u for u in a)); return [u/n for u in a]
VERSATZ = random.Random(21)      # kleine Versätze, damit keine Flächen genau aufeinander liegen
def locke(a, b, breit, s, dick=2.6, lift=1.5):
    """Gewundene Locke von der Wurzel a zur Spitze b auf der Mähne; breit und rund in der Mitte, Spitze zur Seite s gedreht, mit Rillen."""
    N = 15; P = [huelle([a[i]+(b[i]-a[i])*k/N for i in range(3)]) for k in range(N+1)]
    P = [(p[0], -p[1], p[2]) for p in P]; A, B = P[0], P[-1]; A = tuple(u+VERSATZ.uniform(-.06, .06) for u in A)
    Z = eins([B[i]-A[i] for i in range(3)]); m = P[N//2]; Y = [m[0]-MM[0], m[1]+MM[1], (m[2]-MM[2])*.5]; k = sum(u*v for u, v in zip(Y, Z)); Y = eins([Y[i]-k*Z[i] for i in range(3)]); X = kreuz(Y, Z)
    st = []; L = math.dist(A, B)
    for i, p in enumerate(P):
        t = i/N; v = [p[j]-A[j] for j in range(3)]; lx = sum(u*w for u, w in zip(v, X)); ly = sum(u*w for u, w in zip(v, Y))
        br = breit/2*(.6+.4*sin(min(1, t/.42)*pi/2) if t < .42 else (1-((t-.42)/.58)**1.7) if t < 1 else .03); br = max(br, .06)
        lx += s*breit*(.17*sin(t*pi*1.7-.3)+(.5*(max(0, t-.6)/.4)**1.5))
        ly += -1.1+(lift+.6)*min(1, t/.65)-(.4*((t-.65)/.35)**2 if t > .65 else 0)
        h = dick*(.55+.45*min(1, t*2.5))*(min(1, br/(breit*.34))**.65); R = []
        for j in range(17):      # oben gewölbt mit Rillen, unten flach
            u = -1+2*j/16; R.append((lx-u*br, ly+h*.5*sq(max(0, 1-u*u))*(1+.13*cos(u*3.3*pi+t*1.5*s))))
        R += [(lx+u*br*.7, ly-h*.75) for u in (-.8, 0, .8)]
        st.append((L*t, R))
    # Drehung aus den Achsen X, Y, Z (erst um x, dann y, dann z)
    ry = math.asin(-max(-1, min(1, X[2]))); rx = math.atan2(Y[2], Z[2]); rz = math.atan2(X[1], X[0]); g = 180/pi
    return loft(st)+f' | rot({rx*g:.4f},0,0) | rot(0,{ry*g:.4f},0) | rot(0,0,{rz*g:.4f}) | move({A[0]:.4f},{A[1]:.4f},{A[2]:.4f})'


def ort(w, h, r=1): return (r*12*sin(w), MM[1]+r*11.6*cos(w), h)


def maehne():
    q = random.Random(4); t = []
    st = []
    for h in [35.8, 36.8, 38, 41, 45, 50, 53, 56, 60, 64, 67, 69.3, 70.8, 71.8, 72.4]:
        k = sq(max(1-(((h-55.5)/17.4)**2 if h > 55.5 else ((55.5-h)/20.2)**4), .01)); vorn = 11.2 if h < 54 else 9 if h < 57 else 6.5 if h < 68 else 8
        st.append((h, [(11.7*k*cos(2*pi*i/40), -MM[1]-(vorn if sin(2*pi*i/40) > 0 else 9.8)*k*sin(2*pi*i/40)) for i in range(40)][::-1]))
    t.append(loft(st))
    for j, (h, n, lang) in enumerate(((45.5, 14, 10.5), (51, 14, 10.5), (56.5, 14, 10.5), (62, 14, 10.5), (67, 12, 10))):
        for i in range(n):
            w = 2*pi*(i+.5*(j % 2))/n; w = (w+pi) % (2*pi)-pi; a = abs(w)
            if h > 53 and a < (.95 if h < 66 else .8): continue
            s = 1 if w >= 0 else -1; aus = .14*s if h > 53 and a < 1.7 else 0
            t.append(locke(ort(w, h+q.uniform(-.5, .5)), ort(w+aus, h-lang), 5.7 if h < 66 else 5.3, s if i % 3 else -s))
    for s in (-1, 1):
        # am Gesicht entlang, nach außen und unten
        for (a, b, br) in (((6.2, 16, 69), (12, 10, 63), 4.4), ((7.0, 15.5, 64.5), (12, 11, 56.5), 4.6), ((6.6, 16, 60), (11, 13, 50.5), 4.7), ((5.2, 16.5, 56.5), (8.0, 15, 46.5), 5), ((2.4, 17.5, 54.8), (3.9, 17, 45.5), 4.9)):
            t.append(locke((s*a[0], a[1], a[2]), (s*b[0], b[1], b[2]), br, s, lift=1.6))
        # Schopf: vom Scheitel über der Stirn nach hinten und zur Seite
        for (a, b, br) in (((.9, 17, 69), (4.0, 9, 74), 3.4), ((2.6, 17, 69), (8.0, 9.5, 71), 3.6), ((4.4, 17, 68.6), (10.5, 10, 67), 3.8),
                           ((1.6, 10, 74), (3.2, -1, 71), 4.8), ((5.4, 10, 73), (7.8, 0, 68), 4.8), ((8.6, 9, 70), (10.6, 1, 62), 5), ((2.4, 1, 72), (3, -4, 62), 5.4)):
            t.append(locke((s*a[0], a[1], a[2]), (s*b[0], b[1], b[2]), br, s, 2.4, 1.4))
    t.append(locke((0, 17.5, 55.0), (.2, 18, 44.5), 5.4, 1, lift=1.6))
    return t


def alle():
    q = random.Random(8); T = {}
    E = lambda a, b: [(x+q.uniform(-.3, .3), y+q.uniform(-.3, .3)) for x, y in [(-a+.8, -b), (-a*.3, -b), (a*.4, -b), (a-.8, -b), (a, -b+.8), (a, -b*.4), (a, b*.3), (a, b-.8), (a-.8, b), (a*.3, b), (-a*.4, b), (-a+.8, b), (-a, b-.8), (-a, b*.3), (-a, -b*.4), (-a, -b+.8)]]
    T['platte'] = loft([(0, E(12.6, 24.1)), (.6, E(13, 24.5)), (3.4, E(12.8, 24.3)), (6.3, E(13, 24.5)), (7, E(12.4, 23.9))])
    L = [kugel(c, r, w) for c, r, w in MASSEN]
    for s in (-1, 1):
        L += [kugel((s*c[0], c[1], c[2]), r, w) for c, r, w in SEITE]
        L.append(loft([(h, oval(s*x, -f, a, b, 24)) for h, x, f, a, b in ARM]))
        for i in range(4):      # Zehen mit Knöchel und Kuppe
            k = i-1.5; v = -.5*abs(k)
            L += [kugel((s*6.4+k*1.95, 19.6+v, 9.9), (1.2, 2.5, 2.3), -18, (16, 10)), kugel((s*6.4+k*2.0, 21.9+v, 8.6), (1.14, 1.4, 1.7), 0, (16, 10)),
                  kugel((s*9.0+k*1.85, 7.2+v, 9.4), (1.13, 2.3, 2.05), -18, (16, 10)), kugel((s*9.0+k*1.9, 9.3+v, 8.4), (1.07, 1.3, 1.5), 0, (16, 10))]
    # Schwanz: hinten hoch, eng am Leib über den Schenkel, runde Quaste
    S = [anlegen(p, .55) for p in ((3, -22, 9), (6, -21, 11.5), (9, -18.5, 16), (11, -15.5, 21), (12, -12.5, 26), (12, -9.5, 30.5), (12, -6, 33), (12, -2.6, 33), (12, -.2, 30.8))]
    F = []
    for a, b, c, d in zip([S[0]]+S[:-2], S[:-1], S[1:], S[2:]+[S[-1]]): F += [[.5*(2*b[i]+(c[i]-a[i])*u+(2*a[i]-5*b[i]+4*c[i]-d[i])*u*u+(3*b[i]-a[i]-3*c[i]+d[i])*u**3) for i in range(3)] for u in (0, .25, .5, .75)]
    F.append(S[-1]); L.append(bahn(oval(0, 0, 1.35, 1.35, 12), [(x, -f, h) for x, f, h in F]))
    for dx, dl, br in ((0, 11.5, 1), (-1.7, 9.6, .8), (1.7, 9.2, .8)):      # Quaste aus drei Strähnen
        for k in range(10):
            u = k/9; p = anlegen((12, -.3+dx*sin(u*2.2)-2.6*u*u, 31.4-dl*u), .55); r = br*(.6+1.6*sin(min(1, u*1.35+.12)*pi*.72))*(1-.75*max(0, u-.72)/.28); L.append(kugel(p, (r, r, 1.5), 0, (12, 8)))
    T['leib'] = 'union(['+', '.join(L)+']) | remesh(0.42)'
    K = loft(kopf())
    T['kopf'] = K
    for n, s in (('ohr_l', -1), ('ohr_r', 1)): T[n] = f'sphere(1,segs=32,rings=20) | scale(2.7,1.7,2.9) | cut(sphere(1,segs=28,rings=18) | scale(2.2,1.6,2.35),at=(.0,-.9,-.2)) | rot(-14,0,0) | rot(0,{s*14},0) | rot(0,0,{s*24}) | move({s*8.7},-13.2,67.6)'
    T['maehne'] = 'union(['+', '.join(maehne())+']) | remesh(0.3)'
    return T


def szenen(): return {'loewe': [f'{n} = {t}' for n, t in alle().items()]}


if __name__ == '__main__': bauen(*sys.argv[1:3], szenen())
