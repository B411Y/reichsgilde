"""Prueft die Relief-Richtung aller Modelle mit Normalkarte: Tangenten (Bitangente im Bild nach oben) und Gruenkanal (Gruen nach oben).

  python tools/modelle/relief/pruefen.py                    alle Modelle unter game/assets; Rueckgabe 1 bei einem Befund
  python tools/modelle/relief/pruefen.py <datei.glb> [...]  nur diese Dateien, auch ausserhalb des Projekts (vor dem Einbau)
  python tools/modelle/relief/pruefen.py --selbsttest       Testkoerper mit bekannter Form: falsch gebaut muss er gemeldet werden
  python tools/modelle/relief/pruefen.py --belege           gruen_belege.csv neu schreiben (Karten, die der C#-Test nicht lesen kann: WebP, JPEG)

Noch nicht berichtigte Dateien stehen mit Grund in offen.csv. Eine Datei, die dort steht und stimmt, ist ebenfalls ein Befund: Zeile loeschen.
Dieselbe Pruefung ohne Python laeuft in der CI: tests/Reichsgilde.Core.Tests/ReliefrichtungTests.cs.
"""
import csv
import hashlib
import io
import sys
from pathlib import Path

import numpy as np
from PIL import Image

from glb_relief import FALSCH_AB, GRUEN_AB, Glb, bitangente_falsch, gruen_wert, import_dreht_gruen

HIER = Path(__file__).resolve().parent
ASSETS = HIER.parents[2] / "game" / "assets"
_werte = {}


def tangenten(g):
    """Schlechtester Anteil falscher Flaeche ueber alle Netze mit Normalkarte und eigenen Tangenten (ohne Tangenten rechnet Godot sie richtig)."""
    schlimm = 0.0
    for _, _, _, q, stoff in g.flaechen():
        a = q["attributes"]
        uv = a.get(f"TEXCOORD_{stoff['normalTexture'].get('texCoord', 0)}")
        if "TANGENT" not in a or uv is None:
            continue
        ort = g.zugriff(a["POSITION"])
        ecken = g.zugriff(q["indices"]) if "indices" in q else np.arange(len(ort))
        schlimm = max(schlimm, bitangente_falsch(ort, g.zugriff(a["NORMAL"]), g.zugriff(a["TANGENT"]), g.zugriff(uv), ecken))
    return schlimm


def karten(g):
    """Je Normalkarte: Name, Bytes und ob Godot ihren Gruenkanal beim Import umkehrt."""
    for nr in sorted({g.bildnummer(m["normalTexture"]["index"]) for m in g.j.get("materials", []) if "normalTexture" in m}):
        daten, datei = g.bild(nr)
        name = g.j["images"][nr].get("name", str(nr))
        # Von Godot selbst ausgelagerte Bilder (<modell>_<bild>.png) tragen den Schalter ebenfalls
        neben = [datei] if datei else [g.pfad.parent / f"{g.pfad.stem}_{name}.{e}" for e in ("png", "jpg", "webp")]
        yield name, daten, any(import_dreht_gruen(p) for p in neben)


def gruen(g):
    """Schlechtester Wert der Wirbelprobe ueber alle Normalkarten, so wie das Spiel sie nach dem Import liest."""
    schlimm = 1.0
    for _, daten, dreht in karten(g):
        s = hashlib.sha256(daten).hexdigest()
        if s not in _werte:
            _werte[s] = gruen_wert(daten)
        schlimm = min(schlimm, -_werte[s] if dreht else _werte[s])
    return schlimm


def messen(g):
    t, w = tangenten(g), gruen(g)
    return ([("tangente", f"Bitangente auf {t:.0%} der Flaeche nach unten")] if t >= FALSCH_AB else []) + (
        [("gruen", f"Gruenkanal zeigt nach unten (Wirbelprobe {w:.2f})")] if w < GRUEN_AB else [])


def modelle():
    for p in sorted(ASSETS.rglob("*.glb")):
        if "privat" not in p.relative_to(ASSETS).parts:
            g = Glb(p)
            if any("normalTexture" in m for m in g.j.get("materials", [])):
                yield p.relative_to(ASSETS).as_posix(), g


def testkoerper(w, gruen_hoch=True, gespiegelt=False):
    """Eine Platte mit Halbkugel und Mulde als GLB: Karte nach glTF, w = 1 richtig, w = -1 falsch."""
    import json
    import struct
    s = 256
    y, x = np.mgrid[0:s, 0:2 * s] + 0.5
    n = np.zeros((s, 2 * s, 3))
    n[..., 2] = 1
    for mitte, vz in ((s / 2, 1), (1.5 * s, -1)):
        dx, dy = (x - mitte) / (s * 0.36), -(y - s / 2) / (s * 0.36)
        r = dx * dx + dy * dy
        n[r < 0.97] = np.stack([vz * dx, vz * dy, np.sqrt(np.clip(1 - r, 0, 1))], -1)[r < 0.97]
    if not gruen_hoch:
        n[..., 1] *= -1
    puffer = io.BytesIO()
    Image.fromarray((n * 127.5 + 128).clip(0, 255).astype("u1")).save(puffer, "PNG")
    u = np.array([[0, 0], [1, 0], [1, 1], [0, 1]], "<f4")
    t = np.tile(np.array([1, 0, 0, w], "<f4"), (4, 1))
    if gespiegelt:
        u[:, 0] = 1 - u[:, 0]
        t *= [-1, 1, 1, -1]
    felder = [np.array([[-1, .5, 0], [1, .5, 0], [1, -.5, 0], [-1, -.5, 0]], "<f4"), np.tile(np.array([0, 0, 1], "<f4"), (4, 1)), u, t.astype("<f4"),
              np.array([0, 3, 2, 0, 2, 1], "<u2")]
    teile, sichten = b"", []
    for d in [f.tobytes() for f in felder] + [puffer.getvalue()]:
        teile += b"\0" * (-len(teile) % 4)
        sichten.append({"buffer": 0, "byteOffset": len(teile), "byteLength": len(d)})
        teile += d
    arten = [("VEC3", 5126, 4), ("VEC3", 5126, 4), ("VEC2", 5126, 4), ("VEC4", 5126, 4), ("SCALAR", 5123, 6)]
    j = json.dumps({"asset": {"version": "2.0"}, "meshes": [{"name": "Platte", "primitives": [
        {"attributes": {"POSITION": 0, "NORMAL": 1, "TEXCOORD_0": 2, "TANGENT": 3}, "indices": 4, "material": 0}]}],
        "materials": [{"normalTexture": {"index": 0}}], "textures": [{"source": 0}], "images": [{"name": "karte", "mimeType": "image/png", "bufferView": 5}],
        "accessors": [{"bufferView": i, "type": a, "componentType": k, "count": c} for i, (a, k, c) in enumerate(arten)], "bufferViews": sichten,
        "buffers": [{"byteLength": len(teile)}]}).encode()
    j += b" " * (-len(j) % 4)
    return Glb("testkoerper.glb", struct.pack("<III", 0x46546C67, 2, 28 + len(j) + len(teile)) + struct.pack("<II", len(j), 0x4E4F534A) + j
               + struct.pack("<II", len(teile), 0x004E4942) + teile)


def selbsttest():
    faelle = [("richtig", testkoerper(1), []), ("richtig, UV gespiegelt", testkoerper(1, gespiegelt=True), []), ("w verkehrt", testkoerper(-1), ["tangente"]),
              ("w verkehrt, UV gespiegelt", testkoerper(-1, gespiegelt=True), ["tangente"]), ("Gruen nach unten", testkoerper(1, False), ["gruen"])]
    gut = True
    for name, g, soll in faelle:
        ist = [a for a, _ in messen(g)]
        gut &= ist == soll
        print("in Ordnung" if ist == soll else "FEHLER", "|", name, "| gemeldet:", ist or "nichts")
    return 0 if gut else 1


def main(args):
    if "--selbsttest" in args:
        return selbsttest()
    if "--belege" in args:
        zeilen = {}
        for datei, g in modelle():
            for name, daten, _ in karten(g):
                if not daten.startswith(b"\x89PNG"):
                    zeilen[datei, name] = (datei, name, hashlib.sha256(daten).hexdigest(), f"{gruen_wert(daten):.2f}")
        with open(HIER / "gruen_belege.csv", "w", encoding="utf-8", newline="") as f:
            csv.writer(f, lineterminator="\n").writerows([("datei", "bild", "sha256", "wirbelprobe"), *(zeilen[k] for k in sorted(zeilen))])
        print(len(zeilen), "Belege")
        return 0
    if args:
        befunde = [(a, m) for a in args for m in messen(Glb(a))]
        for a, (_, text) in befunde:
            print(f"{a}: {text}")
        print("Befund" if befunde else "in Ordnung")
        return 1 if befunde else 0
    with open(HIER / "offen.csv", encoding="utf-8", newline="") as f:
        offen = {(z["datei"], z["art"]): z["grund"] for z in csv.DictReader(f)}
    ist = {(datei, art): text for datei, g in modelle() for art, text in messen(g)}
    for k in sorted(set(ist) - set(offen)):
        print(f"NEU: {k[0]}: {ist[k]}")
    for k in sorted(set(offen) - set(ist)):
        print(f"ERLEDIGT: {k[0]} ({k[1]}) stimmt inzwischen, Zeile in offen.csv loeschen")
    print(f"{len(ist)} Befunde, davon {len(set(ist) & set(offen))} auf der offenen Liste")
    for grund in sorted(set(offen.values())):
        print(f"  offen, {grund}: {sum(g == grund for g in offen.values())}")
    return 1 if set(ist) != set(offen) else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
