"""Straßentor der Gießerei. Koordinaten im Wandriss, positive Tiefe zur Straße."""
from bauteile import poly,rot,pos,teil,schnitt
from math import sqrt,pi,cos,sin
from bisect import bisect_right

def portal(mauer,ort_x,ort_y,u,feld,typ):
    g='Haustuer'
    innen,aussen=1.11,1.36
    stich=.115 if typ=='flach' else 0
    ansatz=2.61 if stich else 2.67
    staerke=.25 if stich else .265
    r=(innen**2+stich**2)/(2*stich) if stich else None
    def kante(x,h):
        return ansatz+stich-r+sqrt((r+h)**2-x*x) if r else ansatz+h
    def profil(p,v,w):
        return poly([(u+x,z) for x,z in p],v,w)+rot(90,0,0)
    def koerper(material,p,v,w,nah=1):
        teil(g,material,profil(p,v,w)+pos(ort_x,ort_y,0),nah)
    # Die Wölbsteine reichen bis auf die Innenseite. Die äußeren beiden
    # Steine haben einen waagerechten Fuß über den Kämpfern.
    unten=[];oben=[]
    n=11
    grenzen=[(-innen,-aussen)]
    for j in range(1,n):
        x=innen*(2*j/n-1)
        X=x*(1+staerke/r if stich else 1.156)
        grenzen.extend([(x-.005,X-.005),(x+.005,X+.005)])
    grenzen.append((innen,aussen))
    for j,((l,L),(h,H)) in enumerate(zip(grenzen,grenzen[1:])):
        fuge=j%2
        seg=1 if fuge or not stich else 4
        def linie(x,y,d):
            return [(t,kante(t,d)) for i in range(seg+1) for t in [x+(y-x)*i/seg]]
        p=linie(l,h,0)
        q=linie(L,H,staerke)
        unten.extend(p[:-1]);oben.extend(q[:-1])
        if j==0:p.insert(0,(-aussen,ansatz))
        if j==2*n-2:p.append((aussen,ansatz))
        front=.305 if fuge else (.336 if j==n-1 else .316)
        koerper('Moertel' if fuge else 'Sand',p+q[::-1],-.15,front)
    unten.append((innen,ansatz))
    oben.append((aussen,kante(aussen,staerke)))
    # Die Außenkontur ist zugleich das Schnittwerkzeug der Wand.
    decke=oben if stich else [oben[0],oben[-1]]
    mauer=schnitt(mauer,profil([(-aussen,-.08),(aussen,-.08)]+decke[::-1],-.44,.44))
    # Durchgehende Lagerfugen. Die Sockelquader ersetzen hier den Wandsockel.
    for e in (-1,1):
        def lage(a,b,m,t):
            feld(g,m,u+e*(innen+aussen)/2,(.15-t)/2,(a+b)/2,aussen-innen,t+.15,b-a)
        fuss=ansatz-.154
        for i in range(8):
            a=fuss*i/8;b=fuss*(i+1)/8
            lage(a,b-.01,'Sand',.328 if i==0 else .316)
            lage(b-.01,b,'Moertel',.305)
        lage(fuss,ansatz-.010,'Sand',.344)
        lage(ansatz-.010,ansatz,'Moertel',.305)

    # Am Tor wird der echte, facettierte Leibungsbogen verwendet. Für jede
    # Bohle werden die Schnittpunkte an ihren beiden Rändern interpoliert.
    xs=[x for x,z in unten]
    def saegekante(x):
        j=min(len(xs)-2,max(0,bisect_right(xs,x)-1))
        l,z=unten[j];h,Z=unten[j+1]
        return (x,z+(Z-z)*(x-l)/(h-l))
    def brett(l,h,m,t):
        pfad=[saegekante(l)]+[(x,z) for x,z in unten if l+1e-5<x<h-1e-5 and stich]+[saegekante(h)]
        koerper(m,[(l,0),(h,0)]+pfad[::-1],-t,t)
    # Zurückliegende Federn schließen die Bohlenstöße auf beiden Seiten.
    for i in range(12):
        l=innen*(i/6-1);h=innen*((i+1)/6-1)
        f=.006 if i==6 else .003
        if i:brett(l-f,l+f,'Eiche',.043)
        brett(l+(f if i else 0),h-(.006 if i==5 else .003 if i<11 else 0),'Torholz',.056)
    for j in range(3):
        feld('Sockel','Sand',u,-.28-j*.275,-.056-.10*j,2.64+.12*j,.34,.112)
    # Geschmiedete, spitz auslaufende Torbänder. Befestigung auf beiden Seiten.
    for e in (-1,1):
        for seite in (-1,1):
            def beschlag(m,p,a,b,nah=1):
                form=[(e*x,z) for x,z in p[::e]]
                koerper(m,form,*sorted([seite*a,seite*b]),nah)
            def niet(x,z):
                beschlag('Messing',[(x+.021*cos(i*pi/4),z+.021*sin(i*pi/4)) for i in range(8)],.084,.097,0)
            for z in (.35,2.21):
                band=[(.105,0),(.191,-.061),(.233,-.034),(.93,-.056),(1.074,-.056),
                      (1.074,.056),(.93,.056),(.233,.034),(.191,.061)]
                beschlag('Eisen',[(x,z+y) for x,y in band],.056,.084)
                for x in (.191,.454,.728,.991):niet(x,z)
            platte=[(.088,1.045),(.163,.966),(.238,1.045),(.238,1.195),(.163,1.274),(.088,1.195)]
            beschlag('Eisen',platte,.056,.084)
            for z in (1.019,1.221):niet(.163,z)
            for z in (1.054,1.186):
                feld(g,'Messing',u+e*.163,-seite*.108,z,.044,.048,.036)
            feld(g,'Messing',u+e*.163,-seite*.15,1.12,.044,.036,.168)
    return mauer
