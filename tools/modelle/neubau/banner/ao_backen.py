"""Blender (headless): backt die Verdeckung (AO) nur fuer Schmuck_Wappenwand eines GLB in eine Zelle (feine Aufloesung, 4-fach) und legt die
rohe Karte als .npy ab (Zeile 0 = oben, Zellkoordinaten). Verdecker wie beim Bau der Stube: Raum, Fensterseiten, Decke, Schmuck_Set,
Herd_Set, Vorrat_Set, Esstisch_Set, Schmuck_Wandbehang (Einrichtung und Gegenstaende bleiben aus, Glas auch).
Aufruf: blender -b --factory-startup --python ao_backen.py -- <glb> <ausgabe.npy> <zelle=512> <Spalte> <Zeile_von_oben>"""
import bpy, sys, math, numpy as np
a=sys.argv[sys.argv.index('--')+1:]
glb,aus,zelle,spalte,zeile=a[0],a[1],int(a[2]),int(a[3]),int(a[4])
UE=4; fein=zelle*UE
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=glb)
VERDECKER=('Raum','Fensterseiten','Decke','Schmuck_Set','Herd_Set','Vorrat_Set','Esstisch_Set','Schmuck_Wandbehang')
ziel=[o for o in bpy.data.objects if o.type=='MESH' and o.name.startswith('Schmuck_Wappenwand')]
assert len(ziel)==1,[o.name for o in bpy.data.objects]
w=ziel[0]
print('UV-Ebenen',[l.name for l in w.data.uv_layers],'Stoffe',[m.name for m in w.data.materials])
# UV2 = zweite Ebene; Zellkoordinaten (oben = 0): u*4-Spalte, v_gltf*4-Zeile ; Blender: v = 1 - v_gltf
uv2=w.data.uv_layers[1]; uv2.name='UV2'
for d in uv2.data:
    u,vb=d.uv[0],d.uv[1]; vg=1-vb
    d.uv=((u*4-spalte),(1-((vg*4)-zeile)))      # v in Zelle, Blender-Richtung (von unten): 1 - (v_top in Zelle)
w.data.uv_layers.active=uv2
for o in bpy.data.objects:
    if o.type=='MESH':
        o.hide_render = not (o is w or any(o.name.startswith(n) for n in VERDECKER))
bild=bpy.data.images.new('AO-Zelle',fein,fein,alpha=False); bild.colorspace_settings.name='Non-Color'; bild.generated_color=(1,1,1,1)
for m in w.data.materials:
    m.use_nodes=True
    n=m.node_tree.nodes.new('ShaderNodeTexImage'); n.name='AO-Ziel'; n.image=bild; m.node_tree.nodes.active=n
sz=bpy.context.scene
sz.render.engine='CYCLES'; sz.cycles.device='CPU'; sz.cycles.samples=96
sz.render.bake.margin=0; sz.render.bake.use_clear=False
if sz.world is None: sz.world=bpy.data.worlds.new('Welt')
sz.world.light_settings.distance=1.1
bpy.ops.object.select_all(action='DESELECT'); w.select_set(True); bpy.context.view_layer.objects.active=w
bpy.ops.object.bake(type='AO',uv_layer='UV2')
f=np.empty(fein*fein*4,dtype=np.float32); bild.pixels.foreach_get(f)
g=f.reshape(fein,fein,4)[...,0][::-1].copy()        # Zeile 0 = oben
np.save(aus,g)
print('AOBAKE fertig',aus,float(g.min()),float(g.mean()))
