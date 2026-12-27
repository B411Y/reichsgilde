# Menschenkamine: dunkle Linie am Uebergang von der schraegen Haube zur senkrechten Putzflaeche (27.12.2026). Die schmale Leiste dort lag im Bildblatt
# dicht am Rand ihres Putzstuecks; verkleinert (Mipmaps) mischte sich Holz und Stein des Nachbarstuecks hinein. Die UV solcher Punkte ruecken auf 20
# Bildpunkte Abstand vom Rand. Farbe, Normalen und Rauheit teilen die UV.  Braucht NumPy und Pillow.
#   python naht.py <kamin_mensch.glb, Bilder ausgelagert> [weitere ...]
import os, struct, sys
import numpy as np
from PIL import Image
from stuben import Glb

ABSTAND = 20
for pfad in sys.argv[1:]:
    g = Glb(pfad)
    roh = bytearray(open(pfad, "rb").read())
    start = 28 + struct.unpack("<I", roh[12:16])[0]
    geaendert = 0
    bild = g.j["images"][0]   # das Farbblatt
    hell = np.asarray(Image.open(os.path.join(os.path.dirname(pfad), bild["uri"])).convert("L")).astype(float)
    hoch, breit = hell.shape
    for netz in g.j["meshes"]:
        for p in netz["primitives"]:
            ort = g.werte(p["attributes"]["POSITION"])
            i = p["attributes"]["TEXCOORD_0"]
            a = g.j["accessors"][i]
            v = g.j["bufferViews"][a["bufferView"]]
            assert a["componentType"] == 5126 and "byteStride" not in v
            ab = start + v.get("byteOffset", 0) + a.get("byteOffset", 0)
            uv = g.werte(i).copy()
            for k in np.flatnonzero((ort[:, 1] > 1.36) & (ort[:, 1] < 1.42)):
                spalte, zeile = int(uv[k, 0] * breit), int(uv[k, 1] * hoch)
                links, rechts = max(spalte - 30, 0), min(spalte + 30, breit)
                reihen = np.median(hell[max(zeile - ABSTAND + 1, 0):zeile + ABSTAND, links:rechts], axis=1)   # je Bildzeile
                putz = np.median(hell[max(zeile - 50, 0):zeile + 50, links:rechts])
                if putz < 150:   # kein heller Putz (Stein, Ziegel, Holz): bleibt
                    continue
                fremd = np.flatnonzero(np.abs(reihen - putz) > 35) + max(zeile - ABSTAND + 1, 0)
                if len(fremd) == 0:
                    continue
                neu = fremd.max() + ABSTAND if np.median(fremd) <= zeile else fremd.min() - ABSTAND
                uv[k, 1] = neu / hoch
                geaendert += 1
            roh[ab:ab + uv.nbytes] = uv.astype(np.float32).tobytes()
    open(pfad, "wb").write(roh)
    print(pfad.replace("\\", "/").split("/")[-1], geaendert, "Punkte verschoben")
