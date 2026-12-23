"""G-1 Schritt 3a: Kontaktabstände der geschnittenen Teile in Ruhelage (nur numpy).

Aufruf:  python g1_pruefen.py KOERPER_ID TEILE_ORDNER          (TEILE_ORDNER enthält teile.npz von g1_schnitte.py, absolut)
Schreibt kontakt.json, kontakt.csv und abstand.npz (Abstand je Punkt zum Körper, für die Farbtafel) in einen neuen Unterordner
TEILE_ORDNER/kontakt_<n>. Vorzeichen: negativ = im Körper (Eindringtiefe), positiv = Luft. Gemessen werden alle Eckpunkte und alle
Dreiecksmitten, ausgewertet wird das Minimum (nicht der Median), dazu 0,5-%-Wert und Anzahl der Punkte unter 0 und unter 1 mm.
Paare: jedes Teil gegen Haut und Wäsche (Rumpf, Beine, Arme, Kopf), außerdem Kleid gegen Hemd, Hemd gegen Strümpfe, Strümpfe gegen Schuhe.
"""
import json
import sys
from pathlib import Path
import numpy as np

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).parent))
from g1_masse import Koerper  # noqa: E402
from g1_glb import abstand  # noqa: E402


def punkte_von(v, f):
    return np.vstack([v[np.unique(f)], v[f].mean(1)])   # nur Ecken, die ein Dreieck benutzt, dazu die Dreiecksmitten


def windungszahl(p, v, f):
    """Verallgemeinerte Windungszahl der Punkte p gegen das Netz (Raumwinkel nach Van Oosterom und Strackee, geteilt durch 4 pi):
    nahe 1 im Inneren, nahe 0 außen. Dient dazu, falsche Vorzeichen der Nächsten-Fläche-Regel (Ohrmuschel, Achselfalte) zu entlarven."""
    w = np.zeros(len(p))
    a, b, c = (v[f[:, i]] for i in range(3))
    for i in range(0, len(p), 200):
        q = p[i:i + 200, None]
        A, B, C = a - q, b - q, c - q
        la, lb, lc = (np.linalg.norm(x, axis=2) for x in (A, B, C))
        zaehler = (A * np.cross(B, C)).sum(2)
        nenner = la * lb * lc + (A * B).sum(2) * lc + (B * C).sum(2) * la + (C * A).sum(2) * lb
        w[i:i + 200] = (2 * np.arctan2(zaehler, nenner)).sum(1) / (4 * np.pi)
    return w


def vorzeichen_abstand(p, v, f, rand=25., block=120):
    """Abstand mit Vorzeichen (negativ = hinter der Außenseite der Fläche), Flächen weiter als rand mm werden ignoriert."""
    d = np.full(len(p), np.inf)
    s = np.ones(len(p))
    fmin = v[f].min(1)
    fmax = v[f].max(1)
    ordnung = np.argsort(p[:, 1])
    for i in range(0, len(p), block):
        ix = ordnung[i:i + block]
        lo, hi = p[ix].min(0) - rand, p[ix].max(0) + rand
        wahl = np.where((fmax >= lo).all(1) & (fmin <= hi).all(1))[0]
        if not len(wahl):
            continue
        dd, _, ss, _ = abstand(p[ix], v, f[wahl])
        d[ix], s[ix] = dd, ss
    d = d * s
    # Gegenprobe für alle Punkte im Körper nach der Nächsten-Fläche-Regel: nur Windungszahl über 0,5 gilt als wirklich innen
    neg = np.where(d < 0)[0]
    if len(neg):
        innen = np.abs(windungszahl(p[neg], v, f)) > 0.5
        d[neg[~innen]] = -d[neg[~innen]]
    return d


def main():
    kid, ordner = sys.argv[1], Path(sys.argv[2])
    k = Koerper(kid)
    z = np.load(ordner / "teile.npz")
    namen = sorted({n.rsplit("_", 1)[0] for n in z.files if n.endswith("_v")})
    # Körper: Rumpf mit Wäsche, Beine, Arme, Hände und Kopf zusammen
    kv, kf = np.vstack([k.v, k.kv]), np.vstack([k.f, k.kf + len(k.v)])
    teile = {n: (z[n + "_v"], z[n + "_f"]) for n in namen}
    # Vorzeichenprobe: ein Punkt mitten im Rumpf muss negativ sein, einer weit draußen positiv
    probe = vorzeichen_abstand(np.array([[0., 600., -10.], [0., 600., 400.]]), kv, kf, rand=500.)
    assert probe[0] < 0 < probe[1], probe
    k_nr = 1
    while (ordner / f"kontakt_{k_nr}").exists():
        k_nr += 1
    aus = ordner / f"kontakt_{k_nr}"
    aus.mkdir()
    ergebnis, abst, zeilen = {}, {}, []

    def messen(name, gegen, nv, nf, welche):
        v, f = teile[welche]
        p = punkte_von(v, f)
        d = vorzeichen_abstand(p, nv, nf)
        # Punkte ohne Flächen in Reichweite zählen als weit weg; Entartete Polpunkte (Haubenspitze) bleiben drin
        i5 = np.argsort(d)[:5]
        e = dict(schlimmste=[[round(float(c), 1) for c in (*p[i], d[i])] for i in i5], punkte=int(len(p)), minimum=float(d.min()), p05=float(np.percentile(d, 0.5)), median=float(np.median(d)),
                 unter0=int((d < 0).sum()), unter1=int((d < 1).sum()))
        ergebnis[f"{welche}__{gegen}"] = e
        zeilen.append(f"{welche};{gegen};{e['punkte']};{e['minimum']:.2f};{e['p05']:.2f};{e['median']:.2f};{e['unter0']};{e['unter1']}")
        return d, p

    for n in namen:
        d, p = messen(n, "koerper", kv, kf, n)
        abst[n + "_p"], abst[n + "_d"] = p.astype(np.float32), d.astype(np.float32)
    for aussen, innen in (("kleid", "hemd"), ("hemd", "struempfe"), ("kleid", "struempfe"), ("schuhe", "struempfe")):
        if aussen in teile and innen in teile:
            messen(aussen, innen, *teile[innen], aussen)
    (aus / "kontakt.json").write_text(json.dumps(ergebnis, indent=1), encoding="utf8")
    (aus / "kontakt.csv").write_text("teil;gegen;punkte;minimum_mm;p0_5_mm;median_mm;unter_0;unter_1mm\n" + "\n".join(zeilen) + "\n", encoding="utf8")
    np.savez_compressed(aus / "abstand.npz", **abst)
    for z_ in zeilen:
        print(z_)


if __name__ == "__main__":
    main()
