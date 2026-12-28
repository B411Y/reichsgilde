"""Bildabwicklung (UV) der Hand: Rückenseite und Innenseite als zwei Schalen, Daumen ebenso, die Nagelplatten bleiben am Finger.

    blender -b --factory-startup -P abwicklung.py -- [uv.json]

Schreibt je Dreiecksecke die Lage im Bild. Die Nähte laufen an den Flanken der Finger und an der Handkante; Farbe und Relief werden
aus der Lage im Raum gemalt (farbe.py), darum sieht man sie nicht.
"""

import json
import os
import sys

HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HIER)
sys.dont_write_bytecode = True

import numpy as np

import skelett as S

GERADE = dict(Z=(0, 0, 0, 2, 0), M=(0, 0, 0, 0, 0), R=(0, 0, 0, -3, 0), K=(0, 0, 0, -6, 0), D=(0, 20, 0, 0, 0))


def schalen(n):
    """Je Dreieck: 'r' Rückenseite, 'i' Innenseite (Daumen 'dr', 'di'), 'n<Finger>' Nagelplatte."""
    platte = {i: f for f, r in n.nagel.items() for i in r}
    aus = []
    f = np.array(n.f)
    v = n.v[f]
    nn = np.cross(v[:, 1] - v[:, 0], v[:, 2] - v[:, 0])
    nn /= np.linalg.norm(nn, axis=1)[:, None]
    daumen = S.stellung()[S.nr("D", 3)][:3, 2]  # zeigt zur Innenseite des Daumens
    for q, m in zip(n.f, nn):
        if all(i in platte for i in q):
            aus.append("n" + platte[q[0]])
            continue
        k = [n.info[i] for i in q]
        s = [x["s"] for x in k if x.get("ring") and "s" in x]
        d = sum(x.get("f") == "D" and x.get("ring") not in ("gg-", "gg") for x in k) >= 2
        if len(s) == 3 and not any(x["ring"] in ("spitze", "kappe") for x in k):
            innen = np.mean([min(abs(x - 4), abs(x - 12)) for x in s]) < 2
        else:
            innen = m @ daumen > 0 if d else m[2] < 0
        aus.append(("d" if d else "") + ("i" if innen else "r"))
    # einzelne Ausreißer an die Mehrheit der Nachbarn geben
    kante = {}
    for d, q in enumerate(n.f):
        for a, b in zip(q, q[1:] + q[:1]):
            kante.setdefault(frozenset((a, b)), []).append(d)
    nb = {d: [] for d in range(len(n.f))}
    for x in kante.values():
        if len(x) == 2:
            nb[x[0]].append(x[1])
            nb[x[1]].append(x[0])
    for _ in range(6):
        for d in nb:
            z = [aus[x] for x in nb[d] if aus[x][0] != "n"]
            if aus[d][0] != "n" and z and z.count(aus[d]) <= 1 and max(map(z.count, z)) >= 2:
                aus[d] = max(set(z), key=z.count)
    return aus


def raster(uv, je):
    """Belegte Felder einer Insel (Dreiecke in mm, Feldweite je)."""
    g = np.ceil(uv.max((0, 1)) / je).astype(int) + 1
    b = np.zeros((g[1], g[0]), bool)
    for t in uv / je:
        lo, hi = np.floor(t.min(0)).astype(int), np.ceil(t.max(0)).astype(int)
        x, y = np.meshgrid(np.arange(lo[0], hi[0] + 1), np.arange(lo[1], hi[1] + 1))
        a, e, f = t[0], t[1] - t[0], t[2] - t[0]
        d = e[0] * f[1] - e[1] * f[0]
        if abs(d) < 1e-9:
            continue
        u = ((x - a[0]) * f[1] - (y - a[1]) * f[0]) / d
        w = ((y - a[1]) * e[0] - (x - a[0]) * e[1]) / d
        m = (u > -.3) & (w > -.3) & (u + w < 1.3)
        yy, xx = y[m], x[m]
        ok = (yy >= 0) & (xx >= 0) & (yy < b.shape[0]) & (xx < b.shape[1])
        b[yy[ok], xx[ok]] = True
    return b


def packe(n, uv, sch, luft=2.5, je=2.5):
    """Inseln in Millimetern (gleiche Dichte überall) drehen und dicht in ein Quadrat legen."""
    p = n.v[np.array(n.f)]
    fl = np.linalg.norm(np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]), axis=1) / 2
    e1, e2 = uv[:, 1] - uv[:, 0], uv[:, 2] - uv[:, 0]
    fu = np.abs(e1[:, 0] * e2[:, 1] - e1[:, 1] * e2[:, 0]) / 2
    teil = np.array([dict(n="r").get(x[0], x) if x != "nD" else "dr" for x in sch])
    inseln = {}
    for k in ("i", "r", "di", "dr"):
        m = np.nonzero(teil == k)[0]
        inseln[k] = (m, uv[m] * np.sqrt(fl[m].sum() / fu[m].sum()))

    def gedreht(x, grad):
        a = np.radians(grad)
        y = x @ np.array([[np.cos(a), np.sin(a)], [-np.sin(a), np.cos(a)]])
        y = y - y.min((0, 1)) + luft / 2 + je
        r = raster(y, je)
        for _ in range(max(1, round(luft / 2 / je))):  # Abstand
            q = np.pad(r, 1)
            r = (q[1:-1, 1:-1] | q[:-2, 1:-1] | q[2:, 1:-1] | q[1:-1, :-2] | q[1:-1, 2:])
        return y, r
    form = {k: {g: gedreht(inseln[k][1], g) for g in range(0, 360, 20 if len(k) == 1 else 30)} for k in inseln}

    def frei(feld, r):
        """Stellen, an denen die Insel ins Feld passt (Faltung über FFT)."""
        z = feld.shape[0]
        if max(r.shape) > z:
            return np.zeros((0, 2), int)
        c = np.fft.irfft2(np.fft.rfft2(feld.astype(float), (2 * z, 2 * z)) * np.conj(np.fft.rfft2(r.astype(float), (2 * z, 2 * z))), (2 * z, 2 * z))
        return np.argwhere(c[:z - r.shape[0] + 1, :z - r.shape[1] + 1] < .5)

    def versuch(seite):
        z = int(seite / je)
        for a in range(0, 180, 20):
            ra = form["i"][a][1]
            if max(ra.shape) > z:
                continue
            for b in range(0, 360, 20):
                lage, feld, gut = {}, np.zeros((z, z), bool), True
                for k, winkel in (("i", [a]), ("r", [b]), ("di", form["di"]), ("dr", form["dr"])):
                    for g in winkel:
                        r = form[k][g][1]
                        o = frei(feld, r)
                        if len(o):
                            y, x = o[np.argmin(o.sum(1))]
                            feld[y:y + r.shape[0], x:x + r.shape[1]] |= r
                            lage[k] = (g, x * je, y * je)
                            break
                    else:
                        gut = False
                        break
                if gut:
                    return lage
        return None
    for seite in range(220, 330, 6):
        lage = versuch(seite)
        print(seite, bool(lage), flush=True)
        if lage:
            break
    aus = np.zeros_like(uv)
    for k, (g, x, y) in lage.items():
        aus[inseln[k][0]] = (form[k][g][0] + (x, y)) / seite
    print("Bildkante", seite, "mm,", {k: v[0] for k, v in lage.items()})
    return aus


def wickle(n):
    import bpy
    sch = schalen(n)
    me = bpy.data.meshes.new("w")
    me.from_pydata([tuple(p / 100) for p in n.v], [], n.f)
    o = bpy.data.objects.new("w", me)
    bpy.context.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    kante = {}
    for d, q in enumerate(n.f):
        for a, b in zip(q, q[1:] + q[:1]):
            kante.setdefault(frozenset((a, b)), set()).add({"nD": "dr"}.get(sch[d], "r" if sch[d][0] == "n" else sch[d]))
    for e in me.edges:
        e.use_seam = len(kante[frozenset(e.vertices)]) > 1
    me.uv_layers.new(name="UVMap")
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.unwrap(method="MINIMUM_STRETCH", fill_holes=True, iterations=60, no_flip=True, margin=.005)
    bpy.ops.object.mode_set(mode="OBJECT")
    uv = np.zeros(len(me.loops) * 2)
    me.uv_layers[0].data.foreach_get("uv", uv)
    return packe(n, uv.reshape(-1, 3, 2), sch), sch


if __name__ == "__main__":
    import netz
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    n = netz.baue()
    uv, sch = wickle(n)
    json.dump(dict(kennung=S.kennung(n), uv=np.round(uv, 5).tolist()), open(a[0] if a else os.path.join(HIER, "uv.json"), "w"))
    p = n.v[np.array(n.f)]
    fl = np.linalg.norm(np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]), axis=1) / 2
    e1, e2 = uv[:, 1] - uv[:, 0], uv[:, 2] - uv[:, 0]
    fu = (e1[:, 0] * e2[:, 1] - e1[:, 1] * e2[:, 0]) / 2
    print("Bildpunkte je cm bei 1024:", np.percentile(np.sqrt(np.abs(fu) / fl) * 10240, (2, 50, 98)).round(1), "umgeklappt", int((fu < 0).sum()), "gefüllt", round(float(np.abs(fu).sum()), 2))
