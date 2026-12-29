"""Einzelne 8x8-Bloecke in einem JPEG tauschen, alle uebrigen bleiben Koeffizient fuer Koeffizient gleich (Baseline, 4:4:4, gleiche Tabellen)."""
def teile(b):
    i=2; seg=[]
    while True:
        m,l=b[i+1],b[i+2]<<8|b[i+3]; seg.append((m,b[i+4:i+2+l])); i+=2+l
        if m==0xDA: return seg,b[:i],b[i:b.rindex(b'\xff\xd9')]
def tabellen(seg):
    T={}
    for m,d in seg:
        i=0
        while m==0xC4 and i<len(d):
            n=d[i+1:i+17]; w=d[i+17:i+17+sum(n)]; c=k=0; t={}
            for l in range(16):
                for _ in range(n[l]): t[l+1,c]=w[k]; c+=1; k+=1
                c<<=1
            T[d[i]]=t; i+=17+sum(n)
    return T
def lesen(b):
    seg,_,s=teile(b); assert any(m==0xC0 for m,_ in seg) and not any(m==0xDD for m,_ in seg)
    T=tabellen(seg); s=s.replace(b'\xff\x00',b'\xff'); z=int.from_bytes(s,'big'); L=len(s)*8; bits=bin(z)[2:].zfill(L); p=0
    sof=[d for m,d in seg if m==0xC0][0]; H,W=sof[1]<<8|sof[2],sof[3]<<8|sof[4]; assert all(sof[7+3*c]==0x11 for c in range(3))
    sos=[d for m,d in seg if m==0xDA][0]; zu=[(sos[2+2*c]>>4,sos[2+2*c]&15) for c in range(3)]; aus=[]; dc=[0]*3
    def sym(t):
        nonlocal p
        c=0
        for l in range(1,17):
            c=c<<1|(bits[p]=='1'); p+=1
            if (l,c) in t: return t[l,c]
        raise ValueError
    def zahl(n):
        nonlocal p
        if not n: return 0
        v=int(bits[p:p+n],2); p+=n; return v if v>>(n-1) else v-(1<<n)+1
    for _ in range((H//8)*(W//8)):
        for c in range(3):
            q=[0]*64; dc[c]+=zahl(sym(T[zu[c][0]])); q[0]=dc[c]; i=1
            while i<64:
                r=sym(T[16+zu[c][1]])
                if r==0: break
                i+=r>>4; q[i]=zahl(r&15) if r&15 else 0; i+=1
            aus.append(q)
    return aus,zu
def schreiben(vorlage,bl,zu):
    seg,kopf,_=teile(vorlage); T={k:{v:lc for lc,v in t.items()} for k,t in tabellen(seg).items()}; o=[]; dc=[0]*3
    def sym(t,s): l,c=t[s]; o.append(format(c,f'0{l}b'))
    def zahl(v,n):
        if n: o.append(format(v if v>0 else v+(1<<n)-1,f'0{n}b'))
    for k,q in enumerate(bl):
        c=k%3; d=q[0]-dc[c]; dc[c]=q[0]; n=abs(d).bit_length(); sym(T[zu[c][0]],n); zahl(d,n); r=0; t=T[16+zu[c][1]]
        for v in q[1:]:
            if v==0: r+=1; continue
            while r>15: sym(t,0xF0); r-=16
            n=abs(v).bit_length(); sym(t,r<<4|n); zahl(v,n); r=0
        if r: sym(t,0)
    s=''.join(o); s+='1'*(-len(s)%8); return kopf+int(s,2).to_bytes(len(s)//8,'big').replace(b'\xff',b'\xff\x00')+b'\xff\xd9'
def tausche(alt,neu,wahl):
    a,z=lesen(alt); n,_=lesen(neu); assert schreiben(alt,a,z)==alt,'Rundlauf'
    return schreiben(alt,[n[i] if wahl[i//3] else a[i] for i in range(len(a))],z)
