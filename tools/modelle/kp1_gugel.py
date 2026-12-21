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
(94,1744,[0,19,37,53,66,77,84,88],[110,107,99,89,76,62,45,26]),
(126,1729,[49,62,73,81,87,91,92],[108,92,77,61,44,27,10]),
(159,1701,[74,83,90,95,98,99],[105,83,63,45,27,9]),
(192,1661,[80,88,94,98,100,100],[101,81,62,44,26,10]),
(225,1625,[81,89,95,99,101,101,99,95,90],[97,79,61,45,29,13,-3,-18,-32]),
(258,1593,[81,89,95,99,101,102,100,96,90,82],[94,78,62,46,30,14,-2,-18,-33,-46]),
(291,1567,[55,68,80,89,95,98,98,96,91,85],[111,103,92,78,62,44,26,8,-11,-29]),
(324,1553,[0,22,43,62,77,89,98,102,103,101,94],[119,118,114,106,94,79,61,42,22,2,-18]),
(356,1543,[0,22,43,62,78,92,101,106,107,105],[114,112,107,98,86,70,51,31,10,-11])]
ARBEIT=[
(49,1720,[0,22,42,59,71,79],[157,153,144,130,110,85]),
(70,1702,[52,66,78,86,90,90],[155,135,115,94,71,48]),
(95,1673,[76,86,93,97,98],[152,127,102,78,54]),
(120,1637,[81,90,96,99,100],[148,124,101,77,53]),
(145,1604,[82,91,97,100,101],[145,122,100,77,53]),
(170,1574,[81,88,92,94,93,88,81,73],[142,125,107,86,64,42,20,1]),
(195,1547,[73,80,87,92,91,86,81,73],[145,132,111,92,71,48,26,6]),
(220,1522,[60,74,84,90,93,92,89,80],[146,133,116,94,71,48,24,3]),
(245,1495,[46,65,81,93,99,101,99,90],[126,115,100,81,61,39,17,-2]),
(270,1472,[0,28,56,79,96,108],[110,106,98,83,65,43])]
# Y, Z, Halbbreite, vertikale und rückwärtige Halbachse, seitlicher Fall (mm).
# Am Umschlag drehen sich die Querschnitte mit der Falllinie. Die Innenseite
# folgt dicht dem Kopf, der freie Rücken des Schlauchs rundet sich nach außen.
BAHN=[
[(1776,-100,24,16,6,0),(1774,-106,26,14.5,8,0),(1768,-111,28,10,10,0),
 (1757,-113,29,5,11,0),(1744,-113,30,1.5,10,0),(1728,-112,30,0,9,0),
 (1712,-110.8,30,0,7.6,1),(1696,-109.6,30,0,6.4,2),(1676,-103.4,30,0,5.2,4),
 (1655,-95,29,0,4.2,6),(1634,-89,29,0,3.8,7),(1613,-83.7,28,0,3.5,7),
 (1593,-84.4,27,0,3.2,6),(1573,-94,26,0,2.8,4),(1545,-111,25,0,2.8,2),
 (1515,-123,23,0,2.8,0),(1483,-137,18,0,2.6,-2),(1460,-146,0,0,0,-2)],
[(1719,-51,25,14,6,0),(1717,-57,27,12.5,8,0),(1710,-62,28,9,10,0),
 (1699,-64.5,29,4.5,11,0),(1686,-65,30,1.5,10,0),(1672,-64.2,30,0,9,0),
 (1656,-62.8,30,0,7.6,1),(1637,-61.6,30,0,6.4,2),(1619,-60.4,30,0,5.2,4),
 (1601,-59,29,0,4.2,6),(1583,-58.1,29,0,3.8,7),(1565,-57.3,28,0,3.5,7),
 (1547,-59.6,27,0,3.2,6),(1529,-65,26,0,2.8,4),(1500,-70,25,0,2.8,2),
 (1472,-76.65,23,0,2.8,0),(1443,-88.65,18,0,2.6,-2),(1420,-98,0,0,0,-2)]]
# Gewichte der Rückenmitte auf die drei Federgriffe abbilden.
HALT=[(1625,1,0,0),(1593,.84,.16,0),(1571,.5,.5,0),(1557,.16,.84,0),
  (1546,0,1,0),(1523,0,.84,.16),(1501,0,.48,.52),(1479,0,.14,.86),(1458,0,.06,.94)]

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
    # Glatte Stirnfläche. Den Saum festhalten und nur die innere Bahn entspannen.
    for lauf in range(2):
        nachbarn={}
        for dreieck in stoff:
            for i in dreieck:
                if i not in ring and x[i,1]>(1637 if arbeit else 1660) and x[i,2]>(22 if arbeit else -18) and i>=(70 if arbeit else 94):
                    nachbarn.setdefault(i,set()).update(int(q) for q in dreieck if q!=i)
        code='p=[glatt(x,y,z,a,b,c) for (x,y,z,a,b,c) in '+bau.liste(
            (*x[i],*x[sorted(js)].mean(0)) for i,js in nachbarn.items())+']'
        x[list(nachbarn)]=formen('stirn'+str(id)+'_'+str(lauf),code)[:len(nachbarn)]
    if arbeit:
        # Am linken Stirneck die Diagonale wie rechts zum nächsten inneren
        # Punkt legen. Die alte lange Diagonale überspannte den Umschlag.
        for nr,tri in enumerate(stoff):
            if tuple(tri)==(69,93,49):stoff[nr]=(69,93,630)
            if tuple(tri)==(630,49,93):stoff[nr]=(69,630,49)
        # Breitere Stützreihe zwischen Stirnsaum und Scheitel. Die Punkte
        # auf beiden Schläfen teilen sich dasselbe Höhenprofil.
        band=[(27,1721,146),(46,1717,133),(60,1714,118),(70,1712,101),(75,1711,81)]
        code='p=[(s*x,y,z) for (s,x,y,z) in '+bau.liste((s,*p) for s in (1,-1) for p in band)+']'
        x[[50,51,52,53,54,69,68,67,66,65]]=formen('schlaefe',code)[:10]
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
    bahn=BAHN[int(arbeit)]
    p=formen('ruecken'+str(id),'p=[schlauch(i*pi/6,h,z,w,d,n,f) for (i,h,z,w,d,n,f) in '+bau.liste(
        (i%12,*bahn[i//12]) for i in range(205))+']')
    x[start:start+205]=p[:205]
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
        hilfe=list(range(len(g.names),len(g.names)+3))
    hoehen=np.array(HALT)[::-1].T
    for i in range(start,start+205):
        r=(i-start)//12
        h=bahn[r][0]
        t=np.clip((r-5)/4,0,1)
        kopf,hals,brust=[np.interp(h,hoehen[0],v) for v in hoehen[1:]]
        if arbeit:
            # Beim Kauern staucht sich der Nacken. Last früher auf den Hals
            # geben, erst unter dem Kragen ganz an die Brust übergeben.
            kopf,hals,brust=(1,0,0) if r<9 else (0,0,1)
        if arbeit and 9<=r<=14:
            kopf,hals,brust=[(.94,.06,0),(.73,.27,0),(.53,.47,0),(.32,.68,0),(.12,.76,.12),(0,.38,.62)][r-9]
        b[i]=[*hilfe,g.names.index('Head')]
        w[i]=[kopf*t,hals,brust,kopf*(1-t)]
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
    ende=698 if arbeit else 1182
    flaeche=bau.normal(x,f[:ende])
    aussen=(np.linalg.norm(flaeche,axis=1)>.5)&(x[:,1]>(1590 if arbeit else 1630))
    n[aussen]=flaeche[aussen]
    y,z,breite,hoehe,tiefe=(1654,55,99,98,110) if arbeit else (1701,6,98,111,113)
    d=x-[0,y,z]
    aus=norm(d/np.square([breite,hoehe,tiefe]))
    t=bau.glatt((d[:,2]-5)/50)*bau.glatt((d[:,1]+18)/37)
    t*=1-bau.glatt((d[:,1]-83)/30)
    k,m=(366,613) if arbeit else (612,863)
    t[k:m]=0
    t[m+(18 if arbeit else 14):]=0
    return norm(n+(aus-n)*t[:,None]*(.36 if arbeit else .85))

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
