"""G-1 Schritt 3b: Prüfbilder aus den echten Laufzeitnetzen (Kleiderprobe.cs). Blender nur im Hintergrund, Cycles auf der CPU.

blender.exe -b --factory-startup -t 6 --python-exit-code 1 -P g1_bilder_laufzeit.py -- AUSGABE.png POSE ANSICHT BREITE HOEHE STAMM [STAMM ...]
POSE ruhelage|gang<n>|feder<n>. ANSICHT vorn|hinten|links|rechts|dreiviertel|dreiviertel_hinten oder nah:RICHTUNG:x,y,z:FELD (m, im Raum
der ersten Figur, FELD = Bildbreite). Mehrere Figuren stehen nebeneinander im selben Maßstab. AUSGABE neu, nichts wird überschrieben.
KAHL=1 in der Umgebung lässt den Rock weg. Farben: jeweils erster Ton aus KleiderKatalog, Muster aus game/assets/texturen/kleidung.
"""
import json
import math
import os
import sys
from pathlib import Path
import bpy
import numpy as np
from mathutils import Vector

sys.dont_write_bytecode = True
D = Path(__file__).resolve().parent
sys.path.insert(0, str(D))
from g1_laufzeit import Probe, unit  # noqa: E402
from g1_glb import Glb, FIGUREN, MASSE  # noqa: E402

GAME = D.parents[1] / "game"
ARG = sys.argv[sys.argv.index("--") + 1:]
AUS, POSE, ANSICHT, BR, HO, STAEMME = Path(ARG[0]), ARG[1], ARG[2], int(ARG[3]), int(ARG[4]), ARG[5:]
assert not AUS.exists(), AUS
BILDER = AUS.parent / "haut"
BILDER.mkdir(exist_ok=True)
M = {"m0": ("wendeschuh", "503C30"), "m1": ("beinlinge", "605B50"), "m2": ("leinenhemd", "C3B79E"), "m3": ("wollkittel", "874F42"), "m4": ("gugel", "594A3B")}
W = {"m0": ("riemenschuh", "664739"), "m1": ("wollstrumpf", "93866F"), "m2": ("langhemd", "C8B99E"), "m3": ("arbeitskleid", "804C42"), "m4": ("leinenhaube", "C2B292")}


def lin(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return [x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c] + [1.]


bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
sz = bpy.context.scene
sz.render.engine = "CYCLES"
sz.cycles.device = "CPU"
sz.cycles.shading_system = True
sz.cycles.samples = 24
sz.cycles.use_denoising = False
sz.cycles.max_bounces = 3
sz.cycles.transparent_max_bounces = 24
sz.render.resolution_x, sz.render.resolution_y = BR, HO
sz.view_settings.view_transform = "Standard"
sz.world = bpy.data.worlds.new("w")
sz.world.use_nodes = True
hg = next(n for n in sz.world.node_tree.nodes if n.type == "BACKGROUND")
hg.inputs[0].default_value = (.36, .38, .42, 1)
hg.inputs[1].default_value = 1.
sonne = bpy.data.objects.new("sonne", bpy.data.lights.new("sonne", "SUN"))
sonne.data.energy, sonne.data.angle = 3.2, .03
sonne.data.color = (1, .95, .87)
sonne.rotation_euler = (math.radians(48), 0, math.radians(-35 if "hinten" not in ANSICHT else 145))
sz.collection.objects.link(sonne)


def stoff(name, zone, w, mass, haut="", ton=(1, 1, 1, 1)):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    t = m.node_tree
    t.nodes.clear()
    s = t.nodes.new("ShaderNodeScript")
    s.mode = "EXTERNAL"
    s.filepath = str(D / "g1_stoff.osl")
    if "Uv2" not in s.inputs:
        raise RuntimeError("OSL-Skript nicht übersetzt: " + str([i.name for i in s.inputs]))

    def setze(n, x):
        s.inputs[n].default_value = x
    setze("zone", zone)
    setze("lang", int(w))
    setze("haut", haut)
    setze("hautton", ton[:4])
    for n, (bild, farbe) in (W if w else M).items():
        setze(n, str(GAME / f"assets/texturen/kleidung/{bild}.png"))
        setze("t" + n[1], lin(farbe))
    for n, x in dict(rumpf_ab="RumpfAb", 
                     schlitz_ab="SchlitzAb", mittelnaht_ab="MittelnahtAb", buendchen="Buendchen", manschette="Manschette", aermel_borte="AermelBorte",
                     bein_ab="BeinAb", bein_bis="BeinBis", bein_naht_unten="BeinNahtUnten", bein_naht_oben="BeinNahtOben", strumpfband="Strumpfband",
                     rocklaenge="Rocklaenge", riemenmass="Riemen").items():
        setze(n, mass[x])
    leinen = mass["KragenLeinen"] - mass["HalsInnen"]
    for n, x in dict(kragen_naht=mass["KragenNaht"] - mass["HalsInnen"], kragen_leinen=leinen, kragen_borte=leinen + .003).items():
        setze(n, x)
    setze("schuhmuster", mass["SchuhMuster"])
    for ziel, karte in (("Uv", "uv"), ("Uv2", "uv2"), ("Weg", "weg")):
        u = t.nodes.new("ShaderNodeUVMap")
        u.uv_map = karte
        t.links.new(u.outputs[0], s.inputs[ziel])
    a = t.nodes.new("ShaderNodeOutputMaterial")
    t.links.new(s.outputs[0], a.inputs[0])
    return m


SITZ = {"h_w1": ((-2.4, 901.2, -19.3), .899), "z_m1": ((-3., 1169.3, 4.7), 1.247), "z_w1": ((-2.7, 1115.9, -43.2), 1.15)}   # Stadtansicht.Frisuren


def am_kopf(p, name, dx):
    """Haarkarten unter der Haube (HAAR=hw04) oder die Bärte der Zwerge (HAAR=bart) am Kopfknochen, nur für die Ansicht."""
    import gzip
    from g1_kopf_kontakt import karten, strip
    if p.id not in SITZ or (name == "bart") != p.id.startswith("z_"):
        return
    lage, m = np.array(SITZ[p.id][0]), SITZ[p.id][1]
    a, b = (p.stellen("koerper:" + p.id + "_Kopf", 0, x)[0] for x in ("ruhelage", POSE))
    oben = a[:, 1] > lage[1]
    a, b = a[oben], b[oben]
    ma, mb = a.mean(0), b.mean(0)
    u, _, vt = np.linalg.svd((a - ma).T @ (b - mb))
    dreh = u @ np.diag([1, 1, np.sign(np.linalg.det(u @ vt))]) @ vt
    teile = []
    if name != "bart":
        teile = [(r * 1000 * m + lage, strip(r)) for _, r in karten(FIGUREN / f"frisuren/karten/{name}.karte.gz")]
    elif p.id == "z_m1":
        g = Glb(FIGUREN / "probe/passant_probe_zwerg.glb")
        q = g.netze()["Zub_bart"][0]["primitives"][0]
        x = g.feld(q["attributes"]["POSITION"]).astype(float) * 1000
        x = ((x - [0, 1433, 33]) / 1.23 + [0, -36, 2]) * m + lage
        teile = [(x, g.feld(q["indices"]).reshape(-1, 3))]
    else:
        d = gzip.decompress((FIGUREN / "baerte/z_w1/lang_haupt.tfx.gz").read_bytes())
        n = int(np.frombuffer(d, "<i4", 1, 4)[0])
        x = np.frombuffer(d, "<f4", n * 128, 160).reshape(n, 32, 4)[::3, :, :3].astype(float) * 1000 * m + lage
        for z in x:
            w = np.linspace(.9, .3, 32)[:, None] * [1, 0, .3]
            teile.append((np.stack([z - w, z + w], 1).reshape(-1, 3), strip(np.zeros((64, 3)))))
    ma_ = bpy.data.materials.new("haar")
    ma_.use_nodes = True
    bs = next(k for k in ma_.node_tree.nodes if k.type == "BSDF_PRINCIPLED")
    bs.inputs["Base Color"].default_value = lin("5A3A22")
    bs.inputs["Roughness"].default_value = .85
    for x, f in teile:
        x = ((x - ma) @ dreh + mb) / 1000
        me = bpy.data.meshes.new("haar")
        me.from_pydata(np.stack([x[:, 0] + dx * math.cos(BLICK), -x[:, 2] + dx * math.sin(BLICK), x[:, 1]], 1).tolist(), [], f.tolist())
        me.materials.append(ma_)
        sz.collection.objects.link(bpy.data.objects.new("haar", me))


def figur(stamm, dx):
    p = Probe(stamm)
    mass = json.loads((MASSE / f"kleidmass_{p.id}.json").read_text(encoding="utf8"))
    g = Glb(FIGUREN / f"koerper/{p.id}.glb")
    netze = g.netze()
    w = "_w" in p.id

    def hautbild(netz, i):
        prim = netze[netz][0]["primitives"][i]
        mat = g.j["materials"][prim["material"]].get("pbrMetallicRoughness", {})
        ton = mat.get("baseColorFactor", [1, 1, 1, 1])
        if "baseColorTexture" not in mat:
            return "", ton
        q = g.j["images"][g.j["textures"][mat["baseColorTexture"]["index"]]["source"]]
        v = g.j["bufferViews"][q["bufferView"]]
        ziel = BILDER / f"{p.id}_{q.get('name', v['byteOffset'])}.{q['mimeType'].split('/')[1]}"
        if not ziel.exists():
            ziel.write_bytes(g.b[v.get("byteOffset", 0):v.get("byteOffset", 0) + v["byteLength"]])
        return str(ziel), ton
    rumpf = next(n for n, (netz, _) in netze.items() if netz["primitives"][0].get("targets"))
    for n in p.netze:
        if n in ("haut", "vat") or any(x in n for x in ("Wimpern", "Lidschatten", "Traenenrand", "Zaehne", "Zunge", "Hornhaut")):
            continue
        if os.environ.get("KAHL") and n.split(":")[1] in ("arbeitskleid", "wollkittel", "langhemd", "leinenhemd"):
            continue
        for i in p.flaechen(n):
            v, no = p.stellen(n, i, POSE)
            f = p.index(n, i)
            zone = int(p.feld[f"{n}/{i}/zone"][0])
            haut, ton = "", (1, 1, 1, 1)
            if n.startswith("koerper:"):
                name = n.split(":")[1]
                if name not in netze:
                    name = next(x for x in netze if x.replace(".", "_") == name)
                if len(netze[name][0]["primitives"]) > i:
                    if "ornhaut" in g.j["materials"][netze[name][0]["primitives"][i]["material"]]["name"]:
                        continue
                    haut, ton = hautbild(name, i)
            elif n == "kleid:oberteil":
                haut, ton = hautbild(rumpf, i)
            me = bpy.data.meshes.new(n)
            co = np.stack([v[:, 0] / 1000 + dx * math.cos(BLICK), -v[:, 2] / 1000 + dx * math.sin(BLICK), v[:, 1] / 1000], 1)
            me.from_pydata(co.tolist(), [], f.tolist())
            ecke = np.empty(len(me.loops), np.int32)
            me.loops.foreach_get("vertex_index", ecke)
            for karte in ("uv", "uv2"):
                u = p.feld[f"{n}/{i}/{karte}"]
                if len(u):
                    me.uv_layers.new(name=karte).data.foreach_set("uv", u[ecke].astype(np.float32).ravel())
            if f"{n}/{i}/weg" in p.feld:
                u = np.stack([p.feld[f"{n}/{i}/weg"].astype(np.float32), np.zeros(len(v), np.float32)], 1)
                me.uv_layers.new(name="weg").data.foreach_set("uv", u[ecke].ravel())
            me.normals_split_custom_set_from_vertices(np.stack([no[:, 0], -no[:, 2], no[:, 1]], 1).tolist())
            me.materials.append(stoff(n, zone, w, mass, haut, ton))
            sz.collection.objects.link(bpy.data.objects.new(n, me))
    if os.environ.get("HAAR"):
        am_kopf(p, os.environ["HAAR"], dx)
    v, _ = p.stellen("koerper:" + p.id + "_Kopf", 0, POSE)
    return v[:, 1].max() / 1000


winkel = dict(vorn=0, hinten=180, links=90, rechts=-90, dreiviertel=35, dreiviertel_hinten=145)
BLICK = math.radians(winkel[ANSICHT.split(":")[1] if ANSICHT.startswith("nah:") else ANSICHT])   # Figuren stehen quer zur Blickrichtung
abstand = 1.9 if POSE == "ruhelage" else 1.05
hoehe = max(figur(s, i * abstand) for i, s in enumerate(STAEMME))
kam = bpy.data.objects.new("kam", bpy.data.cameras.new("kam"))
kam.data.type = "ORTHO"
sz.collection.objects.link(kam)
sz.camera = kam
if ANSICHT.startswith("nah:"):
    _, r, o, feld = ANSICHT.split(":")
    x, y, z = map(float, o.split(","))
    ziel, w = Vector((x, -z, y)), math.radians(winkel[r])
    kam.data.ortho_scale = float(feld)
else:
    w = math.radians(winkel[ANSICHT])
    q = (len(STAEMME) - 1) * abstand / 2
    ziel = Vector((q * math.cos(w), q * math.sin(w), hoehe / 2))
    kam.data.ortho_scale = max(abstand * len(STAEMME), hoehe * 1.08 * BR / HO) if BR >= HO else hoehe * 1.08
if BR < HO:
    kam.data.sensor_fit = "HORIZONTAL"
r = Vector((math.sin(w), -math.cos(w), .12)).normalized()
kam.location = ziel + r * 6
kam.rotation_euler = (-r).to_track_quat("-Z", "Y").to_euler()
sonne.rotation_euler = (math.radians(48), 0, w + math.radians(-35))
bo = bpy.data.meshes.new("boden")
bo.from_pydata([(-9, -9, -.004), (9, -9, -.004), (9, 9, -.004), (-9, 9, -.004)], [], [(0, 1, 2, 3)])
sz.collection.objects.link(bpy.data.objects.new("boden", bo))
sz.render.filepath = str(AUS)
bpy.ops.render.render(write_still=True)
