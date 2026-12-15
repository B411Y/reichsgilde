"""Raumbudget für die GLB-Nahmodelle einschließlich Innen-Props.

Aufruf aus dem Arbeitsbaum: python3 tests/innen_props_budget.py [--vollstaendig]
Konservative Obergrenze: alte Körper mitrechnen, alle Kaufstücke, volle Regale,
je Arbeitsplatz die größte mögliche Form. Keine Figuren, Partikel oder UI.
"""
import argparse
import json
from pathlib import Path
import struct
import sys

SPIEL = Path(__file__).resolve().parents[1] / "game"
GRENZEN = (100_000, 20)


def glb(pfad):
    with pfad.open("rb") as datei:
        magic, version, laenge, anzahl, art = struct.unpack("<4sIII4s", datei.read(20))
        if (magic, version, art) != (b"glTF", 2, b"JSON") or laenge != pfad.stat().st_size:
            raise ValueError(f"{pfad}: keine vollständige GLB 2")
        return json.loads(datei.read(anzahl))


def knoten(g, stufe=None):
    """Jede Instanz aus der aktiven Szene zählt, unbenutzte Netze zählen nicht."""
    def besuch(i, raum):
        n = g["nodes"][i]
        name = n.get("name", "")
        if stufe is not None:
            if name in ("Stufe1", "Stufe2", "Stufe3") and name != f"Stufe{stufe}":
                return
            if int(n.get("extras", {}).get("stufe", 1)) > stufe:
                return
            if name.startswith("Raum_"):
                raum = name
        yield raum, name, n
        for kind in n.get("children", []):
            yield from besuch(kind, raum)
    for wurzel in g["scenes"][g.get("scene", 0)]["nodes"]:
        yield from besuch(wurzel, None)


def netz(g, n, quelle):
    zahl, stoffe = 0, set()
    if "mesh" in n:
        for p in g["meshes"][n["mesh"]]["primitives"]:
            zugriff = p["indices"] if "indices" in p else p["attributes"]["POSITION"]
            ecken = g["accessors"][zugriff]["count"]
            modus = p.get("mode", 4)
            if modus == 4:
                zahl += ecken // 3
            elif modus in (5, 6):
                zahl += max(0, ecken - 2)
            stoffe.add((quelle, p.get("material", -1)))
    return zahl, stoffe


def prop_messen(pfad):
    g = glb(pfad)
    zahl, stoffe = 0, set()
    for _, _, n in knoten(g):
        dreiecke, material = netz(g, n, pfad)
        zahl += dreiecke
        stoffe.update(material)
    if not zahl:
        raise ValueError(f"{pfad}: kein sichtbares Dreiecksnetz")
    return zahl, stoffe


def raeume(g, stufe, props, modelle):
    aktiv = list(knoten(g, stufe))
    for raum in sorted({ort for ort, _, _ in aktiv if ort}):
        anker, stoffe, werk = set(), set(), {}
        zahl = 0
        for ort, name, n in aktiv:
            if ort == raum:
                anker.add(name)
                dreiecke, material = netz(g, n, "Bestand")
                zahl += dreiecke
                stoffe.update(material)
        for p in props:
            if p["abStufe"] > stufe or p.get("braucht", p["id"]) not in modelle:
                continue
            plaetze = anker.intersection(p["anker"])
            if not plaetze or p["id"] not in modelle:
                continue
            dreiecke, material = modelle[p["id"]]
            stoffe.update(material)
            if p["art"] == "Werkstueck":
                for platz in plaetze:
                    werk[platz] = max(werk.get(platz, 0), dreiecke)
            elif p["art"] == "Regal":
                zahl += dreiecke * len(plaetze) * (3 if p["paritaet"] == 0 else 2)
            else:
                zahl += dreiecke * len(p["positionen"])
        yield raum, zahl + sum(werk.values()), len(stoffe)


def pruefen(spiel, vollstaendig):
    katalog = json.loads((spiel / "daten/innen_props.json").read_text(encoding="utf-8"))
    modelle, fehlt = {}, []
    for p in katalog:
        pfad = spiel / p["datei"].removeprefix("res://")
        if pfad.is_file():
            modelle[p["id"]] = prop_messen(pfad)
        else:
            fehlt.append(p["id"])
    print(f"{len(modelle)}/{len(katalog)} Prop-GLBs vorhanden. Grenzen je Raum: {GRENZEN[0]} Dreiecke, {GRENZEN[1]} Materialien.")
    if fehlt:
        print("Teilprüfung ohne fehlende Props und ohne dynamische Platzhalter:", ", ".join(fehlt))
    fehler = 0
    for beruf in sorted({p["beruf"] for p in katalog}):
        g = glb(spiel / "assets/modelle/innen" / (beruf.lower() + "_innen.glb"))
        props = [p for p in katalog if p["beruf"] == beruf]
        for stufe in (1, 2, 3):
            for raum, zahl, stoffe in raeume(g, stufe, props, modelle):
                ok = zahl <= GRENZEN[0] and stoffe <= GRENZEN[1]
                print(f"{beruf:11} S{stufe} {raum:19} {zahl:7} {stoffe:3}", "OK" if ok else "ÜBER GRENZE")
                fehler += not ok
    return 1 if fehler or (fehlt and vollstaendig) else 0


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--vollstaendig", action="store_true", help="Auch fehlende Prop-Dateien als Fehler werten.")
    try:
        sys.exit(pruefen(SPIEL, parser.parse_args().vollstaendig))
    except (OSError, KeyError, ValueError, IndexError, struct.error) as fehler:
        sys.exit(f"Fehler beim Lesen der Raumdaten: {fehler}")
