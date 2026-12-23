"""Kontakt Beinverband gegen Träger (Haut bzw. Beinling) in Ruhe und über Clips. Nur Messen.
python -I verband_kontakt.py <figuren-ordner> <verband-ordner>
Der Verband folgt starr dem Unterschenkel (BoneAttachment3D), der Träger seiner Hautbindung.
Ausgabe: Tabelle Kontakt.csv im Verbandordner, min/max Abstand der Innenseite in mm, Eindringen.
"""
import sys, json
from pathlib import Path
import numpy as np
exec(open(Path(__file__).parent / 'glbinfo.py', encoding='utf8').read().split('def main')[0])
FIG, VB = Path(sys.argv[1]), Path(sys.argv[2])

RIGS = [
    ('stadt', 'koerper/m_m1.glb', ('calf_l', 'calf_r'), ['Tripo_mensch_Koerper'], 0.002, ['Walk_M']),
    ('probe', 'probe/passant_probe.glb', ('LeftLowerLeg', 'RightLowerLeg'), ['Nah_cotte', 'Fuss_barfuss', 'Fuss_halb', 'Fuss_holz'], 0.0,
     ['Stehen', 'Gehen', 'Sitzen']),
]


def qmat(q):
    x, y, z, w = q.T
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]]).transpose(2, 0, 1)


def matrizen(g, clip, zeiten):
    n = len(zeiten); spuren = {}
    for kanal in clip['channels'] if clip else []:
        ziel = kanal['target']
        if ziel['path'] == 'weights':
            continue
        s = clip['samplers'][kanal['sampler']]
        t = g.arr(s['input']).ravel(); x = g.arr(s['output']).astype(float)
        if len(t) == 1:
            y = np.tile(x, (n, 1))
        else:
            i = np.clip(np.searchsorted(t, zeiten) - 1, 0, len(t) - 2)
            u = np.clip((zeiten - t[i]) / (t[i + 1] - t[i]), 0, 1)[:, None]
            a = x[i]; b = x[i + 1]
            if ziel['path'] == 'rotation':
                b = np.where((a * b).sum(1, keepdims=True) < 0, -b, b)
                y = a + (b - a) * u
                y /= np.linalg.norm(y, axis=1, keepdims=True)
            else:
                y = a + (b - a) * u
        spuren[ziel['node'], ziel['path']] = y
    glob = {}
    def knoten(i, eltern):
        node = g.j['nodes'][i]
        def feld(k, d):
            return spuren.get((i, k), np.tile(node.get(k, d), (n, 1)))
        M = np.tile(np.eye(4), (n, 1, 1))
        M[:, :3, :3] = qmat(feld('rotation', [0, 0, 0, 1]).astype(float)) * feld('scale', [1, 1, 1])[:, None, :]
        M[:, :3, 3] = feld('translation', [0, 0, 0])
        glob[i] = eltern @ M
        for c in node.get('children', []):
            knoten(c, glob[i])
    for i in g.j['scenes'][0]['nodes']:
        knoten(i, np.tile(np.eye(4), (n, 1, 1)))
    return np.stack([glob[i] for i in g.skin['joints']], axis=1) @ g.inv_bind()[None]


def bindung(P, x, f, jo, we):
    """Gewichte je Verbandpunkt: baryzentrisch vom nächsten Trägerdreieck (Ruhelage), höchstens 4 Knochen."""
    a, b, c = x[f[:, 0]], x[f[:, 1]], x[f[:, 2]]
    J = np.zeros((len(P), 4), int); W = np.zeros((len(P), 4))
    for i, p in enumerate(P):
        # Punkt-Dreieck: Projektion, auf das Dreieck geklemmt (über Proben der Schwerpunkte genähert)
        ab, ac, ap = b - a, c - a, p - a
        d00 = (ab * ab).sum(1); d01 = (ab * ac).sum(1); d11 = (ac * ac).sum(1)
        d20 = (ap * ab).sum(1); d21 = (ap * ac).sum(1)
        den = np.maximum(d00 * d11 - d01 * d01, 1e-14)
        v = np.clip((d11 * d20 - d01 * d21) / den, 0, 1); w = np.clip((d00 * d21 - d01 * d20) / den, 0, 1)
        s = np.maximum(v + w, 1); v, w = v / s, w / s
        q = a + ab * v[:, None] + ac * w[:, None]
        t = ((q - p) ** 2).sum(1).argmin()
        bary = (1 - v[t] - w[t], v[t], w[t])
        acc = {}
        for e, bw in zip(f[t], bary):
            for jj, ww in zip(jo[e], we[e]):
                acc[jj] = acc.get(jj, 0) + bw * ww
        top = sorted(acc.items(), key=lambda z: -z[1])[:4]
        sw = sum(z[1] for z in top)
        for n, (jj, ww) in enumerate(top):
            J[i, n] = jj; W[i, n] = ww / sw
    return J, W


def proben(tri, n):
    """Gleichmäßige Punkte auf den Dreiecken (für den Abstand Punkt–Fläche)."""
    us = [(i / n, j / n) for i in range(n + 1) for j in range(n + 1 - i)]
    u = np.array(us)
    return u


zeilen = ['rig;seite;clip;bilder;eindringen_punkte;min_mm;p05_mm;median_mm;max_innen_mm']
for rig, datei, gelenke, traeger_liste, aufschlag, clips in RIGS:
  g = Glb(FIG / datei)
  for traeger in traeger_liste:
      n_, s_, p = next(t for t in g.teile() if t[0] == traeger)
      at = p['attributes']
      x = g.arr(at['POSITION']).astype(float); nrm = g.arr(at['NORMAL']).astype(float)
      x = x + nrm * aufschlag
      f = g.arr(p['indices']).reshape(-1, 3).astype(int)
      jo = g.arr(at['JOINTS_0']).astype(int); we = g.arr(at['WEIGHTS_0']).astype(float)
      we /= np.maximum(we.sum(1, keepdims=True), 1e-9)
      vb = Glb(VB / f'verband_{rig}.glb')
      teile = {nm: (vb.arr(pp['attributes']['POSITION']).astype(float), vb.arr(pp['indices']).reshape(-1, 3)) for nm, sk, pp in vb.teile()}
      for gelenk, seite in zip(gelenke, 'lr'):
          j = g.names.index(gelenk)
          welt = np.linalg.inv(g.inv_bind()[j])
          V = np.concatenate([teile[k][0] for k in teile if k.endswith('_' + seite)])
          Vm = (welt @ np.c_[V, np.ones(len(V))].T).T[:, :3]
          # Innenseite: je Punkt der kleinere Abstand zur Achse zählt; alle Punkte werden gemessen, Innenseite = unteres Viertel je Ring
          ach = (np.linalg.inv(welt) @ np.c_[Vm, np.ones(len(Vm))].T).T
          # Träger: Dreiecke nahe dem Verband
          lok = (g.inv_bind()[j] @ np.c_[x, np.ones(len(x))].T).T[:, :3]
          lo, hi = V[:, 1].min() - 0.06, V[:, 1].max() + 0.06
          if rig == 'probe' and 'TEXCOORD_0' in at:
              zon = g.arr(at['TEXCOORD_0'])[:, 0].round()
              f = f[(zon[f] == 2).all(1)]  # Zone 2: Beine (ohne Rocksaum)
          ly = lok[f][:, :, 1]; sel = f[(ly.max(1) > lo) & (ly.min(1) < hi) & (np.hypot(lok[f][:, :, 0], lok[f][:, :, 2]) < 0.15).any(1)]
          if not len(sel):
            continue
          BJ, BW = bindung(Vm, x, sel, jo, we)
          uv = proben(sel, 12 if rig == 'stadt' else 40)
          for clip in clips:
              anim = next((a for a in g.j.get('animations', []) if a['name'] == clip), None)
              dauer = max(g.arr(s['input']).max() for s in anim['samplers']) if anim else 1
              zeiten = np.linspace(0, dauer, 24, endpoint=False)
              M = matrizen(g, anim, zeiten)
              werte, ein = [], 0
              for b in range(len(zeiten)):
                  Mb = M[b]
                  xs = np.einsum('vk,vkij->vij', we, Mb[jo])
                  xh = np.einsum('vij,vj->vi', xs, np.c_[x, np.ones(len(x))])[:, :3]
                  tri = xh[sel]
                  pts = tri[:, 0][:, None] * (1 - uv.sum(1))[None, :, None] + tri[:, 1][:, None] * uv[None, :, 0, None] + tri[:, 2][:, None] * uv[None, :, 1, None]
                  tn = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]); tn /= np.linalg.norm(tn, axis=1, keepdims=True) + 1e-12
                  pts = pts.reshape(-1, 3); pn = np.repeat(tn, len(uv), axis=0)
                  vb_w = np.einsum('vij,vj->vi', np.einsum('vk,vkij->vij', BW, Mb[BJ]), np.c_[Vm, np.ones(len(Vm))])[:, :3]
                  d2 = ((vb_w[:, None, :] - pts[None]) ** 2).sum(-1)
                  k = d2.argmin(1)
                  d = np.sqrt(d2[np.arange(len(k)), k])
                  vor = ((vb_w - pts[k]) * pn[k]).sum(1)
                  ein += int((vor < 0).sum())
                  werte.append(np.where(vor < 0, -d, d))
              w = np.concatenate(werte) * 1000
              # Innenseite: Punkte, die näher als 4 mm am Träger liegen (Außenseiten liegen weiter)
              innen = w[w < 4.0]
              zeilen.append(f'{rig};{seite};{traeger}:{clip};{len(zeiten)};{ein};{w.min():.2f};{np.percentile(w,5):.2f};{np.median(innen) if len(innen) else 0:.2f};{innen.max() if len(innen) else 0:.2f}')
              print(zeilen[-1], flush=True)
(VB / 'Kontakt.csv').write_text('\n'.join(zeilen) + '\n', encoding='utf8')
