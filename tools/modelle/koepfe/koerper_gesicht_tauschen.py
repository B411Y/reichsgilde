"""Tauscht in einer vorhandenen Körperdatei die alte, flache Gesichtshaut gegen die gemalte Haut des Editor-Kopfs (kein Blender).

Aufruf (Python mit numpy, scipy, Pillow):
    python3 koerper_gesicht_tauschen.py <koerper.glb> <ziel.glb> <ordner-koepfe> <kopf> [--fassung=A|B] [--bild=<haut.png>]
Beispiel:
    python3 koerper_gesicht_tauschen.py m_w1.glb m_w1_neu.glb game/assets/modelle/figuren/koepfe m_w1 --fassung=B

Anlass: koerper/m_w1.glb trug bis 27.12.2026 die Haut des Kopfs v5, der Editor-Kopf m_w1_kopf_v6.glb die neuere Malerei.
Kopf und Körper haben dieselbe UV-Aufteilung (am Halsrand kamen im Körper Ecken dazu), das Skript prüft das.
    neu = Körperbild + Gewicht * (Kopfbild - Körperbild), gerechnet in OKLab
Das Gewicht ist 0 an der Halsnaht: Dort bleibt das Körperbild mit seinem Anschluss an den Rumpf. Die feine Zeichnung gilt
ab 0,16 Kopfhöhen Abstand ganz, der großflächige Ton erst ab 0,32 (wie koerper_kopfhaut_kf.py).
Fassung A: Haut des Editor-Kopfs unverändert. Fassung B: dazu die im Bild vorhandenen weichen Schatten im Gesicht verstärkt
(siehe verstaerken()), Maß sind e_w1, z_w1 und h_w1.
Außerhalb der UV-Fläche wird die Randfarbe fortgesetzt, damit kleine Bildstufen nichts Weißes hereinziehen.

Es wird nur dieses eine Bild ersetzt: Netz, UVs, Gelenke, Gewichte, Formschlüssel und Materialien bleiben bitgleich
(glb_bilder.pruefe_gleich bricht sonst ab). Gleiche Eingabe ergibt gleiche Ausgabe. Trägt die Eingabe schon genau diese
Haut, wird sie unverändert kopiert; trägt sie eine andere Fassung dieses Skripts, bricht es ab (sonst mischte der Hals doppelt).
"""
import io
import os
import shutil
import sys

import numpy as np
from PIL import Image
from scipy import ndimage as nd
from scipy.spatial import cKDTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from glb_bilder import Glb, pruefe_gleich                                      # noqa: E402
from koepfe_textur_kf1 import Kopf, srgb_zu_lab, lab_zu_srgb, rastern, auffuellen, stufe   # noqa: E402
from koerper_kopfhaut_kf import NAHT_NULL, NAHT_VOLL, TON_NULL, TON_VOLL, TON_SIGMA, farbbild, bild, kodieren   # noqa: E402


def verstaerken(k):
    """Fassung B: gleiche Malerei, tiefere weiche Schatten. Nur ungerichtete Mittel, keine neue Zeichnung, keine Glanzlichter."""
    g = k.gesicht()
    # 1. Vorhandene Formen (Augenhöhle, Nase, Lippenrand, Kiefer): Schatten voll, helle Stellen kaum. Ab 6 Bildpunkten, damit
    #    Sommersprossen und Poren so bleiben, wie sie im Bild sind.
    form = k.tief(6)[..., 0] - k.tief(75)[..., 0]
    kinn = k.zone('kinn')[1]
    vorn = np.maximum(g, stufe(kinn - 0.75, kinn - 0.35, k.P[..., 1]) * (1 - stufe(kinn, kinn + 0.3, k.P[..., 1])) * stufe(-0.1, 0.4, k.P[..., 2]))
    dazu = np.where(form < 0, 0.42 * form, 0.10 * form)
    k.lab[..., 0] += vorn * k.haut * dazu
    k.lab[..., 1] += vorn * k.haut * np.clip(-form, 0, 0.12) * 0.10            # Schatten eine Spur wärmer
    # 2. Lippen dunkler und satter
    lippe = nd.gaussian_filter(k.lippe, 1.5)
    k.lab[..., 0] -= 0.050 * lippe
    k.lab[..., 1] += 0.012 * lippe
    # 3. Brauen dunkler (nur in der Brauenmaske über den Augen)
    k.lab[..., 0] -= 0.030 * nd.gaussian_filter(k.braue, 1.5) * g
    # 4. Rouge auf den Wangen
    wx, wy, wz = k.zone('wangen')
    rouge = sum(np.exp(-(k.abstand((sx * wx * 0.95, wy - 0.06, wz + 0.06)) / 0.27) ** 2) for sx in (-1, 1))
    k.lab[..., 1] += g * k.haut * 0.010 * rouge
    k.lab[..., 0] -= g * k.haut * 0.010 * rouge


def zielhaut(k, fassung):
    if fassung == 'B':
        verstaerken(k)
    _, voll = rastern(k.uv, k.idx, np.zeros((len(k.uv), 1), np.float32), k.lab.shape[0])
    return voll


def kopf_haut(g):
    """Hautfläche am Kopfnetz und Rumpfecken des Körpers."""
    netze = {m['name']: m for m in g.j['meshes']}
    kopf = [m for n, m in netze.items() if n.endswith('_Kopf')][0]
    rumpf = [m for n, m in netze.items() if n.endswith('_N7D')][0]
    prim = [p for p in kopf['primitives'] if '_Haut' in g.j['materials'][p['material']]['name']][0]
    return prim, np.concatenate([g.zugriff(p['attributes']['POSITION']).astype(np.float64) for p in rumpf['primitives']])


def tauschen(quelle, ziel, ordner, name, fassung='A', bildziel=None):
    g = Glb(quelle)
    prim, rumpf = kopf_haut(g)
    pos = g.zugriff(prim['attributes']['POSITION']).astype(np.float64)
    uv = g.zugriff(prim['attributes']['TEXCOORD_0']).astype(np.float64)
    idx = g.zugriff(prim['indices']).reshape(-1, 3).astype(np.int64)
    k = Kopf(ordner, name)
    _, k.uv, _, k.idx = k.g.netz('_Kopf', '_Haut')

    # Abstand zur Halsnaht (Kopfecken, die auf einer Rumpfecke liegen)
    hoehe = np.ptp(pos[:, 1])
    ab, _ = cKDTree(rumpf).query(pos)
    naht = pos[ab < 0.005 * hoehe]
    assert len(naht) >= 12, 'Halsnaht nicht gefunden'
    d, _ = cKDTree(naht).query(pos)
    # UV-Aufteilung: Abseits der Halsnaht muss jede Körperecke eine Kopfecke mit gleicher UV haben
    fehl, _ = cKDTree(k.uv).query(uv)
    fremd = (fehl > 1e-4) & (d > NAHT_NULL * hoehe)
    assert not fremd.any(), f'UV von Kopf und Körper passen an {int(fremd.sum())} Ecken nicht zusammen'

    voll = zielhaut(k, fassung)
    bi = farbbild(g, g.j['materials'][prim['material']])
    vorlage = bild(g, bi)
    alt = np.asarray(vorlage.convert('RGB'))
    assert alt.shape == k.lab.shape, f'Bildgrößen verschieden: {alt.shape} und {k.lab.shape}'
    n = alt.shape[0]
    w = np.stack([stufe(NAHT_NULL * hoehe, NAHT_VOLL * hoehe, d), stufe(TON_NULL * hoehe, TON_VOLL * hoehe, d)], 1).astype(np.float32)
    feld, deck = rastern(uv, idx, w, n)
    feld = auffuellen(feld, deck)
    fein, ton = (nd.gaussian_filter(feld[..., i], 3)[..., None] for i in (0, 1))
    B = srgb_zu_lab(alt)
    delta = k.lab - B
    maske = (deck & voll).astype(np.float32)
    sig = TON_SIGMA * n / 2048.0
    nenner = np.maximum(nd.gaussian_filter(maske, sig), 1e-4)
    grob = np.stack([nd.gaussian_filter(delta[..., c] * maske, sig) / nenner for c in range(3)], -1)
    neu = lab_zu_srgb(auffuellen(B + grob * ton + (delta - grob) * fein, deck & voll))

    # schon getauscht? Vergleich dort, wo das Gewicht 1 ist
    kern = deck & voll & (fein[..., 0] > 0.9999) & (ton[..., 0] > 0.9999)
    ohne = lab_zu_srgb(Kopf(ordner, name).lab)
    abstand = np.abs(alt[kern].astype(int) - neu[kern].astype(int)).max()
    os.makedirs(os.path.dirname(os.path.abspath(ziel)), exist_ok=True)
    if abstand <= 1:
        if os.path.abspath(quelle) != os.path.abspath(ziel):
            shutil.copyfile(quelle, ziel)
        print(f'{quelle}: trägt Fassung {fassung} schon, unverändert')
        return
    aehnlich = np.corrcoef(alt[kern][:, 0].astype(float), ohne[kern][:, 0].astype(float))[0, 1]
    assert aehnlich < 0.97, f'{quelle}: trägt schon die neue Haut in anderer Fassung (Ähnlichkeit {aehnlich:.3f}); von der Datei mit der alten Haut ausgehen'

    tmp = ziel + '.neu'
    g.schreiben(tmp, {bi: kodieren(neu, vorlage, g.j['images'][bi].get('mimeType', 'image/png'))})
    geaendert = pruefe_gleich(quelle, tmp)
    os.replace(tmp, ziel)
    if bildziel:
        Image.fromarray(neu).save(bildziel, optimize=True)
    an_naht = deck & (fein[..., 0] < 1e-3)
    print(f'{ziel}: Fassung {fassung}, ersetzt {geaendert}, alles andere bitgleich; Ecken {len(uv)}, davon {int((fehl > 1e-4).sum())} nur am Halsrand des Körpers; '
          f'größte Änderung an der Naht {np.abs(neu.astype(int) - alt.astype(int))[an_naht].max()}')


def main():
    a = [x for x in sys.argv[1:] if not x.startswith('--')]
    s = dict(x[2:].split('=', 1) for x in sys.argv[1:] if x.startswith('--'))
    fassung = s.get('fassung', 'A')
    if len(a) != 4 or fassung not in ('A', 'B'):
        sys.exit(__doc__)
    tauschen(*a, fassung, s.get('bild'))


if __name__ == '__main__':
    main()
