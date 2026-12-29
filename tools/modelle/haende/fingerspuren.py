"""Fingerspuren aus Bewegungsdateien nehmen: Die Finger stellt im Spiel allein Handansatz.cs aus den geprüften Haltungen in haende.json.

    python3 fingerspuren.py <bewegungen.glb …>      (schreibt jede Datei am selben Ort neu; nach raumbewegungen.py und raumhaltung_frau.py nötig)
"""

import sys

from ansetzen import FINGER, Glb, packe

for pfad in sys.argv[1:]:
    g = Glb(pfad)
    j = g.j
    weg = 0
    for an in j["animations"]:
        alle = an["channels"]
        an["channels"] = [c for c in alle if j["nodes"][c["target"]["node"]].get("name", "").split("_")[0] not in FINGER[1:]]
        weg += len(alle) - len(an["channels"])
    packe(g)
    g.schreiben(pfad, {})
    print(pfad, "Fingerspuren entfernt:", weg)
