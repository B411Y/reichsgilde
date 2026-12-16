"""Wohnhaushüllen nach dem AO-Backen ergänzen. Blender -b --python wohnhaus_sockel.py -- QUELLE ZIEL

QUELLE enthält die fertigen Hüllen der Volksskripte ohne Zusatz (erstmals 124235b2).
ZIEL ist ein neuer Ordner. Sockel und Traufpfannen ergänzen vorhandene Flächen
in Haus und Dach. Die AO-Inseln bleiben an ihrer Stelle.
"""
import importlib
import json
import random
from pathlib import Path
import struct
import sys

import numpy as np
from mathutils import Vector

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
import fuellhaeuser as F
import glbmesh

Z = F.Z


def waende(p):
    """Senkrechte lange Wandflächen auf Sockelhöhe, in GLB-Koordinaten.

    Kurze Laibungen, Eckquader, Stufen und Gewände sind keine Wände.
    """
    d = np.ptp(p, axis=1)
    n = np.cross(p[:, 1]-p[:, 0], p[:, 2]-p[:, 0])
    for achse in (0, 2):
        quer = 2-achse
        maske = ((d[:, achse] < .0001) & (d[:, quer] > .28) &
                 (p[:, :, 1].min(1) < .20) & (p[:, :, 1].max(1) > .20))
        for vorzeichen in (-1, 1):
            ids = np.flatnonzero(maske & (vorzeichen*n[:, achse] > 0))
            ebenen = sorted(set(p[ids, 0, achse]), reverse=vorzeichen > 0)
            for ort in ebenen:
                wand = ids[p[ids, 0, achse] == ort]
                teile = sorted((float(t.min()), float(t.max())) for t in p[wand, :, quer])
                ende = -np.inf
                for a, b in teile:
                    if a > ende + .001:
                        if ende != -np.inf and ende-start > .55:
                            yield achse, vorzeichen, float(ort), start, ende, wand
                        start = a
                    ende = max(ende, b)
                if ende-start > .55:
                    yield achse, vorzeichen, float(ort), start, ende, wand


def wand_uv(p, uv2, punkte, quer):
    """Pro Stein eine gemeinsame AO-Insel. Kein Interpolieren über Atlasnähte.

    Den Mittelpunkt auf das nächste Wanddreieck projizieren. Die UV einer
    Steinecke bleibt durch konvexe Gewichte immer in diesem Dreieck.
    """
    a = p[:, :, [quer, 1]].astype(float)
    basis = np.linalg.inv(np.concatenate((a, np.ones((*a.shape[:2], 1))), axis=2))
    q = punkte.reshape(-1, 7*3, 3)[:, :, [quer, 1]]
    q = np.concatenate((q, np.ones((*q.shape[:2], 1))), axis=2)
    mitte = q.mean(axis=1)
    gewichte = np.einsum('ij,kjl->ikl', mitte, basis)
    wahl = gewichte.min(axis=2).argmax(axis=1)
    bary = np.maximum(0., q @ basis[wahl])
    bary /= bary.sum(axis=2, keepdims=True)
    return ((.98*bary + .02/3) @ uv2[wahl]).reshape(-1, 2)


def sockel(name, daten, ind, schwelle, links):
    p = daten['POSITION'][ind.reshape(-1, 3)]
    ao = daten['TEXCOORD_1'][ind.reshape(-1, 3)]
    teile = []
    hof = None
    if '_s5_' in name:
        # Nur das Haupthaus. Keine Steine an Beeten, Torlaibungen oder Brunnen.
        hof = importlib.import_module('wohnhaus_'+name.split('_')[1]+'_s45_masse').STUFEN[5]
    for i, (achse, vorzeichen, ort, anfang, ende, wand) in enumerate(waende(p)):
        quer = 2-achse
        if hof:
            x, z = (hof['x0'], hof['x1']), (-hof['y1'], -hof['y0'])
            grenzen, laenge = (x, z) if achse == 0 else (z, x)
            if abs(ort-grenzen[int(vorzeichen > 0)]) > .001:
                continue
            anfang, ende = max(anfang, laenge[0]), min(ende, laenge[1])
        if ende-anfang < 1.0:
            continue
        front = achse == (0 if links else 2) and vorzeichen == (-1 if links else 1)
        # Die beiden Stufen und der Portalrahmen vor der Wand bleiben frei.
        luecken = []
        if front and abs(ort-schwelle[achse]) < .6:
            mitte = schwelle[quer]-anfang
            rand = .84 if '_s4_' in name or '_s5_' in name else .73
            luecken = [(max(0., mitte-rand), min(ende-anfang, mitte+rand), 0., 2.)]
            if luecken[0][0] >= luecken[0][1]:
                luecken = []
        o = Vector((ort, -anfang, 0) if achse == 0 else (anfang, -ort, 0))
        entlang = Vector((0, -1, 0) if achse == 0 else (1, 0, 0))
        aus = Vector((vorzeichen, 0, 0) if achse == 0 else (0, -vorzeichen, 0))
        ebene = Z.Ebene(o, entlang, Z.EZ, o-aus)
        teil = Z.Teil('Sockel', Z.BA)
        saat = 1009*i + sum(k*ord(c) for k, c in enumerate(name, 1))
        Z.feldstein.feldsteine(teil, ebene, ende-anfang, 0., Z.Z_SOCKEL, luecken,
                               Z.BA['bruchstein'], saat, ueber=0.)
        if not teil.flaechen:
            continue
        F.sockel_fern(teil)
        pos = np.asarray([tuple(q) for t in teil.flaechen for q in t[0]])[:, [0, 2, 1]] * [1, 1, -1]
        uv = np.asarray([u for t in teil.flaechen for u in t[1]])
        uv2 = wand_uv(p[wand], ao[wand], pos, quer)
        teile.append(np.column_stack((pos, uv, uv2)))
    # Flanken eines Steins teilen ihre Normalen, getrennte Steine bleiben getrennt.
    punkte, indices = np.unique(np.vstack(teile).astype('<f4'), axis=0, return_inverse=True)
    f = indices.reshape(-1, 3)
    a, b, c = punkte[f, :3].transpose(1, 0, 2)
    n = np.cross(b-a, c-a)
    normalen = np.zeros_like(punkte[:, :3])
    for spalte in f.T:
        np.add.at(normalen, spalte, n)
    normalen /= np.linalg.norm(normalen, axis=1, keepdims=True)
    farbe = np.zeros((len(punkte), 4), dtype='<u2')
    farbe[:, 3] = 65535
    neu = dict(POSITION=punkte[:, :3], NORMAL=normalen, TEXCOORD_0=punkte[:, 3:5],
               TEXCOORD_1=punkte[:, 5:], COLOR_0=farbe)
    assert np.isfinite(normalen).all() and np.all(np.linalg.norm(n, axis=1) > 1e-8)
    assert punkte[:, 5:].min() >= 0 and punkte[:, 5:].max() <= 1
    assert len(daten['POSITION']) + len(punkte) < 65535
    return neu, f.ravel() + len(daten['POSITION'])


def tonziegel(daten, ind):
    """Die unterste Reihe des Hauptdachs hat bereits 3 cm Hub.

    An ihre Unterkante kommen die Biber der Füllhäuser. Die kleinen Dächer
    bleiben unberührt. Die Dachfarbe liefert wie bisher das Trim-Sheet.
    """
    f = ind.reshape(-1, 3)
    p = daten['POSITION'][f]
    v = daten['TEXCOORD_0'][f, 1]
    # Oberkante des langen, senkrechten Stirnbretts. Die kurzen Stirnen
    # einzelner Ziegelreihen und die schrägen Dachflächen fallen heraus.
    normalen = daten['NORMAL'][f[:, 0]]
    kandidaten = ((np.ptp(p, axis=1).max(axis=1) > 5) & (np.isclose(v, .25).sum(1) == 2)
                  & (abs(normalen[:, 1]) < .001))
    extra = []
    zufall = random.Random(2615)
    def flaeche(ecken, richtung, ton):
        F.profilflaeche(extra, ecken, richtung, ton)
    # Das Walmdach hat auch vorn und hinten eine Traufe. Am Stadthof
    # nur das Satteldach der Halle, nicht das niedrige Pultdach der Esse.
    if kandidaten.sum() == 3:
        kandidaten &= abs(normalen[:, 0]) > .99
    assert kandidaten.sum() in (2, 4)
    for i in np.flatnonzero(kandidaten):
        ids = f[i, np.isclose(v[i], .25)]
        a, b = np.column_stack((daten['POSITION'][ids], daten['NORMAL'][ids],
                                daten['TEXCOORD_0'][ids], daten['TEXCOORD_1'][ids], np.ones((2, 4)))).astype(float)
        assert abs(a[1]-b[1]) < .001 and np.linalg.norm(a[:3]-b[:3]) > 5
        F.traufziegel(a, b, normalen[i], zufall, flaeche)
    punkte, indices = np.unique(np.array(extra).reshape(-1, 14)[:, :10].astype('<f4'),
                                axis=0, return_inverse=True)
    farbe = np.zeros((len(punkte), 4), dtype='<u2')
    farbe[:, 3] = 65535
    return dict(POSITION=punkte[:, :3], NORMAL=punkte[:, 3:6], TEXCOORD_0=punkte[:, 6:8],
                TEXCOORD_1=punkte[:, 8:10], COLOR_0=farbe), indices.ravel()+len(daten['POSITION'])


def ergaenzen(pfad, ziel):
    doc, block = glbmesh.lesen(pfad)
    name = pfad.stem
    knoten = {k['name']: k for k in doc['nodes']}
    assert 'Tuer_'+name not in knoten, 'Bereits ergänzt: '+name
    links = name in ('wohnhaus_elb_s1_g3', 'wohnhaus_halbling_s1_g3')
    anker = knoten['Anker_Tuer']
    x, y, z = anker['translation']
    schwelle, vorplatz = F.tuer_paar(name, x+.2 if links else x, -z if links else .2-z, y-.02, links)
    assert np.allclose(vorplatz['translation'], anker['translation'])
    anker['rotation'] = vorplatz['rotation']
    doc['scenes'][doc['scene']]['nodes'].append(len(doc['nodes']))
    doc['nodes'].append(schwelle)

    haus = doc['meshes'][knoten['Haus']['mesh']]
    # Elb S2 hat ein verputztes Erdgeschoss. Auch hier wählt die UV das
    # Bruchsteinband desselben Trim-Sheets, die Wand liefert die passende AO.
    stoffe = ('Lehmputz',) if name.startswith('wohnhaus_elb_s2_') else ('Bruchstein', 'Haustein')
    stein, = [pr for pr in haus['primitives'] if doc['materials'][pr['material']]['name'] in stoffe]
    zusatz = {}
    def erweitern(teil, bauen):
        daten = {k: glbmesh.accessor(doc, block, v) for k, v in teil['attributes'].items()}
        ind = glbmesh.accessor(doc, block, teil['indices']).ravel()
        neu, index = bauen(daten, ind)
        assert index.max() <= np.iinfo(ind.dtype).max and neu.keys() == daten.keys()
        zusatz.update({teil['attributes'][k]: v for k, v in neu.items()})
        zusatz[teil['indices']] = index
        return len(index)//3

    steine = erweitern(stein, lambda d, i: sockel(name, d, i, schwelle['translation'], links))
    pfannen = 0
    # Entscheidend ist das tatsächliche Band. Zwerg ab S3 heißt im GLB noch Schiefer.
    if name.startswith(('wohnhaus_mensch_s2_', 'wohnhaus_zwerg_s3_', 'wohnhaus_zwerg_s4_', 'wohnhaus_zwerg_s5_')):
        dach = doc['meshes'][knoten['Dach']['mesh']]
        ton, = [pr for pr in dach['primitives'] if doc['materials'][pr['material']]['name'] in ('Dachziegel', 'Schiefer')]
        pfannen = erweitern(ton, tonziegel)
    bloecke = {}
    for nummer, werte in zusatz.items():
        acc = doc['accessors'][nummer]
        sicht = acc['bufferView']
        basis = glbmesh.accessor(doc, block, nummer)
        assert not acc.get('byteOffset') and basis.nbytes == doc['bufferViews'][sicht]['byteLength']
        assert sum(a['bufferView'] == sicht for a in doc['accessors']) == 1
        bloecke[sicht] = werte.astype(basis.dtype).tobytes()
        acc['count'] += len(werte)
        if 'min' in acc:
            acc['min'] = np.minimum(acc['min'], werte.min(0)).tolist()
            acc['max'] = np.maximum(acc['max'], werte.max(0)).tolist()
    buf = bytearray()
    for i, v in enumerate(doc['bufferViews']):
        start = v.get('byteOffset', 0)
        b = block[start:start+v['byteLength']] + bloecke.get(i, b'')
        v.update(byteOffset=len(buf), byteLength=len(b))
        buf.extend(b)
        buf.extend(bytes(-len(buf) % 4))
    doc['buffers'][0]['byteLength'] = len(buf)
    text = json.dumps(doc, separators=(',', ':')).encode()
    text += b' ' * (-len(text) % 4)
    with (ziel/pfad.name).open('xb') as f:
        f.write(struct.pack('<4sIII4s', b'glTF', 2, len(text)+len(buf)+28, len(text), b'JSON'))
        f.write(text)
        f.write(struct.pack('<I4s', len(buf), b'BIN\0'))
        f.write(buf)
    print(name, steine, pfannen, flush=True)


if __name__ == '__main__':
    quelle, ziel = map(Path, sys.argv[sys.argv.index('--')+1:])
    ziel.mkdir(parents=True, exist_ok=False)
    for pfad in sorted(quelle.glob('wohnhaus_*_s?_g?.glb')):
        ergaenzen(pfad, ziel)
