"""G-1: Übersichtstafel je Körper mit eingezeichneten Maßlinien, nur CPU (numpy und Pillow).

Aufruf: python tools/modelle/g1_tafel.py <lauf-ordner mit masse.json> <bild.png>
Grau = Haut, blau = Wäsche. Rot = gemessene Querschnitte, grün = Einzelpunkte, orange = Gelenke.
"""
import json
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, str(Path(__file__).parent))
from g1_masse import Koerper  # noqa: E402

LICHT = np.array([.35, .55, .76])


def malen(v, f, farbe, rechts, hoch, blick, mitte, mass, w, h):
    """Orthogonales Bild mit Tiefenpuffer. blick zeigt vom Körper zur Kamera."""
    bild, tiefe = np.full((h, w, 3), 246.), np.full((h, w), -1e9)
    p = np.stack([(v - mitte) @ rechts * mass + w / 2, h / 2 - (v - mitte) @ hoch * mass, v @ blick], 1)
    n = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
    n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
    l = LICHT[0] * rechts + LICHT[1] * hoch + LICHT[2] * blick
    hell = .42 + .58 * np.clip(np.abs(n @ blick) * .5 + np.clip(n @ l, 0, 1) * .6, 0, 1)
    for t, c in zip(p[f], farbe * hell[:, None]):
        x0, y0 = np.floor(t[:, :2].min(0)).astype(int)
        x1, y1 = np.ceil(t[:, :2].max(0)).astype(int) + 1
        x0, y0, x1, y1 = max(x0, 0), max(y0, 0), min(x1, w), min(y1, h)
        if x0 >= x1 or y0 >= y1:
            continue
        gx, gy = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5)
        a, b, d = t
        nen = (b[1] - d[1]) * (a[0] - d[0]) + (d[0] - b[0]) * (a[1] - d[1])
        if abs(nen) < 1e-9:
            continue
        s = ((b[1] - d[1]) * (gx - d[0]) + (d[0] - b[0]) * (gy - d[1])) / nen
        q = ((d[1] - a[1]) * (gx - d[0]) + (a[0] - d[0]) * (gy - d[1])) / nen
        z = s * a[2] + q * b[2] + (1 - s - q) * d[2]
        ok = (s >= -1e-6) & (q >= -1e-6) & (s + q <= 1 + 1e-6) & (z > tiefe[y0:y1, x0:x1])
        tiefe[y0:y1, x0:x1][ok] = z[ok]
        bild[y0:y1, x0:x1][ok] = c
    im = Image.fromarray(bild.clip(0, 255).astype(np.uint8))
    return im, lambda q: tuple(np.array([(np.array(q) - mitte) @ rechts * mass + w / 2, h / 2 - (np.array(q) - mitte) @ hoch * mass]))


def schrift(n):
    return ImageFont.truetype("arial.ttf", n)


def netz(k):
    v, f, c = [k.v, k.kv], [k.f, k.kf + len(k.v)], [np.where(k.fhaut[:, None], [214, 196, 180], [140, 165, 205]), np.tile([222, 200, 184], (len(k.kf), 1))]
    n = len(k.v) + len(k.kv)
    for x, d, name in k.ohr.values():
        if "Elbenohr" in name:
            v.append(x); f.append(d + n); c.append(np.tile([232, 170, 150], (len(d), 1))); n += len(x)
    return np.vstack(v), np.vstack(f), np.vstack(c).astype(float)


def main():
    d = json.loads((Path(sys.argv[1]) / "masse.json").read_text(encoding="utf8"))
    ziel = Path(sys.argv[2])
    if ziel.exists():
        raise FileExistsError(ziel)
    k, m, o = Koerper(d["id"]), d["punkte"], d["gelenke"]
    v, f, c = netz(k)
    X, Y, Z = np.eye(3)
    hoehe = m["hoehe"]
    H, S = 1500, 1500 * .92 / hoehe
    mitte = np.array([0, hoehe / 2, 0.])
    breit = int(2 * np.abs(v[:, 0]).max() * S) + 60
    vorn, pv = malen(v, f, c, X, Y, Z, mitte, S, breit, H)
    seite, ps = malen(v, f, c, -Z, Y, X, mitte, S, 760, H)
    klein, mittel = schrift(17), schrift(22)
    rot, gruen, orange = (200, 20, 20), (0, 130, 40), (230, 120, 0)

    zv, zs = ImageDraw.Draw(vorn), ImageDraw.Draw(seite)
    kopf = m["kopfumfang_groesster_ueber_den_augen"]
    zeilen = [(kopf, "Kopf"), (m["hals"], "Hals"), (m["brust"], "Brust"), (m["taille"], "Taille"), (m["bauch"], "Bauch"), (m["huefte"], "Hüfte")]
    rand = max(ps([0, 0, v[:, 2].min()])[0], 380) + 20
    text_y = -99
    for q, name in sorted(zeilen, key=lambda z: -z[0]["y"]):
        a, b = np.array(q["mitte"]) - [q["breite"] / 2, 0, 0], np.array(q["mitte"]) + [q["breite"] / 2, 0, 0]
        zv.line([pv(a), pv(b)], fill=rot, width=3)
        va, vb = [0, q["y"], q["vorn"]], [0, q["y"], q["hinten"]]
        zs.line([ps(va), ps(vb)], fill=rot, width=3)
        yy = ps(va)[1]
        text_y = max(text_y + 44, yy - 20)
        zs.line([ps(vb), (rand - 3, text_y + 20)], fill=(150, 150, 150))
        zs.text((rand, text_y), f"{name}  y {q['y']:.0f}\n{q['breite']:.0f} × {q['tiefe']:.0f}  U {q['umfang']:.0f}", fill=rot, font=klein, spacing=1)
    for s in "lr":
        for name in ("ellbogen", "handgelenk", "hand"):
            q = m[name][s]
            r = np.array(o["hand_" + s]) - o["lowerarm_" + s]
            r /= np.linalg.norm(r)
            u = np.cross(r, Z)
            u /= np.linalg.norm(u)
            a, b = np.array(q["mitte"]) - u * q["breite"] / 2, np.array(q["mitte"]) + u * q["breite"] / 2
            zv.line([pv(a), pv(b)], fill=rot, width=3)
            x, y = pv(q["mitte"])
            zv.text((x - 24, y + (70 if name != "handgelenk" else -110)), f"{name.capitalize()}\nU {q['umfang']:.0f}", fill=rot, font=klein, align="center")
        for name in ("oberschenkel", "knie", "wade", "knoechel"):
            q = m[name][s]
            a, b = np.array(q["mitte"]) - [q["breite"] / 2, 0, 0], np.array(q["mitte"]) + [q["breite"] / 2, 0, 0]
            zv.line([pv(a), pv(b)], fill=rot, width=3)
            x, y = pv(b if s == "l" else a)
            zv.text((x + 12 if s == "l" else x - 180, y + (14 if name == "oberschenkel" else -10)), f"{name.replace('oe', 'ö').capitalize()} U {q['umfang']:.0f}", fill=rot, font=klein)
        punkte = {"Achsel": m["achsel"][s], "": m["schluesselbein"][s]["haut_vorn"], "Ohr": m["ohr"][s]["spitze"], "Ansatz": m["ohr"][s]["ansatz_mitte"]}
        for name, q in punkte.items():
            x, y = pv(q)
            zv.ellipse([x - 5, y - 5, x + 5, y + 5], outline=gruen, width=3)
        zv.line([pv(q) for q in m["schulterlinie"][s]["punkte"]], fill=gruen, width=3)
        if s == "l":
            for q in (m["achsel"][s], m["schluesselbein"][s]["haut_vorn"], m["ohr"][s]["spitze"], m["ohr"][s]["ansatz_mitte"], m["ferse"][s], m["zehen"][s]):
                x, y = ps(q)
                zs.ellipse([x - 5, y - 5, x + 5, y + 5], outline=gruen, width=3)
    for q in (m["kinn"]["vorn"], m["kinn"]["unten"], m["scheitel"]["ort"]):
        for z, p in ((zv, pv), (zs, ps)):
            x, y = p(q)
            z.ellipse([x - 5, y - 5, x + 5, y + 5], outline=gruen, width=3)
    for n, q in o.items():
        if n.split("_")[0] in ("pelvis", "spine", "clavicle", "upperarm", "lowerarm", "hand", "neck", "Head", "thigh", "calf", "foot", "ball") and "leaf" not in n:
            for z, p in ((zv, pv), (zs, ps)):
                x, y = p(q)
                if z is zv or not n.endswith("_r"):
                    z.rectangle([x - 3, y - 3, x + 3, y + 3], fill=orange)
    for z, p, w in ((zv, pv, breit), (zs, ps, 420)):
        y = p([0, m["schritt"]["y"], 0])[1]
        z.line([(w * .36, y), (w * .64, y)], fill=(120, 0, 160), width=2)
        z.line([(0, p([0, 0, 0])[1]), (w, p([0, 0, 0])[1])], fill=(90, 90, 90))
    zv.text((breit * .22, pv([0, m["schritt"]["y"], 0])[1] - 34), f"Schritt {m['schritt']['y']:.0f}", fill=(120, 0, 160), font=klein)

    # Ausschnitte: Kopf von beiden Seiten und linker Fuß von oben und außen
    km = np.array([0, (m["kinn"]["unten"][1] + m["scheitel"]["ort"][1]) / 2, 0])
    km[2] = kopf["mitte"][2]
    ms = 420 / (1.45 * (m["scheitel"]["ort"][1] - m["kinn"]["unten"][1]))
    teile = []
    for s, r, b in (("l", -Z, X), ("r", Z, -X)):
        im, p = malen(v, f, c, r, Y, b, km, ms, 430, 480)
        z = ImageDraw.Draw(im)
        e = m["ohr"][s]
        for q in ("spitze", "ansatz_mitte", "oben", "unten", "vorn", "hinten"):
            x, y = p(e[q])
            z.ellipse([x - 4, y - 4, x + 4, y + 4], outline=gruen, width=2)
        x, y = p(e["spitze"])
        z.text((8, 8), f"Ohr {s}: Ansatz {e['ansatz_masse_xyz'][1]:.0f} × {e['ansatz_masse_xyz'][2]:.0f}\nganz {e['masse_xyz'][1]:.0f} hoch, {e['masse_xyz'][0]:.0f} seitlich", fill=gruen, font=klein)
        for q in (m["hals"], kopf):
            z.line([p([0, q["y"], q["vorn"]]), p([0, q["y"], q["hinten"]])], fill=rot, width=2)
        teile.append(im)
    ff = k.f[k.anteil(k.w, ("foot", "ball", "calf"), "l")[k.f].mean(1) > .9]
    ff = ff[(k.v[ff][:, :, 1] < o["foot_l"][1] * 2.1).all(1)]
    fc = np.tile([214., 196, 180], (len(ff), 1))
    fm = (np.array(m["ferse"]["l"]) + m["zehen"]["l"]) / 2
    n = np.radians(m["fuss"]["l"]["streckung_grad"])
    la, ho = np.array([0, -np.sin(n), np.cos(n)]), np.array([0, np.cos(n), np.sin(n)])
    fms = 310 / m["fuss"]["l"]["laenge"]
    for r, h, b, mm in ((-la, X, ho, fm), (la, ho, -X, fm + ho * 45)):
        im, p = malen(k.v, ff, fc, r, h, b, mm, fms, 430, 270)
        z = ImageDraw.Draw(im)
        for q in (m["ferse"]["l"], m["zehen"]["l"], m["ballen"]["l"]["gelenk"], m["knoechel"]["l"]["gelenk"]):
            x, y = p(q)
            z.ellipse([x - 4, y - 4, x + 4, y + 4], outline=gruen, width=2)
        for q in d["profile"]["fuss"]["l"]:
            ort = np.array(m["ferse"]["l"]) + q["laengs"] * la
            if h is X:
                z.line([p([q["quer_innen"], *ort[1:]]), p([q["quer_aussen"], *ort[1:]])], fill=rot)
        t = m["fuss"]["l"]
        z.text((8, 8), f"Fuß l oben: {t['laenge']:.0f} × {t['groesste_breite']:.0f}" if h is X else f"Fuß l innen, {t['streckung_grad']:.0f}° gestreckt", fill=rot, font=klein)
        teile.append(im)
    tafel = Image.new("RGB", (breit + 760 + 430, H + 60), (246, 246, 246))
    tafel.paste(vorn, (0, 60)); tafel.paste(seite, (breit, 60))
    y = 60
    for im in teile:
        tafel.paste(im, (breit + 760, y)); y += im.height
    ImageDraw.Draw(tafel).text((20, 16), f"{d['id']}  Höhe {hoehe:.0f} mm, Maße in mm, U = Umfang der Hülle. Rot Querschnitt, grün Punkt, orange Gelenk, blau Wäsche. Links vorn, Mitte von links.", fill=(20, 20, 20), font=mittel)
    tafel.save(ziel)


if __name__ == "__main__":
    main()
