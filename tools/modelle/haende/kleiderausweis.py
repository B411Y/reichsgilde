"""Ausweis der Kleiderdateien an den neuen Körper binden, nach ansetzen.py und g1_kragendatei.py.

    python3 kleiderausweis.py <Ordner mit kragen_*.json> <kleid_*.glb …>

Netzsumme und Punktzahl des Körpers rechnet das Spiel (KleiderKragen.Netzsumme) und schreibt sie in kragen_<Körper>.json. Hier wandern sie nur in die
Extras des Knotens Oberteil. Passt der Ausweis nicht, nimmt das Spiel die Datei nicht und schneidert langsam selbst.
"""

import json
import os
import sys

from ansetzen import Glb

for pfad in sys.argv[2:]:
    g = Glb(pfad)
    oben = next(n for n in g.j["nodes"] if n.get("name") == "Oberteil")["extras"]
    plan = json.load(open(os.path.join(sys.argv[1], f"kragen_{oben['koerper']}.json"), encoding="utf-8"))
    plan = {k.lower(): v for k, v in plan.items()}
    oben["koerper_pruefsumme"], oben["koerper_punkte"] = plan["pruefsumme"], plan["punkte"]
    g.schreiben(pfad, {})
    print(os.path.basename(pfad), oben["koerper_pruefsumme"], oben["koerper_punkte"])
