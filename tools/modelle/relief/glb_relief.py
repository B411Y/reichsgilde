"""Relief-Richtung: Tangenten und Normalkarten einer GLB lesen und messen (Regel in docs/architektur/darstellung.md).

Regel im Spiel (glTF und Godot): Die Bitangente cross(N, T) * w zeigt im Bild nach oben, also gegen wachsendes V, auch bei gespiegelter UV;
Gruen in der Normalkarte bedeutet „nach oben“. Stimmt eines davon nicht, erscheinen Erhebungen in einer Richtung als Mulden.
Gebraucht werden numpy und Pillow; tests/Reichsgilde.Core.Tests/Reliefrichtung.cs rechnet dasselbe ohne Python.
"""
import io
import json
import re
import struct
from pathlib import Path

import numpy as np
from PIL import Image

TYP = {5120: "i1", 5121: "u1", 5122: "<i2", 5123: "<u2", 5125: "<u4", 5126: "<f4"}
BREITE = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}
FALSCH_AB = 0.05     # Anteil der Flaeche mit Bitangente nach unten, ab dem ein Netz als falsch gilt (Elben- und Orkkoepfe: bis 0.033 an Saeumen, nicht zu sehen)
GRUEN_AB = -0.15     # Wirbelprobe darunter: Gruen zeigt nach unten (DirectX)


class Glb:
    def __init__(self, pfad, daten=None):
        self.pfad = Path(pfad)
        d = daten if daten is not None else self.pfad.read_bytes()
        n = struct.unpack_from("<I", d, 12)[0]
        self.kopf_ende = 20 + n
        self.j = json.loads(d[20:20 + n])
        self.daten_ab = 28 + n
        self.bin = d[self.daten_ab:]

    def lage(self, nr):
        """Beginn, Schrittweite, Datentyp, Breite und Anzahl eines Zugriffs, gezaehlt im Datenteil."""
        a = self.j["accessors"][nr]
        if "sparse" in a or "bufferView" not in a:
            raise ValueError(f"{self.pfad.name}: Zugriff {nr} ist nicht voll ausgeschrieben")
        s = self.j["bufferViews"][a["bufferView"]]
        t, k = np.dtype(TYP[a["componentType"]]), BREITE[a["type"]]
        return s.get("byteOffset", 0) + a.get("byteOffset", 0), s.get("byteStride") or t.itemsize * k, t, k, a["count"]

    def zugriff(self, nr):
        ab, schritt, t, k, n = self.lage(nr)
        r = np.ndarray((n, k), t, self.bin, ab, (schritt, t.itemsize)).copy()
        return np.maximum(r / np.iinfo(t).max, -1.0) if self.j["accessors"][nr].get("normalized") else r

    def bildnummer(self, textur):
        t = self.j["textures"][textur]
        for e in t.get("extensions", {}).values():
            if "source" in e:
                return e["source"]
        return t["source"]

    def bild(self, nr):
        """Bytes des Bildes und der Pfad der Datei, wenn es daneben liegt."""
        b = self.j["images"][nr]
        if "bufferView" in b:
            s = self.j["bufferViews"][b["bufferView"]]
            return self.bin[s.get("byteOffset", 0):][:s["byteLength"]], None
        p = self.pfad.parent / b["uri"]
        return p.read_bytes(), p

    def flaechen(self):
        """Alle Dreiecksflaechen mit Normalkarte: (Netznummer, Netzname, Teil, Flaeche, Material)."""
        for mi, m in enumerate(self.j.get("meshes", [])):
            for pi, q in enumerate(m["primitives"]):
                s = self.j["materials"][q["material"]] if "material" in q else {}
                if q.get("mode", 4) == 4 and "normalTexture" in s:
                    yield mi, m.get("name", ""), pi, q, s


def bitangente_falsch(ort, normale, tangente, uv, ecken):
    """Anteil der Flaeche (0 bis 1), auf dem cross(N, T) * w im Bild nach unten zeigt."""
    i = np.asarray(ecken).reshape(-1, 3)
    p, u = ort[i].astype("f8"), uv[i].astype("f8")
    e1, e2, d1, d2 = p[:, 1] - p[:, 0], p[:, 2] - p[:, 0], u[:, 1] - u[:, 0], u[:, 2] - u[:, 0]
    det = d1[:, 0] * d2[:, 1] - d1[:, 1] * d2[:, 0]
    groesse = np.linalg.norm(np.cross(e1, e2), axis=1) / 2
    gut = (np.abs(det) > 1e-12) & (groesse > 1e-12)
    if not gut.any():
        return 0.0
    abwaerts = (e2 * d1[:, :1] - e1 * d2[:, :1]) * np.sign(det)[:, None]      # Richtung wachsendes V
    t = tangente[i].astype("f8")
    b = np.cross(normale[i].astype("f8"), t[..., :3]) * t[..., 3:4]
    falsch = (np.einsum("ijk,ik->ij", b, abwaerts) > 0).mean(1)
    return float((groesse * gut * falsch).sum() / (groesse * gut).sum())


def gruen_wert(bild):
    """Wirbelprobe: Ein echtes Relief ist wirbelfrei, d(nx)/d(oben) gleicht d(ny)/d(rechts). Mittel der Korrelation in 1, 2 und 4 Pixel grossen
    Bloecken: ueber 0 = Gruen nach oben (richtig), deutlich unter 0 = Gruen nach unten. Um 0 ist die Karte zu flach oder zu zerstueckelt."""
    a = np.asarray(Image.open(io.BytesIO(bild)).convert("RGB"), "f4") / 127.5 - 1
    z = np.sqrt(np.clip(1 - a[..., 0] ** 2 - a[..., 1] ** 2, 0.04, 1))
    werte = []
    for s in (1, 2, 4):
        h, b = a.shape[0] // s * s, a.shape[1] // s * s
        x, y = ((a[:h, :b, k] / z[:h, :b]).reshape(h // s, s, b // s, s).mean((1, 3)) for k in (0, 1))
        dx, dy = x[:-2, 1:-1] - x[2:, 1:-1], y[1:-1, 2:] - y[1:-1, :-2]
        g = np.minimum(np.abs(dx), np.abs(dy)) < 0.8
        werte.append(float((dx[g] * dy[g]).sum() / max(np.sqrt((dx[g] ** 2).sum() * (dy[g] ** 2).sum()), 1e-9)))
    return sum(werte) / 3


def import_dreht_gruen(bilddatei):
    """Ob Godot den Gruenkanal beim Import dieser eigenstaendigen Bilddatei umkehrt (bei Bildern in einer GLB gibt es den Schalter nicht)."""
    p = Path(str(bilddatei) + ".import")
    return p.exists() and re.search(r"^process/normal_map_invert_y=true\s*$", p.read_text(encoding="utf-8"), re.M) is not None
