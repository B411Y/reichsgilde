#!/usr/bin/env python3
"""Passt den gemalten Haaransatz auf die Stadtköpfe ein (Werte für game/scripts/HaarAnsatzSitz.cs).

Aufruf: python3 tools/modelle/haar_ansatz_sitz.py e_m1 elb_m [Zuschlag, z. B. 0.004]
Startwert ist die Oberkante des Körpers; danach wird das Skalpnetz (Ort, Maß, Drehung) Schritt für Schritt
auf die nächste Hautstelle gezogen (trifft die Werte im Code auf wenige Zehntel Millimeter). Der Zuschlag vergrößert die Schicht um die Kopfmitte, wenn die Kopfform abweicht.
"""
import gzip
import json
import struct
import sys
from pathlib import Path

import numpy as np

FIGUREN = Path(__file__).resolve().parents[2] / "game/assets/modelle/figuren"
MITTE = np.array([0, .036, .01])


def haut(koerper):
    b = (FIGUREN / f"koerper/{koerper}.glb").read_bytes()
    n = struct.unpack("<I", b[12:16])[0]
    j, roh = json.loads(b[20:20 + n]), b[28 + n:]

    def feld(i):
        a = j["accessors"][i]
        v = j["bufferViews"][a["bufferView"]]
        art = {5126: "<f4", 5123: "<u2", 5125: "<u4"}[a["componentType"]]
        k = {"SCALAR": 1, "VEC3": 3}[a["type"]]
        return np.frombuffer(roh, art, a["count"] * k, v.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, k)

    ecken, dreiecke, ab = [], [], 0
    for netz in j["meshes"]:
        if "_Kopf" not in netz["name"] and "_N7" not in netz["name"]:
            continue
        for p in netz["primitives"]:
            ecken.append(feld(p["attributes"]["POSITION"]).astype(float))
            dreiecke.append(feld(p["indices"]).reshape(-1, 3).astype(int) + ab)
            ab += len(ecken[-1])
    return np.concatenate(ecken)[np.concatenate(dreiecke)]


def naechste(punkte, d):
    a, b, c = d[:, 0], d[:, 1], d[:, 2]
    ab, ac = b - a, c - a
    senkrecht = np.cross(ab, ac)
    orte, hoehen = [], []
    for p in punkte:
        d1, d2 = ((p - a) * ab).sum(1), ((p - a) * ac).sum(1)
        d3, d4 = ((p - b) * ab).sum(1), ((p - b) * ac).sum(1)
        d5, d6 = ((p - c) * ab).sum(1), ((p - c) * ac).sum(1)
        va, vb, vc = d3 * d6 - d5 * d4, d5 * d2 - d1 * d6, d1 * d4 - d3 * d2
        s = va + vb + vc + 1e-20
        innen = (va >= 0) & (vb >= 0) & (vc >= 0)
        kandidaten = [np.where(innen[:, None], a + ab * (vb / s)[:, None] + ac * (vc / s)[:, None], 1e9)]
        for u, v in ((a, b), (b, c), (c, a)):
            t = np.clip(((p - u) * (v - u)).sum(1) / (((v - u) ** 2).sum(1) + 1e-20), 0, 1)
            kandidaten.append(u + (v - u) * t[:, None])
        k = np.concatenate(kandidaten)
        i = ((p - k) ** 2).sum(1).argmin()
        orte.append(k[i])
        hoehen.append(np.copysign(np.linalg.norm(p - k[i]), (p - k[i]) @ senkrecht[i % len(d)]))
    return np.array(orte), np.array(hoehen)


def main():
    koerper, ordner = sys.argv[1:3]
    zuschlag = float(sys.argv[3]) if len(sys.argv) > 3 else 0
    b = gzip.open(FIGUREN / f"frisuren/{ordner}/{koerper}.bin.gz").read()
    p = np.frombuffer(b, "<f4", 3 * struct.unpack("<i", b[:4])[0], 20).reshape(-1, 3).astype(float)
    # Scheitel und Hinterkopf wie in HaarAnsatzSitzTests
    q = p[(p[:, 1] > .07) | (p[:, 2] < -.02) & (p[:, 1] > -.01) & (abs(p[:, 0]) < .065)]
    d = haut(koerper)
    oben = d[:, :, 1].max()
    d = d[d[:, :, 1].mean(1) > oben - .25]
    kopf = d.reshape(-1, 3)
    kopf = kopf[kopf[:, 1] > oben - .1]
    m = (kopf[:, 0].max() - kopf[:, 0].min()) / np.ptp(q[:, 0])
    r, ort = np.eye(3) * m, np.array([0, oben - q[:, 1].max() * m, kopf[:, 2].min() - q[:, 2].min() * m])
    for _ in range(120):
        ziel, _h = naechste(q @ r.T + ort, d)
        x, y = q - q.mean(0), ziel - ziel.mean(0)
        u, s, vt = np.linalg.svd(y.T @ x)
        w = np.diag([1, 1, np.sign(np.linalg.det(u @ vt))])
        dreh, m = u @ w @ vt, np.trace(np.diag(s) @ w) / (x ** 2).sum()
        r = dreh * m
        ort = ziel.mean(0) - r @ q.mean(0)
    ort, r = ort + r @ MITTE - r @ MITTE * (1 + zuschlag), r * (1 + zuschlag)
    weg = q - MITTE
    _o, h = naechste((q + weg / np.linalg.norm(weg, axis=1, keepdims=True) * .001) @ r.T + ort, d)
    grad = np.degrees([np.arctan2(dreh[2, 1], dreh[2, 2]), np.arcsin(-dreh[2, 0]), np.arctan2(dreh[1, 0], dreh[0, 0])])
    print(f"{koerper}: Ort {ort.round(5)}  Mass {m * (1 + zuschlag):.4f}  Grad {grad.round(2)}")
    print(f"  Schicht über der Haut: {h.min() * 1000:.2f} bis {h.max() * 1000:.2f} mm, darunter {(h < 0).mean():.1%}")


if __name__ == "__main__":
    main()
