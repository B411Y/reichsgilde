"""Hand am Körper messen: Naht, Übergang, Reste der alten Hand (Bauplan P6, P16, P20, P23, P24).

    python3 messen_ansatz.py <hand.glb> <haende.json> <körper ohne Hand.glb> <heutiger Körper.glb> [netz_<körper>.json]        (numpy, Pillow)

Die letzte Datei schreibt das Spiel (Handprobe.cs mit --netz=1): das bekleidete Netz, das am Körper statt der Haut steht. Dann werden Naht
und Ärmel auch bekleidet gemessen, beide Hände, gerade, gebeugt, gestreckt, zur Seite und gedreht.
"""

import io
import json
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.dont_write_bytecode = True

import numpy as np
from PIL import Image

from ansetzen import FINGER, Glb, lagen, lese, srgb_lin, umfang
from ausgeben import form_zu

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


def farbe(b, uv, k=3):
    x, y = int(uv[0] % 1 * b.shape[1]), int(uv[1] % 1 * b.shape[0])
    return np.median(b[max(y - k, 0):y + k + 1, max(x - k, 0):x + k + 1].reshape(-1, 3), 0)


def gedreht(achse, grad):
    t = np.eye(3)
    c, s = np.cos(np.radians(grad)), np.sin(np.radians(grad))
    i, j = [x for x in range(3) if x != achse]
    t[i, i], t[j, j], t[i, j], t[j, i] = c, c, -s, s
    return t


def strecken_treffen(v, fa, w, fb):
    """Wo eine Kante der einen Dreiecke die Fläche der anderen durchstößt, in beiden Richtungen."""
    punkte = []
    for p, f, q, g in ((v, fa, w, fb), (w, fb, v, fa)):
        t = p[f]
        e1, e2 = t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]
        k = np.unique(np.sort(np.concatenate([g[:, [0, 1]], g[:, [1, 2]], g[:, [2, 0]]]), 1), axis=0)
        for a, b in q[k]:
            nah = np.nonzero(((t.min(1) < np.maximum(a, b)) & (t.max(1) > np.minimum(a, b))).all(1))[0]
            if not len(nah):
                continue
            r = b - a
            h = np.cross(r, e2[nah])
            det = (e1[nah] * h).sum(1)
            det = np.where(np.abs(det) < 1e-16, np.nan, det)
            s = a - t[nah, 0]
            u = (s * h).sum(1) / det
            c = np.cross(s, e1[nah])
            y, z = (c @ r) / det, (c * e2[nah]).sum(1) / det
            for i in nah[(u > 1e-6) & (y > 1e-6) & (u + y < 1 - 1e-6) & (z > 1e-4) & (z < 1 - 1e-4)]:
                punkte.append(a + z[np.nonzero(nah == i)[0][0]] * r)
    return np.array(punkte).reshape(-1, 3)


def abstand_zug(x, zug):
    """Abstand der Punkte x zum geschlossenen Linienzug."""
    a, r = zug, np.roll(zug, -1, 0) - zug
    t = np.clip(((x[:, None] - a) * r).sum(2) / (r * r).sum(1), 0, 1)
    return np.linalg.norm(x[:, None] - a - t[..., None] * r, axis=2).min(1) if len(x) else np.zeros(0)


def main():
    hand, werte = Glb(sys.argv[1]), json.load(open(sys.argv[2]))["koerper"]
    name = os.path.basename(sys.argv[3])[:-4]
    wert = werte[name]
    m = hand.j["meshes"][0]
    p = m["primitives"][0]
    h = {k: lese(hand, i) for k, i in p["attributes"].items()}
    breit = sum(lese(hand, p["targets"][m["extras"]["targetNames"].index(k)]["POSITION"]) * (x - 1) for k, x in ((form_zu(wert["breite"]), wert["breite"]), ("gelenk", wert["gelenk"])))
    hv = (h["POSITION"] + breit) * wert["massstab"]
    hw = np.zeros((len(hv), 22))
    np.add.at(hw, (np.arange(len(hv))[:, None], h["JOINTS_0"].astype(int)), h["WEIGHTS_0"])
    g, a, f, kw, namen, bild, relief = koerper(sys.argv[3])
    _, ao, fo, kwo, _, _, _ = koerper(sys.argv[4])
    welt, _ = lagen(g.j)
    nr = {n.get("name"): i for i, n in enumerate(g.j["nodes"])}
    ton = srgb_lin(np.asarray(Image.open(sys.argv[1].replace("hand.glb", "hand_ton.png")).convert("RGB"), float) / 255)
    kleid = json.load(open(sys.argv[5])) if len(sys.argv) > 5 else None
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
        if kleid:
            kp, kn, kg, kf = (np.array(kleid[k]) for k in ("punkte", "normalen", "gewichte", "dreiecke"))
            kf = kf[(kp[kf][:, :, 0] * (1 if seite == "l" else -1) > abs(o[0]) - .12).all(1)]
            kq = (kp - o) @ r
            # offener Rand des Ärmels: Kanten, die nach Ort nur einmal vorkommen
            _, ort = np.unique(np.round(kp * 1e5), axis=0, return_inverse=True)
            ort = ort.ravel()
            ka = np.concatenate([kf[:, [0, 1]], kf[:, [1, 2]], kf[:, [2, 0]]])
            paar, zahl = np.unique(np.sort(ort[ka], 1), axis=0, return_counts=True)
            rand = np.intersect1d(np.unique(paar[zahl == 1]), ort[np.nonzero((np.abs(kq[:, 1] - yr) < .004) & (np.linalg.norm(kq, axis=1) < .1))[0]])
            am2 = np.array([np.nonzero(ort == x)[0][0] for x in rand])
            d = np.linalg.norm(kp[am2][:, None] - ring[None], axis=2)
            zu2, weit = d.argmin(1), max(d.min(1).max(), d.min(0).max())
            sag(weit < 1e-4, f"{seite} P6 bekleidet, Naht: {len(am2)} Randpunkte des Ärmels, größter Abstand zum Handring {1000 * weit:.3f} mm")
            hf = hand.zugriff(p["indices"]).reshape(-1, 3).astype(int)
            hoch = hv @ r.T + o
            hf = hf[(hv[hf][:, :, 1] < .06).all(1)]
            offen, stich = 0, {}
            for wort, dreh in (("gerade", ()), ("gebeugt 50", ((0, -50),)), ("gestreckt 45", ((0, 45),)), ("zur Seite 25", ((2, 25),)), ("zur Seite -25", ((2, -25),)),
                               ("gedreht 45", ((1, 45),)), ("gedreht -45", ((1, -45),)), ("gebeugt 40, gedreht 40", ((0, -40), (1, 40)))):
                t = np.eye(3)
                for achse, grad in dreh:
                    t = t @ gedreht(achse, grad)
                t = r @ t @ r.T
                lage = lambda x, w: x * (1 - w[:, 1:]) + ((x - o) @ t.T + o) * w[:, 1:]
                a1, h1 = lage(kp, kg), lage(hoch, hw[:, :2])
                offen = max(offen, np.linalg.norm(a1[am2] - h1[ringecken][zu2], axis=1).max())
                # Am gemeinsamen Ring berühren sich beide Netze immer; gezählt wird, was davon weiter weg liegt
                x, umlauf = strecken_treffen(h1, hf, a1, kf), h1[ringecken][np.argsort(np.arctan2(*(hv[ringecken] - hv[ringecken].mean(0))[:, [2, 0]].T))]
                stich[wort] = [round(1000 * float(z), 2) for z in abstand_zug(x, umlauf) if z > 1e-4]
            sag(offen < 1e-4, f"{seite} P6 bekleidet, Naht in acht Stellungen: offen höchstens {1000 * offen:.3f} mm")
            sag(not any(stich.values()), f"{seite} P6 bekleidet, Haut der Hand durch den Ärmel, Abstand zum Ring in mm: {stich}")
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
