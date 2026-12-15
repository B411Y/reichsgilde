"""Köpfe v6/v6o aus PR #629. Aufruf mit Python 3: wimpern_uv.py QUELLE.glb NEU.glb

Die einfarbigen Wimpern benötigen keine Texturatlas-Inseln. Eine Projektion
von vorn liefert auch für die Formziele eine gemeinsame Tangentengrundlage.
Alle bisherigen BufferViews bleiben am selben Platz im Binärblock.
"""
import json
import struct
import sys
from pathlib import Path


def ergaenzen(daten):
    kennung, version, laenge, n, typ = struct.unpack_from("<4sIII4s", daten)
    if (kennung, version, laenge, typ) != (b"glTF", 2, len(daten), b"JSON"):
        raise ValueError("Keine GLB-Datei der Version 2")
    kopf = json.loads(daten[20:20+n])
    binaer = daten[28+n:]
    if (struct.unpack_from("<I4s", daten, 20+n) != (len(binaer), b"BIN\0")
            or kopf["buffers"] != [{"byteLength": len(binaer)}]):
        raise ValueError("Genau ein eingebetteter, ausgerichteter Puffer erwartet")

    wimpern, = [netz for netz in kopf["meshes"] if netz["name"].endswith("_Wimpern")]
    teil, = wimpern["primitives"]
    attribute = teil["attributes"]
    if set(attribute) != {"POSITION", "NORMAL"}:
        raise ValueError("Unerwartete oder bereits ergänzte Wimpern")
    punkte = kopf["accessors"][attribute["POSITION"]]
    ansicht = kopf["bufferViews"][punkte["bufferView"]]
    if (punkte["type"] != "VEC3" or punkte["componentType"] != 5126
            or "sparse" in punkte or ansicht.get("byteStride", 12) != 12):
        raise ValueError("Dicht gepackte XYZ-Koordinaten erwartet")

    # Gleicher Maßstab für beide Achsen, V wächst nach unten.
    links, oben = punkte["min"][0], punkte["max"][1]
    breite = punkte["max"][0] - links
    start = ansicht.get("byteOffset", 0) + punkte.get("byteOffset", 0)
    xyz = struct.iter_unpack("<3f", binaer[start:start + 12 * punkte["count"]])
    uv = b"".join(struct.pack("<2f", (x-links)/breite, (oben-y)/breite) for x, y, _ in xyz)
    attribute["TEXCOORD_0"] = len(kopf["accessors"])
    kopf["accessors"].append(dict(bufferView=len(kopf["bufferViews"]), componentType=5126,
                                  count=punkte["count"], type="VEC2"))
    kopf["bufferViews"].append(dict(buffer=0, byteOffset=len(binaer), byteLength=len(uv), target=34962))
    kopf["buffers"][0]["byteLength"] += len(uv)
    meta = json.dumps(kopf, separators=(",", ":"), ensure_ascii=False).encode()
    meta += b" " * (-len(meta) % 4)
    groesse = len(binaer) + len(uv)
    return (struct.pack("<4sIII4s", b"glTF", 2, 28 + len(meta) + groesse, len(meta), b"JSON")
            + meta + struct.pack("<I4s", groesse, b"BIN\0") + binaer + uv)


if __name__ == "__main__":
    quelle, ziel = map(Path, sys.argv[1:])
    ergebnis = ergaenzen(quelle.read_bytes())
    with ziel.open("xb") as ausgabe:
        ausgabe.write(ergebnis)
