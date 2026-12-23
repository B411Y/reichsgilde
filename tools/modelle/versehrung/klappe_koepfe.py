"""Augenklappe (Versehrung VS-1, zweite Fassung): für den Stadtkopf m_m1 und die Porträtköpfe, je links und rechts.
python -I klappe_koepfe.py <figuren-ordner> <ausgabe-ordner> <sculta.exe>
Schale: glatte Kuppel (schiefe Ebene plus Wölbung), so weit angehoben, dass sie Lid, Wimpern und Braue überall frei lässt, Rand weich zur Haut.
Riemen: runde Raumkurve um den Kopf (über dem nahen Ohr, schräg über die Stirn, um den Hinterkopf); im Grundriss straff gespannt (konvexe Hülle).
Sculta formt beide Bleche; Innenseiten fallen weg, UV wie in verband_wickel.py (fertig). Maße in Metern; Porträtköpfe werden dafür durch 9,4098 geteilt.
"""
import sys, subprocess, json
from pathlib import Path
import numpy as np
hier = Path(__file__).parent
exec(open(hier / 'glbinfo.py', encoding='utf8').read().split('def main')[0])
_a = open(hier / 'verband_bauen_modellraum.py', encoding='utf8').read(); exec(_a[_a.index('def kreuz'):_a.index('def radien')])
_a = open(hier / 'verband_wickel.py', encoding='utf8').read(); exec(_a[_a.index('def liste'):_a.index('erg = {}')])
FIG, AUS, SCULTA = Path(sys.argv[1]), Path(sys.argv[2]), sys.argv[3]
AUS.mkdir(parents=True, exist_ok=True)
MASS = 9.4098
DICKE = .0014
SPALT_SCHALE, SPALT_RIEMEN, BREITE, NR = .0028, .0013, .0085, 40
KOEPFE = [('stadt', 'koerper/m_m1.glb', 1.0)] + [(k, f'koepfe/{k}/{k}_kopf_v6.glb', MASS) for k in ('m_m1', 'm_m2', 'm_m3', 'm_m4', 'm_w1', 'm_w2', 'm_w3', 'm_w4')]


class Kopf:
    def __init__(s, datei, mass):
        g = Glb(FIG / datei); tris, wim = [], []
        for name, _, p in g.teile():
            if name.endswith(('_Kopf', '_Wimpern')):
                x = g.arr(p['attributes']['POSITION']).astype(float) / mass; tris.append(x[g.arr(p['indices']).reshape(-1, 3).astype(int)])
                if name.endswith('_Wimpern'): wim.append(x)
        s.T = np.concatenate(tris); w = np.concatenate(wim); s.auge = {}
        for se, vz in (('l', 1), ('r', -1)):
            q = w[w[:, 0] * vz > 0]; s.auge[se] = (q.min(0) + q.max(0)) / 2
        s.e1 = s.T[:, 1] - s.T[:, 0]; s.e2 = s.T[:, 2] - s.T[:, 0]
        # Ohrspitze und Kopfachse
        x = s.T.reshape(-1, 3); y = s.auge['l'][1]; band = x[(x[:, 1] > y - .06) & (x[:, 1] < y + .05)]
        s.achse = np.array([0, (band[:, 2].max() + band[:, 2].min()) / 2 - .003])
        s.ohr = x[(np.abs(x[:, 2] - s.achse[1]) < .035) & (np.abs(x[:, 0]) > np.abs(band[:, 0]).max() - .010) & (np.abs(x[:, 1] - y) < .06)][:, 1].max()

    def strahl(s, o, d):
        h = np.cross(d, s.e2); a = (s.e1 * h).sum(1); ok = np.abs(a) > 1e-13; f = np.where(ok, 1 / np.where(ok, a, 1), 0)
        q0 = o - s.T[:, 0]; u = f * (q0 * h).sum(1); q = np.cross(q0, s.e1); v = f * (q @ d); t = f * (s.e2 * q).sum(1)
        m = ok & (u >= -1e-6) & (v >= -1e-6) & (u + v <= 1 + 1e-6) & (t > 0); return t[m].min() if m.any() else np.nan


def schale(K, m, vz):
    ringe, nv = 5, 16; mx = m[0] + vz * .003; my = m[1] - .0005; r = np.array([.02, .3, .58, .82, 1.0]); th = 2 * np.pi * np.arange(nv) / nv
    X = mx + .0215 * r[:, None] * np.cos(th); Y = my + .0178 * r[:, None] * np.sin(th) * (1 + .06 * np.sin(th))
    def boden(x, y):
        z = [.35 - K.strahl(np.array([x + dx, y + dy, .35]), np.array([0, 0, -1.])) for dx, dy in ((0, 0), (.003, 0), (-.003, 0), (0, .003), (0, -.003))]
        z = [q for q in z if not np.isnan(q)]; return max(z) if z else np.nan
    rf = np.linspace(.05, 1, 7); wf = 2 * np.pi * np.arange(24) / 24                     # dichte Proben
    px = (.0215 * rf[:, None] * np.cos(wf)).ravel(); py = (.0178 * rf[:, None] * np.sin(wf) * (1 + .06 * np.sin(wf))).ravel()
    B = np.array([boden(mx + a, my + b) for a, b in zip(px, py)]); ok = ~np.isnan(B); px, py, B = px[ok], py[ok], B[ok]
    form = lambda x, y, p: p[0] * x + p[1] * y - p[2] * ((x / .0215) ** 2 + (y / .0178) ** 2) ** 1.3
    beste = None
    for sx in np.linspace(-.9, .3, 25) * vz:
        for sy in np.linspace(-.5, .5, 21):
            for w in (.003, .0045, .006):
                f = form(px, py, (sx, sy, w)); h = (B - f).max(); spalt = f + h - B
                wert = spalt.mean() + .4 * spalt[-24:].max()
                if beste is None or wert < beste[0]: beste = (wert, sx, sy, w, h)
    _, sx, sy, w, h = beste; h += SPALT_SCHALE + DICKE / 2; rand = np.array([boden(mx + .0215 * np.cos(t), my + .0178 * np.sin(t) * (1 + .06 * np.sin(t))) for t in wf])
    ueber = form(.0215 * np.cos(wf), .0178 * np.sin(wf) * (1 + .06 * np.sin(wf)), (sx, sy, w)) + h - rand - .0015; ueber = np.where(np.isnan(ueber), .004, ueber)
    c = np.fft.rfft(ueber) / 24; tief = lambda t: (c[0].real + 2 * sum((c[k] * np.exp(1j * k * t)).real for k in (1, 2, 3))) - .0015
    Z = form(X - mx, Y - my, (sx, sy, w)) + h - np.clip(np.array([[tief(t) for t in th]]), 0, .007) * (np.clip((r - .55) / .45, 0, 1) ** 2)[:, None]
    P = np.stack([X, Y, Z], 2); P[0] = P[0].mean(0) + (P[0] - P[0].mean(0)) * .5
    # Rest prüfen und gleichmäßig anheben
    rest = min((P[i, k, 2] - boden(P[i, k, 0], P[i, k, 1])) for i in range(ringe) for k in range(nv) if not np.isnan(boden(P[i, k, 0], P[i, k, 1])))
    P[:, :, 2] += max(0, .0011 + DICKE / 2 - rest); return P, (max(rest, .0011 + DICKE / 2) - DICKE / 2) * 1000


def riemen(K, m, vz, sch):
    ax = np.array([0, K.achse[1]]); pa = np.arctan2(m[0] - ax[0], m[2] - ax[1]); phi = pa + 2 * np.pi * np.arange(NR) / NR
    # Winkel d: + über die Nase zur anderen Seite, - zum nahen Ohr. Höhen über dem Auge als weiche Fourierkurve durch Stützstellen
    d = ((phi - pa + np.pi) % (2 * np.pi) - np.pi) * -vz; nah = max(K.ohr - m[1] + .011, .020)
    st = np.array([[-2.6, nah + .016], [-1.9, nah + .010], [-1.25, nah], [-.7, nah * .60], [-.3, .0045], [0, .003], [.32, .0125], [.7, .032], [1.2, .047], [1.8, .054], [2.4, .052], [3.0, nah + .021]])
    G = lambda t: np.stack([np.ones_like(t)] + [f(k * t) for k in (1, 2, 3, 4) for f in (np.cos, np.sin)], 1)
    k = np.linalg.solve(G(st[:, 0]).T @ G(st[:, 0]) + 1e-3 * np.diag([0, 1, 1, 2, 2, 4, 4, 8, 8]), G(st[:, 0]).T @ st[:, 1]); h = lambda t: G(np.atleast_1d(t)) @ k
    r2 = np.concatenate([sch[:-1] * (1 - t) + sch[1:] * t for t in np.linspace(0, 1, 6)]); dicht = np.concatenate([r2 * (1 - t) + np.roll(r2, -1, 1) * t for t in np.linspace(0, 1, 5)]).reshape(-1, 3)
    reihen = []
    neig = np.array([(h(t + .05) - h(t - .05))[0] / .1 for t in d]) * -vz / .085           # Anstieg der Kurve längs phi
    w = 1 / np.sqrt(1 + neig ** 2)
    for q in (-.5, .5):
        hoehe = m[1] + h(d) + q * BREITE * w; ph = phi - q * BREITE * w * neig / .085
        r = []
        for p_, y in zip(ph, hoehe):
            ri = np.array([np.sin(p_), 0, np.cos(p_)]); r.append(max(.3 - K.strahl(np.array([ax[0], y + dy, ax[1]]) + ri * .3, -ri) for dy in (-.002, 0, .002)))
        r = np.array(r) + SPALT_RIEMEN + DICKE / 2
        # über die Schale: außen auf deren Rand liegen
        for i in range(NR):
            p = np.array([np.sin(ph[i]) * r[i], hoehe[i]]); nah_ = np.hypot(dicht[:, 0] - p[0], dicht[:, 1] - p[1]) < .0045
            if nah_.any(): r[i] = max(r[i], np.hypot(p[0], dicht[nah_, 2].max() + DICKE + .0005 - ax[1]))
        pkt = np.stack([np.sin(ph) * r, np.cos(ph) * r], 1); hu = huelle(pkt); hu = np.r_[hu, hu[:1]]   # straff: konvexe Hülle im Grundriss
        for i in range(NR):
            ri = np.array([np.sin(ph[i]), np.cos(ph[i])])
            t = [((a @ np.array([(b - a)[1], -(b - a)[0]])) / (ri @ np.array([(b - a)[1], -(b - a)[0]]))) for a, b in zip(hu[:-1], hu[1:]) if ri @ np.array([(b - a)[1], -(b - a)[0]]) > 1e-9]
            r[i] = max(r[i], min(t))
        reihen.append(np.stack([np.sin(ph) * r, hoehe, np.cos(ph) * r + ax[1]], 1))
    return np.stack(reihen)      # [2][NR]


masse = {}; dateien = {}
for name, datei, mass in KOEPFE:
    K = Kopf(datei, mass); zeilen = [f'# Augenklappe VS-1 für {name}, erzeugt von klappe_koepfe.py. Meter, Kopfraum, Z oben.']; form = {}
    for se, vz in (('l', 1), ('r', -1)):
        S, frei = schale(K, K.auge[se], vz); R = riemen(K, K.auge[se], vz, S); form[se] = (S, R)
        zeilen += [f'schale_{se} = sheet({liste(S)}, t={DICKE}, closed=true)', f'riemen_{se} = sheet({liste(R)}, t={DICKE}, closed=true)']
        masse[f'{name}_{se}'] = dict(schale_frei_mm=round(frei, 2), ohr_ueber_auge_mm=round((K.ohr - K.auge[se][1]) * 1000, 1))
    sc = AUS / f'klappe_{name}.sculta'; roh = AUS / f'klappe_{name}_roh.glb'; sc.write_text('\n'.join(zeilen) + '\n', encoding='utf8')
    q = subprocess.run([SCULTA, 'eval', '--no-strict', '--scene', '-o', str(roh), str(sc)], capture_output=True, text=True, timeout=120)
    if q.returncode: print(name, q.stdout[-400:], q.stderr[-400:])
    H = Glb(roh); ziel = 'stadt' if name == 'stadt' else 'mensch'
    for se in 'lr':
        S, R = form[se]; c = S[0].mean(0); hinten = lambda p, c=c: np.array([p[0] * 0 + c[0], c[1], c[2] - .05]); mitte = lambda p: np.array([0, p[1], K.achse[1]])
        x, f = netz(H, f'schale_{se}')
        uvs = lambda i, k, inn, It, Kt, S=S: (((.5 + .485 * (.02, .3, .58, .82, 1.0)[i] * (.97 if inn else 1) * np.cos(2 * np.pi * k / 16)) / 2), .5 - .485 * (.02, .3, .58, .82, 1.0)[i] * np.sin(2 * np.pi * k / 16))
        A = fertig('schale', x, f, S, uvs, True, hinten, lambda I, K_, inn: not inn.all() and not (inn.any() and (I < 4).any()))
        x, f = netz(H, f'riemen_{se}')
        def uvr(i, k, inn, It, Kt):
            um = Kt.max() == NR - 1 and Kt.min() == 0; kk = NR if (um and k == 0) else k
            return .5 + .5 * (.03 + .94 * abs((kk / 10) % 2 - 1)), .04 + .92 * i if not inn else (.01 + .98 * i)
        B = fertig('riemen', x, f, R, uvr, True, mitte, lambda I, K_, inn: not inn.all())
        zus = '' if name == 'stadt' else '_' + name
        for nm, T in (('schale', A), ('riemen', B)): dateien.setdefault(ziel, []).append((f'{nm}_{se}{zus}', T[1] * mass, T[2], T[3], T[4]))
        masse[f'{name}_{se}']['dreiecke'] = len(A[4]) + len(B[4])
for z, t in dateien.items(): schreibe(AUS / f'klappe_{z}.glb', t)
(AUS / 'klappe_masse.json').write_text(json.dumps(masse, indent=1), encoding='utf8')
for k, v in masse.items(): print(k, v)
