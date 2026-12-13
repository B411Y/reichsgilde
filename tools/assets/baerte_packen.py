#!/usr/bin/env python3
"""Packt die Bartdaten eines Kopfes aus der Charakter-Werkstatt (nicht im Repository) nach game/assets/modelle/figuren/baerte/<kopf>/.

Aufruf:  python3 tools/assets/baerte_packen.py <Werkstatt-Ordner> [kopf]      (Standard: z_m1)

Die Bartdateien (.tfx, .tfxbone, .anker), die Kopfdaten und die Kollisionshülle werden mit gzip gepackt (festes Datum, byteweise
reproduzierbar); das Spiel entpackt sie beim ersten Laden nach user://haar_cache/. Kein Git LFS (Entscheidung des Nutzers H-5, 12.12.2026).
Nur die Dateien, die die Bart-Bausteine laden: je Teil .tfx und .tfxbone, für wange/kinn/kotelette zusätzlich .anker (die großen .anker
von haupt/uebergang/schnauzer braucht die Darstellung nicht). Bilder, JSON und das Zopf-Modell werden unverändert kopiert.
"""
import gzip
import shutil
import sys
from pathlib import Path

TEILE = ["haupt", "uebergang", "schnauzer", "wange", "kinn", "kotelette"]
MIT_ANKER = {"wange", "kinn", "kotelette"}
# Werkstatt-Name des Barts -> Dateien (Katalogkennung steht in game/daten/haar_baerte.json)
BAERTE = {"z_m1": ["vollbart", "kurzbart9"]}
KOPIEREN = {"z_m1": [
    "bart_decal_textur.png", "bart_decal_textur_kurz9.png", "bart_lippenabstand.png", "bart_gesichtsknochen.json",
    "bart_kurzbart9_z_m1_physik.json", "zopf_mischform_j5c.glb",
]}
PACKEN = {"z_m1": ["bart_kopfdaten.bin", "bart_gesichtshuelle.tfxmesh"]}


def packen(quelle: Path, ziel: Path) -> None:
    daten = quelle.read_bytes()
    with open(ziel, "wb") as f:
        with gzip.GzipFile(filename="", mode="wb", fileobj=f, compresslevel=9, mtime=0) as g:
            g.write(daten)


def main() -> None:
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    werk = Path(sys.argv[1]) / "assets"
    kopf = sys.argv[2] if len(sys.argv) > 2 else "z_m1"
    ziel = Path(__file__).resolve().parents[2] / "game/assets/modelle/figuren/baerte" / kopf
    ziel.mkdir(parents=True, exist_ok=True)
    quelle = werk / kopf
    for bart in BAERTE[kopf]:
        for teil in TEILE:
            endungen = ["tfx", "tfxbone"] + (["anker"] if teil in MIT_ANKER else [])
            for e in endungen:
                name = f"bart_{bart}_{kopf}_{teil}.{e}"
                packen(quelle / name, ziel / (name.replace(f"bart_{bart}_{kopf}_", f"{bart}_") + ".gz"))
    for name in PACKEN[kopf]:
        packen(quelle / name, ziel / (name.replace("bart_", "") + ".gz"))
    for name in KOPIEREN[kopf]:
        shutil.copyfile(quelle / name, ziel / name.replace("bart_", "").replace(f"_{kopf}", "").replace("zopf_mischform_j5c", "zopf_mischform"))
    print("fertig:", ziel)


if __name__ == "__main__":
    main()
