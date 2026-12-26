"""Goldschmiede (Stufe 3): CPU-Sichten (Cycles) neben Stufe 2, Kamera und Licht aus schmied_s2/sicht_s2.py.
Aufruf: blender -b --factory-startup -t 6 --python-exit-code 1 -P sicht_s3.py -- <s2.glb> <s3.glb> <boden.glb> <schild.png> <neuer Ordner> zoom50|zoom25|seiten|schraege|detail|innen|
platz4|rad|theke|stube|grundriss (Räume mit allen Käufen; grüne Säulen und orange Klötze nur im Bild: Arbeiter und Werkstücke)"""
import sys,math,importlib.util
from pathlib import Path
hier=Path(__file__).resolve().parent
arg=sys.argv[sys.argv.index('--')+1:];teil=arg[5]
# sicht_s2 ohne Bildteil laden: nur die Funktionen.
sys.argv=['x','--',*arg[:5],'nur_funktionen']
sp=importlib.util.spec_from_file_location('sicht_s2',hier.parent/'schmied_s2'/'sicht_s2.py');V=importlib.util.module_from_spec(sp);sp.loader.exec_module(V)
from mathutils import Vector
PAAR=(('S2',arg[0]),('S3',arg[1]))
def zoom(s,az,px,stufe):
 """Spielprojektion 40°, 21,6 px/m (Zoom 50) bzw. 43,2 px/m (Zoom 25), Ausschnitt 29,6 m."""
 a=math.radians(az);e=math.radians(40);z=Vector((.6,-.8,3.8));k=2 if stufe==25 else 1
 V.kamera(s,z+60*Vector((math.cos(e)*math.sin(a),-math.cos(e)*math.cos(a),math.sin(e))),z,ortho=29.6,b=640*k//px,h=440*k//px)
if teil in ('zoom50','zoom25'):
 st=int(teil[4:])
 for n,glb in PAAR:
  s,_=V.szene_neu(glb,'fern' if st==50 else 'nah');V.sonne(s)
  for az,seite in ((45,'rechts'),(-45,'links')):
   for px in (1,2,3):zoom(s,az,px,st);V.foto(s,f'Zoom{st}_{seite}_px{px}_{n}')
elif teil=='seiten':
 for n,glb in PAAR:
  s,_=V.szene_neu(glb,'nah');V.sonne(s)
  for name,y in (('Vorn',-40),('Hinten',40)):V.kamera(s,(0,y,5.6),(0,0,5.6),ortho=18.5,b=1300,h=880);V.foto(s,name+'_'+n)
elif teil=='schraege':
 for n,glb in PAAR:
  s,_=V.szene_neu(glb,'nah');V.sonne(s)
  for name,von,nach in (('Schraege_rechts',(16,-19,9.5),(.3,-1.5,4)),('Schraege_links',(-15,-19,9.5),(-.3,-1.5,4)),('Schraege_hinten',(17,17,10),(1,0,4))):
   V.kamera(s,von,nach,lens=30,b=1300,h=880);V.foto(s,name+'_'+n)
elif teil=='detail':
 s,_=V.szene_neu(arg[1],'nah');V.sonne(s)
 for name,von,nach,lens in (('Gaube_links',(-2.6,-11.5,9.2),(-5.55,-3.6,8.5),45),('Schlot2_vorn',(11,-7,7.6),(5.9,.4,4.6),45),('Schlot2_Anschluss_traufseitig',(9.6,-1.2,5.6),(5.95,.6,4.1),45),
                            ('Schlot2_Anschluss_firstseitig',(3.0,2.6,6.6),(5.8,.6,4.4),45),('Muendung_oben',(8.6,-2.6,9.6),(5.95,.6,6.5),60)):
  V.kamera(s,von,nach,lens=lens,b=1200,h=840);V.foto(s,name)
elif teil=='innen':
 s,_=V.szene_neu(arg[1],'innen',False,False);V.sonne(s,kraft=2.2)
 for o in s.objects:
  if o.name.startswith('Decke_Lager'):o.hide_render=True
 for p in ((4.6,-1.5,2.0),(6.6,-1.2,1.6),(-4.0,-.5,6.2),(-1.5,-.5,6.2)):V.punkt(s,p,150)
 for name,von,nach,lens in (('Innen_Schlot2_Wechsel',(4.4,-2.2,1.5),(6.0,.6,3.5),20),('Innen_Gaube_links_Wechsel',(-3.9,-.2,6.3),(-5.4,-3.6,8.0),20)):
  V.kamera(s,von,nach,lens=lens,b=1200,h=840);V.foto(s,name)
elif teil in ('platz4','rad','theke','stube','grundriss'):
 s,modell=V.szene_neu(arg[1],'innen',True,teil=='grundriss');V.sonne(s,kraft=2.2)
 s.world.node_tree.nodes.get('Background').inputs[1].default_value=.5
 V.figuren(s,modell)
 for p in ((-4.5,-2,2.9),(-1.5,-2,2.9),(1,-1,2.9),(4.0,-3.2,2.4),(3.4,.2,2.6),(6.2,-1.4,2.4),(-2.5,-1,5.8),(1.0,-1.6,5.8)):V.punkt(s,p,200)
 V.punkt(s,(-2.95,1.05,1.6),90,(1,.45,.15));V.punkt(s,(5.95,.35,1.6),60,(1,.45,.15))
 def anker(n):
  o=next(o for o in modell if o.name==n);v=o.matrix_world.to_3x3()@Vector((0,1,0));p=o.matrix_world.translation;return tuple(p),tuple(p+v*4)
 L={'platz4':[('Platz4_Blick_L3',*anker('Blick_Werk_L3'),18),('Platz4_Esse_Feinbank',(3.2,-2.3,2.2),(5.6,.4,1.0),24)],
    'rad':[('Tretrad_nah',(3.9,-.9,2.2),(6.0,-2.75,.8),26),('Rad_Blick_L2',*anker('Blick_Werk_L2'),18)],
    'theke':[('Theke_Kundenseite',(-5.2,-1.4,2.2),(-2.0,-3.3,.8),24),('Theke_Rueckseite',(.6,-1.0,2.4),(-2.6,-3.6,.7),24)],
    'stube':[('Stube_vorn',(-.9,-3.2,6.0),(1.1,.3,4.4),24),('Lager_Blick_L2',*anker('Blick_Lager_L2'),18)]}
 if teil=='grundriss':
  bpy=V.bpy;bpy.data.objects['Sonne'].data.use_shadow=False
  c=V.kamera(s,(0,0,1.75),(0,0,-1),ortho=17,b=1300,h=1150);c.data.clip_start=.01;V.foto(s,'Grundriss_EG_Modell')
  c=V.kamera(s,(0,0,5.7),(0,0,-1),ortho=17,b=1300,h=1150);c.data.clip_start=.01;V.foto(s,'Grundriss_Lager_Modell')
 else:
  for n,von,nach,lens in L[teil]:V.kamera(s,von,nach,lens=lens,b=1000,h=700);V.foto(s,n)
