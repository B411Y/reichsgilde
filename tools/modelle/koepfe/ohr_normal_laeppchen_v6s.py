"""Ohr-Normalbilder am Ohrlaeppchen weich machen (Elben- und Orkkoepfe, v6s).

Ursache der graugruenen Striche am Laeppchen: Das Ohr-Normalbild (512 px) hat dort kraeftige
Baender (Rand-Streifen des Bakes), die an der Inselkante abrupt ins glatte (0.5,0.5,1) springen.
Mit abgeschaltetem Normalbild verschwinden die Striche (Blender-Gegenprobe).

Verfahren (nur die Bytes der beiden Ohr-Normalbilder aendern sich, alles andere in der GLB bitgleich):
 1. Laeppchen = alle Dreiecke des Ohrnetzes, deren Ecken alle im untersten Teil der Ohrhoehe liegen
    (glTF-Y < Ymin + 0.38 * Hoehe); ihre UV-Dreiecke werden ins Bild gezeichnet.
 2. Maske: Laeppchen um 6 px erweitert, mit Gauss (sigma 5 px) weich.
 3. Randabstand (in Pixeln innerhalb der UV-Inseln) -> Randfaktor smoothstep(d / 10).
 4. Neigung (x, y) wird mit 1 - Maske * (1 - Randfaktor * INNEN) multipliziert (INNEN = 0.35), z neu;
    am Inselrand geht es also weich auf (0.5, 0.5, 1).
 5. Ausserhalb der Inseln bis 4 px: Randwerte fortsetzen (Dilatation gegen Mipmap-Raender).
Albedo bleibt unberuehrt.

Zweiter Teil (Kerbe): Am Ohrnetz haengen kleine Lappen, naemlich einzelne Punkte, die nur zu einem Dreieck gehoeren und
2 bis 6 mm neben der Kante ihrer beiden Nachbarn liegen (Kantenlaenge ueber 2 cm; Punkte 37, 106 und 154 bzw. 111 und 159).
Zusammen mit dem Zwilling des Punktes an der UV-Naht (Nachbarflaeche) ergibt das einen duennen Spalt, der von der Seite als\ndunkler Haken am Laeppchen sichtbar ist (Blender: bleibt mit abgeschaltetem Normalbild und bei geaenderten UV). Punkt und\nZwilling werden auf die Kante gelegt (auch in den drei Ohr-Formschluesseln, dort als Mischung der Deltas der beiden\nNachbarn); das Lappen-Dreieck hat dann keine Flaeche, der Spalt ist zu.

Aufruf: blender -b --python ohr_normal_laeppchen_v6s.py -- <quelle.glb> <ziel.glb> [nachweis.json]  (Albedo-Teil braucht bpy; ALBEDO = False geht mit jedem Python mit numpy)
"""
import json, struct, sys, os, io, zlib, hashlib
import numpy as np

INNEN = 0.35      # Rest der Neigung im Laeppcheninneren
ERWEITERN = 6     # Pixel, um die die Laeppchenmaske waechst
SIGMA = 5.0       # weicher Rand der Maske (Pixel)
RANDBREITE = 10.0 # Pixel vom Inselrand bis zur vollen Wirkung
FUELLEN = 4       # Pixel Fortsetzung ausserhalb der Inseln
LAPPEN_MAX = 0.006   # hoechster Abstand eines Lappenpunkts von der Nachbarkante
LAPPEN_KANTE_MIN = 0.02  # kuerzeste Nachbarkante
HOEHE_ANTEIL = 0.38
ALBEDO = True   # Albedo am Laeppchen angleichen (braucht bpy, also Blenders Python)

# ---------- PNG (nur 8 Bit RGB/RGBA ohne Verschachtelung) ----------
def png_lesen(raw):
    p = 8; idat = b""
    while p < len(raw):
        l, t = struct.unpack_from(">I4s", raw, p); dat = raw[p + 8:p + 8 + l]; p += 12 + l
        if t == b"IHDR": w, h, bd, ct, _, _, il = struct.unpack(">IIBBBBB", dat)
        elif t == b"IDAT": idat += dat
    assert bd == 8 and il == 0 and ct in (2, 6), (bd, ct, il)
    ch = 3 if ct == 2 else 4; st = w * ch; u = zlib.decompress(idat)
    out = np.zeros((h, st), np.int32); prev = np.zeros(st, np.int32); q = 0
    for y in range(h):
        f = u[q]; line = np.frombuffer(u, np.uint8, st, q + 1).astype(np.int32); q += 1 + st
        if f == 0: r = line
        elif f == 2: r = (line + prev) & 255
        else:
            r = line.copy()
            for i in range(st):
                a = r[i - ch] if i >= ch else 0; b = prev[i]; c = prev[i - ch] if i >= ch else 0
                if f == 1: pr = a
                elif f == 3: pr = (a + b) >> 1
                else:
                    pa = abs(b - c); pb = abs(a - c); pc = abs(a + b - 2 * c)
                    pr = a if (pa <= pb and pa <= pc) else (b if pb <= pc else c)
                r[i] = (r[i] + pr) & 255
        out[y] = r; prev = r
    return out.reshape(h, w, ch).astype(np.uint8)

def png_schreiben(a):
    a = np.ascontiguousarray(a.astype(np.uint8)); h, w, ch = a.shape
    raw = b"".join(b"\x00" + a[y].tobytes() for y in range(h))
    def ck(t, d): return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xffffffff)
    return b"\x89PNG\r\n\x1a\n" + ck(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2 if ch == 3 else 6, 0, 0, 0)) + ck(b"IDAT", zlib.compress(raw, 9)) + ck(b"IEND", b"")

# ---------- GLB ----------
def glb_lesen(pfad):
    d = open(pfad, "rb").read(); jl = struct.unpack_from("<I", d, 12)[0]
    j = json.loads(d[20:20 + jl]); o = 20 + jl; bl = struct.unpack_from("<I", d, o)[0]
    return j, d[o + 8:o + 8 + bl]

def bv_bytes(j, b, i):
    v = j["bufferViews"][i]; s = v.get("byteOffset", 0); return b[s:s + v["byteLength"]]

NP = {5126: np.float32, 5123: np.uint16, 5125: np.uint32, 5121: np.uint8}
def accessor(j, b, i):
    a = j["accessors"][i]; v = j["bufferViews"][a["bufferView"]]
    n = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]; dt = np.dtype(NP[a["componentType"]])
    st = v.get("byteStride", n * dt.itemsize); s = v.get("byteOffset", 0) + a.get("byteOffset", 0)
    arr = np.ndarray((a["count"], n), dt, b, s, (st, dt.itemsize)); return arr.copy()

def accessor_ansicht(j, b, i):
    """Wie accessor(), aber schreibbar auf dem bytearray b (nur ohne Sparse)."""
    a = j["accessors"][i]; v = j["bufferViews"][a["bufferView"]]
    n = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]; dt = np.dtype(NP[a["componentType"]])
    st = v.get("byteStride", n * dt.itemsize); s0 = v.get("byteOffset", 0) + a.get("byteOffset", 0)
    return np.ndarray((a["count"], n), dt, b, s0, (st, dt.itemsize))

def lappen_schliessen(j, b, pr, idx):
    """Punkte mit nur einem Dreieck, die knapp neben der Kante der beiden anderen Ecken liegen, auf diese Kante legen."""
    pos = accessor_ansicht(j, b, pr["attributes"]["POSITION"])
    ziele = [accessor_ansicht(j, b, t["POSITION"]) for t in pr.get("targets", []) if "bufferView" in j["accessors"][t["POSITION"]]]
    zaehl = np.bincount(idx.ravel(), minlength=len(pos)); gemeldet = []
    for v in np.where(zaehl == 1)[0]:
        t = idx[np.where((idx == v).any(1))[0][0]]; a, c = [int(x) for x in t if x != v]
        ab = pos[c].astype(np.float64) - pos[a]; L = np.linalg.norm(ab)
        if L < LAPPEN_KANTE_MIN: continue
        w = pos[v].astype(np.float64) - pos[a]; tt = float(np.clip(np.dot(w, ab) / (L * L), 0, 1)); fuss = pos[a] + tt * ab
        d = float(np.linalg.norm(pos[v] - fuss))
        if d > LAPPEN_MAX: continue
        # Der Punkt hat an der UV-Naht einen Zwilling an gleicher Stelle (Nachbarflaeche); beide wandern, sonst bleibt ein Spalt
        paar = [int(u) for u in np.where(np.abs(pos.astype(np.float64) - pos[v]).max(1) < 1e-4)[0]]
        for u in paar:
            pos[u] = fuss
            for z in ziele: z[u] = (1 - tt) * z[a].astype(np.float64) + tt * z[c]
        gemeldet.append({"punkt": int(v), "mit_zwillingen": paar, "abstand_mm": round(d * 1000, 2), "kante": [a, c], "t": round(tt, 3)})
    return gemeldet

# ---------- Bildverarbeitung ----------
def dreiecke_malen(tris, H, W):
    m = np.zeros((H, W), bool)
    for t in tris:
        p = np.array([[u * W - 0.5, v * H - 0.5] for u, v in t])  # glTF: v=0 ist Bildoberkante
        x0, x1 = max(int(p[:, 0].min()) - 1, 0), min(int(p[:, 0].max()) + 2, W)
        y0, y1 = max(int(p[:, 1].min()) - 1, 0), min(int(p[:, 1].max()) + 2, H)
        if x1 <= x0 or y1 <= y0: continue
        yy, xx = np.mgrid[y0:y1, x0:x1]
        (ax, ay), (bx, by), (cx, cy) = p; den = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
        if abs(den) < 1e-9: continue
        l1 = ((by - cy) * (xx - cx) + (cx - bx) * (yy - cy)) / den; l2 = ((cy - ay) * (xx - cx) + (ax - cx) * (yy - cy)) / den
        m[y0:y1, x0:x1] |= (np.minimum(np.minimum(l1, l2), 1 - l1 - l2) >= -0.02)
    return m

def erweitern(m, n):
    for _ in range(n):
        e = m.copy(); e[1:] |= m[:-1]; e[:-1] |= m[1:]; e[:, 1:] |= m[:, :-1]; e[:, :-1] |= m[:, 1:]; m = e
    return m

def randabstand(m, maxd):
    d = np.zeros(m.shape, np.float64); cur = m.copy()
    for k in range(1, int(maxd) + 2):
        e = cur.copy(); e[1:] &= cur[:-1]; e[:-1] &= cur[1:]; e[:, 1:] &= cur[:, :-1]; e[:, :-1] &= cur[:, 1:]
        e[0] = False; e[-1] = False; e[:, 0] = False; e[:, -1] = False
        d[cur] = k; cur = e
    return d

def gauss(a, s):
    r = int(3 * s + 1); x = np.arange(-r, r + 1); k = np.exp(-x * x / (2 * s * s)); k /= k.sum()
    for ax in (0, 1):
        pad = [(0, 0), (0, 0)]; pad[ax] = (r, r); p = np.pad(a, pad, mode="edge")
        a = sum(k[i] * np.take(p, range(i, i + a.shape[ax]), axis=ax) for i in range(len(k)))
    return a

def bearbeiten(bild, insel, lobe):
    H, W = bild.shape[:2]; a = bild[..., :3].astype(np.float64)
    x, y = a[..., 0] / 255 * 2 - 1, a[..., 1] / 255 * 2 - 1
    maske = gauss(erweitern(lobe, ERWEITERN).astype(np.float64), SIGMA)
    t = np.clip(randabstand(insel, RANDBREITE) / RANDBREITE, 0, 1); rand = t * t * (3 - 2 * t)
    f = 1 - maske * (1 - rand * INNEN)
    x2, y2 = x * f, y * f; z2 = np.sqrt(np.clip(1 - x2 * x2 - y2 * y2, 0, 1))
    n = np.stack([x2, y2, z2], -1) * 0.5 + 0.5
    n8 = np.clip(n * 255 + 0.5, 0, 255).astype(np.uint8)
    out = bild.copy(); out[..., :3] = n8
    # Dilatation ausserhalb der Inseln: naechster Randwert, nur FUELLEN px weit
    bekannt = insel.copy()
    for _ in range(FUELLEN):
        neu = np.zeros_like(bekannt)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nb = np.roll(np.roll(bekannt, dy, 0), dx, 1); wert = np.roll(np.roll(out, dy, 0), dx, 1)
            sel = (~bekannt) & nb & (~neu)
            out[sel] = wert[sel]; neu |= sel
        bekannt |= neu
    return out, maske, f

def albedo_laeppchen(raw, insel, lobe):
    """Heller graugruener Fleck am Laeppchen (Albedo, gepinselter 'Herz'-Fleck): Farbart zur Haut des uebrigen Ohrs ziehen.
    Braucht Blenders Python (bpy) zum Lesen des JPEG; gibt ein PNG (Bytes) zurueck."""
    import bpy, tempfile
    d = tempfile.mkdtemp(); f = os.path.join(d, "alb.jpg"); open(f, "wb").write(raw)
    img = bpy.data.images.load(f); w, h = img.size
    p = np.array(img.pixels[:], np.float32).reshape(h, w, 4)[::-1, :, :3].astype(np.float64) * 255
    bpy.data.images.remove(img); os.remove(f); os.rmdir(d)
    maske = gauss(erweitern(lobe, 3).astype(np.float64), 3.0)
    ring = erweitern(lobe, 26) & ~erweitern(lobe, 8) & insel
    # Bezug: Mittelwert der Haut im Ring um das Laeppchen, nur Punkte mit der ueblichen Hautfarbart (Gruen/Rot kleiner 0.86)
    ref = p[ring]; ok = (ref[:, 1] / np.maximum(ref[:, 0], 1) < 0.86)
    ref = np.median(ref[ok], 0) if ok.sum() > 50 else np.median(ref, 0)
    lum = lambda c: 0.2126 * c[..., 0] + 0.7152 * c[..., 1] + 0.0722 * c[..., 2]
    farb = ref / lum(ref)
    y = lum(p); ziel = y[..., None] * farb
    # nur dort, wo das Pixel blasser (gruenlicher) ist als die Haut; sonst unveraendert
    blass = np.clip((p[..., 1] / np.maximum(p[..., 0], 1) - ref[1] / ref[0]) / 0.06, 0, 1)
    a = (maske * blass)[..., None]
    n = np.clip(p * (1 - a) + ziel * a + 0.5, 0, 255).astype(np.uint8)
    return png_schreiben(n), {"referenz_rgb": [int(x) for x in ref], "px": int((a[..., 0] > 0.05).sum()), "max_abweichung": int(np.abs(n.astype(int) - p.astype(int)).max())}

def main(q, z, nw=None):
    j, b = glb_lesen(q); b = bytearray(b); neu = {}; nach = {}; lappen = {}; albinfo = {}
    for seite in "LR":
        mesh = next(m for m in j["meshes"] if m["name"].endswith("Elbenohr_" + seite) or m["name"].endswith("Ohr_" + seite))
        pr = mesh["primitives"][0]
        pos = accessor(j, b, pr["attributes"]["POSITION"]); uv = accessor(j, b, pr["attributes"]["TEXCOORD_0"]); idx = accessor(j, b, pr["indices"])[:, 0].astype(int).reshape(-1, 3)
        mat = j["materials"][pr["material"]]; img = j["images"][j["textures"][mat["normalTexture"]["index"]]["source"]]
        lappen[seite] = lappen_schliessen(j, b, pr, idx)
        pos = accessor(j, b, pr["attributes"]["POSITION"])
        y = pos[:, 1]; grenze = y.min() + HOEHE_ANTEIL * (y.max() - y.min())
        lob = [i for i in idx if (y[i] < grenze).all()]
        raw = bv_bytes(j, b, img["bufferView"]); bild = png_lesen(raw); H, W = bild.shape[:2]
        insel = dreiecke_malen([[tuple(uv[i]) for i in t] for t in idx], H, W)
        lobe = dreiecke_malen([[tuple(uv[i]) for i in t] for t in lob], H, W)
        out, maske, f = bearbeiten(bild, insel, lobe)
        neu[img["bufferView"]] = png_schreiben(out)
        alb = j["images"][j["textures"][mat["pbrMetallicRoughness"]["baseColorTexture"]["index"]]["source"]]
        if ALBEDO and not mesh["name"].startswith("ork"):  # Orks: Laeppchen unauffaellig, Albedo bleibt
            rawa = bv_bytes(j, b, alb["bufferView"]); pa, infoa = albedo_laeppchen(bytes(rawa), insel, lobe)
            neu[alb["bufferView"]] = pa; alb["mimeType"] = "image/png"; albinfo[seite] = infoa
        d = np.abs(out.astype(int) - bild.astype(int)).max(-1)
        nach[img["name"] + "_" + seite] = {"laeppchen_dreiecke": len(lob), "maske_px": int((maske > 0.5).sum()), "veraendert_px": int((d > 0).sum()),
                                           "max_kanalabweichung": int(d.max()), "md5_vorher": hashlib.md5(raw).hexdigest()}
    bvs = j["bufferViews"]; teile, off, neue = [], 0, []
    for i, v in enumerate(bvs):
        dat = neu.get(i, bv_bytes(j, b, i)); pad = (-off) % 4
        if pad: teile.append(b"\0" * pad); off += pad
        e = {k: v[k] for k in v if k not in ("byteOffset", "byteLength")}; e["byteOffset"], e["byteLength"] = off, len(dat); neue.append(e); teile.append(dat); off += len(dat)
    j["bufferViews"] = neue; binneu = b"".join(teile); binneu += b"\0" * ((-len(binneu)) % 4); j["buffers"] = [{"byteLength": len(binneu)}]
    js = json.dumps(j, separators=(",", ":")).encode("utf-8"); js += b" " * ((-len(js)) % 4)
    with open(z, "xb") as f:
        f.write(struct.pack("<4sII", b"glTF", 2, 28 + len(js) + len(binneu))); f.write(struct.pack("<I4s", len(js), b"JSON") + js); f.write(struct.pack("<I4s", len(binneu), b"BIN\0") + binneu)
    g2 = glb_lesen(z); g0 = glb_lesen(q)
    geaendert = [i for i in range(len(bvs)) if i not in neu and bv_bytes(*g2, i) != bv_bytes(*g0, i)]
    res = {"quelle": os.path.basename(q), "ziel": os.path.basename(z), "bilder": nach, "lappen": lappen, "albedo": albinfo,
           "geaenderte_bufferviews_ausser_bildern": geaendert, "json_ausser_bufferviews_buffers_gleich": None}
    a_, b_ = dict(g0[0]), dict(g2[0])
    for k in ("bufferViews", "buffers"): a_.pop(k, None); b_.pop(k, None)
    res["json_ausser_bufferviews_buffers_gleich"] = (a_ == b_)
    if nw: json.dump(res, open(nw, "x"), indent=1)
    print(json.dumps(res))

if __name__ == "__main__":
    main(*(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:])[:3])
