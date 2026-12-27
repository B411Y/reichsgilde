"""Schmiedewaren: Formen für Sculta (Geometrie) mit den Angaben, welches Stück aus dem Vorlagebild auf welches Teil kommt.

Alle Maße in Zentimetern. Achsen wie in Blender: X quer, Y Tiefe (vorn = -Y), Z hoch.
Jede Ware liefert Knoten; ein Knoten ist (Name, Teile). Ein Teil ist (Sculta-Ausdruck, UV-Angabe, Lagen).
UV-Angaben:
  ('stange', streifen, achspunkte, vorn)      Streifen läuft der Achse nach, quer um den Umfang (vorn 0..1, hinten gespiegelt)
  ('flach', streifen, achse, (a0, a1), (b0, b1), seitenstreifen)   ebene Projektion entlang der Achse
  ('kasten', streifen, laenge)                 Würfelprojektion, laenge = Zentimeter je Bildbreite
Aufruf: python3 form.py <sculta> <ablage>; jeder Lauf legt darin einen neuen Ordner an (letzte Zeile FORMORDNER …)
"""
import math, os, re, subprocess, sys, tempfile

pi, sin, cos = math.pi, math.sin, math.cos


def z(v):
    if isinstance(v, (tuple, list)): return '(' + ','.join(z(w) for w in v) + ')'
    return f'{v:.4f}'


def liste(p): return '[' + ','.join(z(q) for q in p) + ']'
def loft(st): return 'loft([' + ','.join(f'({z(s)},{liste(p)})' for s, p in st) + '])'
def bahn(profil, pfad, zu=False, dreh=0, ende=1):
    return f"sweep({liste(profil)},{liste(pfad)},closed={'true' if zu else 'false'},twist={z(dreh)},scale_end={z(ende)})"
def dreh(profil, n): return f'revolve({liste(profil)},segs={n})'
def platte(p, z0, z1): return f'extrude2d({liste(p)},{z(z0)},{z(z1)})'


def oval(cx, cy, rx, ry, n, p=0.5): return [(cx+rx*cos(2*pi*(i+p)/n), cy+ry*sin(2*pi*(i+p)/n)) for i in range(n)]
def fase(cx, cy, rx, ry, c):
    """Rechteck mit gebrochenen Ecken, 8 Punkte."""
    a, b = rx*c, ry*c
    return [(cx+rx, cy-ry+b), (cx+rx, cy+ry-b), (cx+rx-a, cy+ry), (cx-rx+a, cy+ry), (cx-rx, cy+ry-b), (cx-rx, cy-ry+b), (cx-rx+a, cy-ry), (cx+rx-a, cy-ry)]
def kreis(r, n): return oval(0, 0, r, r, n)
def um_x(t): return t + ' | rot(0,90,0)'      # Achse Z -> X
def um_y(t): return t + ' | rot(90,0,0)'      # Achse Z -> -Y
def an(t, x, y, zz): return t + f' | move({z(x)},{z(y)},{z(zz)})'


# ---------------------------------------------------------------- Prunkschwert
def schwert(fern=False):
    t = []
    gold = 'parier'
    # Klinge: Hohlkehle über gut zwei Drittel, danach Mittelgrat
    st = []
    L, z0 = 81.0, 8.4
    F = [(0, 2.5, .02, 0), (.085, 2.42, .03, 0), (.10, 2.40, .42, .10), (.13, 2.38, .52, .13), (.35, 2.18, .50, .13), (.60, 1.72, .42, .11), (.69, 1.50, .32, .07), (.725, 1.40, .03, 0), (.86, .98, .02, 0), (.95, .52, .02, 0), (1, .04, .01, 0)]
    if fern: F = [F[0], F[7], F[9], F[10]]
    for f, w, k, tief in F:
        d = .27*(1-.45*f) if f < .95 else (.10 if f < 1 else .02)
        kk = min(k, w*.5)
        p = [(w, 0), (w*.8, d*.55), (kk, d), (kk*.55, d-tief), (-kk*.55, d-tief), (-kk, d), (-w*.8, d*.55), (-w, 0)]
        if fern: p = [(w, 0), (0, d), (-w, 0)]
        p += [(-x, -y) for x, y in p[1:-1]]
        st.append((z0+L*f-1.1*(f == 0), p))
    t.append((loft(st), ('klinge',)))
    if not fern:
        # eingelegtes Kreuz auf beiden Seiten
        arm = [(a/16.8, b/16.8) for a, b in ((3.4, 3.4), (3.4, 21), (9, 20), (12, 24), (9, 29), (4, 28.5), (0, 34), (-4, 28.5), (-9, 29), (-12, 24), (-9, 20), (-3.4, 21))]
        kreuz = []
        for q in range(4):
            c, s = [(1, 0), (0, 1), (-1, 0), (0, -1)][q]
            kreuz += [(x*c-y*s, x*s+y*c) for x, y in arm]
        t.append((an(um_y(platte(kreuz, -.305, .305)), 0, 0, 12.3), ('flach', 'klinge_gold', 'y', (-2.53, 2.53), (9.06, 15.55), None)))
    # Griff mit Leder, Draht als echte Windung
    n = 6 if fern else 10
    g = [(-5.5, 1.12, .95), (-2, 1.3, 1.08), (1.5, 1.45, 1.18), (5.5, 1.5, 1.22)]
    if fern: g = [g[0], g[3]]
    t.append((loft([(s, oval(0, 0, a, b, n)) for s, a, b in g]), ('stange', 'griff', [(0, 0, -5.5), (0, 0, 5.5)], (0, -1, 0))))
    if not fern:
        P = []
        N = 54
        for i in range(N+1):
            f = i/N; s = -5.3+10.6*f; w = 2*pi*4.75*f
            a = 1.12+.38*min(1, f*1.15); b = .95+.27*min(1, f*1.15)
            P.append((a*1.0*cos(w), b*1.0*sin(w), s))
        t.append((bahn(kreis(.085, 4), P), ('stange', gold, P, None)))
        t.append((loft([(-6.0, oval(0, 0, 1.2, 1.05, 10)), (-5.9, oval(0, 0, 1.36, 1.2, 10)), (-5.5, oval(0, 0, 1.36, 1.2, 10)), (-5.35, oval(0, 0, 1.18, 1.02, 10))]), ('stange', gold, [(-3, 0, -5.7), (3, 0, -5.7)], (0, -1, 0))))
        t.append((loft([(5.3, oval(0, 0, 1.55, 1.27, 10)), (5.45, oval(0, 0, 1.75, 1.45, 10)), (6.0, oval(0, 0, 1.75, 1.45, 10)), (6.4, oval(0, 0, 1.95, 1.3, 10))]), ('stange', gold, [(-3, 0, 5.8), (3, 0, 5.8)], (0, -1, 0))))
    # Parierstange: vom Mittelstück zu den Blattenden, zur Klinge gebogen (Loft entlang X)
    B = [(0, 7.45, 1.35, .95), (.9, 7.3, 1.15, .9), (1.7, 7.15, .8, .72), (3.5, 7.35, .62, .55), (5.4, 7.85, .5, .45), (6.45, 8.25, .42, .4), (6.6, 8.3, .55, .48), (6.8, 8.38, .42, .36),
         (7.05, 8.5, .95, .34), (7.5, 8.7, .72, .34), (7.85, 8.85, 1.05, .32), (8.3, 9.05, .66, .28), (8.6, 9.2, .74, .25), (9.15, 9.5, .36, .16), (9.5, 9.7, .05, .05)]
    if fern: B = [B[0], B[2], B[5], B[8], B[14]]
    S = [(-x, c, h, d) for x, c, h, d in reversed(B[1:])] + B
    st = []
    for x, c, h, d in S:
        if abs(x) > 6.9: p = [(-(c+h), 0), (-(c+h*.45), d*.55), (-c, d), (-(c-h*.45), d*.55), (-(c-h), 0), (-(c-h*.45), -d*.55), (-c, -d), (-(c+h*.45), -d*.55)]
        else: p = [(-(c+h), 0), (-(c+h*.6), d*.72), (-c, d), (-(c-h*.6), d*.72), (-(c-h), 0), (-(c-h*.6), -d*.72), (-c, -d), (-(c+h*.6), -d*.72)]
        if fern: p = p[::2]
        st.append((x, p))
    t.append((um_x(loft(st)), ('stange', gold+'|', [(x, 0, c) for x, c, h, d in S], (0, -1, 0))))
    # Knauf: Scheibe mit Rand, Kranz und Stein
    kz = -8.55
    if fern:
        t.append((an(um_y(dreh([(0, -1.0), (1.6, -1.0), (2.6, -.4), (2.6, .4), (1.6, 1.0), (0, 1.0)], 10)), 0, 0, kz), ('flach', 'knauf', 'y', (-2.6, 2.6), (kz-2.6, kz+2.6), gold)))
    else:
        pr = [(0, 1.0), (.95, 1.0), (1.1, .92), (2.2, .82), (2.32, .95), (2.45, .9), (2.6, .5)]
        pr = [(r, -y) for r, y in pr] + [(r, y) for r, y in reversed(pr)]
        t.append((an(um_y(dreh(pr, 20)), 0, 0, kz), ('flach', 'knauf', 'y', (-2.6, 2.6), (kz-2.6, kz+2.6), gold)))
        for s in (-1, 1):
            t.append((an(um_y(dreh([(0, 1.0), (.8, .98), (.86, 1.12), (.7, 1.14), (.68, 1.1), (.45, 1.32), (0, 1.4)] if s < 0 else [(0, -1.4), (.45, -1.32), (.68, -1.1), (.7, -1.14), (.86, -1.12), (.8, -.98), (0, -1.0)], 10)), 0, 0, kz), ('flach', 'knauf', 'y', (-2.6, 2.6), (kz-2.6, kz+2.6), None)))
            for i in range(14):      # Eichenlaub: 7 Blätter je Kranzhälfte
                w = pi/2+(1 if i < 7 else -1)*(.32+(i % 7)*.40)
                r = 1.66+(.17 if i % 2 else -.17)
                b = [(-.36, 0), (-.05, .19), (.38, 0), (-.05, -.19)]
                ri = w+pi/2*(1 if i < 7 else -1)+(.5 if i % 2 else -.5)*(-1 if i < 7 else 1)
                q = [(r*cos(w)+x*cos(ri)-y*sin(ri), r*sin(w)+x*sin(ri)+y*cos(ri)) for x, y in b]
                m = (r*cos(w), r*sin(w))
                spitz = [(m[0]+(x-m[0])*.12, m[1]+(y-m[1])*.12) for x, y in q]
                if q[0][0]*(q[1][1]-q[3][1])+q[1][0]*(q[2][1]-q[0][1])+q[2][0]*(q[3][1]-q[1][1])+q[3][0]*(q[0][1]-q[2][1]) < 0: q.reverse(); spitz.reverse()
                st = [(.84, q), (1.05, spitz)] if s < 0 else [(-1.05, spitz), (-.84, q)]
                t.append((an(um_y(loft(st)), 0, 0, kz), ('flach', 'knauf', 'y', (-2.6, 2.6), (kz-2.6, kz+2.6), None)))
        t.append((an(dreh([(0, -1.5), (.3, -1.45), (.62, -1.0), (.7, -.55), (.55, 0), (.4, .1), (0, .1)], 10), 0, 0, -11.1), ('stange', gold, [(0, 0, -12.6), (0, 0, -8)], (0, -1, 0))))
    return t


# ---------------------------------------------------------------- Hammer
def hammer(fern=False):
    t = []
    u = -8.0           # Griffmitte liegt 8 cm über dem Stielende
    kz = 32.15+u
    H = [(-5.2, 1.25, 1.25, .25), (-4.95, 1.5, 1.5, .16), (-3.3, 1.46, 1.46, .14), (-2.5, 1.22, 1.3, .16), (-1.8, 1.22, 1.45, .3), (-.9, 1.55, 1.85, .45), (.9, 1.55, 1.85, .45), (1.8, 1.22, 1.45, .3), (2.35, 1.25, 1.3, .16), (2.55, 1.45, 1.42, .1), (4.4, .85, 1.44, .12), (6.15, .3, 1.36, .2), (6.3, .16, 1.25, .3)]
    if fern: H = [H[1], H[3], H[5], H[6], H[8], H[11]]
    st = []
    for i, (s, a, b, c) in enumerate(H):
        w = 0 if fern else .05*sin(i*2.3)
        st.append((s, fase(-kz+w, 0, a, b, c) if not fern else [(-kz+a, b), (-kz-a, b), (-kz-a, -b), (-kz+a, -b)]))
    t.append((um_x(loft(st)), ('hammerkopf', kz)))
    if not fern:
        n = 14
        t.append((loft([(kz-1.95, oval(0, 0, 1.75, 1.45, n)), (kz-1.75, oval(0, 0, 2.05, 1.72, n)), (kz+1.55, oval(0, 0, 2.1, 1.76, n)), (kz+1.8, oval(0, 0, 1.85, 1.5, n))]), ('stange', 'eisen', [(-2.6, 0, kz), (2.6, 0, kz)], (0, -1, 0))))
    n = 5 if fern else 10
    G = [(0, 1.3, 1.02, 0), (.35, 1.56, 1.26, 0), (4, 1.6, 1.3, .03), (9, 1.6, 1.3, .06), (14, 1.46, 1.18, .03), (19, 1.38, 1.1, -.04), (25, 1.34, 1.06, -.03), (30, 1.36, 1.08, 0), (34, 1.38, 1.1, 0)]
    if fern: G = [G[1], G[3], G[5], G[8]]
    t.append((loft([(s+u, oval(v, 0, a, b, n, .5 if n > 5 else .25)) for s, a, b, v in G]), ('stange', 'stiel', [(0, 0, 34+u), (0, 0, u)], (0, -1, 0), 'stirn')))
    if not fern:
        t.append((f'box(.16,2.0,.4) | move(0,0,{z(33.86+u)})', ('kasten', 'eisen', 9)))
    return t


# ---------------------------------------------------------------- Schmiedezange
def zange(fern=False):
    t = []
    u = 20.5        # Niet liegt 20,5 cm über der Griffmitte
    A = [(9.0, .76, 0, .38, .62, .2), (8.8, .78, 0, .48, .72, .14), (5.2, .78, 0, .48, .72, .14), (4.85, 1.1, 0, .5, .66, .25), (4.0, 1.75, .05, .5, .6, .3), (3.0, 1.95, .12, .55, .56, .3), (2.0, 1.6, .28, .68, .48, .3), (1.1, .85, .42, .88, .43, .25), (0, 0, .45, 1.0, .44, .25), (-1.2, -.65, .43, .9, .43, .25), (-2.5, -1.15, .28, .72, .5, .3), (-4.5, -1.55, .08, .64, .58, .32),
         (-7, -1.85, 0, .62, .6, .34), (-10, -2.1, 0, .6, .6, .34), (-13.5, -2.35, 0, .61, .59, .34), (-17, -2.5, 0, .6, .6, .34), (-21, -2.52, 0, .59, .61, .34), (-25, -2.5, 0, .6, .59, .34), (-29, -2.45, 0, .57, .58, .34), (-31.2, -2.4, 0, .52, .52, .34)]
    if fern: A = [A[i] for i in (1, 2, 5, 8, 11, 15, 19)]
    for s in (1, -1):
        st = []
        for i, (h, x, y, a, b, c) in enumerate(reversed(A)):
            j = 0 if fern or h > 4 else .035*sin(i*2.7+s)
            if fern: p = [(s*x+a, s*y+b), (s*x-a, s*y+b), (s*x-a, s*y-b), (s*x+a, s*y-b)]
            else: p = fase(s*x+j, s*y, a*(1+j), b*(1-j), c)
            st.append((h+u, p))
        t.append((loft(st), ('zange', s, [(s*x, s*y, h+u) for h, x, y, a, b, c in A], u)))
    if fern: t.append((an(um_y(dreh([(0, -1.2), (.9, -.9), (.9, .9), (0, 1.2)], 5)), 0, 0, u), ('flach', 'niet', 'y', (-.95, .95), (u-.95, u+.95), None)))
    else: t.append((an(um_y(dreh([(0, -1.42), (.5, -1.32), (.85, -1.08), (.95, -.86), (.95, .86), (.85, 1.08), (.5, 1.32), (0, 1.42)], 9)), 0, 0, u), ('flach', 'niet', 'y', (-.95, .95), (u-.95, u+.95), None)))
    n = 5 if fern else 9
    r = 1.05
    t.append((an(dreh([(0, -r), (r*.62, -r*.78), (r*.97, -r*.2), (r*.9, r*.45), (.5, r*.9), (0, r*.9)] if not fern else [(0, -r), (r, 0), (0, r)], n), -2.38, 0, -32+u), ('flach', 'kugel', 'y', (-3.45, -1.3), (-33.05+u, -31+u), None)))
    P = [(2.4, 0, -31.0+u)]
    for i in range(13 if not fern else 6):      # Kringel
        f = i/(12 if not fern else 5); w = pi+f*1.85*pi; q = 1.3*(1-.62*f)
        P.append((3.7+q*cos(w), 0, -31.5+u+.1*f+q*sin(w)))
    t.append((bahn(kreis(.52, 4 if fern else 7), P, ende=.42), ('stange', 'stange', P, None)))
    return t


# ---------------------------------------------------------------- Löffelbohrer
def bohrer(fern=False):
    t = []
    R = [(13.0, 0), (12.95, .8), (12.6, 1.35), (12.0, 1.55), (11.85, 1.38), (11.7, 1.6), (11.2, 1.62), (11.05, 1.4), (10.9, 1.58), (10.4, 1.55), (10.2, 1.36), (8.6, 1.45), (6.8, 1.6), (5.2, 1.5), (3.9, 1.26), (3.45, 1.28), (3.35, 1.55), (2.85, 1.7), (2.7, 1.5), (2.55, 1.75), (2.0, 1.82), (1.85, 1.66), (1.7, 1.86), (0, 1.9)]
    if fern: R = [(13, 0), (12.4, 1.5), (10.4, 1.4), (6.8, 1.6), (3.9, 1.26), (2.4, 1.8)]
    p = [(r, -x) for x, r in R] + [(r, x) for x, r in reversed(R[:-1] if not fern else R)]
    t.append((um_x(dreh(p, 5 if fern else 10)), ('griffholz',)))
    e = -35.7
    if fern:
        t.append((loft([(-27, fase(0, 0, .5, .5, .3)[::2]), (-10, fase(0, 0, .6, .6, .3)[::2]), (0, fase(0, 0, .6, .6, .3)[::2])]), ('stange', 'rund', [(0, 0, 0), (0, 0, -27)], (0, -1, 0))))
        t.append((loft([(e, oval(0, .1, .1, .1, 4, 0)), (-33.5, oval(0, 0, 1, .9, 4, 0)), (-28.5, oval(0, 0, 1.1, .9, 4, 0)), (-26.5, oval(0, 0, .5, .5, 4, 0))]), ('flach', 'loeffel', 'y', (-1.1, 1.1), (-27.7, e), 'eisen')))
        return t
    t.append((loft([(-10.6, fase(0, 0, .6, .6, .12)), (1.75, fase(0, 0, .62, .62, .12))]), ('vierkant',)))
    t.append((loft([(-27.3, oval(0, 0, .44, .44, 8)), (-26, oval(0, 0, .5, .5, 8)), (-19, oval(0, 0, .53, .53, 8)), (-12.2, oval(0, 0, .58, .58, 8)), (-11.7, oval(0, 0, .82, .82, 8)), (-10.9, oval(0, 0, .84, .84, 8)), (-10.4, oval(0, 0, .7, .7, 8))]), ('stange', 'rund', [(0, 0, -10.4), (0, 0, -27.3)], (0, -1, 0))))
    st = []
    #  Höhe, halbe Breite, Tiefe hinten, Rand vorn, Höhlung
    for h, w, d, v, k in [(e, .08, .12, .0, 0), (e+.45, .5, .55, -.02, .25), (e+1.2, .86, .85, -.05, .6), (e+2.4, 1.05, 1.0, -.08, .78), (-31, 1.1, 1.05, -.08, .82), (-29.0, 1.1, 1.02, -.08, .8), (-28.3, .98, .95, -.12, .55), (-27.7, .74, .74, -.35, .0), (-26.9, .46, .46, -.42, 0)]:
        aus = [(w*cos(pi*i/6), v+(d-v)*sin(pi*i/6)) for i in range(7)]
        wi = max(w-.2, w*.5)
        inn = [(-wi*cos(pi*i/4), v+k*sin(pi*i/4)+.004*(4-i)*i) for i in range(5)]
        st.append((h, aus+inn))
    t.append((loft(st), ('loeffel', e)))
    t.append((loft([(1.7, [(-1.2, -.5), (.4, -.62), (1.25, -.3), (1.2, .45), (-.1, .62), (-1.15, .4)]), (2.1, [(-1.15, -.45), (.4, -.58), (1.2, -.25), (1.1, .4), (-.1, .58), (-1.1, .35)]), (2.3, [(-.8, -.25), (.3, -.35), (.9, -.15), (.8, .25), (-.1, .35), (-.8, .2)])]), ('flach', 'platte', 'z', (-1.25, 1.25), (-.65, .65), 'eisen')))
    return t


# ---------------------------------------------------------------- Silberringe im Kästchen
def ring(art, x, y, zz):
    t = []
    def ort(e): return an(e+' | rot(90,0,0)', x, y, zz)
    def kreisbahn(r, n, w0=0): return [(r*cos(w0+2*pi*i/n), r*sin(w0+2*pi*i/n), 0) for i in range(n)]
    if art == 'seil':
        P = kreisbahn(.98, 30, pi/2)
        t.append((ort(bahn(oval(0, 0, .15, .11, 5, 0), P, True, 360*5)), ('ring', 'ring_seil', (x, y, zz), .15)))
        return t
    b, d, streif = {'glatt': (.17, .11, 'ring_glatt'), 'stein': (.13, .1, 'ring_glatt'), 'haende': (.17, .1, 'ring_glatt'), 'lilie': (.42, .1, 'ring_lilie')}[art]
    P = kreisbahn(.98, 18, pi/2)
    if art == 'lilie': pr = [(-.05, -b), (.12, -b), (.12, -b*.72), (.05, -b*.66), (.05, b*.66), (.12, b*.72), (.12, b), (-.05, b)]
    else: pr = [(-d*.7, -b), (d*.6, -b), (d, 0), (d*.6, b), (-d*.7, b)]
    t.append((ort(bahn(pr, P, True)), ('ring', streif, (x, y, zz), b)))
    oben = zz+1.0
    if art == 'stein':
        t.append((an(dreh([(0, 0), (.24, 0), (.31, .1), (.33, .3), (.25, .32), (.24, .27), (.14, .4), (0, .43)], 9), x, y, oben-.02), ('flach', 'stein', 'z', (x-.33, x+.33), (y-.33, y+.33), 'ring_glatt')))
        for s in (-1, 1): t.append((an('icosphere(.15,subdiv=1)', x+s*.43, y, oben-.02), ('kasten', 'ring_glatt', 2)))
    if art == 'haende':
        for s in (-1, 1): t.append((an(loft([(-.07, oval(0, 0, .2, .28, 8)), (.07, oval(0, 0, .2, .28, 8))])+f' | rot(0,{z(90+s*30)},0)', x+s*.52, y, oben-.06), ('kasten', 'ring_glatt', 2)))
        for q in (-1, 1): t.append((an(f'icosphere(.3,subdiv=1) | scale(1.35,.82,.55) | rot(0,0,{q*14})', x+q*.13, y, oben+.05+.02*q), ('flach', 'haende', 'z', (x-.53, x+.53), (y-.29, y+.29), None)))
    if art == 'lilie':
        for dx, l, w in ((0, .3, 0), (-.17, .22, 35), (.17, .22, -35)):
            t.append((an(loft([(0, [(-.09, 0), (0, -l), (.09, 0), (0, l)]), (.09, [(-.012, 0), (0, -.03), (.012, 0), (0, .03)])])+f' | rot(0,0,{w})', x+dx, y, oben+.02), ('kasten', 'ring_glatt', 2)))
    return t


def ringe(fern=False):
    k = []; W, T, Hu, Hd, w = 12.0, 9.0, 3.3, 1.7, .55
    def wanne(h, boden, rund):
        if fern: return f'box({z(W)},{z(T)},{z(h)}) | move(0,0,{z(h/2)}) | cut(box({z(W-2*w)},{z(T-2*w)},{z(h)}) | move(0,0,{z(h/2+boden)}))'
        return f'box({z(W)},{z(T)},{z(h)}) | bevel(vertical,.18) | move(0,0,{z(h/2)}) | cut(box({z(W-2*w)},{z(T-2*w)},{z(h)}) | move(0,0,{z(h/2+boden)})) | bevel(outer_rim,.1)'
    k.append((wanne(Hu, .5, 1), ('kaestchen', W/2-w, T/2-w, .5)))
    X = (-3.35, 0, 3.35)
    muster = [('glatt', 'stein', 'seil', 'haende'), ('seil', 'lilie', 'glatt', 'stein'), ('lilie', 'haende', 'seil', 'glatt')]
    rz = 1.68
    for i, x in enumerate(X):
        if fern: k.append((an(um_y(dreh([(0, -3.6), (.95, -3.6), (.95, 3.6), (0, 3.6)], 5)), x, 0, rz), ('flach', 'rolle_fern', 'z', (x-.95, x+.95), (-3.6, 3.6), 'pergament')))
        else:
            pr = [(0, 3.35), (.22, 3.35), (.24, 3.48), (.42, 3.48), (.44, 3.38), (.6, 3.38), (.62, 3.55), (.85, 3.6)]
            pr = [(r, -y) for r, y in pr]+[(.85, 3.6), (0, 3.6)]
            k.append((an(um_y(dreh(pr, 12))+' | rot(0,0,180)', x, 0, rz), ('rolle', (x, 0, rz))))
            for j, a in enumerate(muster[i]): k += ring(a, x, 2.35-j*1.5, rz)
    if not fern:
        for s in (-1, 1):
            k.append((an('box(1.0,.5,.06)', s*3.9, T/2-.28, Hu), ('flach', 'band', 'z', (s*3.9-.5, s*3.9+.5), (T/2-.55, T/2), None)))
            k.append((an(um_x('cyl(.16,.9,segs=7)'), s*3.9, T/2+.02, Hu), ('kasten', 'band', 2)))
    # Deckel, zu gebaut, Ursprung an der Bandachse; geöffnet wird er im Knoten
    d = [(an(wanne(Hd, .4, 1)+' | rot(180,0,0)', 0, 0, Hu+Hd), ('kaestchen_deckel', W/2-w, T/2-w, Hu+Hd-.4))]
    if not fern:
        for s in (-1, 1): d.append((an('box(1.0,.5,.06)', s*3.9, T/2-.28, Hu+.02), ('flach', 'band', 'z', (s*3.9-.5, s*3.9+.5), (T/2-.55, T/2), None)))
    return k, d, (0, T/2, Hu)


# ---------------------------------------------------------------- Dolch mit Scheide
def dolch(fern=False):
    """36 cm: Knauf 3,4, Griff 8,5, Parierstange 0,8, Klinge 23,4. Ursprung in der Griffmitte, Klinge nach +Z."""
    t = []; g = 4.25; k0 = g+.8; k1 = 28.5
    F = [(0, 1.3), (.35, 1.04), (.7, .7), (.9, .33), (1, .02)]
    if fern: F = [F[0], F[2], F[4]]
    t.append((loft([(k0+(k1-k0)*f-.5*(f == 0), [(w, 0), (0, .27*(1-.55*f)*min(1, w/.33)), (-w, 0), (0, -.27*(1-.55*f)*min(1, w/.33))]) for f, w in F]), ('klinge', k0, k1, [f for f, _ in F], [w for _, w in F])))
    # Griff: zwei Lederriemen schräg gewickelt; die aufliegenden Kanten sind echte Windungen entlang der gemalten
    n = 6 if fern else 14
    t.append((loft([(-g-.4, oval(0, 0, 1.16, .9, n, 0)), (g+.1, oval(0, 0, 1.16, .9, n, 0))]), ('stange', 'griff|', [(0, 0, -g), (0, 0, g)], (0, -1, 0))))
    if not fern:
        for s in (0, 180):
            P = []; N = 40
            for i in range(N+1):
                zz = -g-.25+(2*g+.3)*i/N; w = math.radians(270-((zz+g-.63)/2.12*360+s))
                P.append((1.15*cos(w), .89*sin(w), zz))
            t.append((bahn(kreis(.085, 3), P), ('stange', 'griff|', [(0, 0, -g), (0, 0, g)], (0, -1, 0))))
    # gerade Parierstange, flacher Scheibenknauf mit Kreuzrille
    q = [(-3.75, .3), (-3.62, .4), (3.62, .4), (3.75, .3)]
    if fern: q = [(-3.75, .4), (3.75, .4)]
    t.append((an(um_x(loft([(x, [(b, -b), (b, b), (-b, b), (-b, -b)] if fern else fase(0, 0, b, b, .25)) for x, b in q])), 0, 0, g+.4), ('leiste', 'quer', 7.5, .8, g+.4)))
    kz = -g-1.65
    fl = ('flach', 'knauf', 'y', (-1.7, 1.7), (kz-1.7, kz+1.7), 'mund')
    if fern: t.append((an(um_y(f'cyl(1.7,1.2,segs=8)'), 0, 0, kz), fl))
    else:
        t.append((an(um_y(dreh([(0, -.56), (1.36, -.56), (1.7, -.3), (1.7, .3), (1.36, .56), (0, .56)], 20)), 0, 0, kz), fl))
        for v in (0, 90, 180, 270):      # vier Felder, dazwischen die Rille
            f = [(.05, .05)]+[(1.3*cos(w), 1.3*sin(w)) for w in [math.radians(2.4+85.2*i/5) for i in range(6)]]
            c, s = cos(math.radians(v)), sin(math.radians(v)); r = lambda k: [((.5+(x-.5)*k)*c-(.5+(y-.5)*k)*s, (.5+(x-.5)*k)*s+(.5+(y-.5)*k)*c) for x, y in f]
            t.append((an(um_y(loft([(-.66, r(.94)), (-.61, r(1)), (.61, r(1)), (.66, r(.94))])), 0, 0, kz), fl))
    return t


def scheide(fern=False):
    """27 cm, sitzt am selben Ursprung: Dolch und Scheide zusammen gezeigt heißt eingesteckt."""
    t = []; z0 = 5.07; z1 = z0+27
    def quer(w, d, n=10): return oval(0, 0, w, d, n, 0)
    n = 6 if fern else 10
    L = [(z0+.9, 1.55, .52), (z0+9, 1.3, .47), (z0+18, 1.0, .4), (z1-1.9, .72, .34)]
    if fern: L = [(z0+.9, 1.55, .52), L[3]]
    t.append((loft([(s, quer(a, b, n)) for s, a, b in L]), ('stange', 'leder', [(0, 0, z0+.9), (0, 0, z1-1.9)], (0, -1, 0))))
    S = [(z1-2.05, .7, .33), (z1-1.98, .8, .4), (z1-.9, .56, .32), (z1, .03, .03)]
    if fern: S = [S[1], S[3]]
    t.append((loft([(s, quer(a, b, n)) for s, a, b in S]), ('stange', 'spitze', [(0, 0, z1-2), (0, 0, z1)], (0, -1, 0))))
    if fern:      # Mundblech bleibt auch fern, Lasche und Ring entfallen
        t.append((loft([(z0, quer(1.7, .66, n)), (z0+1.05, quer(1.7, .66, n))]), ('stange', 'mund', [(0, 0, z0), (0, 0, z0+1.05)], (0, -1, 0))))
        return t
    M = [(0, .8), (1.34, .8), (1.42, 0), (1.62, 0), (1.7, .06), (1.7, .98), (1.6, 1.05), (0, 1.05)]      # Mundblech mit Öffnung, flach gedrückt
    t.append((an(dreh(M, 16)+' | scale(1,.4,1)', 0, 0, z0), ('stange', 'mund', [(0, 0, z0), (0, 0, z0+1.05)], (0, -1, 0))))
    t.append((an('box(.5,.24,.42) | bevel(all,.05)', 1.85, 0, z0+.52), ('kasten', 'mund', 4)))
    O = [(2.47+.55*cos(w), 0, z0+.52+.55*sin(w)) for w in [2*pi*i/14 for i in range(14)]]
    t.append((bahn(kreis(.095, 5), O, True), ('stange', 'quer', O, None)))
    return t


# ---------------------------------------------------------------- Ketten
def abstand_kurve(P, n):
    """Gleichmäßig nach Bogenlänge: Punkte und Richtungen in der Mitte der n Abschnitte."""
    s = [0]
    for a, b in zip(P, P[1:]): s.append(s[-1]+math.dist(a, b))
    aus = []; j = 0
    for i in range(n):
        q = (i+.5)*s[-1]/n
        while s[j+1] < q: j += 1
        f = (q-s[j])/(s[j+1]-s[j]); a, b = P[j], P[j+1]; l = math.dist(a, b)
        aus.append((tuple(u+(v-u)*f for u, v in zip(a, b)), tuple((v-u)/l for u, v in zip(a, b))))
    return aus


def rund(P):
    """Catmull-Rom, verdoppelt die Punkte."""
    aus = [P[0]]
    for i in range(len(P)-1):
        a, b, c, d = P[max(i-1, 0)], P[i], P[i+1], P[min(i+2, len(P)-1)]
        aus += [tuple((9*(v+w)-u-x)/16 for u, v, w, x in zip(a, b, c, d)), c]
    return aus


def laenge(P): return sum(math.dist(a, b) for a, b in zip(P, P[1:]))


def gleich(P, n):
    """n Punkte in gleichem Abstand (geschlossener Zug)."""
    return [p for p, _ in abstand_kurve(P, n)]


def ring_offen(form, soll, luecke):
    """Kettenlinie in der Ebene (x, y), beginnt und endet am Verschluss (oben), auf Länge soll gebracht."""
    if form == 'liegend':
        b0 = lambda a: [(a*sin(w), a*.52*cos(w)) for w in [2*pi*i/400 for i in range(401)]]
    else:      # über einen Nagel gehängt: schmale Schlaufe, unten der Anhänger
        def b0(a):
            P = []
            for i in range(401):
                f = i/400; w = 2*pi*f
                c = cos(w); P.append((a*.24*sin(w), a*(c**.5 if c > 0 else c)))
            return P
    lo, hi = .1, 100
    for _ in range(60):
        m = (lo+hi)/2
        if laenge(b0(m)) < soll: lo = m
        else: hi = m
    P = b0(m); s = 0; k = 0
    aus = []; ges = laenge(P)
    for a, b in zip(P, P[1:]):
        if luecke/2 <= s <= ges-luecke/2: aus.append(a)
        s += math.dist(a, b)
    return aus, P[0], P[200]


SILBER = dict(l=.37, b=.20, r=.076, teil=.54)      # teil < 2l-2r: Nachbarglieder berühren sich nicht


def silberkette(form, fern=False):
    P, oben, unten = ring_offen(form, 50.0, 3.0)
    t = []
    if fern:
        Q = gleich(P+[P[0]], 20)
        Q3 = [(x, y, .28) for x, y in Q]
        t.append((bahn(oval(0, 0, .24, .24, 3, .25), Q3, True), ('stange', 'kette_fern', Q3+Q3[:1], (0, 0, 1))))
        t.append((bahn(oval(0, 0, .1, .1, 3), [(unten[0], unten[1]-1.0, .28), (unten[0], unten[1], .28)]), ('kasten', 'silber', 3)))
        t.append((an('cyl(.8,.2,segs=8)', unten[0], unten[1]-1.7, .2), ('flach', 'scheibe', 'z', (unten[0]-.8, unten[0]+.8), (unten[1]-2.5, unten[1]-.9), None)))
        return t, []
    n = round(laenge(P)/SILBER['teil']); n -= (n+1) % 2          # ungerade, damit unten ein flaches Glied liegt
    l, b, r = SILBER['l'], SILBER['b'], SILBER['r']
    G = [(l*cos(w)+(.0), b*sin(w), 0) for w in [2*pi*i/10 for i in range(10)]]
    G = [((abs(x)**.8)*(1 if x > 0 else -1)*l**.2, y, 0) for x, y, _ in G]
    lagen = []
    for i, (p, d) in enumerate(abstand_kurve(P, n)):
        lagen.append(((p[0], p[1], .28), math.degrees(math.atan2(d[1], d[0])), 90 if (i-n//2) % 2 else 0))
    glied = (bahn(kreis(r, 4), G, True), ('stange', 'silber', G+[G[0]], None), lagen)
    ux, uy = unten
    # Öse, Scheibe mit eingetiefter Sechsblatt-Rosette
    E = [(.0, .5*.5*cos(w), .25*sin(w)) for w in [2*pi*i/10 for i in range(10)]]
    E = [(ux, uy-.45+a*1.5, .28+c) for _, a, c in E]
    t.append((bahn(kreis(.09, 5), E, True), ('stange', 'silber', E, None)))
    m = (ux, uy-1.66)
    t.append((an('cyl(.17,.24,segs=10) | bevel(all,.04)', ux, uy-.87, .24), ('kasten', 'silber', 3)))      # angelöteter Steg: Öse steckt darin, Unterkante in der Scheibe
    t.append((an('cyl(.8,.18,segs=20) | bevel(all,.03)', m[0], m[1], .2), ('flach', 'scheibe', 'z', (m[0]-.8, m[0]+.8), (m[1]-.8, m[1]+.8), None)))
    for k in range(6):
        w = pi/2+k*pi/3
        q = [(.06, 0), (.33, .115), (.62, 0), (.33, -.115)]
        qq = [(m[0]+x*cos(w)-y*sin(w), m[1]+x*sin(w)+y*cos(w)) for x, y in q]
        c = (m[0]+.33*cos(w), m[1]+.33*sin(w)); iq = [(c[0]+(x-c[0])*.72, c[1]+(y-c[1])*.72) for x, y in qq]
        # erhabener Blattrand mit vertiefter Mitte
        t.append((f'loft([({z(.27)},{liste(qq)}),({z(.325)},{liste(iq)})])', ('flach', 'scheibe', 'z', (m[0]-.8, m[0]+.8), (m[1]-.8, m[1]+.8), None)))
    t.append((an('icosphere(.06,subdiv=1)', m[0], m[1], .3), ('kasten', 'silber', 3)))
    # Verschluss: S-Haken und Ring
    a, c = (P[-1], P[0]) if P[-1][0] < P[0][0] else (P[0], P[-1]); ya = (a[1]+c[1])/2
    w = c[0]-a[0]
    if form == 'liegend': S = [(.30, -.32), (.05, -.38), (-.12, -.2), (-.06, .06), (.18, .2), (.5, .12), (.85, -.12), (1.2, -.24), (1.6, -.16), (1.95, .02), (2.12, -.02)]
    else: S = [(.30, -.30), (.05, -.38), (-.12, -.2), (-.06, .06), (.18, .22), (.5, .2), (.85, .08), (1.2, .02), (1.6, .04), (1.95, .08), (2.12, .0)]
    f = (w-.55)/2.0
    # Höhe: über den Draht von Glied und Ring hinein, darunter hinaus
    S = [(a[0]+x*f, ya+y, .28+h) for (x, y), h in zip(S, (-.17, -.19, -.12, .1, .19, .12, .02, .08, .2, .13, -.14))]
    S = rund(S)
    t.append((bahn(kreis(.085, 5), S), ('stange', 'silber', S, None)))
    O = [(c[0]-.32+.36*cos(q), ya+.36*sin(q), .28) for q in [2*pi*i/12 for i in range(12)]]
    t.append((bahn(kreis(.085, 5), O, True), ('stange', 'silber', O, None)))
    return t, [glied]


GOLD = dict(A=.90, B=.85, C=.44, k=.50, r=.219, teil=1.18)


def goldglied(n):
    g = GOLD
    return [(g['A']*cos(w)+g['k']*sin(w), g['B']*sin(w), g['C']*sin(2*w+g.get('ph', 0))) for w in [2*pi*i/n for i in range(n)]]


def goldkette(form, fern=False):
    P, oben, unten = ring_offen(form, 60.0, 4.2)
    t = []; hz = GOLD['C']+GOLD['r']
    if fern:
        Q = gleich(P+[P[0]], 16)
        Q3 = [(x, y, hz) for x, y in Q]
        t.append((bahn([(1.05, 0), (0, .35), (-1.05, 0), (0, -.35)], Q3, True), ('stange', 'kette_fern', Q3+Q3[:1], (0, 0, 1))))
        m = (unten[0], unten[1]-4.6)
        t.append((an('cyl(1.5,.25,segs=8)', m[0], m[1], .2), ('flach', 'anhaenger', 'z', (m[0]-1.5, m[0]+1.5), (m[1]-1.5, m[1]+1.5), None)))
        t.append((bahn(oval(0, 0, .12, .12, 3), [(m[0], m[1]+1.4, .3), (unten[0], unten[1], hz)]), ('kasten', 'gold', 4)))
        return t, []
    r = GOLD['r']
    lagen = []
    mitte = min(range(len(P)), key=lambda i: math.dist(P[i], unten))
    for haelfte, kipp in ((P[:mitte+1], 180), (P[mitte:][::-1], 0)):      # von oben zur Mitte, Glieder spiegelbildlich
        k = len(haelfte)
        while laenge(haelfte[k-1:]) < .9: k -= 1
        H = haelfte[:k]
        for p, d in abstand_kurve(H, round(laenge(H)/GOLD['teil'])):
            w = math.degrees(math.atan2(d[1], d[0]))
            lagen.append(((p[0], p[1], hz), w, kipp))
    G = goldglied(24)
    glied = (bahn(oval(0, 0, r*1.13, r*.84, 5, 0), G, True, 360*3), ('stange', 'strang', G+[G[0]], None), lagen)
    ux, uy = unten
    # Feinkette und durchbrochener Anhänger
    zz = hz-.1
    y = uy-1.05
    for i in range(5):
        lg, br = .30, .19
        K = [(ux+(br*sin(w) if i % 2 else 0), y+lg*cos(w), zz+(0 if i % 2 else br*sin(w))) for w in [2*pi*j/8 for j in range(8)]]
        t.append((bahn(kreis(.065, 4), K, True), ('stange', 'gold', K, None)))
        y -= .47
    m = (ux, y-1.28); zz -= .05
    O = [(m[0]+1.38*cos(w), m[1]+1.38*sin(w), zz) for w in [2*pi*i/24 for i in range(24)]]
    fl = ('flach', 'anhaenger', 'z', (m[0]-1.5, m[0]+1.5), (m[1]-1.5, m[1]+1.5), None)
    t.append((bahn(oval(0, 0, .13, .15, 6, 0), O, True), fl))
    def px(x, yy): return (m[0]+(x-762)*.015, m[1]-(yy-871)*.016)
    c = px(762.5, 853)      # Dreiblatt: drei Tropfenblätter mit erhabenem Rand und Mulde
    for wi in (90, 194, -14):
        cw, sw = cos(math.radians(wi)), sin(math.radians(wi))
        U = [(-.03, -.05), (.16, -.12), (.34, -.23), (.52, -.255), (.66, -.15), (.70, 0), (.66, .15), (.52, .255), (.34, .23), (.16, .12), (-.03, .05)]
        def q(f): return [(c[0]+x*cw-y*sw, c[1]+x*sw+y*cw) for x, y in [(.42+(x-.42)*f, y*f) for x, y in U]]
        t.append((loft([(zz-.09, q(.94)), (zz-.03, q(1)), (zz+.09, q(1)), (zz+.15, q(.9)), (zz+.14, q(.78)), (zz+.07, q(.5))]), fl))
    def ranke(p, r=.075): return (bahn(kreis(r, 4), [(*px(*q), zz) for q in p], ende=.8), fl)
    def blatt(p0, p1, b):
        a, c = px(*p0), px(*p1); dx, dy = c[0]-a[0], c[1]-a[1]; l = math.hypot(dx, dy); nx, ny = -dy/l*b, dx/l*b; mm = (a[0]+dx*.45, a[1]+dy*.45)
        q = [a, (mm[0]-nx, mm[1]-ny), c, (mm[0]+nx, mm[1]+ny)]
        return (loft([(zz-.07, q), (zz+.05, q), (zz+.13, [(mm[0]+(x-mm[0])*.3, mm[1]+(yy-mm[1])*.3) for x, yy in q])]), fl)
    for s in (1, -1):
        m2 = lambda L: [(762+s*(x-762), yy) for x, yy in L]
        t.append(ranke(m2([(762, 862), (757, 886), (738, 906), (712, 914), (692, 904), (682, 884), (686, 866), (702, 857), (714, 862), (709, 870)])))
        t.append(ranke(m2([(752, 792), (742, 800), (741, 816)]), .06))
        for a, b, c in (((688, 862), (719, 817), .15), ((686, 856), (690, 829), .09), ((726, 915), (694, 906), .11), ((704, 912), (712, 896), .1), ((760, 954), (736, 916), .12)): t.append(blatt(*m2([a, b]), c))
    t.append(blatt((762, 958), (762, 902), .13)); t.append(ranke([(762, 778), (762, 800)], .06))
    # Mittelring unten zwischen den beiden Kettenhälften
    O = [(ux+.7*cos(w), uy-.2+.66*sin(w), hz+.1) for w in [2*pi*i/14 for i in range(14)]]
    t.append((bahn(kreis(.13, 6), O, True), ('stange', 'gold', O, None)))
    # Verschluss: zwei Hülsen, Öse, Haken
    a, c = (P[-1], P[0]) if P[-1][0] < P[0][0] else (P[0], P[-1]); ya = (a[1]+c[1])/2; w = c[0]-a[0]
    for x, s in ((a[0]+.1, 1), (c[0]-.1, -1)):
        t.append((an(um_x(loft([(-.3, fase(0, 0, .42, .62, .3)), (-.2, fase(0, 0, .5, .72, .3)), (.2, fase(0, 0, .5, .72, .3)), (.3, fase(0, 0, .42, .62, .3))])), x, ya, hz), ('flach', 'huelse', 'z', (x-.3, x+.3), (ya-.72, ya+.72), 'gold')))
    e = a[0]+.62
    O = [(e+.3*cos(q), ya+.3*sin(q), hz) for q in [2*pi*i/10 for i in range(10)]]
    t.append((bahn(kreis(.075, 4), O, True), ('stange', 'gold', O, None)))
    xe = c[0]-.4
    l = xe-e
    # Haken von oben durch die Öse, unter ihr zurück
    H = [(xe, ya-.05, hz), (xe-.1*l, ya+.28, hz), (xe-.25*l, ya+.46, hz), (xe-.42*l, ya+.48, hz+.04), (e+.42*l, ya+.36, hz+.14), (e+.5, ya+.2, hz+.25), (e+.26, ya+.08, hz+.26), (e, ya-.02, hz),
         (e+.02, ya-.28, hz-.26), (e+.22, ya-.48, hz-.24), (e+.3*l, ya-.54, hz-.08), (e+.42*l, ya-.62, hz)]
    t.append((bahn(kreis(.14, 6), H), ('stange', 'gold', H, None)))
    return t, [glied]


# ---------------------------------------------------------------- alle Knoten
def alle():
    W = {}
    W['prunkschwert'] = [('Prunkschwert', schwert(), None), ('Prunkschwert_Fern', schwert(True), None)]
    W['schmiedehammer'] = [('Schmiedehammer', hammer(), None), ('Schmiedehammer_Fern', hammer(True), None)]
    W['schmiedezange'] = [('Schmiedezange', zange(), None), ('Schmiedezange_Fern', zange(True), None)]
    W['dolch'] = [('Dolch', dolch(), None), ('Dolch_Fern', dolch(True), None), ('Dolchscheide', scheide(), None), ('Dolchscheide_Fern', scheide(True), None)]
    W['loeffelbohrer'] = [('Loeffelbohrer', bohrer(), None), ('Loeffelbohrer_Fern', bohrer(True), None)]
    k, d, a = ringe(); kf, df, _ = ringe(True)
    W['silberringe'] = [('Ringkaestchen', k, None), ('Ringkaestchen_Deckel', d, a), ('Ringkaestchen_Fern', kf, None), ('Ringkaestchen_Deckel_Fern', df, a)]
    for datei, name, bau in (('silberkette', 'Silberkette', silberkette), ('goldkette', 'Goldkette', goldkette)):
        W[datei] = []
        for f, lage in (('Liegend', 'liegend'), ('Haengend', 'haengend')):
            for fern in (False, True):
                t, g = bau(lage, fern)
                W[datei].append((f'{name}_{f}'+('_Fern' if fern else ''), t+g, None))
    return W


def teilnamen(zeilen): return [x.split(' = ')[0] for x in zeilen]


def dicht(zeilen):
    """Genau eine Prüfzeile, jedes Feld darin nur einmal, wasserdicht und ohne offene Kanten."""
    if len(zeilen) != 1: return False
    feld = [f.split('=', 1)[0] for f in zeilen[0] if '=' in f]
    return len(feld) == len(set(feld)) and 'WT=ok' in zeilen[0] and 'NM=0' in zeilen[0]


def bauen(sculta, aus, szenen):
    """Formt je Szene (Name -> Zeilen 'teil = Ausdruck') eine GLB. Jeder Lauf bekommt einen neuen Ordner unter <aus>, Vorhandenes bleibt unberührt.
    Nur wenn jedes Teil einzeln als dicht gemeldet ist, entsteht dort die Liste FERTIG; ohne sie nimmt bau.py den Ordner nicht an."""
    os.makedirs(aus, exist_ok=True); lauf = tempfile.mkdtemp(prefix='lauf_', dir=aus); fehler = []
    for n, zeilen in szenen.items():
        q = os.path.join(lauf, n+'.sculta'); ziel = os.path.join(lauf, n+'.glb')
        with open(q, 'x') as d: d.write('\n'.join(zeilen)+'\n')
        e = subprocess.run([sculta, 'eval', '--scene', '-u', 'cm', '-o', ziel, q], capture_output=True, text=True)
        s = (e.stdout+e.stderr).strip().splitlines(); namen = teilnamen(zeilen); befund = {}
        for x in s:
            m = re.match(r'- (\S+): (.*)', x)
            if m: befund.setdefault(m[1], []).append(m[2].split())
        schlecht = [k for k in namen if not dicht(befund.get(k, []))]
        da = os.path.isfile(ziel) and os.path.getsize(ziel) > 0
        print(n, 'Rückgabe', e.returncode, 'Teile', len(namen), 'nicht als dicht bestätigt:', len(schlecht), '' if da else 'GLB fehlt')
        for k in schlecht[:8]: print('   ', k, *[' '.join(b)[:160] for b in befund.get(k, [['kein Prüfergebnis']])])
        if e.returncode: print('\n'.join(s[:12]))
        if e.returncode or schlecht or not namen or not da: fehler.append(n)
    if fehler or not szenen: sys.exit('Formenbau fehlgeschlagen: '+(', '.join(fehler) or 'nichts zu bauen')+' (Ordner '+lauf+')')
    liste = os.path.join(lauf, 'FERTIG')      # je Zeile Datei und ihre Teile; erst vollständig schreiben, dann benennen
    with open(liste+'.neu', 'x') as d: d.write(''.join(' '.join([n]+teilnamen(zeilen))+'\n' for n, zeilen in szenen.items()))
    os.rename(liste+'.neu', liste)
    print('FORMORDNER', lauf)
    return lauf


def fertig(ordner, szenen):
    """Name -> Pfad aller Formen eines vollständig gelungenen Laufs. Fehlt eine erwartete Szene, ein Teil oder eine Datei: Abbruch."""
    liste = os.path.join(ordner, 'FERTIG')
    if not os.path.isfile(liste): raise SystemExit('Kein erfolgreicher Formenbau in '+ordner)
    with open(liste) as d: da = {z.split()[0]: z.split()[1:] for z in d if z.strip()}
    pfad = {n: os.path.join(ordner, n+'.glb') for n in szenen}
    fehlt = [n for n, zeilen in szenen.items() if da.get(n) != teilnamen(zeilen) or not os.path.isfile(pfad[n]) or not os.path.getsize(pfad[n])]
    if fehlt or not szenen: raise SystemExit('Formenbau unvollständig oder veraltet: '+(', '.join(fehlt) or 'nichts erwartet')+' (Ordner '+ordner+')')
    return pfad


def exportiert(ergebnis, pfad):
    """Pfad der Ausgabe, wenn Blender FINISHED meldet und die Datei da ist, sonst Abbruch."""
    if ergebnis != {'FINISHED'} or not os.path.isfile(pfad) or not os.path.getsize(pfad): raise SystemExit(f'Export fehlgeschlagen: {pfad} {ergebnis}')
    return pfad


def szenen():
    return {ware: [f'k{ki}_t{ti} = {t[0]}' for ki, (_, teile, _) in enumerate(knoten) for ti, t in enumerate(teile)] for ware, knoten in alle().items()}


def main():
    sculta, aus = sys.argv[1:3]
    bauen(sculta, aus, szenen())


if __name__ == '__main__': main()
