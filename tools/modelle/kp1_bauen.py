"""KP-1 Runde 2. Blender -b --factory-startup -t 6 -P kp1_bauen.py -- SCULTA VORHER ZIEL
Eingabe: beide Menschen-GLB und beide Schnitt-JSON aus 58b4ef51f.
Sculta 0.4.7 formt die Netze. Blender übernimmt Bindungen, UV, Normalen und Export.
Alle drei Pfade absolut, ZIEL neu. Steuerdateien und OBJ bleiben im Zielordner.
"""
import sys, subprocess, json, struct
from pathlib import Path
import numpy as np
sys.dont_write_bytecode=True
D=Path(__file__).parent
sys.path.insert(0,str(Path.cwd()/'tools/modelle'))
from kp1_kontakt import Glb, wege, daten, zeigen, roh, norm, glatt

def sculta(name,mitte,code):
    datei=ziel/(name+'.sculta')
    obj=datei.with_suffix('.obj')
    datei.write_text(f'mitte={mitte}\n'+vorlage+code+'\n',encoding='utf8')
    ergebnis=subprocess.run([exe,'eval','--no-strict','-o',obj,datei],check=False,timeout=40,stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                   creationflags=0x08000040 if sys.platform=='win32' else 0)
    if ergebnis.returncode:raise ValueError(ergebnis.stdout.decode()[:500])
    # Der Echtzeitstoff verwendet die Mittelfläche der Sculta-Bahn, der
    # übernommene Saum hat eigene Dicke. Nur eine Seite pro Viereck exportieren.
    v=[]; quads=[]
    for line in obj.read_text().splitlines():
        if line.startswith('v '): v.append(list(map(float,line.split()[1:])))
        if line.startswith('f '):
            q=np.array(line.split()[1:],int)-1
            if (q%2==0).all(): quads.append(q//2)
    return np.array(v).reshape(-1,2,3).mean(1).round(3),np.array(quads)

def liste(zeilen):
    return '['+','.join('('+','.join(str(round(float(x),6)) for x in z)+')' for z in zeilen)+']'

def dreiecke(q):
    # Gleiche Diagonale wie bei den vorhandenen Schnitten.
    return np.vstack([q[:,[0,3,1]],q[:,[1,3,2]]])

def normal(x,f,leinen=False):
    n=np.zeros_like(x,dtype=float)
    a,b,c=x[f].transpose(1,0,2)
    m=norm(np.cross(b-a,c-a))
    for j in range(3):np.add.at(n,f[:,j],m)
    n=norm(n)
    if leinen:
        # Am Stirnbogen soll die dünne, umgelegte Unterkante keinen
        # Schattenstreifen auf der äußeren Stoffbahn erzeugen. Die Fläche
        # behält ihre Passform und bekommt durchgehende Scheitelnormalen.
        stadt=x[:,1].max()>1650
        y,z,breite,hoehe,tiefe=(1585,-35,78,83,93) if stadt else (1520,47,80,85,96)
        delta=x-[0,y,z]
        richtung=norm(delta/np.square([breite,hoehe,tiefe]))
        anteil=glatt((delta[:,2]+8)/47)*glatt((delta[:,1]+29)/30)
        anteil*=1-glatt((delta[:,1]-44)/28)
        n=norm(n+(richtung-n)*anteil[:,None])
    return n

# Je Höhenring: Breitenfaktor, Absenkung, Tiefe, hintere Ausformung, Stirnausgleich.
PASS=[
[(1,-6,1,0,0),(.98,-5.7,.98,0,0),(.986,-4,.988,8,0),(.985,-3,.99,10,0),(.975,-1,.99,1,0),(.97,-1,.99,0,0),(.975,0,.99,0,0),(.97,0,.99,0,0)],
[(1,-4,1,0,0),(.993,-3.6,.994,0,0),(.98,-2,.99,0,0),(.967,-1,.98,0,0),(.962,-5,.99,0,10),(.966,0,.99,0,6),(.974,0,.99,0,0),(.947,0,.99,0,0),(.957,0,.99,0,0)],
[(1,-10,1,0,0),(.99,-7,1,0,0),(.996,-2,1.02,11,0),(.966,-3,1.01,12,0),(.97,-1,.995,2,0),(.962,0,.97,0,0),(.94,0,.95,0,0),(.95,0,.97,0,0)],
[(1,-10,1,0,0),(.96,-9,.98,0,0),(.93,-7,.977,0,0),(.921,-6,.966,0,9),(.93,0,.961,0,5),(.936,0,.963,0,0),(.947,0,.97,0,0),(.944,0,.98,0,0),(.955,0,.99,0,0)]]
# Höhe, Tiefe, halbe Breite, Höhen- und Tiefenanteil des Querschnitts, seitlicher Fall.
FALL=[
[(1776,-100,24,16,6,0),(1776,-112,20,13,5,0),(1771,-122,17,9,7,0),(1763,-128,15,5,8,0),(1750,-131,14,2,8,0),(1735,-132,13,1,7,0),(1717,-132,12,0,6.6,1),(1697,-131,11,0,6,2),(1676,-129,10,0,5.6,4),(1655,-126,9.5,0,5,6),(1634,-123,9,0,4.7,7),(1613,-122,8,0,4.5,7),(1593,-124,7.5,0,4.1,6),(1573,-130,7,0,4,4),(1553,-139,6,0,3.8,2),(1533,-150,5,0,3.2,0),(1515,-161,4,0,2.5,-2),(1512,-163,.0002,0,.0002,-2)],
[(1719,-51,25,14,6,0),(1718,-64,21,12,6,0),(1713,-74,18,8,7,0),(1703,-81,16,4,8,0),(1690,-84,14,2,8,0),(1674,-85,13,0,7,0),(1656,-85,12,0,6.4,1),(1637,-84,11,0,6,2),(1619,-82,10,0,5.6,4),(1601,-80,9.5,0,5.2,6),(1583,-78,9,0,5,7),(1565,-77,8,0,4.6,7),(1547,-78,7.5,0,4.3,6),(1529,-81,7,0,4,4),(1511,-86,6,0,3.5,2),(1493,-94,5,0,3.2,0),(1475,-104,4,0,2.5,-2),(1472,-106,.0002,0,.0002,-2)]]
def schnitt(id,g):
    m=32 if id<2 else 24
    if id<2:
        obj=json.loads((alt/('schnitt_'+Path(wege[id]).name+'.json')).read_text())
        x,f,b,w=roh(g,id,alt)
        uv=np.array(obj['Muster'])
    else:
        x,f,b,w=zeigen(g,'Nah_'+('haube' if id==3 else 'gugel'),[5])
        uv=np.zeros((len(x),2))
    x=x.astype(float)
    ring=[[0]]
    start=1
    for j in range(1,len(PASS[id])):
        ende=start+m+int(j>=(5 if id<2 else 4))
        ring.append(list(range(start,ende)))
        start=ende
    # Saum innen und außen mit derselben Passform führen.
    mantel=[1184,544,696,456][id]
    rand={}
    for i,j,k in f[mantel:mantel+60:2]:rand[k]=j
    ids={i:j for j,row in enumerate(ring) for i in row}
    ids.update({k:ids[j] for k,j in rand.items() if j in ids})
    # Sculta berechnet die Koordinaten der vorhandenen Kontrollpunkte.
    params=[(*x[i],*PASS[id][j]) for i,j in ids.items()]
    mitte=[6,-35,55,47][id]
    a='[passform(x,y,z,s,h,t,b,l) for (x,y,z,s,h,t,b,l) in '+liste(params)+']'
    p,_=sculta('sitz'+str(id),mitte,'punkte='+a+'\nform=sheet([punkte,[(x,y+1,z+1) for (x,y,z) in punkte]],t=0.01)')
    x[list(ids)]=p[:len(ids)]
    if not id%2:
        # Der Rand der Aussparung ist der erste Ring derselben Stoffbahn.
        # Die drei inneren Indizes und der frühere Schlauch sind nicht Teil des Exports.
        f=f[:1276 if id==0 else 780]
        c=m//2
        rand=[ring[j][c+i] for j,i in [(2,0),(2,1),(2,2),(3,2),(4,2),(4,1),(4,0),(4,-1),(4,-2),(3,-2),(2,-2),(2,-1)]]
        f=f[~np.isin(f,rand+ring[3][c-1:c+2]).all(1)]
        fall=FALL[id//2]
        code='ansatz='+liste(x[rand])+'\nzipfel=sheet([ansatz]+[bahn(h,z,w,d,n,f) for (h,z,w,d,n,f) in '+liste(fall)+'],closed=true,t=0.01)'
        p,q=sculta('fall'+str(id),mitte,code)
        assert np.allclose(p[:12],x[rand],atol=.001) and len(q)==12*len(fall)
        basis=len(x)
        mapping=np.r_[rand,np.arange(basis,basis+len(p)-12)]
        mapping[-12:]=mapping[-12]
        neu=mapping[dreiecke(q)]
        neu=neu[(np.diff(np.sort(neu,axis=1),axis=1)>0).all(1)]
        x=np.vstack([x,p[12:]])
        f=np.vstack([f,neu])
        t=np.repeat(np.minimum(np.arange(len(fall))/(len(fall)-2),1.),12)
        if id==0:
            obj['Kette']=[p[i:i+12].mean(0).round(3).tolist() for i in (12,120,len(p)-12)]
            a=glatt((t-.05)/.38);r=glatt((t-.44)/.5)
            bones=[g.names.index('Head'),len(g.names),len(g.names)+1,0]
            obj['Teile']={'Gugel':mantel-16,'Saum':1276-16,'Zipfel':len(f)}
        else:
            a=glatt((t-.46)/.54);r=.65*glatt((t-.67)/.33)
            bones=[g.names.index(n) for n in ('Head','Neck','UpperChest')]+[0]
        b=np.vstack([b,np.tile(bones,(len(t),1))])
        w=np.vstack([w,np.column_stack([1-a,a-r,r,t*0])])
        uv=np.vstack([uv,np.column_stack([.5+p[12:,0]/420,.25+t*.62])])
    auswahl,f=np.unique(f,return_inverse=True)
    return x[auswahl],f.reshape(-1,3),b[auswahl],w[auswahl],uv[auswahl],obj if id<2 else None

def packen(g):
    # Die frühen KP-1-Exporte ließen alte, unreferenzierte Zugriffe im GLB.
    # Nur die aktiven Daten des jeweiligen Arbeitsmodells ausgeben.
    j=g.j
    assert not j.get("images") and not j.get("extensionsUsed")
    referenzen=[]
    for mesh in j["meshes"]:
        for p in mesh["primitives"]:
            referenzen.append((p,"indices"))
            for felder in [p["attributes"],*p.get("targets",[])]:
                referenzen.extend((felder,k) for k in felder)
    for clip in j["animations"]:
        for spur in clip["samplers"]:
            referenzen.extend([(spur,"input"),(spur,"output")])
    referenzen.extend((haut,"inverseBindMatrices") for haut in j["skins"])
    belegt=sorted({d[k] for d,k in referenzen})
    neu={alt:i for i,alt in enumerate(belegt)}
    for d,k in referenzen:
        d[k]=neu[d[k]]
    j["accessors"]=[j["accessors"][i] for i in belegt]
    daten=bytearray()
    ansichten=[]
    index={}
    for a in j["accessors"]:
        assert "sparse" not in a
        i=a["bufferView"]
        if i not in index:
            v=j["bufferViews"][i].copy()
            start=v.get("byteOffset",0)
            daten.extend(bytes(-len(daten)%4))
            v["byteOffset"]=len(daten)
            daten.extend(g.b[start:start+v["byteLength"]])
            index[i]=len(ansichten)
            ansichten.append(v)
        a["bufferView"]=index[i]
    j["bufferViews"]=ansichten
    g.b=daten

def schreiben(g,d,name):
    j=g.j
    # Jeder geänderte Zugriff erhält einen eigenen Bereich. Unveränderte Spuren bleiben bytegleich.
    def neu(i,x):
        a=j['accessors'][i].copy()
        x=x.astype(g.arr(i).dtype)
        a.update(count=len(x),bufferView=len(j['bufferViews']),byteOffset=0)
        for k,fn in [('min',np.min),('max',np.max)]:
            if k in a:a[k]=fn(x,axis=0).tolist()
        g.b.extend(bytes(-len(g.b)%4))
        j['bufferViews'].append(dict(buffer=0,byteOffset=len(g.b),byteLength=x.nbytes))
        g.b.extend(x.tobytes());j['accessors'].append(a)
        return len(j['accessors'])-1
    for ziel,(quelle,wahl,zusatz,faces) in d.items():
        p=g.ms[ziel][0];q=g.ms[quelle][0]
        assert len(p.get('targets',[]))==len(q.get('targets',[]))
        for k,i in list(q['attributes'].items()):
            x=g.arr(i)[wahl]
            if k in zusatz:x=np.vstack([x,zusatz[k]])
            p['attributes'][k]=neu(i,x)
        for a,b in zip(p.get('targets',[]),q.get('targets',[])):
            for k,i in list(b.items()):
                x=g.arr(i)[wahl]
                a[k]=neu(i,np.vstack([x,np.zeros((len(zusatz.get('POSITION',[])),3))]))
        p['indices']=neu(q['indices'],faces.reshape(-1,1))
    packen(g)
    j['buffers'][0]['byteLength']=len(g.b)
    g.b.extend(bytes(-len(g.b)%4))
    text=json.dumps(j,separators=(',',':')).encode()
    text+=b' '*(-len(text)%4)
    with name.open('xb') as f:
        f.write(struct.pack('<4sIIII',b'glTF',2,len(text)+len(g.b)+28,len(text),0x4e4f534a))
        f.write(text);f.write(struct.pack('<I4s',len(g.b),b'BIN\0'));f.write(g.b)



# Radien der Hüte in X und Z, Versatz und Faltenmaß in mm.
PROFILE={
(0,'barett'):[(1731,85,103,0,0,0),(1741,85,103,0,0,0),(1744,86,103,0,0,0),(1747,96,109,-3,1,.6),(1755,103,111,-6,5,1.3),(1768,105,109,-7,7,1.4),(1781,99,102,-7,7,1),(1793,85,87,-6,5,.7),(1802,65,68,-4,3,.45),(1808,37,42,-2,1,.25),(1810,.0002,.0002,0,0,0)],
(2,'barett'):[(1696,101,118,0,0,0),(1706,101,118,0,0,0),(1709,102,118,0,0,0),(1711,109,120,-3,1,.6),(1718,112,121,-5,4,1),(1726,111,118,-6,5,1.3),(1736,103,110,-5,4,1),(1745,89,97,-4,3,.7),(1751,68,78,-3,1,.5),(1754,41,49,-2,0,.2),(1755,.0002,.0002,0,0,0)],
(3,'barett'):[(1554,89,107),(1579,109,115),(1592,107,112),(1604,93,99),(1610,64,71),(1612,.0002,.0002)],
(2,'eisenhut'):[(1665,188,183),(1675,109,126),(1720,108,124),(1745,86,102),(1754,54,68),(1756,.0002,.0002)],
(3,'eisenhut'):[(1512,200,195),(1534,93,111),(1576,92,109),(1603,79,93),(1611,47,58),(1614,.0002,.0002)],
(2,'stroh'):[(1667,190,185),(1685,107,124),(1737,103,120),(1756,74,87),(1758,.0002,.0002)],
(3,'stroh'):[(1526,190,185),(1544,91,110),(1590,89,100),(1611,68,80),(1613,.0002,.0002)]}

def hut(id,g,name):
    profil=[tuple(row)+(0,)*(6-len(row)) for row in PROFILE[id,name]]
    code='hut=sheet([hutring(h,w,d,x,k,f) for (h,w,d,x,k,f) in '+liste(profil)+'],closed=true,t=0.01)'
    p,q=sculta(name+str(id),[6,0,52,43][id],code)
    f=dreiecke(q)
    f[f>=len(p)-32]=len(p)-32
    f=f[(np.diff(np.sort(f,axis=1),axis=1)>0).all(1)]
    f=f[:,::-1]
    x=p[:-31]
    b=np.tile([g.names.index('Head'),0,0,0],(len(x),1))
    w=np.tile([1.,0.,0.,0.],(len(x),1))
    uv=np.column_stack([.5+x[:,0]/300,.5+(x[:,1]-x[:,1].mean())/270])
    return x,f,b,w,uv,dict(Knochen=g.names,Kette=[],Teile={'Barett':len(f)})

def stadt(name,teil):
    x,f,b,w,uv,obj=teil
    obj.update(Punkte=x.round(3).tolist(),Normalen=normal(x,f,name=="m_w1").round(6).tolist(),Muster=uv.round(5).tolist(),
               Bindung=b.tolist(),Gewicht=w.astype(float).round(7).tolist(),Dreiecke=f.tolist())
    with (ziel/('schnitt_'+name+'.json')).open('x') as out:
        json.dump(obj,out,separators=(',',':'))

def arbeit(id,g,teil):
    def stoff(t,farbe,zone):
        x,f,b,w,*_=t
        return dict(POSITION=x/1000,NORMAL=normal(x,f,id==3 and t is teil),JOINTS_0=b,WEIGHTS_0=w,
                    TEXCOORD_0=np.tile(zone,(len(x),1)),COLOR_0=np.tile(farbe,(len(x),1)))
    teile={}
    for stufe in ('Nah_','Fern_'):
        for art in (('gugel','kutte') if id==2 else ('haube','bettler')):
            name=stufe+art
            a,f=daten(g,name)
            zone=a['TEXCOORD_0'][:,0].round()
            wahl,f=np.unique(f[zone[f[:,0]]!=5],return_inverse=True)
            z=stoff(teil,[65535]*4,[5,-255])
            teile[name]=(name,wahl,z,np.vstack([f.reshape(-1,3),teil[1]+len(wahl)]))
    for art in ('barett','eisenhut','stroh'):
        name='Zub_'+art
        a,_=daten(g,name)
        h=hut(id,g,art)
        z=stoff(h,a['COLOR_0'][0],a['TEXCOORD_0'][0])
        teile[name]=(name,[],z,h[1])
    schreiben(g,teile,ziel/(Path(wege[id]).name+'.glb'))

if __name__=='__main__':
    exe,alt,ziel=map(Path,sys.argv[sys.argv.index('--')+1:])
    assert all(p.is_absolute() for p in (exe,alt,ziel))
    ziel.mkdir()
    vorlage=(D/'kp1.sculta').read_text(encoding='utf8')+'\n'
    for id,path in enumerate(wege):
        g=Glb(path if id<2 else str(alt/Path(path).name))
        teil=schnitt(id,g)
        if id<2:
            stadt(Path(path).name,teil)
            if id==0:stadt('m_m1_barett',hut(id,g,'barett'))
        else:arbeit(id,g,teil)
