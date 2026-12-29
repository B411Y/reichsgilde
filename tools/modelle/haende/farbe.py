"""Farbe und Relief der Hand aus dem Vorlagebild (docs/assets/prompts), malerisch, ohne gerichtetes Licht.

    python3 farbe.py <vorlage.png> <Zielordner> [Kante]        (braucht numpy, scipy, Pillow)

Jeder Punkt der Hand bekommt seinen Ort in den Ansichten der Vorlage: Finger nach Länge und Seite, Handrücken und Handteller über
Stützpunkte. Ergebnis: ein Farbbild (Grundton, Hautfarbe herausgerechnet) und ein Bild mit Relief (RG), feiner Zeichnung (B) und
Rauheit (A). Frauen- und Männerhand nutzen dieselben Bilder; der Shader blendet Zeichnung und Relief verschieden stark ein.
"""

import json
import os
import sys

HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HIER)
sys.dont_write_bytecode = True

import numpy as np
from PIL import Image
from scipy import ndimage as nd
from scipy.interpolate import PchipInterpolator, RBFInterpolator

import skelett as S
from abwicklung import GERADE
from form import DAUMEN, GG, GLIED, NAGEL, kette

# Stützpunkte in der Vorlage (Bildpunkte bei 1254 Kante): je Finger Länge ab Grundgelenk in mm -> Mitte x, y und halbe Breite
RUECKEN = dict(
    Z=[(0, 278, 290, 35), (20, 282, 237, 35), (41, 289, 173, 33), (65, 290, 113, 29), (73, 290, 89, 28), (87, 290, 64, 20)],
    M=[(0, 209, 290, 34), (20, 211, 237, 31), (46, 211, 148, 33), (75, 216, 76, 29), (83.5, 218, 51, 28), (98, 220, 21, 20)],
    R=[(0, 143, 312, 32), (20, 145, 240, 29), (43, 143, 184, 30), (71, 147, 118, 27), (80.5, 148, 91, 26), (94, 153, 61, 19)],
    K=[(0, 88, 340, 31), (17, 82, 280, 30), (34, 77, 250, 29), (54, 75, 205, 26), (63.5, 79, 181, 23), (75, 80, 154, 17)],
    D=[(46, 1050, 395, 44), (62, 1051, 352, 37), (77, 1052, 322, 37), (88, 1054, 285, 38), (104, 1055, 232, 28)])
INNEN = dict(
    Z=[(17, 579, 238, 33), (38.5, 573, 178, 32), (57.5, 576, 128, 28), (72, 580, 90, 28), (87, 584, 58, 18)],
    M=[(17, 648, 222, 29), (43.5, 646, 156, 31), (67.5, 648, 99, 28), (83, 648, 60, 28), (98, 648, 24, 18)],
    R=[(17, 709, 240, 27), (40.5, 712, 185, 28), (63.5, 712, 133, 26), (79, 711, 95, 26), (94, 709, 57, 17)],
    K=[(15, 768, 282, 27), (31.5, 772, 250, 27), (46.5, 774, 213, 25), (61, 772, 178, 24), (75, 770, 144, 16)],
    D=[(46, 512, 385, 36), (62, 500, 352, 33), (75, 490, 327, 32), (90, 488, 285, 29), (104, 474, 254, 18)])
NAGELBILD = dict(M=(200, 237, 24, 51), Z=(274, 308, 68, 90), R=(134, 167, 66, 91), K=(62, 89, 160, 182), D=(1031, 1073, 243, 285))
# Hand ohne Finger: Ort im Modell (gerade Hand, mm) -> Vorlage
HAND_R = [((24, 90), (278, 290)), ((0, 92), (209, 290)), ((-22, 86), (143, 312)), ((-42, 78), (88, 340)), ((-30, 3), (90, 533)), ((30, 3), (271, 533)),
          ((0, 3), (181, 533)), ((-38, 18), (80, 492)), ((-41, 29), (69, 462)), ((-44, 47), (62, 413)), ((-47, 65), (60, 362)), ((39, 18), (296, 492)),
          ((39, 76), (316, 336)), ((43, 58), (330, 385)), ((0, 47), (200, 412)), ((-22, 45), (140, 415))]
HAND_I = [((-30, 3), (750, 524)), ((30, 3), (569, 524)), ((0, 3), (660, 527)), ((-38, 18), (770, 480)), ((-41, 29), (778, 452)), ((-44, 47), (788, 404)),
          ((-47, 65), (791, 350)), ((39, 18), (553, 488)), ((39, 76), (541, 354)), ((0, 47), (665, 400)), ((22, 30), (580, 450)), ((-25, 35), (735, 430)),
          ((24, 90), (590, 285)), ((0, 90), (655, 290)), ((-22, 84), (715, 305)), ((-42, 76), (772, 325))]


def weich(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def pinsel(a, r):
    """Kuwahara: Jeder Punkt nimmt das ruhigste der vier Nachbarfelder an. Das ergibt weiche Pinselflächen mit klaren Kanten statt Poren."""
    k = 2 * r + 1
    mit = nd.uniform_filter(a, (k, k, 1), mode="nearest")
    h = a.mean(2)
    streu = nd.uniform_filter(h * h, k, mode="nearest") - nd.uniform_filter(h, k, mode="nearest") ** 2
    y, x = np.indices(h.shape)
    aus, best = np.zeros_like(a), np.full(h.shape, np.inf)
    for dy in (-r, r):
        for dx in (-r, r):
            q = np.clip(y + dy, 0, h.shape[0] - 1), np.clip(x + dx, 0, h.shape[1] - 1)
            m = streu[q] < best
            best[m] = streu[q][m]
            aus[m] = mit[q][m]
    return nd.gaussian_filter(aus, (.6, .6, 0))


class Vorlage:
    """Vorlagebild linear, Rand nach außen fortgesetzt, Licht herausgerechnet, feine Zeichnung getrennt."""

    def __init__(self, pfad):
        im = Image.open(pfad).convert("RGB")
        self.je = im.size[0] / 1254
        a = np.asarray(im, float) / 255
        lin = np.where(a <= .04045, a / 12.92, ((a + .055) / 1.055) ** 2.4)
        innen = nd.binary_erosion(nd.binary_opening(a.min(2) < .86, iterations=2), iterations=round(4 * self.je))
        innen = nd.binary_fill_holes(innen)
        o = nd.distance_transform_edt(~innen, return_distances=False, return_indices=True)
        roh = np.log(np.maximum(lin[o[0], o[1]], 1e-4)) @ (.2126, .7152, .0722)
        lin = pinsel(lin[o[0], o[1]], round(2 * self.je))
        self.innen = innen
        lg = np.log(np.maximum(lin, 1e-4))
        s = 1254 / 1254 * self.je
        g = lambda x, w: nd.gaussian_filter(x, (w * s, w * s, 0)) if x.ndim == 3 else nd.gaussian_filter(x, w * s)
        hell = lg @ (.2126, .7152, .0722)
        gross, breit, mittel, klein = g(hell, 26), g(hell, 13), g(hell, 7), g(hell, 1.6)
        # Grundton: nur weiche Farbflächen. Das Licht der Vorlage kommt großflächig fast ganz heraus, die Farbstiche (rötliche
        # Knöchel und Kuppen) bleiben gedämpft. Falten, Adern und Sehnen stehen allein in der Zeichnung, damit ihre Stärke regelbar ist.
        bunt = g(lg - hell[..., None], 4)
        bunt = np.median(bunt[innen], 0) + .6 * (bunt - np.median(bunt[innen], 0))
        self.grund = bunt + (breit - .85 * (gross - np.median(gross[innen])))[..., None]
        linien = g(roh, .8) - g(roh, 5)  # Knöchelfalten und Handlinien, die der Pinsel schluckt
        self.fein = .55 * linien + (hell - klein) * .4 + (klein - mittel) * .9 + (mittel - breit) * .8
        self.hoehe = .35 * linien + (hell - klein) * .2 + (klein - mittel) * .9 + (mittel - gross) * .55

    def hole(self, was, p):
        k = [p[:, 1] * self.je - .5, p[:, 0] * self.je - .5]
        a = getattr(self, was)
        if a.ndim == 2:
            return nd.map_coordinates(a, k, order=1, mode="nearest")
        return np.stack([nd.map_coordinates(a[..., i], k, order=1, mode="nearest") for i in range(3)], 1)


def fingerweg(tab, u, q):
    t = np.array(tab, float)
    x, y, w = (PchipInterpolator(t[:, 0], t[:, i], extrapolate=False) for i in (1, 2, 3))
    v = np.clip(u, t[0, 0], t[-1, 0])
    m = np.stack([x(v), y(v)], 1)
    d = np.stack([x.derivative()(v), y.derivative()(v)], 1)
    d /= np.linalg.norm(d, axis=1)[:, None]
    return m, np.stack([-d[:, 1], d[:, 0]], 1), w(v)


def orte(n, fig):
    """Je Punkt: Ort in Rücken- und Innenansicht, Anteil Rückenansicht, Nagelanteil."""
    v = fig.haltung(GERADE, korrigiert=False)
    f = np.array(n.f)
    nn = np.zeros_like(v)
    k = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
    for i in range(3):
        np.add.at(nn, f[:, i], k)
    nn /= np.linalg.norm(nn, axis=1)[:, None]
    platte = {i: x for x, r in n.nagel.items() for i in r}
    r, t, hoch = np.zeros((len(v), 2)), np.zeros((len(v), 2)), nn[:, 2].copy()
    finger = np.array([k.get("f") if k.get("ring") else (platte.get(i) or "") for i, k in enumerate(n.info)])
    netzring = np.array([k.get("ring") == "netz" or (k.get("f") == "D" and k.get("ring") == "gg") for k in n.info])
    fest = {"r": [], "t": []}
    for x in "DZMRK":
        m = np.nonzero(finger == x)[0]
        ps, rs = kette(x, GERADE[x])
        quer, laengs, oben = rs[-1 if x == "D" else 0].T
        p = v[m] - ps[0]
        if x == "D":  # die Glieder des Daumens liegen in GERADE auf einer Linie
            u = np.where((v[m] - ps[1]) @ laengs > 0, DAUMEN[0] + (v[m] - ps[1]) @ laengs, DAUMEN[0] + (v[m] - ps[1]) @ laengs)
            seit = (v[m] - ps[1]) @ quer
        else:
            u, seit = p @ laengs, p @ quer
        hoch[m] = nn[m] @ oben
        # halbe Breite des Modells entlang des Fingers
        o = np.argsort(u)
        st = np.arange(u.min(), u.max() + 2, 2)
        br = np.array([np.abs(seit[np.abs(u - s) < 5]).max() if (np.abs(u - s) < 5).any() else np.nan for s in st])
        br = np.interp(st, st[~np.isnan(br)], br[~np.isnan(br)])
        b = np.interp(u, st, br)
        q = np.clip(seit / b, -1, 1)
        istn = np.array([i in platte for i in m])
        nu = u[istn]
        ende, anfang = nu.max(), nu.min()
        nb = np.abs(seit[istn]).max()
        l, rr, oo, uu = NAGELBILD[x]
        for ziel, tab, zeichen, wo in ((r, RUECKEN[x], 1, "r"), (t, INNEN[x], -1, "t")):
            mitte, senk, w = fingerweg(tab, u, q)
            senk = senk * np.sign(senk[:, :1] + 1e-9)  # immer nach rechts im Bild
            anteil = q * .86
            if wo == "r":  # neben dem Nagel: Haut der Vorlage außerhalb ihres Nagels
                bild = (rr - l) / 2 / w * 1.12
                modell = np.minimum(nb / b, .92)
                am = np.where(np.abs(q) < modell, np.abs(q) / modell * bild, bild + (np.abs(q) - modell) / (1 - modell) * np.maximum(.9 - bild, .02))
                da = weich(u, anfang - 3, anfang)
                anteil = np.sign(q) * (np.abs(anteil) * (1 - da) + am * da)
            ort = mitte + senk * (anteil * w * zeichen)[:, None]
            if wo == "r":
                ort[istn, 0] = (l + rr) / 2 + seit[istn] / nb * (rr - l) / 2 * .93
                ort[istn, 1] = uu - 1 + (nu - anfang) / (ende - anfang) * (oo + 2 - uu)
            ziel[m] = ort
            for i, j in enumerate(m):
                if netzring[j] and (x != "D" or wo == "t") and (hoch[j] > -.3 if wo == "r" else hoch[j] < .3):
                    fest[wo].append((v[j, :2], ort[i]))
    rest = finger == ""
    # Der Daumenrücken stammt aus einer anderen Ansicht als der Handrücken: am Ansatz weich von einer zur anderen
    daumen = r.copy()
    dm = finger == "D"
    lang = np.zeros(len(v))
    lang[dm] = DAUMEN[0] + (v[dm] - kette("D", GERADE["D"])[0][1]) @ kette("D", GERADE["D"])[1][-1][:, 1]
    ueber = weich(lang, 50, 74) * dm
    nah = ~dm & (np.linalg.norm(v[:, None] - v[dm][None], axis=2).min(1) < 45)
    daumen[nah] = RBFInterpolator(v[dm], daumen[dm], kernel="linear", neighbors=30)(v[nah])
    for ziel, wo, hand in ((r, "r", HAND_R), (t, "t", HAND_I)):
        a = np.array([x for x, _ in fest[wo]] + [x for x, _ in hand], float)
        b = np.array([x for _, x in fest[wo]] + [x for _, x in hand], float)
        neu = rest | dm if wo == "r" else rest
        ziel[neu] = RBFInterpolator(a, b, kernel="thin_plate_spline", smoothing=2.0)(v[neu, :2])
    return (r, daumen, ueber), t, weich(hoch, -.3, .3), np.array([i in platte for i in range(len(v))], float), v, nn


def male(n, fig, uv, vorlage, kante=1024, fach=2):
    """Farbe (linear, ohne Hautton), Höhe in mm, Zeichnung und Rauheit als Bilder."""
    z = kante * fach
    (r, daumen, ueber), t, back, nagel, v, nn = orte(n, fig)
    f = np.array(n.f)
    idx = np.full((z, z), -1)
    bary = np.zeros((z, z, 3), np.float32)
    for d, e in enumerate(uv * z):
        lo, hi = np.floor(e.min(0)).astype(int), np.ceil(e.max(0)).astype(int)
        x, y = np.meshgrid(np.arange(max(lo[0], 0), min(hi[0] + 1, z)), np.arange(max(lo[1], 0), min(hi[1] + 1, z)))
        a, b, c = e
        det = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
        px, py = x + .5 - a[0], y + .5 - a[1]
        w1 = (px * (c[1] - a[1]) - py * (c[0] - a[0])) / det
        w2 = (py * (b[0] - a[0]) - px * (b[1] - a[1])) / det
        m = (w1 >= -1e-4) & (w2 >= -1e-4) & (w1 + w2 <= 1.0001)
        idx[y[m], x[m]] = d
        bary[y[m], x[m]] = np.stack([1 - w1 - w2, w1, w2], -1)[m]
    voll = idx >= 0
    q, g = f[idx[voll]], bary[voll]
    misch = lambda a: np.einsum("ij,ij...->i...", g, a[q])
    or_, od, ud, ot, w = misch(r), misch(daumen), misch(ueber), misch(t), misch(back)
    ngl = (nagel[q].min(1) > 0).astype(float)
    w = np.where(ngl > 0, 1, w)
    aus = {}
    for was in ("grund", "fein", "hoehe"):
        a, b, c = vorlage.hole(was, or_), vorlage.hole(was, ot), vorlage.hole(was, od)
        k, l = (w, ud) if a.ndim == 1 else (w[:, None], ud[:, None])
        a = a * (1 - l) + c * l
        aus[was] = a * k + b * (1 - k)
    return voll, idx, bary, aus, ngl, w, v, q, g


def fuelle(bild, voll):
    """Ränder der Inseln nach außen fortsetzen, damit kleine Stufen nicht ausfransen."""
    o = nd.distance_transform_edt(~voll, return_distances=False, return_indices=True)
    return bild[o[0], o[1]]


def reliefbild(hoehe, voll, uv, n, idx, kante_mm):
    """Normale im Bildraum aus der Höhe; Bildraum ist überall gleich dicht, darum genügt die Ableitung in Bildrichtung."""
    h = fuelle(hoehe, voll)
    je = kante_mm / h.shape[0]
    dx, dy = nd.gaussian_filter(h, .7, order=(0, 1)) / je, nd.gaussian_filter(h, .7, order=(1, 0)) / je
    nn = np.stack([-dx, -dy, np.ones_like(h)], -1)
    return nn / np.linalg.norm(nn, axis=2)[..., None]


def klein(a, fach):
    s = a.shape
    return a.reshape(s[0] // fach, fach, s[1] // fach, fach, *s[2:]).mean((1, 3))


def srgb(x):
    x = np.clip(x, 0, 1)
    return np.where(x <= .0031308, x * 12.92, 1.055 * x ** (1 / 2.4) - .055)


def lauf(n, uv, bild, ziel, kante=1024, fach=2):
    fig = S.Figur(n)
    vor = Vorlage(bild)
    voll, idx, bary, aus, ngl, w, v, q, g = male(n, fig, uv, vor, kante, fach)
    p = v[np.array(n.f)]
    fl = np.linalg.norm(np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]), axis=1).sum() / 2
    e1, e2 = uv[:, 1] - uv[:, 0], uv[:, 2] - uv[:, 0]
    mm = np.sqrt(fl / (np.abs(e1[:, 0] * e2[:, 1] - e1[:, 1] * e2[:, 0]).sum() / 2))  # Bildkante in mm
    haut = ngl == 0
    mitte = np.median(aus["grund"][haut & (w > .8)], 0)  # Hautton des Handrückens wird 1
    # Nägel: Die Vorlage hat sie bläulich, auf heller Haut wirken sie dann grau. Farbstich fast weg, dafür rosig warm
    n_hell = (aus["grund"] - mitte) @ (.2126, .7152, .0722)
    bunt = (aus["grund"] - mitte) - n_hell[:, None]
    aus["grund"] = np.where(ngl[:, None] > 0, mitte + n_hell[:, None] + .2 * bunt + (.015, .005, .01), aus["grund"])
    # Kühler Stich der Vorlage: fällt auf dunkler Haut nicht auf, helle wirkt damit bläulich. Nur ein Viertel bleibt
    ab = aus["grund"] - mitte
    blau = np.maximum(ab[:, 2] - ab[:, :2].mean(1), 0) * .75
    aus["grund"] = mitte + ab + blau[:, None] * (.2, -.12, -.6)
    farbe = np.exp(aus["grund"] - mitte)
    innen = (1 - w) * haut  # Handteller heller, wie in der Natur
    farbe *= (1 + .06 * innen)[:, None]
    # Am Handring glatter Grundwert, sonst weicht die Farbe zwischen den 16 Ringpunkten vom Arm ab und die Naht ist als feine Linie zu sehen
    y = (n.v[q, 1] * g).sum(1) - n.v[n.naht][:, 1].mean()
    farbe = 1 + (farbe - 1) * weich(y, 0, 30)[:, None]
    z = kante * fach
    b = np.zeros((z, z, 3))
    b[voll] = farbe * GRUNDHELL
    b = fuelle(b, voll)
    h = np.zeros((z, z))
    h[voll] = aus["hoehe"] * np.where(ngl > 0, .25, 1) * RELIEF_MM
    fein = np.zeros((z, z))
    fein[voll] = aus["fein"] * np.where(ngl > 0, .6, 1)
    rau = np.zeros((z, z))
    rau[voll] = np.where(ngl > 0, .42, .72) - .25 * np.clip(aus["fein"], -.3, .3)
    nrm = reliefbild(h, voll, uv, n, idx, mm)
    os.makedirs(ziel, exist_ok=True)
    f1 = (srgb(klein(b, fach)) * 255).round().astype(np.uint8)
    Image.fromarray(f1[::-1]).save(os.path.join(ziel, "hand_ton.png"), optimize=True)
    nk = klein(nrm, fach)
    nk /= np.linalg.norm(nk, axis=2)[..., None]
    r = np.stack([nk[..., 0] * .5 + .5, nk[..., 1] * .5 + .5, np.clip(np.exp(klein(fuelle(fein, voll), fach)) * .5, 0, 1), klein(fuelle(rau, voll), fach)], -1)
    Image.fromarray((np.clip(r, 0, 1) * 255).round().astype(np.uint8)[::-1], "RGBA").save(os.path.join(ziel, "hand_relief.png"), optimize=True)
    print("Bildkante", round(mm), "mm,", round(kante / mm * 10, 1), "Bildpunkte je cm; Farbe", np.percentile(b[voll], (1, 50, 99)).round(3),
          "Neigung 99 %", round(float(np.degrees(np.arccos(np.percentile(nrm[voll][:, 2], 1)))), 1))
    return mitte


GRUNDHELL = .55     # Wert des Handrückens im Farbbild; der Shader teilt ihn wieder heraus
RELIEF_MM = 1.3     # Höhe je Einheit Helligkeit (log)

if __name__ == "__main__":
    import netz
    n = netz.baue()
    d = json.load(open(os.path.join(HIER, "uv.json")))
    assert d["kennung"] == S.kennung(n), "uv.json passt nicht zum Netz, bitte abwicklung.py laufen lassen"
    lauf(n, np.array(d["uv"]), sys.argv[1], sys.argv[2], int(sys.argv[3]) if len(sys.argv) > 3 else 1024)
