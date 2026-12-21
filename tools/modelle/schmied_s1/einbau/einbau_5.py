"""Blender 5.2, Aufruf nach schmied.py mit -- Rohordner und neuem Ausgabeordner."""
from pathlib import Path
import bpy,sys,json,numpy as np,math
from mathutils import Vector,Quaternion
from mathutils.bvhtree import BVHTree
from collections import defaultdict
hier=Path(__file__).resolve().parent
sys.path.insert(0,str(hier))
import netz_5 as netz
spiel=hier.parents[3]/'game'
roh,aus=map(Path,sys.argv[-2:]);aus.mkdir()
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
s=bpy.context.scene
def neu(name,d=None):
 o=bpy.data.objects.new(name,d);s.collection.objects.link(o);return o
netz.neu=neu
farben={'Stein':(0,(1.28,1.24,1.18)),'Sand':(9,(.39,.46,.58)),'Kalk':(2,(1.64,1.49,1.24)),'Eiche':(4,(.34,.31,.32)),'Honig':(4,(.91,.91,.94)),'Torholz':(5,(.88,.65,.49)),'Dielen':(5,(1.12,1.19,1.21)),'Pflaster':(12,(1.58,1.48,1.35)),'Ton':(6,(.79,.71,.67)),'Brand':(6,(.64,.59,.56)),'Ziegel':(10,(.92,.84,.83)),'Gruen':(4,(.155,.73,.77)),'Gruenhell':(4,(.22,.96,1.04)),'Eisen':(-1,(.044,.041,.039)),'Messing':(-1,(.64,.32,.068)),'Fenster':(-1,(.109,.162,.178)),'Glut':(-1,(.62,.092,.008)),'Russ':(-1,(.023,.014,.011)),'Hausfarbe':(-1,(.021,.151,.142))}
farben.update(Schild=(-1,(.22,.19,.16)),Hanf=(-1,(.53,.342,.143)))
netz.farben=farben
def stapel(name):
 im=bpy.data.images.load(str(spiel/'assets/texturen/modelle'/('relief_'+name+'.webp')))
 im.alpha_mode='CHANNEL_PACKED';im.colorspace_settings.name='Non-Color'
 assert tuple(im.size)==(1024,13312)
 a=np.empty(1024*13312*4,'f');im.pixels.foreach_get(a)
 return a.reshape(13,512,2,512,2,4).mean((2,4))[::-1]
F=stapel('farbe_hoehe');N=stapel('normal_rauheit_ao')
def bild(name,p):
 datei=aus/(name+'.png')
 p=p.reshape(256,2,256,2,3).mean((1,3))
 im=bpy.data.images.new(name,256,256,alpha=False);im.colorspace_settings.name='Non-Color'
 a=np.ones((256,256,4),'f');a[:,:,:3]=np.clip(p,0,1)
 im.pixels.foreach_set(a.ravel());im.filepath_raw=str(datei);im.file_format='PNG';im.save()
 t=bpy.data.images.load(str(datei));t.colorspace_settings.name='Non-Color' if name.startswith('N_') else 'sRGB'
 return t
norm={}
def material(m,i,ton):
 # Eigene Namen vermeiden eine zweite Belegung mit der allgemeinen Materialbibliothek.
 name='Schmied_'+m if m in ('Ton','Brand','Eiche','Honig','Dielen','Torholz','Stein','Kalk','Ziegel','Sand','Hanf') else m
 ma=bpy.data.materials.new(name);ma.use_nodes=True
 nt=ma.node_tree;p=nt.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*ton,1)
 p.inputs['Roughness'].default_value=.82
 if i>=0:
  rgb=F[i,:,:,:3];ao=N[i,:,:,3:]
  c=np.where(rgb<.04045,rgb/12.92,((rgb+.055)/1.055)**2.4)*ton*(.68+.32*ao)
  if m=="Sand":
   # Quader aus eigener Schicht, mittlere lineare Fassadenfarbe um 54 % abgedunkelt.
   stein=F[0,:,:,:3]
   stein=np.where(stein<.04045,stein/12.92,((stein+.055)/1.055)**2.4)*farben["Stein"][1]*(.68+.32*N[0,:,:,3:])
   grau=c.mean(axis=2,keepdims=True)
   c=(.26+.74*grau/grau.mean())*.46*stein.mean(axis=(0,1))
   # Lineare Daten für StandardMaterial3D, Rot Höhe, Grün Umgebungsverdeckung.
   h=F[i,:,:,3:]
   bild('schmied_s1_relief',np.concatenate((h,ao,np.zeros_like(h)),axis=2))
  c=np.where(c<.0031308,12.92*c,1.055*c**(1/2.4)-.055)
  t=nt.nodes.new('ShaderNodeTexImage');t.image=bild('F_'+m,c)
  nt.links.new(t.outputs[0],p.inputs['Base Color'])
  if i not in norm:
   xy=N[i,:,:,:2]*2-1;z=np.sqrt(np.clip(1-(xy**2).sum(2,keepdims=True),0,1))
   norm[i]=bild('N_'+str(i),np.concatenate((xy,z),axis=-1)*.5+.5)
  t=nt.nodes.new('ShaderNodeTexImage');t.image=norm[i];u=nt.nodes.new('ShaderNodeNormalMap')
  nt.links.new(t.outputs[0],u.inputs[1]);nt.links.new(u.outputs[0],p.inputs['Normal'])
 if m in ('Eisen','Messing'):p.inputs['Metallic'].default_value=.57
 if m in ('Fenster','Glut'):
  p.inputs['Emission Color'].default_value=(*ton,1);p.inputs['Emission Strength'].default_value=2.2 if m=='Glut' else .32
  p.inputs['Roughness'].default_value=.35
 return ma
netz.mat={m:material(m,*a) for m,a in farben.items()}
teile=json.loads((roh/'teile.json').read_text())
off=np.array([-2.55,-1.45,.30]);sam=defaultdict(list);waende=[];zahl=0
for i in range(0,len(teile),100):
 p=roh/('s%04d'%i);d=json.loads(p.with_suffix('.json').read_bytes())
 assert d['ok'] and not d['boolean_approximate']
 for name,P,N,F in netz.daten(p.with_suffix('.glb')):
  a,g,m,l=teile[name];pr=d['parts'][name];zahl+=1
  assert pr['watertight'] and pr['consistent_winding'] and not pr['degenerate_faces'],name
  assert max(abs(P.min(0)-pr['bbox_min']))<.00002 and max(abs(P.max(0)-pr['bbox_max']))<.00002,name
  if m in ('Gruen','Gruenhell'):m='Hausfarbe' if m=='Gruen' else 'Honig'
  if g in ('Gefache','Gewand'):waende.append(BVHTree.FromPolygons(P.tolist(),F.tolist(),all_triangles=True))
  if a!='Kulisse':assert (abs(P[:,:2]+off[:2])<[8,7]).all(),(g,P.min(0),P.max(0))
  # Das Spiel sucht flache nach oben gerichtete Glut. Nur die obere Sculta-Fläche trägt dieses Material.
  if m=='Glut':
   deck=N[F,2].mean(1)>.98
   assert deck.sum()==2
   sam[a,g,l].append((P+off,F[~deck],netz.uv(P,N,'Russ',g,0),'Russ'));F=F[deck]
  sam[a,g,l].append((P+off,F,netz.uv(P,N,m,g,int(name[1:])),m))
assert zahl==len(teile)
strahlen=0
for x,y,z,d,B,H,T in json.loads((roh/'fenster.json').read_text()):
 a=math.radians(d);u=Vector((math.cos(a),math.sin(a),0));v=Vector((-u.y,u.x,0))
 for dx,dz,trifft in [(0,0,0),(.49,0,0),(-.49,0,0),(0,.49,0),(0,-.49,0),(.51,0,1),(-.51,0,1),(0,.51,1),(0,-.51,1)]:
  punkt=Vector((x,y,z+dz*H))+dx*B*u
  for e in [-1,1]:
   treffer=[r.ray_cast(punkt-v*.27*e,v*e,.54)[3] for r in waende];werte=[i for i in treffer if i!=None]
   assert bool(werte)==trifft and (not werte or abs(min(werte)-(.27-T/2))<.00005),(punkt,werte,trifft)
   strahlen+=1
print('PRUEFUNG',zahl,strahlen,flush=True)
def glb(p):
 b=p.read_bytes();return json.loads(b[20:20+int.from_bytes(b[12:16],'little')])
alt=glb(spiel/'assets/modelle/innen/schmied_innen.glb')
def speichern(name,obs):
 for ob in s.objects:ob.select_set(ob in obs)
 bpy.ops.export_scene.gltf(filepath=str(aus/(name+'.glb')),export_format='GLB',use_selection=True,export_extras=True,export_image_format='AUTO',export_tangents=True,export_yup=True)
def bauen():
 gruppen=defaultdict(list);obs={}
 for (a,g,l),arr in sam.items():
  if a=='Kulisse':continue
  if g in ('Ausleger','Wappen','Fahne','Remise','Zaun'):k={'Remise':'Stufe1','Zaun':'Stufe1'}.get(g,g)
  elif g in ('Holztuer','Bedienung_Karren_Hoftor','Tuer_Werk_Lager','Tuer_Lager_Werk','Decke_Lager','Decke_Werk','Glutbett','Rauchfang','Esse','Schlot','Haustuer','Aufzug','Ladeluke'):k=g
  elif g in ('Pfannen','Biber','Dach','Schalung','First','Ortgang'):k='Dach'
  elif g in ('Sockel','Grund'):k='Haus'
  elif g in ('Treppe','Balken','Belag','Sparren'):k='Ausbau_'+a
  else:k=a
  # Der gemeinsame Rumpf bleibt immer sichtbar. Nur die Zusatzteile wechseln.
  if l==2:k='FernDach'
  elif l==0 and k in ('Raum_Werk','Raum_Lager','Haustuer','Holztuer','Bedienung_Karren_Hoftor','Dach','Ladeluke'):
   k='Nahdetails'
  gruppen[k].extend(arr)
 for k,arr in gruppen.items():
  if k=='Wappen':
   # Ursprung auf der Angel. Die Ringe bewegen sich mit dem Schild.
   pivot=off+[-4.62,-4.81,3.63]
   obs[k]=netz.netz(k,[(p-pivot,f,u,m) for p,f,u,m in arr])
   obs[k].location=pivot
  else:obs[k]=netz.netz(k,arr)
 def anker(k,xyz,extra):
  ob=neu(k);obs[k]=ob;ob.location=xyz
  for field,val in extra.items():ob[field]=val
  return ob
 for k,p in [('Anker_Tuer',(-4.1,-5.25,.3)),('Anker_Karren',(-4.1,-6.3,0)),('Anker_Schornstein',(-2.95,1.29,10.65))]:anker(k,p,{'anker':True})
 obs['Stufe1']['zustand']=True
 for k in ('Geruest','Leerstand'):anker(k,(0,0,0),{'zustand':True,'sichtbar':False})
 for k in ('Decke_Werk','Holztuer','Bedienung_Karren_Hoftor','Haustuer','Glutbett','Rauchfang','Esse','Ausbau_Raum_Werk','Tuer_Werk_Lager'):obs[k].parent=obs['Raum_Werk']
 for k in ('Decke_Lager','Dach','Schlot','Ausbau_Raum_Lager','Tuer_Lager_Werk'):obs[k].parent=obs['Raum_Lager']
 for r in alt['nodes']:
  k=r['name'];ex=r.get('extras',{})
  if k.startswith('Tuer_'):
   for field,val in ex.items():obs[k][field]=val
  if 'mesh' in r or ex.get('stufe',1)>1:continue
  x,z,v=r.get('translation',(0,0,0));p=(x,-v,z)
  p={'Licht_1':(-.4,2.39,1.06),'Licht_3':(2.58,3.14,1.79),'Licht_4':(4.39,-2.23,1.79),'Licht_5':(.62,-3.14,1.79),'Licht_6':(2.98,-3.14,1.79),'Licht_7':(4.6,-1.48,4.88),'Licht_8':(-4.6,0,7.27),'Blick_Lager_0':(-2.7,-2.3,5.64),'Blick_Lager_R1':(.8,2.54,5.51)}.get(k,p)
  # Die Platte der Esse reicht von y=1,72 bis 3,26. Auf den beiden
  # vorderen Ecken neben der Kohle liegt je ein Werkstück (42 × 22 × 8 cm).
  platz={'Arbeit_1_Haemmern':-1,'Arbeit_2_Blasebalg':1}.get(k)
  if platz:p=(-.4+platz*1.30,1.435,.014)
  if k in ('Werkstueck_1','Werkstueck_2'):
   p=(-.4+(-.96 if k.endswith('_1') else .96),1.85,.829+.04)
  ob=anker(k,off+p,ex)
  x,y,z,w=r.get('rotation',(0,0,0,1));ob.rotation_mode='QUATERNION';ob.rotation_quaternion=Quaternion((w,x,-z,y))
  if platz:ob.rotation_quaternion=Quaternion((0,0,1),platz*math.atan2(.34,.415))
  if k in ('Blick_Lager_R1','Blick_Lager_0'):ob.rotation_quaternion=(Vector((-3.75,-1.4,3.9) if k.endswith('R1') else (3,.15,4.46))-Vector(p)).to_track_quat('Y','Z')
  ob.parent=obs['Raum_Lager' if 'Lager' in k or k in ('Licht_7','Licht_8') else 'Raum_Werk']
 speichern('schmied_s1',list(obs.values()))

bauen()
