"""Ohr- und Kopfnetz v6t: verdrehte Punktnormalen an der Laeppchenspitze neu rechnen.

Am Laeppchen (Ohrnetze) und an der Ohrfassung (Kopfnetz) haben einzelne Punkte eine Normale, die
gegen die Flaechennormale zeigt (Skalarprodukt unter SCHWELLE). Im Spiel ist das dunkle, unbeleuchtete Haut.
Die Normale wird aus den guten Nachbarpunkten (Kantennachbarn nach Lage, Naht-Zwillinge zaehlen als ein Punkt)
gemittelt; Zwillinge an UV-Naehten bekommen dieselbe Normale. Gilt auch fuer alle Formschluessel:
Zielnormale = Mittel der Nachbarn in der verformten Lage, gespeichert als Delta. Tangenten werden gegen die neue
Normale rechtwinklig gemacht (Vorzeichen w bleibt). Verkehrt gewundene kleine Dreiecke werden umgedreht.

Aufruf: blender -b --python ohr_normalen_v6t.py -- <quelle.glb> <ziel.glb> [nachweis.json]
"""
import sys, os, json, struct
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import ohr_normal_laeppchen_v6s as o
from kopf_ohrloch_deckel_v6t import dicht

R = 0.16        # Umkreis um die Laeppchenspitze (Netzeinheiten)
R_KOPF = 0.16   # Umkreis um die Ohrfassung (Kopfnetz): Abstand zum naechsten Ohrpunkt
FLIP_MAX = 5e-4   # nur kleine Dreiecke (Netzeinheiten^2) werden umgedreht
SCHWELLE = 0.7  # Normale gegen Flaechennormale darunter gilt als abweichend


def norm(a): return a / (np.linalg.norm(a, axis=-1, keepdims=True) + 1e-20)


def flaechen(pos, idx):
    c = np.cross(pos[idx[:, 1]] - pos[idx[:, 0]], pos[idx[:, 2]] - pos[idx[:, 0]]); return c


def bearbeiten(j, b, pr, zone, neu, name, bericht):
    at = pr["attributes"]
    pos = o.accessor(j, b, at["POSITION"]).astype(np.float64); nor = o.accessor(j, b, at["NORMAL"]).astype(np.float64)
    tan = o.accessor(j, b, at["TANGENT"]).astype(np.float64)
    idx = o.accessor(j, b, pr["indices"])[:, 0].astype(int).reshape(-1, 3)
    tp = [dicht(j, b, t["POSITION"]).astype(np.float64) for t in pr["targets"]]
    tn = [dicht(j, b, t["NORMAL"]).astype(np.float64) for t in pr["targets"]]
    q = np.round(pos * 1e4).astype(int); gid = {}; g = np.array([gid.setdefault(tuple(r), len(gid)) for r in q])
    gruppen = {}
    for v, k in enumerate(g): gruppen.setdefault(int(k), []).append(v)
    # Flaechennormale je Lagepunkt (Summe der Dreiecke aller Zwillinge)
    fl = flaechen(pos, idx); acc = np.zeros((len(gid), 3))
    for t, c in zip(idx, fl):
        for v in t: acc[g[v]] += c
    an = norm(acc)
    # abweichende Lagepunkte in der Zone
    gn = np.zeros((len(gid), 3))
    for v in range(len(pos)): gn[g[v]] += nor[v]
    gn = norm(gn)
    d = (an * gn).sum(1)
    schlecht = {int(k) for k in range(len(gid)) if d[k] < SCHWELLE and zone[gruppen[k][0]]}
    if not schlecht: bericht[name] = {"abweichend": 0}; return
    nb = {k: set() for k in range(len(gid))}
    for t in idx:
        for a in range(3):
            x, y = int(g[t[a]]), int(g[t[(a + 1) % 3]])
            if x != y: nb[x].add(y); nb[y].add(x)
    gut = [k for k in range(len(gid)) if k not in schlecht]
    gutset = set(gut)
    # Iteration: Nachbarmittel aus guten (zuerst), dann aus bereits korrigierten
    neuN = gn.copy(); fertig = set(gutset); rest = set(schlecht)
    for _ in range(10):
        fort = False
        for k in sorted(rest):
            ns = [n for n in nb[k] if n in fertig]
            if ns:
                neuN[k] = norm(sum(gn[n] if n in gutset else neuN[n] for n in ns)); fertig.add(k); fort = True
        rest -= fertig
        if not rest or not fort: break
    # Dazu: Normale mit Flaechennormale mischen, nie gegen die Flaeche
    for k in schlecht:
        if (neuN[k] * an[k]).sum() < 0: neuN[k] = an[k]
    # Normalen schreiben (Zwillinge gleich), Tangenten rechtwinklig
    nor2 = nor.copy(); tan2 = tan.copy(); geaendert = []
    for k in schlecht:
        for v in gruppen[k]:
            nor2[v] = neuN[k]
            t = tan[v, :3] - neuN[k] * (tan[v, :3] @ neuN[k]); tan2[v, :3] = norm(t)
        geaendert.append(gruppen[k][0])
    # Formschluessel: Zielnormale = Nachbarmittel in verformter Lage
    tn2 = []
    for s in range(len(tn)):
        tgt = nor + tn[s]; gt = np.zeros((len(gid), 3))
        for v in range(len(pos)): gt[g[v]] += tgt[v]
        gt = norm(gt); nt = gt.copy()
        for k in sorted(schlecht, key=lambda x: x):
            ns = [n for n in nb[k] if n in gutset]
            if not ns: ns = [n for n in nb[k]]
            nt[k] = norm(sum(gt[n] for n in ns))
        dl = tn[s].copy()
        for k in schlecht:
            for v in gruppen[k]: dl[v] = nt[k] - neuN[k]
        tn2.append(dl)
    # verkehrt gewundene Dreiecke in der Zone umdrehen (Flaechennormale gegen die Punktnormalen; doppelseitiges
    # Material zeigt sonst die Rueckseite mit umgedrehter Normale = dunkel)
    idx2 = idx.copy(); gedreht = 0
    for ti, t in enumerate(idx):
        if not all(zone[v] for v in t): continue
        c = fl[ti]; m = nor2[t].mean(0)
        if np.linalg.norm(c) / 2 < FLIP_MAX and c @ m < 0:
            idx2[ti] = [t[0], t[2], t[1]]; gedreht += 1
    neu[j["accessors"][at["NORMAL"]]["bufferView"]] = nor2.astype(np.float32).tobytes()
    neu[j["accessors"][at["TANGENT"]]["bufferView"]] = tan2.astype(np.float32).tobytes()
    for s, t in enumerate(pr["targets"]):
        a = j["accessors"][t["NORMAL"]]
        if "sparse" in a or "bufferView" not in a:
            a.pop("sparse", None); j["bufferViews"].append({"buffer": 0, "byteOffset": 0, "byteLength": 0}); a["bufferView"] = len(j["bufferViews"]) - 1
        neu[a["bufferView"]] = tn2[s].astype(np.float32).tobytes()
    ai = j["accessors"][pr["indices"]]; neu[ai["bufferView"]] = idx2.astype(np.uint16).reshape(-1).tobytes()
    bericht[name] = {"abweichend": len(schlecht), "punkte": sorted(geaendert), "dreiecke_gedreht": gedreht}


def main(q, z, nw=None):
    j, b = o.glb_lesen(q); neu = {}; bericht = {}
    ohren = [m for m in j["meshes"] if m["name"].endswith(("ohr_L", "ohr_R", "Ohr_L", "Ohr_R"))]
    kopf = next(m for m in j["meshes"] if m["name"].endswith("_Kopf"))
    ohrpos = []
    for m in ohren:
        pr = m["primitives"][0]; pos = o.accessor(j, b, pr["attributes"]["POSITION"]); tip = pos[np.argmin(pos[:, 1])]
        zone = np.linalg.norm(pos - tip, axis=1) < R
        bearbeiten(j, b, pr, zone, neu, m["name"], bericht); ohrpos.append(pos)
    kp = kopf["primitives"][0]; kpos = o.accessor(j, b, kp["attributes"]["POSITION"])
    alle = np.concatenate(ohrpos); zone = np.array([np.min(np.linalg.norm(alle - p, axis=1)) < R_KOPF for p in kpos])
    bearbeiten(j, b, kp, zone, neu, kopf["name"], bericht)
    bvs = j["bufferViews"]; teile, off, nb = [], 0, []
    for i, v in enumerate(bvs):
        dat = neu.get(i, o.bv_bytes(j, b, i) if v["byteLength"] else b""); pad = (-off) % 4
        if pad: teile.append(b"\0" * pad); off += pad
        e = {k: v[k] for k in v if k not in ("byteOffset", "byteLength")}; e["byteOffset"], e["byteLength"] = off, len(dat)
        nb.append(e); teile.append(dat); off += len(dat)
    j["bufferViews"] = nb; binneu = b"".join(teile); binneu += b"\0" * ((-len(binneu)) % 4); j["buffers"] = [{"byteLength": len(binneu)}]
    js = json.dumps(j, separators=(",", ":")).encode("utf-8"); js += b" " * ((-len(js)) % 4)
    with open(z, "xb") as f:
        f.write(struct.pack("<4sII", b"glTF", 2, 28 + len(js) + len(binneu))); f.write(struct.pack("<I4s", len(js), b"JSON") + js)
        f.write(struct.pack("<I4s", len(binneu), b"BIN\0") + binneu)
    if nw: json.dump(bericht, open(nw, "x"), indent=1)
    print(json.dumps({k: (v["abweichend"], v.get("dreiecke_gedreht")) for k, v in bericht.items()}))


if __name__ == "__main__":
    main(*(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:])[:3])
