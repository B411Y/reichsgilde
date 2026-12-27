#!/usr/bin/env python3
"""Nimmt dem Mundraum aller Editor-Köpfe das Leuchten (27.12.2026: weiße Fläche hinter den Zähnen).

Beim Export blieb der Faktor des Leuchtens (0,85) stehen, die dunkle Leuchttextur dazu fehlt. Ohne Textur leuchtet der Mundraum fast weiß, unabhängig vom Licht. Geändert wird nur diese Angabe
im JSON-Teil der GLB-Datei, Netze und Texturen bleiben Byte für Byte gleich. Aufruf: python3 mundraum_dunkel.py     (nur Standardbibliothek)
"""
import glob, json, os, struct

F = os.path.abspath(os.path.join(os.path.dirname(__file__), "../../../game/assets/modelle/figuren/**/*.glb"))
for pfad in sorted(glob.glob(F, recursive=True)):
    b = open(pfad, "rb").read(); n, = struct.unpack_from("<I", b, 12); j = json.loads(b[20:20 + n])
    faelle = [m for m in j.get("materials", []) if "Mundraum" in m.get("name", "") and "emissiveTexture" not in m and any(m.get("emissiveFactor", []))]
    if not faelle: continue
    for m in faelle: del m["emissiveFactor"]
    neu = json.dumps(j, separators=(",", ":"), ensure_ascii=False).encode()
    assert len(neu) <= n, pfad
    open(pfad, "wb").write(b[:20] + neu.ljust(n) + b[20 + n:])
    print(os.path.basename(pfad), [m["name"] for m in faelle])
