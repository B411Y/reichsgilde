"""Übergänge, wie das Spiel sie überblendet: Prüfung der Haut in jedem Zwischenbild und bei kleinen Abweichungen der Gelenke.

Liegt der Daumen in der Zielhaltung quer über den Fingern (Faust, Zeigen), führt der Weg immer über eine Zwischenhaltung mit
freiem Daumen: hinein erst Finger, dann Daumen, heraus umgekehrt. Sonst ginge er beim geraden Überblenden durch den Zeigefinger.

    python3.13 uebergaenge.py [haltungen.json] [Schritte]        (Python aus dem Blender-Ordner)
"""

import json
import os
import sys

import numpy as np

import skelett as S
from ablauf import FREI, fuenf

FOLGEN = [("Spitzgriff", "Zeigen")]  # außer Ruhe zu jeder Haltung
DAUMEN_FREI = ("Faust", "Zeigen")
UEBER = {("Schlüsselgriff", "Spitzgriff"): "Ruhe"}  # direkt streift der Daumen 2,6 mm tief durch den Zeigefinger; gilt in beiden Richtungen


def frei(halt, name):
    """Zwischenhaltung: Finger schon am Ziel, Daumen noch neben der Hand."""
    return fuenf(halt[name]) | {"D": tuple(np.array(fuenf(halt["Ruhe"])["D"]) + FREI)}


def strecke(halt, a, b):
    """Haltungen, die auf dem Weg von a nach b nacheinander angefahren werden."""
    mitte = UEBER.get((a, b)) or UEBER.get((b, a))
    if mitte:
        return strecke(halt, a, mitte) + strecke(halt, mitte, b)[1:]
    return [halt[a]] + ([frei(halt, a)] if a in DAUMEN_FREI else []) + ([frei(halt, b)] if b in DAUMEN_FREI else []) + [halt[b]]


def paare(halt):
    return [("Ruhe", k) for k in halt if k != "Ruhe"] + FOLGEN


def wege(halt, schritte=20):
    """(Name, Anteil, Drehungen) für jeden Übergang."""
    for a, b in paare(halt):
        q = [S.drehungen(h) for h in strecke(halt, a, b)]
        for i in range((len(q) - 1) * schritte + 1):
            k = min(i // schritte, len(q) - 2)
            yield f"{a} > {b}", i / schritte, S.blende(q[k], q[k + 1], i / schritte - k)


def wackeln(h, grad=1.0, zufall=24, saat=7):
    """Dieselbe Haltung mit kleinen Fehlern: jeder Winkel einzeln um +-grad, dazu Zufallsmischungen."""
    h = fuenf(h)
    for f in "DZMRK":
        for i in range(5 if f == "D" else 4):
            for z in (-grad, grad):
                x = list(h[f])
                x[i] += z
                yield f"{f}{i}{z:+.0f}", h | {f: tuple(x)}
    g = np.random.default_rng(saat)
    for k in range(zufall):
        yield f"Mischung {k}", {f: tuple(np.array(x) + g.uniform(-grad, grad, 5) * (1, 1, 1, 1, f == "D")) for f, x in h.items()}


def pruefe(fig, halt, schritte=20):
    """Bericht: je Übergang und je Haltung mit Abweichung die Selbstschnitte (eigene Haut, Berührung) und kleinste Fläche."""
    from schnitte import Schnitte
    s = Schnitte(fig.n.f, fig.n.info)
    aus = {}

    def zaehle(name, wo, v):
        e, x = s.sorten(v)
        z = aus.setdefault(name, dict(bilder=0, eigen=[], fremd=[], klein=9.0))
        z["bilder"] += 1
        z["klein"] = min(z["klein"], float(s.flaechen(v).min()))
        if e:
            z["eigen"].append((wo, len(e), s.name(e[0][0]) + " x " + s.name(e[0][1])))
        if x:
            z["fremd"].append((wo, len(x), s.name(x[0][0]) + " x " + s.name(x[0][1])))
    for name, t, q in wege(halt, schritte):
        zaehle(name, round(t, 3), fig.lage(q))
    for k, h in halt.items():
        for wo, x in wackeln(h):
            zaehle(k + " +-1 Grad", wo, fig.haltung(x))
    return aus


if __name__ == "__main__":
    import netz
    a = [x for x in sys.argv[1:] if x.endswith(".json")]
    halt = json.load(open(a[0] if a else os.path.join(os.path.dirname(os.path.abspath(__file__)), "haltungen.json")))["haltungen"]
    fig = S.Figur(netz.baue())
    r = pruefe(fig, halt, int(sys.argv[-1]) if sys.argv[-1].isdigit() else 20)
    for k, z in r.items():
        print(f"{k}: {z['bilder']} Bilder, eigene Haut {len(z['eigen'])}, Berührung {len(z['fremd'])}, kleinste Fläche {z['klein']:.3f}")
        for art in ("eigen", "fremd"):
            for x in z[art][:3]:
                print("    ", art, *x)
