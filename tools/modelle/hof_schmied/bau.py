"""Setzt die Hofstücke zusammen: Farbe und Oberfläche je Fläche, Sammelstoff „Farben“, Fernfassungen, Ausgabe als GLB.

Aufruf: blender -b --factory-startup -t 4 --python-exit-code 1 -P bau.py -- <Rohordner aus form.py> [<Ziel.glb>]
(Ziel ohne Angabe: game/assets/modelle/props/hof_schmied.glb). Die drei übernommenen Stücke liest das Skript aus game/assets/modelle/props/.
"""
import json
import math
import os
import random
import sys
import zlib

import bpy
from mathutils import Matrix, Vector

HIER = os.path.dirname(os.path.abspath(__file__))
WURZEL = os.path.abspath(os.path.join(HIER, "..", "..", ".."))
MODELLE = os.path.join(WURZEL, "game", "assets", "modelle")
sys.path.insert(0, HIER)
sys.path.insert(0, os.path.join(WURZEL, "tools", "modelle"))
import bausteine as bs  # noqa: E402
import masse as M       # noqa: E402

REIHEN_AB = bs.REIHEN_AB
with open(os.path.join(WURZEL, "game", "daten", "materialarten.json"), encoding="utf-8") as datei:
    ARTEN = json.load(datei)["arten"]
SCHICHTEN = bs.bibliothek()["schichten"]


def schicht_nummer(name):
    return -1 if name is None else next(i for i, s in enumerate(SCHICHTEN) if s["name"] == name)


def linear(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def srgb(c):
    return c * 12.92 if c <= 0.0031308 else 1.055 * c ** (1 / 2.4) - 0.055


def zufall(*schluessel):
    return random.Random(zlib.crc32("|".join(map(str, schluessel)).encode("utf-8")))


class Flaeche:
    """Eine Fläche des fertigen Netzes: Ecken, Stoff ("Farben" oder eigener), Farben je Ecke, Art je Fläche."""

    def __init__(self, ecken, stoff, farben, uv, glatt=False):
        self.ecken, self.stoff, self.farben, self.uv, self.glatt = ecken, stoff, farben, uv, glatt


def verschweissen(punkte):
    """Ecken gleicher Lage zusammenfassen: [eindeutige Punkte], Index je alter Ecke."""
    neu, index, aus = {}, [], []
    for p in punkte:
        k = (round(p[0], 5), round(p[1], 5), round(p[2], 5))
        if k not in neu:
            neu[k] = len(aus)
            aus.append(Vector(p))
        index.append(neu[k])
    return aus, index


def importieren(pfad):
    """GLB laden; gibt {Name: (Punkte in Weltlage, Flächen als Eckenlisten, (Stoffname, Grundfarbe linear) je Fläche)}."""
    vorher = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=pfad)
    bpy.context.view_layer.update()
    neu = [o for o in bpy.data.objects if o not in vorher]
    aus = {}
    for o in neu:
        if o.type != "MESH":
            continue
        welt = o.matrix_world.copy()
        punkte = [welt @ v.co for v in o.data.vertices]
        flaechen = [list(p.vertices) for p in o.data.polygons]
        if welt.determinant() < 0:                     # gespiegelte Instanz: Umlaufsinn umdrehen
            flaechen = [f[::-1] for f in flaechen]
        werte = []
        for m in o.data.materials:
            bsdf = m.node_tree.nodes.get("Principled BSDF") if m and m.node_tree else None
            farbe = tuple(bsdf.inputs["Base Color"].default_value)[:3] if bsdf else (1.0, 1.0, 1.0)
            werte.append((m.name.split(".")[0] if m else "", farbe))
        stoffe = [werte[p.material_index] if werte else ("", (1.0, 1.0, 1.0)) for p in o.data.polygons]
        aus[o.name] = (punkte, flaechen, stoffe)
    for o in neu:
        bpy.data.objects.remove(o, do_unlink=True)
    for block in (bpy.data.meshes, bpy.data.materials, bpy.data.images):
        for b in list(block):
            if b.users == 0:
                block.remove(b)
    return aus


def normale(punkte, f):
    a, b, c = punkte[f[0]], punkte[f[1]], punkte[f[2]]
    return (b - a).cross(c - a).normalized()


def mitte(punkte, f):
    return sum((punkte[i] for i in f), Vector()) / len(f)


def abstand_linie(p, a, b):
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / ab.length_squared))
    return (p - a - ab * t).length


def art_uv(punkte, f, schicht, art, n):
    """UV „Art“: v = 1 − (Art + 16·(Schicht+1)); u = 1 bei Deckungsflächen ohne Modellreihen (wie bausteine.reihen_markieren)."""
    code = art + (16.0 * (schicht + 1) if schicht >= 0 else 0.0)
    u = 0.0
    if schicht >= 0 and SCHICHTEN[schicht]["projektion"] == "reihen" and n.z >= 0:
        q = Vector((0, 0, 1)).cross(n)
        if q.length >= 0.05:
            v = n.cross(q.normalized())
            werte = [punkte[i].dot(v) for i in f]
            if max(werte) - min(werte) > REIHEN_AB:
                u = 1.0
    return (u, 1.0 - code)


def dunkelung(z, staerke):
    """Unten etwas dunkler (0,45 m Höhe); unter dem Boden (Torstufe) nach unten dunkler."""
    if z >= 0:
        return 1.0 - staerke * max(0.0, 1.0 - z / 0.45)
    return 1.0 - staerke * (1.0 if z > -0.02 else min(1.0, 0.6 + (-z) / 1.0))


def russ_gewicht(p, regel):
    px, py, pz = regel["p"]
    dx = (p.x - px) / regel["breit"]
    dy = (p.y - py) / regel["breit"]
    dz = (p.z - pz) / regel["hoch"]
    if regel.get("unten") or p.z < pz:
        dz *= 2.0
    return regel["staerke"] * math.exp(-(dx * dx + dy * dy * 0.6 + dz * dz))


def stoff_der_flaeche(regel, punkte, f, n):
    """Stoff nach den Regeln aus form.py (Spaltfläche/Rinde, Oberseite, Mitte der Schleifscheibe)."""
    stoff = regel["stoff"]
    if "spalt" in regel:
        s = regel["spalt"]
        achse = Vector(s["achse"]).normalized()
        a, b = (Vector(q) for q in s["linie"])
        if abs(n.dot(achse)) < 0.9 and n.z < s.get("rinde_bis_nz", 1.01) and not any(abstand_linie(punkte[i], a, b) < 0.003 for i in f):
            stoff = s["rinde"]
    if "oben" in regel and n.z > 0.9:
        stoff = regel["oben"]
    if "radial" in regel:
        r = regel["radial"]
        m, achse = Vector(r["mitte"]), Vector(r["achse"])
        c = mitte(punkte, f) - m
        if abs(n.dot(achse)) > 0.9 and (c - achse * c.dot(achse)).length < r["r"]:
            stoff = r["stoff"]
    return stoff


def aus_rohteil(name, pfad, fern):
    """Flächen eines Stücks aus den Sculta-Körpern und ihren Regeln."""
    with open(pfad[:-4] + ".json", encoding="utf-8") as datei:
        regeln = json.load(datei)["teile"]
    koerper = importieren(pfad)
    assert set(koerper) == set(regeln), (name, sorted(set(koerper) ^ set(regeln))[:5])
    flaechen, punkte_aller = [], []
    for pid in sorted(koerper):
        punkte, seiten, _ = koerper[pid]
        punkte, index = verschweissen(punkte)
        seiten = [[index[i] for i in f] for f in seiten]
        regel = regeln[pid]
        versatz = len(punkte_aller)
        punkte_aller += punkte
        streu = zufall(name, pid)
        weite = regel.get("streu", 0.12)              # Helligkeit je Körper; „faktor“ dazu gilt auch fern
        faktor = M.FERN_HELL.get(name, 1.0) if fern else 1.0 + streu.uniform(-weite, weite)
        fugen = regel.get("bretter", {}).get("fugen")
        je_brett = [1.0 + streu.uniform(-weite, weite) for _ in range(len(fugen) + 1)] if fugen else None
        for f in seiten:
            n = normale(punkte, f)
            stoff = stoff_der_flaeche(regel, punkte, f, n)
            ecken = [versatz + i for i in f]
            if stoff in M.EIGENE:
                eigen = M.EIGENE[stoff][0]
                art = bs.materialart(eigen)
                flaechen.append(Flaeche(ecken, eigen, [(1.0, 1.0, 1.0)] * len(f), (0.0, 1.0 - art)))
                continue
            grund, schicht_name, art_name = M.STOFFE[stoff]
            fk = faktor
            if je_brett:
                x = mitte(punkte, f).x
                fk = je_brett[sum(1 for q in sorted(fugen) if x > q)]
            fk *= regel.get("faktor", 1.0)
            if n.z > 0.7:
                fk *= regel.get("kante", M.KANTENLICHT.get(stoff, 1.0))   # helle Oberkanten am Eisen
            farben = []
            metall = schicht_name == "eisen"
            schicht_name = regel.get("schicht", schicht_name)
            for i in f:
                p = punkte[i]
                d = 1.0 if fern else dunkelung(p.z, regel.get("dunkel", 0.08 if metall else 0.16))
                c = [min(1.0, g / 255.0 * fk * d) for g in grund]
                if "russ" in regel and not fern:
                    w = russ_gewicht(p, regel["russ"])
                    russ_farbe = M.STOFFE["russ"][0]
                    c = [c[k] * (1 - w) + russ_farbe[k] / 255.0 * w for k in range(3)]
                farben.append(tuple(c))
            flaechen.append(Flaeche(ecken, "Farben", farben, art_uv(punkte, f, schicht_nummer(schicht_name), float(ARTEN[art_name]), n), bool(regel.get("glatt"))))
    return punkte_aller, flaechen


def aus_vorlage(name):
    """Übernommenes Füllstück: Geometrie unverändert, die einfachen Stoffe als Eckenfarbe (Farbe wie in der Vorlage)."""
    datei, knoten, ohne = M.UEBERNOMMEN[name]
    koerper = importieren(os.path.join(MODELLE, datei + ".glb"))
    punkte, seiten, stoffe = koerper[knoten]
    flaechen = []
    for f, (stoffname, faktor) in zip(seiten, stoffe):
        if stoffname in ohne:
            continue
        if stoffname == "Pfuetze":                    # als Farbe: der Pfützenstoff ist im Spiel fast schwarz
            wasser = tuple(c / 255.0 for c in M.STOFFE["wasser_trog"][0])
            flaechen.append(Flaeche(f, "Farben", [wasser] * len(f), (0.0, 1.0)))
            continue
        farbe = tuple(srgb(faktor[k]) for k in range(3))
        heben = 0.008 if stoffname == "Spaene" else 0.0        # flache Späne: nicht in einer Ebene mit dem Boden
        if heben:
            punkte = list(punkte)
            for i in f:
                if punkte[i].z < 0.001:
                    punkte[i] = punkte[i] + Vector((0, 0, heben))
        n = normale(punkte, f)
        uv = art_uv(punkte, f, bs.bibliothek_schicht(stoffname), float(bs.materialart(stoffname)), n)
        flaechen.append(Flaeche(f, "Farben", [farbe] * len(f), uv))
    benutzt = sorted({i for fl in flaechen for i in fl.ecken})
    neu = {alt: k for k, alt in enumerate(benutzt)}
    for fl in flaechen:
        fl.ecken = [neu[i] for i in fl.ecken]
    return [punkte[i] for i in benutzt], flaechen


def material_holen(name):
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    m.use_backface_culling = False
    p = m.node_tree.nodes.get("Principled BSDF")
    p.inputs["Metallic"].default_value = 0.0
    if name == "Farben":
        p.inputs["Roughness"].default_value = 0.9
        p.inputs["Base Color"].default_value = (1.0, 1.0, 1.0, 1.0)
        ecke = m.node_tree.nodes.new("ShaderNodeVertexColor")
        ecke.layer_name = "Farbe"
        gamma = m.node_tree.nodes.new("ShaderNodeGamma")
        gamma.inputs["Gamma"].default_value = 2.2
        m.node_tree.links.new(ecke.outputs["Color"], gamma.inputs["Color"])
        m.node_tree.links.new(gamma.outputs["Color"], p.inputs["Base Color"])
        return m
    if name == "Glut":                                      # wie der Glutstoff der Schmiedehäuser
        p.inputs["Base Color"].default_value = (0.62, 0.092, 0.008, 1.0)
        p.inputs["Roughness"].default_value = 0.35
        p.inputs["Emission Color"].default_value = (1.0, 0.1483871, 0.012903226, 1.0)
        p.inputs["Emission Strength"].default_value = 1.364
        return m
    stoff = next(v for v in M.EIGENE.values() if v[0] == name)
    farbe = tuple(linear(c / 255.0) for c in stoff[1])
    p.inputs["Base Color"].default_value = (*farbe, 1.0)
    p.inputs["Roughness"].default_value = stoff[2]
    return m


def netz_anlegen(name, punkte, flaechen):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(p) for p in punkte], [], [fl.ecken for fl in flaechen])
    me.validate(verbose=False)
    assert len(me.polygons) == len(flaechen), (name, len(me.polygons), len(flaechen))
    stoffe = ["Farben"] + sorted({fl.stoff for fl in flaechen} - {"Farben"})
    stoffe = [s for s in stoffe if any(fl.stoff == s for fl in flaechen)]
    for s in stoffe:
        me.materials.append(material_holen(s))
    me.polygons.foreach_set("material_index", [stoffe.index(fl.stoff) for fl in flaechen])
    me.polygons.foreach_set("use_smooth", [fl.glatt for fl in flaechen])
    uv = me.uv_layers.new(name="Art")
    uv.data.foreach_set("uv", [w for fl in flaechen for _ in fl.ecken for w in fl.uv])
    farbe = me.color_attributes.new("Farbe", "BYTE_COLOR", "CORNER")
    farbe.data.foreach_set("color", [w for fl in flaechen for c in fl.farben for w in (*c, 1.0)])
    me.color_attributes.active_color = farbe
    me.color_attributes.render_color_index = 0
    me.update()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    return o


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    roh = os.path.abspath(args[0])
    ziel = os.path.abspath(args[1]) if len(args) > 1 else os.path.join(MODELLE, "props", "hof_schmied.glb")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    netze = []
    for name in M.STUECKE:
        for fern in (False, True):
            voll = name + ("_Fern" if fern else "")
            if fern and M.STUECKE[name][2] == 0:
                continue
            if not fern and name in M.UEBERNOMMEN:
                netze.append((voll, aus_vorlage(name)))
            else:
                netze.append((voll, aus_rohteil(voll, os.path.join(roh, voll + ".glb"), fern)))
    objekte = [netz_anlegen(voll, *teile) for voll, teile in netze]
    for o in bpy.context.scene.objects:
        o.select_set(o in objekte)
    os.makedirs(os.path.dirname(ziel), exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=ziel, export_format="GLB", use_selection=True, export_yup=True, export_apply=True,
                              export_extras=False, export_normals=True, export_texcoords=True, export_animations=False,
                              export_skins=False, export_morph=False, export_lights=False, export_cameras=False,
                              export_image_format="NONE", export_vertex_color="ACTIVE", export_all_vertex_colors=False)
    for o in objekte:
        print("[bau] %-22s %5d Dreiecke, Stoffe %s" % (o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), [m.name for m in o.data.materials]))
    print("[bau] geschrieben", os.path.relpath(ziel, WURZEL), os.path.getsize(ziel), "Byte")


main()
