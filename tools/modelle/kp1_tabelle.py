"""Fasst JSONL-Messreihen von kp1_kontakt.py zusammen. Übergabe ZIEL und einer oder
mehrerer Quellordner. Bei einem neuen Lauf derselben Kombination zählt der letzte Ordner.
"""
import json
import sys
from pathlib import Path
from collections import defaultdict

def passform(id, name):
    return ['Stadt M · Barett' if name=='Barett' else 'Stadt M · Gugel', 'Stadt W · Leinenkappe', 'M · '+name, 'W · '+name][id]

def tabelle(ordner, ziel):
    daten = {}
    for verzeichnis in ordner:
        for path in sorted(verzeichnis.glob('*.jsonl')):
            for text in path.read_text(encoding="utf-8").splitlines():
                id, name, clip, bilder, schnitt, selbst, d, fehler = json.loads(text)
                daten[id, name, clip] = (bilder, schnitt, selbst, d, fehler)
    gruppen = defaultdict(dict)
    for (id, name, clip), werte in daten.items():
        gruppen[id, name][clip] = werte
    for (id, name), gruppe in gruppen.items():
        assert len(gruppe) == [18, 16, 71, 71][id], (name,len(gruppe))
    assert len(gruppen) == 41, len(gruppen)
    md = [
        "# KP-1 · Kontaktprüfung der Menschen", "",
        "Gemessen mit Blender 5.2.5 auf der CPU. Alle Abstände sind in Millimetern angegeben. "
        "Ein Bild zählt pro Kombination aus Modell, Netz und Kopfbedeckung einmal.", "",
        "| Passform | Reihen | Bilder | Schnitte | kleinster Abstand | engste Probe |",
        "|---|---:|---:|---:|---:|---|"]
    for key, gruppe in sorted(gruppen.items()):
        knapp = min(gruppe,key=lambda clip: gruppe[clip][3])
        werte = list(gruppe.values())
        md.append(f"| {passform(*key)} | {len(werte)} | {sum(w[0] for w in werte)} | {sum(w[1]+w[2] for w in werte)} | {gruppe[knapp][3]:.3f} | {knapp} |")
    md.extend(["","## Messverfahren","",
        "Die Dreiecke jeder Kopfbedeckung werden gegen die sichtbare Haut, Kopf, Haar und übrige Kleidung des zugehörigen Körpers geprüft. "
        "Bei Hüten auf der Frauenhaube zählt die Haube mit. Für Haube, Bänder, Gugel, Kragen und Zipfel zählt die Spalte Eigen auch Schnitte zwischen nicht benachbarten Dreiecken des gemeinsamen Netzes. "
        "Geteilte Nahtpunkte sind ausgenommen. Das Minimum ist der kleinste beidseitige Eckpunkt-Flächen-Abstand zum Gegenkörper. "
        "Kreuzende Kanten prüft der Dreieckstest zusätzlich. Extremstellen zwischen zwei Kanten oder zwei Zeitproben können näher liegen.", "",
        "Stadtmodelle nutzen Walk_M bzw. Walk_W mit allen Schlüsselzeiten, die gemittelte Standpose mit Atembewegung für Stand und Gespräch sowie die gebackenen Bilder mit Halbwertgenauigkeit und Zwischenbildern. "
        "Die Gugel wird zusätzlich an beiden Grenzen des Nachlaufs geprüft. Die Arbeitsmodelle enthalten je 47 Clips. Für jeden Clip werden alle gespeicherten Schlüsselzeiten von Nah- und Fernnetz geprüft, für die zwölf VAT-Clips zusätzlich gebackene Positionen und lineare Zwischenbilder. "
        "Einige nahe beieinanderliegende Schlüsselzeiten zählen doppelt. Die Anzahl ist daher keine Wiedergabefrequenz.", "",
        "Die elf Kopf-Idles sind Zusatzproben mit den Winkelkurven aus KopfIdle bei 30 Bildern/s am Kopfknochen. "
        "Eine Wende des ganzen Modells verändert die gegenseitigen Abstände nicht. Die Löschkette verwendet Gehen, Eilen, Stehen und Buecken. "
        "Werkzeuge, Lasten, Umgebungsobjekte, das abgeschaltete Vorgängerrig und externe Frisurenkarten sind nicht Teil dieser Prüfung. "
        "Die Gangprüfung verwendet die GLB-Knochen und die Achselformen des Stadtmodells. Sie erfasst keine vollständige Physiksimulation und keine dynamischen Übergänge zwischen Clips.", "",
        "## Einzelmessungen"])
    for key, gruppe in sorted(gruppen.items()):
        md.extend(["", "### "+passform(*key), "", "| Clip | Bilder | gegen Körper oder Kleidung | Eigen | Minimum mm | erstes Fehlerbild |","|---|---:|---:|---:|---:|---:|"])
        for clip, (n, fremd, eigen, d, fehler) in gruppe.items():
            md.append(f"| {clip} | {n} | {fremd} | {eigen} | {d:.3f} | {fehler if fehler is not None else '–'} |")
    print(len(gruppen), len(daten), sum(w[0] for w in daten.values()), sum(w[1]+w[2] for w in daten.values()), min(w[3] for w in daten.values()))
    with ziel.open('x',encoding='utf-8') as datei:
        datei.write('\n'.join(md)+'\n')

if __name__ == '__main__':
    tabelle([Path(p) for p in sys.argv[2:]],Path(sys.argv[1]))
