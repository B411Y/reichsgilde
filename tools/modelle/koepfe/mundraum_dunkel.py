#!/usr/bin/env python3
"""Nimmt dem Mundraum eines Menschenkopfs das Leuchten (27.12.2026: weiße Fläche hinter den Zähnen).

Beim Export blieb der Faktor des Leuchtens (0,85) stehen, die dunkle Leuchttextur dazu fehlt. Ohne Textur leuchtet der Mundraum fast weiß, unabhängig vom Licht. Geändert wird nur diese Angabe
im JSON-Teil der GLB-Datei, Netze und Texturen bleiben Byte für Byte gleich.

Aufruf: python3 mundraum_dunkel.py <datei.glb> [weitere.glb …]     (nur Standardbibliothek)

Geprüft werden erst alle Dateien, dann wird geschrieben: genau ein Stoff „m_<m|w><1-4>_Mundraum“, ohne Leuchttextur, Leuchten dreimal 0,85. Passt etwas nicht, bricht das Skript mit Code 1 ab
und ändert keine Datei. Ist das Leuchten schon weg, bleibt die Datei unberührt.
"""
import json, os, re, struct, sys

STOFF, LEUCHTEN = re.compile(r"m_[mw][1-4]_Mundraum(\.\d+)?"), 0.85


def dunkel(pfad):
    """Der neue Inhalt der Datei, None ohne Änderung."""
    with open(pfad, "rb") as f: b = f.read()
    if len(b) < 20 or b[:4] != b"glTF" or b[16:20] != b"JSON" or struct.unpack_from("<I", b, 8)[0] != len(b): raise ValueError("keine vollständige GLB-Datei")
    n, = struct.unpack_from("<I", b, 12)
    j = json.loads(b[20:20 + n])
    faelle = [m for m in j.get("materials", []) if "Mundraum" in m.get("name", "")]
    if len(faelle) != 1 or not STOFF.fullmatch(faelle[0]["name"]): raise ValueError(f"erwartet genau einen Stoff m_<m|w><1-4>_Mundraum, gefunden: {[m['name'] for m in faelle]}")
    m = faelle[0]
    if "emissiveTexture" in m: raise ValueError("der Mundraum hat eine Leuchttextur")
    if "emissiveFactor" not in m: return None
    wert = m["emissiveFactor"]
    if len(wert) != 3 or any(abs(w - LEUCHTEN) > 1e-4 for w in wert): raise ValueError(f"Leuchten {wert} statt dreimal {LEUCHTEN}")
    del m["emissiveFactor"]
    text = json.dumps(j, separators=(",", ":"), ensure_ascii=False).encode()
    if len(text) > n: raise ValueError(f"JSON-Teil wäre {len(text) - n} Bytes zu lang")
    neu = b[:20] + text.ljust(n) + b[20 + n:]
    if len(neu) != len(b) or neu[20 + n:] != b[20 + n:] or json.loads(neu[20:20 + n]) != j: raise ValueError("Gegenprobe fehlgeschlagen")
    return neu


if __name__ == "__main__":
    if len(sys.argv) < 2: sys.exit("Aufruf: python3 mundraum_dunkel.py <datei.glb> [weitere.glb ...]")
    fertig = []
    for pfad in sys.argv[1:]:
        try: fertig.append((pfad, dunkel(pfad)))
        except (OSError, ValueError) as e: sys.exit(f"Abbruch, keine Datei geändert: {pfad}: {e}")
    for pfad, neu in fertig:
        if neu is not None:
            with open(pfad + ".neu", "wb") as f: f.write(neu)
            os.replace(pfad + ".neu", pfad)
        print(f"{pfad}: {'schon dunkel, unverändert' if neu is None else 'Leuchten entfernt'}")
