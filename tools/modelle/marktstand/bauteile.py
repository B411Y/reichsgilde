"""Leichter Marktstand: Bauteile für Sculta. Alle acht Stände nutzen dieselben Stangen, Bindungen, Tische und Tücher.

Maße in Zentimetern. Achsen wie in Blender: X quer, Y Tiefe (Kundenseite = -Y), Z hoch. Mitte der Standfläche = Ursprung.
Ein Teil ist (Sculta-Ausdruck, Zuordnung). Zuordnungen:
  ('rund', feld, (a, b), versatz, ton)      Feld läuft der Achse a-b nach, quer um den Umfang
  ('brett', feld, achse, versatz, ton)      Feld läuft der Achse nach (0 = X, 1 = Y, 2 = Z), quer über die Breite, Stirn mit Hirnholz
  ('tuch', streifen, x0, x1, ton)           Leinen; streifen = Anzahl der Streifen (Farbe A und B im Wechsel) oder 0
  ('seil', pfad, geschlossen, versatz, ton) Litzen folgen dem Pfad
Ein drittes Feld 'auf' heißt: aufgesetzt (Flicken, Unterlage), wirft keine gerechnete Verschattung auf den Untergrund.
Aufruf: python3 bauteile.py <sculta> <ablage> [stand ...]; jeder Lauf legt darin einen neuen Ordner an (letzte Zeile FORMORDNER …)
"""
import math, os, random, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'schmiedewaren'))
sys.dont_write_bytecode = True
from form import bauen, loft, bahn, an, um_x, um_y, oval, fase, kreis, pi, sin, cos

R = 3.5         # Stange
RQ = 2.7        # Querholz
RS = 2.3        # Seitenholz am Dach
RB = 2.0        # gebogene Rute am Bogendach
RL = 1.5        # dünnes Längsholz am Bogendach
SEIL = .42


def seil(r, n, P, zu=False, v=0., ton=1.):
    return (bahn(kreis(r, n), P, zu), ('seil', [tuple(p) for p in P], zu, v, ton))


# ---------------------------------------------------------------- Holz
def pfosten(x, y, hoch, fern=False, r=R, knick=None):
    """Krummes Rundholz mit Aststummeln, steht senkrecht. knick = (z0, z1, dy): zwischen z0 und z1 biegt sich das Ende um dy, etwa um den Tuchsaum herum."""
    z = random.Random(f'p{x:.0f}{y:.0f}'); a, b = z.random()*6.28, z.random()*6.28; ton = z.uniform(.9, 1.04); v = z.random()
    mitte = lambda h: (x+(2.1*sin(h/47+a)+.8*sin(h/17+b))*sin(pi*h/hoch), y+(1.5*sin(h/52+b)+.6*sin(h/19+a))*sin(pi*h/hoch)+(knick[2]*max(0, min(1, (h-knick[0])/(knick[1]-knick[0]))) if knick else 0))
    angabe = ('rund', 'stange', ((x, y, 0), (x, y, hoch)), v, ton)
    if fern: return [(loft([(h, oval(*mitte(h), r, r, 5)) for h in ((0, *knick[:2], hoch) if knick else (0, hoch*.5, hoch))]), angabe)]
    ast = sorted(z.uniform(.12, .9)*hoch for _ in range(6)); H = sorted({0, 1.2, hoch-1, hoch, *[hoch*i/14 for i in range(1, 14)], *(knick[:2] if knick else ())})
    st = []
    for h in H:
        k = r*(1.07-.14*h/hoch)*(1+.07*sin(h*.9+b))*(1+.16*max([0]+[1-abs(h-q)/14 for q in ast])); k *= .86 if h in (0, hoch) else 1
        st.append((h, [(px+z.uniform(-.13, .13), py+z.uniform(-.13, .13)) for px, py in oval(*mitte(h), k, k, 9)]))
    t = [(loft(st), angabe)]
    for h in ast:
        w = z.random()*6.28; m = mitte(h); p = lambda q, d: (m[0]+q*cos(w), m[1]+q*sin(w), h+d)
        t.append((bahn(oval(0, 0, 1.15, 1.5, 6), [p(r*.5, -.6), p(r+.15, .1), p(r+.75, .3)], ende=.6), ('rund', 'hirn', (p(0, 0), p(r+.8, 0)), v, ton*.9)))
    return t


def querholz(a, b, r=RQ, fern=False, durchhang=0.):
    """Rundholz zwischen zwei Punkten."""
    z = random.Random(f'q{a}{b}'); n = 2 if fern and not durchhang else 3 if fern else 10; ton = z.uniform(.92, 1.04)
    P = [[a[k]+(b[k]-a[k])*i/(n-1) for k in range(3)] for i in range(n)]
    for i, p in enumerate(P):
        s = sin(pi*i/(n-1)); p[2] -= durchhang*s
        if not fern and 0 < i < n-1:
            for k in range(3):
                if abs(a[k]-b[k]) < 1: p[k] += z.uniform(-.45, .45)
    return [(bahn(oval(0, 0, r, r, 5 if fern else 8), [tuple(p) for p in P], ende=.93), ('rund', 'stange', (a, b), z.random(), ton))]


def bindung(x, y1, y2, z, r1=R, r2=RQ, achse='x'):
    """Seil um eine Kreuzung: Pfosten bei y1, Querholz bei y2 (läuft in X). achse='y': Rollen von X und Y vertauscht.
    achse='z': Holz längs Y (Höhe y1) liegt auf Querholz (Höhe y2), z ist dann die Tiefe."""
    t = []; ym = (y1+y2)/2; hy = abs(y1-y2)/2+(r1+r2)/2+SEIL*.6; q = random.Random(f'b{x}{y1}{z}')
    def lege(P):
        P = [(x+a, ym+b, z+c) if achse == 'x' else (x+b, ym+a, z+c) if achse == 'y' else (x+a, z+c, ym+b) for a, b, c in P]
        t.append(seil(SEIL, 4, P, True, q.random(), q.uniform(.9, 1.05)))
    for s in (-1, 1):
        for i in (-1, 0, 1):
            L = max(r1, r2)*1.32; d = i*.86*2*SEIL+s*.12
            P = [(1, -.55), (1, .55), (.62, 1), (-.62, 1), (-1, .55), (-1, -.55), (-.62, -1), (.62, -1)]
            lege([((g*L-s*d)*.7071, h*(hy+(.35 if s > 0 else 0)), s*(g*L+s*d)*.7071) for g, h in P])
    for i in (0, 1):        # Schlag unter der Kreuzung um den Pfosten
        w = [2*pi*k/10 for k in range(10)]; e = r1+SEIL*.2; m = y1-ym
        lege([(e*cos(k), m+e*sin(k), -r2-1.5-i*.9+.3*sin(k)) for k in w])
    return t


def brett(x0, x1, y0, y1, z0, z1, lang=0, fern=False, feld='brett', schief=.4):
    z = random.Random(f'{x0}{y0}{z0}{lang}'); s = (x0, y0, z0); e = (x1, y1, z1); ton = z.uniform(.8, 1.12); a = ('brett', feld, lang, z.random(), ton)
    if lang == 0:
        m, h, b, d = (y0+y1)/2, (z0+z1)/2, (y1-y0)/2, (z1-z0)/2; w = lambda: 0 if fern else z.uniform(-schief, schief)
        X = [x0, x1] if fern else [x0+w(), x0+1, x0+(x1-x0)*.3, x0+(x1-x0)*.5, x0+(x1-x0)*.72, x1-1, x1+w()]
        # um_x: (px, py) im Schnitt wird zu (py = Y, -px = Z)
        st = []
        for i, x in enumerate(X):
            f = 1 if fern or 0 < i < len(X)-1 else .96
            dy = 0 if fern else z.uniform(-.25, .25)
            st.append((x, [(p, q+dy) for p, q in ([(d, -b), (d, b), (-d, b), (-d, -b)] if fern else fase(0, 0, d*f, b*f, .16 if b > 3*d else .1))]))
        return [(an(um_x(loft(st)), 0, m, h), a)]
    c = [(s[k]+e[k])/2 for k in range(3)]; g = [e[k]-s[k] for k in range(3)]
    return [(an(f'box({g[0]:.3f},{g[1]:.3f},{g[2]:.3f})'+('' if fern else ' | bevel(all,.35)'), *c), a)]


def bock(x, y0, y1, oben, fern=False):
    """Holzbock: Querbalken in Y, vier gespreizte Rundholzbeine."""
    t = brett(x-4, x+4, y0, y1, oben-7, oben, 1, fern)
    for y in (y0+9, y1-9):
        for s in (-1, 1):
            a, b = (x+s*2, y, oben-3), (x+s*20, y+(-5 if y < (y0+y1)/2 else 5), 0); q = random.Random(f'{a}')
            n = 4 if fern else 7      # Fuß waagrecht abgesägt, steht genau auf dem Boden
            t.append((loft([(0, oval(b[0], b[1], 2.1, 2.1, n)), (a[2], oval(a[0], a[1], 2.3, 2.3, n))]), ('rund', 'stange', (a, b), q.random(), q.uniform(.9, 1.02))))
    return t


def tisch(x0, x1, y0, y1, hoch=85, fern=False, rand=38):
    n = 1 if fern else 3; t = []; b = (y1-y0)/n
    for i in range(n):
        q = random.Random(f't{i}'); e = 0 if fern else 1.6
        t += brett(x0+q.uniform(-e, e), x1+q.uniform(-e, e), y0+b*i+(.0 if fern else .55), y0+b*(i+1)-(.0 if fern else .55), hoch-3.6-(0 if fern else q.uniform(-.0, .25)), hoch, 0, fern)
    for x in (x0+rand, x1-rand): t += bock(x, y0+4, y1-4, hoch-3.5, fern)
    return t


def hocker(x0, x1, y0, y1, hoch, fern=False):
    """Niedriger Bock: zwei Bretter auf Querleisten, vier gespreizte Rundholzbeine, die innerhalb der Bretter stehen."""
    m = (y0+y1)/2
    t = brett(x0, x1, y0, y1, hoch-3.6, hoch, 0, True) if fern else brett(x0, x1, y0, m-.25, hoch-3.6, hoch)+brett(x0+.7, x1-.5, m+.25, y1, hoch-3.6, hoch)
    for x, s in ((x0+11, -1), (x1-11, 1)):
        t += brett(x-3.2, x+3.2, y0+2.5, y1-2.5, hoch-8, hoch-3.5, 1, fern)
        for y, u in ((y0+7, -1), (y1-7, 1)):
            a, b = (x, y, hoch-7), (x+s*8, y+u*5, 0); q = random.Random(f'h{a}'); n = 4 if fern else 7
            t.append((loft([(0, oval(b[0], b[1], 1.9, 1.9, n)), (a[2], oval(a[0], a[1], 2.1, 2.1, n))]), ('rund', 'stange', (a, b), q.random(), q.uniform(.9, 1.02))))
    return t


def balken(x0, x1, y, dick=10, fern=False):
    """Kantholz am Boden, längs X."""
    return brett(x0, x1, y-dick/2, y+dick/2, 0, dick, 0, fern, schief=.3)


def tritt(x0, x1, y0, y1, hoch=22, fern=False):
    m = (y0+y1)/2; t = brett(x0, x1, y0, m-.25, hoch-3.6, hoch, 0, fern)+brett(x0+.8, x1-.6, m+.25, y1, hoch-3.6, hoch, 0, fern)
    for x in (x0+13, x1-13): t += brett(x-4.5, x+4.5, y0+2, y1-2, 0, hoch-3.5, 1, fern)
    return t


# ---------------------------------------------------------------- Tuch
S_DACH = (0, .06, .14, .24, .35, .46, .57, .68, .79, .88, .95, 1)
S_KANTE = (.25, .6, 1)
S_BOGEN = (0, .05, .11, .18, .26, .34, .42, .5, .58, .66, .74, .82, .89, .95, 1)
S_GIEBEL = (0, .06, .15, .25, .35, .44, .5, .56, .65, .75, .85, .94, 1)


class Dach:
    """Tuchfläche: punkt(x, s) mit s = 0 (vordere Kante) bis 1 (hintere Kante) liefert (y, z) der Unterseite."""
    def __init__(d, form, breite, tiefe, streifen, vorn=242, hinten=202, stange=3, ruten=(-3/7, 3/7)):
        d.form, d.b, d.n = form, breite, streifen; d.v, d.h = vorn, hinten
        d.yp = tiefe/2-R-.2                         # Pfosten
        d.yq = d.yp-R-RQ-.1                         # Querholz innen am Pfosten
        d.xp = breite/2-12                          # Pfosten
        d.xs = d.xp-R-RS-.1                         # Seitenholz innen am Pfosten
        d.x1 = d.xs-RS                              # Tuchkante liegt am Seitenholz an
        d.y0, d.y1 = -d.yq, d.yq; d.S = S_GIEBEL if form == 'giebel' else S_BOGEN if form == 'bogen' else S_DACH
        if form == 'bogen':       # stange = Halbmesser der Pfosten, ruten = innere Ruten als Anteil der halben Breite, am besten auf einer Naht; die Ruten stehen innen an den Traufen, das Tuch reicht bis kurz vor die Stangen
            d.yq = d.yp-stange-RQ-.1; d.y0, d.y1 = -d.yq, d.yq; d.yb = d.yq-RQ-RB-.1; d.x1 = d.xp-4.4; d.xs = d.x1-2.6; d.ruten = (-d.xs, *[d.x1*q for q in ruten], d.xs)

    def falte(d, x, s): return sin(pi*s)*(1.3*sin(x*.071+1)+.9*sin(x*.163+s*3))

    def punkt(d, x, s):
        y = d.y0+(d.y1-d.y0)*s; bauch = sin(pi*s)
        if d.form == 'schraeg':
            k = max(0, min(1, (d.x1-abs(x))/45)); k = k*k*(3-2*k)      # am Rand hält das Seitenholz das Tuch straffer
            z = d.v+(d.h-d.v)*s-bauch*(5+k*(4+3.2*cos(2*pi*x/d.b*2.4)))+k*d.falte(x, s)
        elif d.form == 'giebel':
            k = max(0, min(1, (d.x1-abs(x))/45)); w = abs(sin(2*pi*s))      # zwischen Traufe und First hängt das Tuch leicht durch, am Sparren weniger
            z = d.v+d.h*(1-abs(2*s-1))-3.5*w*(.3+.7*k)+.6*k*w*d.falte(x, s)
        elif d.form == 'bogen':
            a = .07+(pi-.14)*s; i = max(0, min(len(d.ruten)-2, sum(x >= q for q in d.ruten)-1)); f = max(0, min(1, (x-d.ruten[i])/(d.ruten[i+1]-d.ruten[i])))
            return d.rute(a, RB+.55+4.5*(1-sin(a))**2-sin(pi*f)*sin(a)*(1.3+.3*d.falte(x, s)))      # zwischen den Ruten hängt das Tuch leicht durch
        else: raise ValueError(d.form)
        return y, z+RQ+.6

    def rute(d, a, ab=0.):
        """Mitte der gebogenen Rute beim Winkel a (0 vorn an der Traufe, pi hinten), ab = Abstand nach außen."""
        n = (-cos(a)/d.yb, sin(a)/d.h); l = math.hypot(*n); return -d.yb*cos(a)+n[0]/l*ab, d.v+d.h*sin(a)+n[1]/l*ab

    FERN = 1.25     # cm, an den Vieleckflächen gemessen

    def bogen(d, fern=False):
        """Ruten, unten innen an die Traufhölzer gebunden, und drei dünne Längshölzer darunter; mit den Traufen sind es fünf."""
        t = []; q = random.Random('bogen'); f = d.FERN if fern else 0      # die eckigen fernen Ruten rücken nach außen, bis sie Traufholz und Tuch berühren
        for x in (d.ruten[0], d.ruten[-1]) if fern else d.ruten:
            P = [(x, -d.yb-f, d.v-9)]+[(x, *d.rute(pi*i/(6 if fern else 14), f)) for i in range((6 if fern else 14)+1)]+[(x, d.yb+f, d.v-9)]
            t.append((bahn(oval(0, 0, RB, RB, 4 if fern else 7), P, ende=.95), ('rund', 'stange', ((x, 0, 0), (x, 0, 1)), q.random(), q.uniform(.92, 1.04), P)))
        if fern: return t
        for a in (pi/4, pi/2, pi*3/4):
            y, z = d.rute(a, -RB-RL-.05); t += querholz((-d.x1+.5, y, z), (d.x1-.5, y, z), RL); n = d.rute(a, 1); m = d.rute(a, 0); n = (n[0]-m[0], n[1]-m[1])
            for x in d.ruten:       # ein Seil schräg um Rute und Längsholz
                t.append(seil(SEIL*.7, 4, [(x+c*2.9*.7071, m[0]+n[0]*h+c*2.9*.7071*n[1], m[1]+n[1]*h-c*2.9*.7071*n[0]) for c, h in ((1, -.6), (.75, 1.6), (-.75, 1.6), (-1, -.6), (-1, -2.9), (-.6, -5.3), (.6, -5.3), (1, -2.9))], True, q.random(), 1))
        for x in d.ruten:
            for s in (-1, 1): t += bindung(x, s*d.yb, s*d.yq, d.v, RB, RQ)
        zf = d.v+d.h          # Seile über dem First: an den Ruten längs, dazwischen quer um das Längsholz
        for i in range(d.n+1):
            x = max(-d.xs, min(d.xs, -d.x1+2*d.x1*i/d.n)); g = [2*pi*k/12 for k in range(12)]
            for e in (-.45, .45):
                if min(abs(x-u) for u in d.ruten) < 1: t.append(seil(SEIL*1.2, 5, [(x+3.3*cos(w), e+.5*sin(w), zf+(4.1 if sin(w) > 0 else 2.6)*sin(w)) for w in g], True, q.random(), 1.05))
                else: h = zf-RB-RL-.05; t.append(seil(SEIL*1.1, 5, [(x+e+.5*cos(w), 2.6*cos(w), h+(d.punkt(x, .5)[1]+1.05-h if sin(w) > 0 else RL+.45)*sin(w)) for w in g], True, q.random(), 1.05))
        return t

    def kante(d, x, t):
        """Behang vorn, t = 0 oben bis 1 unten."""
        y, z = d.punkt(x, 0); w = sin(x*.115)+.6*sin(x*.27+2)
        return y-RQ-.9-t*(.3+.35*w), z-RQ-t*(16.5+.9*w)

    def linie(d, x, fern=False):
        """Mittellinie des Tuchs von der Behangkante über das Querholz nach hinten."""
        if d.form == 'giebel':       # ohne Behang: an beiden Traufen um das Querholz gelegt
            um = lambda y, z, v: [(y+v*(RQ+.1), z-RQ-3.6), (y+v*(RQ+.3), z-RQ-1.5), (y+v*RQ*.8, z-RQ*.35)]
            A, E = um(*d.punkt(x, 0), -1), um(*d.punkt(x, 1), 1)[::-1]
            return A[1:2]+[d.punkt(x, s) for s in (0, .25, .5, .75, 1)]+E[1:2] if fern else A+[d.punkt(x, s) for s in d.S]+E
        if d.form == 'bogen':       # vorn und hinten außen am Traufholz, das unten sichtbar bleibt
            um = lambda v: [(v*(d.yq+RQ+.2), d.v-.9), (v*(d.yq+RQ+.25), d.v+.5)]
            A, E = um(-1), um(1)[::-1]; return A[:1]+[d.punkt(x, s) for s in (0, .15, .32, .5, .68, .85, 1)]+E[-1:] if fern else A+[d.punkt(x, s) for s in d.S]+E
        if fern: return [d.kante(x, 1), d.kante(x, 0), d.punkt(x, 0)]+[d.punkt(x, s) for s in ((.33, .66) if d.form == 'schraeg' else (.25, .5, .75))]+[d.punkt(x, 1)]
        P = [d.kante(x, t) for t in S_KANTE[::-1]]; y, z = d.punkt(x, 0)
        P += [(y-RQ*.72, z-RQ*.3)]+[d.punkt(x, s) for s in S_DACH]
        y, z = d.punkt(x, 1); return P+[(y+RQ*.8, z-RQ*.35), (y+RQ+.3, z-RQ-1.5), (y+RQ+.1, z-RQ-3.6)]

    def seite(d, s, fern=False):
        """Seitenholz (s = -1 links, 1 rechts): folgt dem Saum, liegt auf beiden Querhölzern und ist dort und am Saum gebunden."""
        if d.form == 'giebel': return d.sparren(s, fern)
        q = random.Random(f'seite{s}'); x = s*d.xs; m = lambda t: (x, d.punkt(s*d.x1, t)[0], d.punkt(s*d.x1, t)[1]+RS-.6-(.9 if fern else 0))
        K = (0, .33, .66, 1) if fern else (0, .12, .25, .38, .5, .62, .75, .88, 1); P = [m(t) for t in K]
        a = tuple(P[0][k]+(P[0][k]-P[1][k])*9/math.dist(P[0], P[1]) for k in range(3)); b = tuple(P[-1][k]+(P[-1][k]-P[-2][k])*9/math.dist(P[-1], P[-2]) for k in range(3))
        t = [(bahn(oval(0, 0, RS, RS, 5 if fern else 8), [a]+P+[b], ende=.95), ('rund', 'stange', (a, b), q.random(), q.uniform(.92, 1.04)))]
        if fern: return t
        for i in (0, -1): t += bindung(x, P[i][2], P[i][2]-RS-RQ, P[i][1], RS, RQ, 'z')
        for i in range(1, 6):      # Schnüre vom Saum um das Seitenholz
            f = i/6; y, z = d.fest(s*(d.x1-1.6), f, d.punkt, S_DACH); u = d.xs-d.x1+1.6; c = m(f)[2]; r = RS+.75
            t.append(seil(SEIL*.8, 4, [(x-s*(u+.5), y+.4, z+1), (x-s*(u*.55), y+.2, c+r*.75), (x, y, c+r), (x+s*r*.75, y-.1, c+r*.7), (x+s*r, y, c), (x+s*r*.7, y, c-r*.7), (x, y, c-r), (x-s*(u*.6), y+.2, z-1.4), (x-s*(u+.5), y+.4, z-.8)], True, q.random(), 1))
        return t

    def sparren(d, s, fern=False):
        """Zwei Sparren am Giebel: liegen auf Traufe und First, dort und am Saum gebunden."""
        q = random.Random(f'seite{s}'); x = s*d.xs; L = d.y1; t = []; auf = RQ+RS-(.9 if fern else 0); m = lambda y: (x, y, d.v+d.h*(1-abs(y)/L)+auf); g = 9/math.hypot(1, d.h/L)
        for v in (-1, 1):
            Y = [L+g, 0] if fern else [L+g, L, L*.75, L*.5, L*.25, 0]; P = [m(v*y) for y in Y]; P[0] = (x, v*(L+g), d.v-d.h*g/L+auf)
            if not fern: P = P[:2]+[(p[0]+q.uniform(-.25, .25), p[1], p[2]+q.uniform(-.2, .2)) for p in P[2:-1]]+P[-1:]
            t.append((bahn(oval(0, 0, RS, RS, 5 if fern else 8), P, ende=.95), ('rund', 'stange', (P[0], P[-1]), q.random(), q.uniform(.92, 1.04))))
        if fern: return t
        for y in (-L, 0, L): z = m(y)[2]; t += bindung(x, z, z-RS-RQ, y, RS, RQ, 'z')
        for f in (.13, .26, .39, .61, .74, .87):
            y, z = d.fest(s*(d.x1-1.6), f, d.punkt, d.S); c = m(y)[2]; u = d.xs-d.x1+1.6; r = RS+.75
            t.append(seil(SEIL*.8, 4, [(x-s*(u+.5), y+.4, z+1), (x-s*(u*.55), y+.2, c+r*.75), (x, y, c+r), (x+s*r*.75, y-.1, c+r*.7), (x+s*r, y, c), (x+s*r*.7, y, c-r*.7), (x, y, c-r), (x-s*(u*.6), y+.2, z-1.4), (x-s*(u+.5), y+.4, z-.8)], True, q.random(), 1))
        return t

    def bahn(d, X, linie, dick=.45, aussen=0.):
        st = []
        for x in X:
            L = linie(x); N = []
            for i in range(len(L)):
                a, b = L[max(i-1, 0)], L[min(i+1, len(L)-1)]; l = math.dist(a, b) or 1; N.append((-(b[1]-a[1])/l, (b[0]-a[0])/l))
            o = [(p[0]+n[0]*(dick+aussen), p[1]+n[1]*(dick+aussen)) for p, n in zip(L, N)]; u = [(p[0]+n[0]*aussen*.3, p[1]+n[1]*aussen*.3) for p, n in zip(L, N)]
            st.append((x, [(-q, y) for y, q in o+u[::-1]]))      # um_x: (px, py) -> Y = py, Z = -px
        return um_x(loft(st))

    def fest(d, x, s, f, knoten):
        """Punkt auf dem gebauten (eckigen) Tuch: gerade zwischen den Tuchlinien, damit Aufgesetztes nicht eintaucht."""
        G = d.linien(); i = max(0, min(len(G)-2, sum(g <= x for g in G)-1)); k = max(0, min(len(knoten)-2, sum(g <= s for g in knoten)-1)); u = (x-G[i])/(G[i+1]-G[i]); w = (s-knoten[k])/(knoten[k+1]-knoten[k])
        E = [f(G[i+a], knoten[k+b]) for a in (0, 1) for b in (0, 1)]; g = [(1-u)*(1-w), (1-u)*w, u*(1-w), u*w]
        return tuple(sum(q*e[j] for q, e in zip(g, E)) for j in (0, 1))

    def linien(d):
        G = d.grenzen(); return [a+(b-a)*i/3 for a, b in zip(G, G[1:]) for i in range(3)]+[G[-1]]

    def grenzen(d): return [-d.x1+2*d.x1*i/d.n for i in range(d.n+1)]

    def tuch(d, fern=False):
        G = d.grenzen(); X = []
        for a, b in zip(G, G[1:]): X += [a] if fern else [a, a+(b-a)/3, a+(b-a)*2/3]
        X.append(G[-1])
        t = [(d.bahn(X, lambda x: d.linie(x, fern)), ('tuch', d.n, -d.x1, d.x1, 1))]
        if fern: return t
        if d.form == 'giebel':       # kräftige Seilringe an First und beiden Traufen
            q = random.Random('ringe')
            for i in range(1, 10):
                for s in (0, .5, 1):
                    x = -d.x1+2*d.x1*i/10+q.uniform(-4, 4); y, z = d.punkt(x, s); z -= RQ; r = RQ+1.35; n = q.uniform(-.9, .9)
                    if s == 0 and abs(x-130) < 7: x += 12      # Pfostenbindung
                    t.append(seil(SEIL*1.7, 5, [(x+n*cos(w), y+r*cos(w), z+r*sin(w)+(.25 if s == .5 else 0)) for w in [2*pi*k/9 for k in range(9)]], True, q.random(), 1.05))
            return t
        if d.form == 'bogen':       # Seilringe an beiden Traufen, an jeder Naht einer
            q = random.Random('ringe')
            for x in G[1:-1]:
                for s in (-1, 1): n = q.uniform(-.7, .7); t.append(seil(SEIL*1.6, 5, [(x+n*cos(w), s*(d.yq+.3)+(RQ+1.5)*cos(w), d.v+(RQ+1.4)*sin(w)) for w in [2*pi*k/9 for k in range(9)]], True, q.random(), 1.05))
            return t
        for x in [-d.x1+5+(2*d.x1-10)*i/6 for i in range(1, 6)]:      # Schnüre, die das Tuch am Querholz halten; an den Ecken hält das Seitenholz
            for s in (0, 1):
                y, z = d.punkt(x, s); z -= RQ; r = RQ+.85
                t.append(seil(SEIL*.8, 4, [(x+.5*cos(w), y+r*cos(w), z+r*sin(w)) for w in [2*pi*k/9 for k in range(9)]], True, .1, 1))
        return t

    def flicken(d, x, s0, s1, breit, ton, behang=False):
        """Aufgesetzter Flicken mit Überwendlingsstichen. ton: Helligkeit des Leinens, 'A'/'B' wie der Streifen oder eine Farbe (aus der Vorlage, dem Streifen angenähert)."""
        q = random.Random(f'f{x}'); K = S_KANTE if behang else d.S; roh = d.kante if behang else d.punkt; f = lambda x, s: d.fest(x, s, roh, K)
        X = sorted({x-breit/2, x+breit/2, *[g for g in d.linien() if abs(g-x) < breit/2-1]})
        S = sorted({s0, s1, *[k for k in K if s0+.01 < k < s1-.01]}); S = S[::-1] if behang else S
        t = [(d.bahn(X, lambda u: [f(u, s) for s in S], .5, .45), ('tuch', 0, x-60, x+60, ton), 'auf')]
        def pt(u, s, h):
            a, b = f(u, s-.01), f(u, s+.01); l = math.dist(a, b); g = -1 if behang else 1; n = (-(b[1]-a[1])/l*g, (b[0]-a[0])/l*g); y, z = f(u, s); return (u, y+n[0]*h, z+n[1]*h)
        lang = math.dist(f(x, s0), f(x, s1)); e = 1.1/lang*(s1-s0)
        st = [((u, s, 0, k)) for s, k in ((s0, -1), (s1, 1)) for u in [x-breit/2+breit*(i+.5)/7 for i in range(7)]]+[((u, s, k, 0)) for u, k in ((x-breit/2, -1), (x+breit/2, 1)) for s in [s0+(s1-s0)*(i+.5)/5 for i in range(5)]]
        for u, s, kx, ks in st:
            a = pt(u-kx*1.2+q.uniform(-.3, .3), s-ks*e, .85); b = pt(u+kx*1.1+q.uniform(-.3, .3), s+ks*e, .4)
            m = tuple((i+j)/2 for i, j in zip(a, b)); n = pt(u, s, 1.35); t.append(seil(.2, 3, [a, n, b], False, .3, .8)+('auf',))
        return t


def plane(x0, x1, y0, y1, hoch=85, fern=False, haengt=35, flicken=True, ecke=5, luft=(1.6, 1.2), schnur=.75):
    """Plane über dem leeren Tisch, 35 cm Überhang, mit Schnur gebunden. Über Böcken kürzer und ohne Flicken.
    ecke = Eckradius, luft = Abstand des Tuchs von den Brettern quer und tief; beide so wählen, dass keine Brettecke durchkommt."""
    b, h = (x1-x0)/2+luft[0], (y1-y0)/2+luft[1]; mx, my = (x0+x1)/2, (y0+y1)/2; n = 12 if fern else 72; c = ecke
    def rand(w, aus, wel):
        U = []
        ecken = [(b-c, h-c, 0), (-b+c, h-c, 1), (-b+c, -h+c, 2), (b-c, -h+c, 3)]; per = []
        k = 1 if fern else 4
        for ex, ey, q in ecken: per += [(ex, ey, pi/2*(q+i/k)) for i in range(k+1)]
        P = [(ex, ey, cos(a), sin(a)) for ex, ey, a in per]; aussen = []
        for i, p in enumerate(P):
            q = P[(i+1) % len(P)]; aussen.append(p)
            d = math.dist(p[:2], q[:2]); g = 0 if fern else int(d//13)
            for j in range(1, g): f = j/g; aussen.append((p[0]+(q[0]-p[0])*f, p[1]+(q[1]-p[1])*f, p[2], p[3]))
        s = 0
        for i, (ex, ey, nx, ny) in enumerate(aussen):
            f = sin(i*1.15)+.7*sin(i*.53+1); r = max(.25, c+aus+wel*f)
            U.append((mx+ex+nx*r, my+ey+ny*r))
        return U
    H = [(hoch-haengt, 1.6, 1.0), (hoch+.7, 0, 0)] if fern else [(hoch-haengt, 2.2, 1.7), *([(hoch-24, 1.6, 1.25)] if haengt > 24 else []), (hoch-14, .6, .6), (hoch-9, .05, .12), (hoch-4, .3, .2), (hoch-.4, 0, 0), (hoch+.55, -.9, 0), (hoch+.75, -3.4, 0)]
    t = [(loft([(z, rand(z, a, w)) for z, a, w in H]), ('tuch', 0, x0-20, x1+20, 'plane'))]
    if fern: return t
    # Flicken vorn, liegt auf den gebauten Falten auf
    ringe = [(z, rand(z, q, w)) for z, q, w in H]
    def vorn(x, z):
        def y_an(U):
            for (ax, ay), (bx, by) in zip(U, U[1:]+U[:1]):
                if ay < my and by < my and min(ax, bx) <= x <= max(ax, bx) and ax != bx: return ay+(by-ay)*(x-ax)/(bx-ax)
        for (za, A), (zb, B) in zip(ringe, ringe[1:]):
            if za <= z <= zb: return y_an(A)+(y_an(B)-y_an(A))*(z-za)/(zb-za)
    if flicken:
      fx, fb, fz0, fz1 = x1-88, 13, hoch-32, hoch-14; Z = [fz0, hoch-28, hoch-24, hoch-19, fz1]
      X = sorted({fx-fb, fx+fb, *[u for u, w in ringe[0][1] if w < my and abs(u-fx) < fb-1], *[u for u, w in ringe[1][1] if w < my and abs(u-fx) < fb-1]})
      t.append((um_x(loft([(x, [(-z, vorn(x, z)-.5) for z in Z]+[(-z, vorn(x, z)+.1) for z in Z[::-1]]) for x in X])), ('tuch', 0, x0, x1, .8), 'auf'))
      for x, z, ex, ez in [(fx-fb+2*fb*(i+.5)/7, z, 0, k) for i in range(7) for z, k in ((fz0, -1), (fz1, 1))]+[(x, fz0+(fz1-fz0)*(i+.5)/5, k, 0) for i in range(5) for x, k in ((fx-fb, -1), (fx+fb, 1))]:
          t.append(seil(.2, 3, [(x-ex*1.2, vorn(x-ex*1.2, z-ez*1.2)-.45, z-ez*1.2), (x, vorn(x, z)-.8, z), (x+ex*1.1, vorn(x+ex*1.1, z+ez*1.1)+.02, z+ez*1.1)], False, .3, .8)+('auf',))
    S = rand(0, schnur, .1); z = hoch-9
    t.append(seil(SEIL, 5, [(x, y, z+.4*sin(i*.7)) for i, (x, y) in enumerate(S)], True, .2, 1))
    kx = x1-(32 if flicken else 14); ky = y0-(2.4 if schnur > .6 else 2.2)
    for s in (-1, 1):          # Knoten mit zwei Enden
        t.append(seil(SEIL, 5, [(kx, ky-.5, z+.2), (kx+s*1.6, ky-1, z+2), (kx+s*3.4, ky-.7, z+1), (kx+s*2.8, ky-1, z-1.3), (kx+s*1.1, ky-.8, z-1.1)], False, .5, 1))
        t.append(seil(SEIL, 5, [(kx, ky-.4, z), (kx+s*1.1, ky-1, z-3), (kx+s*1.8, ky-.9, z-8-s)], False, .7, 1))
    return t


# ---------------------------------------------------------------- Aufhänger an der Warenstange
def schlaufe(x, y, z, unten, eng=.9):
    """Seil über der Stange (Mitte y, z), unten eine Schlaufe; unten = Höhe der Auflage."""
    r = 2.2+SEIL; P = [(x, y+r*cos(w), z+r*sin(w)) for w in [pi*k/5 for k in range(6)]]
    k = z-r-2.2; e = eng+SEIL
    Q = [(x, y-.55, k+.6), (x, y-.55, k-.6), (x, y-e, max(unten+e, k-3))]+[(x, y+e*cos(w), unten+e*.55+(e*sin(w))) for w in (pi*1.25, pi*1.5, pi*1.75)]+[(x, y+e, max(unten+e, k-3)), (x, y+.55, k-.6), (x, y+.55, k+.6)]
    q = random.Random(f's{x}'); t = [seil(SEIL*.85, 4, P+Q, True, q.random(), 1)]
    for i in (0, 1): t.append(seil(SEIL*.8, 4, [(x+.75*cos(w), y+1.15*sin(w), k-.45+i*.9) for w in [2*pi*j/7 for j in range(7)]], True, .4, .95))
    return t


def strang_fern(x, y, z, unten):
    """Aufhänger der Fernstufe: ein Strang von der Warenstange bis in die Auflage der Ware."""
    return [(bahn(kreis(.55, 3), [(x, y, z), (x, y, unten-.6)]), ('seil', [(x, y, z), (x, y, unten-.6)], False, .2, 1))]


def wickel_fern(x, y0, y1, z):
    """Bindung der Fernstufe: ein Block aus Seil um Pfosten und Warenstange."""
    return [(an(f'box(9.6,{abs(y1-y0):.3f},6.4)', x, (y0+y1)/2, z), ('seil', [(x, (y0+y1)/2, z-3.2), (x, (y0+y1)/2, z+3.2)], False, .3, 1))]


def kragenschlaufe(x, y, z, unten, rx, ry):
    """Zwei Stränge vor und hinter dem Hammerkopf, unten ein Ring um den Stiel."""
    r = 2.2+SEIL; P = [(x, y+r*cos(w), z+r*sin(w)) for w in [pi*k/5 for k in range(6)]]; e = ry+SEIL
    t = [seil(SEIL*.85, 4, [(x+.4, y+e, unten), (x, y+e+.35, unten+4)]+P+[(x, y-e-.35, unten+4), (x-.4, y-e, unten)], False, .2, 1)]
    t.append(seil(SEIL*.85, 4, [(x+(rx+SEIL*.8)*cos(w), y+e*sin(w), unten) for w in [2*pi*j/10 for j in range(10)]], True, .6, 1))
    return t


# ---------------------------------------------------------------- Stände
WX = -110.5       # Warenstange (Y), 202 hoch
HX = (-174, -87, 0, 87)      # vier Werkzeuge in gleichem Abstand über die ganze Warenstange; der Verkäufer steht in der Lücke bei 50
HAKEN = [('Schmiedezange', HX[0], 'zange'), ('Schmiedehammer', HX[1], 'hammer'), ('Loeffelbohrer', HX[2], 'bohrer'), ('Schmiedezange', HX[3], 'zange')]


def eckbindung(x, y, z, rq, innen):
    """Seil um Pfosten und ein Querholz, das längs Y innen (Richtung innen = +1 oder -1) am Pfosten liegt."""
    d = R+rq+.1; return bindung(x+innen*d/2, y-innen*d/2, y+innen*d/2, z, R, rq, 'y')


def schmied():
    """Schmiedewaren: Rot und Weiß, schräges Dach, 4,6 x 2,4 m."""
    d = Dach('schraeg', 460, 240, 11); T = (-206, 114, -105, -35); S = (-152, -32, -27, 5); X = d.xp; xm = 129
    K = {}
    for fern in (False, True):
        e = '_Fern' if fern else ''; g = []; kn = 1.55 if fern else 1.22      # so weit biegt sich die Mittelstange nach vorn, bis sie am Behang nur anliegt
        for x in (-X, xm, X): g += pfosten(x, -d.yp+1.1*fern, d.v+9, fern, knick=(206, 224, -kn-1.1*fern) if x == xm else None)      # fern rücken die eckigen Stangen an die Hölzer, die Mittelstange biegt sich um den Behang
        if fern:      # ein schräges Holz hinter dem Behang hält die Mittelstange am Traufholz
            P = [(xm, -d.yq-4.2, 208), (xm, -d.yq+.5, d.v-2.4)]; g.append((bahn(kreis(1.1, 4), P), ('rund', 'stange', tuple(P), .3, 1)))
        for x in (-X, X): g += pfosten(x, d.yp-1.1*fern, d.h+9, fern)
        rq, zq = (RQ+.5, -.7) if fern else (RQ, 0)      # fern fünfeckig: etwas dicker, dafür tiefer, damit es nicht durchs Tuch sticht
        for y, h in ((-d.yq, d.v+zq), (d.yq, d.h+zq)): g += querholz((-d.b/2+1, y, h), (d.b/2-1, y, h), rq, fern)
        g += d.seite(-1, fern)+d.seite(1, fern)
        g += querholz((-X-6, WX, 202), (xm+6, WX, 202), 2.2, fern)
        if fern:
            for x in (-X, xm): g += wickel_fern(x, -d.yp-3.3, WX+3, 202)
            for n, x, a in HAKEN:
                for dx in ((-3.2, 3.2) if a == 'bohrer' else (0,)): g += strang_fern(x+dx, WX, 202, dict(zange=184, hammer=187, bohrer=188)[a])
        else:
            for x in (-X, xm, X): g += bindung(x, -d.yp-kn*(x == xm), -d.yq, d.v)
            for x in (-X, X): g += bindung(x, d.yp, d.yq, d.h)
            for x in (-X, xm): g += bindung(x, -d.yp, WX-(.9 if x == xm else .4), 202, R, 2.2)      # enger, damit das Seil auch an der Warenstange liegt
            for n, x, a in HAKEN:
                if a == 'zange': g += schlaufe(x, WX, 202, 184, .8)
                if a == 'hammer': g += kragenschlaufe(x, WX, 202, 187, 1.35, 1.65)
                if a == 'bohrer': g += schlaufe(x-3.2, WX, 202, 188, 1.75)+schlaufe(x+3.2, WX, 202, 188, 1.75)
            g += d.flicken(-114, .71, .85, 33, .7)+d.flicken(76, .66, .75, 19, 'A')+d.flicken(15, .22, .9, 21, .7, True)      # Lage nach der Vorderansicht
        g += d.tuch(fern)
        K['Gestell'+e] = g
        K['Tisch'+e] = tisch(*T, fern=fern)
        K['Tritt'+e] = tritt(*S, fern=fern)
        K['Plane'+e] = plane(*T, fern=fern, ecke=3 if fern else 5, luft=(2.8, 2.3))
    return dict(knoten=K, punkte=PUNKTE, dach=d, auslage=AUSLAGE, lager=LAGER_SCHMIED, gehaengt=GEHAENGT)


def holz():
    """Holzwaren: Grün und Weiß, Giebeldach mit First längs, 4,8 x 2,4 m."""
    d = Dach('giebel', 480, 240, 11, 227, 51); T = (-102, 118, -105, -35); X = d.xp; xm = 130; xq = X-R-RQ-.1; K = {}
    for fern in (False, True):
        e = '_Fern' if fern else ''; g = []; rq, zq = (RQ+.5, -.7) if fern else (RQ, 0); kn = .47 if fern else .05
        for x in (-X, xm, X): g += pfosten(x-1.3*fern*(x/X if x != xm else 0), -d.yp+1.1*fern, d.v+9, fern, knick=(205, 222, -kn-1.1*fern) if x == xm else None)      # fern rücken die eckigen Stangen an die Hölzer, die Mittelstange biegt sich um den Saum
        if fern: g += brett(xm-2.4, xm+2.4, -d.yp-kn+1, -d.yq+1, d.v-4.2, d.v-1.3, 1, True)      # hält die Mittelstange am Traufholz
        for x in (-X, X): g += pfosten(x-1.3*fern*(x/X), d.yp-1.1*fern, d.v+9, fern)
        for y, h in ((-d.yq, d.v+zq), (d.yq, d.v+zq), (0, d.v+d.h+zq)): g += querholz((-d.b/2+1, y, h), (d.b/2-1, y, h), rq, fern)
        zb = d.v-2*RQ-.2          # Querbalken an den Giebelseiten, unter den Traufhölzern
        for s in (-1, 1): g += querholz((s*xq, -d.yp-7, zb), (s*xq, d.yp+7, zb), RQ, fern)
        g += d.seite(-1, fern)+d.seite(1, fern)+querholz((-X-6, WX, H_HOLZ), (xm+6, WX, H_HOLZ), 2.2, fern)
        if fern:
            for x in (-X, xm): g += wickel_fern(x, -d.yp-3.3, WX+3, H_HOLZ)
            for q in HAENGT_HOLZ: g += strang_fern(q[3], WX, H_HOLZ, q[4])
        else:
            for x in (-X, xm, X): g += bindung(x, -d.yp-kn*(x == xm), -d.yq, d.v)
            for x in (-X, X): g += bindung(x, d.yp, d.yq, d.v)
            for s in (-1, 1):
                for y in (-d.yp, d.yp): g += eckbindung(s*X, y, zb-1.2, RQ, -s)
            for x in (-X, xm): g += bindung(x, -d.yp, WX-(.9 if x == xm else .4), H_HOLZ, R, 2.2)      # enger, damit das Seil auch an der Warenstange liegt
            for q in HAENGT_HOLZ: g += schlaufe(q[3], WX, H_HOLZ, q[4], .8)
            g += d.flicken(-118, .23, .35, 33, .7)+d.flicken(150, .20, .28, 25, .7)      # Lage nach der Vorderansicht
        g += d.tuch(fern)
        K['Gestell'+e] = g; K['Tisch'+e] = tisch(*T, fern=fern, rand=24); K['Tritt'+e] = tritt(-100, 20, -2, 30, fern=fern); K['Plane'+e] = plane(*T, fern=fern, ecke=3 if fern else 5, luft=(2.8, 2.3), schnur=.55)
    return dict(knoten=K, punkte=PUNKTE_HOLZ, dach=d, auslage=AUSLAGE_HOLZ, lager=LAGER_HOLZ, gehaengt=HAENGT_HOLZ)


def stein():
    """Steinwaren: Blau und Weiß, schräges Dach, 3,8 x 2,6 m. Kein Tisch: zwei niedrige Böcke und eine Bohle zum Anlehnen. Säule, Grabmal, Taufbecken und Mühlstein gibt es nur auf Bestellung."""
    d = Dach('schraeg', 380, 243.4, 9, 242, 210); X = d.xp; K = {}; B1, B2 = (48, 113, -102, -70, 45), (114, 172, -10, 35, 50)
    for fern in (False, True):
        e = '_Fern' if fern else ''; g = []; rq, zq = (RQ+.5, -.45) if fern else (RQ, 0)
        for x in (-X, X): g += pfosten(x, -d.yp+1.1*fern, d.v+9, fern)+pfosten(x, d.yp-1.1*fern, d.h+9, fern)      # fern rücken die eckigen Stangen an die Hölzer
        for y, h in ((-d.yq, d.v+zq), (d.yq, d.h+zq)): g += querholz((-d.b/2+1, y, h), (d.b/2-1, y, h), rq, fern)
        g += d.seite(-1, fern)+d.seite(1, fern)
        if not fern:
            for x in (-X, X): g += bindung(x, -d.yp, -d.yq, d.v)+bindung(x, d.yp, d.yq, d.h)
            g += d.flicken(-113, .30, .46, 27, .7)+d.flicken(38, .66, .75, 21, .7)      # Lage nach der Vorderansicht
        g += d.tuch(fern); K['Gestell'+e] = g; t = []
        for b in (B1, B2): t += hocker(*b, fern=fern)
        t += brett(118, 172, -55, -50.5, 0, 45, 0, fern)      # Bohle hochkant, dahinter zwei Pflöcke
        for x in (127, 163): t.append((loft([(0, oval(x, -47.8, 2.6, 2.6, 4 if fern else 8)), (52, oval(x, -47.9, 2.4, 2.4, 4 if fern else 8))]), ('rund', 'stange', ((x, -47.8, 0), (x, -47.8, 52)), x/50, .95)))
        K['Tisch'+e] = t; K['Plane'+e] = [x for b in (B1, B2) for x in plane(*b, fern=fern, haengt=20, flicken=False, ecke=2, luft=(2.4, 2.2))]
    return dict(knoten=K, punkte=PUNKTE_STEIN, dach=d, auslage=AUSLAGE_STEIN, lager=LAGER_STEIN, gehaengt=[])


def arznei():
    """Arzneien: Gelb und Weiß, Bogendach, 3,0 x 1,9 m. Ausgang rechts neben dem Tisch."""
    d = Dach('bogen', 300, 173.4, 7, 217, 50); T = (-120, 50, -81, -11); X = d.xp; K = {}
    for fern in (False, True):
        e = '_Fern' if fern else ''; g = []; rq = RQ+.4 if fern else RQ
        for x in (-X, X):
            for s in (-1, 1): g += pfosten(x, s*(d.yp-1.1*fern), d.v+7, fern, 3)      # fern näher heran, damit die eckigen Hölzer sich berühren
        for y in (-d.yq, d.yq): g += querholz((-d.b/2+1, y, d.v), (d.b/2-1, y, d.v), rq, fern)
        g += d.bogen(fern)
        if not fern:
            for x in (-X, X):
                for s in (-1, 1): g += bindung(x, s*d.yp, s*d.yq, d.v, 3, RQ)
            g += d.flicken(-113, .27, .38, 24, .5)+d.flicken(112, .19, .30, 19, .5)      # Lage nach der Vorderansicht
        g += d.tuch(fern); K['Gestell'+e] = g
        K['Tisch'+e] = tisch(*T, fern=fern, rand=24); K['Tritt'+e] = tritt(-120, -10, 2, 34, fern=fern); K['Plane'+e] = plane(*T, fern=fern, ecke=2, luft=(2.8, 2.3))
    return dict(knoten=K, punkte=PUNKTE_ARZNEI, dach=d, auslage=AUSLAGE_ARZNEI, lager=LAGER_ARZNEI, gehaengt=[])


def kirche():
    """Kirchenbedarf: Dunkelblau und Gelb, Giebeldach mit First längs, 3,2 x 2,0 m. Ausgang rechts neben dem Tisch."""
    d = Dach('giebel', 320, 200, 7, 230, 48); T = (-130, 55, -85, -15); X = d.xp; xq = X-R-RQ-.1; K = {}
    for fern in (False, True):
        e = '_Fern' if fern else ''; g = []; rq, zq = (RQ+.5, -.7) if fern else (RQ, 0)
        for x in (-X, X):
            for s in (-1, 1): g += pfosten(x-1.3*fern*(x/X), s*(d.yp-1.1*fern), d.v+9, fern)      # fern rücken die eckigen Stangen an die Hölzer
        for y, h in ((-d.yq, d.v+zq), (d.yq, d.v+zq), (0, d.v+d.h+zq)): g += querholz((-d.b/2+1, y, h), (d.b/2-1, y, h), rq, fern)
        zb = d.v-2*RQ-.2          # Querbalken an den Giebelseiten, unter den Traufhölzern
        for s in (-1, 1): g += querholz((s*xq, -d.yp-7, zb), (s*xq, d.yp+7, zb), RQ, fern)
        g += d.seite(-1, fern)+d.seite(1, fern)
        if not fern:
            for x in (-X, X):
                for s in (-1, 1): g += bindung(x, s*d.yp, s*d.yq, d.v)
            for s in (-1, 1):
                for y in (-d.yp, d.yp): g += eckbindung(s*X, y, zb-1.2, RQ, -s)
            g += d.flicken(-104, .20, .31, 30, (92, 84, 82))+d.flicken(-14, .13, .20, 20, (74, 76, 88))+d.flicken(98, .20, .29, 34, (184, 144, 92))      # Lage nach der Vorderansicht
        g += d.tuch(fern)
        K['Gestell'+e] = g; K['Tisch'+e] = tisch(*T, fern=fern, rand=24); K['Tritt'+e] = tritt(-125, -15, 18, 50, fern=fern); K['Plane'+e] = plane(*T, fern=fern, ecke=3 if fern else 4, luft=(2.4, 2.0), schnur=.55)
    return dict(knoten=K, punkte=PUNKTE_KIRCHE, dach=d, auslage=AUSLAGE_KIRCHE, lager=LAGER_KIRCHE, gehaengt=[])


def duft():
    """Duftwaren: Violett und Altrosa, Bogendach, 2,8 x 1,9 m. Ausgang rechts neben dem Tisch."""
    d = Dach('bogen', 280, 173.4, 7, 215, 50, R); T = (-112, 45, -81, -11); X = d.xp; K = {}
    for fern in (False, True):
        e = '_Fern' if fern else ''; g = []; rq = RQ+.4 if fern else RQ
        for x in (-X, X):
            for s in (-1, 1): g += pfosten(x, s*(d.yp-1.1*fern), d.v+7, fern)+([] if fern else bindung(x, s*d.yp, s*d.yq, d.v, R, RQ))
        for y in (-d.yq, d.yq): g += querholz((-d.b/2+1, y, d.v), (d.b/2-1, y, d.v), rq, fern)
        g += d.bogen(fern)
        if not fern: g += d.flicken(-103, .25, .35, 23, (128, 93, 88))+d.flicken(4, .2, .29, 16, (159, 114, 90))+d.flicken(104, .07, .17, 20, (114, 80, 78))      # Lage nach der Vorderansicht
        g += d.tuch(fern); K['Gestell'+e] = g
        K['Tisch'+e] = tisch(*T, fern=fern, rand=24); K['Tritt'+e] = tritt(-115, -10, 2, 34, fern=fern); K['Plane'+e] = plane(*T, fern=fern, ecke=2, luft=(2.8, 2.3))
    return dict(knoten=K, punkte=PUNKTE_DUFT, dach=d, auslage=AUSLAGE_DUFT, lager=LAGER_DUFT, gehaengt=[])


def speis():
    """Speis und Trank: Gelb und Rot, Bogendach, 4,8 x 2,4 m, sechs Stangen. Ausgang rechts neben dem Tisch."""
    d = Dach('bogen', 480, 223.4, 11, 220, 65, R, (-5/11, 0, 5/11)); T = (-210, 135, -98, -28); X = d.xp; K = {}      # Tisch hinter der vorderen Mittelstange
    for fern in (False, True):
        e = '_Fern' if fern else ''; g = []; rq = RQ+.4 if fern else RQ
        for x in (-X, 7.2, X):       # die Mittelstange steht neben der mittleren Rute und außen vor dem Tuchsaum, das Seil hält sie am Traufholz
            yp = d.yp+1.4 if x == 7.2 else d.yp-1.1*fern
            for s in (-1, 1): g += pfosten(x, s*yp, d.v+7, fern)+([] if fern else bindung(x, s*yp, s*d.yq, d.v, R, RQ))
            if fern and x == 7.2:      # ein Klotz unter dem Saum ersetzt fern das Seil
                for s in (-1, 1): g += brett(x-2.4, x+2.4, *sorted((s*(d.yq-1), s*(yp-1))), d.v-4.2, d.v-1.3, 1, True)
        for y in (-d.yq, d.yq): g += querholz((-d.b/2+1, y, d.v), (d.b/2-1, y, d.v), rq, fern)
        g += d.bogen(fern)
        if not fern: g += d.flicken(-142, .25, .34, 27, .5)+d.flicken(41, .36, .425, 15, 'B')+d.flicken(118, .055, .14, 24, .5)      # Lage nach der Vorderansicht
        g += d.tuch(fern); K['Gestell'+e] = g
        K['Tisch'+e] = tisch(*T, fern=fern, rand=24)+hocker(*FASSBOCK, fern=fern); K['Tritt'+e] = tritt(-120, 0, -15, 17, fern=fern); K['Plane'+e] = plane(*T, fern=fern, ecke=2, luft=(2.8, 2.3))
    return dict(knoten=K, punkte=PUNKTE_SPEIS, dach=d, auslage=AUSLAGE_SPEIS, lager=LAGER_SPEIS, gehaengt=[])


def rohstoff():
    """Rohstoffe: Braun und Natur, Giebeldach mit First längs, 5,2 x 2,4 m, sechs Stangen. Links Holz und Kornsäcke am Boden, Stein und Eisen auf dem Karren, Ausgang rechts neben dem Tisch."""
    d = Dach('giebel', 520, 240, 11, 230, 60); T = (-42, 145, -85, -15); X = d.xp; xq = X-R-RQ-.1; M = -55; K = {}
    for fern in (False, True):
        e = '_Fern' if fern else ''; g = []; rq, zq = (RQ+.5, -.7) if fern else (RQ, 0)
        for x in (-X, M, X):       # die Mittelstangen stehen außen vor dem Tuchsaum, das Seil hält sie am Traufholz
            yp = d.yp+1.4 if x == M else d.yp-1.1*fern
            for s in (-1, 1): g += pfosten(x-1.3*fern*(x/X)*(x != M), s*yp, d.v+9, fern)
            if fern and x == M:      # ein Klotz unter dem Saum ersetzt fern das Seil
                for s in (-1, 1): g += brett(x-2.4, x+2.4, *sorted((s*(d.yq-1), s*(yp-1))), d.v-4.2, d.v-1.3, 1, True)
        for y, h in ((-d.yq, d.v+zq), (d.yq, d.v+zq), (0, d.v+d.h+zq)): g += querholz((-d.b/2+1, y, h), (d.b/2-1, y, h), rq, fern)
        zb = d.v-2*RQ-.2          # Querbalken an den Giebelseiten, unter den Traufhölzern
        for s in (-1, 1): g += querholz((s*xq, -d.yp-7, zb), (s*xq, d.yp+7, zb), RQ, fern)
        g += d.seite(-1, fern)+d.seite(1, fern)
        if not fern:
            for x in (-X, M, X):
                for s in (-1, 1): g += bindung(x, s*(d.yp+1.4*(x == M)), s*d.yq, d.v)
            for s in (-1, 1):
                for y in (-d.yp, d.yp): g += eckbindung(s*X, y, zb-1.2, RQ, -s)
            g += d.flicken(-209, .10, .19, 27, (124, 90, 66))+d.flicken(87, .36, .435, 17, (164, 134, 104))+d.flicken(134, .19, .30, 33, (126, 92, 68))      # Lage nach der Vorderansicht
        g += d.tuch(fern)
        for y in (-94, -62): g += balken(-240, -165, y, 8, fern)      # Lagerhölzer für das Holz, bleiben ausverkauft liegen
        K['Gestell'+e] = g; K['Tisch'+e] = tisch(*T, fern=fern, rand=24); K['Tritt'+e] = tritt(-40, 70, 20, 52, fern=fern); K['Plane'+e] = plane(*T, fern=fern, ecke=3 if fern else 4, luft=(2.4, 2.0), schnur=.55)
    return dict(knoten=K, punkte=PUNKTE_ROHSTOFF, dach=d, auslage=AUSLAGE_ROHSTOFF, lager=LAGER_ROHSTOFF, gehaengt=[])


# Lager: Platz, Knoten, Knoten bei ausverkauft ('' = weg), (x, y, z der Unterkante), Drehung um Z, dazu maß (Verkleinerung) und ware (gilt nur für diese Waren).
# Alle Stände nutzen dieselbe Datei. Kisten, Fässer und Karren sind Kulisse, nicht anklickbar.
_l = 'requisiten/lagerwaren/lager'
FERN = {'innen/props/beschlag': 'Beschlag_Fern', 'innen/props/holzzapfen': 'Holzzapfen_Fern', 'innen/eisenbuendel_a': 'Eisenbuendel_Fern'}      # diese Modelle haben selbst keine Fernform, sie liegt in der Lagerdatei
def vorrat(platz, knoten, leer, ort, dreh=0, datei=_l, **z): return (platz, datei, knoten, leer, ort, dreh, z)
SICHT_LAGER = dict(Kiste=45, Truhe=60, Fass_Zu=60, Fass_Offen=50, Fass_Liegend=60, Sack_Zu=60, Sack_Gerste=45, Sack_Roggen=45, Korb=35, Kassette=26, Karren=80, Karrenstroh=70, Karrenbretter=60, Karrenplane=60, Schatulle_Gold=26, Schatulle_Silber=26, Kessel=55)
LADE = 44.4      # Höhe der Ladefläche des kleinen Karrens
KARREN = dict(holz=(60, 178, 0), stein=(-46, 178, 180), speis=(60, 170, 0), rohstoff=(60, 178, 0), schmied=(-50, 178, 0), kirche=(-80, 158, 0))      # Mitte des Kastens und Drehung. Das Netz ist 2,41 x 1,09 m groß und reicht von -71 bis +170 cm zu den Holmen hin; die Radnabe ragt bei Speis 4, bei Stein 6 cm ins Standrechteck, ohne ein Teil zu berühren
def auf_karren(stand, x, y=0):
    """Platz auf der Ladefläche: x längs, zu den Holmen hin."""
    a, b, w = KARREN[stand]; s = -1 if w == 180 else 1; return a+s*x, b+s*y


# Ware auf dem Tisch: Platz, Datei, Knoten, (x, y), Drehung in Grad; die Höhe rechnet bau.py aus der Ware.
# Gleiche Stücke nutzen dasselbe Netz (gleiche Datei, gleicher Knoten): beim Einbau zusammen zeichnen.
_w = 'requisiten/schmiedewaren/'
FO = (-170, 56)      # offenes Fass des Schmieds hinter dem Tisch
GOLD, SILBER, STOFF = (94, -74), (60, -76), 2.7      # Schatullen der Ketten auf dem Tisch, Höhe des Stoffs über dem Tisch
AUSLAGE = [
    *[(f'Beschlag_{i+1}', 'innen/props/beschlag', ['beschlag'], (x, y), (0, 0, r)) for i, (x, y, r) in enumerate([(-184.5, -96.2, 3), (-187, -83, -2.5), (-184, -70.6, 1.5), (-186.5, -57.8, -4), (-185, -44.6, 2)])],
    *[(f'Hammer_{i+1}', _w+'schmiedehammer', ['Schmiedehammer'], (x, y), (90, 0, r)) for i, (x, y, r) in enumerate([(-138, -93, -96), (-135.5, -77.5, -101), (-139, -60.5, -92)])],
    ('Zange', _w+'schmiedezange', ['Schmiedezange'], (-152, -44.5), (90, 0, 87)),
    ('Prunkschwert', _w+'prunkschwert', ['Prunkschwert'], (-102, -55), (90, 0, 91.5)),
    ('Dolch_1', _w+'dolch', ['Dolch'], (-102, -80), (90, 0, 88)), ('Dolchscheide_1', _w+'dolch', ['Dolchscheide'], (-60, -78.5), (90, 0, 91)),
    ('Dolch_2', _w+'dolch', ['Dolch'], (-94, -95), (90, 0, 94)), ('Dolchscheide_2', _w+'dolch', ['Dolchscheide'], (-54, -92.5), (90, 0, 86)),
    ('Silberringe', _w+'silberringe', ['Ringkaestchen', 'Ringkaestchen_Deckel'], (36, -78), (0, 0, 6)),
    ('Loeffelbohrer', _w+'loeffelbohrer', ['Loeffelbohrer'], (-15, -86), (90, 0, -94)),
    ('Silberkette', _w+'silberkette', ['Silberkette_Liegend'], (SILBER[0], SILBER[1]+1), (0, 0, 0), STOFF), ('Goldkette', _w+'goldkette', ['Goldkette_Liegend'], (GOLD[0], GOLD[1]+2.6), (0, 0, 0), STOFF),      # liegen in ihren Schatullen
    # Vorrat steckt im Stroh des offenen Fasses
    ('Hammer_4', _w+'schmiedehammer', ['Schmiedehammer'], (FO[0]-6, FO[1]-7), (8, -9, 25), 45-85.05), ('Hammer_5', _w+'schmiedehammer', ['Schmiedehammer'], (FO[0]+8, FO[1]+5), (-7, 8, 70), 44-85.05),
    ('Zange_4', _w+'schmiedezange', ['Schmiedezange'], (FO[0]+6, FO[1]-8), (6, 7, -30), 41-85.05), ('Loeffelbohrer_3', _w+'loeffelbohrer', ['Loeffelbohrer'], (FO[0]-5, FO[1]+6), (-5, -5, 12), 47-85.05),
]
LAGER_SCHMIED = [vorrat('Fass_1', 'Fass_Offen', 'Fass_Zu', (*FO, 0), 10), vorrat('Fass_2', 'Fass_Zu', 'Fass_Zu', (-112, 86, 0), 60),
                 vorrat('Truhe', 'Truhe', 'Truhe', (52, 78, 0), -4, 'requisiten/holzwaren/truhe'), vorrat('Kiste', 'Kiste', 'Kiste', (-46, -70, 0), 2),
                 # Schatullen: offen, solange es die Kette gibt, sonst zu. Der Vorrat an Ketten liegt in der verschlossenen Truhe
                 vorrat('Schatulle_Gold', 'Schatulle_Gold', 'Schatulle_Gold_Zu', (*GOLD, 85.05), ware='goldkette', hebung_plane_m=.008), vorrat('Schatulle_Silber', 'Schatulle_Silber', 'Schatulle_Silber_Zu', (*SILBER, 85.05), ware='silberkette', hebung_plane_m=.008),
                 vorrat('Karren', 'Karren', 'Karren', (*KARREN['schmied'][:2], 0), KARREN['schmied'][2]), vorrat('Karrenplane', 'Karrenplane', 'Karrenplane', (*auf_karren('schmied', 0), LADE), KARREN['schmied'][2])]
# Ware an der Warenstange: Platz, Datei, Knoten, x, Höhe der Auflage, Auflagepunkt im Modell (cm über dessen Ursprung), Drehung
GEHAENGT = [
    ('Haken_Zange_1', 'requisiten/schmiedewaren/schmiedezange', ['Schmiedezange'], HX[0], 184, 19.2), ('Haken_Hammer', 'requisiten/schmiedewaren/schmiedehammer', ['Schmiedehammer'], HX[1], 187.4, 22.6),
    ('Haken_Loeffelbohrer', 'requisiten/schmiedewaren/loeffelbohrer', ['Loeffelbohrer'], HX[2], 188, -1.6), ('Haken_Zange_2', 'requisiten/schmiedewaren/schmiedezange', ['Schmiedezange'], HX[3], 184, 19.2),
]
# Vorschlag: ab dieser Entfernung (m) ausblenden, Kleinschmuck zuerst
SICHT = {'silberringe': 12, 'silberkette': 12, 'goldkette': 16, 'dolch': 22, 'beschlag': 25, 'loeffelbohrer': 28, 'schmiedehammer': 32, 'schmiedezange': 32, 'prunkschwert': 35}
# Name: (x, y, z, Drehung um Z in Grad). Ohne Drehung schaut die Figur zur Kundenseite (-Y).
PUNKTE = {
    'Verkaeufer': (50, 2, 0, 0), 'Verkaeufer_Tritt': (-69, -12, 22, 0),
    'Ausgang_Innen': (172, 0, 0, 0), 'Ausgang_Aussen': (172, -165, 0, 0),
    'Kunde_1': (-150, -165, 0, 180), 'Kunde_2': (-50, -168, 0, 180), 'Kunde_3': (60, -165, 0, 180),
}

# ---- Holzwaren
H_HOLZ = 200; BODEN = -85.05; _h = 'requisiten/holzwaren/'
FH, KH = (182, 82), (36, 74)      # Fass mit Gehstöcken am hinteren Pfosten, Korb hinter dem Verkäufer
AUSLAGE_HOLZ = [
    ('Schrank', _h+'schrank', ['Schrank'], (-164, -79), (0, 0, 0), BODEN), ('Truhe', _h+'truhe', ['Truhe'], (-12, -73), (0, 0, 0), BODEN),
    ('Schemel_1', _h+'schemel', ['Schemel'], (53.5, -74), (0, 0, 8), BODEN), ('Schemel_2', _h+'schemel', ['Schemel'], (98.5, -57), (0, 0, 0)),
    ('Prunktruhe', _h+'prunktruhe', ['Prunktruhe'], (-67, -65), (0, 0, 0)),
    *[(f'Holzzapfen_{i+1}', 'innen/props/holzzapfen', ['holzzapfen'], (x, y), (0, 0, r)) for i, (x, y, r) in enumerate([(-24, -79, 93), (-10.5, -81, 88), (3, -78.5, 91)])],
    *[(f'Gehstock_{i+1}', _h+'gehstock', ['Gehstock'], (x, y), (90, 0, r)) for i, (x, y, r) in enumerate([(22, -98.3, -90.5), (17.5, -89.8, -89.5), (22, -81.3, -90), (17.5, -72.8, -90.8)])],
    ('Truhe_2', _h+'truhe', ['Truhe'], auf_karren('holz', 0), (0, 0, 0), BODEN+LADE),
    *[(f'Gehstock_{i+5}', _h+'gehstock', ['Gehstock'], (FH[0]+x, FH[1]+y), w, BODEN+12) for i, (x, y, w) in enumerate([(-6, -5, (5, -5, 20)), (7, -4, (4, 5, -35)), (-3, 7, (-5, -3, 80)), (7, 6, (-4, 5, 140))])],
    *[(f'Holzzapfen_{i+4}', 'innen/props/holzzapfen', ['holzzapfen'], (KH[0]+x, KH[1]+y), w, BODEN+h) for i, (x, y, w, h) in enumerate([(-11, 0, (0, 90, 4), 2.2), (1, 0, (0, 90, -5), 2.2)])],
]
LAGER_HOLZ = [vorrat('Fass', 'Fass_Offen', 'Fass_Zu', (*FH, 0), 30), vorrat('Korb', 'Korb', 'Korb', (*KH, 0), 0), vorrat('Karren', 'Karren', 'Karren', (*KARREN['holz'][:2], 0))]
HAENGT_HOLZ = [(f'Haken_Armbrust_{i+1}', _h+'armbrust', ['Armbrust'], x, 188, 44.44) for i, x in enumerate((-82, 93))]
SICHT.update(schrank=80, truhe=60, prunktruhe=45, schemel=40, gehstock=28, armbrust=40, holzzapfen=25)
PUNKTE_HOLZ = {
    'Verkaeufer': (44, 20, 0, 0), 'Verkaeufer_Tritt': (-5, 14, 22, 0),
    'Ausgang_Innen': (179, 0, 0, 0), 'Ausgang_Aussen': (179, -165, 0, 0),
    'Kunde_1': (-160, -165, 0, 180), 'Kunde_2': (-55, -168, 0, 180), 'Kunde_3': (55, -165, 0, 180),
}
# ---- Steinwaren: alles steht auf Balken (10 cm), Böcken (45 und 50 cm) oder dem Boden
_s = 'requisiten/steinwaren/'; AUF = lambda h: h-85          # 0,05 cm Luft steckt in der Höhe, die bau.py rechnet
AUSLAGE_STEIN = [
    ('Steinfigur', _s+'steinfigur', ['Steinfigur'], (143, 12.5), (0, 0, -75), AUF(50)),
    ('Grabstein_1', _s+'grabstein', ['Grabstein'], (145, -67.6), (-7, 0, 0), AUF(0)),
    ('Grabstein_2', _s+'grabstein', ['Grabstein'], auf_karren('stein', 45), (-90, 0, 90 if KARREN['stein'][2] == 0 else -90), AUF(LADE+5.4)),      # liegt auf dem Karren im Stroh
    *[(f'Schleifziegel_{i+1}', _s+'schleifziegel', ['Schleifziegel'], (x, y), (0, 0, r), AUF(45+h)) for i, (x, y, h, r) in enumerate([(67, -86, 0, 88), (77.5, -86.4, 0, 91), (88, -85.8, 0, 89), (72.5, -86.6, 6.05, 93), (83.2, -85.7, 6.05, 86)])],
]
LAGER_STEIN = [vorrat('Kiste', 'Kiste', 'Kiste', (-118, 72, 0), 4), vorrat('Karren', 'Karren', 'Karren', (*KARREN['stein'][:2], 0), KARREN['stein'][2]),
               vorrat('Karrenstroh', 'Karrenstroh', '', (*KARREN['stein'][:2], LADE), KARREN['stein'][2])]
SICHT.update(steinfigur=55, grabstein=60, schleifziegel=25)
PUNKTE_STEIN = {
    'Verkaeufer': (68, -10, 0, 0), 'Verkaeufer_Tritt': (68, -10, 0, 0),      # kein Tritt nötig: vor dem Verkäufer steht nur der niedrige Bock
    'Ausgang_Innen': (68, 85, 0, 0), 'Ausgang_Aussen': (68, 190, 0, 0),
    'Kunde_1': (-95, -178, 0, 180), 'Kunde_2': (0, -178, 0, 180), 'Kunde_3': (95, -178, 0, 180),
}
# ---- Arzneien: 30 Gefäße, Plätze nach dem Maßgerüst
def reihe(platz, datei, knoten, P, ordner='arzneiwaren', *hoch): return [(f'{platz}_{i+1}', f'requisiten/{ordner}/{datei}', [k or knoten], (x, y), (0, 0, w), *hoch) for i, (x, y, w, *k) in enumerate(P) for k in [k[0] if k else None]]
AUSLAGE_ARZNEI = [
    *reihe('Farbe', 'farbe', 'Farbe', [(-109, -26, 20), (-92, -24, -35), (-109.5, -45, 70), (-92, -43, 150)]),
    *reihe('Kraeuterschnaps', 'kraeuterschnaps', 'Kraeuterschnaps', [(-72, -24, 8), (-57, -23.5, -12), (-42, -24, 4), (-71, -41, -8), (-56, -40.5, 12), (-41.5, -41, -3)]),
    *reihe('Heilsalbe', 'heilsalbe', 'Heilsalbe', [(-108, -74, 10), (-96, -74.5, 95), (-84, -74, 200), (-102, -63.6, 150), (-90, -63.4, 40), (-78, -63.6, -12)]),
    *reihe('Rosenwasser', 'rosenwasser', 'Rosenwasser', [(-24, -24, -8), (-12, -23, 10), (-24, -38, 6), (-12, -37, -14)]),
    *reihe('Gegengift', 'gegengift', 'Gegengift', [(-46, -67, -6), (-35, -67.5, 5), (-24, -67, 0), (-40.5, -56, 8), (-29.5, -56, -9)]),
    *reihe('Theriak', 'theriak', 'Theriak', [(7, -25, -6), (23, -24.5, 4), (39, -25, 10)]),
    *reihe('Zinnober', 'zinnober', 'Zinnober', [(3, -64, 15), (27, -63, 130)]),
]
LAGER_ARZNEI = [vorrat('Kiste', 'Kiste', 'Kiste', (-35, -46, 0), 0, maß=.71), vorrat('Kiste_Hinten', 'Kiste', 'Kiste', (72, 117, 0), 3, maß=.71)]
SICHT.update(farbe=30, kraeuterschnaps=30, heilsalbe=20, rosenwasser=28, gegengift=22, theriak=30, zinnober=22)
PUNKTE_ARZNEI = {
    'Verkaeufer': (14, 20, 0, 0), 'Verkaeufer_Tritt': (-34, 18, 22, 0),
    'Ausgang_Innen': (94, 10, 0, 0), 'Ausgang_Aussen': (94, -142, 0, 0),
    'Kunde_1': (-95, -142, 0, 180), 'Kunde_2': (-35, -145, 0, 180), 'Kunde_3': (25, -142, 0, 180),
}
# ---- Speis und Trank: 29 Stück, zwei Fässer liegen unter dem Tisch auf dem Boden
AUSLAGE_SPEIS = [
    *reihe('Festbier', 'festbier', 'Festbier', [(-182, -61, 0)], 'speiswaren'), *[('Festbier_'+str(i+2), *z[1:]) for i, z in enumerate(reihe('', 'festbier', 'Festbier', [(-144, -66, -3), (-95, -66, 4)], 'speiswaren', BODEN))],
    *reihe('Duennbier', 'duennbier', 'Duennbier', [(-150, -43, 38), (-131.5, -43, 24), (-113, -43, 31), (-141, -60, 27), (-122.5, -60, 40)], 'speiswaren'),
    *reihe('Starkbier', 'starkbier', 'Starkbier', [(-93, -43, -8), (-76, -43, 6), (-59, -43, 0), (-85, -60, 10), (-68, -60, -5)], 'speiswaren'),
    *reihe('Weingeist', 'weingeist', 'Weingeist', [(-38, -40, 5), (-25, -40, -8), (-12, -40, 3), (1, -40, 10)], 'speiswaren'),
    *reihe('Kraeuterlikoer', 'kraeuterlikoer', 'Kraeuterlikoer', [(-35, -58, -6), (-22, -58, 9), (-9, -58, 0), (4, -58, -12)], 'speiswaren'),
    *reihe('Koernermahlzeit', 'koernermahlzeit', 'Koernermahlzeit', [(-135, -83, 5), (-111, -83.5, -8), (-87, -83, 0), (-63, -83, 10), (-39, -83.5, -4)], 'speiswaren'),
    *reihe('Schaedelbrand', 'schaedelbrand', 'Schaedelbrand', [(104, -42, -6), (122, -42, 8), (113, -59, 0)], 'speiswaren'),
]
FASSBOCK = (90, 192, 50, 102, 26)       # niedriger Bock hinter dem Verkäufer, darauf die zwei Zapffässer
LAGER_SPEIS = [vorrat('Zapffass_1', 'Fass_Liegend', 'Fass_Liegend', (116, 76, 26)), vorrat('Zapffass_2', 'Fass_Liegend', 'Fass_Liegend', (166, 76, 26)), vorrat('Kiste', 'Kiste', 'Kiste', (28, 72, 0), -3),
               vorrat('Karren', 'Karren', 'Karren', (*KARREN['speis'][:2], 0), KARREN['speis'][2]), vorrat('Karrenfass', 'Fass_Liegend', '', (*auf_karren('speis', 0), LADE), -90),
               vorrat('Kessel', 'Kessel', 'Kessel_Leer', (-400, 30, 0), 0, ware='koernermahlzeit')]      # Rand des Platzes 1,0 m vom Tuchdach
SICHT.update(festbier=60, duennbier=28, starkbier=30, weingeist=26, kraeuterlikoer=28, koernermahlzeit=26, schaedelbrand=28)
PUNKTE_SPEIS = {
    'Feuer': (-400, 30, 9, 0),      # Fuß der Flamme zwischen den Scheiten, brennt nur bei Tag und solange es Körnermahlzeit gibt
    'Verkaeufer': (76, 3, 0, 0), 'Verkaeufer_Tritt': (-45, 1, 22, 0),
    'Ausgang_Innen': (180, 0, 0, 0), 'Ausgang_Aussen': (180, -168, 0, 0),
    'Kunde_1': (-150, -168, 0, 180), 'Kunde_2': (-55, -170, 0, 180), 'Kunde_3': (65, -168, 0, 180),
}
# ---- Kirchenbedarf: 25 Teile; vier Kerzen stecken auf dem Dornbrett, zwei Rollen liegen auf drei anderen
_k = 'kirchenwaren'
AUSLAGE_KIRCHE = [
    *reihe('Papier', 'papier', 'Papier', [(-112, -30, 3), (-79, -29.5, -4)], _k),
    *reihe('Dornbrett', 'kerze', 'Dornbrett', [(-37, -24, 0)], _k), *reihe('Kerze', 'kerze', 'Kerze', [(-52+10*i, -24, 70*i) for i in range(4)], _k, 7.15),
    *reihe('Kerzenbuendel', 'kerze', 'Kerzenbuendel', [(-113, -65, -6), (-96, -65.5, 4), (-79, -65, -3)], _k),
    *reihe('Lehrschrift_Unten', 'lehrschrift', 'Lehrschrift_Unten', [(-56.1, -67, 0), (-50, -67.4, 0), (-43.9, -66.7, 0)], _k), *reihe('Lehrschrift', 'lehrschrift', 'Lehrschrift', [(-53.05, -67, 0), (-46.95, -67, 0)], _k, 4.95),
    *[(f'Psalter_{i+1}', 'requisiten/kirchenwaren/psalter', ['Psalter'], (-22+x, -67, ), (0, 0, w), 5.55*i) for i, (x, w) in enumerate(((0, 0), (.3, 2), (-.2, -1.5)))], ('Psalter_4', 'requisiten/kirchenwaren/psalter', ['Psalter'], (-1.5, -67), (0, 0, -5)),
    *reihe('Stundenbuch', 'stundenbuch', 'Stundenbuch', [(20, -66, -6), (36, -66, 5)], _k),
    *reihe('Reliquiar', 'reliquiar', 'Reliquiar', [(3, -28, 0)], _k),
    *[(f'Hetzschrift_{i+1}', 'requisiten/kirchenwaren/hetzschrift', ['Hetzschrift'], (x, y), (0, 0, w), .24*i) for i, (x, y, w) in enumerate(((34, -31.5, 16), (35, -30.5, 7), (37, -30, -4)))],
]
LAGER_KIRCHE = [vorrat('Kiste', 'Kiste', 'Kiste', (-37.5, -50, 0)), vorrat('Kiste_Hinten', 'Kiste', 'Kiste', (124, 129, 0), -4, maß=.71),
                vorrat('Karren', 'Karren', 'Karren', (*KARREN['kirche'][:2], 0), KARREN['kirche'][2]), vorrat('Karrenplane', 'Karrenplane', 'Karrenplane', (*auf_karren('kirche', 0), LADE), KARREN['kirche'][2])]
SICHT.update(papier=32, kerze=30, lehrschrift=26, hetzschrift=20, psalter=26, stundenbuch=22, reliquiar=34)
PUNKTE_KIRCHE = {
    'Verkaeufer': (18, 38, 0, 0), 'Verkaeufer_Tritt': (-45, 34, 22, 0),
    'Ausgang_Innen': (100, 20, 0, 0), 'Ausgang_Aussen': (100, -146, 0, 0),
    'Kunde_1': (-105, -146, 0, 180), 'Kunde_2': (-40, -149, 0, 180), 'Kunde_3': (25, -146, 0, 180),
}
# ---- Duftwaren: 21 Stück, die Dolche liegen in der Scheide mit dem Griff nach rechts
_k = 'duftwaren'
AUSLAGE_DUFT = [
    *reihe('Politur', 'politur', 'Politur', [(-103, -31, 0), (-85, -20.5, 25), (-84, -40, -20)], _k), ('Lappen', f'requisiten/{_k}/politur', ['Lappen'], (-102, -52), (0, 0, 8)),
    *reihe('Fechterduft', 'fechterduft', 'Fechterduft', [(-103, -71, -8), (-92, -70.5, 10), (-81, -71, 0), (-70, -70, -15)], _k),
    *reihe('Blume', 'blume', 'Blume', [(-64.5, -21, -8), (-47.5, -23, 6), (-30.5, -21, -3)], _k),
    *reihe('Moschusduft', 'moschusduft', 'Moschusduft', [(-58, -46, 10), (-46, -45, -5), (-34, -46, 15), (-52, -57.5, -12), (-40, -57, 4)], _k),
    *reihe('Heiligenduft', 'heiligenduft', 'Heiligenduft', [(-11, -23, 0), (3, -22, 12), (17, -23, -8)], _k),
    *reihe('Schattendolch', 'schattendolch', 'Schattendolch', [(17, -46.5, 183)], _k),
    *reihe('Giftdolch', 'giftdolch', 'Giftdolch', [(18, -61.6, 181), (19.5, -73, 179)], _k),
]
LAGER_DUFT = [vorrat('Kiste', 'Kiste', 'Kiste', (-33.5, -46, 0), 0, maß=.71), vorrat('Kiste_Hinten', 'Kiste', 'Kiste', (72, 117, 0), 4, maß=.71)]
SICHT.update(politur=22, fechterduft=22, blume=30, moschusduft=20, heiligenduft=22, giftdolch=24, schattendolch=24)
PUNKTE_DUFT = {
    'Verkaeufer': (12, 20, 0, 0), 'Verkaeufer_Tritt': (-45, 18, 22, 0),
    'Ausgang_Innen': (86, 10, 0, 0), 'Ausgang_Aussen': (86, -142, 0, 0),
    'Kunde_1': (-90, -142, 0, 180), 'Kunde_2': (-32, -145, 0, 180), 'Kunde_3': (24, -142, 0, 180),
}

# ---- Rohstoffe: Holz am Boden, Korn in Säcken, Stein und Eisen auf dem Karren, Silber und Gold in der Kassette, der Rest auf dem Tisch
_r = 'rohstoffwaren'
# Scheite 6 + 5 + 4 + 3: Mitte quer, tiefster Punkt über der Tischplatte, um die eigene Achse gedreht; aus den Querschnitten gerechnet, jeder liegt in der Mulde der unteren
STAPEL = [(-236.01, -77.03, 160), (-222.74, -77.03, 225), (-209.39, -77.03, 335), (-195.88, -77.03, 15), (-182.53, -77.03, 295), (-168.99, -77.03, 155),
          (-229.47, -65.31, 30), (-215.66, -65.37, 100), (-202.33, -65.16, 70), (-188.6, -64.78, 235), (-174.96, -65.17, 300),
          (-222.47, -53.94, 155), (-209.1, -52.95, 240), (-195.47, -53.41, 345), (-181.38, -53.27, 65), (-215.98, -41.98, 155), (-201.98, -41.49, 5), (-188.53, -41.74, 135)]
KX, KY, KORB = 118.5, -52, (45, -48)       # Mitte der Kassette auf dem Tisch und des Korbs darunter
AUSLAGE_ROHSTOFF = [
    *[(f'Holz_{i+1}', f'requisiten/{_r}/holz', ['Scheit'], (x-7*sin(math.radians(w)), -78), (0, w, 0), h) for i, (x, h, w) in enumerate(STAPEL)],
    ('Bruchstein_1', f'requisiten/{_r}/gestein', ['Bruchstein'], auf_karren('rohstoff', -40.2), (0, 0, 90), AUF(LADE)), ('Granit_1', f'requisiten/{_r}/gestein', ['Granit'], auf_karren('rohstoff', 6.7), (0, 0, 90), AUF(LADE)),
    ('Eisen_1', 'innen/eisenbuendel_a', ['Eisenbuendel'], auf_karren('rohstoff', 46.9), (0, 0, 90), AUF(LADE), {'maß': .85}),
    *reihe('Stoff', 'stoff', 'Stoff', [(-20.5, -34.5, 0)], _r), *reihe('Wachs', 'wachs', 'Wachs', [(16, -31, 0), (43, -30, 140)], _r),
    *reihe('Kraeuter', 'kraut', 'Kraeuter', [(-33, -68.5, 0), (-17.7, -67.5, 1.5), (-2.3, -68.5, -1), (13.1, -67.8, 1), (28.4, -68.5, 0)], _r),
    *reihe('Lavendel', 'kraut', 'Lavendel', [(42, -68, 0), (53, -67, 1.5), (64, -68.3, -1), (75, -67.4, 1), (86, -68, 0)], _r),
    *reihe('Jasmin', 'kraut', 'Jasmin', [(76, -31, 0)], _r),
    *reihe('Silber', 'edelmetall', 'Silber', [(KX-19, KY+6, 0), (KX-7.4, KY+6.3, 100), (KX-18.4, KY-5.8, 210), (KX-7, KY-5.6, 310)], _r, 6.1),
    *reihe('Gold', 'edelmetall', 'Gold', [(KX+7.5, KY+5.4, 0), (KX+16.8, KY+4.4, 120), (KX+11.8, KY-4.6, 240)], _r, 6.1),
    # Vorrat im Korb unter dem Tisch, die Bunde stehen darin
    *[(f'Kraeuter_{i+6}', f'requisiten/{_r}/kraut', ['Kraeuter'], (KORB[0]+x, KORB[1]+y), (90, 0, w), AUF(2.1)) for i, (x, y, w) in enumerate([(-7.7, -2.2, 0), (7.7, -2.0, 0), (-7.6, 2.4, 0), (7.8, 2.2, 0)])],
    *[(f'Lavendel_{i+6}', f'requisiten/{_r}/kraut', ['Lavendel'], (KORB[0]+x, KORB[1]+y), (90, 0, w), AUF(2.1)) for i, (x, y, w) in enumerate([(-.5, -6.4, 0), (.6, 6.6, 0)])],
]
LAGER_ROHSTOFF = [
    *[vorrat(f'{n}_{i+1}', 'Sack_Zu', '', (x, y, 0), w, ware=n.lower()) for n, S in (('Gerste', [(-217, 86, 8), (-170, 87, -14)]), ('Roggen', [(-122, 86, 20), (-75, 85, -5)])) for i, (x, y, w) in enumerate(S)],
    vorrat('Gerste_3', 'Sack_Gerste', '', (-194, 40, 0), 5, ware='gerste'), vorrat('Roggen_3', 'Sack_Roggen', '', (-146, 41, 0), -6, ware='roggen'),
    vorrat('Fass', 'Fass_Zu', 'Fass_Zu', (-22, 84, 0), 25), vorrat('Kiste', 'Kiste', 'Kiste', (120, 72, 0), 4), vorrat('Korb', 'Korb', 'Korb', (*KORB, 0)), vorrat('Kassette', 'Kassette', 'Kassette_Zu', (KX, KY, 85.05), hebung_plane_m=.008),
    vorrat('Karren', 'Karren', 'Karren', (*KARREN['rohstoff'][:2], 0), KARREN['rohstoff'][2]), vorrat('Karrenbretter', 'Karrenbretter', 'Karrenbretter', (*KARREN['rohstoff'][:2], LADE), KARREN['rohstoff'][2]),
]
SICHT.update(holz=70, gestein=70, eisenbuendel_a=40, stoff=35, wachs=26, kraut=26, edelmetall=20)
PUNKTE_ROHSTOFF = {
    'Verkaeufer': (45, 4, 0, 0), 'Verkaeufer_Tritt': (15, 36, 22, 0),
    'Ausgang_Innen': (195, 0, 0, 0), 'Ausgang_Aussen': (195, -170, 0, 0),
    'Kunde_1': (-110, -170, 0, 180), 'Kunde_2': (0, -168, 0, 180), 'Kunde_3': (110, -170, 0, 180),
}
STAENDE = {'schmied': schmied, 'holz': holz, 'stein': stein, 'arznei': arznei, 'speis': speis, 'kirche': kirche, 'duft': duft, 'rohstoff': rohstoff}
FARBEN = {'schmied': ('krapp', 'weiss'), 'holz': ('wau_waid', 'weiss'), 'stein': ('waid_dunkel', 'weiss'), 'arznei': ('wau', 'weiss'), 'speis': ('wau', 'krapp'), 'kirche': ('waid_nacht', 'wau'), 'duft': ('violett', 'altrosa'), 'rohstoff': ('braun', 'natur')}


def szenen(nur=()):
    if set(nur)-set(STAENDE): raise SystemExit('Unbekannter Stand: '+', '.join(sorted(set(nur)-set(STAENDE))))
    return {n: [f'{k}_t{i} = {t[0]}' for k, T in f()['knoten'].items() for i, t in enumerate(T)] for n, f in STAENDE.items() if not nur or n in nur}


def main():
    sculta, aus, *nur = sys.argv[1:]
    if set(nur)-set(STAENDE): sys.exit('Unbekannter Stand: '+', '.join(set(nur)-set(STAENDE)))
    bauen(sculta, aus, szenen(nur))


if __name__ == '__main__': main()
