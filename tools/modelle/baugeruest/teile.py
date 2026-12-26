# Baugerüst, Schritt 1: schreibt <ordner>/baugeruest.sculta (benannte Einzelnetze, Meter, z oben, Ursprung am unteren Ende bzw. am Auflager)
# und <ordner>/baender.json (Mittellinien der Stricke für vorlagen.py). Aufruf: python -I teile.py <ordner>; danach baut Sculta daraus <ordner>/teile.glb.
import math,sys
from pathlib import Path
ORDNER=Path(sys.argv[1])
z=["# Baugeruest um 1480: Einzelteile. Rundhoelzer als loft (8 Seiten), Auflagerkanten gerade, Rest ungleich gewachsen."]
f=lambda v:f"{v:.5f}".rstrip("0").rstrip(".") if abs(v)>1e-7 else "0"
def pt(p): return "("+",".join(f(v) for v in p)+")"
def loft(name,ringe): z.append(f"{name} = loft([{', '.join('('+f(h)+',['+','.join(pt(q) for q in r)+'])' for h,r in ringe)}]) | smooth(50)")
def ring(cx,cy,r,seiten=8,un=(0,)*8,start=0):
    return [(cx+(r+un[k%len(un)])*math.cos(start+2*math.pi*k/seiten),cy+(r+un[k%len(un)])*math.sin(start+2*math.pi*k/seiten)) for k in range(seiten)]
# Vorlagen fuer das Spiel: Laenge 1, wird nur laengs gestreckt. Auflagerflaechen sind eben und liegen fest, gewachsen ist nur der Rest.
# Standbaum laengs z: Flanken +y und -y eben bei 0,055, Kruemmung und Verjuengung nur in x
def baum(name,xs,rs,hs):
    loft(name,[(h,[(x-.55*r,-.055),(x+.55*r,-.055),(x+r,-.022),(x+r*.97,.024),(x+.52*r,.055),(x-.56*r,.055),(x-r,.022),(x-r*1.03,-.024)]) for h,x,r in zip(hs,xs,rs)])
baum("baum",(0,.010,-.008,.002),(.062,.057,.054,.049),(0,.31,.68,1))
# Rundholz laengs x: als loft in z gebaut und gekippt (z->x). Oben (+z) und Pfostenseite (-y) gerade.
def liegend(name,ringe,extra=""):
    # lokales (px,py) des Rings wird nach rot(0,90,0): x'=z, z'=-x  -> px=-hoehe
    z.append(f"{name} = loft([{', '.join('('+f(h)+',['+','.join(pt((-q[1],q[0])) for q in r)+'])' for h,r in ringe)}]) | rot(0,90,0) | smooth(50)"+extra)
# Laengsstange: Oberseite (+z) bei 0,05 und Pfostenseite (-y) bei -0,05 eben
liegend("laengs",[(h,[(-.05,-.021),(-.05,.022),(-.022,.05),(.021,.05),(a,.020),(a*.98,-.022),(.022,-b),(-.020,-b)]) for h,a,b in ((0,.050,.047),(.3,.054,.053),(.7,.048,.050),(1,.045,.046))])
def r(s,b=.050): return [(b+s,.050),(.036+s,.09),(-.036-s,.09),(-b-s,.050),(-.0355-s,.0145),(-.012,0),(.012,0),(.0355+s,.0145)]
liegend("quer",[(0,r(0)),(.45,r(.003)),(1,r(-.002))])
def bohle(name,b,ins):
    h=b/2
    liegend(name,[(x,[(-h+a,0),(h-c,0),(h-c-d,.05),(-h+a+e,.05)]) for x,a,c,d,e in ins]," | flat()")
bohle("bohle",.205,((0,.002,0,.003,.002),(.37,0,.004,.004,.002),(.71,.004,0,.002,.006),(1,0,.003,.003,.002)))
# Stab laengs x (Strebe, Rueckbindung, Holm, Sprosse): Anlage (-y) eben bei -0,0365
def st(v,a,o): return [(-.0365,v-.020),(-.0365,v+.020),(0,v+o),(a,v+.019),(a,v-.019),(0,v-o)]
liegend("stab",[(0,st(0,.036,.040)),(.48,st(.009,.038,.041)),(1,st(-.002,.033,.036))])
# Hanfbund: Band aus drei Spalten (Rand, Mitte, Rand), Mitte erhaben. Die verdeckte Innenseite wird spaeter weggelassen.
FL=.007     # Baender flach aus zwei Spalten; Woelbung und Wicklungen zeichnet der Shader ueber die Texturkoordinaten
NORM={}      # Mittellinie und Aussenrichtung je Band, fuer das Weglassen der Innenseite
def blatt(name,rows): z.append(f"{name} = sheet([{', '.join('['+','.join(pt(p) for p in r)+']' for r in zip(*rows))}], t=0.0016, closed=true) | smooth(60)")
def bund(name,r1,r2,w,winkel,breit=.036):
    # Ursprung = Mitte des ersten Holzes (Achse z), zweites Holz in +y davor, um w gegen z gekippt
    for i,a in enumerate(winkel):
        h1=r1/abs(math.sin(a)); h2=r2/abs(math.sin(a-w)); yv=r1+r2
        c1=math.cos(a)/math.sin(a); c2=math.cos(a-w)/math.sin(a-w)
        P=[(-h1*.55,-r1*1.02,0),(h1*.55,-r1*1.02,0),(h1,0,0),(h2,yv,1),(h2*.62,yv+r2*.84,1),(-h2*.62,yv+r2*.84,1),(-h2,yv,1),(-h1,0,0)]
        rows=[]; NN=[]
        for u,y,k in P:
            cy=yv if k else 0; l=math.hypot(u,y-cy); sp=[]
            for n in (-breit/2,breit/2):
                o=FL+.003*i; U=u+o*u/l; Y=y+o*(y-cy)/l
                v=U-n*(c2 if k else c1); sp.append((v*math.sin(a)+n*math.cos(a),Y,v*math.cos(a)-n*math.sin(a)))
            rows.append(sp); NN.append((u/l*math.sin(a),(y-cy)/l,u/l*math.cos(a)))
        blatt(f"{name}_{i+1}",rows); NORM[f"{name}_{i+1}"]=[([(u+v)/2 for u,v in zip(q_[0],q_[1])],n_) for q_,n_ in zip(rows,NN)]
q=math.pi/4
bund("bund_kreuz",.055,.050,math.pi/2,(q,-q))
bund("bund_schraeg",.055,.0365,math.radians(45),(math.radians(88),math.radians(132)))
bund("bund_leiter",.050,.0365,math.pi/2,(q,-q),breit=.030)
# Querholzbund: eine Schlinge um Querholz UND Laengsstange. x laengs der Stange, y nach aussen bzw. innen (freies Kopfende), z=0 Auflager.
s=.7071
H=[((.041,.072,.0925),(0,-1,0),(s,0,s)),((.055,.060,.004),(s,-s,0),(s,s,0)),((.053,.0555,-.072),(1,0,0),(0,.92,-.38)),((.050,.024,-.1062),(1,0,0),(0,.38,-.92)),((.050,-.026,-.1062),(1,0,0),(0,-.38,-.92)),((.050,-.0615,-.068),(.8,0,.6),(0,-1,0))]
L=H+[((-a[0],a[1],a[2]),(-b[0],b[1],b[2]),(-c[0],c[1],c[2])) for a,b,c in reversed(H)]
NORM["bund_quer"]=[(p,n_) for p,w_,n_ in L]
blatt("bund_quer",[[tuple(p[i]+w_[i]*b+n_[i]*(FL-.0015) for i in range(3)) for b in (-.015,.015)] for p,w_,n_ in L])
z.append("ring_eisen = torus(0.026,0.0065,segs=8,rings=3) | rot(90,0,0) | smooth(60)")
R=[(.022,-.036,.6,-.8),(.041,-.004,1,0),(.026,.060,.9,.4),(.008,.098,.5,.86)]
R=R+[(-a,b,-c,d) for a,b,c,d in reversed(R)]     # Umlauf in (x,z), Breite in y
NORM["bund_wand"]=[((x,0,zz),(nx,0,nz)) for x,zz,nx,nz in R]
blatt("bund_wand",[[(x+nx*o,b,zz+nz*o) for b,o in ((-.014,.005),(.014,.005))] for x,zz,nx,nz in R])
z.append("stab_fern = box(1,0.1,0.1) | move(0.5,0,0) | flat()")
z.append("bohle_fern = box(1,1,0.05, z0=0) | move(0.5,0,0) | flat()")
import json; (ORDNER/"baender.json").write_text(json.dumps(NORM))
(ORDNER/"baugeruest.sculta").write_text(chr(10).join(z)+chr(10),encoding="utf-8")
print(len(z)-1,"Teile")
