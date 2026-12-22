"""Glättet die Form des Halses einer Stufe-20-Körperdatei zwischen Schulter und Kinn (kleine Wülste, Stufe an der Naht).

Aufruf (Python mit numpy, scipy; kein Blender, keine KI):
    python3 hals_glaetten.py <koerper-quelle> <koerper-ziel> <kennung> [<kennung> ...]

Kopfhaut und Grundhaut des Rumpfes werden an gleichen Lagen verschweißt und als eine Fläche geglättet (Taubin: abwechselnd
glätten und zurückblähen, damit der Hals nicht dünner wird; Kantengewicht 1/Länge). Jede Ecke rückt nur entlang ihrer
Normalen (die Hautzeichnung verrutscht nicht) und nur im Halsbereich: voll zwischen Schulter und Kinn, zu beiden Enden
auslaufend, ab 2 mm unter der Kinnunterkante gar nicht (der Kopf bleibt unverformt), nach außen wie in hals_kuerzen.py.
Saum und Wäsche gehen mit der nächsten Ecke der Halsfläche mit (bis 1 cm voll, ab 2 cm nicht mehr). Normalen und Tangenten
werden um die Drehung der Flächennormalen mitgedreht (an der Naht bleiben sie gleich). Gewichte, UVs, Dreiecke,
Formschlüssel, Skelett und Bilder bleiben bitgleich. Nur einmal auf eine Datei anwenden.
"""
import os
import sys

import numpy as np
from scipy.spatial import cKDTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from glb_bilder import Glb                                                     # noqa: E402
import hals_laenge_messen as hm                                                # noqa: E402

LAMBDA, MU, RUNDEN = 0.5, -0.53, 30
UNTEN = 0.45            # die Glättung beginnt so viele Halslängen unter der Drosselgrube
RING_VOLL, RING_NULL = 1.4, 2.4
MIT_VOLL, MIT_NULL = 0.010, 0.020


def stufe(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def flaechennormalen(P, idx):
    fn = np.cross(P[idx[:, 1]] - P[idx[:, 0]], P[idx[:, 2]] - P[idx[:, 0]])
    n = np.zeros_like(P)
    for k in range(3):
        np.add.at(n, idx[:, k], fn)
    return n / np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]


def drehen(v, a, b):
    """Dreht die Vektoren v um die Drehung, die a auf b bringt (je Zeile, Einheitsvektoren)."""
    achse = np.cross(a, b)
    s = np.linalg.norm(achse, axis=1)
    c = np.clip((a * b).sum(1), -1, 1)
    k = achse / np.maximum(s, 1e-12)[:, None]
    aus = v * c[:, None] + np.cross(k, v) * s[:, None] + k * ((k * v).sum(1) * (1 - c))[:, None]
    return np.where((s < 1e-9)[:, None], v, aus)


def bearbeiten(quelle, ziel, kennung):
    pfad = '%s/%s.glb' % (quelle, kennung)
    e = hm.messen(pfad)
    g = Glb(pfad)
    j = g.j
    yk, yd = e['punkte']['kinn'][1], e['punkte']['drossel'][1]
    L = yk - yd
    y_oben = yk - 0.002
    y_unten = yd - UNTEN * L
    teile = []                                             # (art, attribute, pos, idx)
    for n in j['nodes']:
        if 'mesh' not in n:
            continue
        m = j['meshes'][n['mesh']]
        kopf, rumpf = m['name'].endswith('_Kopf'), m['name'].endswith('_N7D')
        if not (kopf or rumpf):
            continue
        for p in m['primitives']:
            mat = j['materials'][p['material']]['name']
            if kopf and not ('_Haut' in mat and 'Saum' not in mat):
                continue
            art = 'flaeche' if (kopf or 'tripo' in mat) else 'lage'
            teile.append((art, p['attributes'], g.zugriff(p['attributes']['POSITION']).astype(np.float64),
                          g.zugriff(p['indices']).reshape(-1, 3).astype(np.int64), kopf))
    fl = [t for t in teile if t[0] == 'flaeche']
    alle = np.vstack([t[2] for t in fl])
    start = np.cumsum([0] + [len(t[2]) for t in fl])
    _, stelle = np.unique(np.round(alle, 5), axis=0, return_inverse=True)
    stelle = stelle.ravel()
    m = stelle.max() + 1
    P = np.zeros((m, 3)); P[stelle] = alle
    idx = np.vstack([stelle[t[3] + start[i]] for i, t in enumerate(fl)])
    idx = idx[(idx[:, 0] != idx[:, 1]) & (idx[:, 1] != idx[:, 2]) & (idx[:, 0] != idx[:, 2])]
    # Halsachse und Ringradius wie in hals_kuerzen.py: gemeinsame Randecken von Kopf und Rumpf
    kopfstellen = np.zeros(m, bool); rumpfstellen = np.zeros(m, bool)
    for i, t in enumerate(fl):
        (kopfstellen if t[4] else rumpfstellen)[stelle[start[i]:start[i + 1]]] = True
    ring = P[kopfstellen & rumpfstellen]
    assert len(ring) >= 12, 'Nahtring nicht gefunden'
    achse = ring[:, [0, 2]].mean(0)
    rr = float(np.linalg.norm(ring[:, [0, 2]] - achse, axis=1).max())
    span = y_oben - y_unten
    maske = stufe(y_unten, y_unten + 0.25 * span, P[:, 1]) * (1 - stufe(y_oben - 0.15 * span, y_oben, P[:, 1]))
    maske *= 1 - stufe(RING_VOLL, RING_NULL, np.linalg.norm(P[:, [0, 2]] - achse, axis=1) / rr)
    kanten = np.unique(np.sort(np.concatenate([idx[:, [0, 1]], idx[:, [1, 2]], idx[:, [2, 0]]]), 1), axis=0)
    X = P.copy()
    frei = maske > 0
    for runde in range(RUNDEN * 2):
        kg = 1.0 / np.maximum(np.linalg.norm(X[kanten[:, 0]] - X[kanten[:, 1]], axis=1), 1e-5)
        summe = np.zeros_like(X); nenner = np.zeros(m)
        np.add.at(summe, kanten[:, 0], X[kanten[:, 1]] * kg[:, None]); np.add.at(nenner, kanten[:, 0], kg)
        np.add.at(summe, kanten[:, 1], X[kanten[:, 0]] * kg[:, None]); np.add.at(nenner, kanten[:, 1], kg)
        lap = summe / np.maximum(nenner, 1e-12)[:, None] - X
        X[frei] += (LAMBDA if runde % 2 == 0 else MU) * lap[frei]
    n_alt = flaechennormalen(P, idx)
    hub = ((X - P) * n_alt).sum(1) * maske
    N = P + n_alt * hub[:, None]
    n_neu = flaechennormalen(N, idx)
    bewegt = np.abs(hub) > 1e-7
    for i, t in enumerate(fl):
        at = t[1]
        st = stelle[start[i]:start[i + 1]]
        w = bewegt[st]
        if not w.any():
            continue
        g.zugriff_schreiben(at['POSITION'], np.where(w[:, None], N[st], t[2]))
        nor = g.zugriff(at['NORMAL']).astype(np.float64)
        nn = drehen(nor, n_alt[st], n_neu[st])
        nn /= np.maximum(np.linalg.norm(nn, axis=1), 1e-12)[:, None]
        g.zugriff_schreiben(at['NORMAL'], np.where(w[:, None], nn, nor))
        if 'TANGENT' in at:
            tan = g.zugriff(at['TANGENT']).astype(np.float64)
            t3 = drehen(tan[:, :3], n_alt[st], n_neu[st])
            t3 /= np.maximum(np.linalg.norm(t3, axis=1), 1e-12)[:, None]
            tan2 = tan.copy(); tan2[:, :3] = np.where(w[:, None], t3, tan[:, :3])
            g.zugriff_schreiben(at['TANGENT'], tan2)
    # Lagen über der Haut (Saum, Wäsche) gehen mit der nächsten Ecke der Halsfläche mit
    baum = cKDTree(P)
    mit = 0
    for t in teile:
        if t[0] != 'lage':
            continue
        d, k = baum.query(t[2])
        w = 1 - stufe(MIT_VOLL, MIT_NULL, d)
        v = (N[k] - P[k]) * w[:, None]
        if (np.abs(v).sum(1) > 1e-7).any():
            g.zugriff_schreiben(t[1]['POSITION'], t[2] + v)
            mit += int((np.abs(v).sum(1) > 1e-7).sum())
        # Normalen und Tangenten drehen mit (am Halsrand liegt der Saum auf den Randecken: dort bleiben sie gleich)
        dreh = (w > 0) & bewegt[k]
        if dreh.any():
            for name in ('NORMAL', 'TANGENT'):
                if name not in t[1]:
                    continue
                roh = g.zugriff(t[1][name]).astype(np.float64)
                v3 = roh[:, :3]
                neu = drehen(v3, n_alt[k], n_neu[k]) * w[:, None] + v3 * (1 - w[:, None])
                neu /= np.maximum(np.linalg.norm(neu, axis=1), 1e-12)[:, None]
                aus = roh.copy(); aus[:, :3] = np.where(dreh[:, None], neu, v3)
                g.zugriff_schreiben(t[1][name], aus)
    os.makedirs(ziel, exist_ok=True)
    g.schreiben('%s/%s.glb' % (ziel, kennung), {})
    print('%s: Hals geglättet von y %.4f bis %.4f, %d Ecken der Halsfläche bewegt, Hub im Mittel %.2f mm, höchstens %.2f mm '
          '(nach außen %.2f, nach innen %.2f), %d Ecken von Saum und Wäsche mitgeführt' % (
              kennung, y_unten, y_oben, int(bewegt.sum()), np.abs(hub[bewegt]).mean() * 1000 if bewegt.any() else 0,
              np.abs(hub).max() * 1000, hub.max() * 1000, -hub.min() * 1000, mit))


def main():
    a = sys.argv[1:]
    for k in a[2:]:
        bearbeiten(a[0], a[1], k)


if __name__ == '__main__':
    main()
