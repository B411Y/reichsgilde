"""CPU-Ansichten der exportierten GLBs. Schnitt per Nahgrenze der Kamera."""
import bpy,sys,math,json
from mathutils import Vector
from pathlib import Path
w=Path(__file__).resolve().parents[3]
m=w/'game/assets/modelle'
aus=Path(sys.argv[-2]);aus.mkdir()
alt=sys.argv[-1]=='alt'
def anfang():
 global s,cam
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.context.preferences.filepaths.save_version=0
 s=bpy.context.scene
 s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=6
 s.cycles.use_denoising=True;s.cycles.denoiser='OPENIMAGEDENOISE';s.cycles.denoising_use_gpu=False
 s.cycles.max_bounces=4;s.render.use_persistent_data=True
 s.render.resolution_percentage=100;s.render.resolution_x=1120;s.render.resolution_y=784
 s.view_settings.view_transform='AgX';s.view_settings.look='AgX - Medium High Contrast'
 s.world=bpy.data.worlds.new('Luft');s.world.use_nodes=True
 s.world.node_tree.nodes.get('Background').inputs[0].default_value=(.42,.51,.63,1)
 cam=neu('Blick',bpy.data.cameras.new('Kamera'));s.camera=cam
def neu(n,d):
 ob=bpy.data.objects.new(n,d);s.collection.objects.link(ob);return ob
def blick(ob,p,t):
 ob.location=p;ob.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler()
def licht(p,t,wert,breite,farbe=(1,.79,.57),art='AREA'):
 ob=neu('Licht',bpy.data.lights.new('Quelle',art));ob.data.energy=wert;ob.data.color=farbe
 if art=='AREA':ob.data.shape='DISK';ob.data.size=breite
 else:ob.data.angle=breite
 blick(ob,p,t);return ob
def bild(n,p,t,l=46,clip=.035):
 blick(cam,p,t);cam.data.clip_start=clip
 cam.data.type='PERSP' if l>0 else 'ORTHO'
 if l>0:cam.data.lens=l
 else:cam.data.ortho_scale=-l
 s.render.filepath=str(aus/(n+'.png'));bpy.ops.render.render(write_still=True)
def laden(p):
 bpy.ops.import_scene.gltf(filepath=str(p))
 for ob in s.objects:
  if ob.name.startswith(('Stufe2','Stufe3','Geruest','Leerstand','Schlot2','Einrichtung_')):ob.hide_render=True
 for ma in bpy.data.materials:
  if ma.name in ('Fenster','Glut','Hausfarbe') and ma.use_nodes:
   bs=ma.node_tree.nodes.get('Principled BSDF')
   if not bs:continue
   if ma.name=='Hausfarbe' and alt:bs.inputs['Base Color'].default_value=(.047,.18,.19,1)
   if ma.name=='Glut':
    bs.inputs['Emission Color'].default_value=(1,.18,.018,1);bs.inputs['Emission Strength'].default_value=3
anfang()
modell=aus.parent/'export_3/schmied_s1.glb'
laden(m/'gebaeude/schmied.glb' if alt else modell)
laden(modell.with_name('boden.glb'))
sonne=licht((-8,-10,13),(0,0,0),4,.13,art='SUN')
for n,p in [('Strasse',(7,-26,11)),('Ost',(28,5,12)),('Hof',(-9,27,13)),('West',(-28,-7,11))]:
 blick(sonne,(p[0]+p[1]*.6,p[1]-p[0]*.6,24),(0,0,0))
 bild(n,p,(-.25,-.2,4.52),35)
if not alt:
 blick(sonne,(-6,-9,10),(0,0,0))
 licht((-2,-3,2.4),(-2,1,1.3),315,3)
 licht((-2,-3,5.5),(-2,1,4.3),380,3)
 bild('Schnitt',(-.25,-25,5.46),(-.25,0,5.46),-17.35,23.1)
anfang()
laden(m/'innen/schmied_innen.glb' if alt else modell)
s.render.resolution_y=700;s.cycles.samples=8
off=Vector((0,0,0) if alt else (-2.55,-1.45,.30))
for ob in list(s.objects):
 if ob.name.startswith('Licht_') and ob.name!='Licht_2':
  p=ob.matrix_world.translation.copy()
  if ob.name=='Licht_1':licht(p+Vector((0,-.25,.25)),p+Vector((0,0,.8)),38,.6,(1,.19,.04))
  else:licht(p.lerp(off+Vector((0,0,p.z-off.z)),.07),off+Vector((0,0,p.z-off.z-.85)),180,1.16,(1,.87,.7))
for z in [2.91,5.96]:
 licht(off+Vector((-.9,0,z)),off+Vector((0,0,z-2)),192,3.2,(1,.86,.72))
 licht(off+Vector((1,1,z-1.6)),off+Vector((0,0,z+1)),165,2.8,(.78,.85,1))
for mat in bpy.data.materials:
 if mat.name=='Fenster' and mat.use_nodes:
  b=mat.node_tree.nodes.get('Principled BSDF')
  if b:b.inputs['Emission Color'].default_value=(1,.87,.68,1);b.inputs['Emission Strength'].default_value=3
s.view_settings.exposure=-.25
ziele={'Werk_0':(-.1,1.8,.85),'Werk_L2':(-3.4,-2.3,.8),'Werk_R1':(4,1.4,1),'Lager_0':(3.5,-.4,4.35),'Lager_L1':(-4.2,.9,4.55)}
for n in ('Werk_0','Werk_L2','Werk_R1','Lager_0','Lager_L1'):
 ob=bpy.data.objects['Blick_'+n];p=ob.matrix_world.translation
 bild(n,p,Vector(ziele[n])+off,20.9)
