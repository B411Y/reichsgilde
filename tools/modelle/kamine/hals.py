# Wohnstuben aller vier Völker, Stufe 1 (Mensch ohne Grundform 1): Über der Haube stand noch der alte graue Schornstein, ein Teil von „Raum“
# (KA-1 Elben und Halblinge, KA-2 Menschen und Zwerge, 28.12.2026).
# Er wandert unveraendert in seiner Form in den eigenen Knoten „Haubenhals“; dem gibt das Spiel den Stoff der Haube (Stadtansicht.Kamin.cs).
# Die UV setzen die Abwicklung der Haube an ihrer Oberkante fort (an der Naht dieselben Werte) und laufen nach oben gespiegelt hin und her
# durch ruhige Stellen desselben Blatts. Kein neues Bild, kein neuer Stoff aus einem Bild. Ein zweiter Lauf aendert nichts.  Braucht NumPy.
#   python hals.py <wohnhaus_{elb,halbling,mensch,zwerg}_s1_g*_innen.glb> [...]
import re, sys
import numpy as np
from stuben import Glb

VOR, HINTEN, HALB = 0.12, -0.48, 0.35   # Vorderseite, Rueckseite und halbe Breite, wie die Oberkante der Haube (m ab Feuermitte)
# Der Hals greift 2 cm über die Oberkante der Haube, 3 mm davor: Die Haube liest dort schon am Rand ihres Bilds, sonst stand an der Naht eine
# dunkle Linie. An seiner Unterkante hat er die Stelle im Blatt, die die Haube auf dieser Höhe zeigt, und spiegelt von dort nach oben.
UEBER, VOR_IHR = 0.02, 0.003
# Oberkante der Haube in der Stube (m), dann je Seite: Abschnitte (bis Höhe über der Naht, (u am Anfang, u am Ende, v) oben, davor unten)
# und zum Schluss die Strecke, die hin und her durchlaufen wird (u am Anfang, u am Ende, v von, v bis, v je m; rückwärts: je negativ).
# „Anfang -> Ende“ läuft vorn von -quer nach +quer, an den Seiten von hinten nach vorn (links) bzw. von vorn nach hinten (rechts).
BLATT = {
    "elb": (2.30, {
        # vorn: auf 16 cm laufen die Ranken der Haube an den Ecken aus, darüber dieselbe Steinfläche der Haube ohne sie
        "vorn": ([(0.138, (0.1860, 0.2710, 0.0120), (0.1980, 0.2600, 0.0550))], (0.1980, 0.2600, 0.0550, 0.0120, -0.272)),
        "links": ([], (0.7048, 0.8167, 0.0055, 0.330, 0.187)),
        "rechts": ([], (0.4631, 0.5990, 0.3781, 0.600, 0.187)),
    }),
    "halbling": (2.15, {
        "vorn": ([], (0.3488, 0.5514, 0.0092, 0.190, 0.230)),
        "links": ([], (0.1820, 0.3488, 0.0092, 0.190, 0.230)),
        "rechts": ([], (0.5514, 0.7183, 0.0092, 0.190, 0.230)),
    }),
    # Menschen: Die Haube endet in einem Sims; ein Stück davon gespiegelt, darüber die große Putzfläche im gleichen Ton
    "mensch": (2.15, {
        "vorn": ([(0.102, (0.7598, 0.9647, 0.8066), (0.7598, 0.9647, 0.8420))], (0.580, 0.785, 0.300, 0.450, 0.290)),
        "links": ([(0.106, (0.8047, 0.9805, 0.8603), (0.8047, 0.9805, 0.8970))], (0.600, 0.776, 0.300, 0.450, 0.290)),
        "rechts": ([(0.106, (0.6250, 0.8008, 0.8603), (0.6250, 0.8008, 0.8970))], (0.520, 0.696, 0.300, 0.450, 0.290)),
    }),
    # Zwerge: Gestufte Steinhaube. Vorn ist ihr oberster Absatz dunkel und wird nach oben hell; an den Seiten nur ein schmaler Streifen
    # (darunter läge die helle Kante der nächsten Stufe). Darüber eine ruhige Steinfläche ohne Fugen, Bänder und Nieten.
    "zwerg": (2.15, {
        "vorn": ([(0.157, (0.1559, 0.3281, 0.2736), (0.1559, 0.3281, 0.3160))], (0.800, 0.972, 0.465, 0.620, 0.240)),
        "links": ([(0.027, (0.0798, 0.1956, 0.6637), (0.0798, 0.1956, 0.6750))], (0.800, 0.916, 0.465, 0.620, 0.240)),
        "rechts": ([(0.040, (0.8601, 0.9758, 0.6476), (0.8601, 0.9758, 0.6620))], (0.856, 0.972, 0.465, 0.620, 0.240)),
    }),
}


def pendel(weg, lang):
    "0 -> lang -> 0 -> ... (Dreiecksschwingung)"
    t = weg % (2 * lang)
    return t if t <= lang else 2 * lang - t


def abschnitte(seite, hoch):
    "Vierecke einer Seite als (h_unten, h_oben, (u0, u1, v) unten, (u0, u1, v) oben); an jeder Umkehr wird geteilt."
    anfang, (u0, u1, von, bis, je) = seite
    h = -UEBER
    for bis_h, unten, oben in anfang:
        oben_h = min(bis_h, hoch)
        t = (oben_h - h) / (bis_h - h)
        yield h, oben_h, unten, tuple(a + (b - a) * t for a, b in zip(unten, oben))
        h = oben_h
    lang = (bis - von) / je
    start = h
    while h < hoch - 1e-6:
        naechste = min(hoch, start + (int((h - start) / lang + 1e-6) + 1) * lang)
        yield h, naechste, (u0, u1, von + je * pendel(h - start, lang)), (u0, u1, von + je * pendel(naechste - start, lang))
        h = naechste


def umbauen(pfad):
    volk, form = re.search(r"wohnhaus_(elb|halbling|mensch|zwerg)_s1_g(\d)_innen\.glb$", pfad.replace("\\", "/")).groups()
    g = Glb(pfad)
    if "Haubenhals" in g.knoten or (volk == "mensch" and form == "1"):   # Menschen, Grundform 1: eigener Kamin
        return 0
    naht, seiten = BLATT[volk]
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
        saeule = ((vor > HINTEN - 0.01) & (vor < VOR + 0.01) & (np.abs(q) < HALB + 0.01) & (e[:, :, 1] > naht - 0.01)).all(1)
        if not saeule.any():
            continue
        g.neu[p["indices"]] = drei[~saeule].reshape(-1, 1)
        weg += int(saeule.sum())
        hoch = max(hoch, float(e[saeule, :, 1].max()))
    assert weg >= 18 and hoch > naht + 1, (pfad, weg, hoch)

    # 2. Gleiche Form als eigener Knoten: vorn und die beiden Seiten, hinten offen wie bisher
    orte, normalen, uvs, ind = [], [], [], []

    def ort(kx, kz, h):
        if kz == VOR:
            kz += VOR_IHR
        kx += np.sign(kx) * VOR_IHR
        return [feuer[0] + kz * rx, naht + h, feuer[2] + kx * quer]

    def richtung(kx, kz):
        v = np.array([kz * rx, 0.0, kx * quer])
        return v / np.linalg.norm(v)

    for name, a, b, n in (("vorn", (-HALB, VOR), (HALB, VOR), (0, 1)), ("links", (-HALB, HINTEN), (-HALB, VOR), (-1, 0)),
                          ("rechts", (HALB, VOR), (HALB, HINTEN), (1, 0))):
        for h0, h1, unten, oben in abschnitte(seiten[name], hoch - naht):
            ecken = [(a, h0, unten[0], unten[2]), (b, h0, unten[1], unten[2]), (b, h1, oben[1], oben[2]), (a, h1, oben[0], oben[2])]
            erste = len(orte)
            for (kx, kz), h, u, v in ecken:
                orte.append(ort(kx, kz, h))
                flach = richtung(*n)
                # Bei den Elben ist die Haube an den vorderen Ecken rund schattiert: unten dieselbe Richtung, sonst stünde dort ein Knick im Licht
                if volk == "elb" and h == -UEBER and abs(kx) == HALB and kz == VOR:
                    flach = richtung(np.sign(kx), 1)
                normalen.append(flach)
                uvs.append([u, v])
            for drittel in ((0, 1, 2), (0, 2, 3)):
                p = [np.array(orte[erste + i]) for i in drittel]
                if np.dot(np.cross(p[1] - p[0], p[2] - p[0]), richtung(*n)) < 0:
                    drittel = drittel[::-1]
                ind.extend(erste + i for i in drittel)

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
