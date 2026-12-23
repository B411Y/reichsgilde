"""Beinverband (Versehrung VS-1, zweite Fassung): eine durchgehende Leinenbahn, von unten nach oben um den Unterschenkel gewickelt.
python -I verband_wickel.py <figuren-ordner> <ausgabe-ordner> <sculta.exe>
Ablauf: Querschnitte des Trägers messen -> Bahn Windung für Windung auf Haut bzw. untere Lage legen -> Sculta formt Bahn, Ende und Fernring
(sheet) -> unsichtbare Innenseiten weglassen und Bahn-UV setzen (kann Sculta nicht: es kennt nur geschlossene Körper und Atlas-UV).
Alles in Metern, Modellraum des Körpers in Ruhelage; Sculta ist Z-oben: Sculta (x,y,z) = glTF (x,-z,y).
"""
import sys, subprocess, json, struct
from pathlib import Path
import numpy as np
hier = Path(__file__).parent
exec(open(hier / 'glbinfo.py', encoding='utf8').read().split('def main')[0])
_alt = open(hier / 'verband_bauen_modellraum.py', encoding='utf8').read()
exec(_alt[_alt.index('def dreiecke'):_alt.index('def radien')])  # Querschnitte wie in der ersten Fassung
FIG, AUS, SCULTA = Path(sys.argv[1]), Path(sys.argv[2]), sys.argv[3]
AUS.mkdir(parents=True, exist_ok=True)
RIGS = [
    ('stadt', 'koerper/m_m1.glb', ('calf_l', 'calf_r'), ('foot_l', 'foot_r'), ['Tripo_mensch_Koerper'], 0.002, (.35, .69)),
    ('probe', 'probe/passant_probe.glb', ('LeftLowerLeg', 'RightLowerLeg'), ('LeftFoot', 'RightFoot'), ['Nah_cotte'], 0.0, (.42, .74)),
]
DICKE = 0.0009
SPALTEN = 18         # je Umlauf
WINDUNGEN = 4.6
UEBER = 0.36         # Anteil der Bahn unter der nächsten Windung


class Traeger:
    """Radius der gespannten Unterlage (konvexe Hülle des Querschnitts) je Winkel und Höhe, im Gelenkraum."""
    def __init__(s, g, namen, gelenk, y0, y1, auf):
        tri, _, s.welt = dreiecke(g, namen, gelenk)
        s.ys = np.linspace(y0 - .02, y1 + .02, 60); s.wi = np.linspace(0, 2 * np.pi, 361)
        s.m = []; s.r = []
        for y in s.ys:
            h = huelle(ring(tri, y)); m = (h.min(0) + h.max(0)) / 2; q = np.r_[h, h[:1]] - m
            r = np.zeros(361)
            for a, b in zip(q[:-1], q[1:]):
                d = b - a; c = np.cos(s.wi) * d[1] - np.sin(s.wi) * d[0]
                with np.errstate(all='ignore'):
                    t = (a[0] * d[1] - a[1] * d[0]) / c; u = (a[0] * np.sin(s.wi) - a[1] * np.cos(s.wi)) / c
                ok = np.isfinite(t) & (t > 0) & (u >= -1e-6) & (u <= 1 + 1e-6); r[ok] = np.maximum(r[ok], t[ok])
            s.m.append(m); s.r.append(r + auf)
        s.m = np.array(s.m); s.r = np.array(s.r)
        k = np.ones(9) / 9                 # Mittellinie glätten, Radien gleich mitführen
        gl = np.stack([np.convolve(np.pad(s.m[:, i], 4, 'edge'), k, 'valid') for i in (0, 1)], 1)
        s.r += (s.m - gl)[:, :1] * np.cos(s.wi) + (s.m - gl)[:, 1:] * np.sin(s.wi); s.m = gl

    def radius(s, a, y):
        j = np.interp(y, s.ys, np.arange(len(s.ys))); i = np.minimum(np.asarray(j, int), len(s.ys) - 2); f = j - i
        k = np.round(np.degrees(np.mod(a, 2 * np.pi))).astype(int)
        return s.r[i, k] * (1 - f) + s.r[i + 1, k] * f

    def punkt(s, a, y, r):
        mx = np.interp(y, s.ys, s.m[:, 0]); mz = np.interp(y, s.ys, s.m[:, 1])
        return (s.welt @ np.array([mx + r * np.cos(a), y, mz + r * np.sin(a), 1]))[:3]


def baue(g, gelenk, fuss, namen, auf, seite, zone):
    ib = g.inv_bind()[g.names.index(gelenk)]
    L = (ib @ np.linalg.inv(g.inv_bind()[g.names.index(fuss)]))[1, 3]
    y0, y1 = zone[0] * L, zone[1] * L                       # y wächst zum Fuß
    T = Traeger(g, namen, gelenk, y0, y1, auf)
    rng = np.random.default_rng(1480 if seite == 'l' else 1481)
    vz = 1 if seite == 'l' else -1
    vorn = ib[:3, :3] @ np.array([(.75 if auf else 1.2) * vz, 0, .66])  # das Ende liegt vorn außen
    a_ende = np.arctan2(vorn[2], vorn[0])
    n = int(round(WINDUNGEN * SPALTEN)) + 1
    s = np.linspace(0, WINDUNGEN, n)
    a = a_ende + vz * 2 * np.pi * (s - WINDUNGEN)
    # Vorschub: die erste und die letzte Windung laufen fast flach, dazwischen Schraube
    v = np.clip((s - .30) / .5, 0, 1) * np.clip((WINDUNGEN - .70 - s) / .5, 0, 1)
    v = v * v * (3 - 2 * v); weg = np.r_[0, np.cumsum((v[1:] + v[:-1]) / 2)]; breite = (y1 - y0) / (1 + (1 - UEBER) * weg[-1] * WINDUNGEN / (n - 1)); weg /= weg[-1]
    unruhe = sum(rng.normal(0, .0011) * np.sin(2 * np.pi * f * s + rng.uniform(0, 6.3)) for f in (.37, .61, .93, 1.4, 2.3))
    schraeg = .0052 * np.cos(a - a_ende + .5) * (1 - .55 * np.exp(-s / .5))
    unten = y1 - (y1 - y0 - breite) * weg + schraeg + unruhe
    hoch = breite * (1 + .05 * np.sin(2 * np.pi * .8 * s + 1.1))
    # Bahn auflegen: Unterlage (gespannt über die Sehne zwischen zwei Spalten) + Luft + Zahl der unteren Lagen
    q = np.array([0, .52, 1.0]); spanne = np.pi / SPALTEN      # quer: Oberkante, Mitte, Unterkante
    Y = unten[:, None] - hoch[:, None] * (1 - q)
    Y[-1] += [.004, .001, 0]

    # Grundfläche je Spaltenrichtung: kleinster Vieleckzug über die gespannte Unterlage (Sehnen schneiden nirgends ein)
    gy = np.linspace(y0 - .015, y1 + .02, 180); wk = a_ende + 2 * np.pi * np.arange(SPALTEN) / SPALTEN
    grund = np.zeros((SPALTEN, len(gy))); teilung = 2 * np.pi / SPALTEN; u = np.linspace(0, 1, 25)
    for j, y in enumerate(gy):
        r = np.array([T.radius(w, y) for w in wk]); haut = np.array([[max(T.radius(w + t * teilung, y + d) for d in (-.0045, 0, .0045)) for t in u] for w in wk])
        for _ in range(400):
            r2 = np.roll(r, -1)
            sehne = r[:, None] * r2[:, None] * np.sin(teilung) / (r[:, None] * np.sin(teilung * u) + r2[:, None] * np.sin(teilung * (1 - u)))
            fehlt = haut - sehne; m = fehlt.argmax(1); f = fehlt[np.arange(SPALTEN), m]; f = np.where(f > 1e-6, f, 0); g1 = 1 - u[m]; g2 = u[m]; q2 = g1 ** 2 + g2 ** 2
            if f.max() < 1e-5: break
            r = np.maximum(r + f * g1 / q2, np.roll(r2 + f * g2 / q2, 1))
        grund[:, j] = r
    R = np.zeros((n, 3)); oben_ = grund.copy()                 # oben_: Außenfläche der bisher gewickelten Lagen je Richtung
    def spalte(i): return int(round((a[i] - a_ende) / teilung)) % SPALTEN
    def einpassen(c, ys, luft):
        """Kleinste Knickreihe über der bisherigen Außenfläche der Richtung c an den Höhen ys, mit Luft je Knick."""
        m = (gy >= ys[0] - .0005) & (gy <= ys[-1] + .0005); y = gy[m]; soll = oben_[c, m] + np.interp(y, ys, luft)
        r = np.interp(ys, y, soll)
        for _ in range(80):
            f = soll - np.interp(y, ys, r); j = f.argmax()
            if f[j] < 1e-5: break
            k = min(max(np.searchsorted(ys, y[j]) - 1, 0), len(ys) - 2); t = np.clip((y[j] - ys[k]) / (ys[k + 1] - ys[k]), 0, 1)
            g2 = (1 - t) ** 2 + t ** 2; r[k] += f[j] * (1 - t) / g2; r[k + 1] += f[j] * t / g2
        return r
    for i in range(n):
        c = spalte(i); erste = s[i] < 1
        R[i] = einpassen(c, Y[i], np.array([.0009, .0012, .0009]) + (0 if auf else .0004) if erste else np.array([.0004, .0004, .0003])) + DICKE / 2
        m = (gy >= Y[i, 0]) & (gy <= Y[i, 2]); oben_[c, m] = np.maximum(oben_[c, m], np.interp(gy[m], Y[i], R[i]) + DICKE / 2)
    haut_r = lambda i, k: np.interp(Y[i, k], gy, grund[spalte(i)])
    kurz = np.zeros((n, 3)); kurz[-1] = [1.6, .8, 0]; kurz[-2] = [.9, .4, 0]; kurz[-3] = [.3, .1, 0]   # Ende schräg geschnitten (Spalten)
    P = np.array([[T.punkt(a[i], Y[i, k], R[i, k]) for k in range(3)] for i in range(n)])
    voll = P.copy()
    for i in range(n - 3, n):
        for k in range(3):
            t = i - kurz[i, k]; j = min(int(t), n - 2); P[i, k] = voll[j, k] * (1 - t + j) + voll[j + 1, k] * (t - j)   # auf der eigenen Bahn
    # eingestecktes Ende: schmaler Zipfel, der unter der Unterkante der letzten Windung hervorkommt
    iz = n - 1 - int(.10 * SPALTEN) - 1; b = []
    for j, t in enumerate((0, .4, .75, 1.0)):
        yy = Y[iz, 2] - .006 + .030 * t; aa = a[iz] + vz * (.10 + .16 * t); hw = (.13, .125, .10, .045)[j]
        reihe = []
        for k in (-1, 0, 1):
            w = aa + k * hw
            x_ = ((w - a_ende) / teilung) % SPALTEN; c0 = int(x_); fr = x_ - c0
            decke = max((1 - fr) * np.interp(y_, gy, oben_[c0]) + fr * np.interp(y_, gy, oben_[(c0 + 1) % SPALTEN]) for y_ in np.linspace(yy - (.004 if t > .3 else 0), yy + .004, 5)) + .0002
            reihe.append(T.punkt(w, yy + .002 * k * vz, decke + DICKE / 2 + .0002 + (0 if j else -.0006) + .0004 * (k == 0)))
        b.append(reihe)
    # Fernfassung: geschlossener Ring, 12 Seiten, 3 Reihen
    fern = []
    for yy in (y1 - .001, y1 - .012, y0 + .012, y0 + .001):
        fern.append([T.punkt(w, yy, T.radius(w, yy) / np.cos(np.pi / 12) + (.0018 if yy in (y1 - .001, y0 + .001) else .0032))
                     for w in 2 * np.pi * np.arange(12) / 12])
    skal = [np.array([R[i, k] - DICKE / 2 - haut_r(i, k) for i in range(n)]) * 1000 for k in range(3)]
    print('  Innenseite über Träger mm (Ober-/Mitte/Unterkante, Median und Max): ' + ', '.join(f'{np.median(q_):.1f}/{q_.max():.1f}' for q_ in skal), ' erste Windung unten', skal[2][:SPALTEN].round(1).max(), 'letzte oben', skal[0][-SPALTEN:].round(1).max(), 'Breite mm', round(breite * 1000, 1))
    return P, np.array(b), np.array(fern), a, s, L, T


def liste(P):
    return '[' + ','.join('[' + ','.join('(%.5f,%.5f,%.5f)' % (p[0], -p[2], p[1]) for p in r) + ']' for r in P) + ']'


def netz(g, name):
    x, f, ab = [], [], 0
    for nm, _, p in g.teile():
        if nm != name: continue
        v = g.arr(p['attributes']['POSITION']).astype(float); x.append(v)
        f.append((g.arr(p['indices']).reshape(-1, 3).astype(int) if 'indices' in p else np.arange(len(v)).reshape(-1, 3)) + ab); ab += len(v)
    return np.concatenate(x), np.concatenate(f)


def schreibe(pfad, teile):
    """Kleine GLB: je Teil Punkte, Normalen, UV, Dreiecke."""
    bin_, bv, acc, mesh, node = b'', [], [], [], []
    def rein(a, typ, komp, ziel, **k):
        nonlocal bin_
        bin_ += b'\0' * (-len(bin_) % 4); bv.append(dict(buffer=0, byteOffset=len(bin_), byteLength=a.nbytes, target=ziel)); bin_ += a.tobytes()
        acc.append(dict(bufferView=len(bv) - 1, componentType=komp, count=len(a) if typ != 'SCALAR' else a.size, type=typ, **k)); return len(acc) - 1
    for name, x, n, uv, f in teile:
        x = x.astype('<f4'); p = rein(x, 'VEC3', 5126, 34962, min=x.min(0).tolist(), max=x.max(0).tolist())
        at = dict(POSITION=p, NORMAL=rein(n.astype('<f4'), 'VEC3', 5126, 34962), TEXCOORD_0=rein(uv.astype('<f4'), 'VEC2', 5126, 34962))
        mesh.append(dict(name=name, primitives=[dict(attributes=at, indices=rein(f.astype('<u2').ravel(), 'SCALAR', 5123, 34963), material=0)]))
        node.append(dict(name=name, mesh=len(mesh) - 1))
    bin_ += b'\0' * (-len(bin_) % 4)
    j = dict(asset=dict(version='2.0', generator='Sculta 0.4.7 + verband_wickel.py'), scene=0, scenes=[dict(nodes=list(range(len(node))))], nodes=node, meshes=mesh,
             materials=[dict(name='leinen', pbrMetallicRoughness=dict(baseColorFactor=[.62, .56, .47, 1], metallicFactor=0, roughnessFactor=.95))],
             accessors=acc, bufferViews=bv, buffers=[dict(byteLength=len(bin_))])
    js = json.dumps(j).encode(); js += b' ' * (-len(js) % 4)
    Path(pfad).write_bytes(struct.pack('<III', 0x46546C67, 2, 28 + len(js) + len(bin_)) + struct.pack('<II', len(js), 0x4E4F534A) + js
                           + struct.pack('<II', len(bin_), 0x004E4942) + bin_)


def normalen(x, f, winkel=60):
    """Weiche Normalen je Ecke bis zum Grenzwinkel (wie Sculta smooth), Ecken zusammengefasst."""
    schl = np.unique(np.round(x, 6), axis=0, return_inverse=True)[1].ravel()
    fn = np.cross(x[f[:, 1]] - x[f[:, 0]], x[f[:, 2]] - x[f[:, 0]]); fe = fn / (np.linalg.norm(fn, axis=1, keepdims=True) + 1e-15)
    bei = {}
    for i, t in enumerate(f):
        for e in t: bei.setdefault(schl[e], []).append(i)
    N = np.zeros((len(f), 3, 3)); c = np.cos(np.radians(winkel))
    for i, t in enumerate(f):
        for k, e in enumerate(t):
            N[i, k] = sum(fn[j] for j in bei[schl[e]] if fe[j] @ fe[i] > c)
    return N / (np.linalg.norm(N, axis=2, keepdims=True) + 1e-15)


def fertig(name, x, f, P, uvvon, ring_zu, achse, behalte):
    """Sculta-Netz -> Sichtnetz. uvvon(i,k) = UV je Gitterpunkt; behalte(I,K,innen,schmal) = welche Dreiecke bleiben."""
    ni, nk = P.shape[:2]; G = P.reshape(-1, 3)
    # Gitternormalen (vom Bein weg)
    du = np.gradient(P, axis=0) if not ring_zu else np.roll(P, -1, 1) - np.roll(P, 1, 1)
    dv = np.gradient(P, axis=1) if not ring_zu else np.gradient(P, axis=0)
    nn = np.cross(du, dv); nn /= np.linalg.norm(nn, axis=2, keepdims=True)
    weg = P - np.array([[achse(p) for p in r] for r in P]); nn *= np.sign((nn * weg).sum(2, keepdims=True)); nn = nn.reshape(-1, 3)
    kand = np.concatenate([G + nn * DICKE / 2, G - nn * DICKE / 2])
    d = np.array([((kand - p) ** 2).sum(1) for p in x]); idx = d.argmin(1)
    fehler = np.sqrt(d.min(1)).max()
    innen = idx >= len(G); idx = idx % len(G); I, K = idx // nk, idx % nk
    bleibt = np.array([behalte(I[t], K[t], innen[t]) for t in f])
    f = f[bleibt]; N = normalen(x, f)
    ecken, dreie, bild = [], [], {}
    for t, nt in zip(f, N):
        dr = []
        for e, m in zip(t, nt):
            uv = uvvon(I[e], K[e], innen[e], I[t], K[t]); s = (tuple(np.round(x[e], 6)), tuple(np.round(m, 2)), tuple(np.round(uv, 4)))
            if s not in bild: bild[s] = len(ecken); ecken.append((x[e], m, uv))
            dr.append(bild[s])
        dreie.append(dr)
    print(f'  {name}: {len(dreie)} Dreiecke, {len(ecken)} Punkte, größte Zuordnung {fehler * 1000:.2f} mm')
    return name, np.array([e[0] for e in ecken]), np.array([e[1] for e in ecken]), np.array([e[2] for e in ecken]), np.array(dreie)


erg = {}
for rig, datei, gelenke, fuesse, namen, auf, zone in RIGS:
    g = Glb(FIG / datei); zeilen = ['# Beinverband VS-1, erzeugt von verband_wickel.py. Meter, Modellraum des Körpers (Ruhelage), Z oben.']; form = {}
    for gel, fus, se in zip(gelenke, fuesse, 'lr'):
        form[se] = B = baue(g, gel, fus, namen, auf, se, zone)
        zeilen += [f'bahn_{se} = sheet({liste(B[0])}, t={DICKE})', f'zipfel_{se} = sheet({liste(B[1])}, t={DICKE})', f'ring_{se} = sheet({liste(B[2])}, t={DICKE}, closed=true)']
    sc = AUS / f'verband_{rig}.sculta'; roh = AUS / f'verband_{rig}_roh.glb'; sc.write_text('\n'.join(zeilen) + '\n', encoding='utf8')
    r = subprocess.run([SCULTA, 'eval', '--no-strict', '--scene', '-o', str(roh), str(sc)], capture_output=True, text=True, timeout=120)
    print(rig, r.returncode, r.stdout[-300:], r.stderr[-300:])
    h = Glb(roh); teile = []
    for se in 'lr':
        P, Z, F, a, s, L, T = form[se]; ni = len(P)
        iw = np.linalg.inv(T.welt)
        def achse(p):
            q = iw @ np.r_[p, 1]; return (T.welt @ np.array([np.interp(q[1], T.ys, T.m[:, 0]), q[1], np.interp(q[1], T.ys, T.m[:, 1]), 1]))[:3]
        frei = ni - 3 - SPALTEN                       # ab hier liegt keine Windung mehr darüber
        def uv_bahn(i, k, innen, It, Kt):
            ob = It.min() >= frei
            v = (0, .52, 1)[k] if not innen else ((.03 if k == 0 else .97) if k != 1 else .52)
            v = min(max(v, .015), .985)
            return s[i] * 2.0, (v + (1 if ob else 0)) / 2
        def halt_bahn(I, K, innen):
            if innen.all(): return False
            if not innen.any(): return True
            if (K == 2).all(): return True            # Unterkante: sichtbarer Absatz
            if (I == ni - 1).all(): return True       # Schnittende
            return bool((K == 0).all() and I.min() >= frei)
        x, f = netz(h, f'bahn_{se}'); A = fertig(f'leinen_{se}', x, f, P, uv_bahn, False, achse, halt_bahn)
        x, f = netz(h, f'zipfel_{se}')
        C = fertig('z', x, f, Z, lambda i, k, inn, It, Kt: (.1 + i * .06, .5 + (.10 + .4 * k) / 2 if k < 2 else .5 + .985 / 2), False, achse,
                   lambda I, K, inn: not inn.all() and not (inn.any() and (I == 0).all()))
        teile.append((A[0], np.r_[A[1], C[1]], np.r_[A[2], C[2]], np.r_[A[3], C[3]], np.r_[A[4], C[4] + len(A[1])]))
        x, f = netz(h, f'ring_{se}')
        teile.append(fertig(f'fern_{se}', x, f, F, lambda i, k, inn, It, Kt: ((k if not (Kt.max() == 11 and Kt.min() == 0 and k == 0) else 12) / 6, .5 + (.95 - .3 * i) / 2), True, achse,
                            lambda I, K, inn: not inn.any()))
        lok = (iw @ np.c_[teile[-2][1], np.ones(len(teile[-2][1]))].T).T
        erg[f'{rig}_{se}'] = dict(dreiecke_nah=len(teile[-2][4]), dreiecke_fern=len(teile[-1][4]), segment_m=round(float(L), 4),
                                  von=round(float(lok[:, 1].min() / L), 3), bis=round(float(lok[:, 1].max() / L), 3))
    schreibe(AUS / f'verband_{rig}.glb', teile)
(AUS / 'verband_masse.json').write_text(json.dumps(erg, indent=1), encoding='utf8'); print(json.dumps(erg, indent=1))
