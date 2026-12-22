"""GLB-Leser und UV-Projektion aus der T-Haus-Probe, Dachachse und T?rgruppen angepasst."""
import bpy,numpy as np,json
from mathutils import Quaternion
from pathlib import Path
from math import sqrt
def daten(datei):
 b=Path(datei).read_bytes(); end=20+int.from_bytes(b[12:16],'little')
 d=json.loads(b[20:end])
 def array(i):
  a=d['accessors'][i]; v=d['bufferViews'][a['bufferView']]
  return np.frombuffer(b,dtype={5126:'<f4',5123:'<u2',5125:'<u4'}[a['componentType']],count=a['count']*{'VEC3':3,'SCALAR':1,'VEC2':2}[a['type']],offset=end+8+v.get('byteOffset',0)).reshape(a['count'],-1)
 for o in d['nodes']:
  t=d['meshes'][o['mesh']]['primitives'][0]; att=t['attributes']
  P,N=[array(att[n])[:,[0,2,1]]*[1.,-1.,1.] for n in ('POSITION','NORMAL')]
  # Sculta teilt sich wiederkehrende Netze mit starren Knotentransformationen
  x,y,z,w=o.get('rotation',(0,0,0,1))
  Q=np.array(Quaternion((w,x,-z,y)).to_matrix())
  x,y,z=o.get('translation',(0,0,0))
  sx,sy,sz=o.get('scale',(1,1,1))
  skala=np.array([sx,sz,sy])
  P=(P*skala)@Q.T+[x,-z,y];N=(N/skala)@Q.T
  N/=np.linalg.norm(N,axis=1,keepdims=True)
  F=array(t['indices']).reshape(-1,3).astype(int)
  assert np.isfinite(array(att['TEXCOORD_0'])).all()
  yield o['name'],P,N,F
def uv(P,N,m,g,s):
 i=farben[m][0]
 x,y,z=P.T
 if m=='Schild':return np.stack(((y+4.81)*np.sign(x+4.62)/.894+.5,1-(3.403-z)/1.00575),1)
 U=np.where(abs(N[:,0])>.65,y,x)
 V=np.where(abs(N[:,2])>.72,y,z)
 k={0:1.75,2:1.53,4:1.13,5:1.87,6:3.34,10:1.88,12:1.74}.get(i,1)
 if i==4 or (i==5 and g in ('Haustuer','Holztuer','Tuer_Werk_Lager')):
  w,v=np.linalg.eigh(np.cov(P.T)); axis=v[:,-1]
  V=P@axis
  U=(np.cross(N,axis)*P).sum(axis=1)
  ende=np.abs(N@axis)>.98
  if ende.any():
   U[ende]=P[ende]@v[:,0]; V[ende]=P[ende]@v[:,1]
  return np.stack((U/k+s*.131,V/(k*1.72)+s*.096),1)
 if i==6:
  U,V=(y,-x*1.03) if g=='Remise' else (x,z*sqrt(2))
  k=2.86
 if i==5 and g in ('Belag','Decke_Lager'): U,V=y,x
 return np.stack((U/k,V/k),1)
def netz(name,arr):
 p=[];f=[];u=[];ma=[];mi=[];n=0
 for P,F,U,m in arr:
  if m not in ma:ma.append(m)
  p.append(P);f.append(F+n);n+=len(P);u.append(U);mi.extend([ma.index(m)]*len(F))
 mesh=bpy.data.meshes.new(name)
 faces=np.vstack(f)
 mesh.from_pydata(np.vstack(p).tolist(),[],faces.tolist())
 for m in ma:mesh.materials.append(mat[m])
 mesh.polygons.foreach_set('material_index',np.array(mi,dtype=np.int32))
 # Stirn- und Schnittflächen mit entarteter Projektion separat ausrichten
 ecken=np.vstack(u)[faces].astype('f')
 a,b,c=ecken.transpose(1,0,2);r=b-a;t=c-a
 schmal=abs(r[:,0]*t[:,1]-r[:,1]*t[:,0])<1e-8
 if schmal.any():
  xyz=np.vstack(p)[faces[schmal]]
  n=np.cross(xyz[:,1]-xyz[:,0],xyz[:,2]-xyz[:,0])
  haupt=abs(n).argmax(axis=1)
  proj=np.empty_like(ecken[schmal])
  for achse in [0,1,2]:
   index=haupt==achse
   proj[index]=xyz[index][:,:,[k for k in range(3) if k!=achse]]*.75
  ecken[schmal]=proj
 mesh.uv_layers.new().data.foreach_set('uv',ecken.ravel())
 mesh.update()
 return neu(name,mesh)
