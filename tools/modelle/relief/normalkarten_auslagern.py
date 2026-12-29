"""Legt die Normalkarten einer GLB als eigene Dateien daneben und laesst Godot dort beim Import den Gruenkanal umkehren.

Fuer Fremdpakete, deren Karten nach DirectX gemalt sind (Gruen nach unten). Den Schalter process/normal_map_invert_y gibt es nur bei eigenstaendigen
Bilddateien; in der .glb.import streicht Godot ihn ohne Meldung (geprueft mit Godot 4.7.2 am 29.12.2026). Die Bilddaten bleiben byte-gleich, es wird nichts neu gepackt.

  python tools/modelle/relief/normalkarten_auslagern.py <datei.glb> [...]   (nur Standardbibliothek, laeuft auch in Blender)
"""
import json
import os
import struct
import sys

KOPF = """[remap]

importer="texture"
type="CompressedTexture2D"

[deps]

source_file="res://{res}"

[params]

compress/mode=2
compress/high_quality=true
compress/normal_map=1
mipmaps/generate=true
roughness/mode=0
process/normal_map_invert_y=true
detect_3d/compress_to=0
"""


def auslagern(pfad):
    with open(pfad, "rb") as f:
        r = f.read()
    n = struct.unpack_from("<I", r, 12)[0]
    j, daten = json.loads(r[20:20 + n]), r[28 + n:]
    ordner, stamm = os.path.dirname(os.path.abspath(pfad)), os.path.splitext(os.path.basename(pfad))[0]
    normal, sonst = set(), set()
    for m in j.get("materials", []):
        for halter, art in ((m, "normalTexture"), (m, "occlusionTexture"), (m, "emissiveTexture"),
                            (m.get("pbrMetallicRoughness", {}), "baseColorTexture"), (m.get("pbrMetallicRoughness", {}), "metallicRoughnessTexture")):
            if art in halter:
                t = j["textures"][halter[art]["index"]]
                quellen = [e["source"] for e in t.get("extensions", {}).values() if "source" in e] + ([t["source"]] if "source" in t else [])
                (normal if art == "normalTexture" else sonst).update(quellen)
    if normal & sonst:
        raise SystemExit(f"{stamm}: ein Bild ist Normalkarte und zugleich etwas anderes")
    weg, dateien = set(), []
    for i in sorted(normal):
        b = j["images"][i]
        if "bufferView" not in b:
            continue
        s = j["bufferViews"][b["bufferView"]]
        datei = f"{stamm}_{b['name']}." + b.pop("mimeType").split("/")[1].replace("jpeg", "jpg")
        ziel = os.path.join(ordner, datei)
        with open(ziel, "wb") as f:
            f.write(daten[s.get("byteOffset", 0):][:s["byteLength"]])
        if not os.path.exists(ziel + ".import"):
            res = os.path.relpath(ziel, ordner[:ordner.replace("\\", "/").rindex("/assets/")]).replace("\\", "/")
            with open(ziel + ".import", "w", encoding="utf-8", newline="\n") as f:
                f.write(KOPF.format(res=res))
        weg.add(b.pop("bufferView"))
        b["uri"] = datei
        dateien.append(datei)
    if not weg:
        return []
    puffer, sichten, nummer = bytearray(), [], {}
    for k, s in enumerate(j["bufferViews"]):
        if k in weg:
            continue
        puffer += b"\0" * (-len(puffer) % 4)
        nummer[k] = len(sichten)
        sichten.append(dict(s, byteOffset=len(puffer)))
        puffer += daten[s.get("byteOffset", 0):][:s["byteLength"]]
    for eintrag in j["accessors"] + j["images"]:
        if "bufferView" in eintrag:
            eintrag["bufferView"] = nummer[eintrag["bufferView"]]
    puffer += b"\0" * (-len(puffer) % 4)
    j["bufferViews"], j["buffers"] = sichten, [{"byteLength": len(puffer)}]
    text = json.dumps(j, separators=(",", ":")).encode()
    text += b" " * (-len(text) % 4)
    with open(pfad, "wb") as f:
        f.write(struct.pack("<III", 0x46546C67, 2, 28 + len(text) + len(puffer)) + struct.pack("<II", len(text), 0x4E4F534A) + text
                + struct.pack("<II", len(puffer), 0x004E4942) + puffer)
    return dateien


if __name__ == "__main__":
    for p in sys.argv[1:]:
        print(os.path.basename(p), auslagern(p))
