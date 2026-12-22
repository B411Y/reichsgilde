"""Prüft die exportierten GLBs unabhängig vom Blender-Export. Aufruf mit Exportordner."""
from pathlib import Path
import numpy as np,json,sys
m=Path(__file__).resolve().parents[3]/'game/assets/modelle'
aus=Path(sys.argv[1])
def pruefen(p,neu):
 b=p.read_bytes()
 end=20+int.from_bytes(b[12:16],'little')
 d=json.loads(b[20:end])
 def array(i):
  a=d['accessors'][i];v=d['bufferViews'][a['bufferView']]
  n={'VEC3':3,'VEC2':2,'VEC4':4,'SCALAR':1}[a['type']]
  return np.frombuffer(b,dtype={5126:'<f4',5123:'<u2',5125:'<u4'}[a['componentType']],count=a['count']*n,offset=end+8+v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,n)
 kn={k['name']:k for k in d['nodes']}
 aussen='innen' not in p.name
 if aussen:
  assert np.allclose(kn['Anker_Karren']['translation'],[-4.1,0,6.3])
  assert np.allclose(kn['Anker_Tuer']['translation'],[-4.1,.3,5.25])
  if neu:assert np.allclose(kn['Anker_Schornstein']['translation'],[-2.95,10.65,-1.29])
 if neu and 'lod1' not in p.name:
  for k in ['Raum_Werk','Raum_Lager','Tuer_Werk_Lager','Tuer_Lager_Werk','Holztuer','Esse','Rauchfang','Schlot','Licht_1','Decke_Lager','Decke_Werk','Bedienung_Karren_Hoftor']:assert k in kn
  assert sum(k.startswith('Blick_') for k in kn)==8
  assert all(not k.startswith('Einrichtung_') for k in kn)
  assert kn['Licht_1']['extras']['art']=='Glut'
 t=aufrufe=gesamt=uvfehler=leer=0;lage=[]
 for k,n in kn.items():
  if 'mesh' not in n:continue
  for f in d['meshes'][n['mesh']]['primitives']:
   idx=array(f['indices']).reshape(-1,3)
   gesamt+=len(idx)
   if k.startswith(('Geruest','Leerstand','Stufe2','Stufe3','Einrichtung_','Schlot2')):continue
   t+=len(idx);aufrufe+=1
   if not neu:continue
   att={name:array(i) for name,i in f['attributes'].items()}
   assert all(np.isfinite(v).all() for v in att.values())
   P=att['POSITION'];lage.append(P)
   a,u,v=P[idx].transpose((1,0,2));leer+=int((np.linalg.norm(np.cross(u-a,v-a),axis=1)<1e-10).sum())
   a,u,v=att['TEXCOORD_0'][idx].transpose((1,0,2))
   u-=a;v-=a;uvfehler+=int((abs(u[:,0]*v[:,1]-u[:,1]*v[:,0])<1e-11).sum())
   if d['materials'][f['material']]['name']=='Glut':
    g=np.ptp(P,0);assert g[1]<.12 and .4<=min(g[0],g[2])<=2 and max(g)<=2.2 and att['NORMAL'][:,1].min()>.7
    print('Glut',g,'Mitte',(P.min(0)+P.max(0))/2)
 if neu:
  P=np.vstack(lage);print('Grenzen',P.min(0),P.max(0),'Nullflaechen',leer,'UV-Null',uvfehler)
  assert (abs(P[:,0])<8).all() and (abs(P[:,2])<7).all()
 print(p.name,'alle',gesamt,'S1',t,'Oberflaechen',aufrufe,'Bilder',len(d.get('images',[])),'Bytes',len(b))
for p in [m/'gebaeude/schmied.glb',m/'innen/schmied_innen.glb',aus/'schmied_s1.glb',aus/'schmied_s1_aussen_lod1.glb']:pruefen(p,p.parent==aus)
