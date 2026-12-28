# Wohnstuben der Elben und Halblinge ab Stufe 2: Das Wandstueck hinter dem Kamin (Flicken an der alten Herdstelle, unterhalb der Taefelungsoberkante)
# lag mit halb so hohem Streifen des Trimblatts da (v 0,7 bis 0,8 statt 0 bis 0,2) und sah neben der Taefelung verwischt aus (28.12.2026).
# Nur diese UV aendern sich; ein zweiter Lauf aendert nichts.   Braucht NumPy.
#   python wandstueck.py <wohnhaus_..._innen.glb> [...]
import struct, sys
import numpy as np
from stuben import Glb

for pfad in sys.argv[1:]:
    g = Glb(pfad)
    roh = bytearray(open(pfad, "rb").read())
    start = 28 + struct.unpack("<I", roh[12:16])[0]
    geaendert = 0
    for p in g.j["meshes"][g.knoten["Raum"]["mesh"]]["primitives"]:
        i = p["attributes"]["TEXCOORD_0"]
        a = g.j["accessors"][i]
        v = g.j["bufferViews"][a["bufferView"]]
        assert a["componentType"] == 5126 and "byteStride" not in v
        ab = start + v.get("byteOffset", 0) + a.get("byteOffset", 0)
        uv = g.werte(i).copy()
        ort = g.werte(p["attributes"]["POSITION"])
        dreiecke = g.werte(p["indices"]).astype(np.int64).reshape(-1, 3)
        flicken = np.array([np.ptp(ort[d][:, 0]) < 0.01 and ort[d][:, 1].max() < 1.11 and np.ptp(ort[d][:, 2]) > 1.3
                            and uv[d][:, 1].min() > 0.69 and uv[d][:, 1].max() < 0.81 for d in dreiecke])
        punkte = np.unique(dreiecke[flicken])
        if len(punkte) == 0:
            continue
        assert not np.isin(dreiecke[~flicken], punkte).any(), pfad   # der Flicken teilt keine Punkte mit anderen Flaechen
        uv[punkte, 1] = (uv[punkte, 1] - 0.7) * 2
        roh[ab:ab + uv.nbytes] = uv.astype(np.float32).tobytes()
        geaendert += len(punkte)
    if geaendert:
        open(pfad, "wb").write(roh)
    print(pfad.replace("\\", "/").split("/")[-1], geaendert)
