# Texturas dos .txd (RenderWare 3.7, PS2): le e regrava pixels e paletas no lugar, sem mudar o tamanho do arquivo.
import struct,re,os
import numpy as np
_t=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'../tools/ps2-native-recomp/pcsx2-gs/pcsx2/GS/GSTables.cpp')).read()
def _tab(n,h,w):
    s=re.search(r'columnTable%d\[\d+\]\[\d+\] =\s*\{(.*?)\n\};'%n,_t,re.S).group(1); return np.array([int(x) for x in re.findall(r'\d+',re.sub(r'//.*','',s))]).reshape(h,w)
C32,C16,C8,C4=_tab(32,8,8),_tab(16,8,16),_tab(8,16,16),_tab(4,16,32)
def _mapa(w,h,bpp):   # para cada pixel, posicao (em bytes ou meio-bytes) nos dados enviados como CT32/CT16
    W=max(w,32) if bpp==4 else max(w,16); H=max(h,16)
    y,x=np.mgrid[0:h,0:w]
    if bpp==8:
        inv=np.zeros((64,2),int)
        for j in range(8):
            for i in range(8): inv[C32[j,i]]=(j,i)
        b=C8[y%16,x%16]; p=inv[b//4]; Y=y//16*8+p[...,0]; X=x//16*8+p[...,1]; return (Y*(W//2)+X)*4+b%4
    inv=np.zeros((128,2),int)
    for j in range(8):
        for i in range(16): inv[C16[j,i]]=(j,i)
    b=C4[y%16,x%32]; p=inv[b//4]; Y=y//16*8+p[...,0]; X=x//32*16+p[...,1]; return (Y*(W//2)+X)*4+b%4
_c={}
def mapa(*a):
    if a not in _c: _c[a]=_mapa(*a)
    return _c[a]
_p=np.arange(256); _p=np.where((_p&24)==8,_p+8,np.where((_p&24)==16,_p-8,_p))   # ordem CSM1
class Tex:
    def __init__(s,x,p):
        u=lambda q,n=3:struct.unpack_from('<%dI'%n,x,q); s.x=x; s.fim=p+12+u(p)[1]; q=p+12; q+=12+u(q)[1]; s.nome=bytes(x[q+12:q+12+u(q)[1]]).split(b'\0')[0].decode('latin1'); q+=12+u(q)[1]; q+=12+u(q)[1]
        f=u(q+24,16); s.w,s.h,s.bpp,s.rf=f[:4]; s.ps,s.cs=f[12],f[13]; b=q+12+12+64+12; e=80 if s.rf&0x20000 else 0; s.pix=b+e; s.np=s.ps-e; s.pal=b+s.ps+(80 if s.cs%512 else 0)
    def indices(s):
        d=np.frombuffer(bytes(s.x[s.pix:s.pix+s.np]),np.uint8)
        if s.rf&0x20000==0: return (d[:s.w*s.h].reshape(s.h,s.w) if s.bpp==8 else None).astype(int)
        m=mapa(s.w,s.h,s.bpp)
        return d[m].astype(int) if s.bpp==8 else (d[m>>1]>>(4*(m&1))&15).astype(int)
    def paleta(s):
        n=16 if s.bpp==4 else 256; c=np.frombuffer(bytes(s.x[s.pal:s.pal+n*4]),np.uint8).reshape(n,4).astype(int); c=c[_p] if n==256 else c; c[:,3]=np.minimum(255,c[:,3]*255//128); return c
    def rgba(s): return s.paleta()[s.indices()].astype(np.uint8)
    def grava(s,ind,pal):
        n=len(pal); c=np.array(pal,int).copy(); c[:,3]=np.round(c[:,3]*128/255); c=c.astype(np.uint8)
        if n==256: t=c.copy(); t[_p]=c; c=t
        s.x[s.pal:s.pal+n*4]=c.tobytes(); d=np.frombuffer(bytes(s.x[s.pix:s.pix+s.np]),np.uint8).copy(); ind=ind.astype(np.uint8)
        if s.rf&0x20000==0: d[:s.w*s.h]=ind.reshape(-1)
        else:
            m=mapa(s.w,s.h,s.bpp)
            if s.bpp==8: d[m]=ind
            else:
                t=np.stack([d&15,d>>4],1).reshape(-1); t[m]=ind; d=t[::2]|t[1::2]<<4
        s.x[s.pix:s.pix+s.np]=d.tobytes()
def texturas(x):
    p=28; r=[]
    while p+12<=len(x) and struct.unpack_from('<I',x,p)[0]==0x15: t=Tex(x,p); r.append(t); p=t.fim
    return r
