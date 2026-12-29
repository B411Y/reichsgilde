"""Handdatei fürs Spiel: hand.glb (nur die linke Hand, in Metern), dazu die Haltungen in haende.json.

    python3 ausgeben.py <hand.glb> <haende.json>        (numpy)

Die rechte Hand entsteht im Spiel durch Spiegeln. Knochen wie am Körper: lowerarm_l, hand_l und je Finger _01 bis _04_leaf.
UV2 sagt dem Shader, wo am Handring ein Punkt liegt (x: 0 bis 16 rund ums Handgelenk) und wie weit er davon weg ist (y: 0 am Ring,
1 ab 6 cm): so läuft die Hautfarbe des Arms in die Hand aus.
"""

import json
import os
import struct
import sys

HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HIER)
sys.dont_write_bytecode = True

import numpy as np

import netz
import skelett as S
from ansetzen import handanteil, weich
from uebergaenge import DAUMEN_FREI, UEBER, frei

AUSLAUF = 60.0
GELENK = 30.0   # so weit wirkt die Form „gelenk“ in die Hand hinein
ORDNUNG = ["lowerarm_l"] + S.KNOCHEN


def tangenten(p, uv, nn):
    """Je Dreiecksecke, senkrecht zur Normale; w = Drehsinn der Abwicklung."""
    e1, e2 = p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]
    a, b = uv[:, 1] - uv[:, 0], uv[:, 2] - uv[:, 0]
    d = a[:, 0] * b[:, 1] - a[:, 1] * b[:, 0]
    t = (e1 * b[:, 1:] - e2 * a[:, 1:]) / d[:, None]
    q = (e2 * a[:, :1] - e1 * b[:, :1]) / d[:, None]
    t = np.repeat(t[:, None], 3, 1)
    t -= nn * (t * nn).sum(2, keepdims=True)
    t /= np.maximum(np.linalg.norm(t, axis=2, keepdims=True), 1e-12)
    w = np.sign((np.cross(nn, t) * q[:, None]).sum(2))
    return np.dstack([t, np.where(w == 0, 1, w)])


# Zwei Formen, je nachdem ob die Hand schmaler oder breiter als die Grundhand ist. Beide rechnen linear mit (Breite - 1).
# Je Form: wie stark Finger, Daumen und Handteller dicker werden, wie stark die Grundgelenke quer rücken (1 = wie der Handteller).
# schmal: Die Ansätze rücken weniger zusammen, sonst klemmt die Haut zwischen den Fingern der Faust und der Daumen drückt beim Zeigen in den Mittelfinger.
# breit: Der Handteller wird nur breiter, nicht dicker, sonst stecken die Kuppen der Faust in ihm; dickere Finger und Daumen schnitten sich
# in ihren Beugefalten selbst (Probe mit messen_wege.py … alle).
FORMEN = dict(schmal=dict(finger=1, daumen=1, teller=1, ansatz=.8, daumenansatz=.7), breit=dict(finger=.4, daumen=0, teller=0, ansatz=1.1, daumenansatz=1.2))


def form_zu(breite):
    return "schmal" if breite < 1 else "breit"


def breite_gelenke(m, form):
    """Verschiebung der Gelenkpunkte je Einheit Breite: Grundgelenke rücken quer, Glieder behalten ihre Länge."""
    d, k = np.zeros((len(m), 3)), FORMEN[form]
    for i in range(1, len(m)):
        v = S.eltern(i)
        d[i] = m[i][:3, 3] * (1, 0, k["teller"]) * k["daumenansatz" if S.KNOCHEN[i].startswith("thumb") else "ansatz"] if v == 0 else d[v]
    return d


def breite_haut(v, w, m, form):
    """Dasselbe für die Haut: Handteller quer, jeder Finger rund um seine eigene Achse; an den Gelenken gemischt wie die Gewichte."""
    g, k, aus = breite_gelenke(m, form), FORMEN[form], np.zeros_like(v)
    for i in range(len(m)):
        laengs = m[i][:3, 1]
        a = v - m[i][:3, 3]
        dicke = (1, 0, k["teller"]) if i == 0 else k["daumen" if S.KNOCHEN[i].startswith("thumb") else "finger"]
        aus += w[:, i:i + 1] * ((a - np.outer(a @ laengs, laengs)) * dicke + g[i])
    return aus


def gelenk_haut(n):
    """Handwurzel je Einheit Weite (1 = Grundhand): quer um die Ringmitte, zu den Fingern hin auslaufend. Bringt den Handring auf den Armumfang des Körpers."""
    ring = n.v[n.naht]
    d = (n.v - (ring.min(0) + ring.max(0)) / 2) * (1, 0, 1)
    return d * (1 - weich((n.v[:, 1] - ring[:, 1].mean()) / GELENK))[:, None]


def baue(n=None):
    n = n or netz.baue()
    fig = S.Figur(n, netz.ecknormalen(n))
    d = json.load(open(os.path.join(HIER, "uv.json")))
    assert d["kennung"] == S.kennung(n), "uv.json passt nicht zum Netz, bitte abwicklung.py laufen lassen"
    f = np.array(n.f)
    uv = np.array(d["uv"])
    nn = np.array(fig.nn)
    p = n.v[f]
    # Lage am Ring
    y0 = n.v[n.naht][:, 1].mean()
    rund = np.arctan2((n.v[:, 2] + 4.5) / 20.5, n.v[:, 0] / 31) / np.radians(22.5) % 16
    for i, k in enumerate(n.naht):
        rund[k] = i
    fern = np.clip((n.v[:, 1] - y0) / AUSLAUF, 0, 1)
    fern[n.naht] = 0
    r = rund[f]
    r = np.where((np.ptp(r, axis=1) > 8)[:, None] & (r < 8), r + 16, r)
    uv2 = np.dstack([r / 16, fern[f]])
    # an der Kuppe gemittelte Tangenten je Punkt und Insel wären glatter; die Bildlage springt nur an Inselrändern
    ta = tangenten(p, uv, nn)
    schluessel = np.concatenate([f[..., None], np.round(uv * 2 ** 14), np.round(nn * 500), np.round(uv2 * 4096)], 2).reshape(-1, 8)
    _, erste, ecke = np.unique(schluessel, axis=0, return_index=True, return_inverse=True)
    ecke = ecke.ravel()
    q = f.ravel()[erste]
    t = np.zeros((len(erste), 4))
    np.add.at(t, ecke, ta.reshape(-1, 4))
    t3 = t[:, :3] / np.maximum(np.linalg.norm(t[:, :3], axis=1), 1e-9)[:, None]
    ha = handanteil((n.v[:, 1] - y0) / 1000)
    w = np.column_stack([1 - ha, fig.w * ha[:, None]])
    formen = {("gg_thumb" if k == "D" else "mg_" + S.NAMEN[k]): x[q] / 1000 for k, x in fig.k.items()}
    for k in FORMEN:
        formen[k] = breite_haut(n.v, fig.w, S.stellung(), k)[q] / 1000
    formen["gelenk"] = gelenk_haut(n)[q] / 1000
    ruhe = np.array([np.eye(4)] + list(S.stellung()))
    ruhe[:, :3, 3] /= 1000
    return dict(v=n.v[q] / 1000, n=nn.reshape(-1, 3)[erste], t=np.column_stack([t3, np.where(t[:, 3] < 0, -1, 1)]), uv=uv.reshape(-1, 2)[erste],
                uv2=uv2.reshape(-1, 2)[erste], w=w[q], f=ecke.reshape(-1, 3), formen=formen, ruhe=ruhe)


def schreibe(h, pfad):
    puffer, sichten, zug = bytearray(), [], []

    def lege(x, typ, art, ziel=34962, grenzen=False):
        x = np.ascontiguousarray(np.asarray(x, typ))
        while len(puffer) % 4:
            puffer.append(0)
        sichten.append(dict(buffer=0, byteOffset=len(puffer), byteLength=x.nbytes) | (dict(target=ziel) if ziel else {}))
        puffer.extend(x.tobytes())
        a = dict(bufferView=len(sichten) - 1, componentType={"<f4": 5126, "<u2": 5123, "u1": 5121}[typ], count=x.size if art == "SCALAR" else len(x), type=art)
        if grenzen:
            a |= dict(min=[float(y) for y in x.min(0)], max=[float(y) for y in x.max(0)])
        zug.append(a)
        return len(zug) - 1
    o = np.argsort(-h["w"], axis=1)[:, :4]
    w = np.take_along_axis(h["w"], o, 1)
    prim = dict(attributes=dict(
        POSITION=lege(h["v"], "<f4", "VEC3", grenzen=True), NORMAL=lege(h["n"], "<f4", "VEC3"), TANGENT=lege(h["t"], "<f4", "VEC4"),
        TEXCOORD_0=lege(np.column_stack([h["uv"][:, 0], 1 - h["uv"][:, 1]]), "<f4", "VEC2"), TEXCOORD_1=lege(h["uv2"], "<f4", "VEC2"),
        JOINTS_0=lege(np.where(w > 0, o, 0), "u1", "VEC4"), WEIGHTS_0=lege(w / w.sum(1, keepdims=True), "<f4", "VEC4")),
        indices=lege(h["f"].ravel(), "<u2", "SCALAR", 34963), targets=[dict(POSITION=lege(x, "<f4", "VEC3", grenzen=True)) for x in h["formen"].values()])
    m = h["ruhe"]
    knoten = []
    for i, k in enumerate(ORDNUNG):
        v = 0 if i < 2 else S.eltern(i - 1) + 1
        e = m[i] if i == 0 else np.linalg.inv(m[v]) @ m[i]
        q = S.quat(e[:3, :3])
        knoten.append(dict(name=k, translation=[float(x) for x in e[:3, 3]], rotation=[float(x) for x in (*q[1:], q[0])]))
        if i:
            knoten[v].setdefault("children", []).append(i)
    knoten.append(dict(name="Hand_links", mesh=0, skin=0))
    inv = lege(np.linalg.inv(m).transpose(0, 2, 1).reshape(-1, 16), "<f4", "MAT4", None)
    j = dict(asset=dict(version="2.0", generator="tools/modelle/haende/ausgeben.py"), scene=0, scenes=[dict(nodes=[0, len(knoten) - 1])], nodes=knoten,
             meshes=[dict(name="Hand_links", primitives=[prim], weights=[0.0] * len(h["formen"]), extras=dict(targetNames=list(h["formen"])))],
             skins=[dict(name="Hand", joints=list(range(len(ORDNUNG))), inverseBindMatrices=inv, skeleton=0)], accessors=zug, bufferViews=sichten,
             buffers=[dict(byteLength=len(puffer))])
    b = json.dumps(j, ensure_ascii=False, separators=(",", ":")).encode()
    b += b" " * (-len(b) % 4)
    while len(puffer) % 4:
        puffer.append(0)
    with open(pfad, "wb") as d:
        d.write(struct.pack("<4sII", b"glTF", 2, 28 + len(b) + len(puffer)) + struct.pack("<I4s", len(b), b"JSON") + b + struct.pack("<I4s", len(puffer), b"BIN\0") + puffer)
    print(pfad, os.path.getsize(pfad), "Byte,", len(h["v"]), "Ecken,", len(h["f"]), "Dreiecke, höchstens", int((h["w"] > 1e-6).sum(1).max()), "Knochen je Ecke")


def haltungen(pfad):
    """Drehungen je Fingerknochen gegen die Ruhelage (x, y, z, w), Reihenfolge wie die Knochen ohne hand_l."""
    d = json.load(open(os.path.join(HIER, "haltungen.json")))["haltungen"]
    d |= {k + " frei": frei(d, k) for k in DAUMEN_FREI}
    alt = json.load(open(pfad)) if os.path.exists(pfad) else {}
    alt["haltungen"] = {k: [[round(float(x), 5) for x in (*q[1:], q[0])] for q in S.drehungen(h)[1:]] for k, h in d.items()}
    alt["ueber"] = {f"{a} > {b}": c for (a, b), c in UEBER.items()}  # in beiden Richtungen
    alt["zwischen"] = {k: k + " frei" for k in DAUMEN_FREI}  # feste Regel: hinein und heraus nur über diese Haltung (Handhaltung.Weg)
    json.dump(alt, open(pfad, "w"), ensure_ascii=False, indent=1)


if __name__ == "__main__":
    schreibe(baue(), sys.argv[1])
    haltungen(sys.argv[2])
