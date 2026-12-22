"""Schmiede (Stufe 2): Messwerte einer GLB gegen Budget und Halt. Aufruf: python -I -B pruefen_s2.py <glb> [<vergleichs-glb>]
Nah (Zoom 25, Stadt): alles außer FernDach, Gerüst, Leerstand, Bedienzielen, Grundausstattung und gekaufter Einrichtung.
Fern (Zoom 50, Stadt): zusätzlich ohne Nahteile (wie Stadtansicht.Modelle.cs:SchmiedNahteil) und ohne Schleifbock.
Innen: Nahmodell mit aller Einrichtung (ohne FernDach, Wappen, Fahne). Zeichenaufrufe = sichtbare Primitive."""
import json,sys
import numpy as np

NAHTEILE={'Nahdetails','Ausbau_Raum_Werk','Ausbau_Raum_Lager','Decke_Werk','Decke_Lager','Tuer_Werk_Lager','Tuer_Lager_Werk','Esse','Glutbett','Rauchfang'}

def lesen(pfad):
 b=open(pfad,'rb').read();n=int.from_bytes(b[12:16],'little')
 d=json.loads(b[20:20+n]);bin0=20+n+8
 def acc(i):
  a=d['accessors'][i];v=d['bufferViews'][a['bufferView']]
  k={'VEC3':3,'VEC2':2,'SCALAR':1,'VEC4':4}[a['type']]
  dt={5126:'<f4',5123:'<u2',5125:'<u4',5121:'u1'}[a['componentType']]
  return np.frombuffer(b,dtype=dt,count=a['count']*k,offset=bin0+v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(a['count'],k)
 return d,acc

def matrix(n):
 t=n.get('translation',[0,0,0]);x,y,z,w=n.get('rotation',[0,0,0,1]);s=n.get('scale',[1,1,1])
 R=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
 M=np.eye(4);M[:3,:3]=R*s;M[:3,3]=t;return M

def auswerten(pfad):
 d,acc=lesen(pfad)
 welt={};eltern={}
 for i,n in enumerate(d['nodes']):
  for c in n.get('children',[]):eltern[c]=i
 def W(i):
  if i not in welt:welt[i]=(W(eltern[i]) if i in eltern else np.eye(4))@matrix(d['nodes'][i])
  return welt[i]
 teile={};anker={};lo=np.full(3,1e9);hi=-lo
 for i,n in enumerate(d['nodes']):
  name=n['name']
  if 'mesh' not in n:
   anker[name]=[round(float(v),4) for v in W(i)[:3,3]];continue
  tri=0;mats=[]
  for p in d['meshes'][n['mesh']]['primitives']:
   tri+=d['accessors'][p['indices']]['count']//3;mats.append(d['materials'][p['material']]['name'])
   P=acc(p['attributes']['POSITION']);P=P@W(i)[:3,:3].T+W(i)[:3,3]
   if name not in ('Geruest','Leerstand'):lo=np.minimum(lo,P.min(0));hi=np.maximum(hi,P.max(0))
  teile[name]=(tri,mats)
 def summe(filter):
  sel=[k for k in teile if filter(k)]
  return {'dreiecke':sum(teile[k][0] for k in sel),'aufrufe':sum(len(teile[k][1]) for k in sel),
          'materialien':len({m for k in sel for m in teile[k][1]}),'knoten':len(sel)}
 # Reine Innenteile (Bedienziele, Grundausstattung, gekaufte Einrichtung) sind in der Stadt ausgeblendet.
 innen_only=lambda k:k.startswith(('Einrichtung_','Bedienung_')) and k!='Bedienung_Karren_Hoftor' or k in ('Geruest','Leerstand','Grundausstattung')
 nah=summe(lambda k:k!='FernDach' and not innen_only(k))
 fern=summe(lambda k:k not in NAHTEILE and k!='Schleifbock' and not innen_only(k))
 innen=summe(lambda k:k not in ('FernDach','Wappen','Fahne','Geruest','Leerstand','Holztuer'))
 ein=summe(lambda k:k.startswith('Einrichtung_'))
 return {'datei':str(pfad),'nah_25':nah,'fern_50':fern,'innen_alles_gekauft':innen,'einrichtung':ein,
         'bilder':len(d.get('images',[])),'materialien_gesamt':len(d.get('materials',[])),
         'grenzen_spiel':{'min':[round(float(v),3) for v in lo],'max':[round(float(v),3) for v in hi]},
         'anker':anker,'teile':{k:v[0] for k,v in sorted(teile.items())}}

if __name__=='__main__':
 e=[auswerten(p) for p in sys.argv[1:]]
 s2=e[0];a=s2['anker']
 pr={'tuer_karren_gleiche_achse':abs(a['Anker_Tuer'][0]-a['Anker_Karren'][0])<.001,
     'tuer_karren_abstand_z':round(a['Anker_Karren'][2]-a['Anker_Tuer'][2],4),
     'innerhalb_x8_z7':all(abs(v)<=8 for v in (s2['grenzen_spiel']['min'][0],s2['grenzen_spiel']['max'][0])) and all(abs(v)<=7 for v in (s2['grenzen_spiel']['min'][2],s2['grenzen_spiel']['max'][2])),
     'budget_nah':s2['nah_25']['dreiecke']<=27000 and s2['nah_25']['aufrufe']<=82,
     'budget_fern':s2['fern_50']['dreiecke']<=14000 and s2['fern_50']['aufrufe']<=56,
     'genau_ein_schornsteinanker':sum(k.startswith('Anker_Schornstein') for k in a)==1,
     'glut_lichter':[k for k in a if k.startswith('Licht_1') or k=='Licht_2']}
 print(json.dumps({'pruefung':pr,'werte':e},indent=1,ensure_ascii=False))
