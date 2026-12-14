"""Ohrregler v6/v6o mit geschlossener Fassung lokalisieren. Python 3 mit NumPy, ohne Blender.
Aufruf: python kopf_ohrmaske.py QUELLE.glb NEU.glb
Die Ausgabe darf nicht existieren. Ausschließlich für die geprüfte v6-Topologie.
"""
import hashlib,itertools,sys
from pathlib import Path
import numpy as np,json,struct
class Glb:
 def __init__(self,path):
  raw=path.read_bytes()
  assert struct.unpack_from('<4sII',raw)==(b'glTF',2,len(raw))
  n=struct.unpack_from('<I',raw,12)[0]
  self.j=json.loads(raw[20:20+n]);self.buf=bytearray(raw[28+n:])
 def read(self,i):
  a=self.j['accessors'][i]; w={'VEC3':3,'VEC2':2,'SCALAR':1,'VEC4':4}[a['type']]
  def get(r,n,w,ty):
   v=self.j['bufferViews'][r['bufferView']];dt=np.dtype({5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}[ty])
   return np.ndarray((n,w),dt,self.buf,v.get('byteOffset',0)+r.get('byteOffset',0),(v.get('byteStride',dt.itemsize*w),dt.itemsize))
  out=get(a,a['count'],w,a['componentType']) if 'bufferView' in a else np.zeros((a['count'],w),'f')
  if 'sparse' in a:
   z=a['sparse'];out=out.copy();out[get(z['indices'],z['count'],1,z['indices']['componentType']).ravel()]=get(z['values'],z['count'],w,5126)
  return out
 def meshes(self):
  for m in self.j['meshes']:
   for p in m['primitives']:
    yield m['name'],p,dict(zip(m.get('extras',{}).get('targetNames',[]),p.get('targets',[])))

 def setze(self,i,x):
  a=self.j['accessors'][i]
  x=np.array(x,dtype='<f4')
  if np.array_equal(self.read(i),x): return
  if 'min' in a:a.update(min=x.min(0).tolist(),max=x.max(0).tolist())
  if 'sparse' not in a and 'bufferView' in a:
   self.read(i)[:]=x
  else:
   if 'sparse' in a and 'bufferView' not in a:
    z=a['sparse'];r=z['indices'];v=z['values']
    def offset(r):
     return self.j['bufferViews'][r['bufferView']].get('byteOffset',0)+r.get('byteOffset',0)
    idx=np.frombuffer(self.buf,{5121:'u1',5123:'<u2',5125:'<u4'}[r['componentType']],z['count'],offset(r))
    if np.count_nonzero(x[idx])==np.count_nonzero(x):
     np.frombuffer(self.buf,'<f4',3*len(idx),offset(v)).reshape(-1,3)[:]=x[idx]
     return
   # Eine neue Normale kann außerhalb des alten Sparse-Bereichs liegen.
   a.pop('sparse',None)
   a.update(bufferView=len(self.j['bufferViews']),byteOffset=0)
   self.j['bufferViews'].append(dict(buffer=0,byteOffset=len(self.buf),byteLength=x.nbytes))
   self.buf=self.buf+bytearray(x.tobytes())
   self.j['buffers'][0]['byteLength']=len(self.buf)
 def speichern(self,ziel):
  j=json.dumps(self.j,separators=(',',':'),ensure_ascii=False).encode()
  j+=b' '*(-len(j)%4)
  with ziel.open('xb') as f:
   f.write(struct.pack('<4sIII4s',b'glTF',2,28+len(j)+len(self.buf),len(j),b'JSON'))
   f.write(j);f.write(struct.pack('<I4s',len(self.buf),b'BIN\0'));f.write(self.buf)

OHREN=['GR_ohr_groesse','GR_ohr_abstehen','GR_ohr_hoehe']
STELLUNGEN=np.array(list(itertools.product([-1,0,1],repeat=3)))
def maske(g,n,p,x,haut,getrennt):
 if 'ohr_' in n.lower():
  # Beide Kopien jedes Nahtpunktes bleiben fest, ebenso die Lochdeckel.
  fest={tuple(v) for v in haut}
  frei=np.array([tuple(v) not in fest for v in x])
  assert 50<=sum(~frei)<=90 and len(np.unique(x[frei],axis=0))==122
  return frei
 if len(x)>1000 and not getrennt:
  # Ohrmuscheln der gemeinsamen LOW-Haut anhand des UV-Schnitts am
  # Elbenohr, ohne die äußeren Schläfen- und Hinterkopfpunkte.
  uv=g.read(p['attributes']['TEXCOORD_0'])
  assert hashlib.sha256(uv.tobytes()).hexdigest()=='1f1a67476bdc1f8bac97b22c8ebefa8a1a1b58730dfad8b5bb7270bd4de9b73c'
  frei=np.zeros(len(x),bool);frei[832:1106]=True
  frei[[834,835,836,848,867,868,871,872,876,899,968,970,971,972,973,976,1002,1087,1088,1089,1090,1102]]=False
  return frei
 return np.zeros(len(x),bool)

def flaechen(x,t):
 a,b,c=np.moveaxis(x[...,t,:],-2,0)
 return np.cross(b-a,c-a)
def norm(x):
 return np.linalg.norm(x,axis=-1)
def einheit(x):
 return x/np.maximum(norm(x)[...,None],1.e-14)
def normalen(x,t):
 v=np.zeros_like(x)
 np.add.at(v,t.ravel(),np.repeat(flaechen(x,t),3,axis=0))
 return einheit(v)

def weich(x,t,frei,d):
 # Abstand entlang der Oberfläche. Mehrfach vorhandene UV-Punkte sind
 # bereits zusammengefasst. Feste Punkte haben immer exakt Gewicht 0.
 t=t[frei[t].any(1)]
 l=np.concatenate([t[:,[0,1]],t[:,[1,2]],t[:,[2,0]]])
 i,j=l.T
 strecke=norm(x[i]-x[j])
 dist=np.where(frei,np.inf,0.)
 for _ in range(50):
  alt=dist.copy()
  np.minimum.at(dist,i,dist[j]+strecke)
  np.minimum.at(dist,j,dist[i]+strecke)
  if np.array_equal(alt,dist):break
 assert np.isfinite(dist).all()
 w=np.clip(dist/.205,0,1)
 w=w*w*(3-2*w)
 ziel=d*w[:,None,None]
 # Die geglätteten Deltas an sehr schmalen Dreiecken stabilisieren.
 # Ableitungen der linearen Interpolation in der Dreiecksebene.
 a,b,c=x[t].transpose(1,0,2)
 f=np.cross(b-a,c-a);A=norm(f)
 grad=np.cross(f[:,None,:],np.stack((c-b,a-c,b-a),axis=1))/np.maximum(A[:,None,None]**2,1.e-18)
 K=(grad@grad.transpose(0,2,1))*A[:,None,None]
 ind=np.flatnonzero(frei);idneu=np.full(len(x),len(ind));idneu[ind]=np.arange(len(ind))
 r=idneu[t];mass=np.bincount(r.ravel(),np.repeat(A/3,3),minlength=len(ind)+1)[:-1]
 mass=np.maximum(mass,1.e-7)
 faktor=np.ones(len(t))*.019**2
 for schritt in range(32):
  M=np.zeros((len(ind)+1,len(ind)+1))
  np.add.at(M,(r[:,:,None],r[:,None,:]),K*faktor[:,None,None])
  h=np.zeros_like(d)
  h[ind]=np.linalg.solve(M[:-1,:-1]+np.diag(mass),ziel[ind].reshape(len(ind),9)*mass[:,None]).reshape(-1,3,3)
  test=x[t]+np.einsum('sk,vjkl->svjl',STELLUNGEN,h[t])
  ff=np.cross(test[:,:,1]-test[:,:,0],test[:,:,2]-test[:,:,0])
  projektion=(ff*f).sum(2)/np.maximum(A**2,1.e-18)
  winkel=(einheit(ff)*einheit(f)).sum(2)
  schlecht=((projektion<.26)|(winkel<.54)).any(0)&(A>1.e-9)
  if not schlecht.any():break
  faktor[schlecht]*=2.4
 assert not schlecht.any(),int(schlecht.sum())
 return h

def kontakte(x,t,haut,netz):
 # Auch über die Dicke der Ohrmuschel koppeln. Eine lange Rückseitenfläche
 # kann viel näher an der Vorderseite liegen als ihre drei Eckpunkte.
 nah=np.all((haut[netz].max(1)>x.min(0)-.055)&(haut[netz].min(1)<x.max(0)+.055),1)
 p=np.vstack([x,haut])
 tr=np.vstack([t,netz[nah]+len(x)]).astype(int)
 tr=tr[norm(flaechen(p,tr))>1.e-8]
 zeilen=[];abstand=[]
 def sammeln(ids,w,ok):
  ids=ids[ok];w=w[ok]
  d=norm((p[ids]*w[:,:,None]).sum(1))
  m=d<.046
  ids=ids[m];w=w[m]
  B=np.zeros((len(ids),len(x)+1))
  np.add.at(B,(np.arange(len(ids))[:,None],np.minimum(ids,len(x))),w)
  zeilen.append(B[:,:-1]);abstand.append(d[m])
 # Punkt gegen gegenüberliegende Fläche.
 vi=np.unique(tr)
 links=np.minimum.reduce(p[tr],axis=1);rechts=np.maximum.reduce(p[tr],axis=1)
 for start in range(0,len(vi),160):
  ii=vi[start:start+160]
  i,j=np.where(np.all((p[ii,None]>links-.046)&(p[ii,None]<rechts+.046),2))
  i=ii[i];ok=(tr[j]!=i[:,None]).all(1)&((i<len(x))|(tr[j,0]<len(x)))
  i=i[ok];j=j[ok]
  a,b,c=p[tr[j]].transpose(1,0,2);e=b-a;f=c-a;h=p[i]-a
  n=np.cross(e,f);n/=np.maximum((n*n).sum(1)[:,None],1.e-20)
  u=(np.cross(h,f)*n).sum(1);v=(np.cross(e,h)*n).sum(1)
  sammeln(np.column_stack((i,tr[j])),np.column_stack((np.ones(len(u)),u+v-1,-u,-v)),(u>=0)&(v>=0)&(u+v<=1))
 # Kante gegen Kante, einschließlich der Endpunkte.
 E=np.unique(np.sort(np.vstack([tr[:,[0,1]],tr[:,[1,2]],tr[:,[2,0]]]),axis=1),axis=0)
 lo=p[E].min(1);hi=p[E].max(1)
 for start in range(0,sum(E[:,0]<len(x)),80):
  ii=np.arange(start,min(start+80,sum(E[:,0]<len(x))))
  i,j=np.where(np.all((hi[ii,None]>lo-.046)&(lo[ii,None]<hi+.046),2))
  i=ii[i]
  ok=(i<j)&(E[i,:,None]!=E[j,None,:]).all((1,2));i=i[ok];j=j[ok]
  a,b=p[E[i]].transpose(1,0,2);c,d=p[E[j]].transpose(1,0,2)
  e=b-a;f=d-c;h=c-a
  ee=(e*e).sum(1);ff=(f*f).sum(1);ef=(e*f).sum(1);eh=(e*h).sum(1);fh=(f*h).sum(1)
  u=np.clip((eh*ff-fh*ef)/np.maximum(ee*ff-ef*ef,1.e-20),0,1)
  v=np.clip((ef*u-fh)/ff,0,1)
  u=np.clip((ef*v+eh)/ee,0,1)
  sammeln(np.column_stack((E[i],E[j])),np.column_stack((1-u,u,v-1,-v)),u>=0)
 return np.vstack(zeilen),np.concatenate(abstand)

def muschel(x,t,frei,d,haut,netz):
 # Gemeinsames Feld für Vorder- und Rückseite. Die leicht geneigte
 # Ansatzebene folgt der Kopfform. Die Größe hängt vom Mittelpunkt
 # der jeweiligen Muschel ab, nicht vom unteren Drehpunkt des Exports.
 # Die drei Spalten folgen OHREN in der Reihenfolge Größe, Abstehen, Höhe.
 seite=np.sign(x[:,0].mean())
 a,y,z=x.T
 r=seite*a-.15*y
 u=np.maximum(0,r-r[~frei].max()+.018)
 breite=u.max()
 h=np.ptp(y)
 mitte=(x.max(0)+x.min(0))/2
 w=np.clip(u/(.64*breite),0,1)
 w=w*w*(3-2*w)
 ziel=np.zeros_like(d)
 ziel[:,0,0]=seite*.065*u
 ziel[:,0,1]=.295*(y-mitte[1]-.025*h)*w
 ziel[:,0,2]=.225*(z-mitte[2]-.05*h)*w
 ziel[:,1,0]=seite*.29*u
 ziel[:,1,2]=.39*u
 ziel[:,2,1]=.195*u
 # Die schon in Ruhe kollinearen T-Verbindungen am Ansatz festhalten.
 frei=frei.copy()
 frei[t[norm(flaechen(x,t))<1.e-8].ravel()]=False
 C,ab=kontakte(x,t,haut,netz)
 C=C[:,frei];ok=norm(C)>1.e-8;C=C[ok];ab=ab[ok]
 # Gemeinsame Glättung mit Grenzen für die Flächendrehung und
 # Änderung der Schichtdicke bei kombinierten Reglern.
 a,b,c=x[t].transpose(1,0,2)
 f=np.cross(b-a,c-a);A=norm(f)
 grad=np.cross(f[:,None,:],np.stack((c-b,a-c,b-a),axis=1))/np.maximum(A[:,None,None]**2,1.e-18)
 K=(grad@grad.transpose(0,2,1))*A[:,None,None]
 ind=np.flatnonzero(frei);idneu=np.full(len(x),len(ind));idneu[ind]=np.arange(len(ind))
 r=idneu[t];mass=np.bincount(r.ravel(),np.repeat(A/3,3),minlength=len(ind)+1)[:-1]
 mass=np.maximum(mass,1.e-7)*(1+20*np.clip((y[ind]-mitte[1])/h*2,0,1)**4)
 faktor=np.ones(len(t))*.016**2
 strafe=.000002*np.ones(len(C))
 for schritt in range(56):
  M=np.zeros((len(ind)+1,len(ind)+1))
  np.add.at(M,(r[:,:,None],r[:,None,:]),K*faktor[:,None,None])
  h=np.zeros_like(d)
  aktiv=strafe>0
  B=C[aktiv]
  h[ind]=np.linalg.solve(M[:-1,:-1]+np.diag(mass)+(B.T*strafe[aktiv])@B,ziel[ind].reshape(len(ind),9)*mass[:,None]).reshape(-1,3,3)
  test=x[t]+np.einsum('sk,vjkl->svjl',STELLUNGEN,h[t])
  ff=np.cross(test[:,:,1]-test[:,:,0],test[:,:,2]-test[:,:,0])
  projektion=(ff*f).sum(2)/np.maximum(A**2,1.e-18)
  winkel=(einheit(ff)*einheit(f)).sum(2)
  schlecht=((projektion<.37)|(winkel<.68)).any(0)&(A>1.e-9)
  delta=(C@h[ind].reshape(len(ind),9)).reshape(-1,3,3)
  # Die vier übrigen Würfelecken sind die Gegenvektoren mit gleicher Länge.
  fehler=norm(np.einsum('sk,vkl->svl',STELLUNGEN[[0,2,6,8]],delta)).max(0)>.94*np.maximum(ab,1.e-6)
  if not schlecht.any() and not fehler.any():break
  faktor[schlecht]*=1.85
  strafe[fehler]*=2.1
 # Die Annäherungsstrafe ist ein weiches Ziel. Tatsächliche Schnitte
 # in den gespeicherten Modellen zusätzlich mit einem BVH prüfen.
 assert not schlecht.any(), "Grenzen der Flächendrehung nicht erreicht"
 return h

def bearbeiten(g):
 netze=list(g.meshes())
 haut=next(g.read(p['attributes']['POSITION']) for n,p,T in netze if n.endswith('_Kopf') and g.j['accessors'][p['attributes']['POSITION']]['count']>1000)
 getrennt=any('ohr_' in n.lower() for n,p,T in netze)
 for m in g.j['meshes']:
  # Der Alt-Export hat alle Regler auf +1 gespeichert. Null ist das Volksmittel.
  assert all(t in m['extras']['targetNames'] for t in OHREN)
  m['weights']=[0]*len(m['weights'])
 for n,p,T in netze:
  x=g.read(p['attributes']['POSITION']).astype(float)
  frei=maske(g,n,p,x,haut,getrennt)
  d=np.stack([g.read(T[t]['POSITION']) for t in OHREN],axis=1).astype(float)
  neu=np.zeros_like(d);dn=np.zeros_like(d)
  if frei.any():
   pos,idx,inv=np.unique(x,axis=0,return_index=True,return_inverse=True)
   inv=inv.ravel();tri=inv[g.read(p['indices']).reshape(-1,3)]
   assert np.array_equal(frei[idx][inv],frei)
   if getrennt:
    netz=next(g.read(q["indices"]).reshape(-1,3).astype(int) for name,q,_ in netze if name.endswith("_Kopf"))
    h=muschel(pos,tri,frei[idx],d[idx],haut,netz)
   else:
    h=weich(pos,tri,frei[idx],d[idx])
   neu=h[inv]
   basis=normalen(pos,tri)
   for j in range(3):
    # Änderung der geometrischen Normalen auf die vorhandene Glättung
    # übertragen. Ruhenormale und unbewegte Punkte bleiben unangetastet.
    if getrennt:
     # Zentrale Differenz statt einseitiger Korrektur nur für +1.
     dn[frei,j]=((normalen(pos+h[:,j],tri)-normalen(pos-h[:,j],tri))*.5)[inv[frei]]
    else:
     dn[frei,j]=(normalen(pos+h[:,j],tri)-basis)[inv[frei]]
  for j,t in enumerate(OHREN):
   g.setze(T[t]['POSITION'],neu[:,j])
   g.setze(T[t]['NORMAL'],dn[:,j])
if __name__=='__main__':
 quelle,ziel=map(Path,sys.argv[1:])
 g=Glb(quelle)
 bearbeiten(g)
 g.speichern(ziel)
