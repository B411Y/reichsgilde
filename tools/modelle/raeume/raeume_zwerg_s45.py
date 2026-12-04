"""Hinterzimmer und Bibliothek fuer die Wohnhaeuser Zwerg Stufe 4 (Stadtpalais) und 5 (Stadthof).

    blender -b --factory-startup --python tools/modelle/raeume/raeume_zwerg_s45.py -- --haus=wohnhaus_zwerg_s4_g1 --raum=hinterzimmer|bibliothek
            [--ziel=<ordner>] [--ohne-ao] [--bilder=<ordner>]

Eigene Fassung statt `raeume_s45.py --volk=zwerg` (die gemeinsame Datei ruft die Zwergen-Schicht nicht auf): sie legt zuerst die Zwergen-Schicht von
raeume_zwerg_s23.py an (Zwergenhoehen, Trim-Sheet raeume_innen_trim_zwerg, Gruppen wohnhaus_zwerg_raeume_innen) und danach wie raeume_s45.py den Versatz
aus wohnhaus_zwerg_s45_masse.modul_versatz(stufe, geschoss): Hinterzimmer im 1. Obergeschoss, Bibliothek im 2. Obergeschoss (rechteckig, nicht die
Dachbibliothek). Gebacken wird nichts (--ohne-ao): die Verdeckung ist die der Zellen „hinterzimmer_s23“ und „bibliothek_s23“ im Atlas der Raeume der Zwerge.
"""
import os
import sys

sys.dont_write_bytecode = True
HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HIER)
sys.path.insert(0, os.path.join(os.path.dirname(HIER), "neubau"))

if __name__ == "__main__":
    import raeume_zwerg_s23 as Z
    Z.schicht_anlegen()
    import raeume_s23 as base
    import wohnhaus_zwerg_s45_masse as masse
    HM = base.HM
    HM.stufe_setzen = lambda stufe: None
    HM.raum_versatz = lambda form, stufe, raum: masse.modul_versatz(stufe, 1 if raum == "hinterzimmer" else 2)
    opt = Z.R.optionen()
    if "ziel" in opt: base.ZIEL = opt["ziel"]
    base.main()
