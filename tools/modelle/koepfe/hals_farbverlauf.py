"""Zieht den Hautton am Hals einer Stufe-20-Körperdatei zu einem langen Verlauf zwischen Kinn und Schulter (nur Bilder).

Aufruf (Python mit numpy, scipy, Pillow; kein Blender, keine KI):
    python3 hals_farbverlauf.py <koerper-quelle> <koerper-ziel> <kennung> [<kennung> ...] [--staerke=1.0] [--bilder=<ordner>]

Befund: Die Kopfhaut ist am Hals heller und grauer als die Rumpfhaut; der Wechsel lag in einem schmalen Band am Halsrand
(hals_uebergang.py, 0,08 Kopfhöhen). Nach dem Kürzen des Halses ist das Band noch schmaler und liest sich als Ring.
Behebung: Der großflächige Ton (tief gefiltert, OKLab) wird auf der verschweißten Hautfläche von Kopf und Rumpf zwischen
Kinnhöhe und etwas unter der Drosselgrube neu gerechnet: Der Rumpfton wird harmonisch nach oben fortgesetzt, der Kopfton
(ab Kinnhöhe) nach unten (Laplace mit Gewicht 1/Kantenlänge), und über die ganze Halshöhe wird weich vom einen zum anderen
gewechselt. Auf die Bilder kommt nur der Unterschied zwischen neuem und altem großflächigem Ton: die feine Zeichnung der
Haut bleibt. Bildpunkte der Wäsche (teilt ihr Bild mit dem Saum) bleiben. Nach außen (Schulter) läuft die Änderung aus.
Netz, UVs, Gewichte, Skelett und alle anderen Bilder bleiben bitgleich. Nur einmal auf eine Datei anwenden.
"""
import io
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage as nd

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from glb_bilder import Glb, pruefe_gleich                                      # noqa: E402
from koepfe_textur_kf1 import srgb_zu_lab, lab_zu_srgb, rastern                # noqa: E402
import hals_laenge_messen as hm                                                # noqa: E402

UNTEN = 0.45
RING_VOLL, RING_NULL = 1.4, 2.4
SIGMA = 14.0            # Tiefpass in Bildpunkten bei 2048 (großflächiger Ton)


def raster(uv, idx, werte, n, rand=0.0):
    """Wie koepfe_textur_kf1.rastern, aber mit wählbarem Rand: rand=0 trifft nur Bildpunkte, deren Mitte im Dreieck liegt."""
    bild = np.zeros((n, n, werte.shape[1]), np.float32)
    deck = np.zeros((n, n), bool)
    p = uv * n - 0.5
    for t in idx:
        a, b, c = p[t]
        x0, x1 = max(int(np.floor(min(a[0], b[0], c[0]))) - 1, 0), min(int(np.ceil(max(a[0], b[0], c[0]))) + 1, n - 1)
        y0, y1 = max(int(np.floor(min(a[1], b[1], c[1]))) - 1, 0), min(int(np.ceil(max(a[1], b[1], c[1]))) + 1, n - 1)
        den = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if x1 < x0 or y1 < y0 or abs(den) < 1e-12:
            continue
        xs, ys = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
        w0 = ((b[1] - c[1]) * (xs - c[0]) + (c[0] - b[0]) * (ys - c[1])) / den
        w1 = ((c[1] - a[1]) * (xs - c[0]) + (a[0] - c[0]) * (ys - c[1])) / den
        w2 = 1 - w0 - w1
        drin = (w0 >= -rand) & (w1 >= -rand) & (w2 >= -rand)
        if drin.any():
            bild[ys[drin], xs[drin]] = w0[drin, None] * werte[t[0]] + w1[drin, None] * werte[t[1]] + w2[drin, None] * werte[t[2]]
            deck[ys[drin], xs[drin]] = True
    return bild, deck


def stufe(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def bearbeiten(quelle, ziel, kennung, staerke, bilder):
    pfad = '%s/%s.glb' % (quelle, kennung)
    e = hm.messen(pfad)
    g = Glb(pfad)
    j = g.j
    yk, yd = e['punkte']['kinn'][1], e['punkte']['drossel'][1]
    y_oben, y_unten = yk, yd - UNTEN * (yk - yd)
    teile, stoff = [], []
    for n in j['nodes']:
        if 'mesh' not in n:
            continue
        m = j['meshes'][n['mesh']]
        kopf, rumpf = m['name'].endswith('_Kopf'), m['name'].endswith('_N7D')
        if not (kopf or rumpf):
            continue
        for p in m['primitives']:
            mat = j['materials'][p['material']]
            tex = mat.get('pbrMetallicRoughness', {}).get('baseColorTexture')
            if tex is None:
                continue
            t = dict(kopf=kopf, mat=mat['name'], bild=j['textures'][tex['index']]['source'],
                     pos=g.zugriff(p['attributes']['POSITION']).astype(np.float64),
                     uv=g.zugriff(p['attributes']['TEXCOORD_0']).astype(np.float64),
                     idx=g.zugriff(p['indices']).reshape(-1, 3).astype(np.int64))
            if t['uv'].max() > 1.001 or t['uv'].min() < -0.001:
                t['uv'] = t['uv'] % 1.0
            haut = (kopf and '_Haut' in mat['name'] and 'Saum' not in mat['name']) or (rumpf and ('tripo' in mat['name'] or 'Haut_Saum' in mat['name']))
            if haut:
                teile.append(t)
            elif rumpf:
                stoff.append(t)
    # großflächiger Ton je Ecke
    for t in teile:
        t['lab'] = srgb_zu_lab(np.asarray(Image.open(io.BytesIO(g.bild_bytes(t['bild']))).convert('RGB')))
        n = t['lab'].shape[0]
        _, deck = rastern(t['uv'], t['idx'], np.zeros((len(t['uv']), 1), np.float32), n)
        d = deck.astype(np.float32)
        sig = SIGMA * n / 2048
        nenner = np.maximum(nd.gaussian_filter(d, sig), 1e-4)
        grob = np.stack([nd.gaussian_filter(t['lab'][..., a] * d, sig) / nenner for a in range(3)], -1)
        q = t['uv'] * n - 0.5
        t['ton'] = np.stack([nd.map_coordinates(grob[..., a], [q[:, 1], q[:, 0]], order=1, mode='nearest') for a in range(3)], -1)
        t['deck'] = deck
    alle = np.vstack([t['pos'] for t in teile])
    start = np.cumsum([0] + [len(t['pos']) for t in teile])
    _, stelle = np.unique(np.round(alle, 5), axis=0, return_inverse=True)
    stelle = stelle.ravel()
    m = stelle.max() + 1
    P = np.zeros((m, 3)); P[stelle] = alle
    T = np.zeros((m, 3)); zahl = np.zeros(m)
    np.add.at(T, stelle, np.vstack([t['ton'] for t in teile])); np.add.at(zahl, stelle, 1)
    T /= zahl[:, None]
    idx = np.vstack([stelle[t['idx'] + start[i]] for i, t in enumerate(teile)])
    kopfst = np.zeros(m, bool); rumpfst = np.zeros(m, bool)
    for i, t in enumerate(teile):
        (kopfst if t['kopf'] else rumpfst)[stelle[start[i]:start[i + 1]]] = True
    ring = P[kopfst & rumpfst]
    assert len(ring) >= 12, 'Nahtring nicht gefunden'
    achse = ring[:, [0, 2]].mean(0)
    rr = float(np.linalg.norm(ring[:, [0, 2]] - achse, axis=1).max())
    frei = (P[:, 1] > y_unten) & (P[:, 1] < y_oben) & (np.linalg.norm(P[:, [0, 2]] - achse, axis=1) < RING_NULL * rr)
    kanten = np.unique(np.sort(np.concatenate([idx[:, [0, 1]], idx[:, [1, 2]], idx[:, [2, 0]]]), 1), axis=0)
    kanten = kanten[kanten[:, 0] != kanten[:, 1]]
    kg = 1.0 / np.maximum(np.linalg.norm(P[kanten[:, 0]] - P[kanten[:, 1]], axis=1), 1e-5)
    def fortsetzen(fest, weg):
        """Setzt den Ton der festen Stellen harmonisch über die freien fort; Stellen in weg gehören nicht zum Netz."""
        ka = kanten[~weg[kanten[:, 0]] & ~weg[kanten[:, 1]]]
        kw = 1.0 / np.maximum(np.linalg.norm(P[ka[:, 0]] - P[ka[:, 1]], axis=1), 1e-5)
        los = ~fest & ~weg
        F = T.copy()
        F[los] = T[fest].mean(0)
        for _ in range(6000):
            summe = np.zeros_like(F); nenner = np.zeros(m)
            np.add.at(summe, ka[:, 0], F[ka[:, 1]] * kw[:, None]); np.add.at(nenner, ka[:, 0], kw)
            np.add.at(summe, ka[:, 1], F[ka[:, 0]] * kw[:, None]); np.add.at(nenner, ka[:, 1], kw)
            n2 = summe / np.maximum(nenner, 1e-12)[:, None]
            w = los & (nenner > 0)
            aend = np.abs(n2[w] - F[w]).max() if w.any() else 0.0
            F[w] = n2[w]
            if aend < 2e-6:
                break
        return F
    oben_fest = P[:, 1] >= y_oben
    # Rumpfton nach oben fortgesetzt (fest: alles unter dem Bereich und außerhalb des Halses) und Kopfton nach unten
    # fortgesetzt (fest: alles ab Kinnhöhe); dazwischen wird über die ganze Halshöhe weich von einem zum anderen
    # gewechselt. So liegt der Wechsel nirgends in einem Band: weder am Halsrand noch unter dem Kiefer.
    rumpfton = fortsetzen(~frei & ~oben_fest, oben_fest)
    kopfton = fortsetzen(oben_fest, ~frei & ~oben_fest)
    anteil = stufe(yd - 0.1 * (yk - yd), y_oben, P[:, 1])[:, None]
    D = rumpfton * (1 - anteil) + kopfton * anteil
    aussen = 1 - stufe(RING_VOLL, RING_NULL, np.linalg.norm(P[:, [0, 2]] - achse, axis=1) / rr)
    delta = (D - T) * (staerke * aussen * frei)[:, None]
    ersatz = {}
    je_bild = {}
    for i, t in enumerate(teile):
        je_bild.setdefault(t['bild'], []).append((i, t))
    for bi, liste in je_bild.items():
        lab = liste[0][1]['lab'].copy()
        n = lab.shape[0]
        # Bildpunkte gehören dem Dreieck, in dem ihre Mitte liegt. Die Inseln liegen im Bild dicht an dicht: Mit Rand
        # gerastert bekämen Randpunkte fremder Inseln die Änderung ab (helle Körner und Striche am Inselrand).
        belegt = np.zeros((n, n), bool)
        for o in stoff + [x for x in teile]:
            if o['bild'] == bi:
                belegt |= raster(o['uv'], o['idx'], np.zeros((len(o['uv']), 1), np.float32), n)[1]
        summe = np.zeros((n, n, 3), np.float32)
        geaendert = np.zeros((n, n), bool)
        for i, t in liste:
            dv = delta[stelle[start[i]:start[i + 1]]].astype(np.float32)
            wahl = (np.abs(dv).sum(1) > 0)[t['idx']].any(1)
            if not wahl.any():
                continue
            feld, deck = raster(t['uv'], t['idx'][wahl], dv, n)
            summe[deck] = feld[deck]
            geaendert |= deck
        if geaendert.any():
            # freie Bildpunkte neben den Inseln (Fuge, bis 3 Punkte) bekommen die Änderung des nächsten Inselpunkts
            ab, (iy, ix) = nd.distance_transform_edt(~geaendert, return_indices=True)
            fuge = ~belegt & ~geaendert & (ab <= 3)
            summe[fuge] = summe[iy[fuge], ix[fuge]]
            geaendert |= fuge
            lab[geaendert] += summe[geaendert]
        if geaendert.any():
            rgb = lab_zu_srgb(lab)
            alt = np.asarray(Image.open(io.BytesIO(g.bild_bytes(bi))).convert('RGB'))
            rgb = np.where(geaendert[..., None], rgb, alt)
            aus = io.BytesIO()
            Image.fromarray(rgb).save(aus, 'PNG', optimize=True)
            ersatz[bi] = (aus.getvalue(), 'image/png')
            print('   %s: %d Bildpunkte, größte Änderung des Tons %.3f (OKLab)' % (
                j['images'][bi].get('name'), int(geaendert.sum()), float(np.abs(delta).max())))
            if bilder:
                os.makedirs(bilder, exist_ok=True)
                ys, xs = np.where(geaendert)
                k = (max(xs.min() - 20, 0), max(ys.min() - 20, 0), min(xs.max() + 20, n), min(ys.max() + 20, n))
                Image.fromarray(np.hstack([alt[k[1]:k[3], k[0]:k[2]], rgb[k[1]:k[3], k[0]:k[2]]])).save(
                    '%s/%s_%s_vorher_nachher.jpg' % (bilder, kennung, j['images'][bi].get('name')), quality=90)
    os.makedirs(ziel, exist_ok=True)
    zielpfad = '%s/%s.glb' % (ziel, kennung)
    g.schreiben(zielpfad, ersatz)
    print('%s: Ton von %d Stellen zwischen y %.4f und %.4f neu verteilt, geändert %s, alles andere bitgleich' % (
        kennung, int(frei.sum()), y_unten, y_oben, pruefe_gleich(pfad, zielpfad)))


def main():
    a = [x for x in sys.argv[1:] if not x.startswith('--')]
    o = dict(x[2:].split('=', 1) for x in sys.argv[1:] if x.startswith('--'))
    for k in a[2:]:
        bearbeiten(a[0], a[1], k, float(o.get('staerke', 1.0)), o.get('bilder'))


if __name__ == '__main__':
    main()
