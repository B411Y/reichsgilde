"""malerisch.py: macht Boden-Texturen zu weich gemalten Flaechen (malerischer Realismus, Palette C "Spaetmittelalter erdig").

Rezept (vom Nutzer abgenommen, 30.11.2026):
  weiche Stoffe (Wiese, Erde, Sand, Laub, Schlamm, Moos, Lehm, Mist):  V3 = Blender-Kuwahara anisotrop + SLIC-Flecken + Pinselstrich
  harte Stoffe  (Fels, Kies, Pflaster):                                V1 = nur Blender-Kuwahara anisotrop
  dazu weiches, eingemaltes Licht aus der Hoehe (ohne Richtung, hoechstens ca. 25 %), Abbilden auf die Palette C (OKLab),
  Normale auf 50 %, Rauheit mindestens 0,8, alles kachelbar (Umschlag/FFT) und reproduzierbar (feste Startwerte).

Aufruf (System-Python 3 mit numpy, scipy, scikit-image, Pillow; Blender 5.2 nur fuer den Kuwahara-Schritt):
    python3 tools/modelle/malerisch/malerisch.py boden [--ziel=game/assets/texturen/boden] [--quelle=<git-Stand|Ordner>]
                                                       [--stoffe=wiese,erde,...] [--vorschau=<Ordner>] [--nurvorschau=1]
    python3 tools/modelle/malerisch/malerisch.py fels  [--ziel=game/assets/texturen]   (nur Normalen abschwaechen: Felsen, Felswand, Fels-Struktur)

Die Quelle der Boden-Schichten ist der Stand VOR der Umstellung (Git-Stand QUELLE_STAND, Eigenbau aus
tools/oberflaeche/bodentexturen_blender.py): Das Skript liest sie mit `git show`, so bleibt der Lauf auch nach dem Ueberschreiben
der Ziel-Dateien wiederholbar. Gleiche Quelle + gleiche Blender-Version = gleiche Ausgabe (Startwerte fest, kein Zufall aus der Uhr).
Kein Bild-KI-Modell, kein G'MIC.
"""
import io
import json
import os
import subprocess
import sys
import tempfile
import time

import numpy as np
from PIL import Image
from scipy.ndimage import map_coordinates
from skimage.segmentation import slic

HIER = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HIER, "..", "..", ".."))
BLENDER = os.environ.get("BLENDER", os.path.expanduser("~/werkzeuge/blender/blender-5.2.2-linux-x64/blender"))
# auf dem NAS: nur Kerne 0-3, nice 19 (Projektregel); mit MALERISCH_OHNE_VORSATZ=1 abschaltbar
VORSATZ = [] if os.environ.get("MALERISCH_OHNE_VORSATZ") else ["nice", "-n", "19", "taskset", "-c", "0-3"]

QUELLE_STAND = "40944242"   # main vor der Umstellung (Merge #575): letzter Stand der alten Boden-Texturen
N = 2048                    # Arbeitsaufloesung (Ausgabe wird auf die Quellgroesse zurueckgerechnet)
PAD = 192                   # Umschlag rund ums Bild fuer den Blender-Filter (kachelbar)
KUWAHARA = "10 4 0.5 1"     # Size, Uniformity, Sharpness, Eccentricity (bei 2048 px)
SLIC_SEGMENTE = 2600
PINSEL = 0.06               # Staerke des Pinselstrichs (0,12 sah wie ein Fingerabdruck aus)
NORMALE_FAKTOR = 0.5        # Normale auf 50 % (Vorgabe 40-60 %)
RAUHEIT_MIN = 0.8

BODEN_NAMEN = "wiese erde fels kies waldboden sand schlamm moos lehm pflaster mist".split()   # Reihenfolge der Schichten (Bodentextur im Kern)

# je Stoff: Kuwahara-Rezept (v1 hart / v3 weich), Fleckenstaerke, Hoehe->Licht, Rest der Fotofarbe, Pinselachse, Kontrastspanne (OKLab-L)
STOFF = {
    "wiese":     dict(art="v3", fleck=0.012, licht=0.10, rest=0.35, achse=None, spanne=0.45),
    "erde":      dict(art="v3", fleck=0.012, licht=0.12, rest=0.35, achse=None, spanne=0.40),
    "fels":      dict(art="v1", fleck=0.015, licht=0.15, rest=0.30, achse=None, spanne=0.14),
    "kies":      dict(art="v1", fleck=0.015, licht=0.15, rest=0.30, achse=None, spanne=0.14),
    "waldboden": dict(art="v3", fleck=0.030, licht=0.12, rest=0.35, achse=None, spanne=0.24),
    "sand":      dict(art="v3", fleck=0.012, licht=0.12, rest=0.30, achse=None, spanne=0.35),
    "schlamm":   dict(art="v3", fleck=0.015, licht=0.12, rest=0.35, achse=None, spanne=0.25),
    "moos":      dict(art="v3", fleck=0.012, licht=0.10, rest=0.35, achse=None, spanne=0.35),
    "lehm":      dict(art="v3", fleck=0.012, licht=0.12, rest=0.35, achse=None, spanne=0.40),
    "pflaster":  dict(art="v1", fleck=0.015, licht=0.15, rest=0.30, achse=None, spanne=0.16),
    "mist":      dict(art="v3", fleck=0.012, licht=0.12, rest=0.35, achse=None, spanne=0.30),
}


# ---------------------------------------------------------------- Farbraum
def srgb_lin(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def lin_srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)


_M1 = np.array([[0.4122214708, 0.5363325363, 0.0514459929], [0.2119034982, 0.6806995451, 0.1073969566], [0.0883024619, 0.2817188376, 0.6299787005]])
_M2 = np.array([[0.2104542553, 0.7936177850, -0.0040720468], [1.9779984951, -2.4285922050, 0.4505937099], [0.0259040371, 0.7827717662, -0.8086757660]])


def rgb_oklab(rgb):
    return np.cbrt(srgb_lin(rgb) @ _M1.T) @ _M2.T


def oklab_rgb(lab):
    return lin_srgb(((lab @ np.linalg.inv(_M2).T) ** 3) @ np.linalg.inv(_M1).T)


def palette_laden():
    """Palette C aus paletten.json: (Tonname -> OKLab, Rampen je Stoff)."""
    with open(os.path.join(HIER, "paletten.json"), encoding="utf-8") as f:
        p = json.load(f)
    return {k: np.array(v, np.float64) for k, v in p["oklab"].items()}, p["rampen"]


# ---------------------------------------------------------------- Bausteine (alle kachelbar)
def gauss(a, sigma):
    """Gauss-Weichzeichner ueber FFT (periodisch). sigma in px."""
    fy = np.fft.fftfreq(a.shape[0])[:, None]
    fx = np.fft.rfftfreq(a.shape[1])[None, :]
    k = np.exp(-2 * np.pi ** 2 * (sigma ** 2) * (fy ** 2 + fx ** 2))
    if a.ndim == 2:
        return np.fft.irfft2(np.fft.rfft2(a) * k, s=a.shape).astype(np.float32)
    return np.stack([gauss(a[..., c], sigma) for c in range(a.shape[2])], -1)


def bandrauschen(rng, lam_min, lam_max, achse=None):
    """Kachelbares Rauschen (Std 1), Wellenlaengen lam_min..lam_max in px; achse 'y' streckt es entlang y (Pinselzug)."""
    w = np.fft.rfft2(rng.standard_normal((N, N)))
    fy = np.fft.fftfreq(N)[:, None]
    fx = np.fft.rfftfreq(N)[None, :]
    st = 4.0
    f = np.sqrt((fy * (st if achse == "y" else 1)) ** 2 + (fx * (st if achse == "x" else 1)) ** 2) + 1e-9
    band = np.exp(-(f * lam_min) ** 2) * (1 - np.exp(-(f * lam_max) ** 2))
    n = np.fft.irfft2(w * band, s=(N, N))
    return (n / (n.std() + 1e-9)).astype(np.float32)


def hohlraum(hoehe):
    """Weiches, richtungsloses Licht aus der Hoehe (0..1): negativ = Hohlraum/Fuge, positiv = Kante/Woelbung."""
    h = hoehe.astype(np.float32)
    k = 0
    for s in (3, 8, 20):
        k = k + (h - gauss(h, s)) / s ** 0.35
    k = k / (np.abs(k).std() * 3 + 1e-9)
    return np.clip(k, -1, 1)


def verlauf(t, stops):
    """t 0..1 -> OKLab entlang der Stops (gleich verteilt)."""
    x = np.clip(t, 0, 1) * (len(stops) - 1)
    i = np.minimum(x.astype(int), len(stops) - 2)
    f = (x - i)[..., None]
    s = np.stack(stops)
    return s[i] * (1 - f) + s[i + 1] * f


def pad(a):
    return np.pad(a, ((PAD, PAD), (PAD, PAD), (0, 0)), mode="wrap")


def crop(a):
    return a[PAD:-PAD, PAD:-PAD]


def png(a, pfad):
    Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).save(pfad)


def kuwahara_blender(farbe, tmp, name):
    """V1: anisotroper Kuwahara im Blender-Compositor (CPU). Umschlag rundum, danach abgeschnitten -> kachelbar."""
    ein, aus = os.path.join(tmp, f"{name}_ein.png"), os.path.join(tmp, f"{name}_aus.png")
    png(pad(farbe), ein)
    env = dict(os.environ)
    xvfb = os.path.expanduser("~/werkzeuge/xvfb/root/usr/lib/x86_64-linux-gnu")   # libX11 fuer Blender ohne Anzeige
    if os.path.isdir(xvfb):
        env["LD_LIBRARY_PATH"] = xvfb + ":" + env.get("LD_LIBRARY_PATH", "")
    subprocess.run(VORSATZ + [BLENDER, "-b", "--factory-startup", "-P", os.path.join(HIER, "kuwahara_blender.py"), "--", ein, aus] + KUWAHARA.split(),
                   env=env, check=True, capture_output=True, timeout=1200)
    return crop(np.asarray(Image.open(aus).convert("RGB")).astype(np.float32) / 255)


def flecken_aus(glatt_rgb):
    """SLIC-Flecken auf dem Kuwahara-Ergebnis: je Segment der OKLab-Mittelwert (Umschlag -> kachelbar)."""
    lab = rgb_oklab(glatt_rgb).astype(np.float32)
    pl = np.pad(lab, ((PAD, PAD), (PAD, PAD), (0, 0)), mode="wrap")
    seg = slic(pl, n_segments=int(SLIC_SEGMENTE * (N + 2 * PAD) ** 2 / N ** 2), compactness=0.08, sigma=1.0,
               start_label=0, channel_axis=-1, convert2lab=False)
    out = np.zeros_like(pl)
    n = np.bincount(seg.ravel())
    for c in range(3):
        out[..., c] = (np.bincount(seg.ravel(), pl[..., c].ravel()) / np.maximum(n, 1))[seg]
    return crop(out)


def pinsel_textur(L, rng, laenge=14, schritt=2.0):
    """Linienintegral-Faltung von Rauschen entlang der Strukturrichtung (Strukturtensor, periodisch). Ergebnis ca. Std 1."""
    g = gauss(L, 2.0)
    gx = np.roll(g, -1, 1) - np.roll(g, 1, 1)
    gy = np.roll(g, -1, 0) - np.roll(g, 1, 0)
    jxx, jyy, jxy = gauss(gx * gx, 8), gauss(gy * gy, 8), gauss(gx * gy, 8)
    th = 0.5 * np.arctan2(2 * jxy, jxx - jyy) + np.pi / 2   # Richtung entlang der Kanten
    dx, dy = np.cos(th) * schritt, np.sin(th) * schritt
    r = gauss(rng.standard_normal((N, N)).astype(np.float32), 0.8)
    yy, xx = np.mgrid[0:N, 0:N].astype(np.float32)
    acc = np.zeros((N, N), np.float32)
    for k in range(-laenge, laenge + 1):
        acc += map_coordinates(r, [yy + k * dy, xx + k * dx], order=1, mode="grid-wrap")
    acc /= np.sqrt(2 * laenge + 1)
    return ((acc - acc.mean()) / acc.std()).astype(np.float32)


def abbilden(glatt_rgb, farbe, hoehe, stoff, ton, rampen, saat, flecken=None, pinsel=0.0):
    """Kuwahara-Ergebnis (+ optional SLIC-Flecken und Pinselstrich) -> Palette C, mit eingemaltem Licht aus der Hoehe."""
    p = STOFF[stoff]
    stops = [ton[n] for n in rampen[stoff]]
    rng = np.random.default_rng(saat)
    lab = rgb_oklab(farbe).astype(np.float32)
    glatt = flecken if flecken is not None else rgb_oklab(glatt_rgb).astype(np.float32)
    glatt = gauss(glatt, 1.2)
    detail = 0.06 if flecken is not None else 0.18       # bei Flecken kommt nur wenig Foto-Detail zurueck
    lab1 = glatt + detail * (lab - gauss(lab, 2.5)) * np.array([1, .3, .3], np.float32)
    L = lab1[..., 0] + bandrauschen(rng, N / 8, N / 3) * p["fleck"] + 0.5 * bandrauschen(rng, 40, 120, p["achse"]) * p["fleck"] * 0.5
    if pinsel:
        L = L + pinsel_textur(L, rng) * pinsel * p["spanne"]
    lk = hohlraum(hoehe)
    licht = np.where(lk < 0, lk * p["licht"], lk * p["licht"] * 0.35)
    t = np.clip(0.5 + (L - np.median(L)) / (2 * p["spanne"]), 0, 1)
    t = np.clip(t * (1 + licht) + licht * 0.25, 0, 1)
    ziel = verlauf(t, stops)
    ab = lab1[..., 1:] - lab1[..., 1:].mean((0, 1))
    ziel[..., 1:] += p["rest"] * ab
    return oklab_rgb(ziel.astype(np.float32)).astype(np.float32)


def malerisch(farbe, hoehe, stoff, ton, rampen, saat, tmp):
    """farbe: float RGB 0..1 (N,N,3), hoehe: float 0..1 (N,N) -> Albedo RGB 0..1 (N,N,3)."""
    f1 = kuwahara_blender(farbe, tmp, stoff)
    if STOFF[stoff]["art"] == "v1":
        return abbilden(f1, farbe, hoehe, stoff, ton, rampen, saat)
    return abbilden(f1, farbe, hoehe, stoff, ton, rampen, saat, flecken=flecken_aus(f1), pinsel=PINSEL)


def normale_zaehmen(nr, faktor=NORMALE_FAKTOR):
    """nr: uint8 (H,W,3) mit R/G = Normale (OpenGL), B = Rauheit -> uint8 (H,W,3), gleiche Belegung, Normale weicher und auf `faktor`, Rauheit >= 0,8."""
    xy = nr[..., :2].astype(np.float32) / 127.5 - 1
    xy = gauss(xy, 1.0) * faktor
    rau = np.maximum(nr[..., 2] / 255.0, RAUHEIT_MIN)
    return (np.dstack([xy * 0.5 + 0.5, rau]) * 255 + 0.5).astype(np.uint8)


def naht(a):
    """Randunterschied / Unterschied innerer Nachbarn (1,0 = unauffaellig); fuer die Pruefung, nicht fuers Auge."""
    a = a.astype(np.float32)
    r = (np.abs(a[:, 0] - a[:, -1]).mean() + np.abs(a[0] - a[-1]).mean()) / 2
    m = a.shape[0] // 2
    i = (np.abs(a[:, m] - a[:, m + 1]).mean() + np.abs(a[m] - a[m + 1]).mean()) / 2
    return float(r / max(i, 1e-6))


# ---------------------------------------------------------------- Quellen und Ausgabe
def quelle_lesen(rel, quelle):
    """Bild aus einem Ordner oder, ohne Angabe, aus dem Git-Stand QUELLE_STAND (relativer Pfad ab game/assets/texturen)."""
    if quelle and os.path.isdir(quelle):
        return Image.open(os.path.join(quelle, rel)).copy()
    stand = quelle or QUELLE_STAND
    daten = subprocess.run(["git", "-C", REPO, "show", f"{stand}:game/assets/texturen/{rel}"], check=True, capture_output=True).stdout
    return Image.open(io.BytesIO(daten)).copy()


def zeit(t):
    return f"{time.time() - t:.0f}s"


def boden(opt):
    ziel = opt.get("ziel", os.path.join(REPO, "game/assets/texturen/boden"))
    stoffe = opt.get("stoffe", ",".join(BODEN_NAMEN)).split(",")
    vorschau = opt.get("vorschau")
    ton, rampen = palette_laden()
    farbe_q = np.asarray(quelle_lesen("boden/boden_farbe_hoehe.webp", opt.get("quelle")).convert("RGBA"))
    nr_q = np.asarray(quelle_lesen("boden/boden_normal_rauheit.webp", opt.get("quelle")).convert("RGB"))
    s = farbe_q.shape[1]
    farbe_neu, nr_neu = farbe_q.copy(), nr_q.copy()
    tmp = tempfile.mkdtemp(prefix="malerisch_")
    for name in stoffe:
        i = BODEN_NAMEN.index(name)
        t = time.time()
        sl = slice(i * s, (i + 1) * s)
        rgb = np.asarray(Image.fromarray(farbe_q[sl, :, :3]).resize((N, N), Image.LANCZOS)).astype(np.float32) / 255
        h = np.asarray(Image.fromarray(farbe_q[sl, :, 3]).resize((N, N), Image.BICUBIC)).astype(np.float32) / 255
        alb = malerisch(rgb, h, name, ton, rampen, 7 + i, tmp)
        klein = np.asarray(Image.fromarray((np.clip(alb, 0, 1) * 255 + .5).astype(np.uint8)).resize((s, s), Image.LANCZOS))
        farbe_neu[sl, :, :3] = klein
        farbe_neu[sl, :, 3] = (np.clip(gauss(farbe_q[sl, :, 3].astype(np.float32) / 255, 1.0), 0, 1) * 255 + .5).astype(np.uint8)   # Hoehe leicht weich
        nr_neu[sl] = normale_zaehmen(nr_q[sl])
        print(f"{name}: fertig in {zeit(t)}, Naht {naht(klein):.2f}", flush=True)
        if vorschau:
            os.makedirs(vorschau, exist_ok=True)
            Image.fromarray(klein).save(os.path.join(vorschau, f"{name}_nachher.png"))
    if opt.get("nurvorschau"):
        return
    os.makedirs(ziel, exist_ok=True)
    Image.fromarray(farbe_neu, "RGBA").save(os.path.join(ziel, "boden_farbe_hoehe.webp"), quality=95, method=4)
    Image.fromarray(nr_neu, "RGB").save(os.path.join(ziel, "boden_normal_rauheit.webp"), lossless=True, method=4)
    print("geschrieben:", ziel, flush=True)


def fels(opt):
    """Felsen, Felswand, Fels-Struktur: nur die Normalen auf 50 % und Rauheit/Flecken unberuehrt (Farbe kommt aus dem Shader)."""
    ziel = opt.get("ziel", os.path.join(REPO, "game/assets/texturen"))
    for rel, kw in (("felsen/felsen_normal.webp", dict(lossless=True, method=4)), ("felswand/felswand_normal.webp", dict(lossless=True, method=4))):
        a = np.asarray(quelle_lesen(rel, opt.get("quelle")).convert("RGB")).astype(np.float32)
        xy = (a[..., :2] / 127.5 - 1) * NORMALE_FAKTOR
        z = np.sqrt(np.clip(1 - (xy ** 2).sum(-1), 0, 1))
        out = np.dstack([xy * 0.5 + 0.5, z * 0.5 + 0.5]) * 255 + 0.5
        Image.fromarray(out.astype(np.uint8), "RGB").save(os.path.join(ziel, rel), **kw)
        print(rel, "fertig", flush=True)


if __name__ == "__main__":
    opt = dict(a[2:].split("=", 1) for a in sys.argv[1:] if a.startswith("--") and "=" in a)
    befehl = next((a for a in sys.argv[1:] if not a.startswith("--")), "boden")
    {"boden": boden, "fels": fels}[befehl](opt)
