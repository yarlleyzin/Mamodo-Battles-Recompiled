# Formato .FPK da Eighting: {0, n, 0x10, tamanho}, n x {nome[32], 0, offset, comprimido, final}; dados PRS
import struct,sys,os
def prs(s,n,msb=True):
    o=bytearray(); p=0; b=0; k=0
    def bit():
        nonlocal b,k,p
        if k==0: b=s[p]; p+=1; k=8
        k-=1
        return (b>>k)&1 if msb else (b>>(7-k))&1
    while len(o)<n:
        if bit(): o.append(s[p]); p+=1; continue
        if bit():
            if msb: v=s[p]<<8|s[p+1]
            else: v=s[p]|s[p+1]<<8
            p+=2
            l=v&7; off=(v>>3)-0x2000
            if l==0: l=s[p]+1; p+=1
            else: l+=2
        else:
            l=bit()<<1; l|=bit(); l+=2; off=s[p]-256; p+=1
        a=len(o)+off
        if a<0: raise ValueError('ref')
        for i in range(l): o.append(o[a+i])
    return bytes(o)
def itens(d):
    z,n,h,t=struct.unpack_from('<4I',d)
    for i in range(n):
        q=h+i*48; nome=d[q:q+36].split(b'\0')[0].decode('latin1'); off,c,u=struct.unpack_from('<3I',d,q+36); yield nome,off,c,u
def ler(d,off,c,u): return d[off:off+c] if c==u else prs(d[off:off+c],u)
if __name__=='__main__':
    d=open(sys.argv[1],'rb').read()
    for nome,off,c,u in itens(d):
        try: x=ler(d,off,c,u); ok=len(x)==u
        except Exception as e: x=b''; ok=repr(e)
        print(nome,hex(off),c,u,ok)
        if len(sys.argv)>2 and x:
            f=os.path.join(sys.argv[2],nome.replace('/','_')); os.makedirs(sys.argv[2],exist_ok=True); open(f,'wb').write(x)
