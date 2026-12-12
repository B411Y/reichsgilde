"""Pruefung des Tripo-Strohdachs (Hautuebertrag), PR 1 Pilot Strohdach.

    blender -b --python tools/modelle/neubau/tripo_dach_pruefung.py -- [--satz=mensch_s1] [--modul=k_g6] [--quelle=<glb>] [--datei=<strohdach-glb>]

Liest die Rohdatei (Strohdreiecke je Dachseite, wie tripo_dach.py) und das gebaute Dach und prueft:
  1  Dreieckszahl: Quelle (ausgewaehlte Strohdreiecke) = Ziel (ohne Firstkappe); Fernstufe etwa die Haelfte
  2  Neigung: Ebene durch das Fell jeder Dachseite = Neigung des Satzes +-1 Grad
  3  Durchstoss: keine Ecke unter der Deckungsebene (Bohlen) und nichts ausserhalb der Parzelle (x), des Dachrahmens (y) oder unter der Traufhoehe
  4  Traufe: tiefste Ecken je 0,75-m-Streifen (5. Perzentil in q) liegen auf einer Geraden (Streuung ausgewiesen; Grenze 0,30 m wegen der Strohspitzen)
  5  Huellbox: Ecken innerhalb des Dachrahmens des Moduls (x 0..Breite, y vorn..hinten, z bis Firsthoehe + Kappe)
Meldet jede Zeile als OK/FEHLER und endet mit Exitcode 1 bei Fehlern.
"""
import math
import os
import sys

import numpy as np

HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HIER)
import tripo_dach as T                                    # noqa: E402


def lesen(datei):
    import bpy
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=datei)
    aus = {}
    for o in bpy.data.objects:
        if o.type != "MESH": continue
        me = o.data
        me.calc_loop_triangles()
        v = np.array([c.co[:] for c in me.vertices]); t = np.array([x.vertices[:] for x in me.loop_triangles])
        aus[o.name.split(".")[0]] = (v, t)
    return aus


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    opt = dict((a[2:].split("=", 1) + ["1"])[:2] for a in args if a.startswith("--"))
    satz, modul = opt.get("satz", "mensch_s1"), opt.get("modul", "k_g6")
    datei = opt.get("datei", os.path.join(T.ZIEL_GLB, f"strohdach_{satz}.glb"))
    quelle = opt.get("quelle", T.QUELLE)
    ziel = lesen(datei)
    # Quelle
    v, f, uv, bild = T.lade_roh(quelle)
    px = T.bild_farben(bild)
    n_quelle = {sd: len(T.strohdreiecke(v, f, uv, px, sd)[0]) for sd in (-1, 1)}
    import zeile_module as Z
    Z.stil(satz)
    w = T.BAUM[modul]
    seiten = {sd: (fuss, entlang, hang, laenge, breite) for sd, fuss, entlang, hang, laenge, breite in Z.giebel_dach_seiten(w)}
    y0, y1, rand, z_fuss, breite = Z.giebel_dach_masse(w)
    dick = Z.S["dick"]; neig = Z.S["neig_g"]; tg = Z.S["tg"]
    zf = Z.S["z_traufe"] + (w / 2 - Z.EIN) * tg + dick / math.cos(math.radians(neig))
    fehler = 0

    def melde(name, ok, text):
        nonlocal fehler
        print(("OK     " if ok else "FEHLER ") + name + ": " + text)
        if not ok: fehler += 1

    nah, nt = ziel[f"{modul}_dach"]; fern, ft = ziel[f"{modul}_dach_fern"]
    kappe = 128
    summe_q = sum(n_quelle.values())
    melde("1 Dreieckszahl", len(nt) - kappe == summe_q, f"Quelle {summe_q}, Ziel {len(nt) - kappe} (+ {kappe} Firstkappe); Fern {len(ft) - kappe} ({(len(ft) - kappe) / summe_q:.0%})")
    # Seiten trennen: x < w/2 links
    nsum = len(nt) - kappe
    # Ecken des Fells: alle Ecken der ersten nsum Dreiecke
    fell_idx = np.unique(nt[:nsum].ravel())
    P = nah[fell_idx]
    for sd in (-1, 1):
        fuss, entlang, hang, laenge, br = [np.array(x[:], float) if hasattr(x, "__len__") else x for x in seiten[sd]]
        hang = hang / np.linalg.norm(hang); entlang = entlang / np.linalg.norm(entlang)
        nor = np.cross(entlang, hang); nor /= np.linalg.norm(nor)
        if nor[2] < 0: nor = -nor
        sel = (P[:, 0] < w / 2) if sd < 0 else (P[:, 0] >= w / 2)
        Q = P[sel]
        d = Q - fuss
        h = d @ nor; q = d @ hang; s = d @ entlang
        # Neigung: Median der Ecken je 0,4-m-Streifen hangaufwaerts (robust gegen einzelne Halme), Gerade durch die Mediane
        qs = np.arange(0.2 * br, 0.9 * br, 0.4)
        med = [(q[(q >= a_) & (q < a_ + 0.4)].mean(), np.median(h[(q >= a_) & (q < a_ + 0.4)])) for a_ in qs if ((q >= a_) & (q < a_ + 0.4)).sum() > 20]
        steig = np.polyfit([m[0] for m in med], [m[1] for m in med], 1)[0]
        winkel = neig + math.degrees(math.atan(steig))
        melde(f"2 Neigung Seite {sd:+d}", abs(winkel - neig) <= 1.0, f"{winkel:.2f} Grad (Soll {neig}; Median der Fellhoehe steigt {steig:+.3f} je Meter)")
        unten = h.min()
        melde(f"3 Durchstoss Seite {sd:+d}", unten >= -dick + 0.04 - 1e-6, f"tiefste Ecke {unten:.3f} m zur Deckungsebene (Bohlen bei {-dick:.2f}); Ecken unter den Bohlen: {(h < -dick + 0.04 - 1e-6).sum()}")
        # Traufe
        streifen = np.arange(0, laenge, 0.75)
        tief = []
        for a in streifen:
            m = (s >= a) & (s < a + 0.75)
            if m.sum() > 20: tief.append(np.percentile(q[m], 5))
        tief = np.array(tief)
        melde(f"4 Traufe Seite {sd:+d}", tief.max() - tief.min() <= 0.30, f"tiefste Ecken je 0,75 m: Streuung {tief.max() - tief.min():.3f} m (Mittel {tief.mean():.3f} m ueber der Traufkante)")
    melde("5 Huellbox x", P[:, 0].min() >= 0.0 and P[:, 0].max() <= w, f"x {P[:, 0].min():.3f} .. {P[:, 0].max():.3f} (Parzelle 0..{w})")
    melde("5 Huellbox y", P[:, 1].min() >= y0 - 0.01 and P[:, 1].max() <= y1 + 0.01, f"y {P[:, 1].min():.3f} .. {P[:, 1].max():.3f} (Rahmen {y0:.2f} .. {y1:.2f})")
    melde("5 Huellbox z", P[:, 2].max() <= zf + 0.5 and P[:, 2].min() >= Z.S["z_traufe"] - 0.1, f"z {P[:, 2].min():.3f} .. {P[:, 2].max():.3f} (First {zf:.2f}, Traufe {Z.S['z_traufe']:.2f})")
    print("ERGEBNIS", "FEHLER" if fehler else "OK", fehler)
    sys.exit(1 if fehler else 0)


if __name__ == "__main__":
    main()
