# Wohnstuben aller vier Völker, Stufe 1: Über der Haube stand noch der alte graue Schornstein, ein Teil von „Raum“
# (KA-1 Elben und Halblinge, KA-2 Menschen und Zwerge, 28.12.2026).
# Er wandert unveraendert in seiner Form in den eigenen Knoten „Haubenhals“; dem gibt das Spiel den Stoff der Haube (Stadtansicht.Kamin.cs).
# Die UV setzen die Abwicklung der Haube an ihrer Oberkante fort (an der Naht dieselben Werte) und laufen darüber durch ruhige Stellen
# desselben Blatts; die Ecken sind so schattiert wie bei der Haube. UV2 zeigt je Seite auf die Oberkante der Haube: daher nimmt das Spiel die
# Verdeckung (AO), denn neben den Flächen der Haube ist sie im Blatt schwarz. Kein neues Bild, kein neuer Stoff aus einem Bild. Ein zweiter Lauf aendert nichts.  Braucht NumPy.
#   python hals.py <wohnhaus_{elb,halbling,mensch,zwerg}_s1_g*_innen.glb> [...]
import os, re, sys
import numpy as np
from stuben import Glb

MODELLE = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'game', 'assets', 'modelle', 'innen', 'kamine')

VOR, HINTEN, HALB = 0.12, -0.48, 0.35   # Vorderseite, Rueckseite und halbe Breite, wie die Oberkante der Haube (m ab Feuermitte)
# Der Hals greift 2 cm über die Oberkante der Haube, 3 mm davor: Die Haube liest dort schon am Rand ihres Bilds, sonst stand an der Naht eine
# dunkle Linie. An seiner Unterkante hat er die Stelle im Blatt, die die Haube auf dieser Höhe zeigt, und spiegelt von dort nach oben.
UEBER, VOR_IHR = 0.02, 0.003
# Oberkante der Haube in der Stube (m), dann je Seite: Abschnitte (bis Höhe über der Naht, (Anfang, Ende, v) unten, dasselbe oben)
# und zum Schluss die lange Strecke. „Anfang -> Ende“ läuft vorn von -quer nach +quer, an den Seiten von hinten nach vorn (links) bzw.
# von vorn nach hinten (rechts). Strecke: (Anfang, Ende, von, bis, je m, Art):
#   "spiegel"  u quer, v nach oben, hin und her (nur Elben: dort fällt die Umkehr nicht auf)
#   "quer"     um 90 Grad gedreht: v quer, u nach oben; die Strecke ist so lang, dass im Bild keine Spiegelachse liegt (Putz)
#   "lagen"    u quer, v nach oben, jede Lage neu von vorn: gleiche Richtung der Maserung, Fuge wie bei Mauerwerk (Zwergenstein)
def putz(oben, v_top, u, breit, v_quer, u_von=0.010, u_bis=0.890, je=0.230):
    "2 cm Übergriff mit der Oberkante der Haube (ihre Stelle im Blatt, gespiegelt), darüber die gedrehte Putzfläche"
    return ([(0.0, (u[0], u[1], v_top + UEBER * oben), (u[0], u[1], v_top))], (v_quer[0], v_quer[0] + breit, u_von, u_bis, je, "quer"))


def mensch(vorn_u, links_u, rechts_u, v_vorn, v_seite, je_v, v_quer, u_bis):
    return {name: putz(je_v, v, u, b, (v_quer, 0), u_bis=u_bis) for name, u, v, b in
            (("vorn", vorn_u, v_vorn, 0.128), ("links", links_u, v_seite, 0.110), ("rechts", rechts_u, v_seite, 0.110))}


BLATT = {
    "elb": (2.30, {
        # vorn: auf 16 cm laufen die Ranken der Haube an den Ecken aus, darüber dieselbe Steinfläche der Haube ohne sie
        "vorn": ([(0.138, (0.1860, 0.2710, 0.0120), (0.1980, 0.2600, 0.0550))], (0.1980, 0.2600, 0.0550, 0.0120, -0.272, "spiegel")),
        "links": ([], (0.7048, 0.8167, 0.0055, 0.330, 0.187, "spiegel")),
        "rechts": ([], (0.4631, 0.5990, 0.3781, 0.600, 0.187, "spiegel")),
    }),
    "halbling": (2.15, {
        "vorn": putz(0.230, 0.0092, (0.3488, 0.5514), 0.161, (0.012, 0)),
        "links": putz(0.230, 0.0092, (0.1820, 0.3488), 0.138, (0.012, 0)),
        "rechts": putz(0.230, 0.0092, (0.5514, 0.7183), 0.138, (0.012, 0)),
    }),
    # Menschen: Die Haube endet in einem Sims, darüber die große Putzfläche im gleichen Ton
    "mensch": (2.15, mensch((0.7598, 0.9647), (0.8047, 0.9805), (0.6250, 0.8008), 0.8008, 0.8545, 0.290, 0.565, 0.550)),
    # Grundform 1: eigener, höherer Kamin, der 23 cm weiter nach hinten reicht
    "mensch_s1_g1": (2.85, mensch((0.0020, 0.1659), (0.7429, 0.8671), (0.5068, 0.6311), 0.5518, 0.2930, 0.280, 0.555, 0.890)),
    # Zwerge: Gestufte Steinhaube. Am Übergriff ihre Stelle im Blatt, darüber eine ruhige Steinfläche ohne Fugen, Bänder und Nieten in Lagen
    "zwerg": (2.15, {
        "vorn": ([(0.0, (0.1559, 0.3281, 0.2736), (0.1559, 0.3281, 0.2688))], (0.800, 0.972, 0.465, 0.620, 0.240, "lagen")),
        "links": ([(0.0, (0.0798, 0.1956, 0.6637), (0.0798, 0.1956, 0.6589))], (0.800, 0.916, 0.465, 0.620, 0.240, "lagen")),
        "rechts": ([(0.0, (0.8601, 0.9758, 0.6476), (0.8601, 0.9758, 0.6428))], (0.856, 0.972, 0.465, 0.620, 0.240, "lagen")),
    }),
}
KAMINE = {"elb": ("elb", "Haube_Stufe_1"), "halbling": ("halbling", "Haube_Stufe_1"), "mensch": ("mensch", "Kamin_Mensch"),
          "mensch_s1_g1": ("mensch_s1_g1", "Kamin_Mensch_S1_G1"), "zwerg": ("zwerg", "Haube_Stufe_1")}


def pendel(weg, lang):
    "0 -> lang -> 0 -> ... (Dreiecksschwingung)"
    t = weg % (2 * lang)
    return t if t <= lang else 2 * lang - t


def abschnitte(seite, hoch):
    "Vierecke einer Seite als (h_unten, h_oben, (a0, a1, t) unten, (a0, a1, t) oben, gedreht); an jeder Umkehr und Lage wird geteilt."
    anfang, (a0, a1, von, bis, je, art) = seite
    h = -UEBER
    for bis_h, unten, oben in anfang:
        oben_h = min(bis_h, hoch)
        yield h, oben_h, unten, oben, False
        h = oben_h
    lang = (bis - von) / je
    start = h
    while h < hoch - 1e-6:
        nummer = int((h - start) / lang + 1e-6)
        naechste = min(hoch, start + (nummer + 1) * lang)
        if art == "lagen":
            unten, oben = von + je * (h - start - nummer * lang), von + je * (naechste - start - nummer * lang)
        else:
            unten, oben = von + je * pendel(h - start, lang), von + je * pendel(naechste - start, lang)
        yield h, naechste, (a0, a1, unten), (a0, a1, oben), art == "quer"
        h = naechste


def haubenkante(blatt):
    "Ecken der Oberkante der Haube: (x, z) im Kaminraum und Normale, für die Schattierung am Übergang"
    datei, knoten = KAMINE[blatt]
    g = Glb(os.path.join(MODELLE, "kamin_%s.glb" % datei))
    p = g.j["meshes"][g.knoten[knoten]["mesh"]]["primitives"][0]
    orte = g.werte(p["attributes"]["POSITION"]).astype(float) + g.lage(knoten)
    normalen = g.werte(p["attributes"]["NORMAL"]).astype(float)
    oben = orte[:, 1] > orte[:, 1].max() - 0.001
    return [(np.array([o[0], o[2]]), n) for o, n in zip(orte[oben], normalen[oben]) if abs(n[1]) < 0.7]


def umbauen(pfad):
    volk, form = re.search(r"wohnhaus_(elb|halbling|mensch|zwerg)_s1_g(\d)_innen\.glb$", pfad.replace("\\", "/")).groups()
    g = Glb(pfad)
    if "Haubenhals" in g.knoten:
        return 0
    blatt = "mensch_s1_g1" if (volk, form) == ("mensch", "1") else volk
    vor_k, hinten_k = (0.28, -0.71) if blatt == "mensch_s1_g1" else (VOR, HINTEN)
    naht, seiten = BLATT[blatt]
    kante = haubenkante(blatt)
    feuer, licht = g.lage("Feuer_Herd"), g.lage("Licht_Herd")
    rx = 1.0 if licht[0] > feuer[0] else -1.0                    # vom Feuer zum Raum (x)
    quer = -rx * (-1.0 if form in "23" else 1.0)                 # +x des Kamins entlang z; gespiegelte Stuben umgedreht

    # 1. Den Schornstein aus „Raum“ nehmen
    weg, hoch = 0, 0.0
    for p in g.j["meshes"][g.knoten["Raum"]["mesh"]]["primitives"]:
        ecken = g.werte(p["attributes"]["POSITION"]).astype(float) + g.lage("Raum")
        drei = g.werte(p["indices"]).astype(np.int64).reshape(-1, 3)
        e = ecken[drei]
        vor, q = (e[:, :, 0] - feuer[0]) * rx, e[:, :, 2] - feuer[2]
        saeule = ((vor > hinten_k - 0.011) & (vor < vor_k + 0.01) & (np.abs(q) < HALB + 0.01) & (e[:, :, 1] > naht - 0.01)).all(1)
        if not saeule.any():
            continue
        g.neu[p["indices"]] = drei[~saeule].reshape(-1, 1)
        weg += int(saeule.sum())
        hoch = max(hoch, float(e[saeule, :, 1].max()))
    assert weg >= 18 and hoch > naht + 1, (pfad, weg, hoch)

    # 2. Gleiche Form als eigener Knoten: vorn und die beiden Seiten, hinten offen wie bisher
    orte, normalen, uvs, uv2, ind = [], [], [], [], []

    def ort(kx, kz, h):
        if kz > vor_k - 0.011:
            kz += VOR_IHR
        kx += np.sign(kx) * VOR_IHR
        return [feuer[0] + kz * rx, naht + h, feuer[2] + kx * quer]

    def richtung(kx, kz):
        v = np.array([kz * rx, 0.0, kx * quer])
        return v / np.linalg.norm(v)

    def normale(kx, kz, n, h):
        "Die Normale, die die Haube an dieser Stelle ihrer Oberkante auf dieser Seite hat (an gerundeten Ecken schräg), sonst die der Fläche"
        flach = np.array([n[0], 0.0, n[1]])
        nah = [m for o, m in kante if np.linalg.norm(o - (kx, kz)) < 0.004]
        beste = max(nah, key=lambda m: float(np.dot(m, flach)), default=flach)
        if np.dot(beste, flach) < 0.5:
            beste = flach
        y = beste[1] if h < 0 else 0.0
        v = np.array([beste[2] * rx, y, beste[0] * quer])
        return v / np.linalg.norm(v)

    for name, a, b, n in (("vorn", (-HALB, vor_k), (HALB, vor_k), (0, 1)), ("links", (-HALB, hinten_k), (-HALB, vor_k), (-1, 0)),
                          ("rechts", (HALB, vor_k), (HALB, hinten_k), (1, 0))):
        a, b = np.array(a), np.array(b)
        lang = np.linalg.norm(b - a)
        anteile = (0.0, 0.01 / lang, 1 - 0.01 / lang, 1.0)      # 1 cm an jeder Kante: dort rundet die Haube
        k0, k1, kv = seiten[name][0][0][1] if seiten[name][0] else (seiten[name][1][0], seiten[name][1][1], seiten[name][1][2])
        for h0, h1, unten, oben, gedreht in abschnitte(seiten[name], hoch - naht):
            erste = len(orte)
            for t in anteile:
                kx, kz = a + (b - a) * t
                for h, (w0, w1, lauf) in ((h0, unten), (h1, oben)):
                    w = w0 + (w1 - w0) * t
                    orte.append(ort(kx, kz, h))
                    normalen.append(normale(kx, kz, n, h))
                    uvs.append([lauf, w] if gedreht else [w, lauf])
                    uv2.append([k0 + (k1 - k0) * t, kv])
            for i in range(len(anteile) - 1):
                u0, o0, u1, o1 = (erste + 2 * i + j for j in range(4))
                for drittel in ((u0, u1, o1), (u0, o1, o0)):
                    p = [np.array(orte[j]) for j in drittel]
                    if np.dot(np.cross(p[1] - p[0], p[2] - p[0]), richtung(*n)) < 0:
                        drittel = drittel[::-1]
                    ind.extend(drittel)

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
        },
        "indices": zugriff(5125 if len(orte) > 65535 else 5123, "SCALAR", np.array(ind, np.uint16).reshape(-1, 1)),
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
