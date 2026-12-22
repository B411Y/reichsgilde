"""Zieht die Texturkorrektur KF-1/KF-2 der Editor-Köpfe in die Körperdateien nach (nur Farbbilder, kein Blender).

Aufruf (Python mit numpy, scipy, Pillow):
    python3 koerper_kopfhaut_kf.py <koerper-quelle> <koerper-ziel> <koepfe-vor-kf> <koepfe-nach-kf> [kennung ...] [--bilder=<ordner>]

Die Körperdateien (figuren/koerper/<kennung>.glb) tragen eine eigene Kopie von Kopfhaut und Ohren ihres Kopfes.
Die Kopie hat dieselbe UV-Aufteilung wie der Editor-Kopf, ist aber am Hals schon an den Rumpf angeglichen
(hals_uebergang.py). Darum wird nicht das Bild getauscht, sondern die Änderung übertragen:
    neu = Körperbild + Gewicht * (Kopfbild nach KF - Kopfbild vor KF), gerechnet in OKLab.
Das Gewicht ist 0 an der Halsnaht (Lage der Ecken im Raum, in die UV-Fläche gerastert), damit der Anschluss an
den Rumpf bleibt. Die feine Zeichnung der Änderung gilt ab 0,16 Kopfhöhen Abstand ganz, der großflächige Ton
(weichgezeichneter Anteil) erst ab 0,32: Er läuft über die ganze Halslänge aus, sonst steht am Hals ein helles
Band über dem Rumpfton. Ohren (eigene Bilder) bekommen die Änderung ganz.
Netz, Formschlüssel, UVs, Gelenke und Materialien bleiben bitgleich (glb_bilder.pruefe_gleich bricht sonst ab).
<koepfe-vor-kf> und <koepfe-nach-kf>: Ordner mit <kennung>/<kopf>.glb oder flach mit <kennung>_*.glb.
"""
import glob
import io
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage as nd
from scipy.spatial import cKDTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from glb_bilder import Glb, pruefe_gleich                                      # noqa: E402
from koepfe_textur_kf1 import srgb_zu_lab, lab_zu_srgb, rastern, auffuellen, stufe   # noqa: E402

NAHT_NULL, NAHT_VOLL = 0.05, 0.16      # in Kopfhöhen: bis hier keine, ab hier die ganze feine Zeichnung
TON_NULL, TON_VOLL = 0.03, 0.32        # dasselbe für den großflächigen Ton
TON_SIGMA = 28                         # Weichzeichner für den Ton in Bildpunkten (bei 2048)


def kopf_datei(ordner, kennung):
    treffer = sorted(glob.glob(os.path.join(ordner, kennung, '*.glb')) + glob.glob(os.path.join(ordner, kennung + '_*.glb')))
    assert treffer, f'{kennung}: kein Kopf in {ordner}'
    return treffer[0]


def farbbild(g, material):
    return g.j['textures'][material['pbrMetallicRoughness']['baseColorTexture']['index']]['source']


def bild(g, i):
    return Image.open(io.BytesIO(g.bild_bytes(i)))


def kodieren(rgb, vorlage, mime):
    puffer = io.BytesIO()
    b = Image.fromarray(rgb, 'RGB')
    if vorlage.mode == 'RGBA':
        b.putalpha(vorlage.getchannel('A'))
    if mime == 'image/jpeg':
        b.convert('RGB').save(puffer, 'JPEG', quality=95, subsampling=0)
    else:
        b.save(puffer, 'PNG', optimize=True)
    return puffer.getvalue(), mime


def bearbeiten(quelle, ziel, vor, nach, kennung, bilder=None):
    pfad = os.path.join(quelle, kennung + '.glb')
    g, ga, gn = Glb(pfad), Glb(kopf_datei(vor, kennung)), Glb(kopf_datei(nach, kennung))
    j = g.j
    ersatz, zeilen = {}, []
    # Materialien des Kopfes, deren Farbbild sich durch KF geändert hat (Haut, Ohren): über den Materialnamen zuordnen
    je_name_a = {m['name'].split('.')[0]: m for m in ga.j['materials'] if 'baseColorTexture' in m.get('pbrMetallicRoughness', {})}
    je_name_n = {m['name'].split('.')[0]: m for m in gn.j['materials'] if 'baseColorTexture' in m.get('pbrMetallicRoughness', {})}
    kopf_netz = [m for m in j['meshes'] if m['name'].endswith('_Kopf')][0]
    rumpf_netz = [m for m in j['meshes'] if m['name'].endswith('_N7D')][0]
    haut_p = [p for p in kopf_netz['primitives'] if '_Haut' in j['materials'][p['material']]['name']][0]
    fertig = set()
    for mat in j['materials']:
        name = mat['name'].split('.')[0]
        if name not in je_name_a or name not in je_name_n or 'baseColorTexture' not in mat.get('pbrMetallicRoughness', {}):
            continue
        bi = farbbild(g, mat)
        if bi in fertig:
            continue
        A = np.asarray(bild(ga, farbbild(ga, je_name_a[name])).convert('RGB'))
        N = np.asarray(bild(gn, farbbild(gn, je_name_n[name])).convert('RGB'))
        if A.shape == N.shape and not (A != N).any():
            continue                                        # KF hat dieses Bild nicht geändert
        vorlage = bild(g, bi)
        B = np.asarray(vorlage.convert('RGB'))
        if not (A.shape == N.shape == B.shape):
            zeilen.append(f'{name}: Bildgrößen verschieden ({B.shape[1]}, {A.shape[1]}, {N.shape[1]}), ausgelassen')
            continue
        gewicht = np.ones(B.shape[:2], np.float32)
        gewicht_ton = None
        ist_haut = mat is j['materials'][haut_p['material']]
        if ist_haut:
            # Abstand zur Halsnaht: Ecken der Kopfhaut, die auf einer Rumpfecke liegen
            pos = g.zugriff(haut_p['attributes']['POSITION']).astype(np.float64)
            uv = g.zugriff(haut_p['attributes']['TEXCOORD_0']).astype(np.float64)
            idx = g.zugriff(haut_p['indices']).reshape(-1, 3).astype(np.int64)
            rumpf = np.concatenate([g.zugriff(p['attributes']['POSITION']).astype(np.float64) for p in rumpf_netz['primitives']])
            hoehe = pos[:, 1].max() - pos[:, 1].min()
            ab, _ = cKDTree(rumpf).query(pos)
            naht = pos[ab < 0.005 * hoehe]
            assert len(naht) >= 12, f'{kennung}: Halsnaht nicht gefunden'
            d, _ = cKDTree(naht).query(pos)
            w = stufe(NAHT_NULL * hoehe, NAHT_VOLL * hoehe, d).astype(np.float32)
            wt = stufe(TON_NULL * hoehe, TON_VOLL * hoehe, d).astype(np.float32)
            feld, deck = rastern(uv, idx, np.stack([w, wt], 1), B.shape[0])
            feld = auffuellen(feld, deck)
            gewicht = nd.gaussian_filter(feld[..., 0], 3)
            gewicht_ton = nd.gaussian_filter(feld[..., 1], 3)
        delta = srgb_zu_lab(N) - srgb_zu_lab(A)
        if gewicht_ton is None:
            neu = lab_zu_srgb(srgb_zu_lab(B) + delta * gewicht[..., None])
        else:
            sig = TON_SIGMA * B.shape[0] / 2048.0
            ton = np.stack([nd.gaussian_filter(delta[..., c], sig) for c in range(3)], -1)
            neu = lab_zu_srgb(srgb_zu_lab(B) + ton * gewicht_ton[..., None] + (delta - ton) * gewicht[..., None])
        ersatz[bi] = kodieren(neu, vorlage, j['images'][bi].get('mimeType', 'image/png'))
        fertig.add(bi)
        diff = np.abs(neu.astype(int) - B.astype(int)).max(2)
        zeilen.append(f'{j["images"][bi]["name"]} ({name}): geändert {100 * (diff > 2).mean():.1f} % der Bildpunkte, '
                      f'größte Änderung {int(diff.max())}' + (', an der Halsnaht 0' if ist_haut else ''))
        if bilder:
            os.makedirs(bilder, exist_ok=True)
            Image.fromarray(np.concatenate([B, neu], 1)).resize((1024, 512), Image.LANCZOS).save(
                os.path.join(bilder, f'{kennung}_{j["images"][bi]["name"]}_vorher_nachher.jpg'), quality=90)
    assert ersatz, f'{kennung}: kein Bild zu ändern'
    os.makedirs(ziel, exist_ok=True)
    aus = os.path.join(ziel, kennung + '.glb')
    tmp = aus + '.neu'
    g.schreiben(tmp, ersatz)
    geaendert = pruefe_gleich(pfad, tmp)
    os.replace(tmp, aus)
    print(f'{kennung}: {len(geaendert)} Bilder ersetzt, alles andere bitgleich')
    for z in zeilen:
        print('   ' + z)


def main():
    a = [x for x in sys.argv[1:] if not x.startswith('--')]
    bilder = next((x.split('=', 1)[1] for x in sys.argv[1:] if x.startswith('--bilder=')), None)
    for kennung in a[4:] or ['m_m1', 'e_m1', 'e_w1']:
        bearbeiten(a[0], a[1], a[2], a[3], kennung, bilder)


if __name__ == '__main__':
    main()
