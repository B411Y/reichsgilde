"""G-1 Schritt 3c: abgenommene Haube und Gugel der Menschen (Sculta, kp1_bauen.py) auf den Kopf der Halblingin übertragen.

blender.exe -b --factory-startup -t 6 --python-exit-code 1 -P g1_kopf.py -- haube|gugel MENSCH ZIEL AUSGABE.json
MENSCH und ZIEL sind Stämme aus Kleiderprobe.cs (Haube: m_w1, Gugel: m_m1). AUSGABE neu, Format wie game/daten/schnitt_*.json.
Der Schnitt selbst kommt aus Sculta. Hier wird das gebundene Netz nur versetzt, damit Eckenfolge, Bindung und Muster erhalten bleiben:
Kopfraum über den Haarsitz, Schulterkragen über die Gelenke, danach gleicher Abstand zu Haut und Oberteil wie beim Menschen.
"""
import json
import os
import sys
from pathlib import Path
import numpy as np
from mathutils.bvhtree import BVHTree

sys.dont_write_bytecode = True
D = Path(__file__).resolve().parent
sys.path.insert(0, str(D))
from g1_laufzeit import Probe, unit  # noqa: E402
from g1_glb import Glb, FIGUREN  # noqa: E402
from g1_kopf_kontakt import karten, strip  # noqa: E402

ART, MENSCH, ZIEL, AUS = sys.argv[sys.argv.index("--") + 1:]
HAUBE = ART == "haube"
SITZ = {"m_m1": ((1., 1664., -7.), 1.05), "m_w1": ((0., 1534., -47.), .971), "h_w1": ((-2.4, 901.2, -19.3), .899)}   # Stadtansicht.Frisuren
M, H = Probe(MENSCH), Probe(ZIEL)
schnitt = json.loads((D.parents[1] / f"game/daten/schnitt_{M.id}.json").read_text(encoding="utf8"))
(lm, sm), (lh, sh) = SITZ[M.id], SITZ[H.id]
lm, lh, KLEIN = np.array(lm), np.array(lh), sh / sm


def netz(p, namen):
    v, f, k = [], [], 0
    for n in namen:
        for i in p.flaechen(n):
            x, _ = p.stellen(n, i, "ruhelage")
            v.append(x), f.append(p.index(n, i) + k)
            k += len(x)
    return np.vstack(v), np.vstack(f)


def baum(v, f):
    return BVHTree.FromPolygons(v.tolist(), f.tolist(), epsilon=0)


def abstand(b, p):
    d, n = np.full(len(p), 1e3), np.zeros((len(p), 3))
    for i, x in enumerate(p):
        o, fn, _, a = b.find_nearest(x.tolist())
        if o is None:
            continue
        r = x - np.array(o)
        s = 1. if r @ np.array(fn) >= 0 else -1.
        d[i], n[i] = s * a, (s * r / a if a > .5 else np.array(fn))
    return d, n


def haut(p):
    return netz(p, ["haut", f"koerper:{p.id}_Kopf"])


def gelenk(p):
    g = Glb(FIGUREN / f"koerper/{p.id}.glb")
    r = g.ruhe()
    return {k["name"]: r[j][:3, 3] * 1000 for j, k in enumerate(g.knoten) if k["name"] in ("Head", "neck_01", "spine_03", "upperarm_l")}


def stufe(t):
    t = np.clip(t, 0, 1)
    return t * t * (3 - 2 * t)


gm, gh = gelenk(M), gelenk(H)
fx = gh["upperarm_l"][0] / gm["upperarm_l"][0]


def uebertragen(p):
    kopf = (p - lm) * KLEIN + lh
    if HAUBE:
        return kopf
    # Kragen: Breite nach dem Schulterabstand, Höhe und Tiefe um die Schulter
    q = p - gm["upperarm_l"] * [0, 1, 1]
    fz = .5 * (fx + KLEIN)
    kragen = np.stack([q[:, 0] * fx * .94, q[:, 1] * fx + gh["upperarm_l"][1], q[:, 2] * fz + gh["upperarm_l"][2]], 1)
    w = stufe((p[:, 1] - (gm["neck_01"][1] - 35)) / 110)[:, None]
    return kragen * (1 - w) + kopf * w


p0, f = np.array(schnitt["Punkte"]), np.array(schnitt["Dreiecke"])
kette = np.array(schnitt["Kette"]).reshape(-1, 3)
sv, sf = haut(M)
soll, _ = abstand(baum(sv, sf), p0)
soll = np.where(soll > 0, soll, 0)
# Nahtpunkte liegen doppelt: gemeinsam bewegen
_, naht = np.unique(p0.round(2), axis=0, return_inverse=True)
naht = naht.ravel()
eck = np.vstack([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]])
paar = np.unique(np.sort(naht[eck], 1), axis=0)
paar = np.vstack([paar, paar[:, ::-1]])
nn = naht.max() + 1
zahl, grad = np.bincount(naht, minlength=nn), np.bincount(paar[:, 0], minlength=nn)


def glaetten(w, n):
    g = np.stack([np.bincount(naht, w[:, k], nn) for k in range(3)], 1) / zahl[:, None]
    for _ in range(n):
        s = np.stack([np.bincount(paar[:, 0], g[paar[:, 1], k], nn) for k in range(3)], 1) / np.maximum(grad, 1)[:, None]
        g = .5 * g + .5 * s
    return g[naht]


hv, hf = haut(H)
b_haut = [baum(hv, hf)]
if HAUBE:      # Köpfe 2 bis 4 der Reihe im selben Kopfraum, nur Schädel und Ohren
    for i in (2, 3, 4):
        k = f"{H.id[:-1]}{i}"
        g = Glb(FIGUREN / f"koepfe/{k}/{k}_kopf_v6.glb")
        q = next(m for n, (m, _) in g.netze().items() if n.endswith("_Kopf"))["primitives"][0]
        x = g.feld(q["attributes"]["POSITION"]).astype(float) * 100 * sh + lh
        fk = g.feld(q["indices"]).reshape(-1, 3)
        b_haut.append(baum(x, fk[(x[fk][:, :, 1] > lh[1] - 60).all(1)]))
ov, of = netz(H, ["kleid:oberteil"])
PLATZ = {}
for i, k in enumerate(H.feld["kleid:oberteil/skinb"]):
    PLATZ.setdefault(H.kopf["knochen"][k], []).append(i)
b_ober = baum(ov, of)
p = uebertragen(p0)
UNTEN = 4.5 if HAUBE else 4.
HAARLUFT = 9.     # so weit darf der Haubenrand für das Randhaar höchstens nach außen (mm)
ziel = np.maximum(soll * KLEIN, UNTEN)
if not HAUBE:      # Kragen: liegt auf dem Oberteil auf, nicht dachartig ab
    ziel = np.where(p[:, 1] < gh["neck_01"][1] + 8, np.minimum(ziel, 11.), ziel)
HAUBE_MASKE = np.ones(len(p), bool) if HAUBE else p[:, 1] >= gh["neck_01"][1] + 8
for lauf in range(40):
    d, n = min((abstand(b, p) for b in b_haut), key=lambda e: e[0].min()) if len(b_haut) == 1 else (None, None)
    if d is None:
        alle = [abstand(b, p) for b in b_haut]
        w = np.argmin([a[0] for a in alle], 0)
        d, n = np.array([alle[k][0][i] for i, k in enumerate(w)]), np.array([alle[k][1][i] for i, k in enumerate(w)])
    # In den ersten Läufen den Abstand des Menschen herstellen, danach nur noch Engstellen öffnen
    fehl = np.clip(ziel - d, -6, 12) * ((soll < 35) | (~HAUBE_MASKE)) if lauf < 14 else np.maximum(np.minimum(ziel, UNTEN) - d, 0)
    schub = n * fehl[:, None]
    do, no = abstand(b_ober, p)
    eng = np.where((do < 3.) & (do > -30), 3. - do, 0)
    schub = np.where((eng > fehl)[:, None], no * eng[:, None], schub)
    p = p + glaetten(schub, 3 if lauf < 14 else (1 if lauf < 32 else 0)) * (.6 if lauf < 14 else 1.)
if HAUBE:
    # Ohrfalten täuschen den Abstand zur nächsten Fläche: übrige Schnitte mit Ohr und Randhaar suchen und dort nach außen öffnen
    haare = []
    for nr in range(1, 11):
        for i, r in karten(FIGUREN / f"frisuren/karten/hw{nr:02d}.karte.gz"):
            haare.append(baum(r * 1000 * sh + lh, strip(r)))
    vorher = p.copy()
    kappe = schnitt["Teile"]["Saum"]                 # Dreiecke davor: Haube und Saum, danach die beiden Bänder
    rand = p[np.unique(f[:kappe]), 1].min()
    band = np.setdiff1d(np.unique(f[kappe:]), np.unique(f[:kappe]))
    haengt = np.zeros(len(p))                        # vom Ansatz am Saum zum losen Ende
    haengt[band] = stufe((rand + 4 - p[band, 1]) / 22)
    for lauf in range(80):
        c = baum(p, f)
        haut_f = sorted({a for b in b_haut for a, _ in c.overlap(b)})
        haar_a = {a for b in haare for a, _ in c.overlap(b)}
        haar_f = sorted(a for a in haar_a if a < kappe)
        if len(haar_a) > len(haar_f) and lauf < 26:   # Bänder hängen geschlossen hinter dem Nackenhaar
            p = p + np.outer(haengt, [0, 0, -.5])
        if not haut_f and not haar_f:
            break
        weg = np.zeros(len(p))
        weg[np.unique(f[haar_f])] = .6 * (np.linalg.norm(p - vorher, axis=1)[np.unique(f[haar_f])] < HAARLUFT) if haar_f else 0
        if haut_f:
            weg[np.unique(f[haut_f])] = 1.
        r = (p - lh) * [1, .15, 1]
        schub = unit(r) * weg[:, None]
        p = p + np.where((weg > 0)[:, None], glaetten(schub, 0), glaetten(schub, 3) * 1.5) * (haengt == 0)[:, None]
    print("Ohr und Haar geöffnet nach", lauf, "Läufen, Rest", len(haut_f), len(haar_f), "größter Weg", "Bänder", len(haar_a) - len(haar_f), np.linalg.norm(p - vorher, axis=1).max().round(1))
def fallen(p, frei, b_haut0, b_ober):
    """Kragen als Stoff auf die Schultern sinken lassen: Schwere, feste Kantenlängen, Anschlag an Haut und Oberteil."""
    g = np.stack([np.bincount(naht, p[:, k], nn) for k in range(3)], 1) / zahl[:, None]
    m = np.bincount(naht, frei, nn) / zahl
    k = np.unique(np.sort(paar, 1), axis=0)
    # Querkanten halten die Fläche glatt
    nachb = [set() for _ in range(nn)]
    for a, b in k:
        nachb[a].add(b), nachb[b].add(a)
    quer = np.array(sorted({(min(a, b), max(a, b)) for z in range(nn) for a in nachb[z] for b in nachb[z] if a != b and b not in nachb[a]}))
    lang0 = np.linalg.norm(g[k[:, 0]] - g[k[:, 1]], axis=1)
    lang1 = np.linalg.norm(g[quer[:, 0]] - g[quer[:, 1]], axis=1)
    vor = g.copy()
    beweg = np.flatnonzero(m > 0)
    for lauf in range(260):
        neu = g + (g - vor) * .9 * m[:, None] + np.array([0, -.25, 0]) * m[:, None]
        vor = g
        for _ in range(8):
            for kk, ll, steif in ((k, lang0, 1.), (quer, lang1, .25)):
                r = neu[kk[:, 1]] - neu[kk[:, 0]]
                l = np.maximum(np.linalg.norm(r, axis=1), 1e-6)
                ma, mb = m[kk[:, 0]], m[kk[:, 1]]
                c = r * (steif * (l - ll) / l / np.maximum(ma + mb, 1e-6))[:, None]
                z = np.zeros((nn, 3))
                for a in range(3):
                    z[:, a] = np.bincount(kk[:, 0], c[:, a] * ma, nn) - np.bincount(kk[:, 1], c[:, a] * mb, nn)
                anz = np.bincount(kk.ravel(), minlength=nn)
                neu = neu + 1.4 * z / np.maximum(anz, 1)[:, None]
        for b in (b_ober, b_haut0):
            d, n = abstand(b, neu[beweg])
            tief = np.where((d < 4.5) & (d > -35), 4.5 - d, 0)
            neu[beweg] += n * tief[:, None]
            vor[beweg] = np.where((tief > 0)[:, None], neu[beweg] - .3 * (neu[beweg] - vor[beweg]), vor[beweg])   # Reibung
        g = neu
    return g[naht]


v = p
neu = dict(schnitt)
if not HAUBE:
    # Die Schultern fallen steiler ab als beim Mann: Der Kragenrand übernimmt anteilig die Bindung des Oberteils darunter
    og = []
    for i in H.flaechen("kleid:oberteil"):
        q = f"kleid:oberteil/{i}/"
        je = len(H.feld[q + "b"]) // len(H.feld[q + "v"])
        b, w = H.feld[q + "b"].reshape(-1, je), H.feld[q + "w"].reshape(-1, je)
        g = np.zeros((len(b), len(schnitt["Knochen"])))
        for j in range(je):
            for z, name in enumerate(schnitt["Knochen"]):
                treffer = np.isin(b[:, j], PLATZ.get(name, []))
                g[treffer, z] += w[treffer, j]
        og.append(g)
    og = np.vstack(og)
    og /= np.maximum(og.sum(1, keepdims=True), 1e-9)
    bi, gw = np.array(schnitt["Bindung"]), np.array(schnitt["Gewicht"])
    alle = np.zeros((len(v), len(schnitt["Knochen"])))
    np.add.at(alle, (np.arange(len(v))[:, None], bi), gw)
    ruhig = alle[:, [i for i, n in enumerate(schnitt["Knochen"]) if n.startswith("Gugel")]].sum(1)
    anteil = stufe((np.abs(v[:, 0]) - 55) / 50) * stufe((gh["neck_01"][1] + 50 - v[:, 1]) / 40) * (1 - ruhig)
    nah = np.array([np.argsort(((ov - x) ** 2).sum(1))[:10] for x in v])
    ziel_g = og[nah].mean(1)
    for _ in range(3):
        ziel_g = np.stack([glaetten(ziel_g[:, z:z + 3] if z + 3 <= ziel_g.shape[1] else np.pad(ziel_g[:, z:], ((0, 0), (0, z + 3 - ziel_g.shape[1]))), 2) for z in range(0, ziel_g.shape[1], 3)], 1).reshape(len(v), -1)[:, :ziel_g.shape[1]]
    misch = alle * (1 - anteil[:, None]) + ziel_g * anteil[:, None]
    ord4 = np.argsort(-misch, 1)[:, :4]
    g4 = np.take_along_axis(misch, ord4, 1)
    g4 /= g4.sum(1, keepdims=True)
    neu["Bindung"], neu["Gewicht"] = ord4.tolist(), g4.round(5).tolist()
if not HAUBE:
    # In der Bindepose stehen die Arme ab, der Kragen läge auf ihnen. Darum fällt er in der Gangpose und geht danach zurück in die Bindepose.
    POSE = "gang0"
    knochen = [H.kopf["knochen"].index(n) if n in H.kopf["knochen"] else -1 for n in schnitt["Knochen"]]
    ruhe, jetzt = H._m(H.feld["ruhelage/pose"]), H._m(H.feld[POSE + "/pose"])
    mk = np.stack([jetzt[k] @ np.linalg.inv(ruhe[k]) if k >= 0 else np.eye(4) for k in knochen])
    mk[:, :3, 3] *= 1000
    b4, w4 = np.array(neu["Bindung"]), np.array(neu["Gewicht"])
    mp = (mk[b4] * w4[..., None, None]).sum(1)
    steht = (mp[:, :3, :3] @ v[..., None])[..., 0] + mp[:, :3, 3]

    def stehend(namen):
        vs, fs, k = [], [], 0
        for n in namen:
            for i in H.flaechen(n):
                x, _ = H.stellen(n, i, POSE)
                vs.append(x), fs.append(H.index(n, i) + k)
                k += len(x)
        return baum(np.vstack(vs), np.vstack(fs))
    zipfel = np.unique(f[schnitt["Teile"]["Saum"]:])
    frei = stufe((gh["neck_01"][1] + 22 - v[:, 1]) / 28)
    frei[zipfel] = 0
    steht = fallen(steht, frei, stehend(["haut", f"koerper:{H.id}_Kopf"]), stehend(["kleid:oberteil"]))
    zurueck = np.linalg.inv(mp)
    v = np.where((frei > 0)[:, None], (zurueck[:, :3, :3] @ steht[..., None])[..., 0] + zurueck[:, :3, 3], v)
fn = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
nr = np.zeros((nn, 3))
for k in range(3):
    np.add.at(nr, naht[f[:, k]], fn)
nr = unit(nr)[naht]
# Umschlagkanten haben im Schnitt der Menschen eigene Normalen: Abweichung vom Netz übernehmen
fa = np.cross(p0[f[:, 1]] - p0[f[:, 0]], p0[f[:, 2]] - p0[f[:, 0]])
na = np.zeros((nn, 3))
for k in range(3):
    np.add.at(na, naht[f[:, k]], fa)
na, alt = unit(na)[naht], np.array(schnitt["Normalen"])
nr = unit(nr + (alt - na))
neu["Punkte"] = v.round(3).tolist()
neu["Normalen"] = nr.round(6).tolist()
if len(kette):
    # Kettenglieder gehen mit den nächsten Punkten des Zipfels
    vs = v - p0
    neu["Kette"] = [(k + vs[np.argsort(np.linalg.norm(p0 - k, axis=1))[:8]].mean(0)).round(1).tolist() for k in kette]
Path(AUS).open("x", encoding="utf8", newline="\n").write(json.dumps(neu, separators=(",", ":")))
d = np.min([abstand(b, v)[0] for b in b_haut], 0)
m = v[f].mean(1)
dm = np.min([abstand(b, m)[0] for b in b_haut], 0)
do = abstand(b_ober, v)[0]
print(f"SCHNITT {ART} {H.id}: Haut Ecken min {d.min():.1f} mm, Flächenmitten min {dm.min():.1f} mm, unter 2 mm {int((d < 2).sum())}/{int((dm < 2).sum())}; "
      f"Oberteil min {do[do > -30].min():.1f} mm; Kante größte Streckung {np.max(np.linalg.norm(v[f[:, 0]] - v[f[:, 1]], axis=1) / np.maximum(np.linalg.norm(p0[f[:, 0]] - p0[f[:, 1]], axis=1), 1)):.2f}; Mensch Haut min {abstand(baum(sv, sf), p0)[0].min():.1f}")
