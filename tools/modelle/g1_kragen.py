"""G-1 Schritt 3e: glatte Innenlinie des Kragens je Körper (nur numpy).

python g1_kragen.py KOERPER AUSGABE.json      z. B. h_m1; liest game/daten/kleidmass_<KOERPER>.json (G1_MASSE), schreibt den Satz neu mit "KragenLinie".
Die Linie läuft durch Halsvorderseite, Schultern und Nacken. Ihre Höhe um einen Punkt im Halsansatz ist eine kurze Kosinusreihe,
links und rechts gleich, darum liegt sie vorn und hinten in der Mitte waagerecht. Vorlage ist der bisherige Ausschnitt (HalsInnen).
64 Punkte in Metern im Binderaum, auf Rumpf- und Kopfnetz. KleiderKragen.cs misst von dort den Weg über die Fläche.
"""
import json
import sys
from pathlib import Path
import numpy as np

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from g1_glb import Glb, FIGUREN, MASSE  # noqa: E402
from g1_kleidmass import schoen  # noqa: E402

# Zahl der Glieder: Elben behalten ihre Form, breite Schultern bekommen die ruhigere Linie
GLIEDER = {"e_m1": 5, "e_w1": 5}


def flaeche(kid):
    """Rumpf und Kopf in der Bindelage (mm)."""
    g = Glb(FIGUREN / f"koerper/{kid}.glb")
    v, f, k = [], [], 0
    for name, (netz, _) in g.netze().items():
        if not (netz["primitives"][0].get("targets") or name.endswith("_Kopf")):
            continue
        for q in netz["primitives"]:
            x = g.feld(q["attributes"]["POSITION"]).astype(float) * 1000
            v.append(x), f.append(g.feld(q["indices"]).reshape(-1, 3).astype(int) + k)
            k += len(x)
    return np.vstack(v), np.vstack(f)


def halsmass(p, m):
    ab = (m["HalsY"] * 1000 - p[..., 1]) * m["HalsForm"]
    return np.sqrt(p[..., 0] ** 2 + ab ** 2 + ((p[..., 2] - m["HalsZ"] * 1000) * m["HalsTiefe"]) ** 2)


def umriss(v, f, wert):
    """Schnittpunkte der Linie wert = 0 mit den Netzkanten."""
    e = np.vstack([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]])
    a, b = wert[e[:, 0]], wert[e[:, 1]]
    e, a, b = e[a * b < 0], a[a * b < 0], b[a * b < 0]
    t = (a / (a - b))[:, None]
    return v[e[:, 0]] * (1 - t) + v[e[:, 1]] * t


def strahl(v, f, c, r):
    """Äußerster Treffer des Strahls c + t r auf dem Netz."""
    a, u, w = v[f[:, 0]], v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]
    h = np.cross(r, w)
    d = (u * h).sum(1)
    d = np.where(np.abs(d) < 1e-9, 1e-9, d)
    s = c - a
    x = (s * h).sum(1) / d
    q = np.cross(s, u)
    y, t = q @ r / d, (w * q).sum(1) / d
    ok = (x >= -1e-6) & (y >= -1e-6) & (x + y <= 1 + 1e-6) & (t > 5) & (t < 220)
    return c + r * t[ok].max()


def linie(kid, m):
    v, f = flaeche(kid)
    nah = (np.abs(v[f][:, :, 0]).max(1) < 260) & (v[f][:, :, 1].min(1) > m["HalsY"] * 1000 - 190) & (v[f][:, :, 1].max(1) < m["HalsY"] * 1000 + 70)
    f = f[nah]
    p = umriss(v, f, halsmass(v, m) - m["HalsInnen"] * 1000)
    # nur der untere Ring, nicht der zweite Ast des Maßes am Hals darüber
    p = p[p[:, 1] < m["HalsY"] * 1000 + np.where(np.abs(p[:, 0]) < 45, -12, 12)]
    vorn = p[(np.abs(p[:, 0]) < 15) & (p[:, 2] > m["HalsZ"] * 1000)][:, 1].mean()
    c = np.array([0., vorn, (p[:, 2].min() + p[:, 2].max()) / 2])
    q = p - c
    phi, hoch = np.arctan2(np.abs(q[:, 0]), q[:, 2]), np.arctan2(q[:, 1], np.hypot(q[:, 0], q[:, 2]))
    fach = np.floor(phi / np.pi * 24).clip(0, 23).astype(int)
    k = np.array([(phi[fach == i].mean(), np.median(hoch[fach == i])) for i in range(24) if (fach == i).any()])
    n = GLIEDER.get(kid, 4)
    reihe = np.linalg.lstsq(np.cos(np.outer(k[:, 0], np.arange(n))), k[:, 1], rcond=None)[0]
    w = np.arange(64) / 64 * 2 * np.pi
    e = np.cos(np.outer(w, np.arange(n))) @ reihe
    return np.array([strahl(v, f, c, np.array([np.sin(a) * np.cos(b), np.sin(b), np.cos(a) * np.cos(b)])) for a, b in zip(w, e)]), (k, reihe, c)


if __name__ == "__main__":
    kid, ziel = sys.argv[1], Path(sys.argv[2])
    m = json.loads((MASSE / f"kleidmass_{kid}.json").read_text(encoding="utf8"))
    p, (k, reihe, c) = linie(kid, m)
    neu = {}
    for name, x in m.items():
        if name != "KragenLinie":
            neu[name] = x
        if name == "HalsInnen":
            neu["KragenLinie"] = [round(float(y), 5) for y in (p / 1000).ravel()]
    ziel.open("x", encoding="utf8", newline="\n").write(schoen(neu))
    s = np.roll(p, -1, 0) - p
    l = np.linalg.norm(s, axis=1)
    t = s / l[:, None]
    knick = np.degrees(np.arccos(np.clip((t * np.roll(t, -1, 0)).sum(1), -1, 1)))
    print(kid, "Umfang", l.sum().round(), "Schritt", l.min().round(1), l.max().round(1), "größter Knick Grad", knick.max().round(1), "bei", p[(knick.argmax() + 1) % 64].round(),
          "Abweichung zur Vorlage mm", (np.abs(np.cos(np.outer(k[:, 0], np.arange(len(reihe)))) @ reihe - k[:, 1]).max() * 80).round(1), "vorn", p[0].round(), "seitlich", p[16].round(), "hinten", p[32].round())
