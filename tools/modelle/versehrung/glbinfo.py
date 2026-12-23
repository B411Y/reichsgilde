"""Messhilfe (nur lesen): Gelenke, Netze und Querschnitte am Unterschenkel bzw. Kopf in der Ruhelage.
python -I glbinfo.py <glb> [gelenk] [teilfilter]
"""
import sys, struct, json
import numpy as np

class Glb:
    def __init__(self, pfad):
        raw = open(pfad, 'rb').read()
        n = struct.unpack_from('<I', raw, 12)[0]
        self.j = json.loads(raw[20:20 + n])
        self.b = bytearray(raw[28 + n:])
        self.skin = self.j.get('skins', [{'joints': []}])[0]
        self.names = [self.j['nodes'][i]['name'] for i in self.skin['joints']]

    def arr(self, i):
        a = self.j['accessors'][i]
        typ = {5120: 'i1', 5121: 'u1', 5123: '<u2', 5125: '<u4', 5126: '<f4'}[a['componentType']]
        dim = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}[a['type']]
        def lese(angabe, t, n):
            v = self.j['bufferViews'][angabe['bufferView']]
            return np.frombuffer(self.b, t, n, v.get('byteOffset', 0) + angabe.get('byteOffset', 0)).copy()
        x = lese(a, typ, a['count'] * dim).reshape(-1, dim) if 'bufferView' in a else np.zeros((a['count'], dim), typ)
        if 'sparse' in a:
            s = a['sparse']; idx = s['indices']
            ids = lese(idx, {5121: 'u1', 5123: '<u2', 5125: '<u4'}[idx['componentType']], s['count'])
            x[ids] = lese(s['values'], typ, s['count'] * dim).reshape(-1, dim)
        return x

    def inv_bind(self):
        return self.arr(self.skin['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1)

    def teile(self):
        for n in self.j['nodes']:
            if 'mesh' in n:
                for p in self.j['meshes'][n['mesh']]['primitives']:
                    yield n['name'], n.get('skin'), p


def main():
    g = Glb(sys.argv[1])
    gelenk = sys.argv[2] if len(sys.argv) > 2 else None
    filt = sys.argv[3] if len(sys.argv) > 3 else ''
    print('Gelenke', len(g.names), g.names)
    if not gelenk:
        for name, skin, p in g.teile():
            print('Teil', name, 'skin', skin, 'verts', g.arr(p['attributes']['POSITION']).shape[0])
        return
    j = g.names.index(gelenk)
    ib = g.inv_bind()
    welt = np.linalg.inv(ib[j])  # Ruhelage des Gelenks im Modellraum
    print('Gelenk', gelenk, 'Ursprung', welt[:3, 3].round(4), 'Y-Achse', (welt[:3, 1] / np.linalg.norm(welt[:3, 1])).round(3))
    for name, skin, p in g.teile():
        if filt and filt not in name:
            continue
        at = p['attributes']
        if 'JOINTS_0' not in at:
            continue
        x = g.arr(at['POSITION']).astype(float)
        jo = g.arr(at['JOINTS_0']); we = g.arr(at['WEIGHTS_0']).astype(float)
        if we.dtype != float or we.max() > 1.5:
            we = we / 255.0
        w = (we * (jo == j)).sum(1)
        sel = w > 0.5
        if sel.sum() < 10:
            continue
        lokal = (ib[j] @ np.c_[x[sel], np.ones(sel.sum())].T).T[:, :3]
        print(f'Teil {name}: {sel.sum()} Punkte, lokal y {lokal[:,1].min():.4f}..{lokal[:,1].max():.4f}')
        for t in np.linspace(0.15, 0.85, 8):
            y = lokal[:, 1].min() + t * (lokal[:, 1].max() - lokal[:, 1].min())
            ring = lokal[np.abs(lokal[:, 1] - y) < 0.006]
            if len(ring) < 4:
                continue
            print(f'  y={y:.4f} n={len(ring)} x {ring[:,0].min():.4f}..{ring[:,0].max():.4f} z {ring[:,2].min():.4f}..{ring[:,2].max():.4f}')

main()
