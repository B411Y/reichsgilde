"""Gewichte an der Daumenfalte so nachstellen, dass sich die Haut in keiner Haltung selbst schneidet.

Aufruf (Blenders Python): falte.py [Runden] [haltungen.json] [weiter]    schreibt gewichte.json, das skelett.py beim Laden einsetzt.

In jeder Übungsstellung wird gesucht, wo die Haut durch sich selbst geht; beide Seiten der Falte weichen ein Stück ins Fleisch
zurück. Danach sucht jeder Punkt die Mischung seiner Knochen, die das über alle Stellungen am besten trifft.
"""

import json
import os
import sys
import time

import numpy as np

import netz
import skelett as S
from ablauf import bilder, fuenf
from form import FINGER
from schnitte import Schnitte
from uebergaenge import wackeln, wege

HIER = os.path.dirname(os.path.abspath(__file__))


def stellungen(daten):
    """Übungsstellungen als (Knochenlagen, Regler der Korrekturformen, Gewicht).

    Film in Stichproben, dazu die im Spiel überblendeten Übergänge und jede Haltung mit bis zu 1,5 Grad Abweichung je Gelenk.
    Einzelproben an den Gelenkgrenzen zählen weniger.
    """
    p, schon = [], set()
    winkel = lambda h, g: p.append((S.stellung(h), {f: S.regler(f, h) for f in "DZMRK"}, g))
    for i, (_, h, _) in enumerate(bilder(daten)):
        k = json.dumps({f: [round(float(y)) for y in x] for f, x in h.items()})
        if i % 9 == 0 and k not in schon:
            schon.add(k)
            winkel(h, 10)
    halt = {k: fuenf(h) for k, h in daten["haltungen"].items()}
    for _, _, q in wege(halt, 12):
        p.append((S.stellung_aus(q), S.regler_aus(q), 10))
    for h in halt.values():
        for k, (wo, x) in enumerate(wackeln(h, 1.5, zufall=8, saat=3)):
            if wo[0] in "DZ" or wo.startswith("Misch"):
                winkel(x, 10)
    ruhe = halt["Ruhe"]
    for f in FINGER:
        for x in ((-20, 5, 3), (30, 15, 10), (60, 40, 27), (88, 95, 62)):
            winkel(ruhe | {f: (*x, 0, 0)}, 1)
    for x in ((0, 0, 0, 25, 10), (0, 0, 0, 45, 20), (0, 0, 0, 60, 40), (0, 34, 4, 0, 0), (0, -16, 0, 0, 0),
              (14, 20, 5, 30, 20), (12, 8, 5, 40, 30), (14, 4, 5, 55, 80), (-10, 24, 4, 0, -5)):
        winkel(ruhe | {"D": x}, 1)
    return p


def knochen(n):
    """Je freiem Punkt die Knochen, zwischen denen er mischen darf."""
    aus = {}
    for i, k in enumerate(n.info):
        if k.get("f") == "D":
            if k["ring"] in ("gg-", "gg", "gg+") or k["ring"] == "mitte1" and k["s"] in (3, 4, 5, 6):
                aus[i] = (0, S.nr("D", 1), S.nr("D", 2))
        elif k.get("teil") in ("ballen", "ecke") or k.get("loch") or k.get("y") == 79:
            aus[i] = (0, S.nr("D", 1), S.nr("D", 2))
        elif k.get("teil") in ("ruecken", "teller") and "dy" not in k and "paar" not in k and n.v[i][0] > -6 and n.v[i][1] > 20:
            aus[i] = (0, S.nr("D", 1), S.nr("D", 2))
    return aus


def loesen(n, fig, poses, runden=60, schub=.6, fest=60.0, zeit=780):
    """Höchstens so viele Runden und Sekunden; zurück kommt die beste Runde."""
    beginn = time.time()
    s, v, w = Schnitte(n.f, n.info), n.v, fig.w.copy()
    f, zahl = s.f, len(v)
    nb = np.zeros((zahl, zahl))
    for a, b in ((0, 1), (1, 2), (2, 0)):
        nb[f[:, a], f[:, b]] = nb[f[:, b], f[:, a]] = 1
    nb /= nb.sum(1)[:, None]
    ms = [st @ np.linalg.inv(S.stellung()) for st, _, _ in poses]
    frei = knochen(n)
    los = list(frei)
    form = np.array([S.nr("D", 1) in frei.get(i, ()) for i in range(zahl)])  # hier hilft auch die Korrekturform des Daumens
    d0 = fig.k["D"].copy()
    staerke = np.array([x["D"] for _, x, _ in poses])
    best = None
    for runde in range(runden):
        fig.w, fig.k["D"] = w, d0
        kraft = schub * max(.25, 1 - runde / 40)
        glatt = .05 * kraft
        weg, summe = [], []
        for st, stark, _ in poses:
            p = fig.verforme(st, stark)
            paare = s.sorten(p)[0]
            summe.append(len(paare))
            d = np.zeros_like(p)
            if paare:
                t = p[f]
                nn = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0])
                nn /= np.linalg.norm(nn, axis=1)[:, None]
                for q in np.array(paare).ravel():
                    d[f[q]] -= nn[q]
                d /= np.maximum(np.linalg.norm(d, axis=1), 1e-9)[:, None]
                for _ in range(2):
                    d = .5 * d + .5 * (nb @ d)
            weg.append(d * kraft)
        note = sum(x * g for x, (_, _, g) in zip(summe, poses))
        if best is None or note < best[0]:
            best = (note, w.copy(), runde, summe, d0.copy())
        if runde % 2 == 0 or not note:
            print(runde, "Note", note, "-", sum(summe), "Paare in", sum(x > 0 for x in summe), "von", len(poses), "Stellungen", flush=True)
        if not note or time.time() - beginn > zeit:
            break
        # Korrekturform: Schub der gebeugten Stellungen in die Bauhaltung zurückgerechnet
        z, teil = np.zeros_like(v), np.full(zahl, 1e-9)
        for d, m, a in zip(weg, ms, staerke):
            mm = np.einsum("ij,jkl->ikl", w, m)[:, :3, :3]
            zieht = form & (np.linalg.norm(d, axis=1) > .05)
            if a > .1 and zieht.any():
                z[zieht] += a * np.linalg.solve(mm[zieht], d[zieht][..., None])[..., 0]
                teil[zieht] += a
        d0 = d0 + z / teil[:, None]
        d0[form] = (1 - glatt) * d0[form] + glatt * (nb @ d0)[form]
        neu = w.copy()
        for i in los:
            kn = list(frei[i])
            z = np.array([d[i] for d in weg])
            g = 1 + 3 * (np.linalg.norm(z, axis=1) > .05)
            o = np.array([(m[kn, :3, :3] @ v[i] + m[kn, :3, 3]).T for m in ms])
            a, b = (o * g[:, None, None]).reshape(-1, len(kn)), (z * g[:, None]).ravel()
            k = np.zeros((len(kn) + 1,) * 2)
            k[:-1, :-1] = a.T @ a + fest * np.eye(len(kn))
            k[-1, :-1] = k[:-1, -1] = 1
            x = np.maximum(w[i, kn] + np.linalg.solve(k, np.r_[a.T @ b, 0])[:-1], 0)
            neu[i, kn] = x * w[i, kn].sum() / max(x.sum(), 1e-9)
        # ein wenig zu den Nachbarn hin ausgleichen, damit keine Zacken entstehen
        for i in los:
            kn = list(frei[i])
            x = (1 - glatt) * neu[i, kn] + glatt * (nb[i] @ neu)[kn]
            w[i, kn] = x * neu[i, kn].sum() / max(x.sum(), 1e-9)
    return best


def schreibe(n, w, d0):
    json.dump(dict(kennung=S.kennung(n), daumenform={i: np.round(x, 3).tolist() for i, x in enumerate(d0) if np.linalg.norm(x) > .02},
                   w=[{str(j): round(float(x), 4) for j, x in enumerate(z) if x > 1e-4} for z in w]), open(os.path.join(HIER, "gewichte.json"), "w"))


if __name__ == "__main__":
    n = netz.baue()
    fig = S.Figur(n, fertig=False)
    if "weiter" in sys.argv:  # vom letzten Stand aus weiterrechnen (gleiche Punktzahl)
        frei = list(knochen(n))
        fig.w[frei] = S.geladen(n, streng=False)[frei]
        fig.k = S.korrekturen(n, fig.w) | {"D": n.daumenform}
    daten = json.load(open(sys.argv[2] if len(sys.argv) > 2 else os.path.join(HIER, "haltungen.json")))
    rest, w, runde, summe, d0 = loesen(n, fig, stellungen(daten), int(sys.argv[1]) if len(sys.argv) > 1 else 60,
                                       schub=.25 if "weiter" in sys.argv else .6)
    print("beste Runde", runde, "Note", rest, "Stellungen mit Schnitt", {i: x for i, x in enumerate(summe) if x}, "von", len(summe))
    print("Daumenform höchstens", round(np.linalg.norm(d0, axis=1).max(), 2), "mm")
    schreibe(n, w, d0)
