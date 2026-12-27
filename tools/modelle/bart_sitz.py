#!/usr/bin/env python3
"""Setzt die Bärte der Ruheform ohne Lücke auf die Haut und packt die Strähnenzöpfe (Bartzopf, Gabelbart).

Aufruf:  python3 tools/modelle/bart_sitz.py                     nur die Menschenbärte auf die Haut setzen (mehrfach gefahrlos)
         python3 tools/modelle/bart_sitz.py <Werkstatt-Ordner>  dazu Menschen-Vollbart (m12d), Bartzopf und Gabelbart aus der Charakter-Werkstatt (nicht im Repository)

Die vier Menschenbärte stammen von einem anderen Kopfnetz und schwebten auf den Spielköpfen 4 bis 6 mm über der Haut.
Jede Strähne rückt als Ganzes auf ihren nächsten Hautpunkt; ihre Wurzel steckt danach wie bei Halbling und Zwergin 0,5 mm in der Haut.
Format der .gz: je Teil Anzahl, Punkte je Strähne (32), XYZ in Metern. Braucht NumPy und SciPy.
"""
import gzip
import json
import struct
import sys
from pathlib import Path

import numpy as np
from scipy.spatial import cKDTree

FIGUREN = Path(__file__).resolve().parents[2] / "game/assets/modelle/figuren"
ZIEL = FIGUREN / "baerte/vorschau"
TIEFE = .0005


def haut(datei):
    b = gzip.decompress((FIGUREN / datei).read_bytes())
    nv, nt = struct.unpack("<ii", b[:8])
    v = np.frombuffer(b, "<f4", nv * 3, 20).reshape(-1, 3).astype(float)
    t = np.frombuffer(b, "<i4", nt * 3, 20 + nv * 12).reshape(-1, 3)
    w = np.random.default_rng(1).dirichlet((1, 1, 1), 160)
    n = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]])
    n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-12
    if (n * (v[t].mean(1) - [0, .03, .01])).sum(1).mean() < 0: n = -n
    return np.einsum("wk,tkx->twx", w, v[t]).reshape(-1, 3), np.repeat(n, 160, 0)


def lesen(pfad):
    b, i = gzip.decompress(pfad.read_bytes()), 0
    while i < len(b):
        n, s = struct.unpack_from("<ii", b, i)
        yield np.frombuffer(b, "<f4", n * s * 3, i + 8).reshape(n, s, 3).astype(float)
        i += 8 + n * s * 12


def schreiben(pfad, teile):
    roh = b"".join(struct.pack("<ii", *p.shape[:2]) + (np.round(p * 131072) / 131072).astype("<f4").tobytes() for p in teile)
    with open(pfad, "wb") as f, gzip.GzipFile(filename="", mode="wb", fileobj=f, compresslevel=9, mtime=0) as g: g.write(roh)


def aufsetzen(bart, punkte, normalen):
    baum, teile = cKDTree(punkte), []
    for p in lesen(ZIEL / (bart + ".gz")):
        i = baum.query(p[:, 0])[1]
        weg = punkte[i] - normalen[i] * TIEFE - p[:, 0]
        # Nachbarn rücken gemeinsam, sonst kreuzen sich Strähnen an Falten der Haut
        d, k = cKDTree(p[:, 0]).query(p[:, 0], min(9, len(p)))
        glatt = (weg[k] * np.exp(-(d / .004) ** 2)[..., None]).sum(1) / np.exp(-(d / .004) ** 2).sum(1)[:, None]
        neu = p + glatt[:, None]
        rest = p[:, 0] + weg - neu[:, 0]                    # die Wurzel sitzt genau, der Rest der Strähne gleicht über ein Viertel aus
        neu += rest[:, None] * np.clip(1 - np.arange(p.shape[1]) / 8, 0, 1)[None, :, None]
        j = baum.query(neu[:, 0])[1]
        print(f"{bart}: {len(p)} Strähnen, vorher {np.median(((p[:, 0] - punkte[i]) * normalen[i]).sum(1)) * 1000:.1f} mm, "
              f"jetzt höchstens {((neu[:, 0] - punkte[j]) * normalen[j]).sum(1).max() * 1000:.1f} mm über der Haut")
        # Dicht unter der Nase ist die Nasenunterseite manchmal die nächste Haut: dort wüchse ein helles Büschel (54 Strähnen des Schnurrbarts)
        teile.append(neu[~((np.abs(neu[:, 0, 0]) < .012) & (neu[:, 0, 1] > -.014))])
    schreiben(ZIEL / (bart + ".gz"), teile)


def zopf_lesen(pfad):
    b = pfad.read_bytes()
    lang = struct.unpack_from("<I", b, 4)[0]
    kopf = json.loads(b[8:8 + lang])
    return kopf, b[8 + lang:]


def stuecke(v, zahl, anteil, zufall):
    """Ein Band trägt nur zwölf Punkte und läuft spitz aus. Darum liegt jede Zopfsträhne in kurzen, versetzten, überlappenden Stücken."""
    aus = []
    for s in v[zufall.permutation(len(v))[:int(len(v) * anteil)]]:
        a = -zufall.uniform(0, 15)
        while a < 84:
            von, bis = max(a, 0), min(a + 24, 95)
            if bis - von > 6:
                x = np.linspace(von, bis, zahl)
                aus.append(np.stack([np.interp(x, np.arange(96), s[:, k]) for k in range(3)], 1))
            a += 15
    return np.stack(aus)


def glb(pfad, netze):
    STOFF = {"kern": ((.3, .3, .3), 0, .95), "leder": ((.12, .062, .030), 0, .8), "ring": ((.83, .58, .22), .85, .38), "endband": ((.12, .062, .030), 0, .8)}
    j = {"asset": {"version": "2.0"}, "scene": 0, "scenes": [{"nodes": []}], "nodes": [], "meshes": [], "materials": [], "accessors": [], "bufferViews": []}
    puffer = b""
    def feld(a, art, typ, ziel, grenzen=False):
        nonlocal puffer
        j["bufferViews"].append({"buffer": 0, "byteOffset": len(puffer), "byteLength": a.nbytes, "target": ziel})
        x = {"bufferView": len(j["bufferViews"]) - 1, "componentType": art, "count": len(a), "type": typ}
        if grenzen: x["min"], x["max"] = a.min(0).tolist(), a.max(0).tolist()
        j["accessors"].append(x); puffer += a.tobytes() + b"\0" * (-a.nbytes % 4)
        return len(j["accessors"]) - 1
    for name, v, n, idx, uv in netze:
        farbe, metall, rauh = STOFF[name.split("_")[0]]
        j["materials"].append({"name": name, "pbrMetallicRoughness": {"baseColorFactor": [*farbe, 1], "metallicFactor": metall, "roughnessFactor": rauh}})
        j["meshes"].append({"name": name, "primitives": [{"attributes": {"POSITION": feld(v.astype("<f4"), 5126, "VEC3", 34962, True), "NORMAL": feld(n.astype("<f4"), 5126, "VEC3", 34962),
                                                                          "TEXCOORD_0": feld(uv.astype("<f4"), 5126, "VEC2", 34962)},
                            "indices": feld(idx.astype("<u2"), 5123, "SCALAR", 34963), "material": len(j["materials"]) - 1}]})
        j["nodes"].append({"name": name, "mesh": len(j["meshes"]) - 1}); j["scenes"][0]["nodes"].append(len(j["nodes"]) - 1)
    j["buffers"] = [{"byteLength": len(puffer)}]
    text = json.dumps(j, separators=(",", ":")).encode(); text += b" " * (-len(text) % 4)
    pfad.write_bytes(struct.pack("<4sII", b"glTF", 2, 28 + len(text) + len(puffer)) + struct.pack("<I4s", len(text), b"JSON") + text + struct.pack("<I4s", len(puffer), b"BIN\0") + puffer)


def satz(werk, quelle):
    teile = []
    for teil in ("haupt", "kinn", "schnauzer", "wange", "kotelette", "uebergang"):
        b = (werk / f"bart_{quelle}_{teil}.tfx").read_bytes()
        n, s = struct.unpack_from("<ii", b, 4)
        teile.append(np.frombuffer(b, "<f4", n * s * 4, 160).reshape(n, s, 4)[..., :3].astype(float))
    return teile


def zopfbart(werk, name, quelle, ansatz, vorgabe, anteil):
    zufall = np.random.default_rng(7)
    teile = satz(werk, f"{quelle}_z_m1")
    netze = []
    for nr, a in enumerate(json.loads((werk / f"zopf_ansatz_z_m1_{ansatz}.json").read_text())["ansaetze"]):
        kopf, roh = zopf_lesen(werk / (a.get("datei", vorgabe) + ".zopf"))
        for f in kopf["flaechen"]:
            def hol(x, art, spalten): return np.frombuffer(roh, art, f["felder"][x][1] // 4, f["felder"][x][0]).reshape(-1, spalten)
            v = hol("v", "<f4", 3).astype(float) + a["ort"]
            if f["name"] == "haar": teile.append(stuecke(v[::2].reshape(kopf["straehnen"], 96, 3), 32, anteil, zufall))
            else: netze.append((f"{f['name']}_{nr}", v, hol("n", "<f4", 3), hol("idx", "<u4", 1).reshape(-1, 3)[:, ::-1].reshape(-1, 1), hol("uv", "<f4", 2)))     # Godot wickelt im Uhrzeigersinn, glTF dagegen
    schreiben(ZIEL / (name + ".gz"), teile)
    glb(ZIEL / (name + "_zopf.glb"), netze)
    print(name, [len(p) for p in teile], [(x[0], len(x[1])) for x in netze], (ZIEL / (name + ".gz")).stat().st_size)


def main():
    if len(sys.argv) > 1:       # am 12.12.2026 abgenommen: R12 Stufe 4, Satz m12d
        schreiben(ZIEL / "mensch_vollbart.gz", satz(Path(sys.argv[1]) / "assets/m_m1", "vollbart_m12d"))
    punkte, normalen = haut("frisuren/m/m_m1.bin.gz")
    for bart in ("mensch_vollbart", "mensch_kurzbart", "schnurrbart", "kinnbart"): aufsetzen(bart, punkte, normalen)
    if len(sys.argv) > 1:
        werk = Path(sys.argv[1]) / "assets/z_m1"
        zopfbart(werk, "bartzopf", "bartzopf4", "mitte_a4", "zopf_mitte_fertig", .5)
        zopfbart(werk, "gabelbart", "gabelbart5", "gabel_m3", "", .66)


if __name__ == "__main__":
    main()
