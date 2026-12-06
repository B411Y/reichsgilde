"""Kleiner GLB-Leser (nur Python + numpy): Positionen je Netzknoten in Blender-Koordinaten (x, y = -z_gltf, z = y_gltf), Ankerknoten mit Ort.

    python glbmesh.py <datei.glb> [--hoehen]   (Hoechster/niedrigster Punkt je Netz)
Nur lesen; keine Knotenhierarchie ausser Verschiebung/Skalierung der Wurzelknoten (der Export wendet alles an).
"""
import json
import struct
import sys

sys.dont_write_bytecode = True
import numpy as np


def lesen(pfad):
    d = open(pfad, "rb").read()
    jl = struct.unpack_from("<I", d, 12)[0]
    j = json.loads(d[20:20 + jl])
    off = 20 + jl + 8
    binblock = d[off:]
    return j, binblock


def accessor(j, b, idx):
    a = j["accessors"][idx]
    bv = j["bufferViews"][a["bufferView"]]
    n = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
    dt = {5126: "<f4", 5123: "<u2", 5125: "<u4", 5121: "u1"}[a["componentType"]]
    st = bv.get("byteStride", 0)
    o = bv.get("byteOffset", 0) + a.get("byteOffset", 0)
    cnt = a["count"]
    if st and st != n * np.dtype(dt).itemsize:
        itm = np.dtype(dt).itemsize
        raw = np.frombuffer(b, dtype="u1", count=st * cnt, offset=o).reshape(cnt, st)
        return np.frombuffer(raw[:, :n * itm].tobytes(), dtype=dt).reshape(cnt, n)
    return np.frombuffer(b, dtype=dt, count=cnt * n, offset=o).reshape(cnt, n)


def welt(j, knoten):
    """Matrix 4x4 des Knotens (nur eigene TRS; Eltern werden in `alle_knoten` angewandt)."""
    m = np.eye(4)
    if "matrix" in knoten:
        return np.array(knoten["matrix"], dtype=float).reshape(4, 4).T
    t = knoten.get("translation", [0, 0, 0]); r = knoten.get("rotation", [0, 0, 0, 1]); s = knoten.get("scale", [1, 1, 1])
    x, y, z, w = r
    R = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                  [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                  [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
    m[:3, :3] = R * np.array(s)
    m[:3, 3] = t
    return m


def alle_knoten(j):
    """[(name, Weltmatrix, knoten)] mit angewandten Eltern."""
    kn = j["nodes"]
    eltern = {}
    for i, k in enumerate(kn):
        for c in k.get("children", []): eltern[c] = i
    out = []
    for i, k in enumerate(kn):
        m = welt(j, k)
        p = eltern.get(i)
        while p is not None:
            m = welt(j, kn[p]) @ m
            p = eltern.get(p)
        out.append((k.get("name", str(i)), m, k))
    return out


def netze(pfad):
    """{Knotenname: (N,3)-Array der Punkte in Blender-Koordinaten} aller Netzknoten."""
    j, b = lesen(pfad)
    res = {}
    for name, m, k in alle_knoten(j):
        if "mesh" not in k: continue
        pts = []
        for pr in j["meshes"][k["mesh"]]["primitives"]:
            pts.append(accessor(j, b, pr["attributes"]["POSITION"]).astype(float))
        p = np.vstack(pts)
        p4 = np.hstack([p, np.ones((len(p), 1))]) @ m.T
        g = p4[:, :3]
        res[name] = np.column_stack([g[:, 0], -g[:, 2], g[:, 1]])
    return res


def anker(pfad):
    """{Knotenname: Ort (Blender)} aller Knoten ohne Netz."""
    j, b = lesen(pfad)
    res = {}
    for name, m, k in alle_knoten(j):
        if "mesh" in k: continue
        g = m[:3, 3]
        res[name] = (float(g[0]), float(-g[2]), float(g[1]))
    return res


if __name__ == "__main__":
    for n, p in sorted(netze(sys.argv[1]).items()):
        print(f"{n:34s} z {p[:, 2].min():6.2f}..{p[:, 2].max():6.2f}  x {p[:, 0].min():6.2f}..{p[:, 0].max():6.2f}  y {p[:, 1].min():6.2f}..{p[:, 1].max():6.2f}  Punkte {len(p)}")
    for n, o in sorted(anker(sys.argv[1]).items()):
        print(f"ANKER {n:30s} {o[0]:7.2f} {o[1]:7.2f} {o[2]:7.2f}")
