"""KP-1. Blender -b --factory-startup -t 6 --python-exit-code 1 -P tools/modelle/kp1_kontakt.py -- ID AUSGABE [Filter]
ID 0/1 Stadt m/w, 2/3 Arbeit m/w. Ausgabeordner vorher anlegen, je Lauf neu.
Optionaler Filter auf Teilnamen, z.B. Nah_cotte,Fern_cotte. Protokoll je Zeile
[ID, Variante, Clip, Bilder, Fremdschnitte, Selbstschnitte, Minimum mm, erstes Fehlerbild].
"""
from pathlib import Path
import math,sys,struct,json,time
import bpy
import numpy as np
from mathutils.bvhtree import BVHTree
from mathutils import Quaternion, Vector
bpy.context.preferences.filepaths.save_version=0
bpy.context.scene.cycles.device='CPU'
R=Path(__file__).resolve().parents[2]
G=R/'game/assets/modelle/figuren'
D=Path(__file__).parent
wege=['koerper/m_m1','koerper/m_w1','probe/passant_probe','probe/passant_probe_frau']
class Glb:
 def __init__(self,path):
  raw=(G/(path+'.glb')).read_bytes()
  n=struct.unpack_from('<I',raw,12)[0]
  self.j=json.loads(raw[20:20+n])
  self.b=bytearray(raw[28+n:])
  self.ms={n['name']:self.j['meshes'][n['mesh']]['primitives'] for n in self.j['nodes'] if 'mesh' in n}
  self.skin=self.j['skins'][0]
  self.names=[self.j['nodes'][i]['name'] for i in self.skin['joints']]
 def arr(self,i):
  a=self.j['accessors'][i]
  typ={5120:'i1',5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']]
  dim={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}[a['type']]
  def lese(angabe,t,n):
   v=self.j['bufferViews'][angabe['bufferView']]
   assert 'byteStride' not in v
   return np.frombuffer(self.b,t,n,v.get('byteOffset',0)+angabe.get('byteOffset',0)).copy()
  x=lese(a,typ,a['count']*dim).reshape(-1,dim) if 'bufferView' in a else np.zeros((a['count'],dim),typ)
  if 'sparse' in a:
   s=a['sparse'];idx=s['indices']
   ids=lese(idx,{5121:'u1',5123:'<u2',5125:'<u4'}[idx['componentType']],s['count'])
   x[ids]=lese(s['values'],typ,s['count']*dim).reshape(-1,dim)
  return x

def daten(g,name):
 p=g.ms[name][0]
 return {k:g.arr(v) for k,v in p['attributes'].items()},g.arr(p['indices']).reshape(-1,3)
def norm(x):
 return x/np.maximum(np.linalg.norm(x,axis=-1,keepdims=True),1e-10)
def baum(x,f):
 return BVHTree.FromPolygons(x.tolist(),f.tolist(),all_triangles=True)
def glatt(t):
 t=np.clip(t,0,1)
 return t*t*(3-2*t)
def schicht(a):
 x=a['POSITION']*1000
 y=x[:,1];b=abs(x[:,0])
 h=np.hypot(b,(y-1550)*.76)
 return x+a['NORMAL']*(9*glatt((h-67)/42)*(1-glatt((b-640)/42)))[:,None]

def matrizen(g,clip,zeiten,stand=False):
 # GLB-Transformationen in der Reihenfolge Eltern * TRS * inverse Bindung.
 n=len(zeiten)
 spuren={}
 for kanal in clip['channels'] if clip else []:
  ziel=kanal['target']
  if ziel['path']=='weights':continue
  s=clip['samplers'][kanal['sampler']]
  t=g.arr(s['input']).ravel()
  x=g.arr(s['output']).astype(float)
  if s.get('interpolation')=='STEP':y=x[np.clip(np.searchsorted(t,zeiten,side='right')-1,0,len(t)-1)]
  elif len(t)==1:y=np.tile(x,(n,1))
  else:
   i=np.clip(np.searchsorted(t,zeiten)-1,0,len(t)-2)
   u=np.clip((zeiten-t[i])/(t[i+1]-t[i]),0,1)[:,None]
   a=x[i];b=x[i+1]
   if ziel['path']=='rotation':
    cos=(a*b).sum(1,keepdims=True)
    b=np.where(cos<0,-b,b)
    winkel=np.arccos(np.clip(abs(cos),0,1-1e-14))
    y=norm(a*np.sin((1-u)*winkel)+b*np.sin(u*winkel))
   else:y=a+(b-a)*u
  if stand:
   node=g.j['nodes'][ziel['node']]
   gruppe=node['name'].split('_')[0]
   if gruppe not in ('clavicle','upperarm','lowerarm','hand','thumb','middle','pinky','ring','index'):continue
   if ziel['path']=='rotation':
    q=Quaternion((y[0,3],*y[0,:3])).slerp(Quaternion((y[1,3],*y[1,:3])),.5)
    if gruppe=='upperarm':
     x0=node.get('rotation',[0,0,0,1])
     q=q.slerp(Quaternion((x0[3],*x0[:3])),.038)
    y[:]=[*q[1:],q[0]]
   else:y[:]=y.mean(0)
  spuren[ziel['node'],ziel['path']]=y
 def knoten(i,parent):
  node=g.j['nodes'][i]
  def feld(k,default):
   return spuren.get((i,k),np.tile(node.get(k,default),(n,1)))
  x,y,z,w=feld('rotation',[0,0,0,1]).T
  M=np.tile(np.eye(4),(n,1,1))
  M[:,:3,:3]=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],
    [2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],
    [2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]]).transpose(2,0,1)*feld('scale',[1]*3)[:,None,:]
  M[:,:3,3]=feld('translation',[0]*3)
  global_[i]=parent@M
  for c in node.get('children',[]):knoten(c,global_[i])
 global_={}
 for i in g.j['scenes'][0]['nodes']:knoten(i,np.eye(4))
 inv=g.arr(g.skin['inverseBindMatrices']).reshape(-1,4,4).transpose(0,2,1)
 M=np.stack([global_[i] for i in g.skin['joints']],axis=1)@inv
 M[:,:,:3,3]*=1000
 return M

def zeigen(g,name,bereich=None,stadt=False):
 xs=[];fs=[];bs=[];ws=[];k=0
 for p in g.ms[name]:
  a={j:g.arr(v) for j,v in p['attributes'].items()}
  x=schicht(a) if stadt else a['POSITION']*1000
  f=g.arr(p['indices']).reshape(-1,3)
  if bereich is not None:
   z=a['TEXCOORD_0'][:,0].round()
   f=f[np.isin(z[f[:,0]],bereich)]
  if not len(f):continue
  wahl,f=np.unique(f,return_inverse=True)
  xs.append(x[wahl]);fs.append(f.reshape(-1,3)+k);k+=len(wahl)
  bs.append(a['JOINTS_0'][wahl]);ws.append(a['WEIGHTS_0'][wahl])
 return tuple(map(np.vstack,[xs,fs,bs,ws]))

def testpaare(id,g,s,stufe):
 if id<2:
  koerper=[(name,zeigen(g,name,None,name.endswith('Koerper') and not id)) for name in g.ms if name.endswith(('_Kopf','Koerper','Auge_L','Auge_R'))]
  yield 'Stadt',s,koerper
  if id==0:
   yield 'Barett',roh(g,id,R/'game/daten','_barett'),koerper
 else:
  for name in (['gugel','kutte','cotte','rock','bettler'] if id==2 else ['haube','bettler']):
   z=stufe+name
   rumpf=zeigen(g,z,[0,1,2,3,4,6])
   if id==3 or name in ('gugel','kutte'):
    yield z,zeigen(g,z,[5]),[('Körper',rumpf)]
   if name not in ('gugel','kutte'):
    for hut in ('barett','eisenhut','stroh'):
     yield z+'+'+hut,zeigen(g,'Zub_'+hut),[('Unterbau',zeigen(g,z))]

def roh(g,id,ort,zusatz=''):
 if id>=2:return None
 obj=json.loads((ort/('schnitt_'+Path(wege[id]).name+zusatz+'.json')).read_text())
 return tuple(np.asarray(obj[k]) for k in ('Punkte','Dreiecke','Bindung','Gewicht'))

def kette(M,g,ort,t,gang=1,nachlauf=0):
 # Fernstufe und VAT verwenden die hängende Ruheform. Für die beiden zusätzlichen
 # Grenzproben alle Glieder gleichzeitig an den seitlichen Anschlag führen.
 gelenke=M[:,[g.names.index(n) for n in ("Head","neck_01","spine_03")]].copy()
 if nachlauf:
  for i,mm in enumerate((12,23,34)):
   gelenke[:,i,:3,3]+=gelenke[:,i,:3,0]*(np.sign(nachlauf)*mm)
 return np.concatenate([M,gelenke],axis=1)


def kopfproben(g,id,ort):
 # KopfIdle.Schritt bei festen Prüffolgen, nur die drei Rotationskanäle.
 from mathutils import Euler
 joint=g.names.index('Head')
 pivot=np.linalg.inv(g.arr(g.skin['inverseBindMatrices']).reshape(-1,4,4)[joint].T)[:3,3]*1000
 for art in range(1,12):
  dauer={3:3.6,8:3.8,9:3.,10:4.1,11:6.4}.get(art,5.6)
  zeit=np.arange(0,dauer,1/30)
  M=np.tile(np.eye(4),(len(zeit),len(g.names),1,1))
  for i,t in enumerate(zeit):
   def puls(a,b,c,d):return glatt((t-a)/(b-a))*glatt((d-t)/(d-c))
   y=z=0
   x=.4*math.cos(2*math.pi*.25*(t-dauer/2))*(.3 if art in (6,9) else 1)
   if art in (1,7):
    s=1 if art==1 else -1
    y=s*14*puls(.54,1.74,3.54,5.34);z=-s*5*puls(1.04,2.45,3.32,4.98)
   if art==6:x-=5.8*puls(.48,2.53,2.90,5.40)
   if art==8:z=-2.5*puls(1,1.8,2.24,3.4)
   if art==9:x-=1.65*puls(.56,1.14,1.37,2.70)
   if art==10:x+=puls(1,1.8,1.9,2.8)
   A=np.array(Euler(np.radians([x,y,z]),'ZXY').to_matrix())
   M[i,joint,:3,:3]=A;M[i,joint,:3,3]=pivot-A@pivot
  if id==0:M=kette(M,g,ort,zeit,0)
  for j,name in enumerate(("Head","Neck","UpperChest")):
   if "Gugel_"+str(j)+"_"+name in g.names:M[:,g.names.index("Gugel_"+str(j)+"_"+name)]=M[:,g.names.index(name)]
  yield 'KopfIdle '+str(art),M,None

def proben(g,id,ort):
 M=np.tile(np.eye(4),(1,len(g.names),1,1))
 if id==0:M=kette(M,g,ort,np.zeros(1),0)
 yield 'Ruhe',M,None
 for nr,clip in enumerate(g.j['animations']):
  name=clip['name']
  zeiten=np.unique(np.concatenate([g.arr(s['input']).ravel() for s in clip['samplers']]))
  dauer=float(zeiten[-1])
  M=matrizen(g,clip,zeiten)
  if id==0:M=kette(M,g,ort,zeiten/dauer)
  yield name,M,None
  if id==0:
   for winkel in [-.085,.085]:
    yield name+f' Nachlauf {winkel:+}',kette(M[:,:-3],g,ort,zeiten/dauer,1,winkel),None

  if id<2:
   # Standpose aus gegenüberliegenden Gangphasen, Atmung ±1,25 Grad.
   viertel=math.floor(dauer*30/4+.001)/30
   stand=matrizen(g,clip,np.array([viertel,viertel+dauer/2]),stand=True)
   atem=np.arange(48)/48
   stand=np.repeat(stand[:1],48,axis=0)
   inv=g.arr(g.skin['inverseBindMatrices']).reshape(-1,4,4).transpose(0,2,1)
   brust=g.names.index('spine_03')
   pivot=np.linalg.inv(inv[brust])[:3,3]*1000
   achse=np.linalg.inv(inv[brust])[:3,0]
   for i,t in enumerate(atem):
    B=np.eye(4);B[:3,:3]=Quaternion(Vector(achse),.02181662*math.sin(math.tau*t)).to_matrix()
    B[:3,3]=pivot-B[:3,:3]@pivot
    stand[i,brust:g.names.index('Head')+1]=B@stand[i,brust:g.names.index('Head')+1]
   if id==0:stand=kette(stand,g,ort,atem,0)
   yield 'Stand / Reden',stand,None
   yield 'Stand VAT',stand[:1],1
  if nr>=12:continue
  fps=30 if id<2 else 24 if name=='Hacken' else 6 if name in ('Sitzen','Kauern','Betteln','SitzenBock','Stehen') else 12
  zeit=np.arange(round(dauer*fps))/fps
  M=matrizen(g,clip,zeit)
  if id==0:M=kette(M,g,ort,zeit/dauer)
  yield name+' VAT',M,max(2,round(24/fps))
 yield from kopfproben(g,id,ort)


def stadtpose(g,M):
 # Zusätzliche Armfreiheit aus KleiderTraeger.Armfreiheit, je Seite im Skelett-Raum.
 inv=g.arr(g.skin['inverseBindMatrices']).reshape(-1,4,4).transpose(0,2,1)
 ruhe=np.linalg.inv(inv)
 ruhe[:,:3,3]*=1000
 for seite in ('l','r'):
  i=g.names.index('upperarm_'+seite)
  p=M[:,i]@ruhe[i]
  a=math.radians(2 if 'm_m1_Kopf' in g.ms else 5)*np.sign(ruhe[i,0,3])
  rot=np.array(Quaternion((0,0,1),a).to_matrix())
  M[:,i,:3,:3]=rot@M[:,i,:3,:3]
  M[:,i,:3,3]=p[:,:3,3]-M[:,i,:3,:3]@ruhe[i,:3,3]
 return M

def achsel(g,M,teil):
 # Beide Achsel-Formziele im Binderaum, wie in Achselsteuerung.Formgewicht.
 inv=g.arr(g.skin['inverseBindMatrices']).reshape(-1,4,4).transpose(0,2,1)
 ruhe=np.linalg.inv(inv)
 delta=np.zeros((len(M),len(teil[0]),3))
 k=0
 for name in g.ms:
  if not name.endswith(('Koerper','_Kopf','Auge_L','Auge_R')):continue
  for p in g.ms[name]:
   ids=np.unique(g.arr(p['indices']))
   if name.endswith('Koerper'):
    for j,seite in enumerate(('l','r')):
     if 'POSITION' not in p['targets'][j]:continue
     a=g.names.index('upperarm_'+seite);e=g.names.index('clavicle_'+seite)
     v=norm(ruhe[a,:3,1])
     richtung=norm(np.einsum('tji,tj->ti',M[:,e,:3,:3],M[:,a,:3,:3]@v))
     c=np.clip(richtung@v,-1,1)
     faktor=glatt(((1-c)*.5-.028)/.245)*glatt((-richtung[:,1]+.68*np.maximum(c,0)**2-.72)/.13)
     ziel=g.arr(p['targets'][j]['POSITION'])[ids]*1000
     delta[:,k:k+len(ids)]+=faktor[:,None,None]*ziel
   k+=len(ids)
 assert k==len(teil[0])
 return delta

def haut(teil,M,delta=None):
 # Dieselbe lineare Haut wie in KleiderVat. Nur belegte Knochen multiplizieren.
 x,f,b,w=teil
 p=np.zeros((*M.shape[:1],len(x),3))
 for j in range(4):
  i=w[:,j]>0
  if i.any():
   A=M[:,b[i,j],:3]
   ort=x[None,i] if delta is None else x[None,i]+delta[:,i]
   p[:,i]+=w[None,i,j,None]*(np.einsum('tijk,tik->tij',A[:,:,:,:3],ort)+A[:,:,:,3])
 return p

def abstand(B,p,grenze):
 # Kleinster Eck-Flächen-Abstand. Der Schnitt selbst wird unabhängig
 # davon an sämtlichen Dreiecken geprüft, auch auf kreuzende Kanten.
 for x in p:
  d=B.find_nearest(x,grenze)[-1]
  if d is not None:grenze=min(grenze,d+.000001)
 return grenze

def zusammen(teile):
 x=[];f=[];b=[];w=[];k=0
 for p,h,c,a in teile:
  x.append(p);f.append(h+k);b.append(c);w.append(a);k+=len(p)
 return tuple(map(np.vstack,[x,f,b,w]))

def pruefen(id,ordner,filtertext):
 g=Glb(wege[id]);ort=R/'game/daten';stadt=roh(g,id,ort)
 paare=[]
 for stufe in ([''] if id<2 else ['Nah_','Fern_']):
  for name,stoff,andere in testpaare(id,g,stadt,stufe):
   if filtertext and not any(k in name for k in filtertext.split(',')):continue
   koerper=zusammen([t for _,t in andere])
   for x,f,b,w in [stoff,koerper]:
    assert len(f) and np.allclose(w.sum(1),1,atol=.0002) and w.min()>=0 and np.isfinite(x).all()
   paare.append((name,stoff,koerper))
 assert paare
 with (ordner/(Path(wege[id]).name+'_'+filtertext+'.jsonl')).open('x',encoding='utf8') as datei:
  for clip,M,vat in proben(g,id,ort):
   if id<2 and clip!='Ruhe':M=stadtpose(g,M)
   print(clip,len(M),flush=True)
   for name,stoff,koerper in paare:
    f=stoff[1];h=koerper[1]
    P=haut(stoff,M);Q=haut(koerper,M,achsel(g,M,koerper) if id<2 else None)
    if vat:
     P=(P/1000).astype(np.float16).astype(float)*1000
     Q=(Q/1000).astype(np.float16).astype(float)*1000
    mind=1000.;zahl=selbst=0;erstes=None
    for nr in range(len(M)*(vat or 1)):
     i,r=divmod(nr,vat or 1);j=(i+1)%len(M)
     p=P[i] if not r else P[i]+(P[j]-P[i])*(r/vat)
     q=Q[i] if not r else Q[i]+(Q[j]-Q[i])*(r/vat)
     # Auch außerhalb der Bindepose alle Körperteile, einschließlich Hände und Knie.
     grenze=min(50,mind+1)
     maske=((q>=p.min(0)-grenze)&(q<=p.max(0)+grenze)).all(1)
     # Sich schneidende Dreiecke können drei außerhalb liegende Ecken haben.
     unten=p.min(0)-grenze;oben=p.max(0)+grenze
     aktiv=np.ones(len(h),bool)
     for dim in [1,2,0]:
      werte=q[:,dim]
      aktiv&=~((werte<unten[dim])[h].all(1)|(werte>oben[dim])[h].all(1))
     A=baum(p,f);B=baum(q,h[aktiv])
     o=A.overlap(B)
     innen=sum(1 for a,b in A.overlap(A) if a<b and not set(f[a])&set(f[b]))
     if o or innen:
      if erstes is None:erstes=nr
      zahl+=len(o);selbst+=innen
     if not zahl:
      mind=abstand(B,p,mind)
      mind=abstand(A,q[maske],mind)
    zeile=[id,name,clip,nr+1,zahl,selbst,0 if zahl or selbst else round(mind,3),erstes]
    print(json.dumps(zeile,ensure_ascii=False),file=datei,flush=True)
    if zahl or selbst:print('TREFFER',zeile,flush=True)

if __name__=='__main__':
 arg=sys.argv[sys.argv.index('--')+1:]
 pruefen(int(arg[0]),Path(arg[1]),arg[2] if len(arg)>2 else '')
