"""W-3: Geleit am Karren. Python 3 mit numpy und Pillow, Aufruf mit neuem Zielordner.

Der Schnitt folgt dem Gewand der Passanten (Zone 1). Die gebundenen Netze verwenden
unverändert die Gelenkreihenfolge und die Ruhebindung der Vorlage. Das Spiel liest
nur die drei Mesh-Ressourcen, keine zweite Figur und keine eigenen Bewegungen.
"""
import json
from pathlib import Path
import struct
import sys

import numpy as np
from PIL import Image

FIGUREN = Path(__file__).resolve().parents[2] / "game/assets/modelle/figuren"
VOELKER = {"mensch": "", "elb": "_elb", "halbling": "_halbling", "zwerg": "_zwerg"}


def stoff(ziel, eisen):
    """Naht mit Leinenstichen bzw. versetzte, ineinandergreifende Eisenringe."""
    y, x = np.indices((128, 128))
    if eisen:
        licht = np.full(x.shape, 0.46)
        for reihe in range(-1, 9):
            u = (x - 8 * reihe + 8) % 16 - 8
            v = y - 16 * reihe
            r = np.hypot(u / 7.3, v / 10.8)
            licht = np.where(abs(r - 1) < 0.29, 0.78 - v * 0.022 - u * 0.02, licht)
            licht = np.where(abs(r - 0.93) < 0.1, 1.18 - v * 0.035, licht)
        farbe = (126, 138, 150)
    else:
        naht = np.minimum(x % 32, 32 - x % 32)
        licht = 0.65 + 0.42 * np.sin(np.pi * naht / 32) ** 0.5
        licht += 0.025 * ((x + y) % 2) + 0.025 * np.cos(x * 0.2 + y * 0.09)
        licht[(naht < 2) & (y % 12 < 7)] = 1.26
        farbe = (178, 126, 64)
    bild = np.clip(licht[:, :, None] * farbe, 0, 255).astype('uint8')
    Image.fromarray(bild).save(ziel)


class Vorlage:
    def __init__(self, datei):
        self.daten = datei.read_bytes()
        n = struct.unpack_from('<I', self.daten, 12)[0]
        self.g = json.loads(self.daten[20:20+n])
        self.start = n + 28

    def werte(self, i):
        a = self.g['accessors'][i]
        v = self.g['bufferViews'][a['bufferView']]
        typ = {5121: 'u1', 5123: '<u2', 5125: '<u4', 5126: '<f4'}[a['componentType']]
        breite = {'VEC3': 3, 'VEC4': 4, 'VEC2': 2, 'SCALAR': 1, 'MAT4': 16}[a['type']]
        assert 'byteStride' not in v
        offset = self.start + v.get('byteOffset', 0) + a.get('byteOffset', 0)
        return np.frombuffer(self.daten, typ, a['count'] * breite, offset).reshape(-1, breite)

    def netz(self, name):
        n = next(n for n in self.g['nodes'] if n['name'] == name)
        p = self.g['meshes'][n['mesh']]['primitives'][0]
        return {k: self.werte(v) for k, v in p['attributes'].items()}, self.werte(p['indices']).reshape(-1, 3)


def einheit(v):
    return v / np.maximum(1e-9, np.linalg.norm(v, axis=-1, keepdims=True))


def gewand(quelle, eisen):
    a, f = quelle.netz("Nah_cotte")
    f = f[(a['TEXCOORD_0'][f, 0] == 1).all(axis=1)]
    # Gleiche Lage an den Nähten immer gleich aufpolstern, auch bei geteilten Normalen.
    ort = a['POSITION']
    _, gruppe = np.unique(ort.round(5), axis=0, return_inverse=True)
    gruppe = gruppe.ravel()
    normal = np.zeros_like(ort)
    np.add.at(normal, gruppe, a['NORMAL'])
    richtung = einheit(normal[gruppe])
    dicke = 0.012 if eisen else 0.020
    # Den Ledergürtel frei lassen. Der dunkle Einfassstreifen endet am ursprünglichen Saum.
    guertel = np.median(ort[(a['TEXCOORD_0'][:, 0] == 0) & (ort[:, 1] < 1.2), 1])
    luft = np.clip(abs(ort[:, 1] - guertel) * 11, 0.19, 1.0)
    oben = ort + richtung * (luft[:, None] * dicke)
    kanten = {(int(i), int(j)) for tri in f for i, j in zip(tri, np.roll(tri, -1))}
    paar = {(gruppe[i], gruppe[j]) for i, j in kanten}
    rand = [(i, j) for i, j in sorted(kanten) if (gruppe[j], gruppe[i]) not in paar]
    n = len(ort)
    saum = [[i, i+n, j] for i, j in rand] + [[j, i+n, j+n] for i, j in rand]
    index = np.vstack((f, saum)).ravel()
    xyz = np.vstack((oben, ort - richtung * 0.002))[index]
    # Pro Dreieck die günstigste Projektion. Die Struktur folgt beim Gehen dem Stoff.
    p, q, r = xyz.reshape(-1, 3, 3).transpose(1, 0, 2)
    normal = einheit(np.cross(q-p, r-p))
    achse = np.repeat(abs(normal).argmax(axis=1), 3)
    x, y, z = xyz.T
    uv = np.column_stack((np.where(achse == 0, z, x), np.where(achse == 1, z, -y)))
    uv /= 0.19 if eisen else 0.235
    farbe = np.ones_like(xyz)
    farbe[len(f)*3:] = (0.32, 0.28, 0.25)
    return dict(POSITION=xyz, NORMAL=np.repeat(normal, 3, axis=0), TEXCOORD_0=uv, COLOR_0=farbe,
                JOINTS_0=a['JOINTS_0'][index % n], WEIGHTS_0=a['WEIGHTS_0'][index % n])


def spiess(quelle):
    # Die beiden Ringe des hölzernen Schafts liefern Griffachse und Länge jeder Handhaltung.
    a, _ = quelle.netz('Hellebarde')
    farbe = a['COLOR_0']
    holz = np.unique(a['POSITION'][farbe[:, 0] > farbe[:, 1]].round(5), axis=0)
    unten = holz[holz[:, 1] < holz[:, 1].mean()].mean(axis=0)
    oben = holz[holz[:, 1] > holz[:, 1].mean()].mean(axis=0)
    achse = einheit(oben - unten)
    u = einheit(np.cross(achse, [0., 0., 1.]))
    v = np.cross(achse, u)
    lang = np.linalg.norm(oben - unten)
    punkte, farben = [], []

    def profil(ringe, ton, seiten=10, flach=1.0):
        def punkt(i, ring):
            t = i * 2 * np.pi / seiten
            h, radius = ring
            return unten + achse * h + radius * (np.cos(t)*u + np.sin(t)*v*flach)
        for a1, a2 in zip(ringe, ringe[1:]):
            for i in range(seiten):
                p, q = punkt(i, a1), punkt(i+1, a1)
                r, s = punkt(i+1, a2), punkt(i, a2)
                for tri in [(p, q, r), (p, r, s)]:
                    if np.linalg.norm(np.cross(tri[1]-tri[0], tri[2]-tri[0])) < 1e-9:
                        continue
                    punkte.extend(tri)
                    farben.extend([np.array(ton) * (1 if i % 2 else 0.84)] * 3)

    profil([(0.06, .016), (lang, .018)], (.29, .125, .037))
    profil([(0.02, 0), (.04, .019), (.13, .021)], (.14, .15, .16))
    profil([(lang-.18, .020), (lang-.14, .022), (lang-.03, .020)], (.18, .052, .023))
    for h in (lang-.16, lang-.055):
        profil([(h, .023), (h+.013, .023)], (.61, .35, .10))
    profil([(lang-.04, .023), (lang+.055, .017)], (.21, .24, .26))
    profil([(lang+.035, .012), (lang+.104, .061), (lang+.17, .044), (lang+.36, 0)],
           (.65, .71, .76), 4, .26)
    xyz = np.array(punkte)
    p, q, r = xyz.reshape(-1, 3, 3).transpose(1, 0, 2)
    assert len(p) <= 1500
    return dict(POSITION=xyz, NORMAL=np.repeat(einheit(np.cross(q-p, r-p)), 3, axis=0),
                COLOR_0=farben, JOINTS_0=np.tile(a['JOINTS_0'][0], (len(xyz), 1)),
                WEIGHTS_0=np.tile([1, 0, 0, 0], (len(xyz), 1)))

def bauen(quelle, ziel):
    """glTF mit exakt der Bindung der zugehörigen Cotte, ohne Clips."""
    daten = bytearray()
    g = dict(asset=dict(version="2.0"), scene=0, scenes=[dict(nodes=[0])],
             nodes=[], meshes=[], materials=[], accessors=[], bufferViews=[],
             images=[dict(uri='steppung.png'), dict(uri='ringe.png')],
             textures=[dict(source=0), dict(source=1)])

    def eintragen(array, knochen=False):
        a = np.array(array, dtype='u1' if knochen else '<f4')
        b = a.shape[1]
        assert np.isfinite(a).all()
        teile = dict(bufferView=len(g['bufferViews']), componentType=5121 if knochen else 5126,
                     count=len(a), type='MAT4' if b == 16 else f'VEC{b}')
        if b == 3:
            teile.update(min=a.min(axis=0).tolist(), max=a.max(axis=0).tolist())
        g['accessors'].append(teile)
        g['bufferViews'].append(dict(buffer=0, byteLength=a.nbytes, byteOffset=len(daten)))
        daten.extend(a.tobytes())
        return len(g['accessors']) - 1

    haut = quelle.g['skins'][0]
    bindung = eintragen(quelle.werte(haut['inverseBindMatrices']))
    neu = {nr: i+1 for i, nr in enumerate(haut['joints'])}
    g['skins'] = [dict(joints=list(neu.values()), inverseBindMatrices=bindung)]
    g['nodes'].append(dict(name='Geleit', children=[1]))
    for nr in haut['joints']:
        knochen = quelle.g['nodes'][nr].copy()
        if 'children' in knochen:
            knochen['children'] = [neu[c] for c in knochen['children']]
        g['nodes'].append(knochen)

    for i, (name, netz) in enumerate([('Gambeson', gewand(quelle, False)),
                                      ('Kettenhemd', gewand(quelle, True)), ('Spiess', spiess(quelle))]):
        assert np.allclose(netz['WEIGHTS_0'].sum(axis=1), 1, atol=0.001)
        assert np.max(netz['JOINTS_0']) < len(neu)
        stoffwerte = dict(roughnessFactor=0.91 if i == 0 else 0.63, metallicFactor=0.22 if i == 1 else 0)
        if i < 2:
            stoffwerte['baseColorTexture'] = dict(index=i)
        g['materials'].append(dict(name=name, doubleSided=True, pbrMetallicRoughness=stoffwerte))
        attr = {k: eintragen(v, k == 'JOINTS_0') for k, v in netz.items()}
        g['meshes'].append(dict(name=name, primitives=[dict(attributes=attr, material=i)]))
        g['nodes'][0]['children'].append(len(g['nodes']))
        g['nodes'].append(dict(name=name, skin=0, mesh=i))
        print(ziel.name, name, len(netz['POSITION']) // 3, 'Dreiecke')
    g['buffers'] = [dict(byteLength=len(daten))]
    kopf = json.dumps(g, separators=(',', ':')).encode()
    kopf += b' ' * (-len(kopf) % 4)
    with ziel.open('xb') as f:
        f.write(struct.pack('<4sIII4s', b'glTF', 2, 28+len(kopf)+len(daten), len(kopf), b'JSON'))
        f.write(kopf)
        f.write(struct.pack('<I4s', len(daten), b'BIN\0'))
        f.write(daten)


if __name__ == '__main__':
    ziel = Path(sys.argv[1])
    ziel.mkdir()
    stoff(ziel / 'steppung.png', False)
    stoff(ziel / 'ringe.png', True)
    for volk, endung in VOELKER.items():
        bauen(Vorlage(FIGUREN / f'probe/passant_probe{endung}.glb'), ziel / f'{volk}.glb')
