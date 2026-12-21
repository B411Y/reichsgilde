"""GLB lesen, Bilder darin austauschen und einzelne Zugriffe (Lage, Normalen, Gewichte) zurückschreiben, ohne Blender.

Zweck: Texturkorrekturen an Köpfen, bei denen Netz, Formschlüssel, UVs und Gelenke
bitgleich bleiben müssen. Es werden nur die Bytes einzelner eingebetteter Bilder ersetzt;
alle anderen Pufferbereiche werden unverändert kopiert (pruefe_gleich() weist das nach).
"""
import json
import struct

import numpy as np

_TYP = {5120: np.int8, 5121: np.uint8, 5122: np.int16, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
_ANZ = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}


class Glb:
    def __init__(self, pfad):
        b = open(pfad, 'rb').read()
        assert b[:4] == b'glTF'
        jl = struct.unpack('<I', b[12:16])[0]
        self.j = json.loads(b[20:20 + jl])
        o = 20 + jl
        bl = struct.unpack('<I', b[o:o + 4])[0]
        self.bin = b[o + 8:o + 8 + bl]

    def sicht(self, i):
        v = self.j['bufferViews'][i]
        o = v.get('byteOffset', 0)
        return bytes(self.bin[o:o + v['byteLength']])

    def zugriff(self, i):
        a = self.j['accessors'][i]
        v = self.j['bufferViews'][a['bufferView']]
        n = _ANZ[a['type']]
        t = np.dtype(_TYP[a['componentType']])
        o = v.get('byteOffset', 0) + a.get('byteOffset', 0)
        schritt = v.get('byteStride', 0)
        if schritt and schritt != t.itemsize * n:
            roh = np.frombuffer(self.bin, np.uint8, schritt * a['count'], o).reshape(a['count'], schritt)
            return roh[:, :t.itemsize * n].copy().view(t).reshape(a['count'], n)
        return np.frombuffer(self.bin, t, a['count'] * n, o).reshape(a['count'], n)

    def zugriff_schreiben(self, i, werte):
        """Schreibt Werte in einen Zugriff zurück (gleiche Anzahl und Art) und führt min/max nach."""
        a = self.j['accessors'][i]
        v = self.j['bufferViews'][a['bufferView']]
        n = _ANZ[a['type']]
        t = np.dtype(_TYP[a['componentType']])
        werte = np.ascontiguousarray(np.asarray(werte).reshape(a['count'], n).astype(t))
        o = v.get('byteOffset', 0) + a.get('byteOffset', 0)
        schritt = v.get('byteStride', 0)
        if not isinstance(self.bin, bytearray):
            self.bin = bytearray(self.bin)
        if schritt and schritt != t.itemsize * n:
            for z in range(a['count']):
                self.bin[o + z * schritt:o + z * schritt + t.itemsize * n] = werte[z].tobytes()
        else:
            self.bin[o:o + werte.nbytes] = werte.tobytes()
        if 'min' in a:
            a['min'] = [float(x) for x in werte.min(0)]
            a['max'] = [float(x) for x in werte.max(0)]

    def zugriff_neu(self, i, werte):
        """Legt die Werte eines Zugriffs neu ans Ende des Puffers (andere Anzahl möglich); die alte Stelle bleibt ungenutzt liegen."""
        a = self.j['accessors'][i]
        n = _ANZ[a['type']]
        t = np.dtype(_TYP[a['componentType']])
        werte = np.ascontiguousarray(np.asarray(werte).reshape(-1, n).astype(t))
        if not isinstance(self.bin, bytearray):
            self.bin = bytearray(self.bin)
        while len(self.bin) % 4:
            self.bin.append(0)
        alt = self.j['bufferViews'][a['bufferView']]
        sicht = {'buffer': 0, 'byteOffset': len(self.bin), 'byteLength': werte.nbytes}
        if 'target' in alt:
            sicht['target'] = alt['target']
        self.bin += werte.tobytes()
        self.j['bufferViews'].append(sicht)
        a['bufferView'] = len(self.j['bufferViews']) - 1
        a.pop('byteOffset', None)
        a['count'] = len(werte)
        if 'min' in a:
            a['min'] = [float(x) for x in werte.min(0)]
            a['max'] = [float(x) for x in werte.max(0)]

    def bild_index(self, teil):
        """Index des ersten Bildes, dessen Name teil enthält."""
        for i, im in enumerate(self.j['images']):
            if teil in im.get('name', ''):
                return i
        raise KeyError(teil)

    def bild_bytes(self, i):
        return self.sicht(self.j['images'][i]['bufferView'])

    def netz(self, name_ende, material_teil=None):
        """Ecken (Weltlage ohne Formschlüssel), UV und Dreiecke der Flächen eines Netzes mit dem Material."""
        mats = self.j['materials']
        for ni, n in enumerate(self.j['nodes']):
            if 'mesh' not in n:
                continue
            m = self.j['meshes'][n['mesh']]
            if not m['name'].endswith(name_ende):
                continue
            for p in m['primitives']:
                if material_teil and material_teil not in mats[p['material']]['name']:
                    continue
                pos = self.zugriff(p['attributes']['POSITION']).astype(np.float64)
                uv = self.zugriff(p['attributes']['TEXCOORD_0']).astype(np.float64)
                nor = self.zugriff(p['attributes']['NORMAL']).astype(np.float64)
                idx = self.zugriff(p['indices']).reshape(-1, 3).astype(np.int64)
                if 'scale' in n:
                    pos = pos * np.array(n['scale'])
                if 'rotation' in n:
                    x, y, z, w = n['rotation']
                    R = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                                  [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                                  [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
                    pos = pos @ R.T
                    nor = nor @ R.T
                if 'translation' in n:
                    pos = pos + np.array(n['translation'])
                return pos, uv, nor, idx
        raise KeyError(name_ende)

    def schreiben(self, pfad, ersatz):
        """ersatz: {Bildindex: (bytes, mimeType)}. Alle anderen Pufferbereiche bleiben bitgleich."""
        j = json.loads(json.dumps(self.j))
        neu = bytearray()
        je_sicht = {j['images'][i]['bufferView']: i for i in ersatz}
        for vi, v in enumerate(j['bufferViews']):
            daten = ersatz[je_sicht[vi]][0] if vi in je_sicht else self.sicht(vi)
            while len(neu) % 4:
                neu.append(0)
            v['byteOffset'] = len(neu)
            v['byteLength'] = len(daten)
            neu += daten
        for i, (_, mime) in ersatz.items():
            j['images'][i]['mimeType'] = mime
        while len(neu) % 4:
            neu.append(0)
        j['buffers'][0]['byteLength'] = len(neu)
        js = json.dumps(j, separators=(',', ':'), ensure_ascii=False).encode('utf-8')
        while len(js) % 4:
            js += b' '
        gesamt = 12 + 8 + len(js) + 8 + len(neu)
        with open(pfad, 'wb') as f:
            f.write(b'glTF' + struct.pack('<II', 2, gesamt))
            f.write(struct.pack('<I', len(js)) + b'JSON' + js)
            f.write(struct.pack('<I', len(neu)) + b'BIN\x00' + bytes(neu))


def pruefe_gleich(alt, neu):
    """Vergleicht zwei GLB: alles außer Bildbytes und Pufferlagen muss gleich sein. Gibt die Liste der geänderten Bilder zurück."""
    a, b = Glb(alt), Glb(neu)
    ja, jb = json.loads(json.dumps(a.j)), json.loads(json.dumps(b.j))
    bildsichten = {im['bufferView'] for im in ja['images']}
    assert len(ja['bufferViews']) == len(jb['bufferViews'])
    geaendert = []
    for vi in range(len(ja['bufferViews'])):
        if a.sicht(vi) != b.sicht(vi):
            assert vi in bildsichten, f'Pufferbereich {vi} ist kein Bild und wurde verändert'
            geaendert.append([im['name'] for im in ja['images'] if im['bufferView'] == vi][0])
    for j in (ja, jb):
        for v in j['bufferViews']:
            v.pop('byteOffset', None)
            if j['bufferViews'].index(v) in bildsichten:
                v.pop('byteLength', None)
        j['buffers'][0].pop('byteLength', None)
    assert ja == jb, 'JSON-Teil weicht ab (außer Pufferlagen)'
    return geaendert
