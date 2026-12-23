"""G-1 Schritt 3c: Haut, Ohren und Haarkarten gegen die Kopfbedeckung prüfen, an den Laufzeitnetzen aus Kleiderprobe.cs.

blender.exe -b --factory-startup -t 6 --python-exit-code 1 -P g1_kopf_kontakt.py -- STAMM...
Zählt je Pose die Schnitte Stoff gegen Kopfhaut und Hals sowie Stoff gegen Oberteil. Die Haarkarten folgen wie der Stoff dem Kopfknochen:
einmal in der Ruhelage, Zuschnitt wie HaarRuhe.Karten (Schnitt Haube). Köpfe 2 bis 4 der Reihe ebenso in der Ruhelage.
"""
import gzip
import struct
import sys
from pathlib import Path
import numpy as np
from mathutils.bvhtree import BVHTree

sys.dont_write_bytecode = True
D = Path(__file__).resolve().parent
sys.path.insert(0, str(D))
from g1_laufzeit import Probe  # noqa: E402
from g1_glb import Glb, FIGUREN  # noqa: E402

SITZ = {"m_w1": ((0., 1534., -47.), .971, "f"), "h_w1": ((-2.4, 901.2, -19.3), .899, "hw"), "m_m1": ((1., 1664., -7.), 1.05, "m")}


def baum(v, f):
    return BVHTree.FromPolygons(v.tolist(), f.tolist(), epsilon=0)


def netz(p, namen, pose):
    v, f, k = [], [], 0
    for n in namen:
        for i in p.flaechen(n):
            x, _ = p.stellen(n, i, pose)
            v.append(x), f.append(p.index(n, i) + k)
            k += len(x)
    return np.vstack(v), np.vstack(f)


def frei(p):
    x, y, z = p
    return y <= -.016 or (y <= .048 and z >= .023 and abs(x) >= .033) or (.062 <= y <= .091 and z >= .067)


def karten(pfad):
    """HaarRuhe.Karten für Schnitt.Haube, Stufe.Nah."""
    d = gzip.decompress(pfad.read_bytes())
    zahl, o = struct.unpack_from("<i", d)[0], 4
    for i in range(zahl):
        n = d[o] & 127
        p = np.frombuffer(d, "<i2", 6 * n, o + 1).reshape(-1, 3) / 32000.
        o += 1 + 12 * n
        if i < 28:
            v = (p[-1] + p[-2]) / 2
            if abs(v[0]) < .042 and v[2] > .072 and v[1] > .065:
                q = np.array([.003, 0, -.0008 * np.sign(v[0])])
                u = v - [.002, .006 + (i % 3) * .001, -.002]
                r = np.array([v - q, v + q, u - q * .4, u + q * .4])
            elif abs(v[0]) < .043 or v[2] < .031 or v[2] > .086:
                continue
            else:
                v[1] = min(.048, v[1])
                s = v - [.003 * np.sign(v[0]), .018 + .002 * (i % 4), .004]
                q = np.array([.002 * np.sign(v[0]), 0, -.003])
                r = np.array([v - q, v + q, s - q * .3, s + q * .3])
            if all(frei(x) for x in r):
                yield i, r
            continue
        if i < 56:
            continue
        ab = n
        while ab > 0 and p[2 * ab - 2, 1] <= -.016 and p[2 * ab - 1, 1] <= -.016:
            ab -= 1
        if n - ab >= 2:
            yield i, p[2 * ab:]


def strip(p):
    n = len(p) // 2
    return np.array([[2 * j, 2 * j + 1, 2 * j + 2] for j in range(n - 1)] + [[2 * j + 2, 2 * j + 1, 2 * j + 3] for j in range(n - 1)])


def main():
    for stamm in sys.argv[sys.argv.index("--") + 1:]:
        P = Probe(stamm)
        lage, mass, id_ = SITZ[P.id]
        deckung = next(n for n in P.netze if n in ("kleid:leinenhaube", "kleid:gugel"))
        kopf = f"koerper:{P.id}_Kopf"
        posen = ["ruhelage"] + [f"{a}{j}" for a in ("gang", "feder") for j in range(P.phasen)]
        schlimm = {"Kopf": (0, ""), "Hals/Rumpf": (0, ""), "Oberteil": (0, "")}
        for pose in posen:
            c = baum(*netz(P, [deckung], pose))
            for name, teile in (("Kopf", [kopf]), ("Hals/Rumpf", ["haut"]), ("Oberteil", ["kleid:oberteil"])):
                n = len(c.overlap(baum(*netz(P, teile, pose))))
                if n > schlimm[name][0]:
                    schlimm[name] = (n, pose)
        cv, cf = netz(P, [deckung], "ruhelage")
        c = baum(cv, cf)
        print(f"KOPF {P.id} {deckung[6:]} Gang {P.kopf['gang']}, {len(posen)} Posen, höchste Zahl geschnittener Flächenpaare:", schlimm)
        if deckung == "kleid:leinenhaube":
            for nr in range(1, 11):
                pfad = FIGUREN / f"frisuren/karten/{id_}{nr:02d}.karte.gz"
                treffer, zahl = [], 0
                for i, r in karten(pfad):
                    zahl += 1
                    if c.overlap(baum(r * 1000 * mass + lage, strip(r))):
                        treffer.append(i)
                print(f"  Haar {id_}{nr:02d}: {zahl} Karten am Rand, {len(treffer)} schneiden den Stoff", treffer[:12])
        for i in (2, 3, 4):
            k = f"{P.id[:-1]}{i}"
            g = Glb(FIGUREN / f"koepfe/{k}/{k}_kopf_v6.glb") if (FIGUREN / f"koepfe/{k}/{k}_kopf_v6.glb").exists() else None
            if g:
                q = next(m for n, (m, _) in g.netze().items() if n.endswith("_Kopf"))["primitives"][0]
                x, f = g.feld(q["attributes"]["POSITION"]).astype(float) * 100 * mass + lage, g.feld(q["indices"]).reshape(-1, 3)
                f = f[(x[f][:, :, 1] > lage[1] - 60).all(1)]
                print(f"  Kopf {k}: {len(c.overlap(baum(x, f)))} geschnittene Flächenpaare")


if __name__ == "__main__":
    main()
