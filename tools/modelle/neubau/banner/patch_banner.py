"""Wappenwand s5 -> Wappenbanner hochkant (Variante 2). Aendert nur die Accessoren POSITION/NORMAL/TEXCOORD_0 der beiden Primitive von
Schmuck_Wappenwand (gleiche Anzahl, gleiche Indizes, TEXCOORD_1 = UV2 bitgleich) und deren min/max im JSON. Rest bitgleich.
Aufruf: python patch_banner.py <volk> <glb_alt> <glb_neu>"""
import sys, struct, math, json, copy
sys.path.insert(0,'.')
from glbio import *

ZW = -0.215                     # Wandflaeche der Rueckwand ist z -0.22 (Sockel und Gesims stehen bis -0.18 vor); Tafelrueck +0.01 -> 1,5 cm Luft
XC = {'mensch':4.20,'zwerg':4.20,'elb':4.60,'halbling':5.40}   # Mitte der Tasche zwischen Wandbehang und Tuer
BREITE=0.55; PF=0.06            # Tafel, Pfosten
Y_PL=(0.54,2.29); Y_PFO=(0.58,2.21); Y_UN=(0.50,0.58); Y_OB=(2.21,2.33)
TOL=1.5e-3

def vergl(a,b): return abs(a-b)<TOL

def bearbeite(volk, alt, neu):
    j,b=lade(alt); b=bytearray(b)
    mi=[i for i,m in enumerate(j['meshes']) if m['name']=='Schmuck_Wappenwand'][0]
    m=j['meshes'][mi]
    xc=XC[volk]
    daten=[]
    for pr in m['primitives']:
        A=pr['attributes']
        daten.append(dict(P=[list(v) for v in acc_werte(j,b,A['POSITION'])],N=[list(v) for v in acc_werte(j,b,A['NORMAL'])],
                          U=[list(v) for v in acc_werte(j,b,A['TEXCOORD_0'])],I=[x[0] for x in acc_werte(j,b,pr['indices'])],acc=A,pr=pr))
    innen,haus=daten
    xw=min(p[0] for p in innen['P'])-0.01        # Wandebene der alten linken Wand
    xw=round(xw,2)
    def comps(dd):
        par=list(range(len(dd['P'])))
        def f(x):
            while par[x]!=x: par[x]=par[par[x]]; x=par[x]
            return x
        for t in range(0,len(dd['I']),3):
            for k in (1,2): par[f(dd['I'][t])]=f(dd['I'][t+k])
        c={}
        for v in range(len(dd['P'])): c.setdefault(f(v),[]).append(v)
        return [sorted(v) for v in c.values()]
    ci=comps(innen); ch=comps(haus)
    # alte Kaesten in (d, z, y)
    d=lambda x: x-xw
    alte={'plate':((0.01,0.07),(-0.07,1.83),(1.2,2.2)),'postA':((0.07,0.10),(-0.07,0.01),(1.24,2.14)),'postB':((0.07,0.10),(1.75,1.83),(1.24,2.14)),
          'bot':((0.07,0.10),(-0.07,1.83),(1.16,1.24)),'top':((0.07,0.10),(-0.07,1.83),(2.14,2.24))}
    # neue Kaesten (d bleibt) in (X-Bereich, Y-Bereich); kleinstes z des alten Kastens -> groesstes X
    neue={'plate':((xc-BREITE/2,xc+BREITE/2),Y_PL),'postA':((xc+BREITE/2-PF,xc+BREITE/2),Y_PFO),'postB':((xc-BREITE/2,xc-BREITE/2+PF),Y_PFO),
          'bot':((xc-BREITE/2,xc+BREITE/2),Y_UN),'top':((xc-BREITE/2-0.025,xc+BREITE/2+0.025),Y_OB)}
    # Schilde: Gruppen nach z-Mitte
    def gruppe(vs,dd):
        zc=sum(dd['P'][v][2] for v in vs)/len(vs)
        return 0 if zc<0.6 else (1 if zc<1.2 else 2)
    rolle={}   # (prim, comp index) -> ('box',name,seite) | ('schild',k)
    boxfl={}
    for n_c,vs in enumerate(ci):
        dd_=[d(innen['P'][v][0]) for v in vs]
        P=[innen['P'][v] for v in vs]
        mn=[min(p[a] for p in P) for a in range(3)]; mx=[max(p[a] for p in P) for a in range(3)]
        mn=[d(mn[0]),mn[2],mn[1]]; mx=[d(mx[0]),mx[2],mx[1]]
        gef=None
        for name,(dr,zr,yr) in alte.items():
            for ax,(lo,hi) in enumerate((dr,zr,yr)):
                for seite,wert in (('-',lo),('+',hi)):
                    if ax==0 and seite=='-': continue
                    # Rechteck der Seite
                    rect=[list(dr),list(zr),list(yr)]; rect[ax]=[wert,wert]
                    if all(vergl(mn[a],rect[a][0]) and vergl(mx[a],rect[a][1]) for a in range(3)):
                        assert gef is None; gef=(name,ax,seite)
        if gef is None:
            assert min(dd_)>=0.099,('Flaeche ohne Kasten',n_c,mn,mx)
            rolle[(0,n_c)]=('schild',gruppe(vs,innen)); continue
        rolle[(0,n_c)]=('box',)+gef; boxfl.setdefault(gef[0],[]).append(gef)
    print(volk,'xw',xw,{k:len(v) for k,v in boxfl.items()},'Schildflaechen innen',sum(1 for r in rolle.values() if r[0]=='schild'),'haus',len(ch))
    assert {k:len(v) for k,v in boxfl.items()}=={n:5 for n in alte}
    # Schild-Gruppen: alte Masse der Rueckseiten
    gr={}
    for n_c,vs in enumerate(ci):
        r=rolle[(0,n_c)]
        if r[0]=='schild':
            for v in vs: gr.setdefault(r[1],[]).append(innen['P'][v])
    info={}
    for k,Pk in gr.items():
        zs=[p[2] for p in Pk]; ys=[p[1] for p in Pk]
        info[k]=dict(zc=(min(zs)+max(zs))/2,ytop=max(ys),h=max(ys)-min(ys),w=max(zs)-min(zs))
    hs=sum(i['h'] for i in info.values())
    luft=(Y_OB[0]-Y_UN[1])-hs; g=luft/4
    top=Y_OB[0]-g
    for k in range(3):
        info[k]['yneu']=top; top-=info[k]['h']+g
    print(' Schilde',{k:{a:round(v,3) for a,v in i.items()} for k,i in info.items()},'Zwischenraum',round(g,3),'innere Breite',round(BREITE-2*PF,3))
    assert info[1]['w']<BREITE-2*PF
    nP_i=[None]*len(innen['P']); nN_i=[None]*len(innen['P']); nU_i=[None]*len(innen['P'])
    rotN=lambda n:[-n[2],n[1],n[0]]
    def rig(p,k):
        i=info[k]; return [xc-(p[2]-i['zc']), p[1]-i['ytop']+i['yneu'], ZW+d(p[0])]
    for n_c,vs in enumerate(ci):
        r=rolle[(0,n_c)]
        if r[0]=='schild':
            for v in vs:
                nP_i[v]=rig(innen['P'][v],r[1]); nN_i[v]=rotN(innen['N'][v]); nU_i[v]=list(innen['U'][v])
        else:
            _,name,ax,seite=r
            (dr,zr,yr)=alte[name]; (xr,yr_n)=neue[name]
            for v in vs:
                p=innen['P'][v]
                zz=xr[1] if vergl(p[2],zr[0]) else (xr[0] if vergl(p[2],zr[1]) else None)
                yy=yr_n[0] if vergl(p[1],yr[0]) else (yr_n[1] if vergl(p[1],yr[1]) else None)
                assert zz is not None and yy is not None
                nP_i[v]=[zz,yy,ZW+d(p[0])]; nN_i[v]=rotN(innen['N'][v])
            # UV0: neu rechnen
            Po=[innen['P'][v] for v in vs]; Pn=[nP_i[v] for v in vs]; Uo=[innen['U'][v] for v in vs]
            i0=min(range(len(vs)),key=lambda q:(Uo[q][0],q))
            def dist(a,b_): return math.sqrt(sum((a[x]-b_[x])**2 for x in range(3)))
            kand=[q for q in range(len(vs)) if abs(Uo[q][0]-Uo[i0][0])>1e-6]
            if not kand:
                raise SystemExit('Flaeche ohne u-Ausdehnung')
            q1=min(kand,key=lambda q:dist(Po[q],Po[i0]))
            lang_alt=dist(Po[q1],Po[i0]); k_=(Uo[q1][0]-Uo[i0][0])/lang_alt
            assert abs(abs(k_)-0.25)<0.01,(name,ax,seite,k_)
            swap=(name=='plate' and ax==0)
            if swap:
                # Maserung senkrecht: u entlang Y, v quer ueber X
                v_lo=min(u[1] for u in Uo); v_hi=max(u[1] for u in Uo)
                ymin=min(p[1] for p in Pn); xmin=min(p[0] for p in Pn); xmax=max(p[0] for p in Pn)
                u_start=Uo[i0][0]
                for q,v in enumerate(vs):
                    nU_i[v]=[u_start+0.25*(Pn[q][1]-ymin), v_lo+(v_hi-v_lo)*(Pn[q][0]-xmin)/(xmax-xmin)]
            else:
                e=[Pn[q1][a]-Pn[i0][a] for a in range(3)]; l=math.sqrt(sum(x*x for x in e)); e=[x/l for x in e]
                for q,v in enumerate(vs):
                    dl=[Pn[q][a]-Pn[i0][a] for a in range(3)]
                    nU_i[v]=[Uo[i0][0]+k_*sum(dl[a]*e[a] for a in range(3)), Uo[q][1]]
    # Hausfarbe-Prim: starr
    nP_h=[None]*len(haus['P']); nN_h=[None]*len(haus['P']); nU_h=[list(u) for u in haus['U']]
    for vs in ch:
        k=gruppe(vs,haus)
        for v in vs: nP_h[v]=rig(haus['P'][v],k); nN_h[v]=rotN(haus['N'][v])
    # zurueckschreiben (gleiche Groesse, an Ort und Stelle)
    def schreibe(idx,werte):
        a=j['accessors'][idx]; bv=j['bufferViews'][a['bufferView']]; nc=NC[a['type']]
        o=bv.get('byteOffset',0)+a.get('byteOffset',0)
        assert bv.get('byteStride') in (None,4*nc)
        flat=[x for w in werte for x in w]
        b[o:o+4*nc*len(werte)]=struct.pack('<%df'%len(flat),*flat)
        if 'min' in a:
            a['min']=[min(w[c] for w in werte) for c in range(nc)]; a['max']=[max(w[c] for w in werte) for c in range(nc)]
    for dd,(P_,N_,U_) in ((innen,(nP_i,nN_i,nU_i)),(haus,(nP_h,nN_h,nU_h))):
        assert all(x is not None for x in P_)
        schreibe(dd['acc']['POSITION'],P_); schreibe(dd['acc']['NORMAL'],N_); schreibe(dd['acc']['TEXCOORD_0'],U_)
    # min/max als float32-Werte, wie der Exporter (Zahlen auf float32 runden)
    for dd in (innen,haus):
        a=j['accessors'][dd['acc']['POSITION']]
        a['min']=[struct.unpack('<f',struct.pack('<f',x))[0] for x in a['min']]; a['max']=[struct.unpack('<f',struct.pack('<f',x))[0] for x in a['max']]
    speichere(neu,j,bytes(b))
    print(' geschrieben',neu)

if __name__=='__main__':
    bearbeite(*sys.argv[1:4])
