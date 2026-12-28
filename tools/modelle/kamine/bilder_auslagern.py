# Legt die eingebetteten Bilder eines .glb als eigene Dateien daneben (<name>_<bild>.png) und verweist im .glb darauf (27.12.2026). Eingebettet
# entpackte Godot sie beim ersten Betreten auf dem Hauptfaden (rund 0,3 s); als eigene Texturen laden sie grafikkartenfertig. Pixel unveraendert.
#   python bilder_auslagern.py <datei.glb> [...]
import json, os, struct, sys

for pfad in sys.argv[1:]:
    r = open(pfad, "rb").read()
    n = struct.unpack("<I", r[12:16])[0]
    j = json.loads(r[20:20 + n])
    daten = r[28 + n:]
    bilder = [i for i in j.get("images", []) if "bufferView" in i]
    if not bilder:
        continue
    stamm = os.path.splitext(os.path.basename(pfad))[0]
    weg = set()
    for b in bilder:
        k = b.pop("bufferView")
        v = j["bufferViews"][k]
        o = v.get("byteOffset", 0)
        rolle = b["name"].rsplit("_", 1)[-1].lower()
        datei = f"{stamm}_{rolle}." + b.pop("mimeType").split("/")[1].replace("jpeg", "jpg")
        open(os.path.join(os.path.dirname(pfad), datei), "wb").write(daten[o:o + v["byteLength"]])
        b["uri"] = datei
        weg.add(k)
    neu, puffer, nummer = [], bytearray(), {}
    for k, v in enumerate(j["bufferViews"]):
        if k in weg:
            continue
        o = v.get("byteOffset", 0)
        puffer += b"\0" * (-len(puffer) % 4)
        nummer[k] = len(neu)
        neu.append(dict(v, byteOffset=len(puffer)))
        puffer += daten[o:o + v["byteLength"]]
    for a in j["accessors"]:
        a["bufferView"] = nummer[a["bufferView"]]
    j["bufferViews"] = neu
    puffer += b"\0" * (-len(puffer) % 4)
    j["buffers"] = [{"byteLength": len(puffer)}]
    text = json.dumps(j, separators=(",", ":")).encode()
    text += b" " * (-len(text) % 4)
    open(pfad, "wb").write(struct.pack("<III", 0x46546C67, 2, 28 + len(text) + len(puffer)) + struct.pack("<II", len(text), 0x4E4F534A) + text
                           + struct.pack("<II", len(puffer), 0x004E4942) + puffer)
    print(stamm, len(bilder), "Bilder ausgelagert,", (28 + len(text) + len(puffer)) // 1024, "KiB bleiben")
