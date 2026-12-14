"""Festes Kartenobjekt. Aufruf: python ziehbrunnen.py <leerer Ausgabeordner>
Erzeugt zwei eigenständige GLBs und die identische eingebettete Atlas-PNG.
Benötigt NumPy und Pillow. Alle Materialien entstehen hier aus Zahlenfeldern.
"""
from pathlib import Path
import sys, io, math, struct, random, json
from math import sin, cos, pi
import numpy as np
from PIL import Image

def atlas():
    rng = np.random.default_rng(1400)
    n = 256
    y, x = np.indices((n, n)) / n
    def noise(w, h=None):
        raw = rng.standard_normal((h or w, w)).astype('f')
        return np.asarray(Image.fromarray(raw).resize((n,n),Image.Resampling.BICUBIC))
    palette = ['908475','ab9e85','827b6a','9b907d','b8aa8e','978c78','726e5e','4d4941',
               '855433','67422a','b08250','495456','586267','41494e','c3a36a','315554']
    result = Image.new('RGB',(1024,1024))
    for k,color in enumerate(palette):
        col=np.array(list(bytes.fromhex(color)),dtype=float)
        grain=noise(n)
        mottled=noise(6)*6+noise(17)*6+noise(38)*5+noise(99)*4+grain*5
        tint=np.zeros((n,n,3))
        if k<8:
            value=mottled+noise(4)*4+np.sin(29*y+noise(6)*1.3)*2
            value-=np.maximum(0,noise(115)-1.0)*23
            moss=np.clip((noise(7)+.42*noise(26)+.24*grain-1.0)*.58,0,1)
            tint=moss[:,:,None]*[-33,-18,-38]
            value-=12*np.exp(-np.minimum.reduce([x,y,1-x,1-y])*18)
        elif k in (8,9,10):
            a=x+.009*noise(5,3)+.011*np.sin(y*9+x*3)
            for u,v in ((.22,.42),(.76,.71)):
                radius=np.hypot((x-u)*1.35,(y-v)*.58)
                a+=(x-u)*.75*np.exp(-radius*24)
            value=.42*mottled+noise(88,5)*11+noise(175,16)*5+np.sin(240*a)*4
            value-=np.clip(np.sin(160*a+noise(7))-.81,0,.2)*90
            value-=np.maximum(0,noise(96,4)-1.14)*19
        elif k in (11,12):
            value=mottled*.8+noise(6,19)*5+noise(76,8)*3
            tint=np.clip(noise(9)+.32*grain-.46,0,1)[:,:,None]*[29,21,-12]
        elif k==13:
            value=mottled*.7+7*noise(4,20)
            tint=np.clip(.75*noise(5)+.6*noise(17)-.8,0,1)[:,:,None]*[53,16,-7]
        elif k==14:
            value=grain*5+10*np.sin((x+y*4)*44)+6*np.sin((x+y)*84)+noise(16,6)*4
        else:
            value=.3*mottled+noise(9,65)*7+noise(4,18)*9
        cell=np.clip(col[None,None,:]+tint+value[:,:,None],0,255).astype('uint8')
        result.paste(Image.fromarray(cell),((k%4)*n,(k//4)*n))
    out=io.BytesIO()
    result.save(out,format='PNG')
    return out.getvalue()

def vec(v):
    return np.array(v,dtype=float)

def unit(v):
    return v/np.linalg.norm(v)

def game(p):
    return (p[0],p[2],-p[1])

class Mesh:
    def __init__(self):
        self.p=[];self.n=[];self.uv=[];self.i=[]
    def face(self,points,material,uv=None):
        p=np.array(points,dtype=float)
        normal=unit(np.cross(p[1]-p[0],p[2]-p[0]))
        if uv is None:
            u=unit(p[1]-p[0]); v=np.cross(normal,u)
            uv=p@np.stack([u,v],axis=1)
            uv=(uv-uv.min(axis=0))/np.maximum(np.ptp(uv,axis=0),.001)
        idx=len(self.p)
        for a,b in zip(p,uv):
            self.p.append(game(a)); self.n.append(game(normal))
            self.uv.append(((material%4+.05+.90*b[0])/4,(material//4+.05+.90*b[1])/4))
        for k in range(1,len(p)-1):self.i.extend([idx,idx+k,idx+k+1])
    def bands(self,rings,mat,caps=True):
        n=len(rings[0])
        for h,(r,s) in enumerate(zip(rings,rings[1:])):
            for i in range(n):
                j=(i+1)%n
                self.face([r[i],r[j],s[j],s[i]],mat(i,h) if callable(mat) else mat)
        if caps:
            m=mat(0,0) if callable(mat) else mat
            self.face(rings[0][::-1],m)
            self.face(rings[-1],m)
    def rod(self,a,b,r,m,n=10,r2=None,cap=True):
        a,b=vec(a),vec(b)
        w=unit(b-a)
        u=unit(np.cross(w,[0,0,1] if abs(w[2])<.9 else [0,1,0]))
        v=np.cross(w,u)
        ring=lambda p,t:[p+t*(cos(i*2*pi/n)*u+sin(i*2*pi/n)*v) for i in range(n)]
        self.bands([ring(a,r),ring(b,r if r2 is None else r2)],m,cap)
    def beam(self,a,b,width,depth,mat,bevel=0,axis=None):
        a,b=vec(a),vec(b)
        w=unit(b-a)
        if axis is None:axis=[1,0,0] if abs(w[0])<.98 else [0,1,0]
        u=unit(vec(axis)-np.dot(w,axis)*w)
        v=np.cross(w,u)
        x,y=width*.5,depth*.5
        e=bevel
        shape=[(-x,-y),(x,-y),(x,y),(-x,y)]
        if e:shape=[(-x+e,-y),(x-e,-y),(x,-y+e),(x,y-e),(x-e,y),(-x+e,y),(-x,y-e),(-x,-y+e)]
        self.bands([[p+u*s+v*t for s,t in shape] for p in (a,b)],mat)
    def save(self,path,png,far):
        buf=bytearray()
        j={'asset':{'version':'2.0','generator':'Reichsgilde · Ziehbrunnen'},
           'scene':0,'scenes':[{'nodes':[0]}],
           'nodes':[{'name':'Ziehbrunnen','children':[1,2,3]},
                    {'name':('Brunnen_Fern' if far else 'Brunnen_Nah'),'mesh':0},
                    {'name':'Wasser_Entnahme','translation':[0,0,1.30]},
                    {'name':'Wasser_Eimer','translation':[0,1.03,.72]}],
           'meshes':[{'name':'Ziehbrunnen','primitives':[{'attributes':{'POSITION':0,'NORMAL':1,'TEXCOORD_0':2},'indices':3,'material':0}]}],
           'materials':[{'name':'Ziehbrunnen_Atlas','pbrMetallicRoughness':{'metallicFactor':0,'roughnessFactor':.91,'baseColorTexture':{'index':0}}}],
           'textures':[{'source':0,'sampler':0}],'samplers':[{'magFilter':9729,'minFilter':9987,'wrapS':33071,'wrapT':33071}],
           'images':[{'name':'ziehbrunnen_atlas','mimeType':'image/png','bufferView':4}],
           'accessors':[],'bufferViews':[]}
        def append(raw,target=None):
            view={'buffer':0,'byteOffset':len(buf),'byteLength':len(raw)}
            if target:view['target']=target
            j['bufferViews'].append(view)
            buf.extend(raw);buf.extend(bytes((-len(buf))%4))
        assert len(self.p)<65536
        for i,arr in enumerate((self.p,self.n,self.uv,self.i)):
            data=np.array(arr,dtype='<u2' if i==3 else '<f4')
            assert np.isfinite(data).all()
            append(data.tobytes(),34963 if i==3 else 34962)
            acc={'bufferView':i,'componentType':5123 if i==3 else 5126,'count':len(data),'type':['VEC3','VEC3','VEC2','SCALAR'][i]}
            if i==0:
                acc.update(min=data.min(axis=0).tolist(),max=data.max(axis=0).tolist())
                print('Abmessungen',np.ptp(data,axis=0))
            j['accessors'].append(acc)
        append(png)
        j['buffers']=[{'byteLength':len(buf)}]
        raw=json.dumps(j,separators=(',',':'),ensure_ascii=False).encode()
        raw+=b' '*((-len(raw))%4)
        with path.open('xb') as f:
            f.write(struct.pack('<4sIIII',b'glTF',2,28+len(raw)+len(buf),len(raw),0x4e4f534a))
            f.write(raw);f.write(struct.pack('<II',len(buf),0x004e4942));f.write(buf)
        print(path.name,len(self.i)//3,'Dreiecke')

def build(far=False):
    rng=random.Random(1480)
    net=Mesh()
    beam=net.beam;rod=net.rod
    def polar(r,t,z):return vec((r*cos(t),r*sin(t),z))
    # Steinlagen mit versetzten Fugen, abgegriffene helle Decksteine
    def course(n,lo,hi,r0,r1,delta,colors,edge):
        for i in range(n):
            gap=.008 if not far else 0
            a=2*pi*(i+delta)/n+gap
            b=2*pi*(i+1+delta)/n-gap
            r=r1+(0 if far else rng.uniform(-.011,.011))
            z=hi+(0 if far else rng.uniform(-.004,.003))
            m=rng.choice(colors)
            def band(h,e):
                return [polar(r-e,a+e,h),polar(r-e,b-e,h),polar(r0+e,b-e,h),polar(r0+e,a+e,h)]
            if far:
                low=band(lo,0);up=band(z,0)
                for side in [0,2]:
                    net.face([low[side],low[side+1],up[side+1],up[side]],m if side==0 else 6)
                if z>.81 or z<.12:net.face(up,m)
                if z>.81:net.face(low[::-1],6)
            else:
                net.bands([band(lo,edge*.65),band(lo+edge,0),band(z-edge,0),band(z,edge)],m)
    if far:
        course(12,0,.115,.59,.998,0,[2,6],0)
        course(12,.115,.75,.585,.866,0,[0,1,2,3],0)
        course(12,.75,.917,.55,.935,0,[4,1,5],0)
    else:
        course(16,0,.107,.54,.986,.5,[2,5,6],.013)
        for k in range(3):
            course(14,.108+.21*k,.314+.21*k,.585,.865,.5*(k%2),[0,1,2,3,5,6] if k else [2,6,5],.012)
        course(14,.738,.917,.548,.934,.5,[1,4,4,5],.019)
        # Zurückliegender Fugenmörtel und dunkler Schacht
        for ri,ro,z0,z1 in [(.60,.833,.05,.758),(.564,.895,.757,.888)]:
            for i in range(24):
                a=pi*i/12;b=pi*(i+1)/12
                for r,aa,bb in [(ro,a,b),(ri,b,a)]:
                    net.face([polar(r,aa,z0),polar(r,bb,z0),polar(r,bb,z1),polar(r,aa,z1)],7)
    rod((0,0,.32),(0,0,.35),.61,15,12 if far else 24)
    bevel=0 if far else .013
    # Eichenpfosten, Zapfen und Kopfbänder
    for side in (-1,1):
        x=.734*side
        beam((x,0,.875),(x,0,2.54),.176,.192,8,bevel)
        beam((x,-.71,2.245),(x,.71,2.245),.142,.135,9,bevel)
        for sy in (-1,1):
            beam((x,0,1.93),(x,.45*sy,2.23),.092,.082,8)
            beam((x,.737*sy,2.22),(x,0,2.707),.111,.122,8,bevel*.6)
        if not far:
            for z in (.975,1.575,1.788):
                beam((x,0,z-.032),(x,0,z+.032),.192,.21,13,.009)
            for z in (1,1.58,1.79,2.21):
                rod((x,-.097,z),(x,-.121,z),.023,13,7)
            beam((x,0,1.97),(x*.59,0,2.46),.095,.108,9,.006,axis=[0,1,0])
    beam((-.88,0,2.464),(.88,0,2.464),.142,.129,8,bevel)
    # Welle, Eisenlager, Kurbel und aufgewickeltes Hanfseil
    rod((-.953,0,1.682),(.956,0,1.682),.061,9,8)
    rod((-.54,0,1.682),(.54,0,1.682),.104,8,8 if far else 14)
    for x in (-.46,.46):
        rod((x-.027,0,1.682),(x+.027,0,1.682),.113,13,8 if far else 12)
    if far:rod((-.18,0,1.682),(.045,0,1.682),.128,14,8)
    else:
        for i in range(9):
            x=-.181+i*.025
            rod((x,0,1.682),(x+.021,0,1.682),.123,14,14)
        for x in (-.85,.85):
            rod((x-.042,0,1.682),(x+.042,0,1.682),.086,13,10)
    beam((.93,.032,1.724),(.93,-.175,1.356),.061,.071,13,bevel*.44)
    rod((.909,-.161,1.38),(1.165,-.161,1.38),.034,10,8)
    if not far:rod((1.145,-.161,1.38),(1.182,-.161,1.38),.043,13,8)
    rod((.016,-.114,1.69),(0,-.116,1.302),.014,14,6)
    if not far:
        for i in range(3):
            rod((0,-.116,1.31+i*.014),(0,-.116,1.322+i*.014),.024,14,8,cap=False)
    # Eimer mit Eisenreifen und Henkel
    n=8 if far else 12
    rod((0,-.116,.853),(0,-.116,1.154),.141,lambda i,h:[8,10,8,9][i%4],n,.166,False)
    rod((0,-.116,.85),(0,-.116,.86),.141,9,n)
    for z,r in [(.901,.15),(1.105,.167)]:
        rod((0,-.116,z),(0,-.116,z+.025),r,13,n,r+.002,False)
    for i in range(n):
        def bucket(r,j,z):return polar(r,2*pi*j/n,z)+vec((0,-.116,0))
        net.face([bucket(.166,i,1.154),bucket(.166,i+1,1.154),bucket(.145,i+1,1.154),bucket(.145,i,1.154)],10)
        net.face([bucket(.145,i,1.154),bucket(.145,i+1,1.154),bucket(.131,i+1,.858),bucket(.131,i,.858)],9)
    rod((0,-.116,1.104),(0,-.116,1.109),.144,15,n)
    for i in range(4 if far else 8):
        def arc(j):
            a=pi*j/(4 if far else 8)
            return (.169*cos(a),-.116,1.13+.176*sin(a))
        rod(arc(i),arc(i+1),.012,13,5,cap=False)
    # Schindeldach mit offenen Giebeldreiecken, Windbrettern und First
    for sy in (-1,1):
        beam((-1.09,.737*sy,2.245),(1.09,.737*sy,2.245),.097,.125,9,bevel)
        if far:
            beam((0,.831*sy,2.258),(0,0,2.804),2.18,.065,12)
        else:
            beam((0,.81*sy,2.255),(0,0,2.79),2.13,.052,9)
            for row in range(4):
                count=11+row%2
                for i in range(count):
                    x=-1.108+(i+.5)*(2.216/count)
                    t=.835-row*.208+rng.uniform(-.009,.009)
                    end=max(.002,t-.26)
                    def loc(y,h):return (x,sy*y,2.808-.66*y+h)
                    beam(loc(t,.038+row*.007+rng.uniform(-.005,.005)),loc(end,.017+row*.007),
                         2.216/count-.003,.036,12 if rng.random()<.60 else 11)
        for sx in (-1,1):
            beam((sx*1.093,sy*.84,2.258),(sx*1.093,0,2.829),.06,.107,8,bevel*.5)
    beam((-1.155,0,2.865),(1.155,0,2.865),.145,.109,9,bevel)
    if not far:
        for x in (-.81,.81):
            beam((x,0,2.799),(x,0,2.929),.055,.159,13,.004,axis=[1,0,0])
            rod((x,-.078,2.87),(x,-.091,2.87),.015,13,6)
    return net

if __name__=='__main__':
    dest=Path(sys.argv[1])
    dest.mkdir(parents=True,exist_ok=True)
    png=atlas()
    with (dest/'ziehbrunnen_atlas.png').open('xb') as f:f.write(png)
    for far in [False,True]:
        build(far).save(dest/('ziehbrunnen_fern.glb' if far else 'ziehbrunnen.glb'),png,far)
