"""Maße in Metern, Straße bei negativem Y. Eine Zeile Sculta je Körper."""
from math import *
from pathlib import Path
import json,random,subprocess,time,sys
R=random.Random(2012)
st='Raum_Werk';teile={}; fenster=[]; zeilen=[]; messung=[]
def f(x):
 return str(round(x,6))
def tup(*a):
 return '('+','.join(map(f,a))+')'
def pos(x,y,z):
 return ' | move'+tup(x,y,z)
def rot(x,y,z):
 return ' | rot'+tup(x,y,z)
def quader(x,y,z,b,t,h):
 return 'box'+tup(b,t,h)+pos(x,y,z)
def poly(p,a,b):
 return 'extrude2d(['+','.join(tup(*v) for v in p)+'],'+f(a)+','+f(b)+')'
def schnitt(a,b):
 return a+' | cut('+b+')'
def teil(g,m,s,l=1):
 k='b%05d'%len(teile)
 teile[k]=[st,g,m,l]
 zeilen.append(k+' = '+s+' | flat() | unwrap(angle=45,margin=0.01)')
def q(g,m,x,y,z,b,t,h,l=1):
 teil(g,m,quader(x,y,z,b,t,h),l)
def stab(g,m,p,r,b,t=None,l=1):
 dx,dy,dz=[v-u for u,v in zip(p,r)]
 mitte=[(u+v)/2 for u,v in zip(p,r)]
 teil(g,m,'box'+tup(dist(p,r),b,t or b)+rot(0,-degrees(atan2(dz,hypot(dx,dy))),0)+rot(0,0,degrees(atan2(dy,dx)))+pos(*mitte),l)
