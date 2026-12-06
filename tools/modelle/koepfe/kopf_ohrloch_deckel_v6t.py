"""Kopfnetz v6t: Loch an der Ohrfassung mit einem Deckel schliessen.

Das Netz `<kopf>_Kopf` hat je Seite eine Randschleife (58 Kanten) an der Ohrfassung. Unter der
Laeppchenspitze ragt das Loch ueber den Ohrrand hinaus; man sieht ins dunkle Kopfinnere.

Loesung: je Schleife ein Deckel aus Dreiecksfaecher um den Schwerpunkt. Die Deckelpunkte sind
Kopien der Randpunkte (gleiche Lage, also kein Spalt) mit eigener Normale (Mittel der Rand-
normalen, zeigt nach aussen) und einem einzigen UV-Punkt: der UV-Ring der Ohrfassung hat in der
Mitte kein Bild, deshalb sitzt der Deckel auf einem Punkt des Rings (Hautfarbe, keine Naht).
Alle Formschluessel (Position und Normale) werden fuer die neuen Punkte mitgefuehrt: Kopie der
Randdeltas, Schwerpunkt = Mittel der Randdeltas.

Aufruf: blender -b --python kopf_ohrloch_deckel_v6t.py -- <quelle.glb> <ziel.glb> [nachweis.json]
(Blender nur wegen numpy; Ziel darf nicht existieren.)
"""
import sys, os, json, struct
from collections import Counter, defaultdict
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import ohr_normal_laeppchen_v6s as o


def schleifen(pos, idx):
    """Randschleifen nach Lage (Positionen gerundet zusammengefasst). Gibt Listen von Eckpunktnummern zurueck."""
    q = np.round(pos * 1e4).astype(int); ids = {}
    vid = np.array([ids.setdefault(tuple(r), len(ids)) for r in q])
    c = Counter()
    for t in idx:
        t = vid[t]
        for a, b in ((0, 1), (1, 2), (2, 0)): c[tuple(sorted((t[a], t[b])))] += 1
    adj = defaultdict(list)
    for (a, b), n in c.items():
        if n == 1: adj[a].append(b); adj[b].append(a)
    inv_v = defaultdict(list)
    for i, v in enumerate(vid): inv_v[v].append(i)
    gesehen, out = set(), []
    for s in sorted(adj):
        if s in gesehen: continue
        l = [s]; gesehen.add(s); cur = s
        while True:
            nx = [n for n in adj[cur] if n not in gesehen]
            if not nx: break
            cur = nx[0]; gesehen.add(cur); l.append(cur)
        out.append([inv_v[v][0] for v in l])
    return out


def dicht(j, b, i):
    """Wie o.accessor, aber auch fuer Sparse-Accessoren (Orks): voll ausgeschrieben."""
    a = j["accessors"][i]
    if "sparse" not in a and "bufferView" in a: return o.accessor(j, b, i)
    if "sparse" not in a: return np.zeros((a["count"], {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]), np.float32)  # ohne Daten = alles 0
    n = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]; out = np.zeros((a["count"], n), np.float32)
    sp = a["sparse"]; ix = np.frombuffer(o.bv_bytes(j, b, sp["indices"]["bufferView"]), NPI[sp["indices"]["componentType"]], sp["count"])
    out[ix] = np.frombuffer(o.bv_bytes(j, b, sp["values"]["bufferView"]), np.float32, sp["count"] * n).reshape(-1, n)
    return out


NPI = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32}


def bild_lesen(raw):
    """PNG selbst, JPEG ueber Blender; Rueckgabe H x W x 3 (oben zuerst)."""
    if raw[:4] == b"\x89PNG": return o.png_lesen(raw)[..., :3]
    import bpy, tempfile
    with tempfile.NamedTemporaryFile(suffix=".jpg", delete=False) as f: f.write(raw); pf = f.name
    im = bpy.data.images.load(pf); w, h = im.size
    a = np.array(im.pixels[:], np.float32).reshape(h, w, 4)[::-1, :, :3] * 255
    os.unlink(pf); return a


def main(q, z, nw=None):
    j, b = o.glb_lesen(q)
    mesh = next(m for m in j["meshes"] if m["name"].endswith("_Kopf")); pr = mesh["primitives"][0]
    at = pr["attributes"]
    pos = o.accessor(j, b, at["POSITION"]); nor = o.accessor(j, b, at["NORMAL"]); uv = o.accessor(j, b, at["TEXCOORD_0"])
    tan = o.accessor(j, b, at["TANGENT"]); col = o.accessor(j, b, at["COLOR_0"])
    idx = o.accessor(j, b, pr["indices"])[:, 0].astype(int).reshape(-1, 3)
    n0 = len(pos)
    tp = [dicht(j, b, t["POSITION"]) for t in pr["targets"]]
    tn = [dicht(j, b, t["NORMAL"]) for t in pr["targets"]]
    # Albedo zur Farbwahl
    mat = j["materials"][pr["material"]]
    alb = j["images"][j["textures"][mat["pbrMetallicRoughness"]["baseColorTexture"]["index"]]["source"]]
    bild = bild_lesen(bytes(o.bv_bytes(j, b, alb["bufferView"]))).astype(float); H, W = bild.shape[:2]

    loops = [l for l in schleifen(pos, idx) if len(l) == 58]
    assert len(loops) == 2, len(loops)
    np_, nn, nu, nt, nc = [], [], [], [], []
    ntp = [[] for _ in tp]; ntn = [[] for _ in tn]; ntri = []; bericht = []
    for l in loops:
        P = pos[l]; Nm = nor[l].mean(0); Nm /= np.linalg.norm(Nm)
        # UV-Punkt: Randpunkt, dessen Texelfarbe der mittleren Randfarbe am naechsten liegt
        farben = np.array([bild[min(H - 1, int(uv[i][1] * H)), min(W - 1, int(uv[i][0] * W))] for i in l])
        k = int(np.argmin(np.abs(farben - np.median(farben, 0)).sum(1))); uvp = uv[l[k]]
        # Lage des Deckels: Schwerpunkt der Schleife
        c = P.mean(0)
        base = n0 + len(np_)
        m = len(l)
        # Deckelpunkte: m Kopien plus Schwerpunkt
        for i in l:
            np_.append(pos[i]); nn.append(Nm); nu.append(uvp); nc.append(col[i])
            tg = tan[i].copy(); tg[:3] = tan[l].mean(0)[:3]; tg[:3] /= np.linalg.norm(tg[:3]); nt.append(tg)
        np_.append(c); nn.append(Nm); nu.append(uvp); nc.append(col[l[0]]); nt.append(nt[-1])
        for s in range(len(tp)):
            for i in l: ntp[s].append(tp[s][i]); ntn[s].append(tn[s][l].mean(0))
            ntp[s].append(tp[s][l].mean(0)); ntn[s].append(tn[s][l].mean(0))
        # Faecher mit Windung nach aussen (Normale des Dreiecks gegen Mittelnormale)
        for a in range(m):
            p0, p1 = P[a], P[(a + 1) % m]
            gn = np.cross(p0 - c, p1 - c)
            ntri.append((base + m, base + a, base + (a + 1) % m) if gn @ Nm > 0 else (base + m, base + (a + 1) % m, base + a))
        gns = [np.cross(P[a] - c, P[(a + 1) % m] - c) @ Nm for a in range(m)]
        bericht.append({"randpunkte": m, "deckeldreiecke": m, "schwerpunkt": [round(float(x), 4) for x in c],
                        "mittelnormale": [round(float(x), 3) for x in Nm], "uv": [round(float(x), 3) for x in uvp],
                        "faecher_gleiche_richtung": int(sum(1 for g in gns if g > 0)), "von": m})
    add = len(np_)
    assert n0 + add < 65536
    def cat(a, extra, dt): return np.concatenate([a, np.array(extra, dt)]).astype(dt)
    neu = {}
    def setze(acc, arr):
        a = j["accessors"][acc]; a["count"] = len(arr)
        if "sparse" in a or "bufferView" not in a:  # Sparse oder leer -> voll ausgeschrieben, neuer BufferView
            a.pop("sparse", None); j["bufferViews"].append({"buffer": 0, "byteOffset": 0, "byteLength": 0}); a["bufferView"] = len(j["bufferViews"]) - 1
        neu[a["bufferView"]] = np.ascontiguousarray(arr).tobytes()
    setze(at["POSITION"], cat(pos, np_, np.float32)); setze(at["NORMAL"], cat(nor, nn, np.float32))
    setze(at["TEXCOORD_0"], cat(uv, nu, np.float32)); setze(at["TANGENT"], cat(tan, nt, np.float32))
    setze(at["COLOR_0"], cat(col, nc, col.dtype))
    for s, t in enumerate(pr["targets"]):
        setze(t["POSITION"], cat(tp[s], ntp[s], np.float32)); setze(t["NORMAL"], cat(tn[s], ntn[s], np.float32))
    alle = np.concatenate([idx, np.array(ntri, int)]).astype(np.uint16).reshape(-1)
    ai = j["accessors"][pr["indices"]]; ai["count"] = len(alle); neu[ai["bufferView"]] = alle.tobytes()
    # Positions-Grenzen nachfuehren
    pa = j["accessors"][at["POSITION"]]; allp = cat(pos, np_, np.float32)
    pa["min"] = [float(x) for x in allp.min(0)]; pa["max"] = [float(x) for x in allp.max(0)]
    for t in pr["targets"]:
        a = j["accessors"][t["POSITION"]]
        # Grenzen bleiben gueltig: Deckeldeltas liegen im Bereich der Randdeltas
    bvs = j["bufferViews"]; teile, off, nb = [], 0, []
    for i, v in enumerate(bvs):
        dat = neu.get(i, o.bv_bytes(j, b, i)); pad = (-off) % 4
        if pad: teile.append(b"\0" * pad); off += pad
        e = {k: v[k] for k in v if k not in ("byteOffset", "byteLength")}; e["byteOffset"], e["byteLength"] = off, len(dat)
        nb.append(e); teile.append(dat); off += len(dat)
    j["bufferViews"] = nb; binneu = b"".join(teile); binneu += b"\0" * ((-len(binneu)) % 4); j["buffers"] = [{"byteLength": len(binneu)}]
    js = json.dumps(j, separators=(",", ":")).encode("utf-8"); js += b" " * ((-len(js)) % 4)
    with open(z, "xb") as f:
        f.write(struct.pack("<4sII", b"glTF", 2, 28 + len(js) + len(binneu))); f.write(struct.pack("<I4s", len(js), b"JSON") + js)
        f.write(struct.pack("<I4s", len(binneu), b"BIN\0") + binneu)
    # Gegenprobe: neu gelesen, Randschleifen
    j2, b2 = o.glb_lesen(z); pr2 = next(m for m in j2["meshes"] if m["name"].endswith("_Kopf"))["primitives"][0]
    p2 = o.accessor(j2, b2, pr2["attributes"]["POSITION"]); i2 = o.accessor(j2, b2, pr2["indices"])[:, 0].astype(int).reshape(-1, 3)
    rest = sorted(len(l) for l in schleifen(p2, i2))
    res = {"quelle": os.path.basename(q), "punkte_vorher": n0, "punkte_nachher": len(p2), "dreiecke_neu": len(ntri),
           "deckel": bericht, "randschleifen_vorher": sorted(len(l) for l in schleifen(pos, idx)), "randschleifen_nachher": rest}
    if nw: json.dump(res, open(nw, "x"), indent=1)
    print(json.dumps(res))


if __name__ == "__main__":
    main(*(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:])[:3])
