"""G-1 Schritt 3f/3g: vorab gerechnete Kragendateien game/daten/kragen_<Körper>.json, die fertigen Netze oberteil_<Körper>.res und
hals_<Körper>.res und die Anteile kopfbindung_<Schnitt>.json der Gugel neu schreiben. Sie gehören zusammen, immer alle kopieren.

python3 g1_kragendatei.py GODOT ZIELORDNER [ARTEN]      (Projekt vorher bauen und importieren; ZIELORDNER darf keine Kragendateien enthalten)
Rechnet mit dem Code des Spiels (KleiderKragenplan.Rechnen über Kleiderprobe.cs, headless). Nötig nach jeder Änderung an einem Körper in
game/assets/modelle/figuren/koerper oder an kleidmass_<Körper>.json. Bei Änderungen am Bau des Oberteils
zusätzlich KleiderKragenplan.Fassung erhöhen. Danach die Dateien nach game/daten kopieren. KleiderKragenplanTests.cs vergleicht sie mit einer frischen Rechnung.
Ausnahme: Hat ein Körper eine Kleiderdatei (game/assets/modelle/figuren/kleidung/kleid_<Körper>.glb), bleiben seine zwei .res weg, sonst läge das Hemd doppelt im Spiel.
"""
import subprocess
import sys
from pathlib import Path

godot, ziel = sys.argv[1], Path(sys.argv[2]).resolve()
arten = sys.argv[3] if len(sys.argv) > 3 else "0,1,4,5,6,7,8,9"
if any(ziel.glob("kragen_*.json")):
    sys.exit(f"{ziel} enthält schon Kragendateien, bitte neuen Ordner nennen")
spiel = Path(__file__).resolve().parents[2] / "game"
sys.exit(subprocess.run([godot, "--headless", "--path", str(spiel), "--script", "res://scripts/Kleiderprobe.cs", "--",
                         f"--kleiderprobe={ziel}", "--kragendatei=1", f"--arten={arten}"]).returncode)
