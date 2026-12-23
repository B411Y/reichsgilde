"""Bogentor des Schmieds: Material, UV, Knoten und GLB mit Blender (nur -b), ET-5 (22.12.2026).
Aufruf: blender -b --factory-startup -P material_tor_1.py -- <Rohordner> <Texturdatei> <Ausgabeordner>
Texturdatei = die Textur der kleinen Eichentuer (eichentuer_eichentuer_textur.png), damit Tor und Tuer denselben Stoff haben.
UV, Aufraeumen und Einlesen kommen unveraendert aus material_tuer_2.py (Abschnitt 'UV je Teil' bis 'info')."""
import bpy, bmesh, sys, json, random
from pathlib import Path
import numpy as np
roh = Path(sys.argv[sys.argv.index('--') + 1]); tex = Path(sys.argv[sys.argv.index('--') + 2]); aus = Path(sys.argv[sys.argv.index('--') + 3]); aus.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
IM = bpy.data.images.load(str(tex)); IM.name = 'eichentuer_textur'; IM.pack()
def material(name, rau, metall):
    m = bpy.data.materials.new(name); m.use_nodes = True
    n = m.node_tree.nodes; b = next(x for x in n if x.type == 'BSDF_PRINCIPLED')
    t = n.new('ShaderNodeTexImage'); t.image = IM; t.interpolation = 'Linear'
    m.node_tree.links.new(t.outputs['Color'], b.inputs['Base Color'])
    b.inputs['Roughness'].default_value = rau; b.inputs['Metallic'].default_value = metall
    return m
MAT = {'Eiche': material('Eiche', 0.88, 0.0), 'Eisen': material('Eisen', 0.62, 0.22)}
quelle = (Path(__file__).resolve().parent / 'material_tuer_2.py').read_text(encoding='utf8')
exec(quelle[quelle.index('# ---------- UV je Teil'):quelle.index('info = {}')], globals())

info = {}
root = bpy.data.objects.new('Bogentor', None); bpy.context.scene.collection.objects.link(root)
for art, datei in (('Nah', 'tor'), ('Fern', 'tor_fern')):
    ob = einlesen(roh / (datei + '.glb'), art == 'Fern'); ob.name = f'Tor_{art}'; ob.data.name = f'Tor_{art}'; ob.parent = root
    ob.data.polygons.foreach_set('use_smooth', [False] * len(ob.data.polygons))
    bb = [ob.matrix_world @ __import__('mathutils').Vector(c) for c in ob.bound_box]
    info[ob.name] = dict(tris=dreiecke(ob), min=[round(min(v[i] for v in bb), 3) for i in range(3)], max=[round(max(v[i] for v in bb), 3) for i in range(3)])
bpy.ops.export_scene.gltf(filepath=str(aus / 'bogentor.glb'), export_format='GLB', export_apply=False, export_cameras=False, export_lights=False)
(aus / 'info.json').write_text(json.dumps(info, indent=1), encoding='utf8')
print('INFO', json.dumps(info))
