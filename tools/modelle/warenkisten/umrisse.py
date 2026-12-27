from PIL import Image,ImageDraw
from math import hypot
def pt(x,y):return round(600+x*50),round(325-y*50)
def poly(*p):d.polygon([pt(*v) for v in p],0)
def kreis(x,y,r,f=0):d.ellipse([pt(x-r,y+r),pt(x+r,y-r)],f)
def speichern(name):
 with open('zeichen/'+name+'.png','xb') as f:im.save(f,'PNG')
 im.paste(255,(0,0,1200,650))
im=Image.new('L',(1200,650),255)
d=ImageDraw.Draw(im)
for y,l,r in [(-4,-10.7,11),(0,-11,10.6),(4,-10.8,10.9)]:
 poly((l,y-1.2),(r,y-1.2),(r-.12,y+1.2),(l+.15,y+1.2))
poly((-1.3,-6),(1.3,-6),(1.3,6),(-1.3,6))
speichern('eisen')
poly((-10,-5),(10,-5),(7,5),(-7,5))
# Halbkreis und flacher Kreisbogen, Stichhöhe 1 bei Sehne 6
for j in range(-150,151):
 y=j/50
 d.line([pt(1-(9-y*y)**.5,y),pt(5-(25-y*y)**.5,y)],255)
speichern('silber')
kreis(-8.5,0,2.5)
poly((-8.5,2),(5,1.5),(5,-1.5),(-8.5,-2))
poly((5,1.5),(5.5,3.8),(7.3,5),(8.2,3.6),(7.8,1.6),(9.5,1.7),(11,0),(9.5,-1.7),(7.8,-1.6),(8.2,-3.6),(7.3,-5),(5.5,-3.8),(5,-1.5))
kreis(-8.5,0,1,255)
for x in [-4,-.5,3]:kreis(x,0,.7,255)
speichern('beschlag')
L=hypot(19.5,9.7)
def a(t,h):return -9+(19.5*t-9.7*h)/L,-4.2+(9.7*t+19.5*h)/L
def rechteck(t,u,h):poly(a(t,h),a(u,h),a(u,-h),a(t,-h))
kreis(-9,-4.2,1.6)
rechteck(1.6,6.6,.9)
rechteck(0,1.6,.9)
rechteck(6.6,8.1,3.25)
poly(a(8.1,1.4),a(8.1,-1.4),a(L,0))
speichern('dolch')
kreis(0,-1.2,4.7)
kreis(0,-1.2,3,255)
poly((0,5.9),(2.5,4.2),(0,2.5),(-2.5,4.2))
speichern('silberring')