"""Schmiede (Stufe 2): CPU-Sichten für die Sichtung (Cycles, nur CPU). Keine Blender-Datei.
Aufruf: blender -b --factory-startup -t 6 --python-exit-code 1 -P sicht_s2.py -- <s1.glb> <s2.glb> <boden.glb> <schild.png> <neuer Ordner> vergleich|fern|nah|innen
Koordinaten in Blender: Spiel (X,Y,Z) -> (X,-Z,Y); Straße bei -y, Osten bei +x."""
import bpy,sys,math
from pathlib import Path
from mathutils import Vector
s1,s2,boden,schild,aus,teil=sys.argv[sys.argv.index('--')+1:]
aus=Path(aus);aus.mkdir()
NAH={'Nahdetails','Ausbau_Raum_Werk','Ausbau_Raum_Lager','Decke_Werk','Decke_Lager','Tuer_Werk_Lager','Tuer_Lager_Werk','Esse','Glutbett','Rauchfang'}

def szene_neu(glb,modus,gekauft=False,boden_an=True,an=()):
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.context.preferences.filepaths.save_version=0
 s=bpy.context.scene
 s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=24;s.cycles.max_bounces=5
 s.cycles.use_denoising=True;s.cycles.denoiser='OPENIMAGEDENOISE';s.cycles.denoising_use_gpu=False
 s.render.threads_mode='FIXED';s.render.threads=6;s.render.resolution_percentage=100
 s.view_settings.view_transform='AgX';s.view_settings.look='AgX - Medium High Contrast'
 s.world=bpy.data.worlds.new('Himmel');s.world.use_nodes=True
 s.world.node_tree.nodes.get('Background').inputs[0].default_value=(.51,.60,.74,1)
 s.world.node_tree.nodes.get('Background').inputs[1].default_value=.9
 vorher=set(bpy.data.objects)
 bpy.ops.import_scene.gltf(filepath=glb)
 modell=[o for o in bpy.data.objects if o not in vorher]
 if boden_an:bpy.ops.import_scene.gltf(filepath=boden)
 if 'Schild' in bpy.data.materials:
  nt=bpy.data.materials['Schild'].node_tree
  tex=nt.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(schild)
  nt.links.new(tex.outputs[0],next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'])
 if 'Hausfarbe' in bpy.data.materials:
  next(n for n in bpy.data.materials['Hausfarbe'].node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(.45,.033,.022,1)
 for o in modell:
  k=o.name.split('.')[0];aus_=False
  innen=k.startswith(('Einrichtung_','Bedienung_')) and k!='Bedienung_Karren_Hoftor' or k=='Grundausstattung'
  if k in ('Geruest','Leerstand'):aus_=True
  if modus in ('nah','fern') and innen:aus_=True
  if modus=='nah' and k=='FernDach':aus_=True
  if modus=='fern' and (k in NAH or k=='Schleifbock'):aus_=True
  if modus=='innen':
   if k in ('FernDach','Wappen','Fahne'):aus_=True
   if k.startswith('Einrichtung_') and not gekauft:aus_=True
   if k=='Holztuer' and gekauft:aus_=True
  if k in an:aus_=False
  if o.type=='MESH':o.hide_render=aus_
 return s,modell

def objekt(s,name,daten):
 ob=bpy.data.objects.new(name,daten);s.collection.objects.link(ob);return ob

def blick(ob,von,nach):
 ob.location=von;ob.rotation_euler=(Vector(nach)-Vector(von)).to_track_quat('-Z','Y').to_euler()

def sonne(s,az=-35,el=48,kraft=3.6):
 ob=objekt(s,'Sonne',bpy.data.lights.new('Sonne','SUN'));ob.data.energy=kraft;ob.data.color=(1,.88,.74);ob.data.angle=.1
 a=math.radians(az);e=math.radians(el)
 blick(ob,(30*math.cos(e)*math.sin(a),-30*math.cos(e)*math.cos(a),30*math.sin(e)),(0,0,0))

def flaeche(s,ort,ziel,kraft,groesse,farbe=(1,.86,.7)):
 ob=objekt(s,'Flaeche',bpy.data.lights.new('Flaeche','AREA'));ob.data.energy=kraft;ob.data.size=groesse;ob.data.color=farbe
 blick(ob,ort,ziel);return ob

def punkt(s,ort,kraft,farbe=(1,.8,.6),r=.3):
 ob=objekt(s,'Punkt',bpy.data.lights.new('Punkt','POINT'));ob.data.energy=kraft;ob.data.color=farbe;ob.data.shadow_soft_size=r;ob.location=ort

def kamera(s,von,nach,lens=None,ortho=None,b=1600,h=1000):
 cam=objekt(s,'Kamera',bpy.data.cameras.new('Kamera'));cam.data.clip_start=.05;cam.data.clip_end=400
 if ortho:cam.data.type='ORTHO';cam.data.ortho_scale=ortho
 else:cam.data.lens=lens
 blick(cam,von,nach);s.camera=cam;s.render.resolution_x=b;s.render.resolution_y=h;return cam

def foto(s,name):
 p=aus/(name+'.png')
 if p.exists():raise FileExistsError(p)
 s.render.filepath=str(p);bpy.ops.render.render(write_still=True)

def figuren(s,modell):
 """Platzhalter (Säule mit Kopf) auf den Arbeitsplätzen, Blickrichtung als Nase."""
 m=bpy.data.materials.new('Figur');m.use_nodes=True
 next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(.15,.35,.25,1)
 for o in modell:
  if o.name.startswith('Arbeit_'):
   p=o.matrix_world.translation;v=o.matrix_world.to_3x3()@Vector((0,1,0))
   bpy.ops.mesh.primitive_cylinder_add(radius=.18,depth=1.5,location=(p.x,p.y,p.z+.75));bpy.context.object.data.materials.append(m)
   bpy.ops.mesh.primitive_uv_sphere_add(radius=.13,location=(p.x,p.y,p.z+1.62));bpy.context.object.data.materials.append(m)
   bpy.ops.mesh.primitive_cube_add(size=.08,location=(p.x+v.x*.18,p.y+v.y*.18,p.z+1.62));bpy.context.object.data.materials.append(m)
 # Werkstücke als kleine orange Klötze (42 x 22 x 8 cm wie Platz 1 und 2), um die Reichweite zu zeigen.
 w=bpy.data.materials.new('Werkstueck');w.use_nodes=True
 next(n for n in w.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(.9,.35,.05,1)
 for o in modell:
  if o.name.startswith('Werkstueck_'):
   bpy.ops.mesh.primitive_cube_add(size=1,location=o.matrix_world.translation);bpy.context.object.scale=(.42,.22,.08);bpy.context.object.data.materials.append(w)

def zoom50(s,az,px):
 """Orthografische Spielkamera, 40° Neigung. Bildausschnitt 640 px = 29,6 m, also 21,6 px/m wie 1920 px bei Kameragröße 50 (16:9)."""
 a=math.radians(az);e=math.radians(40);z=Vector((1.0,-.8,3.6))
 d=Vector((math.cos(e)*math.sin(a),-math.cos(e)*math.cos(a),math.sin(e)))
 kamera(s,z+60*d,z,ortho=29.6,b=640//px,h=400//px)

if teil=='vergleich':
 for st,glb in (('S1',s1),('S2',s2)):
  s,_=szene_neu(glb,'nah');sonne(s)
  for name,von,nach in [('Vorn',(0,-40,5.2),(0,0,5.2)),('Hinten',(0,40,5.2),(0,0,5.2)),('Ost',(40,0,5.2),(0,0,5.2)),('West',(-40,0,5.2),(0,0,5.2))]:
   kamera(s,von,nach,ortho=19.5);foto(s,name+'_'+st)
  kamera(s,(16,-19,8.5),(0.5,-1.5,3.4),lens=30);foto(s,'Strassenschraege_'+st)
elif teil=='fern':
 for st,glb in (('S1',s1),('S2',s2)):
  s,_=szene_neu(glb,'fern');sonne(s)
  for az,seite in ((45,'rechts'),(-45,'links')):
   for px in (1,2,3):
    zoom50(s,az,px);foto(s,f'Zoom50_{seite}_px{px}_{st}')
elif teil=='nah':
 s,modell=szene_neu(s2,'nah');sonne(s)
 figuren(s,modell)
 for name,von,nach,lens in [('Quergiebel',(9.5,-12.5,3.2),(5.0,-4.6,2.6),40),('Gaube',(3.5,-13.5,4.5),(.45,-4.0,7.9),50),
                            ('Nebentor_Schleifbock',(6.4,-8.6,1.7),(5.3,-3.4,.9),35),('Ecke_Quader',(9.4,-6.6,1.6),(7.35,-4.6,1.4),40),
                            ('Tor_aussen',(-3.4,-10.5,2.0),(-4.1,-4.9,1.9),40),('Luke_Rolle_Seil',(1.2,-10.2,4.0),(-2.0,-6.0,4.9),45),
                            ('Schild',(-10.6,-10.4,2.6),(-7.17,-6.3,3.75),45),('Fluegel_Rueckseite',(10,8,4.0),(4.8,-1.5,2.0),30),
                            ('Westanschluss_Knaggen',(6.0,-8.5,2.2),(2.3,-4.2,3.1),40)]:
  kamera(s,von,nach,lens=lens);foto(s,name)
elif teil=='innen':
 for gekauft in (False,True):
  s,modell=szene_neu(s2,'innen',gekauft,False);sonne(s,kraft=2.2)
  s.world.node_tree.nodes.get('Background').inputs[1].default_value=.5
  figuren(s,modell)
  for p in [(-4.5,-2.0,2.9),(-1.5,-2.0,2.9),(1.0,-1.0,2.9),(4.6,-2.6,2.3),(4.6,.4,2.3),(-2.5,-1.0,5.6),(.5,-1.0,5.6)]:punkt(s,p,260)
  punkt(s,(-2.95,1.05,1.6),120,(1,.45,.15))
  z='gekauft' if gekauft else 'grund'
  kamera(s,(-6.6,-4.4,2.4),(2.0,0.6,.9),lens=18);foto(s,'Werkraum_'+z)
  kamera(s,(-.5,-.8,2.3),(5.6,-3.0,.8),lens=22);foto(s,'Platz3_Durchgang_'+z)
  if gekauft:
   kamera(s,(6.9,.9,2.1),(3.6,-4.3,.6),lens=20);foto(s,'Fluegel_innen_gekauft')
   kamera(s,(-.4,-4.2,6.2),(-5.0,.6,4.0),lens=20);foto(s,'Lager_gekauft')
   kamera(s,(.8,-3.9,2.4),(-6.2,0,1.6),lens=20);foto(s,'Treppe_Tor_innen')
   kamera(s,(1.7,1.3,1.6),(-1.2,-4.6,1.7),lens=22);foto(s,'Werkbank_Gussformen')
elif teil=='grundriss':
 s,modell=szene_neu(s2,'innen',True,True);sonne(s,el=70,kraft=2.8)
 bpy.data.objects['Sonne'].data.use_shadow=False
 figuren(s,modell)
 def platte(name,x0,x1,y0,y1,z,farbe):
  m=bpy.data.materials.new(name);m.use_nodes=True
  bs=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED');bs.inputs['Base Color'].default_value=(*farbe,1);bs.inputs['Emission Color'].default_value=(*farbe,1);bs.inputs['Emission Strength'].default_value=.6
  bpy.ops.mesh.primitive_cube_add(size=1,location=((x0+x1)/2,(y0+y1)/2,z));o=bpy.context.object;o.scale=(x1-x0,y1-y0,.02);o.data.materials.append(m)
 off=(-2.55,-1.45)
 X0,X1,Y0,Y1=6.60,9.40,.85,2.70
 platte('S3',X0+off[0],X1+off[0],Y0+off[1],Y1+off[1],.33,(.95,.45,.08))
 platte('S3_Bedien',X0+off[0],X1+off[0],-.35+off[1],Y0+off[1],.33,(.95,.8,.4))
 platte('S3_Abzug',8.5-.65+off[0],8.5+.65+off[0],2.05-.6+off[1],2.05+.6+off[1],.36,(.6,.1,.02))
 platte('Halt_Tuer',-4.25,-3.95,-5.40,-5.10,.33,(.9,.1,.1))
 platte('Halt_Karren',-4.40,-3.80,-6.60,-6.00,.02,(.1,.2,.9))
 cam=kamera(s,(0,0,1.6),(0,0,-1),ortho=17.5,b=1500,h=1400);cam.data.clip_start=.01
 foto(s,'Grundriss_EG')
elif teil=='schnitt':
 # Ortho-Schnitte über die vordere Clipping-Ebene: Hauptzug mit Treppe (x=-3,0) und Flügel mit Westanschluss (y=-1,5).
 s,modell=szene_neu(s2,'innen',False,False);sonne(s,kraft=2.6)
 bpy.data.objects['Sonne'].data.use_shadow=False
 for p in [(-4.5,-1.0,2.0),(-2.0,1.0,2.0),(-4.5,-1.0,5.5),(4.8,-1.5,1.8)]:punkt(s,p,180)
 cam=kamera(s,(30,-1.45,4.6),(0,-1.45,4.6),ortho=13.5,b=1500,h=1300);cam.data.clip_start=33.0
 foto(s,'Schnitt_Treppe_Hauptzug')
 cam=kamera(s,(1.6,-30,3.0),(1.6,0,3.0),ortho=12.0,b=1600,h=1000);cam.data.clip_start=28.5
 foto(s,'Schnitt_Fluegel_Westanschluss')
elif teil=='zustaende':
 # Gerüst und Leerstand einzeln (Außenansicht), je mit der gleichen Kamera wie ohne.
 for k,ansichten in (('Geruest',[('Quergiebel',(9.5,-12.5,3.2),(5.0,-4.6,2.6),40),('Strassenschraege',(16,-19,8.5),(0.5,-1.5,3.4),30)]),
                     ('Leerstand',[('Vorn',(0,-40,5.2),(0,0,5.2),None),('Strassenschraege',(16,-19,8.5),(0.5,-1.5,3.4),30),('Ost',(40,0,5.2),(0,0,5.2),None)])):
  s,_=szene_neu(s2,'nah',an=(k,));sonne(s)
  for name,von,nach,lens in ansichten:
   if lens:kamera(s,von,nach,lens=lens)
   else:kamera(s,von,nach,ortho=19.5)
   foto(s,k+'_'+name)
elif teil=='kauf':
 # Jede gekaufte Einrichtung einzeln: vorher (Grundausstattung) und nachher, gleiche Kamera.
 ziele=[('Einrichtung_Werkzeug1',(-.5,-2.4,1.9),(-.55,-4.6,1.55)),('Einrichtung_Werkzeug2',(-.4,-2.6,2.0),(-.7,-4.2,1.05)),
        ('Einrichtung_Blasebalg',(-.3,-.9,1.9),(-.7,1.5,.9)),('Einrichtung_Loeschfass',(.4,-1.1,1.9),(.75,1.4,.6)),
        ('Einrichtung_Schuerzen',(-.2,-.6,1.9),(1.93,.8,1.5)),('Einrichtung_Eisentuer',(-4.0,-1.3,1.8),(-5.06,1.95,1.2)),
        ('Einrichtung_Regale',(-.6,-1.6,5.2),(-.65,1.7,4.2))]
 for vorher in (True,False):
  s,modell=szene_neu(s2,'innen',False,False)
  sonne(s,kraft=2.2);s.world.node_tree.nodes.get('Background').inputs[1].default_value=.5
  for p in [(-4.5,-2.0,2.9),(-1.5,-2.0,2.9),(1.0,-1.0,2.9),(4.6,-2.6,2.3),(4.6,.4,2.3),(-2.5,-1.0,5.6),(.5,-1.0,5.6)]:punkt(s,p,260)
  punkt(s,(-2.95,1.05,1.6),120,(1,.45,.15))
  s.render.resolution_percentage=60
  for k,von,nach in ziele:
   for o in modell:
    n=o.name.split('.')[0]
    if o.type=='MESH' and n.startswith('Einrichtung_'):o.hide_render=vorher or n!=k
    if o.type=='MESH' and n=='Holztuer':o.hide_render=not vorher and k=='Einrichtung_Eisentuer'
   kamera(s,von,nach,lens=22);foto(s,k[12:]+('_vorher' if vorher else '_gekauft'))
elif teil=='detail':
 s,modell=szene_neu(s2,'nah');sonne(s)
 for name,von,nach,lens in [('Knagge_nah',(5.2,-7.4,3.2),(2.3,-3.9,3.75),35),('Giebelfenster_nah',(5.6,-7.6,3.6),(4.8,-4.6,3.6),45),
                            ('Gaubendach_nah',(1.6,-8.6,8.6),(.45,-4.0,8.5),45),('Ostfenster_Ecke',(10.4,-6.2,1.9),(7.35,-3.4,1.6),35),
                            ('Nebentorstufen_rechts',(7.4,-7.4,1.0),(6.0,-5.0,.2),35)]:
  kamera(s,von,nach,lens=lens);foto(s,name)
 s,modell=szene_neu(s2,'innen',True,False);sonne(s,kraft=2.2)
 s.world.node_tree.nodes.get('Background').inputs[1].default_value=.5
 figuren(s,modell)
 for p in [(4.6,-2.6,2.3),(4.6,.4,2.3),(6.4,-1.0,2.3),(1.0,-1.0,2.9)]:punkt(s,p,260)
 kamera(s,(4.6,.9,1.8),(5.0,-4.4,1.0),lens=22);foto(s,'Tor_innen')
 kamera(s,(3.9,-1.2,2.4),(5.4,-2.9,.5),lens=24);foto(s,'Schleifplatz_Ablage')
 kamera(s,(4.6,.6,1.9),(4.8,-4.6,3.3),lens=22);foto(s,'Giebelfenster_innen')
