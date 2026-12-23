"""Kontakt Leinenbahn gegen Träger über Clips (nur Messen). Bindung wie im Spiel: Gewichte des nächsten Trägerdreiecks, am Arbeitsmodell mit
quer geteilter Wade (Stadtansicht.Versehrung.cs, WadeTeilen: dort ganz am Unterschenkel).
python -I verband_kontakt2.py <figuren-ordner> <verband-ordner> <kontakt.csv>
Gemessen werden Ecken, Kantenmitten und Schwerpunkte der sichtbaren Bahn gegen die Trägerfläche, minus Leinendicke (= Innenseite).
Eindringen zählt vorzeichenrichtig; „Lage 1“ sind Stellen, die in Ruhe direkt auf dem Träger liegen (unter 3,5 mm).
"""
import sys
from pathlib import Path
import numpy as np
hier = Path(__file__).parent
exec(open(hier / 'glbinfo.py', encoding='utf8').read().split('def main')[0])
_alt = open(hier / 'verband_kontakt.py', encoding='utf8').read(); exec(_alt[_alt.index('def qmat'):_alt.index('def bindung')])
FIG, VB, CSV = Path(sys.argv[1]), Path(sys.argv[2]), Path(sys.argv[3])
DICKE = .0009
RIGS = [('stadt', 'koerper/m_m1.glb', ('calf_l', 'calf_r'), ('foot_l', 'foot_r'), 'Tripo_mensch_Koerper', .002, ['Walk_M']),
        ('probe', 'probe/passant_probe.glb', ('LeftLowerLeg', 'RightLowerLeg'), ('LeftFoot', 'RightFoot'), 'Nah_cotte', 0., ['Stehen', 'Gehen', 'Sitzen'])]


def naechstes(P, A, B, C):
    """Nächster Punkt je P auf den Dreiecken (exakt über Fläche und Kanten): Abstand, Vorzeichen, Dreieck, Baryzentrik."""
    n = np.cross(B - A, C - A); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-15; aus = []
    for p in P:
        ab, ac, ap = B - A, C - A, p - A
        d00, d01, d11, d20, d21 = [(u * v).sum(1) for u, v in ((ab, ab), (ab, ac), (ac, ac), (ap, ab), (ap, ac))]
        den = np.maximum(d00 * d11 - d01 ** 2, 1e-18); v = (d11 * d20 - d01 * d21) / den; w = (d00 * d21 - d01 * d20) / den
        innen = (v >= 0) & (w >= 0) & (v + w <= 1)
        kand = [np.stack([1 - v - w, v, w], 1)]
        t = np.clip(d20 / d00, 0, 1); kand.append(np.stack([1 - t, t, 0 * t], 1))
        t = np.clip(d21 / d11, 0, 1); kand.append(np.stack([1 - t, 0 * t, t], 1))
        bc = C - B; t = np.clip(((p - B) * bc).sum(1) / (bc * bc).sum(1), 0, 1); kand.append(np.stack([0 * t, 1 - t, t], 1))
        alle = []
        for z, b in enumerate(kand):
            q = A * b[:, :1] + B * b[:, 1:2] + C * b[:, 2:]; d = ((q - p) ** 2).sum(1); alle.append((np.where(innen, d, 1e9) if z == 0 else d, b, q))
        z = np.stack([e[0] for e in alle]).argmin(0); r = np.arange(len(A)); d = np.stack([e[0] for e in alle])[z, r]
        b = np.stack([e[1] for e in alle])[z, r]; q = np.stack([e[2] for e in alle])[z, r]
        # an Kanten und Ecken entscheidet die Fläche, die dem Punkt am meisten zugewandt ist (Vorzeichen)
        nah = np.where(d < d.min() + 1e-11 + 1e-5 * d.min())[0]; h = ((p - q[nah]) * n[nah]).sum(1); i = nah[np.abs(h).argmax()]
        aus.append((d[i] ** .5 * (1 if (p - q[i]) @ n[i] >= 0 else -1), i, b[i]))
    return aus


zeilen = ['rig;seite;clip;bilder;punkte;eindringen;min_mm;lage1_p05_mm;lage1_median_mm;lage1_p95_mm;groesste_mm']
for rig, datei, gelenke, fuesse, traeger, auf, clips in RIGS:
    g = Glb(FIG / datei); vb = Glb(VB / f'verband_{rig}.glb'); IB = g.inv_bind()
    p = next(q for n, _, q in g.teile() if n == traeger); at = p['attributes']
    X = g.arr(at['POSITION']).astype(float) + g.arr(at['NORMAL']).astype(float) * auf; F = g.arr(p['indices']).reshape(-1, 3).astype(int)
    J = g.arr(at['JOINTS_0']).astype(int); W = g.arr(at['WEIGHTS_0']).astype(float); W /= W.sum(1, keepdims=True)
    GW = np.zeros((len(X), len(g.names))); np.add.at(GW, (np.arange(len(X))[:, None], J), W)
    for gel, fus, se in zip(gelenke, fuesse, 'lr'):
        j = g.names.index(gel); L = (IB[j] @ np.linalg.inv(IB[g.names.index(fus)]))[1, 3]
        lok = lambda x: (IB[j] @ np.c_[x, np.ones(len(x))].T).T[:, :3]
        f = F[(GW[F, j] > .2).all(1)]; x, gw = X, GW
        if rig == 'probe':
            f = f[lok(X)[f][:, :, 1].max(1) > .5 * L]; ecken = [(X[t], GW[t]) for t in f]
            for s in (.12, .22, .34, .46, .58, .70, .82):
                neu = []
                for q, w in ecken:
                    h = lok(q)[:, 1] - s * L
                    if (h >= -1e-9).all() or (h <= 1e-9).all(): neu.append((q, w)); continue
                    teile = ([], [])
                    for a in range(3):
                        b = (a + 1) % 3; teile[int(h[a] > 0)].append((q[a], w[a]))
                        if (h[a] > 0) != (h[b] > 0):
                            t = h[a] / (h[a] - h[b]); m = (q[a] + (q[b] - q[a]) * t, w[a] + (w[b] - w[a]) * t); teile[0].append(m); teile[1].append(m)
                    for v in teile:
                        for i in range(1, len(v) - 1): neu.append((np.array([v[0][0], v[i][0], v[i + 1][0]]), np.array([v[0][1], v[i][1], v[i + 1][1]])))
                ecken = neu
            x = np.concatenate([e[0] for e in ecken]); gw = np.concatenate([e[1] for e in ecken]); f = np.arange(len(x)).reshape(-1, 3)
            y = lok(x)[:, 1] / L; t = np.clip((y - .05) / .22, 0, 1); ziel = np.maximum(gw[:, j], np.where(y < .99, t * t * (3 - 2 * t), 0)); rest = 1 - gw[:, j]
            fak = (1 - ziel) / np.maximum(rest, 1e-9); alt = gw[:, j].copy(); gw = gw * fak[:, None]; gw[:, j] = ziel
        q = next(q for n, _, q in vb.teile() if n == 'leinen_' + se); V = vb.arr(q['attributes']['POSITION']).astype(float); T = vb.arr(q['indices']).reshape(-1, 3)
        y = lok(x)[f][:, :, 1]; lv = lok(V)[:, 1]; f = f[(y.max(1) > lv.min() - .02) & (y.min(1) < lv.max() + .02)]
        A, B, C = x[f[:, 0]], x[f[:, 1]], x[f[:, 2]]
        ruhe = naechstes(V, A, B, C); VW = np.array([b @ gw[f[i]] for _, i, b in ruhe])
        # Proben: Ecken, Kantenmitten, Schwerpunkte
        def proben(v): t = v[T]; return np.concatenate([v, t.mean(1), (t[:, 0] + t[:, 1]) / 2, (t[:, 1] + t[:, 2]) / 2])
        d0 = np.array([e[0] for e in naechstes(proben(V), A, B, C)]) - DICKE; lage1 = d0 < .0035
        for clip in ['Ruhe'] + clips:
            anim = next((a for a in g.j['animations'] if a['name'] == clip), None); n = 12 if anim else 1
            M = matrizen(g, anim, np.linspace(0, max(g.arr(s['input']).max() for s in anim['samplers']), n, endpoint=False)) if anim else np.tile(np.eye(4), (1, len(g.names), 1, 1))
            d = []
            for Mb in M:
                haut = lambda v, w: np.einsum('vj,jik,vk->vi', w, Mb, np.c_[v, np.ones(len(v))])[:, :3]
                a = haut(x, gw); vv = haut(V, VW); d.append(np.array([e[0] for e in naechstes(proben(vv), *(a[f[:, k]] for k in range(3)))]) - DICKE)
            d = np.array(d) * 1000; e = d[:, lage1]
            zeilen.append(f'{rig};{se};{clip};{n};{d.shape[1]};{(d < 0).sum()};{d.min():.2f};{np.percentile(e, 5):.2f};{np.median(e):.2f};{np.percentile(e, 95):.2f};{d.max():.2f}'); print(zeilen[-1], flush=True)
CSV.write_text('\n'.join(zeilen) + '\n', encoding='utf8')
