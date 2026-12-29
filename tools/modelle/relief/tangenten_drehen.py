"""Dreht in einer GLB nur das Vorzeichen w der Tangenten um, wenn die Bitangente durchgehend nach unten zeigt. Alles andere bleibt byte-gleich.

  python tools/modelle/relief/tangenten_drehen.py <datei.glb> [...]        schreibt die Dateien neu und nennt die geaenderten Bytes
  python tools/modelle/relief/tangenten_drehen.py --ab=0.94 <datei.glb>    dreht auch, wenn einzelne Ecken an Kanten schon stimmen (gemittelte Normalen)
"""
import sys
from pathlib import Path

import numpy as np

from glb_relief import Glb, bitangente_falsch

AB = next((float(a[5:]) for a in sys.argv[1:] if a.startswith("--ab=")), 0.99)
for pfad in (Path(a) for a in sys.argv[1:] if not a.startswith("--")):
    alt = pfad.read_bytes()
    g = Glb(pfad, alt)
    tangenten = {}
    for _, name, _, q, _ in g.flaechen():
        a = q["attributes"]
        if "TANGENT" not in a:
            continue
        ecken = g.zugriff(q["indices"]) if "indices" in q else np.arange(len(g.zugriff(a["POSITION"])))
        uv = g.zugriff(a[f"TEXCOORD_{g.j['materials'][q['material']]['normalTexture'].get('texCoord', 0)}"])
        falsch = bitangente_falsch(g.zugriff(a["POSITION"]), g.zugriff(a["NORMAL"]), g.zugriff(a["TANGENT"]), uv, ecken)
        tangenten.setdefault(a["TANGENT"], []).append((name, falsch))
    if not tangenten or min(f for l in tangenten.values() for _, f in l) < AB:
        print(f"{pfad.name}: nicht durchgehend falsch, unveraendert:", {n: round(f, 3) for l in tangenten.values() for n, f in l})
        continue
    neu, stellen = bytearray(alt), set()
    for nr in tangenten:
        ab, schritt, t, k, n = g.lage(nr)
        assert t == np.dtype("<f4") and k == 4
        for i in range(n):
            o = g.daten_ab + ab + i * schritt + 15        # hoechstes Byte von w, darin das Vorzeichen
            if o not in stellen:
                neu[o] ^= 0x80
                stellen.add(o)
    pfad.write_bytes(neu)
    geaendert = {i for i in np.flatnonzero(np.frombuffer(alt, "u1") != np.frombuffer(bytes(neu), "u1")).tolist()}
    print(f"{pfad.name}: {len(alt)} Bytes, geaendert {len(geaendert)}, davon an w-Stellen {len(geaendert & stellen)}, Tangenten {len(stellen)}")
