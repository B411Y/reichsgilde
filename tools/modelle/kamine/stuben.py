# Die 56 Wohnstuben auf den neuen Kamin mit Eisenarm umstellen (27.12.2026): alter Herd, Haube, Kessel, Dreibein und Rauchfang raus, Anker unter den neuen Kessel,
# Regal, Vorratsbrett, Eimer und bei den Halblingen das Wappen zur Seite. Python mit NumPy, ohne Blender.
#   python stuben.py <Stubenplan.csv> <Ordner Stuben vorher> <Zielordner> <Ordner ohne Rauchfang> <Ordner Elben Stufe 2/3> <Ordner Halblinge>
# „Ordner Stuben vorher“ sind die Raumdateien vor dem Umbau (Stufe 1 wird daraus gebaut, ab Stufe 2 aus den Fassungen ohne alten Rauchfang).
# Der Zielordner darf nicht der Eingabeordner sein: Ein zweiter Lauf auf das Ergebnis würde Regal und Eimer noch einmal schieben.
import csv, json, os, struct, sys
import numpy as np

TYP = {5120: np.int8, 5121: np.uint8, 5122: np.int16, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
ANZ = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}
FLAMMENFUSS = {"mensch": 53, "elb": 53, "zwerg": 45, "halbling": 30}   # cm über dem Haus-Nullpunkt: Plattenhöhe des Volks + Boden 15 + 3
BODEN = 15


class Glb:
    def __init__(s, pfad):
        d = open(pfad, "rb").read()
        n = struct.unpack("<I", d[12:16])[0]
        s.j, s.bin = json.loads(d[20:20 + n]), d[28 + n:]
        s.knoten = {k["name"]: k for k in s.j["nodes"]}
        s.neu = {}   # Accessor -> ersetzte Werte

    def werte(s, i):
        if i in s.neu:
            return s.neu[i]
        a = s.j["accessors"][i]
        v = s.j["bufferViews"][a["bufferView"]]
        t, k = TYP[a["componentType"]], ANZ[a["type"]]
        o = v.get("byteOffset", 0) + a.get("byteOffset", 0)
        schritt = v.get("byteStride") or k * t().itemsize
        if schritt == k * t().itemsize:
            return np.frombuffer(s.bin, t, a["count"] * k, o).reshape(-1, k)
        return np.array([np.frombuffer(s.bin, t, k, o + r * schritt) for r in range(a["count"])])

    def lage(s, name):
        "Verschiebung eines Wurzelknotens in m (die Stuben haben keine verschachtelten oder gedrehten Netze)."
        k = s.knoten[name]
        assert "mesh" not in k or not any(x in k for x in ("matrix", "rotation", "scale")), name
        return np.array(k.get("translation", [0, 0, 0]), float)

    def setze_lage(s, name, v):
        s.knoten[name]["translation"] = [round(float(x), 6) for x in v]

    def entfernen(s, namen):
        "Knoten samt Verweisen streichen."
        weg = {i for i, k in enumerate(s.j["nodes"]) if k["name"] in namen}
        if not weg:
            return
        assert not s.j.get("skins") and not any("children" in k for k in s.j["nodes"])
        neu = {}
        bleibt = []
        for i, k in enumerate(s.j["nodes"]):
            if i not in weg:
                neu[i] = len(bleibt)
                bleibt.append(k)
        s.j["nodes"] = bleibt
        for sz in s.j["scenes"]:
            sz["nodes"] = [neu[i] for i in sz["nodes"] if i in neu]
        s.knoten = {k["name"]: k for k in bleibt}

    def schreiben(s, pfad):
        "Nur Benutztes neu packen: Netze, Stoffe, Bilder; in jedem Netz nur die Punkte, die noch ein Dreieck braucht."
        j = s.j
        teile, sichten, zugriffe = [], [], []
        laenge = 0

        def sicht(roh, ziel=None):
            nonlocal laenge
            v = {"buffer": 0, "byteOffset": laenge, "byteLength": len(roh)}
            if ziel:
                v["target"] = ziel
            sichten.append(v)
            teile.append(roh + b"\0" * (-len(roh) % 4))
            laenge += len(teile[-1])
            return len(sichten) - 1

        def zugriff(alt, werte, ziel, grenzen):
            a = {k: v for k, v in alt.items() if k not in ("bufferView", "byteOffset", "count", "min", "max")}
            werte = np.ascontiguousarray(werte, TYP[a["componentType"]])
            a["bufferView"] = sicht(werte.tobytes(), ziel)
            a["count"] = len(werte)
            if grenzen:
                a["min"], a["max"] = werte.min(0).tolist(), werte.max(0).tolist()
            zugriffe.append(a)
            return len(zugriffe) - 1

        netze, stoffe, netz_neu, stoff_neu = [], [], {}, {}
        for k in j["nodes"]:
            if "mesh" not in k:
                continue
            m = k["mesh"]
            if m not in netz_neu:
                netz = dict(j["meshes"][m])
                flaechen = []
                for p in netz["primitives"]:
                    ind = s.werte(p["indices"]).ravel().astype(np.int64)
                    benutzt, neu_ind = np.unique(ind, return_inverse=True)
                    q = dict(p)
                    q["attributes"] = {name: zugriff(j["accessors"][i], s.werte(i)[benutzt], 34962, name == "POSITION") for name, i in p["attributes"].items()}
                    q["indices"] = zugriff(j["accessors"][p["indices"]], neu_ind.reshape(-1, 1), 34963, False)
                    if "material" in p:
                        if p["material"] not in stoff_neu:
                            stoff_neu[p["material"]] = len(stoffe)
                            stoffe.append(json.loads(json.dumps(j["materials"][p["material"]])))
                        q["material"] = stoff_neu[p["material"]]
                    flaechen.append(q)
                netz["primitives"] = flaechen
                netz_neu[m] = len(netze)
                netze.append(netz)
            k["mesh"] = netz_neu[m]

        # Der Wandbehang ab Stufe 2 hängt an einem Skelett: seine Bindematrizen mitnehmen (die Knotennummern bleiben, entfernt wird nur ohne Kinder)
        assert "animations" not in j
        for haut in j.get("skins", []):
            i = haut["inverseBindMatrices"]
            haut["inverseBindMatrices"] = zugriff(j["accessors"][i], s.werte(i), None, False)

        texturen, bilder, textur_neu, bild_neu = [], [], {}, {}

        def textur(verweis):
            t = verweis["index"]
            if t not in textur_neu:
                tex = dict(j["textures"][t])
                b = tex["source"]
                if b not in bild_neu:
                    bild = dict(j["images"][b])
                    v = j["bufferViews"][bild["bufferView"]]
                    o = v.get("byteOffset", 0)
                    bild["bufferView"] = sicht(s.bin[o:o + v["byteLength"]])
                    bild_neu[b] = len(bilder)
                    bilder.append(bild)
                tex["source"] = bild_neu[b]
                textur_neu[t] = len(texturen)
                texturen.append(tex)
            verweis["index"] = textur_neu[t]

        def suche(x):
            if isinstance(x, dict):
                for name, v in x.items():
                    if name.endswith("Texture") and isinstance(v, dict) and "index" in v:
                        textur(v)
                    else:
                        suche(v)

        for st in stoffe:
            suche(st)
        neu = {k: v for k, v in j.items() if k not in ("meshes", "materials", "textures", "images", "accessors", "bufferViews", "buffers")}
        neu.update(meshes=netze, materials=stoffe, accessors=zugriffe, bufferViews=sichten, buffers=[{"byteLength": laenge}])
        if texturen:
            neu.update(textures=texturen, images=bilder)
        else:
            neu.pop("samplers", None)
        text = json.dumps(neu, ensure_ascii=False, separators=(",", ":")).encode()
        text += b" " * (-len(text) % 4)
        rest = b"".join(teile)
        with open(pfad, "wb") as f:
            f.write(struct.pack("<III", 0x46546C67, 2, 28 + len(text) + len(rest)) + struct.pack("<II", len(text), 0x4E4F534A) + text
                    + struct.pack("<II", len(rest), 0x004E4942) + rest)


def zusammenhaengend(ecken, dreiecke):
    "Dreiecksnummern je zusammenhängendem Teil (gleiche Lage auf den Millimeter gehört zusammen)."
    _, k = np.unique((ecken * 1000).round().astype(np.int64), axis=0, return_inverse=True)
    k = k.ravel()
    eltern = list(range(k.max() + 1))

    def wurzel(x):
        while eltern[x] != x:
            eltern[x] = eltern[eltern[x]]
            x = eltern[x]
        return x

    for a in k[dreiecke]:
        for b in a[1:]:
            eltern[wurzel(int(b))] = wurzel(int(a[0]))
    w = np.array([wurzel(int(k[a[0]])) for a in dreiecke])
    return [np.flatnonzero(w == u) for u in np.unique(w)]


def umbauen(zeile, quelle, ziel):
    stube, volk, stufe = zeile["Stube"], zeile["Volk"], int(zeile["Stufe"])
    g = Glb(quelle)
    feuer, licht = g.lage("Feuer_Herd"), g.lage("Licht_Herd")
    rx = 1.0 if licht[0] > feuer[0] else -1.0   # Richtung vom Feuer zum Raum (x); „quer“ läuft dann entlang -z * rx

    def quer(ecken):
        return (ecken[:, 2] - feuer[2]) * -rx

    def vor(ecken):
        return (ecken[:, 0] - feuer[0]) * rx

    # 1. Alter Herd: aus „Herd_Set“ bleibt nur der Hocker (er steht mindestens 55 cm vor dem alten Feuer)
    netz = g.j["meshes"][g.knoten["Herd_Set"]["mesh"]]
    geblieben = 0
    for p in netz["primitives"]:
        ecken = g.werte(p["attributes"]["POSITION"]).astype(float) + g.lage("Herd_Set")
        drei = g.werte(p["indices"]).astype(np.int64).reshape(-1, 3)
        behalten = [c for c in zusammenhaengend(ecken, drei) if vor(ecken[drei[c].ravel()]).max() > 0.55]
        ind = drei[np.sort(np.concatenate(behalten))]
        g.neu[p["indices"]] = ind.reshape(-1, 1)
        geblieben += len(ind)
    assert 0 < geblieben <= 200, (stube, geblieben)

    # 2. Sonderhaus: Kamin und Kessel von Tripo ganz heraus
    g.entfernen({"Kamin_Tripo", "Kessel_Tripo"})

    # 3. Anker: Feuer in die Mitte unter den Kessel (Höhe je Volk), Licht nach dem Stubenplan
    def plan(spalte):
        return np.array([float(x.strip().replace(",", ".")) / 100 for x in zeile[spalte].split("/")])

    f = plan("Feuer_neu_XYZ_cm")
    f[1] = FLAMMENFUSS[volk] / 100
    g.setze_lage("Feuer_Herd", f)
    g.setze_lage("Licht_Herd", plan("Licht_neu_XYZ_cm"))

    # 4. Stufe 4 und 5: das Regal 26 cm vom Kamin weg
    if stufe >= 4:
        name = "Einrichtung_Vorratskammer"
        ecken = np.concatenate([g.werte(p["attributes"]["POSITION"]) for p in g.j["meshes"][g.knoten[name]["mesh"]]["primitives"]]) + g.lage(name)
        weg = np.sign(quer(ecken).mean())
        g.setze_lage(name, g.lage(name) + [0, 0, 0.26 * weg * -rx])

    # 5. Zwerge Stufe 1: das Vorratsbrett an der Wand (Stange, Würste und Töpfe) 15 cm zur Seite
    if volk == "zwerg" and stufe == 1:
        seite = np.sign(quer(g.lage("Platz_Partner")[None])[0])   # auf der Seite der Köchin; in den gespiegelten Stuben die andere
        for p in g.j["meshes"][g.knoten["Vorrat_Set"]["mesh"]]["primitives"]:
            i = p["attributes"]["POSITION"]
            roh = g.werte(i).astype(float)
            ecken = roh + g.lage("Vorrat_Set")
            drei = g.werte(p["indices"]).astype(np.int64).reshape(-1, 3)
            schieben = set()
            for c in zusammenhaengend(ecken, drei):
                e = ecken[drei[c].ravel()]
                if (quer(e) * seite).min() > 0.5 and e[:, 1].min() > (BODEN + 100) / 100 and vor(e).max() < 0:
                    schieben.update(drei[c].ravel().tolist())
            assert schieben, stube
            roh = roh.copy()
            roh[sorted(schieben), 2] += 0.15 * seite * -rx
            g.neu[i] = roh.astype(np.float32)

    # 6. Sonderhaus: der Eimer stand am Platz der Köchin, jetzt an der Wand neben dem Kamin
    if stube == "wohnhaus_mensch_s1_g1":
        g.setze_lage("Eimer_Tripo", g.lage("Eimer_Tripo") + [1.07, 0, 0.42])

    # 7. Halblinge ab Stufe 2: Das Wappen hing auf der Seite, auf der es der neue Hals vom Raum aus halb verdeckt; an die Wand auf der anderen Seite des Halses
    if volk == "halbling" and stufe >= 2:
        name = "Einrichtung_Hauswappen"
        ecken = np.concatenate([g.werte(p["attributes"]["POSITION"]) for p in g.j["meshes"][g.knoten[name]["mesh"]]["primitives"]]) + g.lage(name)
        mitte = (ecken[:, 2].min() + ecken[:, 2].max()) / 2
        g.setze_lage(name, g.lage(name) + [0, 0, 2 * (feuer[2] - mitte)])

    g.schreiben(ziel)
    return geblieben


if __name__ == "__main__":
    plan_datei, vorher, ziel, ohne, elben, halblinge = sys.argv[1:7]
    assert os.path.abspath(vorher) != os.path.abspath(ziel)
    zeilen = list(csv.DictReader(open(plan_datei, encoding="utf-8-sig"), delimiter=";"))
    for z in zeilen:
        s, stufe = z["Stube"], int(z["Stufe"])
        if stufe == 1:
            quelle = f"{vorher}/{s}_innen.glb"
        elif z["Volk"] == "halbling":
            quelle = f"{halblinge}/{s}_neu.glb"
        elif z["Volk"] == "elb" and stufe <= 3:
            quelle = f"{elben}/{s}_balken.glb"
        else:
            quelle = f"{ohne}/{s}_ohne.glb"
        print(s, "Hocker-Dreiecke", umbauen(z, quelle, f"{ziel}/{s}_innen.glb"))
    print(len(zeilen), "Stuben")
