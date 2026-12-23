"""Verstaerkte Eichentuer: Geometrie mit Sculta (Entwurf 22.12.2026).
Aufruf: python -I bau_tuer.py <Zielordner>
Koordinaten (Sculta, Z hoch): x = Breite (Bandseite links, von vorn gesehen), y = Tiefe (Vorderseite bei -y,
wird im GLB zu +Z), z = Hoehe, Ursprung unten in der Mitte. Teilnamen bestimmen Material und UV:
  e_*  Eiche | s_*  Eisen | sd_* Eisen dunkel (Schluesselloch) | nf_*/nb_* Nagelkoepfe vorn/hinten (Pyramiden)."""
import json, random, subprocess, sys
from pathlib import Path
import numpy as np

SCULTA = Path(r'D:\00_Projekte\Reichsgilde\Werkzeuge\sculta\v0.4.7\bin\sculta.exe')
# Masse = Holztuer der heutigen Raeume (Eisentuer + 0,03 breit, + 0,02 hoch); Schmied = lichte Oeffnung im Tuerstock (Blatt 0,973 x 2,15)
BHF = {'Klein': 0.0275, 'Schmied': 0.0275, 'Gross': 0.029, 'Portal': 0.032}   # Bandhalbhoehe als Anteil der Tuerhoehe
GROESSEN = {
    'Klein':   dict(B=0.93, H=2.09, n=5, seed=11),
    'Gross':   dict(B=1.13, H=2.32, n=6, seed=12),
    'Portal':  dict(B=1.57, H=2.69, n=8, seed=13),
    'Schmied': dict(B=0.973, H=2.15, n=5, seed=14),
}
for _k, _g in GROESSEN.items(): _g['bh'] = round(BHF[_k] * _g['H'], 4)
def f(v): return f'{v:.4f}'
def tup(*a): return '(' + ','.join(f(x) for x in a) + ')'

class Skript:
    def __init__(s): s.z = []; s.eisen = []; s.n = 0   # eisen: Vorderansicht-Polygone (x,z) fuer den Flaechenanteil
    def roh(s, name, ausdruck): s.z.append(f'{name} = {ausdruck} | flat()')
    def box(s, name, b, t, h, cx, cy, cz, vorn=None):
        s.roh(name, f'box{tup(b,t,h)} | move{tup(cx,cy,cz)}')
        if vorn is not None and cy - t / 2 <= vorn:
            s.eisen.append([(cx-b/2, cz-h/2), (cx+b/2, cz-h/2), (cx+b/2, cz+h/2), (cx-b/2, cz+h/2)])
    def prisma(s, name, pts, ya, yb):
        """Polygon in der x-z-Ebene, y von ya bis yb."""
        p = ','.join(tup(x, z)[0:0] + '(%s,%s)' % (f(x), f(z)) for x, z in pts)
        s.roh(name, f'extrude2d([{p}],{f(-yb)},{f(-ya)}) | rot(90,0,0)')
    def nagel(s, vorn, x, y, z, r=0.0165, h=0.0135):
        """Pyramide, Basis auf y, Spitze zeigt nach vorn (-y) bzw. hinten (+y)."""
        s.n += 1
        if vorn: s.roh(f'nf_{s.n}', f'cone({f(r)},0,{f(h)},segs=4) | rot(90,0,0) | move{tup(x,y-h/2,z)}')
        else:    s.roh(f'nb_{s.n}', f'cone({f(r)},0,{f(h)},segs=4) | rot(-90,0,0) | move{tup(x,y+h/2,z)}')
        s.eisen.append([(x-r, z-r), (x+r, z-r), (x+r, z+r), (x-r, z+r)]) if vorn else None

def band(s, nm, x0, richtung, laenge, z, bh, yv, yh, n_nagel, auge=True):
    """Zungenband: Lanzettform von der Bandseite. richtung +1: Band beginnt bei x0 und zeigt nach +x."""
    xm = x0 + richtung * 0.58 * laenge; xs = x0 + richtung * laenge
    pts = [(x0, z - bh), (xm, z - bh), (xs, z), (xm, z + bh), (x0, z + bh)]
    if richtung < 0: pts = pts[::-1]
    s.prisma(f's_band{nm}', pts, yv, yh)
    s.eisen.append(pts)
    for k in range(n_nagel):
        t = (0.14 + 0.5 * k / max(1, n_nagel - 1)) if n_nagel > 1 else 0.3
        if n_nagel >= 4:                       # lange Baender: zwei versetzte Reihen
            s.nagel(True, x0 + richtung * t * laenge, yv, z + (0.5 if k % 2 else -0.5) * bh)
        else:
            s.nagel(True, x0 + richtung * t * laenge, yv, z)
    if auge:
        r = 0.016 * (bh / 0.04) ** 0.5
        s.roh(f's_auge{nm}', f'cyl({f(r)},{f(2*bh+0.025)},segs=5) | move{tup(x0 + richtung*r, yv + 0.008, z)}')
        s.eisen.append([(x0, z - bh), (x0 + richtung * 2 * r, z - bh), (x0 + richtung * 2 * r, z + bh), (x0, z + bh)])

def tuer(name, P):
    B, H, n, bh = P['B'], P['H'], P['n'], P['bh']
    R = random.Random(P['seed']); sc = H / 2.07
    s = Skript()
    yv = -0.030                       # Vorderflaeche des Bohlenlagers
    # Bohlen in leicht verschiedenen Breiten
    w = [R.uniform(0.82, 1.18) for _ in range(n)]; summe = sum(w); x = -B / 2
    for i, wi in enumerate(w):
        br = B * wi / summe; xa, xb = x, x + br; x = xb
        g = 0.0035
        xa2 = xa + (g if i else 0); xb2 = xb - (g if i < n - 1 else 0)
        yf = -0.030 - R.uniform(0, 0.005); yb = 0.030 + R.uniform(0, 0.003); hh = H
        s.box(f'e_pl{i}', xb2 - xa2, yb - yf, hh, (xa + xb) / 2 + (g - g) / 2 + ((xa2 - xa) - (xb - xb2)) / 2, (yf + yb) / 2, hh / 2)
    s.box('e_kern', B - 0.01, 0.03, H - 0.10, 0, 0, H / 2)
    zs = [0.15 * H, 0.50 * H, 0.85 * H]
    # Querleisten hinten (Eiche), tragen die Nietkoepfe
    for i, z in enumerate(zs):
        s.box(f'e_latt{i}', B - 0.05, 0.017, 2 * bh + 0.03, 0, 0.0365, z)
    # Baender vorn: unten und oben lang, mitte kurz (Schloss sitzt rechts davon)
    x0 = -B / 2
    for i, (z, L, nn) in enumerate(zip(zs, [0.84 * B, 0.62 * B, 0.84 * B], [6, 3, 6])):
        band(s, i, x0, +1, L, z, bh, -0.043, -0.027, nn)
    # Kantenschutz Schlossseite (senkrecht) und Fuss (Schuh)
    kb = 0.032
    kh = H - 0.07 - 0.04            # Kanten laufen zwischen Schuh und Kopfband, nichts ueberlappt
    s.box('s_kante', kb, 0.091, kh, B / 2 - kb / 2, 0.0045, 0.07 + kh / 2, vorn=-0.01)
    s.box('s_kantel', kb, 0.091, kh, -B / 2 + kb / 2, 0.0045, 0.07 + kh / 2, vorn=-0.01)
    s.box('s_kopf', B, 0.091, 0.04, 0, 0.0045, H - 0.02, vorn=-0.01)
    s.box('s_schuh', B, 0.091, 0.07, 0, 0.0045, 0.035, vorn=-0.01)
    ne = int((H - 0.25) / (0.24 * sc)) + 1
    for k in range(ne):
        z_n = 0.25 + (H - 0.40) * k / max(1, ne - 1)
        if any(abs(z_n - z) < bh + 0.02 for z in zs): continue
        s.nagel(True, B / 2 - kb / 2, -0.041, z_n, r=0.0125, h=0.011)
        s.nagel(True, -B / 2 + kb / 2, -0.041, z_n, r=0.0125, h=0.011)
    nz = 4 if B < 1.0 else 5 if B < 1.3 else 7
    for k in range(nz):
        s.nagel(True, -B / 2 + 0.10 + (B - 0.28) * k / (nz - 1), -0.041, 0.035, r=0.0125, h=0.011)
    for k in range(nz - 1):
        s.nagel(True, -B / 2 + 0.14 + (B - 0.35) * k / (nz - 2), -0.041, H - 0.02, r=0.0125, h=0.011)
    # Kastenschloss
    lb, lh = 0.20 * sc, 0.155 * sc; lx = B / 2 - kb - 0.5 * lb - 0.012; lz = 0.43 * H
    s.box('s_schloss', lb, 0.026, lh, lx, -0.039, lz, vorn=-0.01)
    s.box('s_blech', 0.07 * sc, 0.006, 0.098 * sc, lx, -0.055, lz, vorn=-0.01)
    s.box('sd_schluessel', 0.017 * sc, 0.0015, 0.046 * sc, lx, -0.0583, lz - 0.005 * sc)
    for sx in (-1, 1):
        for sz in (-1, 1):
            s.nagel(True, lx + sx * (lb / 2 - 0.020), -0.052, lz + sz * (lh / 2 - 0.020), r=0.013, h=0.010)
    # Klopfring (Eisenring am Buegel)
    rr = 0.055 * sc; rz = 0.60 * H; rx = lx
    s.roh('s_ring', f'torus({f(rr)},{f(0.0105*sc)},segs=14,rings=4) | rot(90,0,0) | move{tup(rx, -0.047, rz)}')
    s.box('s_buegel', 0.045 * sc, 0.024, 0.036 * sc, rx, -0.045, rz + rr + 0.006, vorn=-0.01)
    # Rueckseite: Riegel mit Fuehrungen, Nietkoepfe auf den Leisten
    z_r = 0.43 * H
    s.box('s_riegel', 0.74 * B, 0.012, 0.034 * sc, 0.06 * B, 0.0515, z_r)
    for gi, xg in enumerate((-0.22 * B, 0.30 * B)):
        s.box(f's_fuehr{gi}', 0.045 * sc, 0.022, 0.07 * sc, xg, 0.049, z_r)
    s.box('s_knauf', 0.034 * sc, 0.020, 0.052 * sc, -0.31 * B, 0.050, z_r)
    nb = int((B - 0.2) / 0.15) + 1
    for i, z in enumerate(zs):
        for k in range(nb):
            s.nagel(False, -B / 2 + 0.10 + (B - 0.22) * k / (nb - 1), 0.0455, z, r=0.0095, h=0.008)
    return s

def fern(name, P):
    B, H, bh = P['B'], P['H'], P['bh']
    s = Skript()
    s.box('e_platte', B, 0.06, H, 0, 0, H / 2)
    for i, z in enumerate([0.15 * H, 0.50 * H, 0.85 * H]):
        L = (0.84 if i != 1 else 0.62) * B
        s.box(f's_band{i}', L, 0.014, 2 * bh, -B / 2 + L / 2, -0.037, z)
    s.box('s_kante', 0.04, 0.074, H - 0.04, B / 2 - 0.02, 0, (H - 0.04) / 2)
    s.box('s_kantel', 0.04, 0.074, H - 0.04, -B / 2 + 0.02, 0, (H - 0.04) / 2)
    s.box('s_kopf', B, 0.074, 0.04, 0, 0, H - 0.02)
    return s

def tor():
    """Beschlagenes Bogentor des Schmieds (nur zum Ansehen): zwei Fluegel, Segmentbogen, Mass wie portal.py."""
    innen, ansatz, stich = 1.11, 2.61, 0.115
    r = (innen ** 2 + stich ** 2) / (2 * stich)
    kante = lambda x: ansatz + stich - r + (((r) ** 2 - x * x) ** 0.5)
    s = Skript(); R = random.Random(21); bh = 0.062; dy = 0.052
    for ei, e in enumerate((-1, 1)):             # e=-1: linker Fluegel, Bandseite aussen
        n = 6; x = e * innen
        for i in range(n):
            xa = e * innen * (1 - i / n); xb = e * innen * (1 - (i + 1) / n)
            lo, hi = sorted((xa, xb)); lo += 0.0035; hi -= 0.0035
            if i == n - 1: lo, hi = (min(xa, xb) + 0.006, max(xa, xb) - 0.0035) if e < 0 else (min(xa, xb) + 0.0035, max(xa, xb) - 0.006)
            pts = [(lo, 0), (hi, 0), (hi, kante(hi) - 0.01), (lo, kante(lo) - 0.01)]
            s.prisma(f'e_pl{ei}{i}', pts, -dy - R.uniform(0, 0.005), dy + R.uniform(0, 0.003))
        zs = [0.45, 1.35, 2.25]
        for i, z in enumerate(zs):
            s.box(f'e_latt{ei}{i}', innen - 0.06, 0.020, 2 * bh + 0.03, e * innen / 2 + 0.0, dy + 0.007, z)
        x0 = e * innen
        for i, (z, L, nn) in enumerate(zip(zs, [0.84 * innen, 0.84 * innen, 0.84 * innen], [5, 5, 5])):
            # Band ab Aussenkante nach innen: richtung zeigt zur Mitte
            band(Skript_ns(s, f'{ei}'), f'{ei}{i}', x0, -e, L, z, bh, -dy - 0.014, -dy + 0.004, nn)
        s.box(f's_kante{ei}', 0.04, 0.12, 2.52, e * 0.027, 0, 0.07 + 1.26)
        s.box(f's_schuh{ei}', innen, 0.12, 0.07, e * innen / 2, 0, 0.035)
        s.roh(f's_ring{ei}', f'torus(0.075,0.014,segs=14,rings=4) | rot(90,0,0) | move{tup(e*0.16, -dy-0.026, 1.20)}')
        s.box(f's_buegel{ei}', 0.05, 0.03, 0.04, e * 0.16, -dy - 0.016, 1.285)
        for k in range(10):
            s.nagel(True, e * 0.030, -dy - 0.04, 0.24 + k * 0.24, r=0.017, h=0.014)
    s.box('s_schloss', 0.24, 0.04, 0.17, -0.20, -dy - 0.02, 0.97)
    s.box('s_blech', 0.08, 0.008, 0.10, -0.20, -dy - 0.044, 0.97)
    s.box('sd_schluessel', 0.02, 0.002, 0.05, -0.20, -dy - 0.048, 0.96)
    s.box('s_riegel', 2.0, 0.020, 0.05, 0, dy + 0.040, 1.00)
    for gi, xg in enumerate((-0.7, 0.0, 0.7)):
        s.box(f's_fuehr{gi}', 0.07, 0.032, 0.10, xg, dy + 0.034, 1.00)
    return s

class Skript_ns:
    """Schmaler Umweg: gibt Teilnamen einen Zusatz, damit Teile zweier Fluegel nicht kollidieren."""
    def __init__(s, basis, zus): s.b = basis; s.z = zus
    def prisma(s, n, *a): s.b.prisma(n, *a)
    def nagel(s, vorn, x, y, z, **k):
        s.b.n += 1; s.b.nagel(vorn, x, y, z, **k)
    def roh(s, n, a): s.b.roh(n, a)
    @property
    def eisen(s): return s.b.eisen

def flaechenanteil(s, B, H, schritt=0.005):
    xs = np.arange(-B / 2 + schritt / 2, B / 2, schritt); zs = np.arange(schritt / 2, H, schritt)
    X, Z = np.meshgrid(xs, zs); m = np.zeros(X.shape, bool)
    for pts in s.eisen:
        n = len(pts); inn = np.zeros(X.shape, bool)
        for i in range(n):
            (x1, z1), (x2, z2) = pts[i], pts[(i + 1) % n]
            if z1 == z2: continue
            c = ((z1 > Z) != (z2 > Z)) & (X < (x2 - x1) * (Z - z1) / (z2 - z1) + x1)
            inn ^= c
        m |= inn
    return float(m.sum() * schritt * schritt / (B * H))

def schreiben_und_bauen(ziel, name, skript):
    p = ziel / f'{name}.sculta'
    with p.open('x', encoding='utf8') as fh: fh.write('\n'.join(skript.z) + '\n')
    o = ziel / f'{name}.glb'
    r = subprocess.run([str(SCULTA), 'eval', '--scene', '--out', str(o), '--json', str(p)], capture_output=True, text=True, creationflags=0x08000040)
    d = json.loads(r.stdout)
    if not d['ok']: print(r.stdout[:3000]); sys.exit(1)
    tris = sum(v['tris'] for v in d['parts'].values())
    return tris, d.get('warnings')

if __name__ == '__main__':
    ziel = Path(sys.argv[1]); ziel.mkdir(parents=True)
    bericht = {}
    for nm, P in GROESSEN.items():
        s = tuer(nm, P)
        t, w = schreiben_und_bauen(ziel, nm.lower(), s)
        fe = fern(nm, P); tf, _ = schreiben_und_bauen(ziel, nm.lower() + '_fern', fe)
        bericht[nm] = dict(tris_roh=t, tris_fern=tf, eisen_anteil=round(flaechenanteil(s, P['B'], P['H']), 3), warnungen=w)
        print(nm, bericht[nm])
    t = tor(); tt, w = schreiben_und_bauen(ziel, 'tor', t)
    bericht['Tor'] = dict(tris_roh=tt, warnungen=w)
    (ziel / 'masse.json').write_text(json.dumps(bericht, indent=1), encoding='utf8')
