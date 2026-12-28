# Lote na GPU: cada imagem unica e ampliada uma vez (up/<hash>.png); pode ser parado e retomado. Uso: lote.py [lista.pkl]  lista: [(hash,arquivo,categoria)]
import sys,pickle,collections,time; from motor import *; from classes import *; from concurrent.futures import ThreadPoolExecutor
os.makedirs('up',exist_ok=True); t0=time.time()
if __name__!='__main__': sys.argv=sys.argv[:1]
def le(p,k): a=np.array(Image.open(p).convert('RGBA')); return a[:896,:640] if k=='carta' and a.shape[:2]==(1024,1024) else a
def grava(h,o,k):
    im=Image.fromarray(o)
    if k=='carta': im=im.resize((im.width*3//4,im.height*3//4),1)
    im.save('up/%s.tmp'%h,'PNG',compress_level=1); os.replace('up/%s.tmp'%h,'up/%s.png'%h)
if __name__=='__main__':
    PT=int(os.environ.get('PARTE','0')); NP=int(os.environ.get('PARTES','1'))
    if len(sys.argv)>1: J=pickle.load(open(sys.argv[1],'rb'))
    else:
        I=pickle.load(open('inventario.pkl','rb')); O={}
        for e in I.values():
            if 'orig' in e['idi']: O.setdefault(e['img'],set()).update(e['onde'])
        J=[]
        for h,o in O.items():
            k=classe(o,np.array(Image.open('orig/%s.png'%h))); J.append((h,'orig/%s.png'%h,k))
        if PT==0: pickle.dump(J,open('lista_orig.pkl','wb')); print(collections.Counter(k for *_,k in J))
    J=[j for j in J if sum(j[0].encode())%NP==PT]; G=collections.defaultdict(list); pula=0
    for h,p,k in J:
        if os.path.exists('up/%s.png'%h): pula+=1; continue
        w,hh=Image.open(p).size
        if k=='carta': w,hh=min(w,640),min(hh,896)
        G[MODELO[k],k in REPETE,k=='carta',hh,w].append((h,p,k))
# leitura e gravacao em processos separados; a GPU nunca espera por elas
def prep(t):
    h,p,k,rep=t; a=le(p,k)
    if min(a.shape[:2])<16 or a[...,:3].reshape(-1,3).std(0).max()<1: return a,None,np.dstack([alfa(a[...,c]) for c in range(4)])
    A_=a[...,3]; mx=int(A_.max()); return a,borda(a,rep),(None if A_.min()==mx else alfa(A_,4,rep and all(volta(a))))
def salva(h,rgb,al,k,mx): grava(h,rgb if rgb.shape[2]==4 else np.dstack([rgb,np.full(rgb.shape[:2],mx,np.uint8) if al is None else al]),k)
if __name__=='__main__':
    from concurrent.futures import ProcessPoolExecutor
    t1=t0; px=n=0; L=[]
    for (m,rep,ca,hh,w),Q in sorted(G.items(),key=lambda t:t[0]):
        s=max(hh,w)+32; lado=min(s,416 if ca else 256); area=(hh+32)*(w+32); B=max(1,min(64,int((1.3e6 if ca else 3e6) if m!='pbrify' else 8e5)//area)); L+=[(m,rep,ca,lado,area,Q[i:i+B]) for i in range(0,len(Q),B)]
    with ProcessPoolExecutor(4) as pe, ProcessPoolExecutor(5) as pg:
        fila=collections.deque(); it=iter(L); sv=collections.deque()
        def enche():
            while len(fila)<5:
                try: b=next(it)
                except StopIteration: return
                fila.append((b,[pe.submit(prep,(h,p,k,b[1])) for h,p,k in b[5]]))
        enche()
        while fila:
            (m,rep,ca,lado,area,Q),fu=fila.popleft(); enche(); R=[f.result() for f in fu]; g=[j for j,r in enumerate(R) if r[1] is not None]; O=dict(zip(g,amplia_rgb(m,[R[j][0] for j in g],[R[j][1] for j in g],lado,max(1,int((3.4e5 if m!='pbrify' else 7e4)/lado**2))))) if g else {}
            for j,(h,p,k) in enumerate(Q): sv.append(pg.submit(salva,h,O[j] if j in O else R[j][2],R[j][2] if j in O else None,k,int(R[j][0][...,3].max())))
            while len(sv)>24: sv.popleft().result()
            px+=area*len(Q); n+=len(Q)
            if time.time()-t1>20: t1=time.time(); print(n,'%s %.0fs %.2f Mpx/s'%(m,t1-t0,px/1e6/(t1-t0)),flush=True)
        for f in sv: f.result()
    print('fim',n,'novas',pula,'ja prontas; VRAM max %.1f GB %.0fs'%(torch.cuda.max_memory_allocated()/1e9 if n else 0,time.time()-t0))
