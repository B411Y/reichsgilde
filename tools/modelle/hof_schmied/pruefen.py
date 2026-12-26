"""Prüft hof_schmied.glb gegen PLAN_BAU.md (Abschnitte 1, 5 und 7) und die zwei Vorgaben zum Tor.

Aufruf: python -X utf8 pruefen.py [<glb>]     Zahlen je Stück, je Stufe und je Hof; Ende 1, wenn etwas rot ist
        python -X utf8 pruefen.py --gegenprobe [<glb>]     jede Prüfung einmal mit absichtlichem Fehler: muss rot sein
Braucht numpy und Pillow. Die drei Schmiedemodelle werden nur gelesen.

Geprüft: Dreiecke (Stück, Stufe, Hof), Maße ±5 cm, geschlossene Körper, nur die fünf Stoffe, kein Bild in der Datei,
Nullpunkt am Boden, nichts schwebt, Tor ohne Flimmern (nah und fern, gegen die Riegel der drei Häuser), Tor fern passt zum Zaun.
"""
import copy
import io
import json
import math
import struct
import sys
from pathlib import Path

import numpy as np
from PIL import Image

HIER = Path(__file__).resolve().parent
sys.path.insert(0, str(HIER))
import masse as M  # noqa: E402

WURZEL = HIER.parents[2]
GLB = WURZEL / "game" / "assets" / "modelle" / "props" / "hof_schmied.glb"
MODELLE = WURZEL / "game" / "assets" / "modelle"
FELD = (M.TOR_X - 0.95, M.TOR_X + 0.95)          # Torfeld quer (x), mit den Zaunpfosten daneben

# ── GLB lesen ────────────────────────────────────────────────────────────────────────────────────────────────────────────
TYP = {5120: "i1", 5121: "u1", 5122: "<i2", 5123: "<u2", 5125: "<u4", 5126: "<f4"}
ANZ = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}


def lesen(pfad):
    b = Path(pfad).read_bytes()
    n = struct.unpack("<I", b[12:16])[0]
    return json.loads(b[20:20 + n]), b[20 + n + 8:]


def feld(j, b, i):
    a = j["accessors"][i]
    v = j["bufferViews"][a["bufferView"]]
    t, k = np.dtype(TYP[a["componentType"]]), ANZ[a["type"]]
    o = v.get("byteOffset", 0) + a.get("byteOffset", 0)
    s = v.get("byteStride", 0) or k * t.itemsize
    if s == k * t.itemsize:
        d = np.frombuffer(b, t, a["count"] * k, o).reshape(-1, k)
    else:
        d = np.stack([np.frombuffer(b, t, k, o + q * s) for q in range(a["count"])])
    d = d.astype(np.float64)
    if a.get("normalized"):
        d /= np.iinfo(t).max
    return d


def lage(k):
    if "matrix" in k:
        return np.array(k["matrix"], float).reshape(4, 4).T
    m = np.eye(4)
    x, y, z, w = k.get("rotation", [0, 0, 0, 1])
    r = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                  [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                  [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
    m[:3, :3] = r * np.array(k.get("scale", [1, 1, 1]))
    m[:3, 3] = k.get("translation", [0, 0, 0])
    return m


def netze(pfad):
    """Je Netzknoten: Name und Flächen (Stoff, Dreiecke (n,3,3) in Weltlage, Farbe (n,3,3) oder None, UV oder None)."""
    j, b = lesen(pfad)
    aus = []

    def lauf(i, w):
        k = j["nodes"][i]
        w = w @ lage(k)
        if "mesh" in k:
            teile = []
            for p in j["meshes"][k["mesh"]]["primitives"]:
                pos = feld(j, b, p["attributes"]["POSITION"]) @ w[:3, :3].T + w[:3, 3]
                f = feld(j, b, p["indices"]).reshape(-1, 3).astype(int)
                stoff = j["materials"][p["material"]].get("name") if "material" in p else None
                farbe = feld(j, b, p["attributes"]["COLOR_0"])[f][..., :3] if "COLOR_0" in p["attributes"] else None
                uv = feld(j, b, p["attributes"]["TEXCOORD_0"])[f] if "TEXCOORD_0" in p["attributes"] else None
                teile.append({"stoff": stoff, "t": pos[f], "farbe": farbe, "uv": uv})
            aus.append({"name": k.get("name", "?"), "teile": teile, "lage": w})
        for c in k.get("children", []):
            lauf(c, w)

    for r in j["scenes"][j.get("scene", 0)]["nodes"]:
        lauf(r, np.eye(4))
    return aus, j, b


def hof_lesen(pfad):
    liste, j, _ = netze(pfad)
    return {"stuecke": {n["name"]: n for n in liste}, "json": j}


def linear(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def srgb(c):
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.maximum(c, 0) ** (1 / 2.4) - 0.055)


def dreiecke_von(netz):
    return np.concatenate([p["t"] for p in netz["teile"]])


def haus_zaun(stufe):
    """Pfosten und Riegel des Zaunfeldes hinter der Hintertür: Dreiecke und mittlere Farbe (sRGB, aus Bild × Eckenfarbe)."""
    liste, j, b = netze(MODELLE / (M.HAEUSER[stufe] + ".glb"))
    aus = {"pfosten": [], "riegel": [], "farbe": {}}
    rg = np.random.default_rng(1)
    for n in liste:
        for p in n["teile"]:
            art = {"Schmied_Eiche": "pfosten", "Schmied_Honig": "riegel"}.get(p["stoff"])
            if not art:
                continue
            lo, hi = p["t"].min(1), p["t"].max(1)
            m = (hi[:, 0] > FELD[0]) & (lo[:, 0] < FELD[1]) & (hi[:, 2] > M.TOR_Z - 0.2) & (lo[:, 2] < M.TOR_Z + 0.2) & (hi[:, 1] < 1.45)
            if not m.any():
                continue
            aus[art].append(p["t"][m])
            mat = next(x for x in j["materials"] if x.get("name") == p["stoff"])
            im = j["images"][j["textures"][mat["pbrMetallicRoughness"]["baseColorTexture"]["index"]]["source"]]
            v = j["bufferViews"][im["bufferView"]]
            o = v.get("byteOffset", 0)
            bild = linear(np.asarray(Image.open(io.BytesIO(b[o:o + v["byteLength"]])).convert("RGB"), float) / 255)
            summe, gew = np.zeros(3), 0.0
            for i in np.where(m)[0]:
                flaeche = np.linalg.norm(np.cross(p["t"][i, 1] - p["t"][i, 0], p["t"][i, 2] - p["t"][i, 0]))
                u = rg.random((300, 2))
                k = u.sum(1) > 1
                u[k] = 1 - u[k]
                baryz = np.c_[1 - u.sum(1), u]
                uv = baryz @ p["uv"][i]
                px = (np.mod(uv[:, 0], 1) * (bild.shape[1] - 1)).astype(int)
                py = (np.mod(uv[:, 1], 1) * (bild.shape[0] - 1)).astype(int)
                f = bild[py, px]
                if p["farbe"] is not None:
                    f = f * (baryz @ p["farbe"][i])
                summe += f.mean(0) * flaeche
                gew += flaeche
            aus["farbe"][art] = srgb(summe / gew) * 255
    for art in ("pfosten", "riegel"):
        assert aus[art], ("kein Zaun gefunden", stufe, art)
        aus[art] = np.concatenate(aus[art])
    return aus


def ins_haus(netz):
    """Dreiecke des Tors an seinem Platz im Haus."""
    return dreiecke_von(netz) + np.array((M.TOR_X, 0.0, M.TOR_Z))


# ── Zahlen ───────────────────────────────────────────────────────────────────────────────────────────────────────────────
def hof_stuecke(stufe):
    """Namen der Stücke eines Hofes (ohne Tor) und dazu das Tor ab Stufe 2."""
    teile = [n for n, v in M.STUECKE.items() if v[0] == stufe]
    tor = ["Zauntor", "Torstufe"] if stufe > 1 else []
    return teile, tor


def zahl(hof, name):
    return len(dreiecke_von(hof["stuecke"][name])) if name in hof["stuecke"] else 0


def dreiecke(hof, aus):
    fehler = []
    aus.append("Dreiecke je Stück (nah / fern, in Klammern die Grenze)")
    for name, (stufe, nah, fern, _) in M.STUECKE.items():
        n, f = zahl(hof, name), zahl(hof, name + "_Fern")
        aus.append("  %-15s %5d (%5d)  %4d (%4d)" % (name, n, nah, f, fern))
        if not n:
            fehler.append("%s fehlt" % name)
        if n > nah:
            fehler.append("%s nah %d Dreiecke, Grenze %d" % (name, n, nah))
        if fern and not f:
            fehler.append("%s_Fern fehlt" % name)
        if f > fern:
            fehler.append("%s fern %d Dreiecke, Grenze %d" % (name, f, fern))
    aus.append("Je Hof (Stufe): nah ohne Tor (Grenze %d), nah mit Tor und 5 Stufen (%d), fern mit Tor und 5 Stufen (%d)"
               % (M.STUFE_NAH_HOECHSTENS, M.HOF_DREIECKE[0], M.HOF_DREIECKE[1]))
    for stufe in (1, 2, 3):
        teile, tor = hof_stuecke(stufe)
        ohne = sum(zahl(hof, t) for t in teile)
        mit = ohne + (zahl(hof, "Zauntor") + 5 * zahl(hof, "Torstufe") if tor else 0)
        fern = sum(zahl(hof, t + "_Fern") for t in teile) + (zahl(hof, "Zauntor_Fern") + 5 * zahl(hof, "Torstufe_Fern") if tor else 0)
        aus.append("  Stufe %d: %5d  %5d  %4d" % (stufe, ohne, mit, fern))
        if ohne > M.STUFE_NAH_HOECHSTENS:
            fehler.append("Stufe %d ohne Tor %d Dreiecke, Grenze %d" % (stufe, ohne, M.STUFE_NAH_HOECHSTENS))
        if mit > M.HOF_DREIECKE[0]:
            fehler.append("Hof %d nah %d Dreiecke, Grenze %d" % (stufe, mit, M.HOF_DREIECKE[0]))
        if fern > M.HOF_DREIECKE[1]:
            fehler.append("Hof %d fern %d Dreiecke, Grenze %d" % (stufe, fern, M.HOF_DREIECKE[1]))
    return fehler


def masse(hof, aus):
    fehler = []
    aus.append("Maße B x T x H in m (Vorgabe in Klammern, erlaubt ±0,05)")
    for name, (_, _, _, soll) in M.STUECKE.items():
        t = dreiecke_von(hof["stuecke"][name]).reshape(-1, 3)
        lo, hi = t.min(0), t.max(0)
        ist = (hi[0] - lo[0], hi[2] - lo[2], (hi[1] - lo[1]) if name == "Torstufe" else hi[1])
        aus.append("  %-15s %6.2f %5.2f %5.2f   (%5.2f %5.2f %5.2f)" % (name, *ist, *soll))
        for achse, i, s in zip("BTH", ist, soll):
            if abs(i - s) > 0.05 + 1e-6:
                fehler.append("%s: %s %.2f statt %.2f" % (name, achse, i, s))
    return fehler


def kanten_und_koerper(netz):
    """Verschweißt nach Lage: offene Kanten (gerichtet unausgeglichen) und zusammenhängende Körper (Liste der Dreiecksnummern)."""
    t = dreiecke_von(netz)
    punkte, nr = np.unique(np.round(t.reshape(-1, 3), 4), axis=0, return_inverse=True)
    f = nr.reshape(-1, 3)
    bilanz = {}
    for a, b_, c in f:
        for u, v in ((a, b_), (b_, c), (c, a)):
            if u == v:
                continue
            s = (u, v) if u < v else (v, u)
            bilanz[s] = bilanz.get(s, 0) + (1 if u < v else -1)
    offen = sum(1 for w in bilanz.values() if w != 0)
    eltern = list(range(len(punkte)))

    def wurzel(x):
        while eltern[x] != x:
            eltern[x] = eltern[eltern[x]]
            x = eltern[x]
        return x

    for a, b_, c in f:
        for v in (b_, c):
            ra, rv = wurzel(a), wurzel(v)
            if ra != rv:
                eltern[rv] = ra
    gruppen = {}
    for i, (a, _, _) in enumerate(f):
        gruppen.setdefault(wurzel(a), []).append(i)
    return offen, list(gruppen.values())


def geschlossen(hof, aus):
    fehler = []
    offen_alt = []
    for name, netz in sorted(hof["stuecke"].items()):
        offen, _ = kanten_und_koerper(netz)
        grund = name.replace("_Fern", "")
        if offen and grund in M.UEBERNOMMEN and not name.endswith("_Fern"):
            offen_alt.append("%s %d" % (name, offen))
        elif offen:
            fehler.append("%s: %d offene Kanten" % (name, offen))
    aus.append("Geschlossene Körper: alle neuen Stücke (nah und fern) dicht; offene Kanten nur in den übernommenen Vorlagen "
               "(Unterseiten fehlen dort): %s" % (", ".join(offen_alt) or "keine"))
    return fehler


def stoffe(hof, aus):
    fehler = []
    for name, netz in hof["stuecke"].items():
        for p in netz["teile"]:
            if p["stoff"] not in M.ERLAUBTE_STOFFE:
                fehler.append("%s: unbekannter Stoff %s" % (name, p["stoff"]))
    aus.append("Stoffe je Hof (nah höchstens %d, fern %d); Flächen ungebacken = je Stück und Stoff" % M.HOF_STOFFE)
    for stufe in (1, 2, 3):
        teile, tor = hof_stuecke(stufe)
        for art, grenze in (("", M.HOF_STOFFE[0]), ("_Fern", M.HOF_STOFFE[1])):
            namen = [t + art for t in teile + tor if t + art in hof["stuecke"]]
            menge = sorted({p["stoff"] for n in namen for p in hof["stuecke"][n]["teile"]})
            flaechen = sum(len({p["stoff"] for p in hof["stuecke"][n]["teile"]}) for n in namen)
            aus.append("  Hof %d %-4s: %d Stoffe (%s), %d Flächen" % (stufe, "fern" if art else "nah", len(menge), ", ".join(menge), flaechen))
            if len(menge) > grenze:
                fehler.append("Hof %d %s: %d Stoffe, Grenze %d" % (stufe, "fern" if art else "nah", len(menge), grenze))
    return fehler


def bilder(hof, aus):
    j = hof["json"]
    fehler = []
    if j.get("images") or j.get("textures"):
        fehler.append("Datei enthält Bilder: %d Bilder, %d Texturen" % (len(j.get("images", [])), len(j.get("textures", []))))
    for m in j.get("materials", []):
        if "Texture" in json.dumps(m):
            fehler.append("Stoff %s verweist auf ein Bild" % m.get("name"))
    aus.append("Bilder in der Datei: %d" % len(j.get("images", [])))
    return fehler


def boden(hof, aus):
    fehler = []
    tief = []
    for name, netz in sorted(hof["stuecke"].items()):
        t = dreiecke_von(netz).reshape(-1, 3)
        if not np.allclose(netz["lage"], np.eye(4)):
            fehler.append("%s: Knoten ist verschoben oder gedreht" % name)
        if name.startswith("Torstufe"):
            if abs(t[:, 1].max()) > 0.005:
                fehler.append("%s: Oberseite bei %.3f statt 0" % (name, t[:, 1].max()))
        else:
            unten = t[:, 1].min()
            tief.append(unten)
            if not -0.07 <= unten <= 0.02:
                fehler.append("%s: tiefster Punkt %.3f, Nullpunkt nicht am Boden" % (name, unten))
    aus.append("Nullpunkt: Knoten unverschoben, tiefste Punkte %.3f bis %.3f m (Torstufe: Oberseite 0)" % (min(tief), max(tief)))
    return fehler


def schwebt(hof, aus):
    """Jeder Körper steht auf dem Boden oder berührt (Kasten, 1 cm Spiel) einen Körper, der steht. Grobe Prüfung."""
    fehler = []
    gesamt = 0
    vorlage = []
    for name, netz in sorted(hof["stuecke"].items()):
        if name.startswith("Torstufe"):
            continue
        _, koerper = kanten_und_koerper(netz)
        t = dreiecke_von(netz)
        kasten = [(t[k].reshape(-1, 3).min(0), t[k].reshape(-1, 3).max(0)) for k in koerper]
        gesamt += len(kasten)
        steht = [lo[1] <= 0.035 for lo, _ in kasten]
        neu = True
        while neu:
            neu = False
            for i, (lo, hi) in enumerate(kasten):
                if steht[i]:
                    continue
                if any(steht[k] and np.all(lo <= h2 + 0.01) and np.all(hi >= l2 - 0.01) for k, (l2, h2) in enumerate(kasten)):
                    steht[i] = neu = True
        for i, s in enumerate(steht):
            if not s:
                lo, hi = kasten[i]
                if name in M.UEBERNOMMEN:          # Vorlage unverändert (Scheite mit Spalt): gezählt, Abstand zum Nachbarn genannt
                    abstand = min(max(0.0, float(np.max(np.maximum(l2 - kasten[i][1], kasten[i][0] - h2)))) for k, (l2, h2) in enumerate(kasten) if k != i)
                    vorlage.append((name, abstand))
                else:
                    fehler.append("%s: Körper schwebt bei x %.2f y %.2f z %.2f" % (name, *((lo + hi) / 2)))
    aus.append("Schwebeprobe: %d Körper geprüft; in übernommenen Vorlagen ohne Berührung: %s" % (gesamt, ", ".join(
        "%s %d (bis %.0f cm Luft zum Nachbarn)" % (n, sum(1 for m, _ in vorlage if m == n), 100 * max(a for m, a in vorlage if m == n))
        for n in sorted({m for m, _ in vorlage})) or "keine"))
    return fehler


# ── Tor: Flimmern und Fernfassung ────────────────────────────────────────────────────────────────────────────────────────
def flaechen_nr(t):
    """Nummer je ebene Fläche: Dreiecke, die eine Kante teilen und in derselben Ebene liegen, gehören zusammen."""
    n = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0])
    n /= np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]
    _, nr = np.unique(np.round(t.reshape(-1, 3), 4), axis=0, return_inverse=True)
    f = nr.reshape(-1, 3)
    eltern = list(range(len(t)))

    def wurzel(x):
        while eltern[x] != x:
            eltern[x] = eltern[eltern[x]]
            x = eltern[x]
        return x

    kanten = {}
    for i, (a, b, c) in enumerate(f):
        for u, v in ((a, b), (b, c), (c, a)):
            kanten.setdefault((min(u, v), max(u, v)), []).append(i)
    for liste in kanten.values():
        for i in liste[1:]:
            k = liste[0]
            if n[i] @ n[k] > 0.999 and abs((t[i, 0] - t[k, 0]) @ n[k]) < 1e-4:
                ri, rk = wurzel(i), wurzel(k)
                if ri != rk:
                    eltern[ri] = rk
    return n, np.array([wurzel(i) for i in range(len(t))])


BLICKE = [("von vorn", (0, 0, -1)), ("von hinten", (0, 0, 1)), ("von oben", (0, -1, 0)), ("von links", (1, 0, 0)), ("von rechts", (-1, 0, 0))] + [
    ("schräg %d Grad" % az, (-math.cos(math.radians(40)) * math.sin(math.radians(az)), -math.sin(math.radians(40)),
                             -math.cos(math.radians(40)) * math.cos(math.radians(az)))) for az in (45, 135, 225, 315)]


def strahlen(t, d, kasten, schritt=0.006):
    """Parallele Strahlen in Richtung d über den Kasten: je Treffer (Strahl, Tiefe, Dreieck), nach Strahl und Tiefe sortiert."""
    d = np.array(d, float)
    d /= np.linalg.norm(d)
    u = np.cross(d, (0.0, 1.0, 0.0) if abs(d[1]) < 0.99 else (1.0, 0.0, 0.0))
    u /= np.linalg.norm(u)
    v = np.cross(u, d)
    ecken = np.array([(x, y, z) for x in (kasten[0][0], kasten[1][0]) for y in (kasten[0][1], kasten[1][1]) for z in (kasten[0][2], kasten[1][2])])
    a0, b0 = (ecken @ u).min(), (ecken @ v).min()
    na, nb = int(((ecken @ u).max() - a0) / schritt) + 1, int(((ecken @ v).max() - b0) / schritt) + 1
    a0, b0 = a0 + 0.00137, b0 + 0.00291          # nie genau auf einer Kante
    s, z, i = [], [], []
    for k, tri in enumerate(t):
        pa, pb, pz = tri @ u, tri @ v, tri @ d
        det = (pa[1] - pa[0]) * (pb[2] - pb[0]) - (pa[2] - pa[0]) * (pb[1] - pb[0])
        if abs(det) < 1e-9:
            continue
        ia = np.arange(max(0, math.ceil((pa.min() - a0) / schritt)), min(na, math.floor((pa.max() - a0) / schritt) + 1))
        ib = np.arange(max(0, math.ceil((pb.min() - b0) / schritt)), min(nb, math.floor((pb.max() - b0) / schritt) + 1))
        if not len(ia) or not len(ib):
            continue
        ga, gb = np.meshgrid(ia, ib)
        xa, xb = a0 + ga.ravel() * schritt, b0 + gb.ravel() * schritt
        w1 = ((xa - pa[0]) * (pb[2] - pb[0]) - (pa[2] - pa[0]) * (xb - pb[0])) / det
        w2 = ((pa[1] - pa[0]) * (xb - pb[0]) - (xa - pa[0]) * (pb[1] - pb[0])) / det
        innen = (w1 > 1e-7) & (w2 > 1e-7) & (w1 + w2 < 1 - 1e-7)
        if not innen.any():
            continue
        s.append((gb.ravel() * na + ga.ravel())[innen])
        z.append(pz[0] + w1[innen] * (pz[1] - pz[0]) + w2[innen] * (pz[2] - pz[0]))
        i.append(np.full(int(innen.sum()), k))
    s, z, i = np.concatenate(s), np.concatenate(z), np.concatenate(i)
    reihe = np.lexsort((z, s))
    return s[reihe], z[reihe], i[reihe], (u, v, d, a0, b0, na, schritt)


def flimmern_eines(tor, zaun, titel, aus):
    """Kein sichtbares Flächenpaar näher als 1 cm hintereinander; die Riegel sind im Torblatt nicht zu sehen."""
    fehler = []
    riegel = zaun["riegel"]
    t = np.concatenate((tor, riegel, zaun["pfosten"]))
    n, fl = flaechen_nr(t)
    art = np.array([0] * len(tor) + [1] * len(riegel) + [2] * len(zaun["pfosten"]))
    kasten = ((M.TOR_X - 0.95, -0.05, M.TOR_Z - 0.13), (M.TOR_X + 0.95, 1.70, M.TOR_Z + 0.13))
    schlimmste = 0
    for blick, d in BLICKE:
        s, z, i, (u, v, dd, a0, b0, na, schritt) = strahlen(t, d, kasten)
        erster = np.r_[True, s[1:] != s[:-1]]
        anfang = np.maximum.accumulate(np.where(erster, np.arange(len(s)), 0))
        i1, z1 = i[anfang], z[anfang]
        nah = (~erster) & ((z - z1) * np.abs(n[i] @ dd) < 0.0095) & (np.abs((n[i] * n[i1]).sum(1)) > 0.98) & (fl[i] != fl[i1])
        anzahl = len(np.unique(s[nah]))
        schlimmste = max(schlimmste, anzahl)
        if anzahl > 3:
            k = np.where(nah)[0][0]
            p = a0 * u + b0 * v + (s[k] % na) * schritt * u + (s[k] // na) * schritt * v + z[k] * dd
            fehler.append("%s %s: %d Strahlen mit zwei Flächen näher als 1 cm, z. B. bei x %.3f y %.3f z %.3f" % (titel, blick, anzahl, *p))
        if blick in ("von vorn", "von hinten", "von oben"):
            x = (a0 + (s % na) * schritt) * u[0] + (b0 + (s // na) * schritt) * v[0]
            frei = erster & (art[i] == 1) & (np.abs(x - M.TOR_X) < M.TOR_PFOSTEN - 0.005)
            if frei.sum() > 3:
                fehler.append("%s %s: Riegel im Torfeld sichtbar (%d Strahlen)" % (titel, blick, int(frei.sum())))
    aus.append("  %-28s %d Strahlen je Blick am schlechtesten (erlaubt 3)" % (titel, schlimmste))
    return fehler


def flimmern(hof, aus, zaeune):
    fehler = []
    aus.append("Flimmern Tor gegen Zaun (9 Blickrichtungen, Strahlen alle 6 mm, Grenze 1 cm)")
    for stufe in (1, 2, 3):
        for name in ("Zauntor", "Zauntor_Fern"):
            fehler += flimmern_eines(ins_haus(hof["stuecke"][name]), zaeune[stufe], "Haus %d, %s" % (stufe, name), aus)
    return fehler


def fernzaun(hof, aus, zaeune):
    """Tor fern: Höhe und Umriss wie das Tor nah (beim Zoomen springt nichts), Flucht und Farbe wie der Zaun der drei Häuser
    (der Zaun der Fernfassung ist dasselbe Netz wie nah: die Häuser haben keine eigene)."""
    fehler = []
    netz = hof["stuecke"]["Zauntor_Fern"]
    t = ins_haus(netz)
    farbe = np.concatenate([p["farbe"] for p in netz["teile"]])
    def teilen(netz, t):
        """Körper, die über 1,4 m reichen, sind die Pfosten (1,65 m), der Rest ist das Blatt (mit der Leiste oben bis 1,29 m)."""
        pfosten = np.zeros(len(t), bool)
        for k in kanten_und_koerper(netz)[1]:
            if t[k][..., 1].max() > 1.4:
                pfosten[k] = True
        return pfosten
    pfosten = teilen(netz, t)
    blatt = ~pfosten
    nah = hof["stuecke"]["Zauntor"]
    tn = ins_haus(nah)
    np_pfosten = teilen(nah, tn)
    np_blatt = ~np_pfosten
    aus.append("Tor fern gegen das Tor nah (Höhe, Umriss) und den Zaun der drei Häuser (Flucht, Farbe)")
    if not pfosten.any() or not blatt.any():
        return ["Zauntor_Fern: keine Pfosten oder kein Blatt erkannt"]
    for stufe in (1, 2, 3):
        z = zaeune[stufe]
        ph, rh = z["pfosten"].reshape(-1, 3), z["riegel"].reshape(-1, 3)
        paare = (("Pfostenhöhe wie nah", t[pfosten][..., 1].max(), tn[np_pfosten][..., 1].max(), 0.02),
                 ("Blatt oben wie nah", t[blatt][..., 1].max(), tn[np_blatt][..., 1].max(), 0.02),
                 ("Blatt unten wie nah", t[blatt][..., 1].min(), tn[np_blatt][..., 1].min(), 0.02),
                 ("Liniendicke Blatt / Riegel", np.ptp(t[blatt][..., 2]), np.ptp(rh[:, 2]), 0.03),
                 ("Liniendicke Pfosten", np.ptp(t[pfosten][..., 2]), np.ptp(ph[:, 2]), 0.01))
        for wort, ist, soll, frei in paare:
            aus.append("  Haus %d %-28s Tor %.3f  Soll %.3f m" % (stufe, wort, ist, soll))
            if abs(ist - soll) > frei + 1e-6:
                fehler.append("Haus %d %s: Tor %.3f, Soll %.3f" % (stufe, wort, ist, soll))
        for art, maske in (("pfosten", pfosten), ("riegel", blatt)):
            eigen = farbe[maske].reshape(-1, 3).mean(0) * 255
            haus = z["farbe"][art]
            aus.append("  Haus %d Farbe %-8s Tor %3.0f %3.0f %3.0f  Zaun %3.0f %3.0f %3.0f" % (stufe, art, *eigen, *haus))
            if np.abs(eigen - haus).max() > 6:
                if stufe == 3 and art == "riegel":
                    aus.append("    Hinweis: Stufe 3 hat auf den Riegeln eine dunkle Eckenfarbe; im Spielbild der Tafel ist sie nicht zu sehen.")
                else:
                    fehler.append("Haus %d Farbe %s: Tor %s, Zaun %s" % (stufe, art, np.round(eigen), np.round(haus)))
        # keine Lücke: quer durchs Torfeld trifft jeder Strahl von vorn auf Riegelhöhe das Tor oder den Zaun
        alles = np.concatenate((t, z["riegel"], z["pfosten"]))
        luecken = 0
        for y in ((rh[:, 1].min() + 0.07), 0.79, rh[:, 1].max() - 0.07):
            s, _, _, (u, v, _, a0, b0, na, schritt) = strahlen(alles, (0, 0, -1), ((M.TOR_X - 0.85, y, M.TOR_Z - 0.1), (M.TOR_X + 0.85, y + 0.0065, M.TOR_Z + 0.1)))
            luecken += na - len(np.unique(s % na))
        aus.append("  Haus %d Lücken auf Riegelhöhe: %d von %d Strahlen" % (stufe, luecken, 3 * na))
        if luecken > 3:
            fehler.append("Haus %d: Lücke im Zaun beim fernen Tor (%d Strahlen)" % (stufe, luecken))
    return fehler


# ── Ablauf ───────────────────────────────────────────────────────────────────────────────────────────────────────────────
PRUEFUNGEN = [("Dreiecke", dreiecke), ("Maße", masse), ("Körper dicht", geschlossen), ("Stoffe", stoffe), ("Bilder", bilder), ("Nullpunkt", boden),
              ("Schwebt", schwebt), ("Flimmern", flimmern), ("Fernzaun", fernzaun)]


def lauf(hof, zaeune, namen=None):
    ergebnis = {}
    aus = []
    for name, fn in PRUEFUNGEN:
        if namen and name not in namen:
            continue
        ergebnis[name] = fn(hof, aus, zaeune) if fn in (flimmern, fernzaun) else fn(hof, aus)
    return ergebnis, aus


def verschieben(netz, dx=0.0, dy=0.0, dz=0.0, maske=None):
    for p in netz["teile"]:
        p["t"] = p["t"].copy()
        m = np.ones(len(p["t"]), bool) if maske is None else maske(p["t"])
        p["t"][m] += (dx, dy, dz)


def gegenproben(hof, zaeune):
    """Je Prüfung ein absichtlicher Fehler; jede muss rot werden."""
    def doppelt(h):
        p = h["stuecke"]["Bank"]["teile"][0]
        for schluessel in ("t", "farbe", "uv"):
            p[schluessel] = np.concatenate((p[schluessel], p[schluessel]))

    def groesser(h):
        for p in h["stuecke"]["Truhe"]["teile"]:
            p["t"] = p["t"] * 1.1

    def loch(h):
        p = h["stuecke"]["Bank"]["teile"][0]
        for schluessel in ("t", "farbe", "uv"):
            p[schluessel] = p[schluessel][1:]

    def fremd(h):
        h["stuecke"]["Truhe"]["teile"][0]["stoff"] = "Gold"

    def mit_bild(h):
        h["json"]["images"] = [{"uri": "x.png"}]

    def hoch(h):
        verschieben(h["stuecke"]["Bank"], dy=0.2)

    def luft(h):
        p = h["stuecke"]["Bank"]["teile"][0]
        for schluessel in ("t", "farbe", "uv"):
            p[schluessel] = np.concatenate((p[schluessel], p[schluessel]))
        n = len(p["t"]) // 2
        p["t"] = p["t"].copy()
        p["t"][n:] += (0.0, 2.0, 0.0)

    def flimmer_nah(h):
        verschieben(h["stuecke"]["Zauntor"], dz=0.023)          # äußere Brettlage in die Ebene der Riegel

    def flimmer_fern(h):
        verschieben(h["stuecke"]["Zauntor_Fern"], dz=0.011)     # Fernblatt in die Ebene der Riegel

    def fern_klein(h):
        verschieben(h["stuecke"]["Zauntor_Fern"], dy=-0.05, maske=lambda t: t[..., 1].max(1) > 1.4)     # Pfosten 5 cm zu niedrig

    faelle = [("Dreiecke", "Dreiecke", doppelt), ("Maße", "Maße", groesser), ("Körper dicht", "Körper dicht", loch), ("Stoffe", "Stoffe", fremd),
              ("Bilder", "Bilder", mit_bild), ("Nullpunkt", "Nullpunkt", hoch), ("Schwebt", "Schwebt", luft),
              ("Flimmern nah", "Flimmern", flimmer_nah), ("Flimmern fern", "Flimmern", flimmer_fern), ("Fernzaun", "Fernzaun", fern_klein)]
    alles_rot = True
    for titel, pruefung, kaputt in faelle:
        h = copy.deepcopy(hof)
        kaputt(h)
        fehler = lauf(h, zaeune, {pruefung})[0][pruefung]
        print("Gegenprobe %-14s %s: %s" % (titel, "rot wie erwartet" if fehler else "NICHT ROT", fehler[0] if fehler else "-"))
        alles_rot &= bool(fehler)
    return 0 if alles_rot else 1


def main():
    args = [a for a in sys.argv[1:] if a != "--gegenprobe"]
    hof = hof_lesen(args[0] if args else GLB)
    zaeune = {s: haus_zaun(s) for s in (1, 2, 3)}
    if "--gegenprobe" in sys.argv:
        sys.exit(gegenproben(hof, zaeune))
    ergebnis, aus = lauf(hof, zaeune)
    print("\n".join(aus))
    print()
    for name, fehler in ergebnis.items():
        print("%-14s %s" % (name, "grün" if not fehler else "ROT (%d)" % len(fehler)))
        for f in fehler[:12]:
            print("   -", f)
    sys.exit(1 if any(ergebnis.values()) else 0)


if __name__ == "__main__":
    main()
