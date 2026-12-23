"""G-1 Schritt 3b: Kontakt- und Lückenmessung an den echten Laufzeitnetzen aus Kleiderprobe.cs. Blender nur im Hintergrund, nur CPU.

blender.exe -b --factory-startup -t 6 --python-exit-code 1 -P g1_kontakt_laufzeit.py -- STAMM AUSGABE.json [posen=ruhelage,gang,feder]
STAMM ist der Pfad ohne Endung, z. B. .../h_w1_g0. AUSGABE neu. Alle Angaben in mm, negativ heißt: so tief steckt die Stofffläche im Körper.
Gemessen an Eckpunkten und Dreiecksmitten des Stoffs sowie umgekehrt an den Eckpunkten der Haut gegen den Stoff. Vorzeichen: nächste
Fläche, Gegenprobe mit drei Strahlen (gerade Zahl Treffer = außen). Der Stoff wird wie im Shader an RumpfAb, BeinAb und BeinBis beschnitten.
Lücken: Bund = Oberteil bis Rockoberkante, Schuh = Schaftrand bis Strumpf, jeweils senkrechte Überdeckung und größter Spalt; Armloch,
Schulter und Kragen = offene Kanten des Oberteils oberhalb des Bundes, die nicht an Kopf- oder Handnetz grenzen.
"""
import json
import sys
import time
from pathlib import Path
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.dont_write_bytecode = True
D = Path(__file__).resolve().parent
sys.path.insert(0, str(D))
from g1_laufzeit import Probe  # noqa: E402
from g1_glb import MASSE  # noqa: E402

ARG = sys.argv[sys.argv.index("--") + 1:]
P = Probe(ARG[0])
WAHL = ARG[2].split(",") if len(ARG) > 2 else ["ruhelage", "gang", "feder"]
MASS = json.loads((MASSE / f"kleidmass_{P.id}.json").read_text(encoding="utf8"))
STRAHLEN = [Vector(x).normalized() for x in ((.31, .17, .93), (-.71, .43, .55), (.23, -.61, -.75))]


def baum(v, f):
    return BVHTree.FromPolygons(v.tolist(), f.tolist(), epsilon=0)


def innen(b, p):
    ja = 0
    for r in STRAHLEN:
        q, n = Vector(p), 0
        while n < 60:
            t = b.ray_cast(q, r)
            if t[0] is None:
                break
            n += 1
            q = t[0] + r * 1e-3
        ja += n % 2
    return ja >= 2


def messen(b, p, weit=60.):
    """Abstand mit Vorzeichen je Punkt, ohne Fläche in Reichweite: weit."""
    d = np.full(len(p), weit)
    for i, x in enumerate(p):
        o, n, _, a = b.find_nearest(x, weit)
        if o is not None:
            d[i] = -a if (Vector(x) - o).dot(n) < 0 and innen(b, x) else a
    return d


def proben(v, f):
    e = np.unique(f)
    return np.vstack([v[e], v[f].mean(1)])


def netz(name, pose, wahl=None):
    vs, fs, us, k = [], [], [], 0
    for i in P.flaechen(name):
        v, _ = P.stellen(name, i, pose)
        f, u = P.index(name, i), P.feld[f"{name}/{i}/uv2"]
        if wahl is not None and len(u):
            f = f[wahl(u[f][:, :, 1])]
        vs.append(v)
        fs.append(f + k)
        us.append(u if len(u) else np.zeros((len(v), 2)))
        k += len(v)
    return np.vstack(vs), np.vstack(fs), np.vstack(us)


schuh, bein, hemd, kleid = [n for n in (f"kleid:{x}" for x in (["riemenschuh", "wollstrumpf", "langhemd", "arbeitskleid"] if "_w" in P.id
                                                              else ["wendeschuh", "beinlinge", "leinenhemd", "wollkittel"]))]
kopfnetz = next(n for n in P.netze if n.startswith("koerper:") and n.endswith("_Kopf"))
UMFANG = 49
posen = [n for n in ["ruhelage"] + [f"gang{j}" for j in range(P.phasen)] + [f"feder{j}" for j in range(P.phasen)] if n.rstrip("0123456789") in WAHL]
paare, luecke = {}, {}
X0 = np.concatenate([P.feld[f"haut/{i}/v"][:, 0] for i in P.flaechen("haut")])


def merken(name, pose, d, p):
    i = int(d.argmin())
    e = paare.setdefault(name, dict(minimum=1e9))
    if d[i] < e["minimum"]:
        e.update(minimum=float(d[i]), pose=pose, ort=[round(float(c), 1) for c in p[i]])
    e["unter_0"] = max(e.get("unter_0", 0), int((d < 0).sum()))
    e.setdefault("je_pose", {})[pose] = round(float(d[i]), 2)


def spalt(name, pose, ueber, weite):
    e = luecke.setdefault(name, dict(ueberdeckung_min=1e9, spalt_max=-1e9))
    if ueber < e["ueberdeckung_min"]:
        e.update(ueberdeckung_min=float(ueber), pose_ueberdeckung=pose)
    if weite > e["spalt_max"]:
        e.update(spalt_max=float(weite), pose_spalt=pose)


uhr = time.time()
for pose in posen:
    hv, hf, _ = netz("haut", pose)
    kv, kf, _ = netz(kopfnetz, pose)
    haut = baum(np.vstack([hv, kv]), np.vstack([hf, kf + len(hv)]))
    # Rock und Hemd gegen Rumpf und Beine, Hände und Unterarme getrennt (arm_rock_betrag)
    rumpf = baum(hv, hf[~(np.abs(X0[hf]) > MASS["AermelAb"] * .7).all(1)])
    kl, kfl, kuv = netz(kleid, pose)
    he, hef, _ = netz(hemd, pose)
    be, bef, buv = netz(bein, pose, lambda y: (y.max(1) >= MASS["BeinAb"]) & (y.min(1) <= MASS["BeinBis"]))
    sc, scf, _ = netz(schuh, pose)
    ob, obf, ouv = netz("kleid:oberteil", pose, lambda y: y.max(1) >= MASS["RumpfAb"])
    bund = kl[UMFANG:2 * UMFANG]                       # erster Ring nach dem Umschlag
    # Rock ohne den Lederumschlag, der absichtlich unter das Oberteil greift
    unter = kfl[(kfl >= UMFANG).all(1)]
    p = proben(kl, unter)
    merken("rock_haut", pose, messen(rumpf, p), p)
    p = proben(he, hef[(hef >= UMFANG).all(1)])
    merken("hemd_haut", pose, messen(rumpf, p), p)
    p = proben(be, bef)
    merken("bein_haut", pose, messen(haut, p), p)
    sohle = MASS["Schuh"][-2][0]
    p = proben(sc, scf)
    merken("schuh_haut", pose, messen(haut, p), p)
    # Sichtbar wäre der Strumpf, der unterhalb des Schaftrands durch das Leder sticht (Rohr innen: je Seite Strahlen zur Fußachse)
    sb = baum(sc, scf)
    for z in (0, 1):
        ring = sc.reshape(2, -1, 25, 3)[z, :, :-1]
        eigen = np.unique(bef)
        q = be[eigen[buv[eigen, 0] * (1 - 2 * z) > 0]]               # nur das eigene Bein
        oben, unten_m = ring[0].mean(0), ring[1].mean(0)
        achse = np.linalg.svd(ring[0] - oben)[2][2]                # Normale der Schaftebene, zur Wade hin
        achse = achse * np.sign(achse @ (oben - unten_m))
        q = q[(np.linalg.norm(q - oben, axis=1) < 90) & ((q - oben) @ achse < -3)]
        d = np.full(len(q), 60.)
        for i, x in enumerate(q):
            ziel = oben + achse * min(0., (x - oben) @ achse)
            r = Vector(ziel - x)
            tr = sb.ray_cast(Vector(x) + r.normalized() * 1e-3, r.normalized(), r.length)
            d[i] = -tr[3] if tr[0] is not None else 1.
        if len(q):
            merken("strumpf_im_schuh", pose, d, q)
    # Stoff gegen Stoff: Hemd muss innen am Kleid liegen, Bein innen am Hemd. Vorzeichen umgekehrt: positiv = innen
    # Sichtbar wäre nur, was vom gezeichneten Oberteil unterhalb der Riemenoberkante nach außen durch den Rock sticht
    riemen = bund[:, 1].min() - 3
    unten_ob = obf[(ob[obf][:, :, 1] < riemen).all(1) & (ouv[obf][:, :, 1] < MASS["RumpfAb"] + .03).all(1)]
    for name, (pv, pf), (av, af) in (("oberteil_im_rock", (ob, unten_ob), (kl, kfl)), ("hemd_im_kleid", (he, hef), (kl, kfl)), ("bein_im_kleid", (be, bef), (kl, kfl)), ("bein_im_hemd", (be, bef), (he, hef))):
        b = baum(av, af)
        if not len(pf):
            continue
        q = proben(pv, pf)
        d = np.full(len(q), 60.)
        mitte = av[UMFANG:].reshape(-1, UMFANG, 3)
        for i, x in enumerate(q):
            o, n, _, a = b.find_nearest(x, 60.)
            if o is None:
                continue
            r = np.abs(mitte[:, 0, 1] - o[1]).argmin()
            m = mitte[r, :-1].mean(0)
            aussen = Vector((o[0] - m[0], 0, o[2] - m[2])).normalized()
            n = n if n.dot(aussen) >= 0 else -n
            # unterhalb des Saums des äußeren Stoffs gibt es kein Innen
            d[i] = a if (Vector(x) - o).dot(n) <= 0 or x[1] < o[1] - a * .7 else -a
        merken(name, pose, d, q)
    # Rock gegen Hände und Unterarme
    arm = np.where(np.abs(X0) > MASS["AermelAb"] * .7)[0]
    b = baum(kl, kfl)
    d = np.array([(lambda t: t[3] if t[0] is not None else 60.)(b.find_nearest(x, 60.)) for x in hv[arm]])
    merken("arm_rock_betrag", pose, d, hv[arm])
    # Lücken: Bundkante des Oberteils (Shadergrenze) gegen den Riemen
    ob_b = baum(ob, obf)
    weite = [(lambda t: t[3] if t[0] is not None else 60.)(ob_b.find_nearest(x, 60.)) for x in bund]
    kante = np.unique(obf[(ouv[obf][:, :, 1].min(1) <= MASS["RumpfAb"])])
    spalt("bund", pose, bund[:, 1].mean() - ob[kante, 1].mean(), max(weite))
    be_b = baum(be, bef)
    rand = sc.reshape(2, -1, 25, 3)[:, 0].reshape(-1, 3)
    weite = [(lambda t: t[3] if t[0] is not None else 60.)(be_b.find_nearest(x, 60.)) for x in rand]
    unten = np.unique(bef[(buv[bef][:, :, 1].min(1) <= MASS["BeinAb"])])
    spalt("schuh", pose, rand[:, 1].mean() - be[unten, 1].mean(), max(weite))

# Offene Kanten des Oberteils in Bindelage, verschweißt
v = np.vstack([P.feld[f"kleid:oberteil/{i}/v"] for i in P.flaechen("kleid:oberteil")]) * 1000
k, fs = 0, []
for i in P.flaechen("kleid:oberteil"):
    fs.append(P.index("kleid:oberteil", i) + k)
    k += len(P.feld[f"kleid:oberteil/{i}/v"])
_, erste, neu = np.unique(np.round(v / .02).astype(int), axis=0, return_index=True, return_inverse=True)
f = neu.ravel()[np.vstack(fs)]
w = v[erste]
kanten = {}
for a, b, c in f:
    for x, y in ((a, b), (b, c), (c, a)):
        if x != y:
            kanten[min(x, y), max(x, y)] = kanten.get((min(x, y), max(x, y)), 0) + 1
offen = np.array([(w[a] + w[b]) / 2 for (a, b), n in kanten.items() if n == 1])
kopf = np.vstack([P.feld[f"{kopfnetz}/{i}/v"] for i in P.flaechen(kopfnetz)]) * 1000
frei = [p for p in offen if p[1] > MASS["RumpfAb"] * 1000 and np.linalg.norm(kopf - p, axis=1).min() > 6]
luecke["oberteil_offene_kanten"] = dict(gesamt_ueber_bund=int((offen[:, 1] > MASS["RumpfAb"] * 1000).sum()) if len(offen) else 0, nicht_am_kopf=len(frei),
                                       orte=[[round(float(c), 1) for c in p] for p in frei[:12]])
aus = dict(id=P.id, gang=P.kopf["gang"], posen=len(posen), paare=paare, luecken=luecke, sekunden=round(time.time() - uhr, 1))
with open(ARG[1], "x", encoding="utf8") as d:
    json.dump(aus, d, indent=1, ensure_ascii=False)
print("KONTAKT", P.id, len(posen), "Posen", aus["sekunden"], "s")
for n, e in paare.items():
    print(f"  {n:16s} min {e['minimum']:7.2f}  Punkte<0 höchstens {e['unter_0']:4d}  {e['pose']} {e['ort']}  Ruhe {e['je_pose'].get('ruhelage')}")
for n, e in luecke.items():
    print("  LÜCKE", n, {a: (round(b, 1) if isinstance(b, float) else b) for a, b in e.items()})
