"""Gießerei. Halle um (0,0), EG bei 0. Das Grundstück ist in diesem System [-5.45,10.55] x [-5.55,8.45]."""
import bauteile as b
from bauteile import *
def wand(x,y,d,L,oben,oe):
 a=radians(d);c=round(cos(a));s=round(sin(a))
 Z=3.65 if oben else 0
 H=2.4 if oben else 3.49
 def ort(u,v,z):return x+c*u-s*v,y+s*u+c*v,Z+z
 def feld(g,m,u,v,z,B,T,H,l=1):teil(g,m,quader(0,0,0,B,T,H)+rot(0,0,d)+pos(*ort(u,v,z)),l)
 def balk(u,v,z,B,T,H,l=1):feld('Fachwerk','Eiche',u,v,z,B,T,H,l)
 def strebe(u,z,U,h,v=-.198,B=.13,l=1):stab('Fachwerk','Eiche',ort(u,v,z),ort(U,v,h),.085,B,l)
 mauer=quader(0,0,H/2,L,.30,H)
 pf=[-L/2+.088,L/2-.088];tore=[]
 for u,art in oe:
  if art=='Luke':
   mauer=schnitt(mauer,quader(u,0,1.08,1.52,.9,1.94))
   pf.extend([u-.85,u+.85])
   for e in (-1,1):
    U=u+e*.38
    feld('Ladeluke','Torholz',U,0,1.08,.749,.135,1.928)
    for k in (-1,0,1):feld('Ladeluke','Eiche',U+k*.184,-.068,1.08,.014,.017,1.914,0)
    for z in (.36,1.78):
     feld('Ladeluke','Honig',U,-.10,z,.74,.071,.122)
     feld('Ladeluke','Eisen',U+.135*e,-.16,z,.56,.052,.082)
    stab('Ladeluke','Honig',ort(U+e*.29,-.10,.42),ort(U-e*.29,-.10,1.72),.056,.10)
   feld('Ladeluke','Eisen',u,-.16,1.05,.46,.066,.094)
   feld('Ladeluke','Eiche',u,-.064,2.104,1.73,.34,.155)
   feld('Ladeluke','Honig',u,-.182,.135,1.82,.38,.16)
   continue
  tor=art in ('Tor','Tuer','Hof')
  B,h,A={'Tor':(2.22,2.7,0),'Tuer':(1.16,2.24,0),'Hof':(1.84,2.48,0),'Glas':(1.02,1.22,1.18),'Laden':(1.04,1.16,.65)}[art]
  if not tor:fenster.append([*ort(u,0,A+h/2),d,B,h,.3])
  else:tore.append((u-B/2,u+B/2))
  mauer=schnitt(mauer,quader(u,0,A+h/2-.025*tor,B,.9,h+.05*tor))
  pf.extend([u-B/2-.085,u+B/2+.085])
  g='Bedienung_Karren_Hoftor' if art=='Hof' else 'Holztuer' if art=='Tuer' else 'Haustuer' if tor else 'Fenster'
  for e in (-1,1):
   feld(g,'Honig',u+e*(B/2-.045),0,A+h/2,.09,.347,h)
   feld(g,'Honig',u,e*.168,A+h-.042,B+.18,.105,.116)
   if not tor:feld(g,'Honig' if oben else 'Sand',u,e*.18,A+.012,B+.29,.196,.105)
  feld(g,'Honig',u,0,A+h-.044,B-.18,.30,.088)
  if tor:
   n=2 if B>1.5 else 1
   for j in range(n):
    w=(B-.188)/n;U=u+(j-(n-1)/2)*w;E=1 if j==0 else -1
    feld(g,'Torholz',U,0,(h-.09)/2,w-.006,.102,h-.09)
    for e in [-1,1]:
     for k in range(1,6):feld(g,'Eisen',U+w*(k/6-.5),e*.052,(h-.09)/2,.009,.006,h-.1,0)
     for z in (.35,h-.49):
      feld(g,'Eisen',U-.082*E,e*.068,z,w*.84,.034,.086)
      for k in (-.43,-.21,.06,.29):feld(g,'Messing',U+E*w*k,e*.09,z,.036,.022,.036,0)
     feld(g,'Eisen',U+E*w*.33,e*.069,1.12,.15,.04,.235,0)
     feld(g,'Messing',U+E*w*.33,e*.116,1.12,.055,.079,.13,0)
   for j in range(3):feld('Sockel','Sand',u,-.28-j*.275,-.056-.10*j,B+.42+.12*j,.34,.112)
   if art=='Tor':
    # Fächerförmiger Entlastungsbogen über dem Torsturz
    for e in (-1,1):
     for i in range(9):feld(g,'Sand',u+e*1.235,-.184,.149+i*.3,.253,.227,.288)
    for i in range(13):
     ring=[]
     for r,j in [(2.41,i),(2.41,i+.957),(2.63,i+.957),(2.63,i)]:
      t=radians(-31+62*j/13);ring.append((u+r*sin(t),.648+r*cos(t)))
     teil(g,'Sand',poly(ring,.17,.312)+rot(90,0,0)+rot(0,0,d)+pos(x,y,Z))
    feld(g,'Eiche',u,-.169,2.716,2.25,.134,.15)
   continue
  feld(g,'Fenster',u,0,A+h/2,B-.18,.024,h-.13)
  feld(g,'Honig',u,0,A+h/2,.061,.14,h-.1)
  feld(g,'Honig',u,0,A+h*.6,B-.18,.127,.065)
  if oben:
   for e in (-1,1):
    U=u+e*.812
    feld('Laeden','Gruen',U,-.273,A+h*.5,.48,.06,h-.035)
    for z in (.2,h-.2):
     feld('Laeden','Gruenhell',U,-.312,A+z,.48,.04,.088,0)
     feld('Laeden','Eisen',U-e*.09,-.34,A+z,.27,.021,.036,0)
    stab('Laeden','Gruenhell',ort(U-e*.17,-.309,A+.24),ort(U+e*.17,-.309,A+h-.24),.036,.068,0)
   for v in [-1,1]:
    for k in range(-3,4):
     z=.56+.325*k;i=max(-.424,(.07-z)/1.31);j=min(.424,(h-.1-z)/1.31)
     if j>i+.03:stab(g,'Eisen',ort(u+v*i,0,A+z+i*1.31),ort(u+v*j,0,A+z+j*1.31),.039,.014,0)
  else:
   for k in [-2,-1,0,1,2]:feld(g,'Eisen',u+k*.166,-.134,A+h/2,.029,.035,h-.05,0)
   feld(g,'Eisen',u,-.139,A+h*.43,B-.15,.032,.036,0)
   for e in [-1,1]:
    for j in range(4):feld(g,'Sand',u+e*(B/2+.071),-.179,A+.15+j*.301,.154,.196,.294)
   feld(g,'Sand',u,-.164,A+h+.065,B+.32,.192,.15)
 teil('Gefache','Kalk' if oben else 'Stein',mauer+rot(0,0,d)+pos(x,y,Z))
 balk(0,-.17,H-.105,L,.13,.21)
 balk(0,.162,H-.108,L,.11,.21,0)
 if oben:
  balk(0,-.181,.097,L,.134,.194)
  balk(0,.162,.09,L,.096,.18,0)
  for z,T,staerke in [(.586,.098,.116),(1.915,.1,.132)]:
   if (0,'Luke') in oe:
    for e in [-1,1]:balk(e*(L/2+.83)/2,-.172,z,L/2-.83,T,staerke)
   else:balk(0,-.172,z,L,T,staerke)
  pf.sort()
  for u in pf:
   balk(u,-.176,H/2,.155,.109,H-.30)
   balk(u,.165,H/2,.12,.082,H-.22,0)
   feld('Konsolen','Eiche',u,-.244,-.093,.204,.234,.33,0)
   feld('Konsolen','Honig',u,-.244,-.184,.232,.262,.064,0)
  for i,j in zip(pf,pf[1:]):
   if any(i<u<j and art=='Luke' for u,art in oe):continue
   if any(i<u<j for u,_ in oe):
    for e in [-1,1]:strebe((i+j)/2,.17,(i+j)/2+e*.38,.54,-.185,.087,0)
   elif j-i>.67:
    strebe(i+.07,.175,j-.07,2.2)
    if j-i>1.20:strebe(j-.07,.175,i+.07,2.2,-.188)
 else:
  gr=[-L/2]+[k for t in sorted(tore) for k in t]+[L/2]
  for i,j in zip(gr[::2],gr[1::2]):
   for z,hoehe,tiefe in [(.02,.64,.19),(.393,.09,.207)]:
    n=max(1,round((j-i)/.85))
    for k in range(n):feld('Sockel','Sand',i+(k+.5)*(j-i)/n,-.17,z,(j-i)/n-.006,tiefe,hoehe)
def halle():
 # Durchgehender Eckkern hinter den wechselnd langen Bindern. Keine Sichtfuge zum Bruchstein.
 for e in (-1,1):
  for v in (-1,1):
   q('Ecke','Sand',e*4.63,v*3.38,1.49,.54,.54,3.64)
   for k in range(9):
    B,T=(.64,.52) if k%2 else (.52,.64)
    q('Ecke','Sand',e*(4.957-B/2),v*(3.707-T/2),-.105+k*.405,B,T,.395)
 q('Grund','Sand',0,0,-.165,9.64,7.14,.33)
 q('Belag','Pflaster',0,0,.007,9.01,6.51,.014,0)
 for oben in (False,True):
  b.st='Raum_Lager' if oben else 'Raum_Werk'
  wand(0,-3.4,0,9.6,oben,[(-3.15,'Laden'),(0,'Luke'),(3.15,'Laden')] if oben else [(-3.64,'Glas'),(-1.55,'Tor'),(.62,'Glas'),(2.98,'Glas')])
  wand(0,3.4,180,9.6,oben,[(-2.87,'Laden'),(2.83,'Laden')] if oben else [(-2.58,'Glas'),(2.51,'Tuer')])
  for e in (-1,1):
   wand(e*4.65,0,90*e,6.5,oben,[(-1.48,'Laden'),(1.48,'Laden')] if oben else ([(-1.55,'Glas'),(1.55,'Glas')] if e<0 else [(-2.23,'Glas'),(.14,'Hof')]))
   if oben:q('Fachwerk','Eiche',e*4.65,0,3.556, .4,7.16,.198)
   if oben:
    for j in (-1,1):q('Fachwerk','Eiche',e*4.74,j*3.4,4.85,.236,.34,2.4)
 for e in (-1,1):q('Fachwerk','Eiche',0,3.5*e,3.566,9.73,.34,.174)
 # Die Dachkammer und die Werkstatt teilen sich eine einzige Decke.
 b.st='Raum_Werk'
 platte=schnitt(quader(0,0,3.57,9.6,7.1,.16),quader(-.4,2.74,3.6,1.02,.92,1))
 teil('Decke_Werk','Dielen',schnitt(platte,quader(-3.73,-.593,3.6,1.24,2.94,.8)),0)
 for i in range(-4,5):
  x=i*1.02
  if i in (-4,-3):
   q('Balken','Honig',x,2.08,3.398,.157,2.40,.197,0)
   continue
  end=2.17 if i==0 else 3.28
  q('Balken','Honig',x,(end-3.28)/2,3.398,.157,end+3.28,.197,0)
 for y in (.95,-2.143):q('Balken','Eiche',-3.73,y,3.38,1.42,.15,.231,0)
 for k in range(17):
  z=(k+1)*3.65/17;y=1.87-k*.239
  q('Tuer_Werk_Lager' if k<10 else 'Tuer_Lager_Werk','Dielen',-3.73,y,z-.045,1.1,.27,.09,0)
  if k%2==0:
   for x in (-4.23,-3.23):q('Treppe','Honig',x,y,z+.402,.066,.066,.885,0)
 for x in (-4.23,-3.23):
  for z in (-.08,.88):stab('Treppe','Eiche',(x,1.955,.137+z),(x,-1.965,3.666+z),.11,.12,0)
  for y in (.927,-2.08):q('Treppe','Eiche',x,y,4.088,.11,.11,.89,0)
  stab('Treppe','Eiche',(x,.927,4.53),(x,-2.08,4.53),.09,.1,0)
  for k in range(1,10):q('Treppe','Honig',x,.927-.325*k,4.08,.056,.056,.88,0)
 q('Treppe','Eiche',-3.73,.927,4.53,1.09,.09,.105,0)
 for x in [-4.04,-3.84,-3.64,-3.44]:q('Treppe','Honig',x,.927,4.08,.055,.055,.88,0)
