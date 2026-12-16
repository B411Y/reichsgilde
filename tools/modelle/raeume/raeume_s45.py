"""Hinterzimmer und Bibliothek fuer die Wohnhaeuser Stufe 4 (Stadtpalais) und 5 (Stadthof) - volksneutral.

    blender -b --factory-startup --python tools/modelle/raeume/raeume_s45.py -- --haus=wohnhaus_<volk>_s4_g1 --raum=hinterzimmer|bibliothek
            [--volk=mensch|zwerg|elb|halbling] [--ziel=<ordner>] [--ohne-ao]

Ohne --volk wird das Volk aus dem Hausnamen gelesen. Die Raummodule sind die der Stufe 2/3 des Volkes (Mensch: raeume_s23.py, sonst
raeume_<volk>_s23.py; gleiche Moebel, gleiche Masse, gleiche Fenster: Paar zur Gasse und ein Fenster in der rechten Wand, Tuer zum Flur links);
dieses Skript legt sie nur an ihren Platz im Haus der Stufe 4/5: Hinterzimmer im Obergeschoss, separate Bibliotheksansicht auf Hoehe des Dachbodens (rechteckige
Bibliothek, nicht die Dachbibliothek). Den Versatz liefert `modul_versatz(stufe, geschoss)` aus wohnhaus_<volk>_s45_masse.py; ein neues
Volk braucht nur diese Masse-Datei. Regel: Raummodule liegen nur an freien Aussenwaenden (rechte Wand und Gassenwand ohne Anbau davor).
Die gebackene Verdeckung ist die der Zellen „hinterzimmer_s23“ und „bibliothek_s23“ im Atlas der Raeume des Volkes (das Modul ist gleich):
mit --ohne-ao wird nichts neu gebacken und der Atlas bleibt unberuehrt; nur die UV2 wird in die Zelle gelegt.
"""
import importlib
import os
import sys

sys.dont_write_bytecode = True
HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HIER)
sys.path.insert(0, os.path.join(os.path.dirname(HIER), "neubau"))

BASIS = {"mensch": "raeume_s23", "zwerg": "raeume_zwerg_s23", "elb": "raeume_elb_s23", "halbling": "raeume_halbling_s23"}


def volk_lesen():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    opt = dict((a[2:].split("=", 1) + ["1"])[:2] for a in args if a.startswith("--"))
    return opt.get("volk") or opt["haus"].split("_")[1], opt


if __name__ == "__main__":
    volk, opt = volk_lesen()
    base = importlib.import_module(BASIS[volk])
    masse = importlib.import_module(f"wohnhaus_{volk}_s45_masse")
    HM = base.HM
    HM.stufe_setzen = lambda stufe: None
    HM.raum_versatz = lambda form, stufe, raum: masse.modul_versatz(stufe, 1 if raum == "hinterzimmer" else 2)
    if "ziel" in opt: base.ZIEL = opt["ziel"]
    base.main()
