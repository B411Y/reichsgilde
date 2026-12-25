"""Goldschmiede (Stufe 3): die geschnitzten Nahflaechen (Band, Kerben in Streben, Ortgang und Eckstaendern) und das flache
Fernband. Reines numpy, ohne Blender; zier_farbe.py baut daraus die Netze, pruefen_s3.py misst sie nach.
Grundlage sind die „formen“ aus zier.json (zier_s3.py). Koordinaten: Wandebene (u, v, z), aussen ist -v (vom Betrachter aus
ist u rechts); netz() rechnet in die Sculta-Welt um.
Farben je Dreieck: Zahl = Vielfaches des hellen Holztons (Schmied_Honig), MITTEL = bisheriger Holzton (wird im Blender-Schritt
zu 1/f), None = Eiche ohne Farbe."""
from math import *
import numpy as np

HELL,RECHTS,STUFE,DUNKEL,RAUTE_GRUND=1.0,.56,.34,.07,.24
MITTEL=-1.0

# Band: unter der Fensterschwelle (bis 4,178), 1,6 cm vor der alten Schwelle.
Z0,Z1,LEISTE,ENDE=3.650,4.178,.060,.040
VF,VB,VG=-.264,-.140,-.244          # Vorderseite, Rueckseite (1 cm in der Wand), Schnitzgrund (20 mm tief)
ZB,STUFE_H,KANTE=3.715,.130,.012    # Motivfuss, Stufenhoehe, Gefaelle der Facetten nach aussen


def ohren(p):
    """Ohrenschneiden fuer ein einfaches Vieleck [(x, y)]; liefert Indextripel."""
    n=len(p);idx=list(range(n))
    if sum(p[i][0]*p[(i+1)%n][1]-p[(i+1)%n][0]*p[i][1] for i in range(n))<0:idx=idx[::-1]
    def kreuz(a,b,c):return (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
    def drin(q,a,b,c):return kreuz(a,b,q)>-1e-10 and kreuz(b,c,q)>-1e-10 and kreuz(c,a,q)>-1e-10
    r=[]
    while len(idx)>3:
        for k in range(len(idx)):
            i,j,l=idx[k-1],idx[k],idx[(k+1)%len(idx)]
            a,b,c=p[i],p[j],p[l]
            if kreuz(a,b,c)<=1e-10:continue
            if any(drin(p[m],a,b,c) for m in idx if m not in (i,j,l)):continue
            r.append((i,j,l));idx.pop(k);break
        else:
            raise ValueError('kein Ohr: %r'%([p[i] for i in idx],))
    r.append(tuple(idx))
    return r


class Netz:
    """Dreiecke in einer Wandebene (x0, y0, Drehung um z in Grad)."""
    def __init__(s,wand):
        x,y,d=wand;a=radians(d)
        s.x,s.y,s.c,s.s=x,y,round(cos(a)),round(sin(a))
        s.tri={}                          # Material -> [(Ecken, Farbe)]
    def ort(s,p):
        u,v,z=p
        return (s.x+s.c*u-s.s*v,s.y+s.s*u+s.c*v,z)
    def dreieck(s,a,b,c,hin,farbe,m='Honig'):
        """a, b, c in (u, v, z); die Normale zeigt nach „hin“."""
        n=np.cross(np.subtract(b,a),np.subtract(c,a))
        if np.linalg.norm(n)<2e-7:return
        if np.dot(n,hin)<0:b,c=c,b
        s.tri.setdefault(m,[]).append(([s.ort(a),s.ort(b),s.ort(c)],farbe))
    def vieleck(s,punkte,proj,hin,farbe,m='Honig'):
        """Ebenes oder schwach geknicktes Vieleck; proj bildet (u, v, z) zum Zerlegen auf die Ebene ab."""
        for i,j,k in ohren([proj(p) for p in punkte]):
            s.dreieck(punkte[i],punkte[j],punkte[k],hin,farbe,m)


UZ=lambda p:(p[0],p[2])
VZ=lambda p:(p[1],p[2])
UV=lambda p:(p[0],p[1])
VORN=(0,-1,0)


def rahmen(N,ua,ub):
    """Brett mit eingetiefter Nut: Leisten, Stirnen, Nutwangen, dunkler Grund."""
    zu,zo,ga,gb=Z0+LEISTE,Z1-LEISTE,ua+ENDE,ub-ENDE
    def front(pts,farbe,v=VF):N.vieleck([(u,v,z) for u,z in pts],UZ,VORN,farbe)
    front([(ua,Z0),(ub,Z0),(ub,zu),(gb,zu),(ga,zu),(ua,zu)],MITTEL)
    front([(ua,zo),(ga,zo),(gb,zo),(ub,zo),(ub,Z1),(ua,Z1)],MITTEL)
    front([(ua,zu),(ga,zu),(ga,zo),(ua,zo)],MITTEL)
    front([(gb,zu),(ub,zu),(ub,zo),(gb,zo)],MITTEL)
    N.vieleck([(ua,VF,Z1),(ub,VF,Z1),(ub,VB,Z1),(ua,VB,Z1)],UV,(0,0,1),MITTEL)
    N.vieleck([(ua,VF,Z0),(ub,VF,Z0),(ub,VB,Z0),(ua,VB,Z0)],UV,(0,0,-1),MITTEL)
    for u,seite in ((ua,-1),(ub,1)):
        N.vieleck([(u,VF,Z0),(u,VB,Z0),(u,VB,Z1),(u,VF,Z1),(u,VF,zo),(u,VF,zu)],VZ,(seite,0,0),MITTEL)
    N.vieleck([(ga,VF,zu),(gb,VF,zu),(gb,VG,zu),(ga,VG,zu)],UV,(0,0,1),DUNKEL)
    N.vieleck([(ga,VF,zo),(gb,VF,zo),(gb,VG,zo),(ga,VG,zo)],UV,(0,0,-1),DUNKEL)
    N.vieleck([(ga,VF,zu),(ga,VG,zu),(ga,VG,zo),(ga,VF,zo)],VZ,(1,0,0),DUNKEL)
    N.vieleck([(gb,VF,zu),(gb,VG,zu),(gb,VG,zo),(gb,VF,zo)],VZ,(-1,0,0),DUNKEL)
    front([(ga,zu),(gb,zu),(gb,zo),(ga,zo)],DUNKEL,VG)
    return ga,gb


def stufen(hw,hw2,hw3):
    """Umriss der linken Haelfte des Stufenmotivs (ohne Fusspunkt und Mitte): von oben nach unten."""
    z1,z2,zt=ZB+STUFE_H,ZB+2*STUFE_H,ZB+3*STUFE_H
    return [(-hw3,zt),(-hw3,z2),(-hw2,z2),(-hw2,z1),(-hw,z1)]


def motiv(N,uc,teil):
    """Ein Motiv: Stufenform mit heller linker, dunklerer rechter und mittlerer unterer Facette, Raute als Vertiefung."""
    hw,hw2,hw3=.466*teil,.317*teil,.161*teil
    zt,za,zr=ZB+3*STUFE_H,ZB+.165,ZB+.150
    a1,h1,a0,h0,vboden=.100,.105,.052,.055,VF+.017
    def v(du,z):return VF+KANTE*max(abs(du)/hw,max(0,(za-z)/(za-ZB)))
    def p(q):return (uc+q[0],v(*q),q[1])
    k=(za-ZB)/hw;t=(zr-za+k*a1)/(h1+k*a1)
    xl=(-a1+a1*t,zr-h1*t);xr=(-xl[0],xl[1])
    bl,br,oben=(-hw,ZB),(hw,ZB),(0,zt)
    tp,lp,bp,rp=(0,zr+h1),(-a1,zr),(0,zr-h1),(a1,zr)
    links=stufen(hw,hw2,hw3)
    rechts=[(-x,z) for x,z in links][::-1]
    N.vieleck([p(q) for q in [bl,xl,lp,tp,oben,*links]],UZ,VORN,HELL)
    N.vieleck([p(q) for q in [bl,br,xr,bp,xl]],UZ,VORN,MITTEL)
    N.vieleck([p(q) for q in [xr,br,*rechts,oben,tp,rp]],UZ,VORN,RECHTS)
    # Raute: vier Wangen zum Boden
    def b(q):return (uc+q[0],vboden,q[1])
    tf,lf,bf,rf=(0,zr+h0),(-a0,zr),(0,zr-h0),(a0,zr)
    for vorn_,hinten in (([tp,lp],[lf,tf]),([lp,xl,bp],[bf,lf]),([bp,xr,rp],[rf,bf]),([rp,tp],[tf,rf])):
        N.vieleck([p(q) for q in vorn_]+[b(q) for q in hinten],UZ,VORN,DUNKEL)
    N.vieleck([b(q) for q in [tf,lf,bf,rf]],UZ,VORN,RAUTE_GRUND)
    # Seitenwaende bis zum Grund; die Unterkante zeigt nach unten und ist von oben nie zu sehen.
    rand=[br,*rechts,oben,*links,bl]
    for q,r in zip(rand,rand[1:]):
        du,dz=r[0]-q[0],r[1]-q[1];hin=(dz,0,-du)
        farbe=(HELL if q[0]+r[0]<0 else RECHTS) if -du>1e-9 else STUFE
        a_,b_=p(q),p(r);c_,d_=(uc+r[0],VG,r[1]),(uc+q[0],VG,q[1])
        N.dreieck(a_,b_,c_,hin,farbe);N.dreieck(a_,c_,d_,hin,farbe)


def band(form):
    N=Netz(form['wand'])
    ga,gb=rahmen(N,form['ua'],form['ub'])
    teil=(gb-ga)/form['n']
    for i in range(form['n']):motiv(N,ga+teil*(i+.5),teil)
    return N


def band_fern(form):
    """Fern: dunkler Grund, helle Leisten und flache Motive (links hell, rechts dunkler), gut lesbar aus der Ferne."""
    N=Netz(form['wand']);ua,ub=form['ua'],form['ub']
    zu,zo,ga,gb=Z0+LEISTE,Z1-LEISTE,ua+ENDE,ub-ENDE
    def front(pts,farbe,v=VF):N.vieleck([(u,v,z) for u,z in pts],UZ,VORN,farbe)
    front([(ua,zu),(ub,zu),(ub,zo),(ua,zo)],DUNKEL,VG)
    front([(ua,Z0),(ub,Z0),(ub,zu),(ua,zu)],MITTEL)
    front([(ua,zo),(ub,zo),(ub,Z1),(ua,Z1)],MITTEL)
    N.vieleck([(ua,VF,Z1),(ub,VF,Z1),(ub,VB,Z1),(ua,VB,Z1)],UV,(0,0,1),MITTEL)
    teil=(gb-ga)/form['n']
    for i in range(form['n']):
        uc=ga+teil*(i+.5);hw,hw2,hw3=.466*teil,.317*teil,.161*teil
        links=[(-hw,ZB),(0,ZB),(0,ZB+3*STUFE_H),*stufen(hw,hw2,hw3)]
        front([(uc+x,z) for x,z in links],HELL)
        front([(uc-x,z) for x,z in links][::-1],RECHTS)
    return N


def kerbfront(N,umriss,vv,mitte,phi,s0,s1,w,tief,sm,halb,hq,raute_tief,t=.16):
    """Sichtflaeche (Eiche) mit spindelfoermiger V-Kerbe entlang der Achse (mitte, phi) und Raute als tieferer Stelle in der
    Mitte; die Kerbwangen sind Holz, die von oben bzw. links beschienene hell."""
    cu,cz=mitte;c,s_=cos(phi),sin(phi)
    def uz(s,q):return (cu+s*c-q*s_,cz+s*s_+q*c)
    def p(s,q,tiefe=0.0):
        u,z=uz(s,q);return (u,vv+tiefe,z)
    lokal=[((u-cu)*c+(z-cz)*s_,-(u-cu)*s_+(z-cz)*c) for u,z in umriss]
    def halbe(seite):
        r=[]
        for i,a in enumerate(lokal):
            b=lokal[(i+1)%len(lokal)]
            ia,ib=seite*a[1]>=-1e-9,seite*b[1]>=-1e-9
            if ia:r.append((a[0],0.0 if abs(a[1])<1e-9 else a[1]))
            if ia!=ib and abs(a[1])>1e-9 and abs(b[1])>1e-9:
                f_=a[1]/(a[1]-b[1]);r.append((a[0]+(b[0]-a[0])*f_,0.0))
        if sum(r[i][0]*r[(i+1)%len(r)][1]-r[(i+1)%len(r)][0]*r[i][1] for i in range(len(r)))<0:r=r[::-1]
        achse=[i for i in range(len(r)) if abs(r[i][1])<1e-9 and abs(r[(i+1)%len(r)][1])<1e-9]
        assert len(achse)==1,(r,achse)
        i=achse[0]
        weg=[(s0,0.0),(s0+t,seite*w),(s1-t,seite*w),(s1,0.0)]
        if r[(i+1)%len(r)][0]<r[i][0]:weg=weg[::-1]
        assert min(r[i][0],r[(i+1)%len(r)][0])<s0 and max(r[i][0],r[(i+1)%len(r)][0])>s1,(r,s0,s1)
        return r[:i+1]+weg+r[i+1:]
    for seite in (1,-1):
        poly=halbe(seite)
        N.vieleck([p(s,q) for s,q in poly],UZ,VORN,None,'Eiche')
        # Kerbwange: Normale zeigt quer zur Achse auf die Gegenseite; hell ist die nach oben bzw. links weisende Wange.
        nu,nz=seite*s_,-seite*c
        farbe=HELL if nz-.3*nu>0 else RECHTS
        k0,k1=p(s0+t,0,tief),p(s1-t,0,tief)
        a,b,cc=p(sm-halb,0,tief),p(sm,seite*hq,tief*(1-hq/w)),p(sm+halb,0,tief)
        N.dreieck(p(s0,0),p(s0+t,seite*w),k0,VORN,farbe)
        N.dreieck(p(s1-t,seite*w),p(s1,0),k1,VORN,farbe)
        wange=[p(s0+t,seite*w),k0,a,b,cc,k1,p(s1-t,seite*w)]
        for i,j,k in ohren([((q[0]-cu)*c+(q[2]-cz)*s_,-(q[0]-cu)*s_+(q[2]-cz)*c) for q in wange]):
            N.dreieck(wange[i],wange[j],wange[k],VORN,farbe)
        m=p(sm,0,raute_tief)
        N.dreieck(a,b,m,VORN,DUNKEL);N.dreieck(b,cc,m,VORN,DUNKEL)


def strebe(form):
    N=Netz(form['wand'])
    umriss=[tuple(q) for q in form['umriss']]
    vv,vh=form['vv'],form['vh'];w=form['breite']/2
    kerbfront(N,umriss,vv,form['mitte'],form['phi'],form['s0'],form['s1'],w,form['tief'],form['sm'],form['halb'],.8*w,
              form['tief']+.006,form['t'])
    n=len(umriss)
    if sum(umriss[i][0]*umriss[(i+1)%n][1]-umriss[(i+1)%n][0]*umriss[i][1] for i in range(n))<0:umriss=umriss[::-1]
    for i,(a,b) in enumerate((umriss[i],umriss[(i+1)%n]) for i in range(n)):
        du,dz=b[0]-a[0],b[1]-a[1];hin=(dz,0,-du)
        q=[(a[0],vv,a[1]),(b[0],vv,b[1]),(b[0],vh,b[1]),(a[0],vh,a[1])]
        N.dreieck(q[0],q[1],q[2],hin,None,'Eiche');N.dreieck(q[0],q[2],q[3],hin,None,'Eiche')
    N.vieleck([(u,vh,z) for u,z in umriss],UZ,(0,1,0),None,'Eiche')
    return N


def pfosten(form):
    """Staender: Kasten mit Kerbe und Raute auf einer Aussenflaeche („seite“ x oder y)."""
    x,y,z0,z1,bx,by=(form[k] for k in ('x','y','z0','z1','breite_x','breite_y'))
    k0,k1=form['kerbe'];zm=(z0+z1)/2;w=form['weite']/2
    ex=1 if x>0 else -1;ey=1 if y>0 else -1
    hx,hy=bx/2,by/2
    # Kerbflaeche: eigene Wandebene durch die Staendermitte, u quer, Flaeche bei v = -halbe Tiefe.
    if form['seite']=='y':d,hb,ht=(180 if y>0 else 0),hx,hy
    else:d,hb,ht=(90 if x>0 else -90),hy,hx
    N=Netz((x,y,d))
    kerbfront(N,[(-hb,z0),(hb,z0),(hb,z1),(-hb,z1)],-ht,(0.0,zm),pi/2,k0-zm,k1-zm,w,.018,form['raute']-zm,.11,
              min(form['raute_quer'],.9*w),.022)
    # uebrige fuenf Flaechen (Welt relativ zur Mitte)
    M=Netz((x,y,0))
    def quad(pts,proj,hin):M.vieleck(pts,proj,hin,None,'Eiche')
    for s in (-1,1):
        if not (form['seite']=='y' and s==ey):quad([(-hx,s*hy,z0),(hx,s*hy,z0),(hx,s*hy,z1),(-hx,s*hy,z1)],UZ,(0,s,0))
        if not (form['seite']=='x' and s==ex):quad([(s*hx,-hy,z0),(s*hx,hy,z0),(s*hx,hy,z1),(s*hx,-hy,z1)],VZ,(s,0,0))
    for z,hin in ((z1,(0,0,1)),(z0,(0,0,-1))):
        quad([(-hx,-hy,z),(hx,-hy,z),(hx,hy,z),(-hx,hy,z)],UV,hin)
    return [N,M]


def bauen(formen):
    """Alle Formen: Liste von (Eintrag, Netze). Eintrag mit a, g, l; Netze mit .tri je Material."""
    r=[]
    for form in formen:
        a,g=form['a'],form['g']
        if form['art']=='band':
            r.append(((a,g,0),[band(form)]));r.append(((a,g,2),[band_fern(form)]))
        elif form['art']=='strebe':r.append(((a,g,form['l']),[strebe(form)]))
        elif form['art']=='pfosten':r.append(((a,g,form['l']),pfosten(form)))
        else:raise ValueError(form['art'])
    return r


def felder(netze):
    """Netze eines Eintrags je Material: (Material, P (3n,3), N (3n,3), F (n,3), C (n) mit MITTEL, oder None)."""
    for m in ('Honig','Eiche'):
        tri=[t for N in netze for t in N.tri.get(m,[])]
        if not tri:continue
        P=np.array([q for q,_ in tri],float).reshape(-1,3)
        T=P.reshape(-1,3,3)
        n=np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]);n/=np.linalg.norm(n,axis=1,keepdims=True)
        C=None if m=='Eiche' else np.array([f for _,f in tri],float)
        yield m,P,np.repeat(n,3,axis=0),np.arange(len(P)).reshape(-1,3),C
