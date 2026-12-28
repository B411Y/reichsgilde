# Wohnstuben aller vier Völker, Stufe 1: Über der Haube stand noch der alte graue Schornstein, ein Teil von „Raum“
# (KA-1 Elben und Halblinge, KA-2 Menschen und Zwerge, 28.12.2026).
# Er wandert in den eigenen Knoten „Haubenhals“; dem gibt das Spiel den Stoff der Haube (Stadtansicht.Kamin.cs).
# Der Umriss des Halses sind die oberen Kanten der Haube selbst (Ort und Normale): an der Naht steht er nirgends vor, an gerundeten Ecken rundet
# er mit. Nach oben tritt er über VOR_AB um 3 mm heraus: weiter oben liegt der Schornstein des Außenmodells genau in der Ebene der Haube und
# schien sonst als grauer Stein durch. Sonst bleibt die Form des alten Schornsteins (Hoehe, Tiefe).
# Ausnahme Elben vorn: dort greift der Hals 12 mm buendig unter die Naht und liest 0,0028 tiefer im Blatt (SCHUB, UEBERGRIFF unten).
# Er ist eine undurchsichtige Fläche (game/assets/shader/haubenhals.gdshader). UV liest ruhige Stellen desselben Blatts, UV2 die Stelle der Haube
# an derselben Kante. An der Naht zeigt der Hals dieselbe Stelle wie die Haube und blendet über FAHNE in die ruhige Stelle über: COLOR_0.r ist das
# Gewicht, COLOR_0.g / 10 der Weg im Blatt von der Kante der Haube abwärts (gespiegelt). So läuft der Stoff der Haube über die Naht, ohne
# Spiegelbild und ohne gerade Grenze. An UV2 nimmt das Spiel auch die Verdeckung (AO), denn neben den Flächen der Haube ist sie im Blatt schwarz.
# Bei den Zwergen bleibt der Hals dunkler Stein, mit einer Lagerfuge an der Naht (Übergang nur 2 cm).
# In Mensch Grundform 3 und Zwerg Grundform 1 und 3 reichten die Seiten des alten Schornsteins ab 60 cm über der Naht bis zur Wand (70 cm
# hinter der Feuermitte): so tief sind dort auch die Seiten des Halses.
# Kein neues Bild. Ein zweiter Lauf ändert nichts.  Braucht NumPy.
#   python hals.py <wohnhaus_{elb,halbling,mensch,zwerg}_s1_g*_innen.glb> [...]
import os, re, sys
import numpy as np
from stuben import Glb

MODELLE = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'game', 'assets', 'modelle', 'innen', 'kamine')

VOR, HINTEN, HALB = 0.12, -0.48, 0.35   # Vorderseite, Rueckseite und halbe Breite, wie die Oberkante der Haube (m ab Feuermitte)
# Oberkante der Haube in der Stube (m), dann je Seite (Anfang, Ende, von, bis, je m, Art) der Stelle im Blatt für den Hals.
# „Anfang -> Ende“ läuft vorn von -quer nach +quer, an den Seiten von hinten nach vorn (links) bzw. von vorn nach hinten (rechts).
#   "spiegel"  u quer, v nach oben, hin und her (Elben: dort fällt die Umkehr nicht auf)
#   "quer"     um 90 Grad gedreht: v quer, u nach oben; die Strecke ist so lang, dass im Bild keine Spiegelachse liegt (Putz)
#   "lagen"    u quer, v nach oben, jede Lage neu von vorn: gleiche Richtung der Maserung, Fuge wie bei Mauerwerk (Zwergenstein)
# FAHNE: über diese Höhe blendet der Stoff der Naht aus. HAUBE_JE: v je m, mit dem die Haube selbst je Seite abwärts läuft.
VOR_IHR, VOR_AB = 0.003, 0.12      # so weit steht der Hals ab dieser Höhe über der Naht vor dem Umriss der Haube (m)


def putz(u_breit, v_von, u_bis=0.890, je=0.230):
    return (v_von, v_von + u_breit, 0.010, u_bis, je, "quer")


def mensch(v_quer, u_bis):
    return {name: putz(b, v_quer, u_bis) for name, b in (("vorn", 0.128), ("links", 0.110), ("rechts", 0.110))}


BLATT = {
    # Elben vorn: ruhige Steinfläche in ungefähr derselben Dichte wie die Seiten (die Ranken an den Ecken blenden mit dem Saum aus)
    "elb": (2.30, {
        "vorn": (0.400, 0.525, 0.380, 0.598, 0.187, "spiegel"),
        "links": (0.7048, 0.8167, 0.0017, 0.330, 0.187, "spiegel"),
        "rechts": (0.4631, 0.5990, 0.3743, 0.600, 0.187, "spiegel"),
    }),
    "halbling": (2.15, {"vorn": putz(0.161, 0.012), "links": putz(0.138, 0.012), "rechts": putz(0.138, 0.012)}),
    # Menschen: die große Putzfläche im Ton der Haube; Grundform 1 hat einen eigenen, höheren Kamin, der 23 cm weiter nach hinten reicht
    "mensch": (2.15, mensch(0.565, 0.550)),
    "mensch_s1_g1": (2.85, mensch(0.555, 0.890)),
    # Zwerge: eine ruhige Steinfläche ohne Fugen, Bänder und Nieten, in Lagen
    "zwerg": (2.15, {
        "vorn": (0.800, 0.972, 0.465, 0.620, 0.240, "lagen"),
        "links": (0.800, 0.916, 0.465, 0.620, 0.240, "lagen"),
        "rechts": (0.856, 0.972, 0.465, 0.620, 0.240, "lagen"),
    }),
}
FAHNE = {"elb": 0.12, "halbling": 0.12, "mensch": 0.12, "mensch_s1_g1": 0.12, "zwerg": 0.02}
# Nur Elb vorn: die Oberkante der Haube liegt 3 Pixel im Randfuellstreifen des Blatts (Insel ab Zeile 16, Kante bei 12,9), das stand als
# gestrichelte Querlinie an der Naht. SCHUB: so viel tiefer im Blatt liest der Hals dort (v). UEBERGRIFF: so weit greift er dafuer buendig
# unter die Naht, UEBER_VOR davor (m).
SCHUB = {("elb", "vorn"): 0.0028}
UEBERGRIFF, UEBER_VOR = {("elb", "vorn"): 0.012}, 0.0006
HAUBE_JE = {"elb": {"vorn": 0.272, "links": 0.187, "rechts": 0.187}, "halbling": 0.228, "mensch": 0.290, "mensch_s1_g1": 0.280, "zwerg": 0.240}
KAMINE = {"elb": ("elb", "Haube_Stufe_1"), "halbling": ("halbling", "Haube_Stufe_1"), "mensch": ("mensch", "Kamin_Mensch"),
          "mensch_s1_g1": ("mensch_s1_g1", "Kamin_Mensch_S1_G1"), "zwerg": ("zwerg", "Haube_Stufe_1")}


def pendel(weg, lang):
    "0 -> lang -> 0 -> ... (Dreiecksschwingung)"
    t = weg % (2 * lang)
    return t if t <= lang else 2 * lang - t


def abschnitte(seite, hoch):
    "Streifen einer Seite als (h_unten, h_oben, v bzw. u unten, dasselbe oben); an jeder Umkehr und Lage wird geteilt."
    a0, a1, von, bis, je, art = seite
    lang, h = (bis - von) / je, 0.0
    while h < hoch - 1e-6:
        naechste = min(hoch, (int(h / lang + 1e-6) + 1) * lang)
        if art == "lagen":
            start = int(h / lang + 1e-6) * lang
            yield h, naechste, von + je * (h - start), von + je * (naechste - start)
        else:
            yield h, naechste, von + je * pendel(h, lang), von + je * pendel(naechste, lang)
        h = naechste


def haubenkanten(blatt, vorn):
    "Obere Kanten der Haube vorn und an den Seiten: je Kante zwei Ecken (x, z im Kaminraum, Normale, Stelle im Blatt) und ihre Seite"
    datei, knoten = KAMINE[blatt]
    g = Glb(os.path.join(MODELLE, "kamin_%s.glb" % datei))
    p = g.j["meshes"][g.knoten[knoten]["mesh"]]["primitives"][0]
    orte = g.werte(p["attributes"]["POSITION"]).astype(float) + g.lage(knoten)
    normalen = g.werte(p["attributes"]["NORMAL"]).astype(float)
    uv = g.werte(p["attributes"]["TEXCOORD_0"]).astype(float)
    oben = orte[:, 1] > orte[:, 1].max() - 0.001
    kanten = {}
    for drei in g.werte(p["indices"]).astype(int).reshape(-1, 3):
        e = [i for i in drei if oben[i]]
        if len(e) != 2:
            continue
        a, b = e
        mitte = (orte[a] + orte[b]) / 2
        if abs(mitte[0]) < 0.335 and mitte[2] < vorn - 0.015:       # Rückseite und Inneres
            continue
        n = normalen[a] + normalen[b]
        if np.linalg.norm(orte[a] - orte[b]) < 1e-4 or np.hypot(n[0], n[2]) < 0.5:
            continue
        seite = "vorn" if abs(n[2]) >= abs(n[0]) else ("links" if n[0] < 0 else "rechts")
        schluessel = tuple(sorted((tuple(orte[a].round(4)), tuple(orte[b].round(4)))))
        kanten[schluessel] = (seite, [(np.array([orte[i][0], orte[i][2]]), normalen[i], uv[i]) for i in (a, b)])
    assert {s for s, _ in kanten.values()} == {"vorn", "links", "rechts"}, (blatt, len(kanten))
    return list(kanten.values())


def umbauen(pfad):
    volk, form = re.search(r"wohnhaus_(elb|halbling|mensch|zwerg)_s1_g(\d)_innen\.glb$", pfad.replace("\\", "/")).groups()
    g = Glb(pfad)
    if "Haubenhals" in g.knoten:
        return 0
    blatt = "mensch_s1_g1" if (volk, form) == ("mensch", "1") else volk
    vor_k, hinten_k = (0.28, -0.71) if blatt == "mensch_s1_g1" else (VOR, HINTEN)
    naht, seiten = BLATT[blatt]
    feuer, licht = g.lage("Feuer_Herd"), g.lage("Licht_Herd")
    rx = 1.0 if licht[0] > feuer[0] else -1.0                    # vom Feuer zum Raum (x)
    quer = -rx * (-1.0 if form in "23" else 1.0)                 # +x des Kamins entlang z; gespiegelte Stuben umgedreht

    # 1. Den Schornstein aus „Raum“ nehmen
    weg, hoch = 0, 0.0
    tief = {}                                                    # je Seite (x): (hinterste Stelle, ab Höhe über der Naht)
    for p in g.j["meshes"][g.knoten["Raum"]["mesh"]]["primitives"]:
        ecken = g.werte(p["attributes"]["POSITION"]).astype(float) + g.lage("Raum")
        drei = g.werte(p["indices"]).astype(np.int64).reshape(-1, 3)
        e = ecken[drei]
        vor, q = (e[:, :, 0] - feuer[0]) * rx, e[:, :, 2] - feuer[2]
        saeule = ((vor > hinten_k - 0.011) & (vor < vor_k + 0.01) & (np.abs(q) < HALB + 0.01) & (e[:, :, 1] > naht - 0.01)).all(1)
        # Seiten des Schornsteins, die weiter nach hinten reichen als die Haube
        for x in (-HALB, HALB):
            rest = ((np.abs(q * quer - x) < 0.011) & (e[:, :, 1] > naht - 0.01) & (vor < vor_k + 0.01)).all(1) & (vor.min(1) < hinten_k - 0.011)
            if rest.any():
                tief[x] = (float(vor[rest].min()), float(e[rest, :, 1].min()) - naht)
                hoch = max(hoch, float(e[rest, :, 1].max()))
                saeule |= rest
        if not saeule.any():
            continue
        g.neu[p["indices"]] = drei[~saeule].reshape(-1, 1)
        weg += int(saeule.sum())
        hoch = max(hoch, float(e[saeule, :, 1].max()))
    assert weg >= 18 and hoch > naht + 1, (pfad, weg, hoch)

    # 2. Über der Haube als eigener Knoten: vorn und die beiden Seiten, hinten offen wie bisher
    def ort(k, h):
        vor = VOR_IHR * min(1.0, h / VOR_AB)
        kx = k[0] + (np.sign(k[0]) * vor if abs(k[0]) > 0.3 else 0.0)
        kz = k[1] + (vor if k[1] > vor_k - 0.011 else 0.0)
        return np.array([feuer[0] + kz * rx, naht + h, feuer[2] + kx * quer])

    def normale(m, h):
        "An der Naht die Normale der Haube, darüber senkrecht"
        v = np.array([m[2] * rx, m[1] if h < 1e-6 else 0.0, m[0] * quer])
        return v / np.linalg.norm(v)

    orte, normalen, uvs, uv2, farben, ind = [], [], [], [], [], []

    def viereck(punkte, aussen):
        erste = len(orte)
        for o, n, u, u2, gewicht, weg_im_blatt in punkte:
            orte.append(o), normalen.append(n), uvs.append(u), uv2.append(u2), farben.append([gewicht, weg_im_blatt * 10, 0, 1])
        for drittel in ((0, 2, 3), (0, 3, 1)):
            drittel = [erste + i for i in drittel]
            p = [orte[i] for i in drittel]
            if np.dot(np.cross(p[1] - p[0], p[2] - p[0]), aussen) < 0:
                drittel = drittel[::-1]
            ind.extend(drittel)

    for name, ecken in haubenkanten(blatt, vor_k):
        a0, a1 = seiten[name][:2]
        gedreht = seiten[name][5] == "quer"
        a, b = {"vorn": ((-HALB, vor_k), (HALB, vor_k)), "links": ((-HALB, hinten_k), (-HALB, vor_k)),
                "rechts": ((HALB, vor_k), (HALB, hinten_k))}[name]
        a, b = np.array(a), np.array(b)
        anteil = [float(np.clip(np.dot(k - a, b - a) / np.dot(b - a, b - a), 0, 1)) for k, _, _ in ecken]
        n2 = np.array({"vorn": (0, 1), "links": (-1, 0), "rechts": (1, 0)}[name])
        aussen = np.array([n2[1] * rx, 0.0, n2[0] * quer])
        je = HAUBE_JE[blatt][name] if isinstance(HAUBE_JE[blatt], dict) else HAUBE_JE[blatt]
        fahne = FAHNE[blatt]
        gewicht = lambda h: float(np.interp(h, (0.0, fahne / 2, fahne), (1.0, 0.6, 0.0)))
        tiefe = UEBERGRIFF.get((blatt, name), 0.0)
        schub = SCHUB.get((blatt, name), 0.0)
        if tiefe:
            punkte = []
            erster = next(iter(abschnitte(seiten[name], hoch - naht)))
            for (k, m, u_haube), t in zip(ecken, anteil):
                w = a0 + (a1 - a0) * t
                steigung = (erster[3] - erster[2]) / (erster[1] - erster[0])      # UV1 laeuft unter der Naht so weiter wie darueber
                n = normale(m, 0.0)
                flach = np.hypot(n[0], n[2])
                for h in (-tiefe, 0.0):
                    d = (UEBER_VOR + -h * n[1] / flach) / flach          # der Schraege der Haube nach
                    o = ort(k, 0.0) + np.array([n[0] * d, h, n[2] * d])
                    lauf = erster[2] + steigung * h
                    punkte.append((o if h < 0 else ort(k, 0.0), n, [lauf, w] if gedreht else [w, lauf], u_haube, 1.0, schub + je * -h))
            viereck(punkte, aussen)
        for h0, h1, unten, oben in abschnitte(seiten[name], hoch - naht):
            # an den Höhen des Übergangs teilen
            hoehen = [h0] + sorted({s for s in (fahne / 2, fahne, VOR_AB) if h0 + 1e-6 < s < h1 - 1e-6}) + [h1]
            for g0, g1 in zip(hoehen, hoehen[1:]):
                punkte = []
                for (k, m, u_haube), t in zip(ecken, anteil):
                    w = a0 + (a1 - a0) * t
                    for h in (g0, g1):
                        lauf = unten + (oben - unten) * (h - h0) / (h1 - h0)
                        punkte.append((ort(k, h), normale(m, h), [lauf, w] if gedreht else [w, lauf], u_haube, gewicht(h), schub + je * min(h, fahne)))
                viereck(punkte, aussen)

    for name, x, ende in (("links", -HALB, 0), ("rechts", HALB, 1)):
        if x not in tief:
            continue
        hinten_t, ab = tief[x]
        a0, a1 = seiten[name][:2]
        gedreht = seiten[name][5] == "quer"
        nah = (a0, a1)[ende]                                     # Stelle im Blatt an der hinteren Kante der Haube
        fern = nah + (a1 - a0) * (hinten_k - hinten_t) / (vor_k - hinten_k) * (-1 if ende else 1)     # dort gespiegelt
        u2 = min((k for _, ecken in haubenkanten(blatt, vor_k) if _ == name for k in ecken), key=lambda k: k[0][1])[2]
        aussen = np.array([0.0, 0.0, np.sign(x) * quer])
        for h0, h1, unten, oben in abschnitte(seiten[name], hoch - naht):
            if h1 <= ab + 1e-6:
                continue
            if h0 < ab:
                unten, h0 = unten + (oben - unten) * (ab - h0) / (h1 - h0), ab
            punkte = []
            for z, w in ((hinten_k, nah), (hinten_t, fern)):
                for h, lauf in ((h0, unten), (h1, oben)):
                    punkte.append((ort((x, z), h), aussen, [lauf, w] if gedreht else [w, lauf], u2, 0.0, 0.0))
            viereck(punkte, aussen)

    def zugriff(art, typ, werte):
        g.j["accessors"].append({"componentType": art, "type": typ})
        i = len(g.j["accessors"]) - 1
        g.neu[i] = werte
        return i

    stoff = len(g.j["materials"])
    g.j["materials"].append({"name": "Haubenhals", "pbrMetallicRoughness": {"metallicFactor": 0, "roughnessFactor": 0.8}})
    netz = len(g.j["meshes"])
    g.j["meshes"].append({"name": "Haubenhals", "primitives": [{
        "attributes": {
            "POSITION": zugriff(5126, "VEC3", np.array(orte, np.float32)),
            "NORMAL": zugriff(5126, "VEC3", np.array(normalen, np.float32)),
            "TEXCOORD_0": zugriff(5126, "VEC2", np.array(uvs, np.float32)),
            "TEXCOORD_1": zugriff(5126, "VEC2", np.array(uv2, np.float32)),
            "COLOR_0": zugriff(5126, "VEC4", np.array(farben, np.float32)),
        },
        "indices": zugriff(5123, "SCALAR", np.array(ind, np.uint16).reshape(-1, 1)),
        "material": stoff,
    }]})
    g.j["nodes"].append({"name": "Haubenhals", "mesh": netz})
    g.j["scenes"][0]["nodes"].append(len(g.j["nodes"]) - 1)
    g.knoten["Haubenhals"] = g.j["nodes"][-1]
    g.schreiben(pfad)
    return weg


if __name__ == "__main__":
    for datei in sys.argv[1:]:
        print(datei.replace("\\", "/").split("/")[-1], "Dreiecke aus Raum", umbauen(datei))
