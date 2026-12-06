"""Nachbearbeitung der gebackenen Wappenwand-Verdeckung (wie wohnhaus_mensch_s1_g1.uv2_und_ao): mitteln aus 4x4, weich zeichnen in den Inseln, Rand 6 Bildpunkte,
nur in den Inseln der Wappenwand (und deren Rand ausserhalb fremder Inseln) in eine Kopie des Atlas schreiben.
Aufruf: python ao_nach.py <glb> <roh.npy> <atlas_in.png> <atlas_aus.png|-> <spalte> <zeile_oben>"""
import sys; sys.path.insert(0,'.')
from glbio import *
import numpy as np
from PIL import Image
glb,roh,atl_in,atl_aus,spalte,zeile=sys.argv[1:7]; spalte=int(spalte); zeile=int(zeile)
Z=512; UE=4; F=Z*UE
j,b=lade(glb)
def raster(tris,N):
    m=np.zeros((N,N),bool)
    for a,b_,c in tris:
        x0,x1=max(int(min(a[0],b_[0],c[0]))-1,0),min(int(max(a[0],b_[0],c[0]))+2,N); y0,y1=max(int(min(a[1],b_[1],c[1]))-1,0),min(int(max(a[1],b_[1],c[1]))+2,N)
        if x0>=x1 or y0>=y1: continue
        xx,yy=np.meshgrid(np.arange(x0,x1)+0.5,np.arange(y0,y1)+0.5)
        k1=(b_[0]-a[0])*(yy-a[1])-(b_[1]-a[1])*(xx-a[0]); k2=(c[0]-b_[0])*(yy-b_[1])-(c[1]-b_[1])*(xx-b_[0]); k3=(a[0]-c[0])*(yy-c[1])-(a[1]-c[1])*(xx-c[0])
        m[y0:y1,x0:x1]|=((k1>=0)&(k2>=0)&(k3>=0))|((k1<=0)&(k2<=0)&(k3<=0))
    return m
def tris_von(mesh,N):
    T=[]
    for pr in mesh['primitives']:
        if 'TEXCOORD_1' not in pr['attributes']: continue
        U=acc_werte(j,b,pr['attributes']['TEXCOORD_1']); I=[x[0] for x in acc_werte(j,b,pr['indices'])]
        P=[((u*4-spalte)*N,(v*4-zeile)*N) for u,v in U]
        for t in range(0,len(I),3): T.append((P[I[t]],P[I[t+1]],P[I[t+2]]))
    return T
wm=[m for m in j['meshes'] if m['name']=='Schmuck_Wappenwand'][0]
fremd=[m for n in j['nodes'] if 'mesh' in n and n['name']!='Schmuck_Wappenwand' for m in [j['meshes'][n['mesh']]]]
# Insel-Masken
f_drin=raster(tris_von(wm,F),F)
zahl_f=f_drin.reshape(Z,UE,Z,UE).sum(axis=(1,3)); drin=zahl_f>0
fr=np.zeros((Z,Z),bool)
for m in fremd: fr|=raster(tris_von(m,Z),Z)          # Pixelmitte in fremder Insel
fr_f=np.zeros((F,F),bool)
roh_g=np.load(roh)
grau=(roh_g*f_drin).reshape(Z,UE,Z,UE).sum(axis=(1,3))/np.maximum(zahl_f,1)
def nachbarn(feld,maske):
    s=feld*maske; z=maske.astype(np.float32)
    S,Zn=s.copy(),z.copy()
    for ax,sh in ((0,1),(0,-1),(1,1),(1,-1)):
        S=S+np.roll(s,sh,ax); Zn=Zn+np.roll(z,sh,ax)
    return S,Zn
S,Zn=nachbarn(grau,drin); grau=np.where(drin,S/np.maximum(Zn,1),grau)
gef=drin.copy()
for _ in range(6):
    S,Zn=nachbarn(grau,gef); neu=~gef&(Zn>0); grau=np.where(neu,S/np.maximum(Zn,1),grau); gef|=neu
rand=gef&~drin
schreib=drin|(rand&~fr)          # Insel: immer; Rand: nur wo keine fremde Insel liegt
print('Bildpunkte Insel',int(drin.sum()),'Rand',int(rand.sum()),'davon in fremder Insel (nicht beschrieben)',int((rand&fr).sum()),'beschrieben',int(schreib.sum()))
Ai=np.array(Image.open(atl_in).convert('RGB'))
zl=Ai[zeile*Z:(zeile+1)*Z,spalte*Z:(spalte+1)*Z,0].astype(float)/255
neu8=np.clip(np.round(grau*255),0,255).astype(np.uint8)
alt8=Ai[zeile*Z:(zeile+1)*Z,spalte*Z:(spalte+1)*Z,0]
d=np.abs(neu8.astype(int)-alt8.astype(int))
print('Vergleich in Insel: mittlere Abweichung (0..255) alt/neu',round(float(d[drin].mean()),2),'Median',float(np.median(d[drin])),'95-%',float(np.percentile(d[drin],95)),'mittlere Verdeckung alt',round(float(1-alt8[drin].mean()/255),3),'neu',round(float(1-neu8[drin].mean()/255),3))
if atl_aus!='-':
    Ao=Ai.copy()
    blk=Ao[zeile*Z:(zeile+1)*Z,spalte*Z:(spalte+1)*Z]
    for c in range(3): blk[...,c]=np.where(schreib,neu8,blk[...,c])
    Image.fromarray(Ao).save(atl_aus)
    A1=np.array(Image.open(atl_in).convert('RGB')); A2=np.array(Image.open(atl_aus).convert('RGB'))
    ch=(A1!=A2).any(axis=2)
    print('geaenderte Bildpunkte im Atlas',int(ch.sum()),'(Zelle',spalte,zeile,') ausserhalb der Zelle',int(ch.sum()-ch[zeile*Z:(zeile+1)*Z,spalte*Z:(spalte+1)*Z].sum()),' ausserhalb beschriebener Menge',int((ch[zeile*Z:(zeile+1)*Z,spalte*Z:(spalte+1)*Z]&~schreib).sum()))
