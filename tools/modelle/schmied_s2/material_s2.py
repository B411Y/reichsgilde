"""Schmiede (Stufe 2), Blender 5.2: Materialien, UVs, Knoten und Anker nach schmied_s1/nachtrag5_1/material_n5.py.
Aufruf: blender -b --factory-startup -t 6 --python-exit-code 1 -P material_s2.py -- <Rohordner aus bau_s2.py> <neuer Ausgabeordner>
Schreibt schmied_s2.glb (Nah- und Fernfassung in einer Datei) und die Kontrollbilder der Texturen."""
from pathlib import Path
import bpy,sys,json,numpy as np,math
from mathutils import Vector,Quaternion
from collections import defaultdict
hier=Path(__file__).resolve().parent
sys.path.insert(0,str(hier.parent/"schmied_s1"/"einbau"))
import netz_5 as netz
spiel=hier.parents[2]/'game'
roh,aus=map(Path,sys.argv[-2:])
aus.mkdir()
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
s=bpy.context.scene
def neu(name,d=None):
 o=bpy.data.objects.new(name,d);s.collection.objects.link(o);return o
netz.neu=neu
farben={'Stein':(0,(1.28,1.24,1.18)),'Sand':(9,(.39,.46,.58)),'Kalk':(2,(1.64,1.49,1.24)),'Eiche':(4,(.34,.31,.32)),'Honig':(4,(.91,.91,.94)),'Torholz':(5,(.88,.65,.49)),'Dielen':(5,(1.12,1.19,1.21)),'Pflaster':(12,(1.58,1.48,1.35)),'Ton':(6,(.79,.71,.67)),'Brand':(6,(.64,.59,.56)),'Ziegel':(10,(.92,.84,.83)),'Gruen':(4,(.155,.73,.77)),'Gruenhell':(4,(.22,.96,1.04)),'Eisen':(-1,(.044,.041,.039)),'Messing':(-1,(.64,.32,.068)),'Fenster':(-1,(.109,.162,.178)),'Glut':(-1,(.62,.092,.008)),'Russ':(-1,(.023,.014,.011)),'Hausfarbe':(-1,(.021,.151,.142))}
farben.update(Schild=(-1,(.22,.19,.16)),Hanf=(-1,(.53,.342,.143)))
farben['Moertel']=(-1,(.056,.048,.041))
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
uv_s1=netz.uv
sys.path.insert(0,str(hier))
import masse as M
def wie_hauptdach(a,d,w):
 """V wie auf dem Hauptdach (45°, Reihen 0,25 m waagerecht): a waagerechter Abstand vom First, auf 0,25 m
 je Reihe umgerechnet, d Höhe über der Unterkante der Dachhaut. So trifft jede Reihe dieselbe Lage der
 Biberstreifen wie auf dem Hauptdach (sonst Längsstreifen)."""
 return (9.8-a*.25/w+d)*math.sqrt(2)/2.86
def uv(P,N,m,g,s):
 if farben[m][0]==6 and g in ('FDach','FPfannen','FSchalung'):
  # Flügeldach: First entlang y bei x=FIRST_X, Neigung DACH_K.
  x,y,z=P.T;a=abs(x-M.FIRST_X)
  w=np.where(x<M.FIRST_X,(M.FIRST_X-M.FX0)/max(1,round((M.FIRST_X-M.FX0)/.25)),
             (M.FX1+M.UEBER_O-M.FIRST_X)/max(1,round((M.FX1+M.UEBER_O-M.FIRST_X)/.25)))
  return np.stack((y/2.86,wie_hauptdach(a,z-(M.FIRST_Z-M.DACH_K*a),w)),1)
 if farben[m][0]==6 and g=='FFirst':
  return np.stack((P[:,1]/2.86,P[:,2]*math.sqrt(2)/2.86),1)
 if farben[m][0]==6 and g=='Gaube':
  # Gaubendach: First entlang y bei x=GX, 45°, Reihen dz/4 breit.
  x,y,z=P.T;dz=M.GAUBE[1]/2+.15;a=abs(x-M.GAUBE[0])
  return np.stack((y/2.86,wie_hauptdach(a,z-(M.GAUBE_TRAUFE+dz-a)+.18,dz/4)),1)
 return uv_s1(P,N,m,g,s)
netz.uv=uv
teile=json.loads((roh/'teile.json').read_text())
off=np.array([-2.55,-1.45,.30]);sam=defaultdict(list);zahl=0
# Den Versatz der bisherigen Holzmaserung außerhalb der Torgruppe erhalten.
ende_tor=max(int(k[1:]) for k,v in teile.items() if v[1]=='Haustuer')
def muster(name):
 nr=int(name[1:])
 return nr if nr<=ende_tor else nr-ende_tor+186
for i in range(0,len(teile),100):
 p=roh/('s%04d'%i);d=json.loads(p.with_suffix('.json').read_bytes())
 assert d['ok'] and not d['boolean_approximate']
 for name,P,N,F in netz.daten(p.with_suffix('.glb')):
  a,g,m,l=teile[name];pr=d['parts'][name];zahl+=1
  assert pr['watertight'] and pr['consistent_winding'] and not pr['degenerate_faces'],name
  assert max(abs(P.min(0)-pr['bbox_min']))<.00002 and max(abs(P.max(0)-pr['bbox_max']))<.00002,name
  if m in ('Gruen','Gruenhell'):m='Hausfarbe' if m=='Gruen' else 'Honig'
  if a!='Kulisse':assert (abs(P[:,:2]+off[:2])<[8,7]).all(),(g,P.min(0),P.max(0))
  # Das Spiel sucht flache nach oben gerichtete Glut. Nur die obere Sculta-Fläche trägt dieses Material.
  if m=='Glut':
   deck=N[F,2].mean(1)>.98
   assert deck.sum()==2
   sam[a,g,l].append((P+off,F[~deck],netz.uv(P,N,'Russ',g,0),'Russ'));F=F[deck]
  sam[a,g,l].append((P+off,F,netz.uv(P,N,m,g,muster(name)),m))
assert zahl==len(teile)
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
  if a in ('Geruest','Leerstand'):k=a
  elif g.startswith(('Bedienung_','Einrichtung_')) and g!='Bedienung_Karren_Hoftor' or g in ('Schleifbock','Grundausstattung'):k=g
  elif a=='Stufe2' and g!='Bedienung_Karren_Hoftor':
   # Flügel und Hof: fern die einfache Dachhaut, nah Pfannen, Firstziegel und Kleinteile, Sparren nur nah.
   k='FernDach' if l==2 else 'Ausbau_Raum_Werk' if g=='FSparren' else 'Nahdetails' if l==0 else 'Stufe2'
   gruppen[k].extend(arr);continue
  elif g in ('Ausleger','Wappen','Fahne'):k=g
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
 obs['Stufe2']['zustand']=True
 for k in ('Geruest','Leerstand'):obs[k]['zustand']=True;obs[k]['sichtbar']=False
 for k in list(obs):
  if k.startswith(('Bedienung_','Einrichtung_')) and k!='Bedienung_Karren_Hoftor' or k in ('Schleifbock','Grundausstattung'):
   obs[k].parent=obs['Raum_Lager' if k in ('Bedienung_Lager_Regal','Bedienung_Lager_Kisten','Einrichtung_Regale') else 'Raum_Werk']
   if k.startswith('Einrichtung_'):obs[k]['einrichtung']=k[12:]
 for k in ('Decke_Werk','Holztuer','Bedienung_Karren_Hoftor','Haustuer','Glutbett','Rauchfang','Esse','Ausbau_Raum_Werk','Tuer_Werk_Lager'):obs[k].parent=obs['Raum_Werk']
 for k in ('Decke_Lager','Dach','Schlot','Ausbau_Raum_Lager','Tuer_Lager_Werk'):obs[k].parent=obs['Raum_Lager']
 for r in alt['nodes']:
  k=r['name'];ex=r.get('extras',{})
  if k.startswith('Tuer_'):
   for field,val in ex.items():obs[k][field]=val
  # Von den stufenabhängigen Ankern des Altmodells nur Platz 3 (Schleifen) übernehmen, keine Lichtdaten der Stufe 2.
  if 'mesh' in r or ex.get('stufe',1)>1 and k not in ('Arbeit_3_Schleifen','Werkstueck_3'):continue
  x,z,v=r.get('translation',(0,0,0));p=(x,-v,z)
  p={'Licht_1':(-.4,2.39,1.06),'Licht_3':(2.58,3.14,1.79),'Licht_4':(9.39,M.OSTFENSTER_Y,1.79),'Arbeit_3_Schleifen':(*M.ARBEITER3,.014),'Werkstueck_3':(*M.ABLAGE3,.48),'Blick_Werk_L2':(2.0,1.0,2.0),'Licht_5':(.62,-3.14,1.79),'Licht_6':(2.98,-3.14,1.79),'Licht_7':(4.6,-1.48,4.88),'Licht_8':(-4.6,0,7.27),'Blick_Lager_0':(-2.7,-2.3,5.64),'Blick_Lager_R1':(.8,-.95,5.51)}.get(k,p)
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
  # Seitenblick durch den Durchgang auf den Schleifbock (Platz 3).
  if k=='Blick_Werk_L2':ob.rotation_quaternion=(Vector((*M.RAD,.8))-Vector(p)).to_track_quat('Y','Z')
  ob.parent=obs['Raum_Lager' if 'Lager' in k or k in ('Licht_7','Licht_8') else 'Raum_Werk']
 speichern('schmied_s2',list(obs.values()))
 print('Knoten',len(obs),sorted(obs))

bauen()
