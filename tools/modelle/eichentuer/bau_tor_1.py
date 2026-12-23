"""Bogentor des Schmieds, beschlagen (ET-5, 22.12.2026): Geometrie mit Sculta, Nah- und Fernfassung.
Aufruf: python -I bau_tor_1.py <Zielordner>   (Zielordner darf nicht vorhanden sein)
Nutzt tor() aus bau_tuer_2.py (Nahfassung, unveraendert) und baut dazu tor_fern(): Platte mit Segmentbogen, sechs Baender, Mittelkanten, Schuh, Schloss."""
import importlib.util, json, sys
from pathlib import Path
hier = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location('bau_tuer_2', hier / 'bau_tuer_2.py'); bt = importlib.util.module_from_spec(spec); spec.loader.exec_module(bt)

INNEN, ANSATZ, STICH, DY, BH = 1.11, 2.61, 0.115, 0.052, 0.062

def kante(x):
    r = (INNEN ** 2 + STICH ** 2) / (2 * STICH)
    return ANSATZ + STICH - r + ((r ** 2 - x * x) ** 0.5)

def tor_fern():
    s = bt.Skript()
    xs = [-INNEN + k * INNEN / 3 for k in range(7)]                     # sieben Punkte entlang des Bogens
    pts = [(-INNEN, 0.0), (INNEN, 0.0)] + [(x, kante(x) - 0.01) for x in reversed(xs)]
    s.prisma('e_platte', pts, -DY, DY)
    for ei, e in enumerate((-1, 1)):
        for i, z in enumerate((0.45, 1.35, 2.25)):
            L = 0.84 * INNEN
            s.box(f's_band{ei}{i}', L, 0.014, 2 * BH, e * (INNEN - L / 2), -DY - 0.007, z)
        s.box(f's_kante{ei}', 0.04, 0.12, 2.52, e * 0.027, 0, 0.07 + 1.26)
    s.box('s_schuh', 2 * INNEN, 0.12, 0.07, 0, 0, 0.035)
    s.box('s_schloss', 0.24, 0.04, 0.17, -0.20, -DY - 0.02, 0.97)
    return s

if __name__ == '__main__':
    ziel = Path(sys.argv[1]); ziel.mkdir(parents=True)
    bericht = {}
    t, w = bt.schreiben_und_bauen(ziel, 'tor', bt.tor()); bericht['Tor_Nah'] = dict(tris_roh=t, warnungen=w)
    tf, wf = bt.schreiben_und_bauen(ziel, 'tor_fern', tor_fern()); bericht['Tor_Fern'] = dict(tris_roh=tf, warnungen=wf)
    (ziel / 'masse.json').write_text(json.dumps(bericht, indent=1), encoding='utf8')
    print(bericht)
