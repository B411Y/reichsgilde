"""Hand am Körper messen: Naht, Übergang, Reste der alten Hand (Bauplan P6, P16, P20, P23, P24).

    python3 messen_ansatz.py <hand.glb> <haende.json> <körper ohne Hand.glb> <heutiger Körper.glb>        (numpy, Pillow)
"""

import io
import json
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.dont_write_bytecode = True

import numpy as np
from PIL import Image

from ansetzen import FINGER, Glb, lagen, lese, srgb_lin

SPIEGEL = np.diag([-1., 1, 1])


def koerper(pfad):
    g = Glb(pfad)
    j = g.j
    m = next(m for m in j["meshes"] if m["name"].endswith("_N7D"))
    p = m["primitives"][0]
    a = {k: lese(g, i) for k, i in p["attributes"].items()}
    namen = [j["nodes"][i]["name"] for i in j["skins"][0]["joints"]]
    w = np.zeros((len(a["POSITION"]), len(namen)))
    np.add.at(w, (np.arange(len(w))[:, None], a["JOINTS_0"].astype(int)), a["WEIGHTS_0"])
    b = j["textures"][j["materials"][p["material"]]["pbrMetallicRoughness"]["baseColorTexture"]["index"]]["source"]
    bild = srgb_lin(np.asarray(Image.open(io.BytesIO(g.bild_bytes(b))).convert("RGB"), float) / 255)
    b = j["textures"][j["materials"][p["material"]]["normalTexture"]["index"]]["source"]
    relief = np.asarray(Image.open(io.BytesIO(g.bild_bytes(b))).convert("RGB"), float) / 127.5 - 1
    return g, a, g.zugriff(p["indices"]).reshape(-1, 3).astype(int), w, namen, bild, relief


def lab(c):
    x = np.asarray(c) @ np.array([[.4124, .2126, .0193], [.3576, .7152, .1192], [.1805, .0722, .9505]]) / (.9505, 1, 1.089)
    f = np.where(x > .008856, np.cbrt(np.maximum(x, 0)), 7.787 * x + 16 / 116)
    return np.stack([116 * f[..., 1] - 16, 500 * (f[..., 0] - f[..., 1]), 200 * (f[..., 1] - f[..., 2])], -1)


def umfang(p, f, ort, r, y):
    """Umfang und Maße des Arms im Schnitt senkrecht zur Hand, y Meter vor (minus) dem Handring."""
    q = (p - ort) @ r
    nah = np.linalg.norm(q, axis=1) < .4
    lang, pkt = 0, []
    for t in f[nah[f].all(1)]:
        e, s = q[t], []
        for i in range(3):
            a, b = e[i], e[(i + 1) % 3]
            if (a[1] - y) * (b[1] - y) < 0:
                s.append(a + (b - a) * (a[1] - y) / (a[1] - b[1]))
        if len(s) == 2:
            lang += np.linalg.norm(s[0] - s[1])
            pkt += s
    return lang * 1000, np.ptp(np.array(pkt), 0)[[0, 2]] * 1000


def farbe(b, uv, k=3):
    x, y = int(uv[0] % 1 * b.shape[1]), int(uv[1] % 1 * b.shape[0])
    return np.median(b[max(y - k, 0):y + k + 1, max(x - k, 0):x + k + 1].reshape(-1, 3), 0)


def gedreht(achse, grad):
    t = np.eye(3)
    c, s = np.cos(np.radians(grad)), np.sin(np.radians(grad))
    i, j = [x for x in range(3) if x != achse]
    t[i, i], t[j, j], t[i, j], t[j, i] = c, c, -s, s
    return t


def main():
    hand, werte = Glb(sys.argv[1]), json.load(open(sys.argv[2]))["koerper"]
    name = os.path.basename(sys.argv[3])[:-4]
    wert = werte[name]
    m = hand.j["meshes"][0]
    p = m["primitives"][0]
    h = {k: lese(hand, i) for k, i in p["attributes"].items()}
    breit = lese(hand, p["targets"][m["extras"]["targetNames"].index("breite")]["POSITION"]) * (wert["breite"] - 1)
    hv = (h["POSITION"] + breit) * wert["massstab"]
    hw = np.zeros((len(hv), 22))
    np.add.at(hw, (np.arange(len(hv))[:, None], h["JOINTS_0"].astype(int)), h["WEIGHTS_0"])
    g, a, f, kw, namen, bild, relief = koerper(sys.argv[3])
    _, ao, fo, kwo, _, _, _ = koerper(sys.argv[4])
    welt, _ = lagen(g.j)
    nr = {n.get("name"): i for i, n in enumerate(g.j["nodes"])}
    ton = srgb_lin(np.asarray(Image.open(sys.argv[1].replace("hand.glb", "hand_ton.png")).convert("RGB"), float) / 255)
    ringecken = np.nonzero(h["TEXCOORD_1"][:, 1] == 0)[0]
    zeilen = []

    def sag(ok, text):
        zeilen.append(bool(ok))
        print("ok   " if ok else "NEIN ", name, text)
    um = np.array([[0, 0, -1.], [0, 1, 0], [1, 0, 0]])  # Handachsen im Raum des Handknochens
    alte = [i for i, n in enumerate(namen) if n.split("_")[0] in FINGER[1:]]
    sag(kw[:, alte].max() < 1e-6, f"P23 Reste der alten Hand: {(kw[:, alte].sum(1) > 1e-6).sum()} Ecken an Fingerknochen, vorher {(kwo[:, alte].sum(1) > 1e-6).sum()}")
    for seite in "lr":
        links = welt[nr["hand_l"]][:3, :3] @ um
        r = links if seite == "l" else SPIEGEL @ links
        o = welt[nr["hand_" + seite]][:3, 3]
        ring = hv[ringecken] @ r.T + o
        q = (a["POSITION"] - o) @ r
        yr = hv[ringecken][:, 1].mean()
        nah = np.linalg.norm(q, axis=1) < .45
        sag((q[nah, 1] <= yr + 1e-4).all(), f"{seite} P23 Körper endet am Ring: höchste Ecke {1000 * (q[nah, 1].max() - yr):.3f} mm darüber")
        am = np.nonzero(nah & (np.abs(q[:, 1] - yr) < 2e-4))[0]
        d = np.linalg.norm(a["POSITION"][am][:, None] - ring[None], axis=2)
        zu, weit = d.argmin(1), max(d.min(1).max(), d.min(0).max())
        sag(weit < 1e-5, f"{seite} P6 Naht: {len(am)} Armecken auf 16 Ringpunkten, größter Abstand {1e6 * weit:.1f} Mikrometer")
        nn = np.degrees(np.arccos((a["NORMAL"][am] * (h["NORMAL"][ringecken][zu] @ r.T)).sum(1).clip(-1, 1)))
        sag(nn.max() < 1, f"{seite} P16 Normalen an der Naht: höchstens {nn.max():.2f} Grad verschieden")
        w_arm = np.array([[kw[i, namen.index(f"{k}_{seite}")] for k in ("lowerarm", "hand")] for i in am])
        w_hand = hw[ringecken][zu][:, :2]
        sag(np.abs(w_arm - w_hand).max() < 1e-3, f"{seite} P16 Gewicht des Unterarms an der Naht {w_arm[:, 0].min():.3f} bis {w_arm[:, 0].max():.3f}, "
            f"Abweichung zur Hand {np.abs(w_arm - w_hand).max():.4f}")
        offen = 0
        for achse, grad in ((0, 60), (0, -60), (2, 25), (1, 60), (1, -60)):
            t = r @ gedreht(achse, grad) @ r.T
            lage = lambda x, w: x * w[:, :1] + ((x - o) @ t.T + o) * w[:, 1:]
            offen = max(offen, np.linalg.norm(lage(a["POSITION"][am], w_arm) - lage(ring, hw[ringecken][:, :2])[zu], axis=1).max())
        sag(offen < 1e-4, f"{seite} P6 Naht bei 60 Grad gebeugt, gestreckt, gedreht: offen höchstens {1e6 * offen:.0f} Mikrometer")
        de = []
        for i, z in zip(am, zu):
            k = int(round(h["TEXCOORD_1"][ringecken[z], 0] * 16)) % 16
            de.append(np.linalg.norm(lab(farbe(bild, a["TEXCOORD_0"][i])) - lab(farbe(ton, h["TEXCOORD_0"][ringecken[z]]) * wert["ring_" + seite][k])))
        sag(np.mean(de) <= 2, f"{seite} P20 Hautfarbe an der Naht: Delta E im Mittel {np.mean(de):.2f}, höchstens {np.max(de):.2f}")
        kipp = [np.hypot(*farbe(relief, a["TEXCOORD_0"][i], 1)[:2]) for i in am]
        sag(max(kipp) < .02, f"{seite} P20 Relief des Arms an der Naht: Neigung höchstens {max(kipp):.3f}, die Hand beginnt dort glatt")
        oo = o + r @ np.array([0, yr, 0])
        t = []
        for y in (-.002, -.01, -.02, -.04, -.06):
            v, n = umfang(ao["POSITION"], fo, oo, r, y), umfang(a["POSITION"], f, oo, r, y)
            t.append(f"{-1000 * y:.0f} mm: {v[0]:.0f} zu {n[0]:.0f} ({n[1][0]:.0f} x {n[1][1]:.0f})")
        print("      ", name, seite, "P24 Armumfang vorher zu nachher (Breite x Höhe):", "; ".join(t))
    print(f"{name}: {sum(zeilen)} von {len(zeilen)} bestanden")
    return all(zeilen)


if __name__ == "__main__":
    sys.exit(0 if main() else 1)
