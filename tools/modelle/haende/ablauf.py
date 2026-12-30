"""Bewegungsablauf: Wege zwischen den Haltungen und die Bilderfolge des Films (reine Rechnung, von Film und Messung genutzt)."""

import numpy as np

BILDER = 24            # je Sekunde
HERAUS = 135.0         # so weit gleitet der Stab entlang seiner Achse aus der Hand (mm)
STABENDEN = (-65, 60)  # Stab im Film: von, bis entlang der Achse
# Beginn und Ende je Finger beim Schließen (Anteil der Dauer); der kleine Finger folgt zwei Bilder nach dem ersten
TAKT = dict(D=(0, 1), Z=(.05, .83), M=(.08, .87), R=(.12, .90), K=(.17, .93))
VORLAUF = .07          # Mittel- und Endgelenk beugen vor dem Grundgelenk


def fuenf(h):
    return {f: tuple(np.r_[np.array(w, float), np.zeros(5 - len(w))]) for f, w in h.items()}


def mische(a, b, t):
    return {f: tuple(np.array(a[f]) * (1 - t) + np.array(b[f]) * t) for f in "DZMRK"}


def weich(x, zurueck=False):
    """Anfahren und lang abbremsen; beim Öffnen läuft x rückwärts, abgebremst wird trotzdem am Ende der Bewegung."""
    x = min(1, max(0, x))
    if zurueck:
        return 1 - weich(1 - x)
    return 1 - (1 - x) ** 3 * (1 + 3 * x)


def finger(a, b, t, zurueck=False, takt=TAKT):
    """Jeder Finger in seinem Takt, das Grundgelenk kurz nach Mittel- und Endgelenk."""
    h = {}
    for f in "DZMRK":
        von, bis = takt[f]
        s = np.array([weich((t - von - (VORLAUF if f != "D" and i in (0, 3, 4) else 0)) / (bis - von), zurueck) for i in range(5)])
        h[f] = tuple(np.array(a[f]) * (1 - s) + np.array(b[f]) * s)
    return h


def offen(ziel):
    """Hand um den Stab, gerade so weit geöffnet, dass er entlang seiner Achse herausgleiten kann."""
    return {f: (ziel[f][0] - OEFFNEN[0], OEFFNEN[1], OEFFNEN[2], *ziel[f][3:]) for f in "ZMRK"} | {
        "D": (ziel["D"][0], ziel["D"][1], ziel["D"][2], max(-10.0, ziel["D"][3] - OEFFNEN[3]), 0.0)}


OEFFNEN = (0, 12, 6, 12)


FREI = (-12, 16, 0, -6, -6)  # so weit weicht der Daumen aus, solange die Finger einrollen


def weg(ruhe, ziel, t, name, zurueck=False):
    """Haltung und Lage des Stabs (mm vor der Endlage, None = nicht da) beim Schließen; t von 0 bis 1, zurueck beim Öffnen."""
    if name in ("Faust", "Zeigen"):  # Finger zuerst; der Daumen gibt den Weg frei und legt sich danach an
        ab = .62
        h = finger(ruhe, ziel, min(1, t / ab), zurueck)
        frei = np.array(ruhe["D"]) + np.array(FREI)
        s1, s2 = weich(t / .4, zurueck), weich((t - .5) / .5, zurueck)
        d = np.array(ruhe["D"]) * (1 - s1) + frei * s1
        h["D"] = tuple(d * (1 - s2) + np.array(ziel["D"]) * s2)
        return h, None
    if name.startswith("Stab"):  # öffnen, Stab entlang der Achse hineinschieben, schließen
        o = offen(ziel)
        if t < .3:
            return finger(ruhe, o, t / .3, zurueck), None
        if t < .62:
            return o, HERAUS * (1 - weich((t - .3) / .32, zurueck))
        return finger(o, ziel, (t - .62) / .38, zurueck), 0.0
    return finger(ruhe, ziel, t, zurueck), None


def einzeln(ruhe):
    """Jeder Finger allein, bis er am Handteller anliegt, mit den Kopplungen aus Bauplan c.4."""
    aus = []
    for f, (g, m, e) in dict(Z=(85, 80, 53), M=(85, 95, 62), R=(82, 93, 48), K=(80, 83, 50)).items():
        h = dict(ruhe)
        h[f] = (g, m, e, 0, 0)
        mit = dict(Z={}, M=dict(R=.45, Z=.2), R=dict(M=.4, K=.45), K=dict(R=.6, M=.2))[f]
        for a, x in mit.items():
            h[a] = tuple(np.array(ruhe[a]) + x * (np.array([g, m, e, 0, 0]) - np.array(ruhe[a])))
        aus.append((dict(Z="Zeige", M="Mittel", R="Ring", K="Klein")[f] + "finger gebeugt", h))
    strecke = dict(ruhe) | dict(Z=(-20, 0, 0, 0, 0), M=(-20, 0, 0, 0, 0), R=(-18, 0, 0, 0, 0), K=(-22, 0, 0, 0, 0))
    aus.append(("alle überstreckt", strecke))
    aus.append(("gespreizt", dict(Z=(0, 2, 0, 14, 0), M=(0, 2, 0, 0, 0), R=(0, 2, 0, -11, 0), K=(0, 2, 0, -22, 0), D=(-26, -4, -6, 0, 0))))
    aus.append(("Daumen gebeugt", dict(ruhe) | dict(D=(14, 4, 5, 55, 80))))
    aus.append(("Daumen weit ab", dict(ruhe) | dict(D=(-10, 24, 4, 0, -5))))
    return aus


def ablauf(d):
    """Liste (Name, Haltung, Sekunden) für den Film."""
    h = {k: fuenf(x) for k, x in d["haltungen"].items()}
    r = h["Ruhe"]
    teile = [("Ruhe", r, .5)]
    for name, dauer in (("Flach", .8), ("Faust", 1.0)):
        teile += [(name, h[name], dauer), (name, h[name], .5), ("Ruhe", r, dauer)]
    for name, x in einzeln(r)[:4]:
        teile += [(name, x, .5), (name, x, .2), ("Ruhe", r, .45)]
    for name in ("Kuppe Zeige", "Kuppe Mittel", "Kuppe Ring"):
        if name in d.get("kuppen", {}):
            x = fuenf(d["kuppen"][name])
            teile += [("Daumen zur " + name, x, .6), ("Daumen zur " + name, x, .25)]
    teile += [("Ruhe", r, .6)]
    for name, dauer in (("Zeigen", 1.0), ("Spitzgriff", .7), ("Schlüsselgriff", .7), ("Stab 40 mm", 2.0)):
        teile += [(name, h[name], dauer), (name, h[name], .55), ("Ruhe", r, dauer)]
    return teile


def bilder(d):
    """Alle Filmbilder: (Beschriftung, Haltung, Lage des Stabs oder None)."""
    teile = ablauf(d)
    ruhe = teile[0][1]
    aus, vorher = [], teile[0]
    for t in teile:
        k = max(1, round(t[2] * BILDER))
        for i in range(1, k + 1):
            s = i / k
            name = t[0]
            if t[0] == vorher[0]:
                h, st = t[1], 0.0 if t[0].startswith("Stab") else None
            elif vorher[0] == "Ruhe":
                h, st = weg(ruhe, t[1], s, t[0])
            elif t[0] == "Ruhe":
                h, st = weg(ruhe, vorher[1], 1 - s, vorher[0], True)
                name = vorher[0] if s < .5 else "Ruhe"
            else:  # Daumen von Kuppe zu Kuppe: kurz lösen, hinüber, anlegen
                h, st = finger(vorher[1], t[1], s), None
                h["D"] = tuple(np.array(h["D"]) + np.array(LOESEN) * np.sin(np.pi * s))
            aus.append((name, h, st))
        vorher = t
    return aus


LOESEN = (-3, -3, 0, -10, -8)  # Daumen beim Wechsel von Kuppe zu Kuppe
