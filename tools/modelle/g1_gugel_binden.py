"""G-1 Schritt 3e: Gugel der Halblingin (Form 3d) hinten links an das Oberteil darunter binden.
blender -b ... -P g1_gugel_binden.py -- SCHNITT_ALT.json SCHNITT_NEU.json STAMM_g0 STAMM_g2 [STAMM_g1]
Kontakte aus Gang 0 und 2 -> Gewichte des Oberteildreiecks am Lotfuss, zwei Ringe Uebergang, Form bleibt in gang0 gleich.
"""
import json,sys
sys.dont_write_bytecode=True
import numpy as np
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from mathutils.bvhtree import BVHTree
from mathutils import Vector
from g1_laufzeit import Probe,unit
ALT,NEU,*ST=sys.argv[sys.argv.index('--')+1:]
s=json.loads(Path(ALT).read_text(encoding='utf8')); P=[Probe(x) for x in ST]; H=P[0]
v=np.array(s['Punkte'],float); f=np.array(s['Dreiecke']); kn=s['Knochen']; nk=len(kn)
G=np.zeros((len(v),nk)); np.add.at(G,(np.arange(len(v))[:,None],np.array(s['Bindung'])),np.array(s['Gewicht']))
_,naht=np.unique(v.round(2),axis=0,return_inverse=True); naht=naht.ravel()
e=np.vstack([f[:,[0,1]],f[:,[1,2]],f[:,[2,0]]]); e=np.unique(np.sort(naht[e],1),axis=0); e=np.vstack([e,e[:,::-1]])
def ring(m):
    g=np.zeros(naht.max()+1,bool); g[naht[m]]=1; g[e[g[e[:,0]],1]]=1; return g[naht]
zipfel=np.zeros(len(v),bool); zipfel[np.unique(f[s['Teile']['Saum']:])]=1
idx={n:i for i,n in enumerate(H.kopf['knochen'])}
def knochen(p,pose):
    r,j=p._m(p.feld['ruhelage/pose']),p._m(p.feld[pose+'/pose'])
    m=np.stack([j[idx[n]]@np.linalg.inv(r[idx[n]]) if n in idx else np.eye(4) for n in kn]); m[:,:3,3]*=1000; return m
def lage(m,g,x): 
    mm=np.einsum('vk,kab->vab',g,m); return (mm[:,:3,:3]@x[...,None])[...,0]+mm[:,:3,3],mm
fl=list(H.flaechen('kleid:oberteil')); og=[];of=[];k=0
for i in fl:
    q=f'kleid:oberteil/{i}/'; je=len(H.feld[q+'b'])//len(H.feld[q+'v']); b,w=H.feld[q+'b'].reshape(-1,je),H.feld[q+'w'].reshape(-1,je); g=np.zeros((len(b),nk))
    sk=H.feld['kleid:oberteil/skinb']
    for j in range(je):
        for z,n in enumerate(kn):
            t=np.isin(b[:,j],[a for a,x in enumerate(sk) if H.kopf['knochen'][x]==n]); g[t,z]+=w[t,j]
    og.append(g); of.append(H.index('kleid:oberteil',i)+k); k+=len(b)
og=np.vstack(og); og/=np.maximum(og.sum(1,keepdims=True),1e-9); of=np.vstack(of)
ober={(a,j):np.vstack([p.stellen('kleid:oberteil',i,f'gang{j}')[0] for i in fl]) for a,p in enumerate(P) for j in range(p.phasen)}
baum={k:BVHTree.FromPolygons(x.tolist(),of.tolist(),epsilon=0) for k,x in ober.items()}; M={(a,j):knochen(P[a],f'gang{j}') for a,j in ober}
def kontakte(v,G):
    aus={}
    for k in ober:
        x=lage(M[k],G,v)[0]; o=BVHTree.FromPolygons(x.tolist(),f.tolist(),epsilon=0).overlap(baum[k])
        if o: aus[k]=(sorted({a for a,_ in o}),len(o),x)
    return aus
def zeigen(t,k): print(t,{f'g{P[a].kopf["gang"]} gang{j}':n for (a,j),(_,n,_) in k.items()})
c=kontakte(v,G); zeigen('vorher',c)
# Kern: Ecken der beruehrten Dreiecke hinten links (Bindelage x>0, z<Hals)
stelle={}
for k,(d,_,x) in c.items():
    if P[k[0]].kopf['gang']==1: continue
    for i in np.unique(f[d]):
        if zipfel[i] or v[i,0]<=0 or v[i,2]>=0: continue
        o,_,tri,a=baum[k].find_nearest(x[i].tolist())
        sign=(x[i]-np.array(o))@np.array(baum[k].find_nearest(x[i].tolist())[1])
        if i not in stelle or sign<stelle[i][0]: stelle[i]=(sign,k,tri,np.array(o))
kern=np.zeros(len(v),bool); kern[list(stelle)]=1; print('Kern',kern.sum(),'Ecken, tiefster Punkt',min([a[0] for a in stelle.values()],default=0))
r1=ring(kern); r2=ring(r1); anteil=np.where(kern,1,np.where(r1,2/3,np.where(r2,1/3,0)))*(~zipfel)
vorn=(v[:,2]>=0); anteil[vorn]=0
def bary(p,t):
    a,b,c=t; m=np.array([b-a,c-a]).T; u=np.linalg.lstsq(m,p-a,rcond=None)[0]; u=np.array([1-u.sum(),*u]).clip(0); return u/u.sum()
Z=G.copy()
for i in np.flatnonzero(anteil>0):
    k=stelle[i][1] if i in stelle else (0,0); x=lage(M[k],G[i:i+1],v[i:i+1])[0][0]
    o,_,tri,_=baum[k].find_nearest(x.tolist()); Z[i]=bary(np.array(o),ober[k][of[tri]])@og[of[tri]]
for z in range(naht.max()+1):   # Doppelpunkte an Naehten gleich binden
    q=np.flatnonzero(naht==z)
    if len(q)>1 and anteil[q].max()>0: Z[q]=Z[q].mean(0); anteil[q]=anteil[q].min()
def vier(g):
    o=np.argsort(-g,1,kind='stable')[:,:4]; w=np.take_along_axis(g,o,1); w/=w.sum(1,keepdims=True); n=np.zeros_like(g); np.put_along_axis(n,o,w,1); return o,w,n
_,_,Gn=vier(G*(1-anteil[:,None])+Z*anteil[:,None]); Gn[anteil==0]=G[anteil==0]
soll=lage(M[0,0],G,v)[0]; mm=lage(M[0,0],Gn,v)[1]; iv=np.linalg.inv(mm)
vn=np.where((anteil>0)[:,None],(iv[:,:3,:3]@soll[...,None])[...,0]+iv[:,:3,3],v)
c=kontakte(vn,Gn); zeigen('nach Bindung',c)
# Restkontakt: einmal oertlich anheben, hoechstens 3 mm
hub=np.zeros((len(v),3))
for k,(d,_,x) in c.items():
    mm=lage(M[k],Gn,vn)[1]
    for i in np.unique(f[d]):
        if zipfel[i] or vn[i,2]>=0: continue
        o,n,_,a=baum[k].find_nearest(x[i].tolist()); n=np.array(n); l=(x[i]-np.array(o))@n
        h=min(3,max(0,1.5-l)); r=np.linalg.inv(mm[i,:3,:3])@n*h
        if np.linalg.norm(r)>np.linalg.norm(hub[i]): hub[i]=r
for z in np.unique(naht[np.abs(hub).sum(1)>0]):
    q=np.flatnonzero(naht==z); hub[q]=hub[q][np.linalg.norm(hub[q],axis=1).argmax()]
print('Anheben',(np.abs(hub).sum(1)>0).sum(),'Ecken, hoechstens',np.linalg.norm(hub,axis=1).max().round(2))
ve=vn+hub; c=kontakte(ve,Gn); zeigen('nach Anheben',c)
# Luft hinten im gebundenen Bereich
luft=[min(((np.array(x)-np.array((q:=baum[k].find_nearest(x.tolist()))[0]))@np.array(q[1]) for x in lage(M[k],Gn,ve)[0][anteil>0]),default=9) for k in ober]
print('kleinste Luft im neu gebundenen Bereich',np.min(luft).round(2),'mm')
def normal(x):
    n=np.zeros((naht.max()+1,3)); g=np.cross(x[f[:,1]]-x[f[:,0]],x[f[:,2]]-x[f[:,0]])
    for j in range(3): np.add.at(n,naht[f[:,j]],g)
    return unit(n)[naht]
o,w,_=vier(Gn); m=anteil>0
B,W=np.array(s['Bindung']),np.array(s['Gewicht'],float); B[m]=o[m]; W[m]=w[m]
N=np.array(s['Normalen'],float); N=np.where((np.abs(ve-v).sum(1)>1e-6)[:,None],unit(N+normal(ve)-normal(v)),N)
s.update(Punkte=ve.round(3).tolist(),Normalen=N.round(6).tolist(),Bindung=B.tolist(),Gewicht=W.round(5).tolist())
Path(NEU).open('x',encoding='utf8',newline='\n').write(json.dumps(s,separators=(',',':')))
