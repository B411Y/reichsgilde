# Fasst die fertigen Teile der Schmiede Stufe 1 (je eine Nah- und eine Ferndatei) zu schmied_s1_ausstattung.glb zusammen (28.12.2026).
#   python bau.py <teile.json> <zielordner>
# teile.json nennt je Teil die Quelldateien (siehe LIESMICH.md); die Quellen liegen im Arbeitsordner der Außenstelle, nicht im Repository.
# Form, UV und Tangenten der Nahfassung bleiben unverändert. Es ändert sich nur: gleiche Ecken zusammengelegt, Bilder ausgelagert und verkleinert,
# einfarbige Metallbilder durch Zahlen ersetzt, Fernstufen als Kinder der Nahfassung mit demselben Stoff, der Blasebalg in bewegliche Teile zerlegt
# (balg.py) und an der Haube die Stufe zur Ziegelwand geschlossen (haube_buendig). In den Fernstufen dazu: verdrehte Ecknormalen gerichtet, der gröbsten fehlten am Blasebalg die Bolzen.
import io, json, os, struct, sys
import numpy as np
from PIL import Image

from balg import SCHARNIER, koerper_teilen

# Größte Bildbreite je Teil (Farbe, Normalen, Metall/Rauheit): nach dem nächsten Blickpunkt des Raums, siehe LIESMICH.md
BREITE = {"esse": (2048, 2048, 0), "glut": (512, 512, 0), "rauchfang": (1024, 1024, 0), "amboss": (2048, 1024, 512), "werkbank": (1536, 1024, 0),
          "stabeisen": (1536, 1024, 512), "kohle": (1536, 1024, 512), "trog": (2048, 1024, 0), "zangen": (768, 512, 256), "blasebalg": (2048, 1024, 1024)}
QUALITAET = 95
# Ursprünge der beweglichen Teile des Blasebalgs: Bolzen des Hebels, Aufhängung der Seile am Hebel, Scharnier des Oberbretts an der Düse
DREHPUNKT = {"Blasebalg_Hebel": (-1.455, 1.945, -0.53), "Blasebalg_Zug": (-1.001, 1.878, -0.518), "Blasebalg_Oberbrett": tuple(SCHARNIER.round(6).tolist())}

# Unter den alten Namen würde das Spiel (SchmiedBalgGriffStellen, Stufe 2) Griff und Riemen gleich zur Hand drehen
UMBENANNT = {"Ausstattung_Griff": "Blasebalg_Griff", "Ausstattung_Riemen": "Blasebalg_Riemen"}


def lesen(pfad):
    b = open(pfad, "rb").read()
    n = struct.unpack("<I", b[12:16])[0]
    j, d = json.loads(b[20:20 + n]), b[28 + n:]

    def feld(i):
        a = j["accessors"][i]
        v = j["bufferViews"][a["bufferView"]]
        typ = {5126: "<f4", 5125: "<u4", 5123: "<u2", 5121: "u1"}[a["componentType"]]
        breite = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
        assert v.get("byteStride", 0) in (0, breite * np.dtype(typ).itemsize)
        return np.frombuffer(d, typ, a["count"] * breite, v.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, breite)

    def bild(nr):
        im = j["images"][j["textures"][nr]["source"]]
        v = j["bufferViews"][im["bufferView"]]
        o = v.get("byteOffset", 0)
        return Image.open(io.BytesIO(d[o:o + v["byteLength"]])).convert("RGB")
    return j, feld, bild


def netze(pfad):
    """Knotenname -> (Ecken je Dreieck als (n, 3, 12): Ort, Normale, UV, Tangente; Ursprung)."""
    j, feld, _ = lesen(pfad)
    aus = {}
    for k in j["nodes"]:
        assert not {"rotation", "scale", "matrix"} & k.keys(), k
        p, = j["meshes"][k["mesh"]]["primitives"]
        teile = [feld(p["attributes"][a]) for a in ("POSITION", "NORMAL", "TEXCOORD_0")]
        teile.append(feld(p["attributes"]["TANGENT"]) if "TANGENT" in p["attributes"] else np.zeros((len(teile[0]), 4), "f4"))
        aus[k["name"]] = (np.hstack(teile).astype("<f4")[feld(p["indices"]).ravel()].reshape(-1, 3, 12), tuple(k.get("translation", (0, 0, 0))), "TANGENT" in p["attributes"])
    return aus


def stuecke(dreiecke):
    """Nummer des zusammenhängenden Netzstücks je Dreieck."""
    _, nr = np.unique(np.round(dreiecke[:, :, :3].reshape(-1, 3) * 1e5).astype(int), axis=0, return_inverse=True)
    nr = nr.reshape(-1, 3)
    wurzel = np.arange(nr.max() + 1)

    def finde(x):
        while wurzel[x] != x:
            wurzel[x] = wurzel[wurzel[x]]
            x = wurzel[x]
        return x
    for a, b, c in nr:
        wurzel[finde(b)] = finde(a)
        wurzel[finde(c)] = finde(a)
    return np.array([finde(a) for a in nr[:, 0]])


def gestell_teilen(d, bolzen=None):
    """
    Hebel und Zugseile sind eigene, unverbundene Stücke im Gestell: herauslösen, damit sie sich später drehen lassen. Der gröbsten Fernstufe fehlen die
    Bolzen am Hebel und am Oberbrett, sie bekommt die der Stufe davor (<bolzen>), sonst schwebten Hebel und Zug.
    """
    nr = stuecke(d)
    wohin = np.full(len(d), "Blasebalg_Gestell", object)
    for n in np.unique(nr):
        p = d[nr == n][:, :, :3].reshape(-1, 3)
        lo, hi = p.min(0), p.max(0)
        if bolzen is not None and lo[0] > -1.48 and hi[0] < -1.43 and lo[1] > 1.9:
            bolzen["Blasebalg_Gestell"].append(d[nr == n])  # Achse des Hebels
        if lo[0] < -1.7 and lo[1] > 1.8:
            wohin[nr == n] = "Blasebalg_Hebel"
        elif lo[0] > -1.03 and hi[0] < -0.97 and lo[1] > 1.4:
            wohin[nr == n] = "Blasebalg_Zug"
            if bolzen is not None and hi[1] < 1.5:
                bolzen["Blasebalg_Zug"].append(d[nr == n])  # Querbolzen am Oberbrett
    aus = {name: d[wohin == name] for name in ("Blasebalg_Gestell", "Blasebalg_Hebel", "Blasebalg_Zug")}
    assert all(len(x) for x in aus.values())
    return aus


class Datei:
    def __init__(self):
        self.j = {"asset": {"version": "2.0", "generator": "tools/modelle/schmied_s1_ausstattung/bau.py"}, "scene": 0, "scenes": [{"name": "Schmiede_Stufe_1", "nodes": []}],
                  "nodes": [], "meshes": [], "materials": [], "textures": [], "images": [], "samplers": [{"magFilter": 9729, "minFilter": 9987, "wrapS": 33071, "wrapT": 33071}],
                  "accessors": [], "bufferViews": [], "buffers": [], "extensionsUsed": ["KHR_materials_emissive_strength"]}
        self.puffer = bytearray()

    def feld(self, werte, typ, ziel, grenzen=False):
        self.puffer += b"\0" * (-len(self.puffer) % 4)
        roh = werte.tobytes()
        self.j["bufferViews"].append({"buffer": 0, "byteOffset": len(self.puffer), "byteLength": len(roh), "target": ziel})
        self.puffer += roh
        a = {"bufferView": len(self.j["bufferViews"]) - 1, "componentType": {"<f4": 5126, "<u2": 5123, "<u4": 5125}[werte.dtype.str], "count": len(werte), "type": typ}
        if grenzen:
            a["min"], a["max"] = [float(x) for x in werte.min(0)], [float(x) for x in werte.max(0)]
        self.j["accessors"].append(a)
        return len(self.j["accessors"]) - 1

    def knoten(self, name, dreiecke, ort, stoff, tangenten, eltern=None):
        d = dreiecke.reshape(-1, dreiecke.shape[2])  # 12 Werte je Ecke, mit zweiter Form 18
        roh = np.ascontiguousarray(d).view(np.dtype((np.void, 4 * d.shape[1]))).ravel()
        _, erst, index = np.unique(roh, return_index=True, return_inverse=True)
        d = d[erst]
        index = index.ravel().astype("<u2" if len(d) < 65535 else "<u4")
        attribute = {"POSITION": self.feld(d[:, :3], "VEC3", 34962, True), "NORMAL": self.feld(d[:, 3:6], "VEC3", 34962), "TEXCOORD_0": self.feld(d[:, 6:8], "VEC2", 34962)}
        if tangenten:
            attribute["TANGENT"] = self.feld(d[:, 8:12], "VEC4", 34962)
        netz = {"name": name, "primitives": [{"attributes": attribute, "indices": self.feld(index, "SCALAR", 34963), "material": stoff}]}
        if d.shape[1] > 12:
            netz["primitives"][0]["targets"] = [{"POSITION": self.feld(d[:, 12:15], "VEC3", 34962, True), "NORMAL": self.feld(d[:, 15:], "VEC3", 34962)}]
            netz["weights"], netz["extras"] = [0], {"targetNames": ["geschlossen"]}
        self.j["meshes"].append(netz)
        k = {"name": name, "mesh": len(self.j["meshes"]) - 1}
        if any(ort):
            k["translation"] = [round(float(x), 6) for x in ort]
        self.j["nodes"].append(k)
        nr = len(self.j["nodes"]) - 1
        (self.j["scenes"][0]["nodes"] if eltern is None else self.j["nodes"][eltern].setdefault("children", [])).append(nr)
        print(f"  {name}: {len(dreiecke)} Dreiecke, {len(d)} Ecken")
        return nr

    def bild(self, datei):
        self.j["images"].append({"name": os.path.splitext(datei)[0], "uri": datei})
        self.j["textures"].append({"sampler": 0, "source": len(self.j["images"]) - 1})
        return {"index": len(self.j["textures"]) - 1}

    def speichern(self, pfad):
        self.puffer += b"\0" * (-len(self.puffer) % 4)
        self.j["buffers"] = [{"byteLength": len(self.puffer)}]
        text = json.dumps(self.j, separators=(",", ":"), ensure_ascii=False).encode()
        text += b" " * (-len(text) % 4)
        open(pfad, "wb").write(struct.pack("<III", 0x46546C67, 2, 28 + len(text) + len(self.puffer)) + struct.pack("<II", len(text), 0x4E4F534A) + text
                               + struct.pack("<II", len(self.puffer), 0x004E4942) + self.puffer)


def kleiner(bild, breite, normale=False):
    if bild.width <= breite:
        return bild
    mass = (breite, bild.height * breite // bild.width)
    if not normale:
        return bild.resize(mass, Image.Resampling.LANCZOS)
    n = np.asarray(bild).astype("f4") / 127.5 - 1  # Richtungen mitteln und wieder auf Länge 1 bringen
    n = np.stack([np.asarray(Image.fromarray(n[..., i], "F").resize(mass, Image.Resampling.BOX)) for i in range(3)], -1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return Image.fromarray(np.clip(np.round((n + 1) * 127.5), 0, 255).astype("u1"), "RGB")


def stoff_bauen(aus, teil, pfad, ziel):
    j, _, bild = lesen(pfad)
    alt, = j["materials"]
    pbr = alt["pbrMetallicRoughness"]
    farbe, normale, orm = BREITE[teil]
    neu = {"name": alt["name"], "doubleSided": True, "pbrMetallicRoughness": {k: v for k, v in pbr.items() if k in ("baseColorFactor", "metallicFactor", "roughnessFactor")}}
    stamm = f"schmied_s1_{teil}_"

    def ablegen(b, name, **wie):
        b.save(os.path.join(ziel, name), **wie)
        print(f"  {name}: {b.width} x {b.height}, {os.path.getsize(os.path.join(ziel, name)) // 1024} KiB")
        return aus.bild(name)
    jpg = dict(format="JPEG", quality=QUALITAET, subsampling=0, optimize=True)
    if "baseColorTexture" in pbr:
        neu["pbrMetallicRoughness"]["baseColorTexture"] = ablegen(kleiner(bild(pbr["baseColorTexture"]["index"]), farbe), stamm + "farbe.jpg", **jpg)
    if "normalTexture" in alt:
        neu["normalTexture"] = ablegen(kleiner(bild(alt["normalTexture"]["index"]), normale, True), stamm + "normal.png", format="PNG", optimize=True)
    if "metallicRoughnessTexture" in pbr:
        b = bild(pbr["metallicRoughnessTexture"]["index"])
        werte = np.unique(np.asarray(b).reshape(-1, 3), axis=0)
        if len(werte) == 1:  # überall gleich: Zahlen statt Bild
            neu["pbrMetallicRoughness"].update(roughnessFactor=round(int(werte[0][1]) / 255, 4), metallicFactor=round(int(werte[0][2]) / 255, 4))
        else:
            neu["pbrMetallicRoughness"]["metallicRoughnessTexture"] = ablegen(kleiner(b, orm), stamm + "orm.png", format="PNG", optimize=True)
    if "emissiveTexture" in alt:
        neu["emissiveFactor"] = alt["emissiveFactor"]
        neu["emissiveTexture"] = ablegen(kleiner(bild(alt["emissiveTexture"]["index"]), farbe), stamm + "leuchten.jpg", **jpg)
        neu["extensions"] = {"KHR_materials_emissive_strength": alt["extensions"]["KHR_materials_emissive_strength"]}
    aus.j["materials"].append(neu)
    return len(aus.j["materials"]) - 1


def aufteilen(teile, endung):
    """Netze einer Stufe ohne Endung im Namen, der Blasebalg in seine beweglichen Teile zerlegt."""
    aus = {}
    for name, (d, ort, tangenten) in teile.items():
        if name.endswith(endung) if endung else True:
            stamm = name[:len(name) - len(endung)] if endung else name
            stamm = UMBENANNT.get(stamm, stamm)
            stuecke_ = {stamm: normalen_richten(d) if endung else d}
            if stamm == "Blasebalg_Koerper":
                stuecke_ = koerper_teilen(stuecke_[stamm], endung)
            elif stamm == "Blasebalg_Gestell":
                stuecke_ = gestell_teilen(stuecke_[stamm])
                if endung == "_15":
                    bolzen = {"Blasebalg_Gestell": [], "Blasebalg_Zug": []}
                    gestell_teilen(normalen_richten(teile["Blasebalg_Gestell_40"][0]), bolzen)
                    assert all(bolzen.values())
                    for n, b in bolzen.items():
                        stuecke_[n] = np.concatenate([stuecke_[n], *b])
            for n, x in stuecke_.items():
                aus[n] = (x, ort, tangenten)
    return aus


def normalen_richten(d):
    """Ecknormalen, die von der Fläche wegzeigen (beim Vereinfachen der Fernstufen entstanden), durch die Flächennormale ersetzen."""
    flaeche = np.cross(d[:, 1, :3] - d[:, 0, :3], d[:, 2, :3] - d[:, 0, :3])
    flaeche /= np.maximum(np.linalg.norm(flaeche, axis=1, keepdims=True), 1e-12)
    falsch = (d[..., 3:6] * flaeche[:, None]).sum(-1) < 0
    if not falsch.any():
        return d
    print(f"  Ecknormalen gerichtet: {falsch.sum()} in {falsch.any(1).sum()} Dreiecken")
    d = d.copy()
    n = np.broadcast_to(flaeche[:, None], d[..., 3:6].shape)[falsch]
    d[falsch, 3:6] = n
    t = d[falsch, 8:11]
    t = t - n * (t * n).sum(1, keepdims=True)
    lang = np.linalg.norm(t, axis=1, keepdims=True)
    d[falsch, 8:11] = np.where(lang > 1e-4, t / np.maximum(lang, 1e-12), d[falsch, 8:11])
    return d


def haube_buendig(d):
    """
    Die Innenseiten der Haube beginnen unten 9 bis 18 cm hinter der Ziegelwand der Esse; auf dieser Stufe lag im Licht der Glut ein schwarzer Streifen.
    Drei Schrägen (hinten, links, rechts) schließen sie: unten bündig vor den Ziegeln, 42 cm höher an der Haube. Bild, Normale und Tangente kommen von der Haubenfläche
    dahinter, das übrige Netz bleibt unverändert.
    """
    p, mitte = d[..., :3].astype("f8"), d[..., :3].mean(1)
    n = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0])
    n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
    seite = 0.6913 * (mitte[:, 1] - 2.48)
    unten, oben = 2.485, 2.9
    # Fußlinie vor den Ziegeln und die Kante an der Haube in 2,9 m Höhe: je Stelle (x, z unten, x, z oben). Vorn springt die Innenseite der Pfeiler 5,5 cm vor.
    seite_links = [(-3.868, -0.36, -3.836, -0.563), (-3.868, -0.78, -3.836, -0.92), (-3.923, -0.86, -3.836, -1.0), (-3.923, -1.555, -3.836, -1.633)]
    seite_rechts = [(-5.9 - xu + d_, zu, -5.9 - xo, zo) for (xu, zu, xo, zo), d_ in zip(seite_links, (0, 0, 0.011, 0.011))][::-1]
    flaechen = {
        "hinten": ((abs(n[:, 2]) > 0.9) & (mitte[:, 2] < -1.59) & (mitte[:, 2] > -1.66), 2, [seite_links[-1], seite_rechts[0]]),
        "links": ((abs(n[:, 0]) > 0.6) & (abs(mitte[:, 0] + 4.105 - seite) < 0.04), 0, seite_links),
        "rechts": ((abs(n[:, 0]) > 0.6) & (abs(mitte[:, 0] + 1.795 + seite) < 0.04), 0, seite_rechts),
    }
    neu = [d]
    for name, (wahl, achse, linie) in flaechen.items():
        ebene = [a for a in range(3) if a != achse]
        wand = d[wahl].astype("f8")
        assert len(wand) > 3, name

        def probe(ort):
            """Ecke der Haubenfläche (alle 12 Werte) an dieser Stelle, längs der Achse gesehen."""
            a, b, c = (wand[:, k][:, ebene] for k in range(3))
            q = np.array([ort[k] for k in ebene])
            u, v, w = b - a, c - a, q - a
            nenner = u[:, 0] * v[:, 1] - u[:, 1] * v[:, 0]
            nenner = np.where(abs(nenner) < 1e-12, 1e-12, nenner)
            s, t = (w[:, 0] * v[:, 1] - w[:, 1] * v[:, 0]) / nenner, (u[:, 0] * w[:, 1] - u[:, 1] * w[:, 0]) / nenner
            aussen = np.maximum(np.maximum(-s, -t), s + t - 1)
            i = aussen.argmin()
            assert aussen[i] < 0.2, (name, ort, aussen[i])
            return wand[i, 0] * (1 - s[i] - t[i]) + wand[i, 1] * s[i] + wand[i, 2] * t[i]
        if len(linie) == 2:  # die lange Rückseite in acht Felder teilen
            linie = [tuple(np.array(linie[0]) * (1 - f) + np.array(linie[1]) * f) for f in np.linspace(0, 1, 9)]
        breit, hoch, gitter = len(linie) - 1, 2, {}
        for i, (xu, zu, xo, zo) in enumerate(linie):
            fuss, kopf = np.array((xu, unten, zu)), np.array((xo, oben, zo))
            for k in range(hoch + 1):
                ort = fuss + (kopf - fuss) * k / hoch
                gitter[i, k] = np.concatenate([ort, probe(ort)[3:]])
        teil = np.array([[gitter[e] for e in drei] for i in range(breit) for k in range(hoch)
                         for drei in (((i, k), (i + 1, k), (i + 1, k + 1)), ((i, k), (i + 1, k + 1), (i, k + 1)))])
        nn = np.cross(teil[:, 1, :3] - teil[:, 0, :3], teil[:, 2, :3] - teil[:, 0, :3])
        nn = (nn / np.linalg.norm(nn, axis=1, keepdims=True))[:, None]
        assert (nn[:, 0] * (np.array([-2.95, 1.5, -0.8]) - teil[:, 0, :3])).sum(1).min() > 0, f"{name} zeigt nicht zur Glut"
        # Licht und Relief wie auf der Haubenfläche dahinter (Normale und Tangente von dort), sonst hebt sich die Schräge als dunkles Feld ab
        for a, b in ((3, 6), (8, 11)):
            teil[..., a:b] /= np.linalg.norm(teil[..., a:b], axis=-1, keepdims=True)
        teil[..., 11] = np.sign(teil[..., 11])
        assert (teil[..., 3:6] * nn).sum(-1).min() > 0.4, f"{name}: Normale der Haube weicht zu weit ab"
        neu.append(teil.astype("<f4"))
        print(f"  Schräge {name}: {len(teil)} Dreiecke, UV {teil[..., 6:8].reshape(-1, 2).min(0).round(3)} bis {teil[..., 6:8].reshape(-1, 2).max(0).round(3)}")
    return np.concatenate(neu)


def main():
    teile, ziel = json.load(open(sys.argv[1], encoding="utf-8")), sys.argv[2]
    os.makedirs(ziel, exist_ok=True)
    aus = Datei()
    for teil, dateien in teile.items():
        print(teil)
        stoff = stoff_bauen(aus, teil, dateien["nah"], ziel) if teil in BREITE else stoff_ohne_bild(aus, dateien["nah"])
        nummern = {}
        for endung in ("", "_40", "_15"):
            if endung and "fern" not in dateien:
                continue
            for name, (d, ort, tangenten) in aufteilen(netze(dateien["fern"] if endung else dateien["nah"]), endung).items():
                if teil == "rauchfang":
                    d = haube_buendig(d)
                punkt = DREHPUNKT.get(name)
                if punkt:
                    d = d.copy()
                    d[:, :, :3] -= np.array(punkt, "f4")
                    ort = punkt
                if endung:
                    aus.knoten(name + endung, d, (0, 0, 0), stoff, tangenten, nummern[name])  # Kind der Nahfassung: bewegt sich mit ihr
                else:
                    nummern[name] = aus.knoten(name, d, ort, stoff, tangenten)
    aus.speichern(os.path.join(ziel, "schmied_s1_ausstattung.glb"))
    print("Summe", sum(os.path.getsize(os.path.join(ziel, f)) for f in os.listdir(ziel)) // 1024, "KiB")


def stoff_ohne_bild(aus, pfad):
    alt, = lesen(pfad)[0]["materials"]
    aus.j["materials"].append({"name": alt["name"], "doubleSided": True, "pbrMetallicRoughness": alt["pbrMetallicRoughness"]})
    return len(aus.j["materials"]) - 1


if __name__ == "__main__":
    main()
