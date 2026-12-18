"""GLB-Prüfung mit Python + NumPy oder Blender -b --python-exit-code 1 --python <dieses Skript>."""
from pathlib import Path
import sys

import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from glbmesh import accessor, lesen

MODELLE = Path(__file__).resolve().parents[3] / 'game/assets/modelle'
ZEILEN = MODELLE / 'gebaeude/zeilen'
VOLK = ('mensch', 'halbling')


def grundmodelle():
    for volk in VOLK:
        satz = volk + '_s1'
        for modul in ('k_g4', 'k_g6', 'k_g8', 'k_t6', 'k_t8', 'eck', 'kappe_offen', 'tor', 'hinterhaus'):
            yield satz + '_' + modul, ZEILEN / f'zeile_{satz}.glb', modul
            if modul == 'k_g8':
                yield satz + '_k_g8_knick', ZEILEN / f'zeile_{satz}.glb', modul
        for nr in range(1, 5):
            name = f'wohnhaus_{satz}_g{nr}'
            yield name, MODELLE / 'gebaeude/neubau' / (name + '.glb'), 'Dach'
    yield 'fachwerkhaus', MODELLE / 'gebaeude/fachwerkhaus.glb', 'Haus'
    yield 'kraeutergarten', MODELLE / 'umland/kraeutergarten.glb', 'Haus'


def bestand(pfad, modul):
    j, _ = lesen(pfad)
    zahlen = []
    for i, n in enumerate(j['nodes']):
        if n['name'] not in [modul + s for s in ('', '_a', '_b', '_c')]:
            continue
        # Die Stadtansicht setzt die Hülle direkt in den lokalen Rahmen des Moduls.
        assert i in j['scenes'][j.get('scene', 0)]['nodes'], (pfad, n['name'])
        assert not {'translation', 'scale', 'rotation', 'matrix'}.intersection(n), (pfad, n['name'])
        p = j['meshes'][n['mesh']]['primitives']
        zahlen.append(sum(j['accessors'][t['indices']]['count'] // 3 for t in p
                          if j['materials'][t['material']]['name'] in ('Stroh', 'Strohkante', 'Firstsoden')))
    assert zahlen and min(zahlen) == max(zahlen) > 0, (modul, zahlen)
    return zahlen[0]


def pruefen(j, b, name, modul, fern):
    k = name + '_dach' + ('_fern' if fern else '')
    n, = [n for n in j['nodes'] if n['name'] == k]
    assert not {'translation', 'scale', 'rotation', 'matrix'}.intersection(n), k
    p, = j['meshes'][n['mesh']]['primitives']
    f = accessor(j, b, p['indices']).reshape(-1, 3)
    daten = {a: accessor(j, b, p['attributes'][a]) for a in
             ('POSITION', 'NORMAL', 'COLOR_0', 'TEXCOORD_0', 'TEXCOORD_1')}
    v = daten['POSITION'].astype(float)
    assert all(len(a) == len(v) and np.isfinite(a).all() for a in daten.values()), k
    assert f.max() < len(v) and np.ptp(daten['COLOR_0'][:, 1]) > .1, k
    saum = daten['TEXCOORD_1'][f, 1] > .5
    assert saum.any() and not saum.all() and (saum.all(axis=1) == saum.any(axis=1)).all(), k
    # Export trennt Ecken an UV- und Normalennähten. Je geometrischer Kante
    # muss es genau zwei entgegengesetzt durchlaufene Dreieckskanten geben.
    _, ids = np.unique(v, axis=0, return_inverse=True)
    t = ids[f]
    kanten = np.stack((t, np.roll(t, -1, axis=1)), axis=2).reshape(-1, 2)
    a, b1 = kanten.T
    assert (a != b1).all(), (k, 'Nullkante')
    assert np.array_equal(np.sort(a * len(v) + b1), np.sort(b1 * len(v) + a)), (k, 'offene Kante')
    assert len(np.unique(a * len(v) + b1)) == len(a), (k, 'Mehrfachkante')
    u, r, s = v[f].transpose(1, 0, 2)
    assert np.sum(np.cross(r, s) * u) > 0, (k, 'Orientierung')
    assert np.min(np.linalg.norm(np.cross(r-u, s-u), axis=1)) > 1e-10, (k, 'Nullfläche')
    if modul not in ('Haus', 'Dach'):
        x = v[:, 0]
        if name == 'k_g6':  # Randanpassung der bestehenden Pilotdatei beim Einsetzen
            x = np.where(x < .08, .08 + (x - .08) * .29, np.where(x > 5.92, 5.92 + (x - 5.92) * .29, x))
        grenzen = {'kappe_offen': (-.30, 0), 'tor': (0, 3), 'hinterhaus': (0, 4), 'eck': (0, 8.91)}
        lo, hi = grenzen[modul] if modul in grenzen else (0, int(modul[-1]))
        assert lo <= x.min() and x.max() <= hi, (k, x.min(), x.max())
        if modul == 'eck':
            assert v[:, 2].min() >= -8, k
        if modul.startswith('k_g') and name != 'k_g6':
            # Fransen gibt es nur straßen- und hofseitig. Am Knick bleibt hinten die geschlossene Hülle.
            z_saum = v[f[saum.all(axis=1)], 2].mean(axis=1)
            assert (z_saum > 0).any() and ((z_saum > 0) | (z_saum < -8)).all(), k
            assert bool((z_saum < -8).any()) == (not name.endswith('_knick')), k
        if modul == 'k_g8':
            # Entspricht Abschluss.Reet im ZeilenSammler. Der Knick darf
            # den Hofüberstand nur hinten einziehen, auch am gedrehten G8.
            z = v[:, 2]
            ecke = np.where(z < -7.92, -7.92 + (z + 7.92) * .09, z)
            assert z.min() < -8 <= ecke.min() < -7.99 and ecke.max() == z.max(), k
    return len(f)


def stadtvergleich(zahlen):
    """Fester Startplan vom 14.12.2026 gegen 89d0301b, nur Deckung vor dem Import.
    Alle G8 als Gerade gezählt (obere Grenze). Die PC-Füllungen bleiben konstant.
    """
    namen = [f'{volk}_s1_k_g{b}' for volk in VOLK for b in (4, 6, 8)] + ['kraeutergarten']
    print('\n| Startplan | LOD | Bisher | Fix 10 | Änderung |')
    print('|---|---:|---:|---:|---:|')
    for stadt, anzahl, fuellung in (
        ('Köln', (14, 13, 12, 4, 5, 8, 2), 33),
        ('Greybox', (3, 0, 6, 1, 2, 1, 1), 8),
        ('Messstadt', (6, 6, 8, 0, 3, 3, 2), 19),
        ('Probestadt', (8, 3, 6, 0, 2, 3, 0), 14),
    ):
        for lod, fest in enumerate((7746, 8138)):
            alt, neu = [fuellung * fest + sum(n * zahlen[m][lod][i] for m, n in zip(namen, anzahl))
                        for i in (0, 1)]
            print(f'| {stadt} | {lod} | {alt} | {neu} | {100 * (neu / alt - 1):+.2f} % |')
            assert neu * 100 <= alt * (110 if lod == 0 else 105), (stadt, lod, alt, neu)


def main():
    zusatz = lesen(ZEILEN / 'strohdach_fix10.glb')
    pilot = lesen(ZEILEN / 'strohdach_mensch_s1_v3i.glb')
    print('| Modell | Bisher nah | Fix 10 nah | Bisher fern | Fix 10 fern |')
    print('|---|---:|---:|---:|---:|')
    namen = set()
    zahlen = {}
    for name, pfad, modul in grundmodelle():
        alt = bestand(pfad, modul)
        g6 = name == 'mensch_s1_k_g6'
        nah, fern = [pruefen(*(pilot if g6 else zusatz), modul if g6 else name, modul, f) for f in (False, True)]
        assert fern < nah, name
        if not g6:
            namen.add(name)
        zahlen[name] = ((nah if g6 else alt, nah), (fern if g6 else alt, fern))
        print(f'| {name} | {zahlen[name][0][0]} | {nah} | {zahlen[name][1][0]} | {fern} |')
        if name.endswith('_knick'):
            gerade = zahlen[name.removesuffix('_knick')]
            assert nah < gerade[0][1] and fern < gerade[1][1], name
    assert len(zusatz[0]['nodes']) == 2 * len(namen)
    stadtvergleich(zahlen)


if __name__ == '__main__':
    main()
