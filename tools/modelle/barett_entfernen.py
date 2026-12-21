"""SI-3: Altes Barett ohne Neu-Export aus einer Figuren-GLB nehmen.

python tools/modelle/barett_entfernen.py QUELLE.glb NEU.glb
Ein gemeinsamer Skin und das Material Figur bleiben den anderen Teilen erhalten.
Nur für die beiden bekannten Formate der alten Figuren, keine glTF-Erweiterungen.
"""
import json
from pathlib import Path
import struct
import sys


def lesen(daten):
    magic, version, laenge, n, typ = struct.unpack_from("<4sIII4s", daten)
    if (magic, version, laenge, typ) != (b"glTF", 2, len(daten), b"JSON"):
        raise ValueError("Keine GLB 2.0")
    g = json.loads(daten[20:20+n])
    binteil = daten[28+n:]
    if (struct.unpack_from("<I4s", daten, 20+n) != (len(binteil), b"BIN\0")
            or len(g["buffers"]) != 1 or "uri" in g["buffers"][0]
            or not 0 <= len(binteil) - g["buffers"][0]["byteLength"] <= 3
            or g.get("extensionsUsed") or g.get("images")
            or any("sparse" in a for a in g["accessors"])):
        raise ValueError("Unerwarteter GLB-Aufbau")
    return g, binteil


def verweise(g):
    """Alle Accessor-Verweise als Paare aus Objekt und Schlüssel."""
    for netz in g["meshes"]:
        for p in netz["primitives"]:
            yield p, "indices"
            for feld in [p["attributes"], *p.get("targets", [])]:
                for art in feld:
                    yield feld, art
    for clip in g["animations"]:
        for s in clip["samplers"]:
            yield s, "input"
            yield s, "output"
    for haut in g["skins"]:
        yield haut, "inverseBindMatrices"


def verdichten(g, feld, weg):
    neu = {}
    behalten = []
    for i, eintrag in enumerate(g[feld]):
        if i not in weg:
            neu[i] = len(behalten)
            behalten.append(eintrag)
    g[feld] = behalten
    return neu


def entfernen(daten):
    g, binteil = lesen(daten)
    treffer = [i for i, n in enumerate(g["nodes"]) if n["name"] in ("Barett", "Zub_barett")]
    if not treffer:
        return daten
    index, = treffer
    hut = g["nodes"][index]
    netz = hut["mesh"]
    if (hut.get("children") or len(g["skins"]) != 1 or len(g["materials"]) != 1
            or g["materials"][0]["name"] != "Figur" or hut["skin"] != 0):
        raise ValueError("Unerwartete Bindung des Baretts")

    knoten = verdichten(g, "nodes", {index})
    entfernt = g["meshes"][netz]
    netze = verdichten(g, "meshes", {netz})
    for szene in g["scenes"]:
        szene["nodes"] = [knoten[i] for i in szene["nodes"] if i != index]
    for n in g["nodes"]:
        if "children" in n:
            n["children"] = [knoten[i] for i in n["children"] if i != index]
        if "mesh" in n:
            n["mesh"] = netze[n["mesh"]]
    for haut in g["skins"]:
        haut["joints"] = [knoten[i] for i in haut["joints"]]
        if "skeleton" in haut:
            haut["skeleton"] = knoten[haut["skeleton"]]
    for clip in g["animations"]:
        for kanal in clip["channels"]:
            ziel = kanal["target"]
            ziel["node"] = knoten[ziel["node"]]

    # Nur exklusive Daten des Huts herausnehmen, auch JOINTS und WEIGHTS.
    # Vorher bereits ungenutzte Daten anderer Teile bleiben unangetastet.
    weg = {o[k] for o, k in verweise(dict(meshes=[entfernt], animations=[], skins=[]))}
    weg.difference_update(o[k] for o, k in verweise(g))
    bloecke = {g["accessors"][i]["bufferView"] for i in weg}
    indices = verdichten(g, "accessors", weg)
    for o, k in verweise(g):
        o[k] = indices[o[k]]
    bloecke.difference_update(a["bufferView"] for a in g["accessors"])
    nummern = verdichten(g, "bufferViews", bloecke)
    for a in g["accessors"]:
        a["bufferView"] = nummern[a["bufferView"]]

    neu = bytearray()
    for block in g["bufferViews"]:
        start = block.get("byteOffset", 0)
        block["byteOffset"] = len(neu)
        neu.extend(binteil[start:start + block["byteLength"]])
        neu.extend(b"\0" * (-len(neu) % 4))
    g["buffers"][0]["byteLength"] = len(neu)
    text = json.dumps(g, ensure_ascii=False, separators=(",", ":")).encode()
    text += b" " * (-len(text) % 4)
    kopf = struct.pack("<4sIII4s", b"glTF", 2, 28+len(text)+len(neu), len(text), b"JSON")
    return kopf + text + struct.pack("<I4s", len(neu), b"BIN\0") + neu


if __name__ == "__main__":
    quelle, ziel = map(Path, sys.argv[1:])
    ergebnis = entfernen(quelle.read_bytes())
    with ziel.open("xb") as ausgabe:
        ausgabe.write(ergebnis)
