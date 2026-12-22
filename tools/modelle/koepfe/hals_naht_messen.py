"""Misst die Halsnaht einer Körperdatei in Ruhe (nur Messung, ändert nichts).

Aufruf (Python mit numpy, scipy): python3 hals_naht_messen.py <koerper-ordner> [kennung ...]
Je Körper: gemeinsame Randecken von Kopf und Rumpf, größter Winkel zwischen ihren Normalen, verschiedene Gewichte;
Randecken des Kopfes ohne Rumpfecke (und umgekehrt) mit ihrem Abstand zur anderen Fläche; im Band um den Rand
Dreiecke, deren Fläche gegen die Normalen ihrer Ecken kippt (> 60°), und sehr schmale Dreiecke (Höhe < 0,3 mm).
"""
import os
import sys

import numpy as np
from scipy.spatial import cKDTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from glb_bilder import Glb                                                     # noqa: E402


def teil(g, p):
    a = p['attributes']
    return dict(pos=g.zugriff(a['POSITION']).astype(float), nor=g.zugriff(a['NORMAL']).astype(float),
                idx=g.zugriff(p['indices']).reshape(-1, 3).astype(int), gel=g.zugriff(a['JOINTS_0']).astype(int),
                gew=g.zugriff(a['WEIGHTS_0']).astype(float), mat=g.j['materials'][p['material']]['name'])


def dicht(t, anzahl):
    w = np.zeros((len(t['pos']), anzahl))
    gw = t['gew'] / (255.0 if t['gew'].max() > 1.5 else 1.0)
    for s in range(4):
        np.add.at(w, (np.arange(len(w)), t['gel'][:, s]), gw[:, s])
    return w


def randecken(t):
    e = np.concatenate([t['idx'][:, [0, 1]], t['idx'][:, [1, 2]], t['idx'][:, [2, 0]]])
    # Rand über verschweißte Lage (UV-Nahtdoppel zählen nicht als Rand)
    _, inv = np.unique(np.round(t['pos'], 6), axis=0, return_inverse=True)
    inv = inv.ravel()
    k = np.sort(inv[e], axis=1)
    u, z = np.unique(k, axis=0, return_counts=True)
    r = np.zeros(inv.max() + 1, bool)
    r[u[z == 1].ravel()] = True
    return r[inv]


def messen(ordner, kennung):
    g = Glb(os.path.join(ordner, kennung + '.glb'))
    j = g.j
    kn = [m for m in j['meshes'] if m['name'].endswith('_Kopf')][0]
    rn = [m for m in j['meshes'] if m['name'].endswith('_N7D')][0]
    k = teil(g, [p for p in kn['primitives'] if '_Haut' in j['materials'][p['material']]['name']][0])
    rs = [teil(g, p) for p in rn['primitives']]
    nj = len(j['skins'][0]['joints'])
    hoehe = k['pos'][:, 1].max() - k['pos'][:, 1].min()
    rp = np.concatenate([r['pos'] for r in rs]); rno = np.concatenate([r['nor'] for r in rs]); rw = np.concatenate([dicht(r, nj) for r in rs])
    kw = dicht(k, nj)
    ab, tr = cKDTree(rp).query(k['pos'])
    gem = ab < 1e-5
    wi = np.degrees(np.arccos(np.clip(np.einsum('ij,ij->i', k['nor'][gem], rno[tr[gem]]), -1, 1)))
    dw = np.abs(kw[gem] - rw[tr[gem]]).max(1)
    print(f'{kennung}: {int(gem.sum())} gemeinsame Randecken; Normalen: größter Winkel {wi.max():.1f}°, über 2°: {int((wi > 2).sum())}; '
          f'Gewichte: größter Unterschied {dw.max():.3f}, über 0,02: {int((dw > 0.02).sum())}')
    kr = randecken(k) & (k['pos'][:, 1] < k['pos'][:, 1].min() + 0.3 * hoehe)
    lose = kr & ~gem
    print(f'   Randecken des Kopfes am Hals: {int(kr.sum())}, davon ohne Rumpfecke: {int(lose.sum())}'
          + (f' (Abstand zur nächsten Rumpfecke {ab[lose].min() * 1000:.2f}..{ab[lose].max() * 1000:.2f} mm)' if lose.any() else ''))
    for name, t in [('Kopf', k)] + [(r['mat'], r) for r in rs]:
        d, _ = cKDTree(k['pos'][gem]).query(t['pos'])
        f = t['idx'][(d[t['idx']] < 0.25 * hoehe).all(1)]
        if not len(f):
            continue
        p = t['pos']
        fn = np.cross(p[f[:, 1]] - p[f[:, 0]], p[f[:, 2]] - p[f[:, 0]])
        fl = np.linalg.norm(fn, axis=1)
        kanten = np.stack([np.linalg.norm(p[f[:, a]] - p[f[:, b]], axis=1) for a, b in ((0, 1), (1, 2), (2, 0))], 1)
        schmal = fl / np.maximum(kanten.max(1), 1e-12)          # Höhe über der längsten Kante
        fnn = fn / np.maximum(fl[:, None], 1e-15)
        kipp = np.degrees(np.arccos(np.clip(np.min(np.stack([np.einsum('ij,ij->i', fnn, t['nor'][f[:, a]]) for a in range(3)], 1), 1), -1, 1)))
        s = (schmal < 3e-4) & (fl > 0)
        print(f'   {name}: {len(f)} Dreiecke im Band; gekippt über 60°: {int((kipp > 60).sum())}, über 90°: {int((kipp > 90).sum())}; '
              f'schmal (Höhe < 0,3 mm): {int(s.sum())}, ohne Fläche: {int((fl < 1e-12).sum())}')
        for i in np.where(kipp > 60)[0][:6]:
            m = p[f[i]].mean(0)
            print(f'      gekippt {kipp[i]:.0f}° bei ({m[0]:.3f}, {m[1]:.3f}, {m[2]:.3f}), Fläche {fl[i] * 5e5:.2f} mm², Abstand zum Rand {d[f[i]].min() * 1000:.1f} mm')


if __name__ == '__main__':
    for kennung in sys.argv[2:] or ['m_m1', 'm_w1', 'z_m1', 'z_w1', 'e_m1', 'e_w1', 'h_m1', 'h_w1']:
        messen(sys.argv[1], kennung)
