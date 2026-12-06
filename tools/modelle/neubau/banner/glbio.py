import json, struct, hashlib
def lade(pfad):
    d=open(pfad,'rb').read()
    magic,ver,ln=struct.unpack('<III',d[:12])
    off=12; j=None; b=None
    while off<len(d):
        cl,ct=struct.unpack('<II',d[off:off+8]); c=d[off+8:off+8+cl]
        if ct==0x4E4F534A: j=json.loads(c.decode('utf8'))
        elif ct==0x004E4942: b=c
        off+=8+cl
    return j,b
def speichere(pfad,j,b):
    js=json.dumps(j,separators=(',',':')).encode('utf8')
    js+=b' '*((-len(js))%4)
    b=b+b'\0'*((-len(b))%4)
    tot=12+8+len(js)+8+len(b)
    out=struct.pack('<III',0x46546C67,2,tot)+struct.pack('<II',len(js),0x4E4F534A)+js+struct.pack('<II',len(b),0x004E4942)+b
    open(pfad,'wb').write(out)
CT={5120:('b',1),5121:('B',1),5122:('h',2),5123:('H',2),5125:('I',4),5126:('f',4)}
NC={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}
def acc_bytes(j,b,i):
    a=j['accessors'][i]; bv=j['bufferViews'][a['bufferView']]
    n=a['count']; nc=NC[a['type']]; sz=CT[a['componentType']][1]*nc
    st=bv.get('byteStride',sz); o=bv.get('byteOffset',0)+a.get('byteOffset',0)
    return b''.join(b[o+k*st:o+k*st+sz] for k in range(n))
def acc_werte(j,b,i):
    a=j['accessors'][i]; nc=NC[a['type']]; f=CT[a['componentType']][0]
    raw=acc_bytes(j,b,i); v=struct.unpack('<%d%s'%(a['count']*nc,f),raw)
    return [v[k*nc:(k+1)*nc] for k in range(a['count'])]
