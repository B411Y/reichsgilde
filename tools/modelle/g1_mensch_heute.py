"""G-1 Schritt 3a: die heutige Stadttracht der Menschenfrau (m_w1) in Ruhelage nachbauen, nur für den Bildvergleich (numpy).

Aufruf:  python g1_mensch_heute.py KOERPER_ID ZIEL_ORDNER        (ZIEL_ORDNER neu, absolut)
Schreibt <id>_koerper.npz (Körper, Wäsche, Kopf zum Zeichnen) und, für m_w1, heute.npz mit den Teilen wie g1_schnitte.py:
Schuhe, Beine (Strumpf), Hemd, Kleid (Oberteil und Rock), Haube. Die Formeln folgen KleiderNetz.cs (Oberteil, Saum, Beine),
KleiderFeder.Form (Ruhelage der Keile), KleiderZubehoer.cs (Schuhe) und game/daten/schnitt_m_w1.json (Haube), jeweils ohne Bewegung.
"""
import json
import sys
from pathlib import Path
import numpy as np

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).parent))
from g1_masse import Koerper  # noqa: E402
from g1_glb import verschweissen  # noqa: E402

WURZEL = Path(__file__).resolve().parents[2]


def glatt(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def normalen(v, f):
    """Glatte Eckennormalen über verschweißte Ecken (Nähte der Datei werden überbrückt)."""
    w, f2 = verschweissen(v, f)[:2]
    key = np.round(v / 1e-3).astype(np.int64)
    _, erste, neu = np.unique(key, axis=0, return_index=True, return_inverse=True)
    n = np.zeros((len(erste), 3))
    fn = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
    for j in range(3):
        np.add.at(n, neu.ravel()[f[:, j]], fn)
    n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
    return n[neu.ravel()]


def ruhe_keile(k, lang=True):
    o = k.ort
    becken = o["pelvis"]
    bund = becken + np.array([0, 171., 32.])
    lage = np.zeros((32, 3))
    y_unten = 132. + .32 * (becken[1] - 865.)
    rx = [124, 199, 236, 304]
    rz = [96, 171, 195, 240]
    for g in range(4):
        t = g / 3
        y = bund[1] + (y_unten - bund[1]) * t

        def schnitt(h, kn, f):
            a, b = (h, kn) if y >= kn[1] else (kn, f)
            return a + (b - a) * np.clip((a[1] - y) / max(10., a[1] - b[1]), 0, 1)
        links, rechts = schnitt(o["thigh_l"], o["calf_l"], o["foot_l"]), schnitt(o["thigh_r"], o["calf_r"], o["foot_r"])
        mitte = (links + rechts) / 2
        halb = abs(links[2] - rechts[2]) / 2
        rzg = rz[g]
        if g == 0:
            mitte = bund.copy()
        else:
            mitte[0] = bund[0] + (mitte[0] - bund[0]) * t * .6
            mitte[2] += 42. if g == 3 else -6.
            rzg += halb * 1.03
        for b in range(8):
            a = 2 * np.pi * b / 8
            u = np.array([np.sin(a), 0, np.cos(a)])
            hub = 0 if g == 0 else np.clip((links[2] - rechts[2]) * u[0] * u[2] * .12, -24, 24)
            lage[4 * b + g] = [mitte[0] + rx[g] * u[0], y + hub, mitte[2] + rzg * u[2]]
    return lage


def saum(ruhe, hemd=False, ringe=18, umfang=48):
    kante = 0 if hemd else 1
    v = np.zeros(((ringe + 1 + kante) * (umfang + 1), 3))
    f = []
    breite = umfang + 1
    for j in range(ringe + 1):
        for kk in range(umfang + 1):
            n = (j + kante) * breite + kk
            t = j / ringe
            a = 2 * np.pi * kk / umfang
            if hemd and j > ringe - 3:
                t = (ringe - 3) / ringe + ((.906) - (ringe - 3) / ringe) * ((j - ringe + 3) / 3)
            g = min(2, int(t * 3))
            h = t * 3 - g
            z = ruhe[g] + (ruhe[g + 1] - ruhe[g]) * h
            x = ruhe[8 + g] + (ruhe[9 + g] - ruhe[8 + g]) * h
            falte = 20 * t * np.sin(a * 12 + .6 * t + .3 * np.cos(3 * a)) + 5 * t * np.sin(7 * a)
            falte += 18 * glatt(.25, .48, t) * (1 - glatt(.62, .92, t))
            m = (z + ruhe[16 + g] + (ruhe[17 + g] - ruhe[16 + g]) * h) * .5
            v[n] = m + np.array([np.sin(a) * (x[0] - m[0] + falte), 0, np.cos(a) * (z[2] - m[2] + falte)])
            if hemd:
                weite = .94 + .025 * glatt(.22, .46, t)
                v[n] = m + (v[n] - m) * weite
            if kk < umfang and j < ringe:
                f += [[n, n + 1, n + breite], [n + 1, n + breite + 1, n + breite]]
    if kante:
        mitte = (ruhe[0] + ruhe[16]) / 2
        for n in range(breite):
            b = breite + n
            d = v[b] - mitte
            v[n] = v[b] - d / np.linalg.norm(d) * 11 + [0, 2, 0]
            if n < umfang:
                f += [[n, n + 1, n + breite], [n + 1, n + breite + 1, n + breite]]
    return v, np.array(f)


def oberteil(k, ruhe):
    lang = True
    v, f = k.v.copy(), k.f.copy()
    n = normalen(k.v, k.f)
    ursprung = v.copy()
    x, y = np.abs(v[:, 0]), v[:, 1]
    hals = np.hypot(x, (y - 1438.) * .76)
    zug = 9. * glatt(67., 109., hals) * (1 - glatt(575., 618., x))
    v = v + n * zug[:, None]
    mitte = (ruhe[0] + ruhe[16]) / 2
    rx, rz = ruhe[8][0] - mitte[0], ruhe[0][2] - mitte[2]
    anteil = 1 - glatt(18., 135., y - mitte[1])
    rad = np.stack([ursprung[:, 0] / rx, (ursprung[:, 2] - mitte[2]) / rz], 1)
    rad /= np.maximum(np.linalg.norm(rad, axis=1, keepdims=True), 1e-9)
    rand = np.stack([mitte[0] + rad[:, 0] * rx * .974, y, mitte[2] + rad[:, 1] * rz * .974], 1)
    v = np.where((anteil > 0)[:, None], v + (rand - v) * anteil[:, None], v)
    frei = ~((v[f][:, :, 1] < 978).all(1))
    f = f[frei]
    # Kragen und Bündchen aus Leinen wie im Shader (Zone 6), Wolle sonst (Zone 1); unter 1021 mm sichtbar nicht
    c = v[f].mean(1)
    cx, cy = np.abs(c[:, 0]), c[:, 1]
    kragen = np.hypot(cx, (cy - 1438.) * .76)
    leinen = (cx > 618 - 42) | (kragen < 112)
    sichtbar = cy >= 1021
    f = f[sichtbar]
    zone = np.where(leinen[sichtbar], 6, 1)
    return v, f, zone


def beine(k):
    v, f = k.v.copy(), k.f.copy()
    n = normalen(k.v, k.f)
    y = v[:, 1]
    v = v + n * (2. + 3. * np.exp(-((y - 494.) / 40.) ** 2))[:, None]
    yy = v[f][:, :, 1]
    return v, f[(yy > 70).any(1) & (yy < 510).any(1)]


def schuhe(k):
    schnitt = [(108, 35, -122, -13), (103, 49, -131, -6), (87, 52, -137, 12), (66, 55, -139, 74), (46, 59, -141, 151), (29, 61, -140, 174),
               (13, 62, -140, 178), (3, 61, -138, 176), (1, 0, 5, 5)]
    V, F, off = [], [], 0
    for s in "lr":
        ferse, ballen = k.ort["foot_" + s], k.ort["ball_" + s]
        v = np.zeros((len(schnitt) * 25, 3))
        f = []
        for j, (y, x, h, vo) in enumerate(schnitt):
            x *= .91
            vo = vo * .88 - 17
            h -= 5
            for kk in range(25):
                a = 2 * np.pi * kk / 24
                c = np.cos(a)
                z = h + (vo - h) * (c + 1) * .5
                t = np.clip((z - ferse[2]) / (ballen[2] - ferse[2]), 0, 1.35)
                quer = x * np.sin(a) * (1 + .12 * c)
                mitte = ferse[0] + (ballen[0] - ferse[0]) * t
                v[j * 25 + kk] = [mitte + quer, y, z]
                if j < len(schnitt) - 1 and kk < 24:
                    n = j * 25 + kk
                    f += [[n, n + 1, n + 25], [n + 1, n + 26, n + 25]]
        V.append(v)
        F.append(np.array(f) + off)
        off += len(v)
    return np.vstack(V), np.vstack(F)


def haube():
    s = json.loads((WURZEL / "game/daten/schnitt_m_w1.json").read_text())
    return np.array(s["Punkte"]), np.array(s["Dreiecke"])


def richten(v, f, achse=(0., -20.)):
    """Dreiecke nach außen drehen (Mehrheit entscheidet), bezogen auf die senkrechte Achse bei (x, z) = achse."""
    n = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
    r = v[f].mean(1) - [achse[0], 0, achse[1]]
    r[:, 1] = 0
    return f if (n * r).sum() >= 0 else f[:, ::-1]


def main():
    kid, ziel = sys.argv[1], Path(sys.argv[2])
    ziel.mkdir(exist_ok=True)
    k = Koerper(kid)
    np.savez_compressed(ziel / f"{kid}_koerper.npz", v=k.v, f=k.f, fhaut=k.fhaut, kv=k.kv, kf=k.kf)
    if kid != "m_w1":
        return
    ruhe = ruhe_keile(k)
    teile = {}
    ov, of, oz = oberteil(k, ruhe)
    sv, sf = saum(ruhe)
    hv, hf = saum(ruhe, hemd=True)
    bv, bf = beine(k)
    uv, uf = schuhe(k)
    pv, pf = haube()
    rv = np.vstack([ov, sv])
    teile["kleid"] = (rv, np.vstack([richten(ov, of, (0., -20.)), richten(sv, sf) + len(ov)]), np.concatenate([oz, np.full(len(sf), 2)]))
    teile["hemd"] = (hv, richten(hv, hf), np.full(len(hf), 5))
    teile["struempfe"] = (bv, bf, np.full(len(bf), 7))
    teile["schuhe"] = (uv, uf, np.full(len(uf), 3))
    pf = pf[:, [0, 2, 1]]
    teile["haube"] = (pv, richten(pv, pf, (0., -10.)), np.full(len(pf), 4))
    arr = {}
    zaehl = {}
    for n, (v, f, z) in teile.items():
        arr.update({f"{n}_v": v, f"{n}_f": f, f"{n}_zone": z, f"{n}_vorl": np.zeros(len(f), bool), f"{n}_uv": np.zeros((len(v), 2))})
        zaehl[n] = int(len(f))
    np.savez_compressed(ziel / "heute.npz", **arr)
    zaehl["summe"] = sum(zaehl.values())
    (ziel / "heute.json").write_text(json.dumps(zaehl, indent=1), encoding="utf8")
    print(zaehl)


if __name__ == "__main__":
    main()
