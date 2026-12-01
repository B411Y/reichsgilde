#!/usr/bin/env python3
"""rest.py: Brücke und Kleinteile im malerischen Realismus (Palette C), Schritt 5 und letzter der Umstellung (30.11.2026).

Nur was das Spiel zur Laufzeit wirklich lädt (geprüft, nicht nach der Inventur):
    bruecke   texturen/bruecke/bruecke_ebenen_{albedo,normal,orm}.png   (Klappbrücke Köln, building_trim; 1 Ebene 2048², Bänder wie
                                                                        tools/modelle/klappbruecke_trim.py BRUECKE_BAENDER)
    sockel    texturen/sockel/sockel_bruchstein.png                     (Sockel unter Gebäuden, 512², kachelbar; V1 Bruchstein)
    stoff     texturen/stoff/stoff_{albedo_grau,normal,rauheit}.png     (Wandbehang im Steinhaus, 512², grau; V3 Tuch, Helligkeit bleibt)
    eis       texturen/eis/eis_relief_normal.jpg                        (Normale der Eisschollen auf 50 %)
    strukturen  texturen/strukturen.png                                 (11 Schichten, Niedrig-Stufe der Modelle und Rückfall; Helligkeit,
                                                                         Farbton, Neigung weicher, Neigung auf 50 %)
    fels      texturen/fels/fels_struktur.png                           (Normale auf 50 %, Höhe und Flecken weich; Farbe kommt aus dem Shader)

NICHT angefasst (Gründe im Entscheidungsblock von docs/bereiche/modelle.md): Feuer (flamme_*.png sind Flipbook-Effekte, rauschen.png reines
Rauschen), Quaternius-Bilder in den GLB (schon handgemalt-stilisiert, JPEG im GLB), Bodenflecke und neubau/bodenfleck.png (schon vereinfacht
und gedämpft), pferd_abzeichen (Masken), UI-Gegenstände in modelle/oberflaeche (UI-Neudesign), AO-Atlanten und alte Einzelblätter.

Quelle ist der Git-Stand QUELLE (vor der Umstellung); der Lauf ist wiederholbar (feste Startwerte).

    <Python 3.13 von Blender mit numpy, scipy, scikit-image, Pillow> tools/modelle/malerisch/rest.py bruecke|sockel|stoff|eis|strukturen|fels|alle
                                                                      [--ziel=<Ordner ab texturen>] [--vorschau=<Ordner>] [--nurvorschau=1]
"""
import ast
import io
import os
import subprocess
import sys
import tempfile

import numpy as np
from PIL import Image

import malerisch as m
import bibliothek as b
import neubau as nb

QUELLE = "411cdbcf"          # Stand vor der Umstellung (wie in neubau.py und wasser_himmel.py)
TEX = os.path.join(m.REPO, "game", "assets", "texturen")
m.QUELLE_STAND = QUELLE

# Band der Brücke -> Stoff der Bibliothek (Band "kleinteile"/Lücken bleiben unverändert)
BRUECKE_STOFF = {
    "quader_a": "quader", "quader_b": "quader", "quader_nass": "quader", "werkstein": "quader",
    "bohlen": "planken", "balken": "fachwerkholz",
    "eisen_rost": "eisen", "eisen_fein": "eisen", "eisen_beschlag": "eisen", "dach": "schiefer",
}


def quelle(rel):
    return m.quelle_lesen(rel, QUELLE)


def speichern(img, rel, ziel, **kw):
    pfad = os.path.join(ziel, rel)
    os.makedirs(os.path.dirname(pfad), exist_ok=True)
    img.save(pfad, **kw)
    print(f"{rel}: {os.path.getsize(pfad) / 1e6:.2f} MB", flush=True)


def baender_bruecke():
    with open(os.path.join(m.REPO, "tools", "modelle", "klappbruecke_trim.py"), encoding="utf-8") as f:
        for k in ast.parse(f.read()).body:
            if isinstance(k, ast.Assign) and any(getattr(z, "id", None) == "BRUECKE_BAENDER" for z in k.targets):
                return ast.literal_eval(k.value)
    raise SystemExit("BRUECKE_BAENDER nicht gefunden")


def bruecke(opt):
    tmp = tempfile.mkdtemp(prefix="rest_")
    alb, nor, orm = (np.asarray(quelle(f"bruecke/bruecke_ebenen_{k}.png")) for k in ("albedo", "normal", "orm"))
    ao = orm[..., 0].astype(np.float32) / 255
    a = nb.albedo_blatt(alb, ao, baender_bruecke(), lambda n: BRUECKE_STOFF.get(n), 311, tmp)
    n, o = nb.normale_blatt(nor), nb.orm_blatt(orm)
    print(f"Brücke: Naht {m.naht(a[..., :3]):.2f}", flush=True)
    if opt.get("vorschau"):
        os.makedirs(opt["vorschau"], exist_ok=True)
        Image.fromarray(np.hstack([alb[..., :3], a[..., :3]])).resize((1536, 768), Image.LANCZOS).save(
            os.path.join(opt["vorschau"], "bruecke.jpg"), quality=90)
    if not opt.get("nurvorschau"):
        for k, arr in (("albedo", a), ("normal", n), ("orm", o)):
            speichern(Image.fromarray(arr), f"bruecke/bruecke_ebenen_{k}.png", opt["ziel"], optimize=False, compress_level=6)


def kachel_malen(rgb, stoff, saat, tmp):
    """Kachel (S,S,3) float 0..1 -> gemalt (Boden-Zweig: Umschlag rundum, kachelbar). Höhe = Helligkeit."""
    s = rgb.shape[0]
    gross = np.asarray(Image.fromarray((rgb * 255 + .5).astype(np.uint8)).resize((m.N, m.N), Image.LANCZOS)).astype(np.float32) / 255
    hoehe = gross.mean(-1)
    ton, rampen = m.palette_laden()
    rampen = dict(rampen)
    rampen["b_" + stoff] = b.STOFFE[stoff][1]
    alb = m.malerisch(gross, hoehe, "b_" + stoff, ton, rampen, saat, tmp)
    return np.asarray(Image.fromarray((np.clip(alb, 0, 1) * 255 + .5).astype(np.uint8)).resize((s, s), Image.LANCZOS)).astype(np.float32) / 255


def sockel(opt):
    tmp = tempfile.mkdtemp(prefix="rest_")
    q = quelle("sockel/sockel_bruchstein.png").convert("RGB")
    rgb = np.asarray(q).astype(np.float32) / 255
    neu = kachel_malen(rgb, "bruchstein", 321, tmp)
    # mittlere Helligkeit wie vorher (das Material hat schon 25 % Abdunklung, Nutzer 24.11.)
    neu = np.clip(neu * (rgb.mean() / neu.mean()), 0, 1)
    print(f"Sockel: Naht {m.naht(neu):.2f}", flush=True)
    if not opt.get("nurvorschau"):
        speichern(Image.fromarray((neu * 255 + .5).astype(np.uint8)), "sockel/sockel_bruchstein.png", opt["ziel"])
    return rgb, neu


def stoff(opt):
    """Wandbehang: das Gewebe soll Gewebe bleiben, darum nur sanft (Faser weicher, Schärfe der Fäden auf 40 %); V3 machte Tarnflecken daraus."""
    q = quelle("stoff/stoff_albedo_grau.png")
    g = np.asarray(q.convert("L")).astype(np.float32) / 255
    neu = np.clip(m.gauss(g, 1.3) * 0.6 + g * 0.4, 0, 1)
    neu = np.clip(neu * (g.mean() / neu.mean()), 0, 1)       # grau und gleich hell: die Farbe kommt aus dem Material
    print(f"Stoff: Naht {m.naht(neu):.2f}", flush=True)
    nm = np.asarray(quelle("stoff/stoff_normal.png").convert("RGB"))
    xy = m.gauss(nm[..., :2].astype(np.float32) / 127.5 - 1, 1.0) * m.NORMALE_FAKTOR
    nn = (np.dstack([xy * 0.5 + 0.5, np.sqrt(np.clip(1 - (xy ** 2).sum(-1), 0, 1)) * 0.5 + 0.5]) * 255 + .5).astype(np.uint8)
    ra = np.asarray(quelle("stoff/stoff_rauheit.png").convert("L"))
    ra = np.maximum(ra, int(m.RAUHEIT_MIN * 255)).astype(np.uint8)
    if not opt.get("nurvorschau"):
        speichern(Image.fromarray((neu * 255 + .5).astype(np.uint8), "L"), "stoff/stoff_albedo_grau.png", opt["ziel"])
        speichern(Image.fromarray(nn, "RGB"), "stoff/stoff_normal.png", opt["ziel"])
        speichern(Image.fromarray(ra, "L"), "stoff/stoff_rauheit.png", opt["ziel"])
    return g, neu


def eis(opt):
    nm = np.asarray(quelle("eis/eis_relief_normal.jpg").convert("RGB"))
    xy = m.gauss(nm[..., :2].astype(np.float32) / 127.5 - 1, 1.0) * m.NORMALE_FAKTOR
    out = (np.dstack([xy * 0.5 + 0.5, np.sqrt(np.clip(1 - (xy ** 2).sum(-1), 0, 1)) * 0.5 + 0.5]) * 255 + .5).astype(np.uint8)
    if not opt.get("nurvorschau"):
        speichern(Image.fromarray(out, "RGB"), "eis/eis_relief_normal.jpg", opt["ziel"], quality=95)


def weich_kanal(a, sigma):
    return m.gauss(a.astype(np.float32), sigma)


def strukturen(opt):
    """11 Schichten 512 x 512 untereinander; Kanäle um 128 = nichts: R Helligkeit, G Farbton, B und A Neigung (je Schicht kachelbar)."""
    q = np.asarray(quelle("strukturen.png").convert("RGBA")).astype(np.float32)
    n = q.shape[1]
    out = np.empty_like(q)
    for i in range(q.shape[0] // n):
        s = q[i * n:(i + 1) * n]
        w = (s - 128.0) / 127.0                 # -1 .. 1, wie der Shader liest
        w[..., 0] = weich_kanal(w[..., 0], 1.4) * 0.8     # Helligkeit: Stein-zu-Stein-Unterschied flächiger
        w[..., 1] = weich_kanal(w[..., 1], 1.4) * 0.8     # Farbton
        w[..., 2] = weich_kanal(w[..., 2], 1.0) * m.NORMALE_FAKTOR
        w[..., 3] = weich_kanal(w[..., 3], 1.0) * m.NORMALE_FAKTOR
        out[i * n:(i + 1) * n] = w * 127.0 + 128.0
    out = np.clip(out + 0.5, 0, 255).astype(np.uint8)
    if not opt.get("nurvorschau"):
        speichern(Image.fromarray(out, "RGBA"), "strukturen.png", opt["ziel"], optimize=False, compress_level=6)


def fels(opt):
    """R, G: Neigung (128 = flach) auf 50 %, B: Höhe leicht weich, A: Flecken weich (nur Maske für Moos und Flechten)."""
    q = np.asarray(quelle("fels/fels_struktur.png").convert("RGBA")).astype(np.float32)
    out = q.copy()
    xy = (q[..., :2] - 128.0) / 127.0
    out[..., :2] = m.gauss(xy, 1.0) * m.NORMALE_FAKTOR * 127.0 + 128.0
    out[..., 2] = weich_kanal(q[..., 2], 0.9)
    out[..., 3] = weich_kanal(q[..., 3], 1.5)
    out = np.clip(out + 0.5, 0, 255).astype(np.uint8)
    if not opt.get("nurvorschau"):
        speichern(Image.fromarray(out, "RGBA"), "fels/fels_struktur.png", opt["ziel"], optimize=False, compress_level=6)


ALLE = {"bruecke": bruecke, "sockel": sockel, "stoff": stoff, "eis": eis, "strukturen": strukturen, "fels": fels}

if __name__ == "__main__":
    opt = dict(a[2:].split("=", 1) if "=" in a else (a[2:], "1") for a in sys.argv[1:] if a.startswith("--"))
    opt.setdefault("ziel", TEX)
    namen = [a for a in sys.argv[1:] if not a.startswith("--")] or ["alle"]
    for n in (ALLE if "alle" in namen else namen):
        ALLE[n](opt)
