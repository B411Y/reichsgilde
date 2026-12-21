"""Blender -b --factory-startup -t 6 -P tools/modelle/kp1_gugel.py -- SCULTA RUNDE2 ZIEL
RUNDE2 enthält schnitt_m_m1.json und passant_probe.glb. Nur Männer, nur Gugel und Kutte.
"""
import sys
from pathlib import Path
sys.path.insert(0,str(Path.cwd()/'tools/modelle'))
import kp1_bauen as bau
from kp1_kontakt import Glb, zeigen, wege, daten, roh, norm
import numpy as np
import json

# Stützlinien von Stirn bis Brust in mm. Außenkante, dann die anschließenden
# Maschen der rechten Hälfte. Sculta spiegelt und führt den Auslauf zum Nacken.
STADT=[
(94,1744,[0,19,37,53,66,77,84,88],[116,114,109,99,85,68,48,27]),
(126,1729,[49,62,73,81,87,91,92],[110,99,84,67,48,29,10]),
(159,1701,[74,83,90,95,98,99],[98,82,65,46,27,9]),
(192,1661,[80,88,94,98,100,100],[93,77,60,43,26,10]),
(225,1625,[81,89,95,99,101,101,99,95,90],[93,77,61,45,29,13,-3,-18,-32]),
(258,1593,[81,89,95,99,101,102,100,96,90,82],[94,78,62,46,30,14,-2,-18,-33,-46]),
(291,1567,[55,68,80,89,95,98,98,96,91,85],[111,103,92,78,62,44,26,8,-11,-29]),
(324,1553,[0,22,43,62,77,89,98,102,103,101,94],[119,118,114,106,94,79,61,42,22,2,-18]),
(356,1543,[0,22,43,62,78,92,101,106,107,105],[114,112,107,98,86,70,51,31,10,-11])]
ARBEIT=[
(49,1720,[0,22,42,59,71,79],[162,159,150,136,114,87]),
(70,1702,[52,66,78,86,90,90],[155,141,121,98,73,48]),
(95,1673,[76,86,93,97,98],[147,127,104,79,54]),
(120,1637,[81,90,96,99,100],[143,123,101,77,53]),
(145,1604,[82,91,97,100,101],[142,122,100,77,53]),
(170,1574,[81,88,92,94,93,88,81,73],[139,125,107,86,64,42,20,1]),
(195,1547,[73,80,87,92,91,86,81,73],[145,132,111,92,71,48,26,6]),
(220,1522,[60,74,84,90,93,92,89,80],[146,133,116,94,71,48,24,3]),
(245,1495,[46,65,81,93,99,101,99,90],[126,115,100,81,61,39,17,-2]),
(270,1472,[0,28,56,79,96,108],[110,106,98,83,65,43])]
# Ringmitten am Hinterkopf, Genick und auf der Kragenrückseite.
TIEFE=[[-131,-129,-127,-125,-123,-121,-119,-118,-118,-119,-121,-123,-124],
       [-85,-85,-84,-82,-80,-78,-77,-78,-80,-84,-89,-95,-97]]

def formen(name,code):
    return bau.sculta(name,0,code+'\nform=sheet([p,[(x,y+1,z+1) for (x,y,z) in p]],t=0.01)')[0]

def gugel(id,g,alt):
    arbeit=id==2
    if arbeit:
        x,f,b,w=zeigen(g,'Nah_gugel',[5])
        uv=np.zeros((len(x),2))
        obj=None
    else:
        obj=json.loads((alt/'schnitt_m_m1.json').read_text())
        x,f,b,w=roh(g,0,alt)
        uv=np.array(obj['Muster'])
    x=x.astype(float)
    b=b.astype(int); w=w.astype(float); f=f.astype(int)
    profil=ARBEIT if arbeit else STADT
    mantel,saum=(680,764) if arbeit else (1168,1260)
    # Die alten Innenpunkte der Gesichtsöffnung werden für die Rundung wiederverwendet.
    start=len(x)-205
    naht=profil[:-1] if not arbeit else profil
    rand=[r[0] for r in naht]+[r[0]-1 for r in naht[:1:-1]]
    innen={j:k for i,j,k in f[mantel:mantel+2*len(rand):2]}
    assert set(innen)==set(rand)
    steuer={}
    for reihe,(i,h,breite,tiefe) in enumerate(profil):
        for j,(a,z) in enumerate(zip(breite,tiefe)):
            for seite in (1,-1):
                k=i+j if seite>0 or a==0 else profil[reihe+1][0]-1-j if breite[0]!=0 else i-j
                if breite[0]==0 and j and seite<0:
                    k=i+(21 if i==49 else 24 if arbeit else 32)-j
                # Bei geschlossenen Ringen durch das Vorzeichen kontrollieren.
                if abs(x[k,0])>1:assert x[k,0]*seite>0,(i,j,k,x[k])
                if arbeit and i>=170 and j>=2:continue
                steuer[k]=(seite,a,z,x[k,1],h,j,2.3 if arbeit and i>=170 else len(breite),abs(x[k,0]),x[k,2])
    p=formen('falllinie'+str(id),'p=[linie(s,a,z,y,h,j,n,u,v) for (s,a,z,y,h,j,n,u,v) in '+bau.liste(steuer.values())+']')
    x[list(steuer)]=p[:len(steuer)]
    # Oberkante über dem Auge mit kubischen Zwischenpunkten. Die Stützpunkte
    # des inneren Umschlags und der Mantelfläche teilen die gleiche Bindung.
    n=len(rand)
    code='p=[bogen(a,b,c,d,e,f,g,h,i,j,k,l) for (a,b,c,d,e,f,g,h,i,j,k,l) in '+bau.liste(
        x[[rand[q%n] for q in range(i-1,i+3)]].flatten() for i in range(n))+']'
    p=formen('bogen'+str(id),code)[:n]
    a=np.array(rand);c=np.roll(a,-1)
    def erweitern(punkte,b1,w1,uv1):
        nonlocal x,b,w,uv
        idx=np.arange(len(x),len(x)+len(punkte))
        x=np.vstack((x,punkte));b=np.vstack((b,b1));w=np.vstack((w,w1));uv=np.vstack((uv,uv1))
        return idx
    gew=[]
    for i,j in zip(a,c):
        mix={}
        for k in (i,j):
            for kn,v in zip(b[k],w[k]):mix[kn]=mix.get(kn,0)+v/2
        werte=sorted(mix.items(),key=lambda z:-z[1])[:4]
        gew.append(werte+[(0,0)]*(4-len(werte)))
    mix=np.array(gew)
    mid=erweitern(p,mix[:,:,0].astype(int),mix[:,:,1]/mix[:,:,1].sum(1)[:,None],(uv[a]+uv[c])*.5)
    paar={(i,j):k for i,j,k in zip(a,c,mid)}
    stoff=[]
    for tri in f[:mantel]:
        for i,j,k in (tri,np.roll(tri,1),np.roll(tri,2)):
            if (i,j) in paar:
                stoff.extend([(i,paar[i,j],k),(paar[i,j],j,k)])
                break
        else:stoff.append(tri)
    assert len(stoff)==mantel+n
    ring=np.column_stack([a,mid]).flatten()
    # Tangente am Bogen, Flächennormale und Richtung ins Gesichtsfeld.
    normal=bau.normal(x,np.array(stoff))[ring]
    tangente=norm(x[np.roll(ring,-1)]-x[np.roll(ring,1)])
    quer=norm(np.cross(tangente,normal))
    normal=norm(np.cross(quer,tangente))
    code='p=[saum(x,y,z,a,b,c,d,e,f,t) for (x,y,z,a,b,c,d,e,f,t) in '+bau.liste(
        (*x[i],*u,*v,t) for t in (.25,.5,.75,1) for i,u,v in zip(ring,normal,quer))+']'
    p=formen('saum'+str(id),code)[:8*n].reshape(4,-1,3)
    vorne=ring
    ende=len(stoff)
    for nr,lage in enumerate(p):
        if nr==3:
            hinten=np.empty_like(ring)
            hinten[::2]=[innen[i] for i in a]
            x[hinten[::2]]=lage[::2]
            hinten[1::2]=erweitern(lage[1::2],b[mid],w[mid],uv[mid])
        else:hinten=erweitern(lage,b[ring],w[ring],uv[ring])
        for i,j,k,l in zip(vorne,np.roll(vorne,-1),hinten,np.roll(hinten,-1)):
            stoff.extend([(j,i,k),(j,k,l)])
        vorne=hinten
    stoff.extend(f[mantel+2*n:saum])
    # Frei ab dem sechsten Ring. Drei weich ineinander übergehende Gelenke.
    z=TIEFE[int(arbeit)]
    p=formen('ruecken'+str(id),'p=[ruecken(x,y,z,m,t) for (x,y,z,m,t) in '+bau.liste(
        (*x[i],bau.FALL[int(arbeit)][(i-start)//12][1],z[(i-start)//12-5]) for i in range(start+60,start+205))+']')
    x[start+60:start+205]=p[:145]
    achse=[x[start+i*12:start+i*12+12].mean(0) for i in (9,13)]+[x[start+204]]
    if arbeit:
        # Die Hilfsknochen erben die Ruhepose des jeweiligen Körperknochens.
        bind=g.skin['inverseBindMatrices']
        inv=g.arr(bind)
        zusatz=[]
        def gelenk(nr,name):
            i=g.names.index(name)
            knoten=g.j['nodes'][g.skin['joints'][i]]
            knoten.setdefault('children',[]).append(len(g.j['nodes']))
            g.skin['joints'].append(len(g.j['nodes']))
            g.j['nodes'].append(dict(name='Gugel_'+str(nr)+'_'+name))
            zusatz.append(inv[i])
            return len(g.skin['joints'])-1
        hilfe=[gelenk(j,n) for j,n in enumerate(('Head','Neck','UpperChest'))]
        neu=np.vstack([inv,zusatz])
        g.j['accessors'][bind].update(count=len(neu),bufferView=len(g.j['bufferViews']))
        g.j['bufferViews'].append(dict(buffer=0,byteOffset=len(g.b),byteLength=neu.nbytes))
        g.b.extend(neu.tobytes())
    else:
        obj['Kette']=np.round(achse,3).tolist()
        obj['Knochen']=g.names+['Gugel_0','Gugel_1','Gugel_2']
        obj['Teile']=dict(Gugel=ende,Saum=len(stoff),Zipfel=len(stoff)+len(f)-saum)
        griffe=[[(i,1)] for i in [g.names.index('Head'),*range(len(g.names),len(g.names)+3)]]
    for i in range(start,start+205):
        r=(i-start)//12
        if arbeit:
            t=np.clip((r-5)/4,0,1)
            b[i]=[ *hilfe,g.names.index('Head') ]
            w[i,3]=w[i,0]*(1-t)
            w[i,0]*=t
            continue
        pos=np.interp(r,[5,9,13,17],[0,1,2,3])
        j=min(int(pos),2)
        b[i]=0;w[i]=0
        for k,(kn,v) in enumerate([(kn,v*anteil) for t,anteil in [(j,1-pos+j),(j+1,pos-j)] for kn,v in griffe[t]]):
            b[i,k]=kn;w[i,k]=v
    if arbeit:
        # Seitlich fällt der Kragen über die Schulter. Vorne beim Zapfen und
        # hinten beim Rechnen bleibt das Armloch frei. Innen- und Außensaum
        # um denselben Betrag absenken, zum Hals hin weich auslaufen lassen.
        fall=[0,0,0,0,0,0,13,21,12,0,0,0,0]
        lagen=[(270,.12),(294,.36),(318,.68),(342,1),(384,1)]
        reihen=[(i+j,teil*fall[min(j,24-j)]) for i,teil in lagen for j in range(24)]
        p=formen('schulter','p=[schulter(x,y,z,h) for (x,y,z,h) in '+bau.liste(
            (*x[i],h) for i,h in reihen)+']')
        x[[i for i,h in reihen]]=p[:len(reihen)]
    return x,np.vstack([stoff,f[saum:]]),b,w,uv,obj

def normal(x,f,arbeit):
    # Der sehr kurze Umschlag soll die Normalen der langen Außenbahn
    # nicht nach innen ziehen. Nur die Stirnpartie erhält den weichen
    # Verlauf der Scheitelwölbung. Innenkante und Zipfel bleiben separat.
    n=bau.normal(x,f)
    y,z,breite,hoehe,tiefe=(1654,55,99,98,110) if arbeit else (1701,6,98,111,113)
    d=x-[0,y,z]
    aus=norm(d/np.square([breite,hoehe,tiefe]))
    t=bau.glatt((d[:,2]-5)/50)*bau.glatt((d[:,1]+18)/37)
    t*=1-bau.glatt((d[:,1]-67)/35)
    k,m=(366,613) if arbeit else (612,863)
    t[k:m]=0
    t[m+(18 if arbeit else 14):]=0
    return norm(n+(aus-n)*t[:,None]*.93)

def export(g,teil,ziel):
    x,f,b,w,*_=teil
    teile={}
    for name in ('Nah_gugel','Nah_kutte','Fern_gugel','Fern_kutte'):
        a,alt=daten(g,name)
        zone=a['TEXCOORD_0'][:,0].round()
        wahl,rest=np.unique(alt[zone[alt[:,0]]!=5],return_inverse=True)
        neu=dict(POSITION=x/1000,NORMAL=normal(x,f,True),JOINTS_0=b,WEIGHTS_0=w,
            TEXCOORD_0=np.tile([5,-255],(len(x),1)),COLOR_0=np.tile([65535]*4,(len(x),1)))
        teile[name]=(name,wahl,neu,np.vstack([rest.reshape(-1,3),f+len(wahl)]))
    bau.schreiben(g,teile,ziel/'passant_probe.glb')

if __name__=='__main__':
    bau.exe,alt,bau.ziel=map(Path,sys.argv[sys.argv.index('--')+1:])
    bau.ziel.mkdir()
    bau.vorlage=(Path(__file__).parent/'kp1_gugel.sculta').read_text(encoding='utf8')+'\n'
    stadt=gugel(0,Glb(wege[0]),alt)
    x,f,b,w,uv,obj=stadt
    obj.update(Punkte=x.round(3).tolist(),Normalen=normal(x,f,False).round(6).tolist(),
        Muster=uv.round(5).tolist(),Bindung=b.tolist(),Gewicht=w.round(7).tolist(),Dreiecke=f.tolist())
    with (bau.ziel/'schnitt_m_m1.json').open('x') as out:
        json.dump(obj,out,separators=(',',':'))
    g=Glb(str(alt/'passant_probe'))
    export(g,gugel(2,g,alt),bau.ziel)
