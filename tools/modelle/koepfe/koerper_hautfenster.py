"""Gleicht die Grundhaut des Rumpfes dort an, wo sie in einem Fenster des Hautsaums offen liegt (Brust der Elbin e_w1).

Aufruf (Python mit numpy, scipy, Pillow; kein Blender, keine KI):
    python3 koerper_hautfenster.py <koerper-quelle> <koerper-ziel> <kennung> [--nur-messen] [--bilder=<ordner>]

Befund: Über dem Brusttuch liegt der Hautsaum (…_Haut_Saum, eigenes Bild) als Lage über der Grundhaut des Rumpfes
(tripo-Material, Bild …_rumpf_ton). Wo der Saum ein Loch hat, schaut die Grundhaut heraus, und die trägt dort noch die
ursprüngliche Bemalung (rötlicher, mit gemalter Kante und Strichen des alten Ausschnitts): ein eckiger Fleck.
Behebung nur im Farbbild und im Normalenbild der Grundhaut: Die Bildpunkte der offen liegenden Dreiecke (und ein Ring
Nachbarn darunter) bekommen den glatten Hautton der Umgebung (Saum und Kopfhaut am Hals, nach Abstand gewichtet, OKLab);
ihr Normalenbild wird flach. Netz, UVs, Gewichte und alle anderen Bilder bleiben bitgleich.
Offen liegt ein Dreieck der Grundhaut, wenn über seiner Mitte oder einer Ecke (entlang der Normalen, bis 3 cm) keine
Fläche von Saum, Wäsche oder Kopf liegt. Gesucht wird nur vorn zwischen Brusttuch-Oberkante und Hals.
"""
import io
import os
import sys

import numpy as np
from PIL import Image
from scipy.spatial import cKDTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from glb_bilder import Glb, pruefe_gleich                                      # noqa: E402
from koepfe_textur_kf1 import srgb_zu_lab, lab_zu_srgb, rastern                # noqa: E402

REICHWEITE = 0.03      # so weit über der Grundhaut wird nach einer deckenden Fläche gesucht
SEITLICH = 0.0025      # eine Probe der Deckfläche zählt, wenn sie seitlich so nah an der Normalen liegt
WEICH = 0.012          # Glättung des Hauttons der Umgebung (Abstandsgewicht)
SAUM_VOLL, SAUM_ENDE = 0.004, 0.016   # Saum am Fensterrand: bis hier voll angeglichen, ab dort unverändert
RAND_MM = 0.016        # Proben der Umgebung näher als so am Fenster zählen nicht (dort liegt der Saumrand mit seinem Schatten)


def teil(g, p):
    a = p['attributes']
    mat = g.j['materials'][p['material']]
    bild = None
    tex = mat.get('pbrMetallicRoughness', {}).get('baseColorTexture')
    if tex is not None:
        bild = g.j['textures'][tex['index']]['source']
    nbild = g.j['textures'][mat['normalTexture']['index']]['source'] if 'normalTexture' in mat else None
    return dict(pos=g.zugriff(a['POSITION']).astype(np.float64), nor=g.zugriff(a['NORMAL']).astype(np.float64),
                uv=g.zugriff(a['TEXCOORD_0']).astype(np.float64), idx=g.zugriff(p['indices']).reshape(-1, 3).astype(np.int64),
                mat=mat['name'], bild=bild, nbild=nbild)


def proben(t, abstand=0.0015):
    """Punkte auf den Dreiecken (etwa im Abstand), dazu ihre UV."""
    P, U = [], []
    for a, b, c in t['idx']:
        pa, pb, pc = t['pos'][[a, b, c]]
        n = max(1, int(np.ceil(max(np.linalg.norm(pb - pa), np.linalg.norm(pc - pa), np.linalg.norm(pc - pb)) / abstand)))
        i, k = np.meshgrid(np.arange(n + 1), np.arange(n + 1))
        ok = i + k <= n
        u, v = i[ok] / n, k[ok] / n
        w = np.stack([1 - u - v, u, v], 1)
        P.append(w @ t['pos'][[a, b, c]])
        U.append(w @ t['uv'][[a, b, c]])
    return np.vstack(P), np.vstack(U)


def bearbeiten(quelle, ziel, kennung, nur_messen=False, bilder=None):
    pfad = '%s/%s.glb' % (quelle, kennung)
    g = Glb(pfad)
    j = g.j
    rumpf, kopf = [], []
    for n in j['nodes']:
        if 'mesh' not in n:
            continue
        m = j['meshes'][n['mesh']]
        if m['name'].endswith('_N7D'):
            rumpf = [teil(g, p) for p in m['primitives']]
        if m['name'].endswith('_Kopf'):
            kopf = [t for t in (teil(g, p) for p in m['primitives']) if '_Haut' in t['mat']]
    grund = next(t for t in rumpf if 'tripo' in t['mat'])
    saum = [t for t in rumpf if 'Haut_Saum' in t['mat']]
    stoff = [t for t in rumpf if 'tripo' not in t['mat'] and 'Haut_Saum' not in t['mat']]
    tuch = [t for t in stoff if 'Brusttuch' in t['mat']]
    if not saum or not tuch:
        print('%s: kein Saum oder kein Brusttuch, nichts zu tun' % kennung)
        return
    # Suchbereich: vorn, zwischen Oberkante des Brusttuchs in der Mitte und dem Halsrand
    tp = tuch[0]['pos']
    mitte = tp[np.abs(tp[:, 0]) < 0.03]
    y_unten = float(np.percentile(mitte[mitte[:, 2] > 0][:, 1], 60))
    y_oben = float(grund['pos'][:, 1].max())
    halb = float(np.abs(tp[:, 0]).max())
    deck_p = np.vstack([proben(t)[0] for t in saum + stoff + kopf])
    baum = cKDTree(deck_p)

    def offen(p, n):
        aus = np.ones(len(p), bool)
        for i, nah in enumerate(baum.query_ball_point(p, REICHWEITE)):
            if not nah:
                continue
            q = deck_p[nah] - p[i]
            hoch = q @ n[i]
            quer = np.linalg.norm(q - hoch[:, None] * n[i], axis=1)
            aus[i] = not ((hoch > -0.001) & (quer < SEITLICH)).any()
        return aus
    idx = grund['idx']
    P = grund['pos']
    fn = np.cross(P[idx[:, 1]] - P[idx[:, 0]], P[idx[:, 2]] - P[idx[:, 0]])
    fn /= np.maximum(np.linalg.norm(fn, axis=1), 1e-12)[:, None]
    sp = P[idx].mean(1)
    im_bereich = (sp[:, 1] > y_unten - 0.01) & (sp[:, 1] < y_oben) & (np.abs(sp[:, 0]) < halb) & (fn[:, 2] > 0.2) & (sp[:, 2] > 0)
    kand = np.where(im_bereich)[0]
    frei = np.zeros(len(idx), bool)
    for w in ([1 / 3] * 3, [0.8, 0.1, 0.1], [0.1, 0.8, 0.1], [0.1, 0.1, 0.8]):
        frei[kand] |= offen(np.einsum('k,nkd->nd', np.array(w), P[idx[kand]]), fn[kand])
    flaeche = 0.5 * np.linalg.norm(np.cross(P[idx[:, 1]] - P[idx[:, 0]], P[idx[:, 2]] - P[idx[:, 0]]), axis=1)
    print('%s: Grundhaut offen im Fenster über dem Brusttuch: %d Dreiecke, %.1f cm² (Suchbereich y %.3f bis %.3f, %d Dreiecke)' % (
        kennung, frei.sum(), flaeche[frei].sum() * 1e4, y_unten, y_oben, len(kand)))
    if nur_messen or not frei.any():
        return
    # ein Ring Nachbarn dazu (liegt unter dem Saum; so entsteht keine Kante direkt am Saumrand)
    ecken = np.zeros(len(P), bool)
    ecken[idx[frei].ravel()] = True
    # Ecken an derselben Stelle zählen als dieselbe (UV-Nähte)
    _, gleich = np.unique(np.round(P, 5), axis=0, return_inverse=True)
    stelle = np.zeros(gleich.max() + 1, bool)
    stelle[gleich[ecken]] = True
    wahl = frei | (stelle[gleich[idx]].any(1) & im_bereich)
    # Hautton der Umgebung: Proben von Saum und Kopfhaut mit ihrer (tief gefilterten) Farbe
    ref_p, ref_c = [], []
    for t in saum + kopf:
        p, uv = proben(t, 0.003)
        lab = srgb_zu_lab(np.asarray(Image.open(io.BytesIO(g.bild_bytes(t['bild']))).convert('RGB')))
        n = lab.shape[0]
        q = np.clip((uv % 1.0) * n - 0.5, 0, n - 1).astype(int)
        ref_p.append(p)
        ref_c.append(lab[q[:, 1], q[:, 0]])
    ref_p, ref_c = np.vstack(ref_p), np.vstack(ref_c)
    fenster_p = proben(dict(pos=P, uv=grund['uv'], idx=idx[frei]), 0.003)[0]
    fb = cKDTree(fenster_p)
    nah = (np.linalg.norm(ref_p - fenster_p.mean(0), axis=1) < 0.12) & (ref_p[:, 1] > y_unten - 0.005) & (ref_p[:, 2] > 0)
    nah &= fb.query(ref_p)[0] > RAND_MM
    ref_p, ref_c = ref_p[nah], ref_c[nah]
    # Ausreißer (Stoffreste im Saumbild, dunkle Inselränder) weg: nur Proben nahe am mittleren Ton
    med = np.median(ref_c, 0)
    gut = np.linalg.norm(ref_c - med, axis=1) < 0.06
    ref_p, ref_c = ref_p[gut], ref_c[gut]
    rb = cKDTree(ref_p)

    def ton(p):
        k = min(200, len(ref_p))
        dd, ii = rb.query(p, k)
        w = 1.0 / (dd * dd + WEICH * WEICH) ** 2
        return (ref_c[ii] * w[..., None]).sum(1) / w.sum(1)[:, None]
    ecke_ton = np.zeros((len(P), 3), np.float32)
    benutzt = np.unique(idx[wahl])
    ecke_ton[benutzt] = ton(P[benutzt])
    ersatz = {}
    bild = Image.open(io.BytesIO(g.bild_bytes(grund['bild']))).convert('RGB')
    rgb = np.asarray(bild).copy()
    n = rgb.shape[0]
    uv = grund['uv'] % 1.0 if grund['uv'].max() > 1.001 or grund['uv'].min() < -0.001 else grund['uv']
    feld, deck = rastern(uv, idx[wahl], ecke_ton, n)
    _, fremd = rastern(uv, idx[~wahl], np.zeros((len(uv), 1), np.float32), n)
    # Bildpunkte, die auch zu anderen Dreiecken gehören, nur anfassen, wenn sie ganz im gewählten Dreieck liegen
    _, kern = rastern_innen(uv, idx[wahl], n)
    maske = deck & (~fremd | kern)
    alt_lab = srgb_zu_lab(rgb)
    neu = lab_zu_srgb(feld)
    rgb[maske] = neu[maske]
    aus = io.BytesIO()
    Image.fromarray(rgb).save(aus, 'PNG', optimize=True)
    ersatz[grund['bild']] = (aus.getvalue(), 'image/png')
    print('   Farbbild %s: %d Bildpunkte neu, mittlerer Ton vorher L %.3f a %.3f b %.3f, nachher L %.3f a %.3f b %.3f, Umgebung aus %d Proben' % (
        j['images'][grund['bild']].get('name'), maske.sum(), *alt_lab[maske].mean(0), *feld[maske].mean(0), len(ref_p)))
    if grund['nbild'] is not None:
        nb = Image.open(io.BytesIO(g.bild_bytes(grund['nbild'])))
        modus = nb.mode
        na = np.asarray(nb.convert('RGB')).copy()
        m2 = maske
        if na.shape[0] != n:
            _, d2 = rastern(uv, idx[wahl], np.zeros((len(uv), 1), np.float32), na.shape[0])
            _, f2 = rastern(uv, idx[~wahl], np.zeros((len(uv), 1), np.float32), na.shape[0])
            _, k2 = rastern_innen(uv, idx[wahl], na.shape[0])
            m2 = d2 & (~f2 | k2)
        na[m2] = (128, 128, 255)
        aus = io.BytesIO()
        Image.fromarray(na).convert(modus if modus in ('RGB', 'RGBA') else 'RGB').save(aus, 'PNG', optimize=True)
        ersatz[grund['nbild']] = (aus.getvalue(), 'image/png')
        print('   Normalenbild %s: %d Bildpunkte flach' % (j['images'][grund['nbild']].get('name'), m2.sum()))
    # -- Saum rund um das Fenster: Sein Bild hat am Inselrand eine rötliche Kante, sein Normalenbild eine Rille.
    #    Beides läuft vom Fensterrand (voll) bis SAUM_ENDE (nichts) in den glatten Ton bzw. ins Flache aus.
    for t in saum:
        dv = fb.query(t['pos'])[0]
        w = 1.0 - np.clip((dv - SAUM_VOLL) / (SAUM_ENDE - SAUM_VOLL), 0, 1) ** 2 * (3 - 2 * np.clip((dv - SAUM_VOLL) / (SAUM_ENDE - SAUM_VOLL), 0, 1))
        sw = (w[t['idx']] > 0).any(1)
        if not sw.any():
            continue
        werte = np.zeros((len(t['pos']), 4), np.float32)
        be = np.unique(t['idx'][sw])
        werte[be, :3] = ton(t['pos'][be])
        werte[be, 3] = w[be]
        suv = t['uv'] % 1.0 if t['uv'].max() > 1.001 or t['uv'].min() < -0.001 else t['uv']
        for bi, art in ((t['bild'], 'farbe'), (t['nbild'], 'normal')):
            if bi is None:
                continue
            roh = ersatz[bi][0] if bi in ersatz else g.bild_bytes(bi)
            sb = Image.open(io.BytesIO(roh)).convert('RGB')
            sa = np.asarray(sb).copy()
            sn = sa.shape[0]
            f4, sd = rastern(suv, t['idx'][sw], werte, sn)
            for o in stoff:                                   # Wäsche teilt das Bild: ihre Bildpunkte bleiben
                if o['bild'] == t['bild']:
                    ouv = o['uv'] % 1.0 if o['uv'].max() > 1.001 or o['uv'].min() < -0.001 else o['uv']
                    sd &= ~rastern(ouv, o['idx'], np.zeros((len(ouv), 1), np.float32), sn)[1]
            gw = f4[..., 3:4]
            if art == 'farbe':
                misch = lab_zu_srgb(srgb_zu_lab(sa) * (1 - gw) + f4[..., :3] * gw)
            else:
                misch = np.clip(sa * (1 - gw) + np.array([128, 128, 255], np.float32) * gw + 0.5, 0, 255).astype(np.uint8)
            sa[sd] = misch[sd]
            aus = io.BytesIO()
            Image.fromarray(sa).save(aus, 'PNG', optimize=True)
            ersatz[bi] = (aus.getvalue(), 'image/png')
            print('   Saum, %s %s: %d Bildpunkte angeglichen (%d Dreiecke)' % (art, j['images'][bi].get('name'), int((sd & (gw[..., 0] > 0)).sum()), int(sw.sum())))
    os.makedirs(ziel, exist_ok=True)
    zielpfad = '%s/%s.glb' % (ziel, kennung)
    g.schreiben(zielpfad, ersatz)
    print('   geändert:', pruefe_gleich(pfad, zielpfad), '- alles andere bitgleich')
    if bilder:
        os.makedirs(bilder, exist_ok=True)
        ys, xs = np.where(maske)
        k = (max(xs.min() - 40, 0), max(ys.min() - 40, 0), min(xs.max() + 40, n), min(ys.max() + 40, n))
        Image.fromarray(np.hstack([np.asarray(bild)[k[1]:k[3], k[0]:k[2]], rgb[k[1]:k[3], k[0]:k[2]]])).save(
            '%s/%s_grundhaut_fenster_vorher_nachher.png' % (bilder, kennung))


def rastern_innen(uv, idx, n):
    """Wie rastern, aber nur Bildpunkte, deren Mitte deutlich im Dreieck liegt (kein Rand)."""
    deck = np.zeros((n, n), bool)
    p = uv * n - 0.5
    for t in idx:
        a, b, c = p[t]
        x0, x1 = int(np.floor(min(a[0], b[0], c[0]))), int(np.ceil(max(a[0], b[0], c[0])))
        y0, y1 = int(np.floor(min(a[1], b[1], c[1]))), int(np.ceil(max(a[1], b[1], c[1])))
        x0, y0, x1, y1 = max(x0, 0), max(y0, 0), min(x1, n - 1), min(y1, n - 1)
        den = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if x1 < x0 or y1 < y0 or abs(den) < 1e-12:
            continue
        xs, ys = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
        w0 = ((b[1] - c[1]) * (xs - c[0]) + (c[0] - b[0]) * (ys - c[1])) / den
        w1 = ((c[1] - a[1]) * (xs - c[0]) + (a[0] - c[0]) * (ys - c[1])) / den
        drin = (w0 >= 0.02) & (w1 >= 0.02) & (1 - w0 - w1 >= 0.02)
        deck[ys[drin], xs[drin]] = True
    return None, deck


def main():
    a = [x for x in sys.argv[1:] if not x.startswith('--')]
    o = dict((x[2:].split('=', 1) + [''])[:2] for x in sys.argv[1:] if x.startswith('--'))
    bearbeiten(a[0], a[1], a[2], 'nur-messen' in o, o.get('bilder'))


if __name__ == '__main__':
    main()
