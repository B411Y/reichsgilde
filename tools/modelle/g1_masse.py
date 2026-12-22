"""G-1 Schritt 1 und 2: Bestand und Maße der Stufe-20-Körper, nur lesend.

Aufruf (numpy genügt, kein Blender):
  python tools/modelle/g1_masse.py <arbeitsordner> [id ...]
Schreibt <arbeitsordner>/<id>/lauf_<n>/bestand.json und masse.json, n ist die nächste freie Nummer.
Ohne id: alle acht Körper. Maße in Millimetern im Binderaum (Ruhepose mit seitlichen Armen):
x zur linken Körperseite, y hoch, z nach vorn. „_l“ ist immer die Seite der Gelenke *_l (x > 0).
"""
import hashlib
import json
import sys
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from g1_glb import Glb, FIGUREN, WURZEL, verschweissen, schnitt, ringe, huelle, umfang, strahlen, abstand, randringe  # noqa: E402

IDS = ["e_m1", "e_w1", "h_m1", "h_w1", "m_m1", "m_w1", "z_m1", "z_w1"]
# Höhen aus Koerperarten in Stadtansicht.Koerper.cs
HOEHE = {"m_m1": 1804, "m_w1": 1663, "e_m1": 1980, "e_w1": 1881, "h_m1": 1100, "h_w1": 1046, "z_m1": 1325, "z_w1": 1283}
ARM = ("upperarm", "lowerarm", "hand", "index", "middle", "pinky", "ring", "thumb")
BEIN = ("thigh", "calf", "foot", "ball")
RICHTUNGEN = 48  # wie KleiderNetz.SaumUmfang


def rund(x, n=1):
    if isinstance(x, dict):
        return {k: rund(v, n) for k, v in x.items()}
    if isinstance(x, (list, tuple, np.ndarray)):
        return [rund(v, n) for v in x]
    if isinstance(x, (float, np.floating)):
        return None if not np.isfinite(x) else round(float(x), n)
    return int(x) if isinstance(x, np.integer) else x


def kopfdatei(kid):
    return next((FIGUREN / "koepfe" / kid).glob("*_kopf_v6*.glb"))


def einpassung(q, p):
    """p = k * q + t. Körper- und Kopfdatei unterscheiden sich nur um Maß und Ort."""
    mq, mp = q.mean(0), p.mean(0)
    k = float(((q - mq) * (p - mp)).sum() / ((q - mq) ** 2).sum())
    t = mp - k * mq
    return k, t, float(np.linalg.norm(k * q + t - p, axis=1).max())


class Koerper:
    def __init__(self, kid):
        self.id = kid
        self.g = Glb(FIGUREN / f"koerper/{kid}.glb")
        g = self.g
        self.namen = g.gelenke()
        self.ort = {n: np.linalg.inv(m)[:3, 3] * 1000 for n, m in zip(self.namen, g.inverse())}
        netze = g.netze()
        self.rumpfname = next(n for n, (netz, _) in netze.items() if netz["primitives"][0].get("targets"))  # Achselformen
        v, f, w, haut, k = [], [], [], [], 0
        for p in netze[self.rumpfname][0]["primitives"]:
            x, d, b = self._teil(p)
            v.append(x)
            f.append(d + k)
            w.append(b)
            name = g.j["materials"][p["material"]]["name"]
            haut.append(np.full(len(d), not name.endswith(("_Hose", "_Brusttuch"))))
            k += len(x)
        self.v, self.f, self.w = np.vstack(v), np.vstack(f), np.vstack(w)
        self.fhaut = np.concatenate(haut)
        self.kv, self.kf, self.kw = verschweissen(*self._teil(netze[f"{kid}_Kopf"][0]["primitives"][0]))
        self.ohr = {}
        for n in netze:
            if "Elbenohr" in n:
                x, d, _ = self._teil(netze[n][0]["primitives"][0])
                x, d = verschweissen(x, d)
                # Der Netzname zählt aus Sicht des Betrachters. Maßgeblich ist x.
                self.ohr["l" if x[:, 0].mean() > 0 else "r"] = (x, d, n)
        # Bezug zur Kopfdatei über den linken Augapfel (gleiche Eckenfolge)
        self.kopf = Glb(kopfdatei(kid))
        km = self.kopf.netze()
        a, knoten = km[f"{kid}_Auge_L"]
        q = self.kopf.feld(a["primitives"][0]["attributes"]["POSITION"]) + np.array(knoten.get("translation", [0, 0, 0]))
        p = g.feld(netze[f"{kid}_Auge_L"][0]["primitives"][0]["attributes"]["POSITION"]) * 1000.
        self.km, self.kt, self.kfehler = einpassung(q.astype(float), p.astype(float))
        merk = next((FIGUREN / "koepfe" / kid).glob("*_merkmale.json"))
        self.zonen = {n: np.array(z) * self.km + self.kt for n, z in json.loads(merk.read_text(encoding="utf8"))["zonen"].items()}
        if not self.ohr:
            self._ohrmaske(km[f"{kid}_Kopf"][0])

    def _teil(self, p):
        g, a = self.g, p["attributes"]
        v = g.feld(a["POSITION"]).astype(float) * 1000
        f = g.feld(p["indices"]).reshape(-1, 3).astype(int)
        w = np.zeros((len(v), len(self.namen)))
        for s in "01":
            if "JOINTS_" + s in a:
                j, x = g.feld(a["JOINTS_" + s]), g.feld(a["WEIGHTS_" + s])
                for i in range(4):
                    np.add.at(w, (np.arange(len(v)), j[:, i]), x[:, i])
        return v, f, w

    def _ohrmaske(self, netz):
        """Ohrfläche aus den Ohrreglern der Kopfdatei (Größe und Abstehen)."""
        p = netz["primitives"][0]
        q = self.kopf.feld(p["attributes"]["POSITION"]) * self.km + self.kt
        weg = np.zeros(len(q))
        for name, ziel in zip(netz["extras"]["targetNames"], p["targets"]):
            if name in ("GR_ohr_groesse", "GR_ohr_abstehen"):
                weg = np.maximum(weg, np.linalg.norm(self.kopf.feld(ziel["POSITION"]), axis=1) * self.km)
        q = q[weg > .12 * weg.max()]
        d = np.array([((q - x) ** 2).sum(1).min() for x in self.kv])
        maske = d < .05 ** 2
        self.ohrmaske = maske
        for s, z in (("l", 1), ("r", -1)):
            f = self.kf[(maske[self.kf] & (self.kv[self.kf][:, :, 0] * z > 0)).all(1)]
            self.ohr[s] = (self.kv, f, self.id + "_Kopf (Bereich der Ohrregler)")

    def anteil(self, w, gruppe, seite=""):
        return w[:, [i for i, n in enumerate(self.namen) if n.split("_")[0] in gruppe and (not seite or n.endswith("_" + seite))]].sum(1)

    def ohne_arme(self):
        arm = self.anteil(self.w, ARM)
        f = self.f[arm[self.f].mean(1) < .5]
        return np.vstack([self.v, self.kv]), np.vstack([f, self.kf + len(self.v)])


def quer(v, f, punkt, normale, u, w, nahe=None, anzahl=RICHTUNGEN):
    """Querschnitt in der Ebene (u, w): w zeigt nach vorn. nahe: nur der Ring um diesen Punkt."""
    s = schnitt(v, f, punkt, normale)
    if not len(s):
        return None
    p = np.stack([s @ u, s @ w], 2)
    if nahe is not None:
        z = np.array([nahe @ u, nahe @ w])
        teile = [np.stack([r @ u, r @ w], 1) for r in ringe(s)]
        teile = [t for t in teile if umfang(huelle(t)) > 15]
        if not teile:
            return None
        p = min(teile, key=lambda t: np.linalg.norm((t.min(0) + t.max(0)) / 2 - z))
    h = huelle(p.reshape(-1, 2))
    lo, hi = h.min(0), h.max(0)
    m = (lo + hi) / 2
    return {"mitte": punkt + (m[0] - punkt @ u) * u + (m[1] - punkt @ w) * w, "breite": hi[0] - lo[0], "tiefe": hi[1] - lo[1],
            "vorn": hi[1], "hinten": lo[1], "umfang": umfang(h), "halbmesser": strahlen(h, m, anzahl)}


X, Y, Z = np.eye(3)


def waagrecht(v, f, y, **k):
    q = quer(v, f, np.array([0., y, 0.]), Y, X, Z, **k)
    return None if q is None else {"y": y, **q}


def fusslage(v, f, knoechel, ballen, z):
    """Fuß entlang der Linie Ferse–Zehenspitze messen. In der Bindepose ist er teils gestreckt (Elbin steht auf den Zehen).
    Ferse = hinterster Vorsprung der Rückkontur unterhalb der Wade. Profil: laengs ab Ferse, hoch über der Sohle, quer nach außen."""
    kontur = []
    for y in np.arange(4., 2.1 * knoechel[1], 2.):
        c = schnitt(v, f, np.array([0, y, 0.]), Y).reshape(-1, 3)
        if len(c):
            kontur.append(c[c[:, 2].argmin()])
    kontur = np.array(kontur)
    t = kontur[:, 2]
    # Vorsprung: darüber springt die Rückkontur wieder um mehr als 2 mm nach vorn
    i = next((i for i in range(1, len(t) - 1) if t[i] == t[:i + 1].min() and t[i + 1:].size and t[i] <= t[i + 1:i + 9].min()
              and t[i + 1:].max() > t[i] + 2), None)
    vorsprung = i is not None
    if not vorsprung:  # geneigtes Bein: hinterster Punkt gegenüber der Sehne vom Gelenk zur Fessel
        n = int(np.abs(kontur[:, 1] - knoechel[1]).argmin())
        s, q = kontur[-1, 1:] - kontur[n, 1:], kontur[n:, 1:] - kontur[n, 1:]
        i = n + int((q[:, 0] * s[1] - q[:, 1] * s[0]).argmax())
    ferse = kontur[i]
    p = v[np.unique(f)]
    p = p[p[:, 1] < 2.1 * knoechel[1]]
    zehen = p[p[:, 2].argmax()]
    r = zehen - ferse
    r[0] = 0
    r /= np.linalg.norm(r)
    laengs, hoch = r, np.array([0, r[2], -r[1]])
    ab = ferse @ laengs
    fuss = p[(p @ laengs > ab - 1) & (p @ hoch < max(ferse @ hoch, zehen @ hoch) + 40)]
    sohle = (fuss @ hoch).min()
    grenze = max(knoechel @ hoch, ferse @ hoch + 30) + 5
    aus = {"ferse": ferse, "zehen": zehen, "laenge": zehen @ laengs - ab, "streckung_grad": float(np.degrees(np.arcsin(-r[1]))), "ferse_als_vorsprung": vorsprung,
           "ferse_ueber_boden": float(ferse[1]), "knoechelgelenk": {"laengs": knoechel @ laengs - ab, "hoch": knoechel @ hoch - sohle}}
    profil = []
    for t in np.linspace(.02, .98, 25):
        x = (ab + t * aus["laenge"]) * laengs
        c = schnitt(v, f, x, laengs).reshape(-1, 3)
        c = c[c @ hoch < grenze]
        if len(c):
            profil.append({"laengs": t * aus["laenge"], "quer_innen": float((c[:, 0] * z).min()), "quer_aussen": float((c[:, 0] * z).max()),
                           "breite": float(np.ptp(c[:, 0])), "unten": float((c @ hoch).min() - sohle), "oben": float((c @ hoch).max() - sohle)})
    aus["profil"] = profil
    aus["groesste_breite"] = max(x["breite"] for x in profil)
    c = schnitt(v, f, ballen, laengs).reshape(-1, 3)
    c = c[c @ hoch < grenze]
    aus["ballen"] = {"laengs": ballen @ laengs - ab, "breite": np.ptp(c[:, 0]), "hoehe": (c @ hoch).max() - sohle,
                     "umfang": umfang(huelle(np.stack([c[:, 0], c @ hoch], 1)))}
    aus["auswaerts_grad"] = float(np.degrees(np.arctan2((ballen[0] - knoechel[0]) * z, (ballen - knoechel) @ laengs)))
    return aus


def messen(k):
    o, e = k.ort, 10. if HOEHE[k.id] > 1300 else 5.
    seiten = (("l", 1), ("r", -1))
    v, f = k.ohne_arme()
    boden = float(k.v[:, 1].min())
    scheitel = k.kv[k.kv[:, 1].argmax()]
    m = {"boden": {"y": boden}, "scheitel": {"ort": scheitel}, "hoehe": scheitel[1] - boden}

    # Kopfmaße: Kinn aus dem Mittelprofil um den Merkmalspunkt
    kinn = k.zonen["kinn"]
    s = schnitt(k.kv, k.kf, np.array([kinn[0], 0, 0]), X).reshape(-1, 3)
    vorn = s[(np.abs(s[:, 1] - kinn[1]) < .10 * k.km * 1.9) & (s[:, 2] > kinn[2] - 25)]
    unten = s[(s[:, 2] > kinn[2] - .18 * k.km) & (s[:, 1] < kinn[1] + 2) & (s[:, 1] > kinn[1] - .45 * k.km)]
    m["kinn"] = {"vorn": vorn[vorn[:, 2].argmax()], "unten": unten[unten[:, 1].argmin()], "merkmal": kinn}
    m["gesicht"] = {n: k.zonen[n] for n in ("augen", "nase", "mund", "stirn")}
    ku = m["kinn"]["unten"][1]

    ohren = {}
    for seite, z in seiten:
        x, d, name = k.ohr[seite]
        p = x[np.unique(d)]
        eintrag = {"netz": name, "oben": p[p[:, 1].argmax()], "unten": p[p[:, 1].argmin()], "vorn": p[p[:, 2].argmax()],
                   "hinten": p[p[:, 2].argmin()], "aussen": p[(p[:, 0] * z).argmax()], "masse_xyz": np.ptp(p, 0)}
        rand = x[max(randringe(d), key=len)]
        eintrag["ansatz_mitte"] = (rand.min(0) + rand.max(0)) / 2
        eintrag["ansatz_masse_xyz"] = np.ptp(rand, 0)
        eintrag["spitze"] = p[np.linalg.norm(p - eintrag["ansatz_mitte"], axis=1).argmax()] if "Elbenohr" in name else eintrag["oben"]
        ohren[seite] = eintrag
    m["ohr"] = ohren

    # Kopf in waagrechten Schnitten, ohne Ohren; dazu die Breite mit Ohren
    fk = k.kf if not hasattr(k, "ohrmaske") else k.kf[~k.ohrmaske[k.kf].all(1)]
    kopf = []
    for y in np.arange(ku - 2 * e, scheitel[1] - 1, 5.):
        q = waagrecht(k.kv, fk, y)
        if q is None:
            continue
        for sn, z in seiten:
            x, d, _ = k.ohr[sn]
            t = schnitt(x, d, np.array([0, y, 0]), Y).reshape(-1, 3)
            q["ohr_" + sn] = None if not len(t) else {"aussen": t[(t[:, 0] * z).argmax()], "vorn": t[t[:, 2].argmax()], "hinten": t[t[:, 2].argmin()]}
        kopf.append(q)
    stirn = [q for q in kopf if q["y"] > k.zonen["augen"][1]]
    m["kopfumfang_groesster_ueber_den_augen"] = max(stirn, key=lambda q: q["umfang"])

    # Rumpf
    beine = k.anteil(np.vstack([k.w, k.kw]), BEIN)
    ys = np.arange(o["calf_l"][1] + e, o["thigh_l"][1] + 6 * e, 2.)
    # Oberschenkel dürfen sich berühren. Erst ein gemeinsamer Ring über beide Seiten ist der Schritt.
    schritt = next(y for y in ys if any(r[:, 0].min() < -20 and r[:, 0].max() > 20 for r in ringe(schnitt(v, f, np.array([0, y, 0.]), Y))))
    m["schritt"] = {"y": float(schritt)}
    achsel = {}
    for seite, z in seiten:
        a, b = o["upperarm_" + seite], o["lowerarm_" + seite]
        zeile = []
        for x in np.arange(abs(a[0]) + .55 * abs(b[0] - a[0]), .35 * abs(a[0]), -2.):
            t = schnitt(k.v, k.f, np.array([z * x, 0, 0]), X)
            r = [q for q in ringe(t) if q[:, 1].max() > a[1] - .1 * HOEHE[k.id]]
            if r:
                q = max(r, key=lambda q: q[:, 1].max())
                zeile.append(q[q[:, 1].argmin()])
        zeile = np.array(zeile)
        steil = -np.diff(zeile[:, 1]) / 2.
        i = next(i for i in range(len(steil)) if steil[i] > 1)
        achsel[seite] = zeile[i]
    m["achsel"] = achsel
    ay = min(a[1] for a in achsel.values())
    rumpf = []
    for y in np.arange(np.ceil(schritt / e) * e, ku, e):
        q = waagrecht(v, f, y)
        if q:
            q["arme_ausgeschnitten"] = bool(y > ay - e)
            rumpf.append(q)
    # Unter der Achsel können hängende Oberarme in die Hülle geraten: ab dem Breitensprung gehört der Ring nicht mehr zum Rumpf.
    sprung = next((q["y"] for vor, q in zip(rumpf, rumpf[1:]) if q["y"] > o["spine_03"][1] and q["breite"] - vor["breite"] > .015 * HOEHE[k.id]), ay)
    frei = [q for q in rumpf if q["y"] < min(ay, sprung)]
    mitte = o["spine_02"][1] + .3 * (o["spine_03"][1] - o["spine_02"][1])

    def bester(menge, wert, name):
        i = max(range(len(menge)), key=lambda i: wert(menge[i]))
        m[name] = {**menge[i], "am_rand_des_suchbereichs": i in (0, len(menge) - 1)}

    bester([q for q in frei if q["y"] < o["spine_01"][1] + 2 * e], lambda q: q["umfang"], "huefte")
    # Bauch: vorderster Punkt mit Rückgang nach beiden Seiten; ohne eigene Wölbung die Höhe zwischen spine_01 und spine_02
    b = [q for q in frei if o["pelvis"][1] <= q["y"] <= mitte]
    spitzen = [q for i, q in enumerate(b) if 0 < i < len(b) - 1 and b[i - 1]["vorn"] <= q["vorn"] > b[i + 1]["vorn"]
               and q["vorn"] - max(min(x["vorn"] for x in b[:i]), min(x["vorn"] for x in b[i + 1:])) > 1]
    y0 = (o["spine_01"][1] + o["spine_02"][1]) / 2
    m["bauch"] = {**(max(spitzen, key=lambda q: q["vorn"]) if spitzen else min(b, key=lambda q: abs(q["y"] - y0))), "eigenes_maximum": bool(spitzen)}
    bester([q for q in frei if m["huefte"]["y"] < q["y"] < o["spine_03"][1]], lambda q: -q["umfang"], "taille")
    bester([q for q in frei if q["y"] >= mitte], lambda q: q["umfang"], "brust")
    bester([q for q in rumpf if o["clavicle_l"][1] < q["y"] < ku], lambda q: -q["umfang"], "hals_engste")
    m["hals"] = waagrecht(v, f, (o["neck_01"][1] + o["Head"][1]) / 2)
    w = k.v[np.unique(k.f[~k.fhaut])]
    m["waesche"] = {"hose_unten": w[w[:, 1] < o["spine_03"][1] - .1 * HOEHE[k.id]][:, 1].min(), "hose_oben": w[w[:, 1] < o["spine_02"][1] + .03 * HOEHE[k.id]][:, 1].max()}
    m["becken"] = waagrecht(v, f, o["pelvis"][1])
    m["schluesselbein"] = {}
    m["schulterlinie"] = {}
    alle_v, alle_f = np.vstack([k.v, k.kv]), np.vstack([k.f, k.kf + len(k.v)])
    for seite, z in seiten:
        a = o["clavicle_" + seite]
        t = schnitt(alle_v, alle_f, a, Y).reshape(-1, 3)
        t = t[np.abs(t[:, 0] - a[0]) < 8]
        m["schluesselbein"][seite] = {"gelenk": a, "haut_vorn": t[t[:, 2].argmax()]}
        linie = []
        for x in np.linspace(.3, 1.15, 18) * abs(o["upperarm_" + seite][0]):
            t = schnitt(alle_v, alle_f, np.array([z * x, 0, 0]), X).reshape(-1, 3)
            t = t[t[:, 1] < ku]
            linie.append(t[t[:, 1].argmax()])
        linie = np.array(linie)
        i, j = 6, 14  # von der Halsflanke bis über das Schultergelenk
        m["schulterlinie"][seite] = {"punkte": linie, "gefaelle_grad": np.degrees(np.arctan2(linie[i, 1] - linie[j, 1], abs(linie[j, 0] - linie[i, 0])))}

    # Arme quer zum Knochen
    m["ellbogen"], m["handgelenk"], m["hand"] = {}, {}, {}
    armprofil = {}
    for seite, z in seiten:
        fa = k.f[k.anteil(k.w, ARM, seite)[k.f].mean(1) > .35]
        a, b, c = (o[n + "_" + seite] for n in ("upperarm", "lowerarm", "hand"))
        reihe = []
        for name, p, q, ts in (("oberarm", a, b, np.arange(0, 1, .1)), ("unterarm", b, c, np.arange(0, 1.51, .05))):
            r = (q - p) / np.linalg.norm(q - p)
            wv = Z - (Z @ r) * r
            wv /= np.linalg.norm(wv)
            u = np.cross(r, wv)
            u = u if u[1] > 0 else -u
            for t in ts:
                x = p + t * (q - p)
                s = quer(k.v, fa, x, r, u, wv, nahe=x, anzahl=16)
                if s:
                    reihe.append({"abschnitt": name, "t": t, "gelenkachse": x, **s})
        armprofil[seite] = reihe
        unter = [s for s in reihe if s["abschnitt"] == "unterarm"]
        m["ellbogen"][seite] = unter[0]
        m["handgelenk"][seite] = min((s for s in unter if .75 <= s["t"] <= 1.1), key=lambda s: s["umfang"])
        m["hand"][seite] = max((s for s in unter if s["t"] > 1.1), key=lambda s: s["umfang"])
        m["hand"][seite]["laenge_ab_handgelenk"] = float((np.abs(k.v[:, 0]) * (k.v[:, 0] * z > 0)).max() - abs(m["handgelenk"][seite]["mitte"][0]))
        m["ellbogen"][seite]["laenge_oberarm"], m["handgelenk"][seite]["laenge_unterarm"] = np.linalg.norm(b - a), np.linalg.norm(c - b)

    # Beine und Füße
    for n in ("oberschenkel", "knie", "wade", "knoechel", "ferse", "ballen", "zehen", "fuss"):
        m[n] = {}
    beinprofil, fussprofil = {}, {}
    for seite, z in seiten:
        fb = k.f[k.anteil(k.w, BEIN, seite)[k.f].mean(1) > .5]
        kn, fu, ba = (o[n + "_" + seite] for n in ("calf", "foot", "ball"))
        reihe = [s for y in np.arange(np.ceil(.6 * fu[1] / 5) * 5, schritt, e) if (s := waagrecht(k.v, fb, y, anzahl=16))]
        beinprofil[seite] = reihe
        m["knie"][seite] = waagrecht(k.v, fb, kn[1], anzahl=16)
        m["oberschenkel"][seite] = max((s for s in reihe if s["y"] > kn[1]), key=lambda s: s["umfang"])
        m["wade"][seite] = max((s for s in reihe if fu[1] + .3 * (kn[1] - fu[1]) < s["y"] < fu[1] + .85 * (kn[1] - fu[1])), key=lambda s: s["umfang"])
        m["knoechel"][seite] = min((s for s in reihe if fu[1] * .95 < s["y"] < fu[1] + .45 * (kn[1] - fu[1])), key=lambda s: s["umfang"])
        m["knoechel"][seite]["gelenk"] = fu
        fuss = fusslage(k.v, fb, fu, ba, z)
        m["ferse"][seite], m["zehen"][seite] = fuss.pop("ferse"), fuss.pop("zehen")
        m["ballen"][seite] = {"gelenk": ba, **fuss.pop("ballen")}
        fussprofil[seite] = fuss.pop("profil")
        m["fuss"][seite] = fuss
    return m, {"rumpf": rumpf, "kopf_ohne_ohren": kopf, "arm": armprofil, "bein": beinprofil, "fuss": fussprofil}


# Feste Höhen der Menschenkleidung im heutigen Code (Datei und Zeile im BERICHT)
FEST = {False: {"rumpf_unten": 1095, "haut_verdeckt_unter": 1055, "hals_mitte": 1550, "brust_naht": 1418, "bein_unten": 79, "bein_oben": 680,
                "knie_reserve": 530, "saum": 545, "schuh_oben": 108},
        True: {"rumpf_unten": 1021, "haut_verdeckt_unter": 978, "hals_mitte": 1438, "bein_unten": 79, "bein_oben": 495,
               "knie_reserve": 494, "saum": 132, "schuh_oben": 108}}
STUETZEN = ("foot_l", "calf_l", "thigh_l", "spine_02", "spine_03", "clavicle_l", "Head")


def uebertragen(k, mensch):
    """Menschenhöhen abschnittsweise zwischen gleichnamigen Gelenken auf den Zielkörper legen. Nur Startwerte."""
    def leiter(x):
        return [0.] + [x.ort[n][1] for n in STUETZEN] + [x.kv[:, 1].max()]
    return {n: float(np.interp(y, leiter(mensch), leiter(k))) for n, y in FEST["_w" in k.id].items()}


def code_heute(k):
    """Was KleiderFeder.Form mit seinen festen Menschenmaßen an diesem Körper ergäbe."""
    frau, b = "_w" in k.id, k.ort["pelvis"]
    y = b[1] + (171 if frau else 182)
    rx, rz, dz = (124, 96, 32) if frau else (151, 118, 72)
    q = waagrecht(*k.ohne_arme(), y)
    saum = (132 if frau else 545) + .32 * (b[1] - (865 if frau else 928))
    return {"bund_y": y, "saum_y": saum, "bund_halbbreite": rx, "koerper_halbbreite": q["breite"] / 2, "luft_seite": rx - q["breite"] / 2,
            "luft_vorn": b[2] + dz + rz - q["vorn"], "luft_hinten": q["hinten"] - (b[2] + dz - rz)}


def vergleich(k, m, profil):
    """Menschen gegen Schnittdaten und feste Zahlen im Code: Soll (Kleid), Ist (Körper), Abstand."""
    frau = "_w" in k.id
    aus = {}
    s = json.loads((WURZEL / f"game/daten/schnitt_{k.id}.json").read_text(encoding="utf8"))
    p = np.array(s["Punkte"], float)
    d, *_ = abstand(p, *[np.vstack([k.v, k.kv]), np.vstack([k.f, k.kf + len(k.v)])])
    i = p[:, 1].argmax()
    j = d.argmin()
    aus["kopfschnitt_scheitel"] = {"schnitt": p[i, 1], "koerper": m["scheitel"]["ort"][1], "abstand": p[i, 1] - m["scheitel"]["ort"][1], "soll": 5 if frau else 4}
    aus["kopfschnitt_zur_haut"] = {"min": d.min(), "median": float(np.median(d)), "p95": float(np.percentile(d, 95)), "max": d.max(), "engste_ecke": p[j]}
    g = Glb(k.g.pfad)
    aus["gelenkfolge_wie_schnittdatei"] = s["Knochen"][:66] == g.gelenke()
    aus["koerperhoehe"] = {"code": HOEHE[k.id], "gemessen": m["hoehe"]}
    b = k.ort["pelvis"]
    y = b[1] + (171 if frau else 182)
    rx, rz, dz = (124, 96, 32) if frau else (151, 118, 72)
    q = waagrecht(*k.ohne_arme(), y)
    aus["bund"] = {"y": y, "code_halbbreite": rx, "koerper_halbbreite": q["breite"] / 2, "code_vorn": b[2] + dz + rz, "koerper_vorn": q["vorn"],
                   "code_hinten": b[2] + dz - rz, "koerper_hinten": q["hinten"]}
    aus["buendchen_x"] = {"code": 618 if frau else 682, "handgelenk": {n: abs(w["mitte"][0]) for n, w in m["handgelenk"].items()},
                          "handgelenk_gelenk": abs(k.ort["hand_l"][0])}
    aus["halsausschnitt_mitte_y"] = {"code": 1438 if frau else 1550, "halsgelenk": k.ort["neck_01"][1], "engste_stelle_hals": m["hals_engste"]["y"]}
    f = .91 if frau else 1
    hinten, vorn = (-146, 178 * .88 - 17) if frau else (-141, 178)
    aus["schuh"] = {"code_hinten": hinten, "ferse": {n: x[2] for n, x in m["ferse"].items()}, "code_vorn": vorn, "zehen": {n: x[2] for n, x in m["zehen"].items()},
                    "code_halbe_breite": 62 * f, "fuss_halbe_breite": {n: x["groesste_breite"] / 2 for n, x in m["fuss"].items()},
                    "code_schaft_y": 108, "knoechelgelenk_y": k.ort["foot_l"][1]}
    aus["knie"] = {"code_reserve_y": 494 if frau else 530, "kniegelenk_y": k.ort["calf_l"][1]}
    return aus


def bestand(k):
    g = k.g
    netze = {}
    for n, (netz, _) in g.netze().items():
        netze[n] = [{"material": g.j["materials"][p["material"]]["name"], "ecken": g.j["accessors"][p["attributes"]["POSITION"]]["count"],
                     "dreiecke": g.j["accessors"][p["indices"]]["count"] // 3, "gewichte_je_ecke": 8 if "JOINTS_1" in p["attributes"] else 4,
                     "formen": netz.get("extras", {}).get("targetNames", []) if p.get("targets") else []} for p in netz["primitives"]]
    ruhe, inv = g.ruhe(), g.inverse()
    folge = g.j["skins"][0]["joints"]
    fehler = max(np.abs(ruhe[j] @ inv[i] - np.eye(4)).max() for i, j in enumerate(folge))
    eltern = {c: n["name"] for n in g.knoten for c in n.get("children", [])}
    anim = [{"name": a["name"], "dauer_s": float(max(g.feld(s["input"]).max() for s in a["samplers"])),
             "bilder": int(max(len(g.feld(s["input"])) for s in a["samplers"])), "kanaele": len(a["channels"])} for a in g.j.get("animations", [])]
    koepfe = []
    for i in "1234":
        d = kopfdatei(k.id[:-1] + i)
        koepfe.append({"datei": d.relative_to(WURZEL).as_posix(), "sha256": hashlib.sha256(d.read_bytes()).hexdigest(), "bytes": d.stat().st_size})
    # Protokolleintrag nennt die Prüfsumme der abgenommenen Fassung
    summe = hashlib.sha256(g.pfad.read_bytes()).hexdigest()
    protokoll = [z for z in (WURZEL / "docs/assets/protokoll.csv").read_text(encoding="utf8").splitlines() if f"koerper/{k.id}.glb," in z[:80]]
    return {"id": k.id, "koerper": {"datei": g.pfad.relative_to(WURZEL).as_posix(), "sha256": summe, "bytes": g.pfad.stat().st_size,
                                    "im_protokoll_gleich": bool(protokoll) and summe in protokoll[0]},
            "einheit": "Datei in Metern, Maßstab der Knoten 1, y hoch, Blick nach +z", "hoehe_mm": float(k.kv[:, 1].max() - k.v[:, 1].min()),
            "hoehe_code_mm": HOEHE[k.id], "netze": netze, "materialien": [x["name"] for x in g.j["materials"]],
            "dreiecke_summe": sum(p["dreiecke"] for n in netze.values() for p in n), "animationen": anim,
            "kopfbezug": {"mm_je_einheit": k.km, "ort_mm": k.kt.tolist(), "restfehler_mm": k.kfehler}, "koepfe": koepfe,
            "bindung": {"groesste_abweichung_ruhe_mal_inverse": float(fehler), "anzahl": len(folge)},
            "gelenke": [{"nr": i, "name": g.knoten[j]["name"], "eltern": eltern.get(j), "ort_mm": rund(np.linalg.inv(inv[i])[:3, 3] * 1000, 2),
                         "inverse_bindematrix": [[round(float(x), 6) for x in z] for z in inv[i]]} for i, j in enumerate(folge)]}


def schreiben(pfad, obj):
    if pfad.exists():
        raise FileExistsError(pfad)
    pfad.write_text(json.dumps(obj, ensure_ascii=False, indent=1), encoding="utf8")


def main():
    ziel = Path(sys.argv[1])
    ids = sys.argv[2:] or IDS
    mensch = {s: Koerper("m_" + s + "1") for s in "mw"}
    for kid in ids:
        k = Koerper(kid)
        ordner = ziel / kid
        n = 1
        while (ordner / f"lauf_{n}").exists():
            n += 1
        ordner = ordner / f"lauf_{n}"
        ordner.mkdir(parents=True)
        b = bestand(k)
        b["gelenknamen_gleich_mensch"] = k.namen == mensch[kid[2]].namen
        schreiben(ordner / "bestand.json", b)
        m, profil = messen(k)
        aus = {"id": kid, "einheit": "mm", "raum": "Binderaum: x zur linken Körperseite, y hoch, z vorn. Halbmesser ab 0 = vorn über x+ (wie KleiderFeder.Grundrichtung). Umfang über die konvexe Hülle.",
               "quelle_sha256": b["koerper"]["sha256"], "gelenke": k.ort, "punkte": m, "profile": profil}
        if kid[0] == "m":
            aus["vergleich_schnittdaten"] = vergleich(k, m, profil)
        else:
            aus["startwerte_aus_menschenhoehen"] = uebertragen(k, mensch[kid[2]])
        aus["form_mit_heutigen_festwerten"] = code_heute(k)
        schreiben(ordner / "masse.json", rund(aus))
        print(kid, ordner, {n: round(float(m[n]["y"])) for n in ("schritt", "huefte", "bauch", "taille", "brust", "hals")}, flush=True)


if __name__ == "__main__":
    main()
