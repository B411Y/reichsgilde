"""bibliothek.py: Material-Bibliothek der Modelle im malerischen Realismus (Palette C "Spaetmittelalter erdig").

Nutzt malerisch.py (gemeinsames Skript, vom Boden-Zweig) und macht daraus die vier Atlanten der Modelle neu, mit denselben Dateinamen und
demselben Gitter, damit Shader (oberflaeche.gdshader) und Modelle unveraendert laden:

    relief_farbe_hoehe.webp          13 Schichten 1024 x 1024, eine Spalte, RGBA (Farbe, Hoehe)
    relief_normal_rauheit_ao.webp    13 Schichten, RGBA (Normale RG, Rauheit B, Verdeckung A)
    modelle_farbe_hoehe.webp         24 Plaetze 1024 x 1024 im Gitter 2 x 12, RGBA
    modelle_normal_rauheit.webp      dasselbe, RGB
    pixel_farbe.webp                 danach von tools/oberflaeche/pixel_fassung.py neu gerechnet (nicht hier)

Rezept wie malerisch.py: harte Stoffe V1 (nur Kuwahara), weiche V3 (Kuwahara + SLIC-Flecken + Pinselstrich), weiches Licht aus der Hoehe,
Normale auf 50 %, Rauheit mindestens 0,8, Verdeckung weichgezeichnet und um ein Viertel schwaecher, Hoehe leicht weich.
Die Quelle ist der Stand QUELLE_STAND der Dateien (git show), der Lauf ist wiederholbar. In materialbibliothek.json werden "mittel" (und im Block
"relief" "ao_mittel", "tiefe") neu gesetzt: Der Shader teilt durch die mittlere Farbe, die Hausfarben bleiben deshalb, wie sie sind.

    python3 tools/modelle/malerisch/bibliothek.py [--nur=bruchstein,eisen] [--vorschau=<Ordner>] [--cache=<Ordner>] [--ziel=<Ordner>] [--ohne-schreiben]
"""
import json
import os
import sys
import time

import numpy as np
from PIL import Image

import malerisch as m

Image.MAX_IMAGE_PIXELS = None
S = 1024                       # Kantenlaenge einer Schicht in den Atlanten
RELIEF_TIEFE = 0.7             # Relieftiefe (Parallax) auf 70 % (Inventur 6: Malstil ist flach)
AO_STAERKE = 0.75              # Verdeckung um ein Viertel schwaecher
AO_FARBE = 0.55                # wie REL_AO_FARBE in oberflaeche.gdshader

# Stoff: (Kuwahara-Art, Rampe in paletten.json, Kontrastspanne, Kuwahara-Groesse)
HOLZ = ("v3", ["holz_dunkel", "holz", "ocker"], 0.20, 10)
STEIN = ("v1", ["stein_dunkel", "stein", "stein_hell"], 0.14, 10)
STOFFE = {
    "bruchstein": STEIN, "quader": STEIN,
    "kalkputz": ("v1", ["putz_schatten", "putz"], 0.12, 10),
    "lehmputz": ("v1", ["erde", "ocker"], 0.14, 10),
    "fachwerkholz": HOLZ, "bretter": HOLZ, "planken": HOLZ,
    "dachziegel": ("v1", ["schatten", "ziegel", "ocker"], 0.16, 10),
    "schiefer": ("v1", ["schatten", "stein_dunkel", "stein"], 0.14, 10),
    "stroh": ("v3", ["holz", "ocker", "licht"], 0.18, 6),
    "sandstein": ("v1", ["stein", "ocker", "stein_hell"], 0.14, 10),
    "ziegelstein": ("v1", ["holz_dunkel", "ziegel", "ocker"], 0.16, 10),
    "holzschindeln": HOLZ,
    "pflaster": ("v1", ["schatten", "stein_dunkel", "stein", "stein_hell"], 0.16, 10),
    "eisen": ("v1", ["schatten", "metall", "stein"], 0.12, 6),
    "kupfer": ("v1", ["schatten", "gras_dunkel", "gras"], 0.14, 6),
    "leder": ("v3", ["holz_dunkel", "holz"], 0.18, 6),
    "tuch": ("v3", ["putz_schatten", "putz", "licht"], 0.14, 6),
    "farbholz": ("v3", ["stein", "putz_schatten", "putz"], 0.16, 8),
    "rinde": ("v3", ["schatten", "holz_dunkel", "holz"], 0.22, 8),
    "fels": ("v1", ["stein_dunkel", "stein", "stein_hell"], 0.14, 10),
    "laub": ("v3", ["gras_dunkel", "gras", "gras_hell"], 0.22, 6),
    "nadeln": ("v3", ["schatten", "gras_dunkel", "gras"], 0.20, 6),
    "fell": ("v3", ["holz_dunkel", "holz", "haut"], 0.14, 6),
}
for _n, (_art, _r, _sp, _k) in STOFFE.items():
    m.STOFF["b_" + _n] = dict(art=_art, fleck=0.030 if _art == "v3" else 0.015, licht=0.12 if _art == "v3" else 0.15,
                              rest=0.35 if _art == "v3" else 0.30, achse=None, spanne=_sp)

RELIEF = "bruchstein quader kalkputz lehmputz fachwerkholz bretter dachziegel schiefer stroh sandstein ziegelstein holzschindeln pflaster".split()
MODELLE = ("bruchstein quader kalkputz lehmputz fachwerkholz bretter dachziegel schiefer stroh sandstein ziegelstein eisen kupfer holzschindeln "
           "leder tuch farbholz rinde fels planken laub nadeln fell").split()    # Platz i im Gitter 2 x 12 (Zeile i // 2, Spalte i % 2); Platz 23 leer


def json_text(d, ein=0):
    """Wie die Datei bisher geschrieben ist: Schluessel unter Schluessel, Eintraege in Listen und Zahlenlisten je auf einer Zeile."""
    pad = "  " * (ein + 1)
    zeilen = []
    for k, v in d.items():
        if isinstance(v, list) and v and isinstance(v[0], dict):
            inner = ",\n".join(pad + "  " + json.dumps(e, ensure_ascii=False) for e in v)
            zeilen.append(f'{pad}{json.dumps(k)}: [\n{inner}\n{pad}]')
        elif isinstance(v, dict) and ein == 0 and k in ("relief", "pixel"):
            zeilen.append(f"{pad}{json.dumps(k)}: " + json.dumps(v, indent=2, ensure_ascii=False).replace("\n", "\n" + pad))
        elif isinstance(v, dict):
            zeilen.append(f"{pad}{json.dumps(k)}: " + json_text(v, ein + 1).lstrip())
        else:
            zeilen.append(f"{pad}{json.dumps(k, ensure_ascii=False)}: {json.dumps(v, ensure_ascii=False)}")
    return "{\n" + ",\n".join(zeilen) + "\n" + "  " * ein + "}"


def lesen(rel):
    return np.asarray(m.quelle_lesen(rel, None).convert("RGBA"))


def schicht_slice(i, spalten):
    z, sp = divmod(i, spalten)
    return slice(z * S, (z + 1) * S), slice(sp * S, (sp + 1) * S)


def albedo(rgba, name, saat, tmp):
    """RGBA-Schicht (uint8) -> neues RGBA (Farbe malerisch, Hoehe leicht weich)."""
    art, rampe, spanne, groesse = STOFFE[name]
    m.KUWAHARA = f"{groesse} 4 0.5 1"
    ton, rampen = m.palette_laden()
    rampen = dict(rampen)
    rampen["b_" + name] = rampe
    rgb = np.asarray(Image.fromarray(rgba[..., :3]).resize((m.N, m.N), Image.LANCZOS)).astype(np.float32) / 255
    h = np.asarray(Image.fromarray(rgba[..., 3]).resize((m.N, m.N), Image.BICUBIC)).astype(np.float32) / 255
    alb = m.malerisch(rgb, h, "b_" + name, ton, rampen, saat, tmp)
    klein = np.asarray(Image.fromarray((np.clip(alb, 0, 1) * 255 + .5).astype(np.uint8)).resize((S, S), Image.LANCZOS))
    hoehe = (np.clip(m.gauss(rgba[..., 3].astype(np.float32) / 255, 1.0), 0, 1) * 255 + .5).astype(np.uint8)
    return np.dstack([klein, hoehe])


def normalen(nr, name):
    """nr: (S,S,3 oder 4) uint8 -> gezaehmt; ein 4. Kanal (Verdeckung) wird weich und schwaecher."""
    aus = m.normale_zaehmen(nr[..., :3])
    if nr.shape[2] == 4:
        ao = m.gauss(nr[..., 3].astype(np.float32) / 255, 2.0)
        ao = 1 - (1 - ao) * AO_STAERKE
        aus = np.dstack([aus, (np.clip(ao, 0, 1) * 255 + .5).astype(np.uint8)])
    return aus


def lin(c8):
    c = c8.astype(np.float64) / 255
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def relief_mittel(fh, nr, staerke):
    """Mittlere Farbe wie tools/oberflaeche/relief_texturen.py: Farbe x Verdeckungsabdunklung x mittleres Streiflicht."""
    farbe = lin(fh[..., :3])
    ao = nr[..., 3].astype(np.float64) / 255
    fak = 1.0 - AO_FARBE * (1.0 - ao)
    mittel = (farbe * fak[..., None]).reshape(-1, 3).mean(0)
    tx, ty = (nr[..., 0] / 127.5 - 1) * staerke, (nr[..., 1] / 127.5 - 1) * staerke
    n3 = np.dstack([tx, np.ones_like(tx), ty])
    n3 /= np.linalg.norm(n3, axis=2, keepdims=True)
    cosm = 0.0
    for el in (35.0, 55.0):
        L = np.array([np.cos(np.radians(el)) * 0.7071, np.sin(np.radians(el)), np.cos(np.radians(el)) * 0.7071])
        cosm += np.maximum(0.0, (n3 * L).sum(2)).mean() / L[1] / 2
    return [round(float(x), 5) for x in mittel * cosm], round(float(fak.mean()), 4)


def schicht_rechnen(art, name, i, quellen, cache, tmp, vorschau):
    """Eine Schicht (art 'relief' oder 'modelle'); Ergebnis (RGBA-Farbe, Normalen-Schicht) mit Zwischenspeicher."""
    pfad = os.path.join(cache, f"{art}_{name}.npz")
    if os.path.exists(pfad):
        d = np.load(pfad)
        return d["f"], d["n"]
    t = time.time()
    qf, qn, spalten = quellen
    a, b = schicht_slice(i, spalten)
    f = albedo(qf[a, b], name, 100 + i + (0 if art == "relief" else 50), tmp)
    n = normalen(qn[a, b], name)
    np.savez(pfad, f=f, n=n)
    print(f"{art}/{name}: {time.time() - t:.0f}s, Naht {m.naht(f[..., :3]):.2f}", flush=True)
    if vorschau:
        Image.fromarray(np.vstack([np.hstack([qf[a, b][..., :3], f[..., :3]])] * 1)).save(os.path.join(vorschau, f"{art}_{name}.jpg"), quality=90)
    return f, n


def speichern(pfad, arr, verlustfrei, rgba):
    bild = Image.fromarray(arr, "RGBA" if rgba else "RGB")
    if verlustfrei:
        bild.save(pfad, "WEBP", lossless=True, quality=100, method=4, exact=True)
    elif rgba:
        bild.save(pfad, "WEBP", lossless=False, quality=95, alpha_quality=100, method=4, exact=True)
    else:
        bild.save(pfad, "WEBP", lossless=False, quality=95, method=4)
    print(f"{pfad}: {os.path.getsize(pfad) / 1e6:.1f} MB", flush=True)


def main():
    opt = dict(a[2:].split("=", 1) if "=" in a else (a[2:], "1") for a in sys.argv[1:] if a.startswith("--"))
    nur = set(opt["nur"].split(",")) if "nur" in opt else None
    ziel = opt.get("ziel", os.path.join(m.REPO, "game/assets/texturen/modelle"))
    cache = opt.get("cache", os.path.expanduser("~/.cache/reichsgilde/bibliothek"))
    vorschau = opt.get("vorschau")
    os.makedirs(cache, exist_ok=True)
    if vorschau:
        os.makedirs(vorschau, exist_ok=True)
    import tempfile
    tmp = tempfile.mkdtemp(prefix="bibliothek_")
    rf, rn = lesen("modelle/relief_farbe_hoehe.webp"), lesen("modelle/relief_normal_rauheit_ao.webp")
    mf, mn = lesen("modelle/modelle_farbe_hoehe.webp"), lesen("modelle/modelle_normal_rauheit.webp")[..., :3]
    daten_pfad = os.path.join(m.REPO, "game/daten/materialbibliothek.json")
    daten = json.loads(m.subprocess.run(["git", "-C", m.REPO, "show", f"{m.QUELLE_STAND}:game/daten/materialbibliothek.json"], check=True, capture_output=True).stdout)
    rf2, rn2, mf2, mn2 = rf.copy(), rn.copy(), mf.copy(), mn.copy()
    # Relief
    for i, name in enumerate(RELIEF):
        if nur and name not in nur:
            continue
        f, n = schicht_rechnen("relief", name, i, (rf, rn, 1), cache, tmp, vorschau)
        a, b = schicht_slice(i, 1)
        rf2[a, b], rn2[a, b] = f, n
        e = next(s for s in daten["relief"]["schichten"] if s["name"] == name)
        e["mittel"], e["ao_mittel"] = relief_mittel(f, n, e["staerke"])
        e["tiefe"] = round(e["tiefe"] * RELIEF_TIEFE, 4)
    # Modelle
    for i, name in enumerate(MODELLE):
        if (nur and name not in nur) or name in RELIEF:
            continue    # Plaetze, die das Relief ersetzt, laden nie (Shader nimmt das Relief); sie bleiben unberuehrt
        f, n = schicht_rechnen("modelle", name, i, (mf, mn, 2), cache, tmp, vorschau)
        a, b = schicht_slice(i, 2)
        mf2[a, b], mn2[a, b] = f, n
    if "ohne-schreiben" in opt:
        return
    os.makedirs(ziel, exist_ok=True)
    speichern(os.path.join(ziel, "relief_farbe_hoehe.webp"), rf2, False, True)
    speichern(os.path.join(ziel, "relief_normal_rauheit_ao.webp"), rn2, False, True)
    speichern(os.path.join(ziel, "modelle_farbe_hoehe.webp"), mf2, False, True)
    speichern(os.path.join(ziel, "modelle_normal_rauheit.webp"), mn2, True, False)
    # mittlere Farbe der Modell-Schichten aus der geschriebenen Datei nachmessen
    mess = np.asarray(Image.open(os.path.join(ziel, "modelle_farbe_hoehe.webp")).convert("RGBA"))
    for i, name in enumerate(MODELLE):
        e = next((s for s in daten["schichten"] if s["name"] == name), None)
        if e is not None and (not nur or name in nur) and name not in RELIEF:
            a, b = schicht_slice(i, 2)
            e["mittel"] = [round(float(c), 5) for c in lin(mess[a, b][..., :3]).reshape(-1, 3).mean(0)]
    open(daten_pfad, "w", encoding="utf-8", newline="\n").write(json_text(daten) + "\n")
    print("materialbibliothek.json: mittel/ao_mittel/tiefe neu", flush=True)


if __name__ == "__main__":
    main()
