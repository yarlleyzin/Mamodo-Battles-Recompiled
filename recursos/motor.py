# Motor de ampliacao: modelos via spandrel na GPU, em lotes e ladrilhos; cor devolvida ao original; transparencia ampliada sem IA.
import os,sys,time
import numpy as np, torch
from PIL import Image
import spandrel, spandrel_extra_arches
spandrel_extra_arches.install()
A=os.path.dirname(os.path.abspath(__file__)); os.chdir(A); torch.backends.cudnn.benchmark=False
MOD=dict(gameai='4x-GameAI-2.0.pth',pbrify='4x-PBRify_UpscalerV4.pth',janai='4x-IllustrationJaNai-V1-DAT2.pth',animesharp='4x-AnimeSharp.pth',anime6b='RealESRGAN_x4plus_anime_6B.pth')
_m={}
def modelo(n):
    if n not in _m:
        _m.clear(); torch.cuda.empty_cache(); d=spandrel.ModelLoader(device='cpu').load_from_file('modelos/'+MOD[n]); assert d.scale==4
        tp=torch.float16 if d.supports_half else torch.bfloat16 if d.supports_bfloat16 else torch.float32; _m[n]=(d.model.cuda().eval().to(tp),tp)
    return _m[n]
@torch.inference_mode()
def rede(n,L,lote=8):   # L: imagens HxWx3 uint8 do mesmo tamanho -> 4x float
    m,tp=modelo(n); r=[]
    for i in range(0,len(L),lote):
        x=torch.from_numpy(np.stack(L[i:i+lote])).cuda().permute(0,3,1,2).to(tp)/255; y=m(x).float().clamp(0,1)*255; r+=list(y.permute(0,2,3,1).cpu().numpy())
    return r
def ladrilhos(n,I,lado,borda=16,lote=8):   # amplia uma lista de imagens quaisquer, cortadas em ladrilhos iguais (lado) com borda repartida
    J=[]; P=[]
    for k,a in enumerate(I):
        H,W=a.shape[:2]; hh,ww=max(H,lado),max(W,lado); b=np.pad(a,((0,hh-H),(0,ww-W),(0,0)),'edge'); ps=lado-2*borda
        ys=sorted({min(y,hh-lado) for y in range(0,max(1,hh-2*borda),ps)}); xs=sorted({min(x,ww-lado) for x in range(0,max(1,ww-2*borda),ps)})
        for y in ys:
            for x in xs: J.append(b[y:y+lado,x:x+lado]); P.append((k,y,x,hh,ww))
    R=rede(n,J,lote); O=[None]*len(I); w1=np.minimum(np.arange(lado*4)+.5,(np.arange(lado*4)+.5)[::-1]).clip(0,borda*4)/(borda*4); Q=[None]*len(I)
    for (k,y,x,hh,ww),r in zip(P,R):
        if O[k] is None: O[k]=np.zeros((hh*4,ww*4,3),np.float32); Q[k]=np.zeros((hh*4,ww*4,1),np.float32)
        wy=w1.copy(); wx=w1.copy()
        if y==0: wy[:borda*4]=1
        if y==hh-lado: wy[-borda*4:]=1
        if x==0: wx[:borda*4]=1
        if x==ww-lado: wx[-borda*4:]=1
        w=(wy[:,None]*wx[None])[...,None].astype(np.float32); s=np.s_[y*4:(y+lado)*4,x*4:(x+lado)*4]; O[k][s]+=r*w; Q[k][s]+=w
    return [(o/q)[:a.shape[0]*4,:a.shape[1]*4] for o,q,a in zip(O,Q,I)]
def sangrar(a):   # estende a cor para dentro das partes transparentes, para a borda nao puxar cor errada
    m=a[...,3]>0; c=a[...,:3].astype(np.float32)*m[...,None]; p=m.astype(np.float32)
    if m.all() or not m.any(): return a[...,:3].copy()
    R=[(i,j) for i in(-1,0,1) for j in(-1,0,1)]
    for _ in range(8):
        n=p==0
        if not n.any(): break
        s=sum(np.roll(c,r,(0,1)) for r in R); q=sum(np.roll(p,r,(0,1)) for r in R); n&=q>0; c[n]=s[n]/q[n][:,None]; p[n]=1
    return c.clip(0,255).astype(np.uint8)
def alfa(v,k=4,volta=False):   # bicubica limitada ao minimo/maximo dos vizinhos, com contorno firme so onde o original tem borda
    v=v.astype(np.float32); P=4; p=np.pad(v,P,'wrap' if volta else 'edge'); q=np.pad(p,1,'edge'); J=np.stack([q[1+i:q.shape[0]-1+i,1+j:q.shape[1]-1+j] for i in(-1,0,1) for j in(-1,0,1)])
    g=lambda x,f:np.array(Image.fromarray(x,'F').resize((x.shape[1]*k,x.shape[0]*k),f)); u=g(p,3); lo=g(J.min(0),2); hi=g(J.max(0),2)
    for ax in(0,1): u=(np.roll(u,2,ax)+2*np.roll(u,1,ax)+3*u+2*np.roll(u,-1,ax)+np.roll(u,-2,ax))/9
    d=hi-lo; t=(u-lo)/np.maximum(d,1e-3); f=1+1.4*np.clip(d/max(1,v.max())*2-.5,0,1); o=lo+d*np.clip((t-.5)*f+.5,0,1); o[o<.6]=0
    return (o[P*k:-P*k,P*k:-P*k]+.5).clip(0,255).astype(np.uint8)
PAD=16
def volta(a):   # a textura se repete? (bordas opostas parecidas em relacao a variacao interna)
    c=a.astype(np.float32); r=[]
    for ax in(0,1):
        d=np.abs(np.take(c,0,ax)-np.take(c,-1,ax)).mean(); i=np.abs(np.diff(c,axis=ax)).mean()+.5; r.append(d<2.2*i)
    return r
def borda(a,rep=True):   # RGBA -> RGB com margem (repetida se a textura e de repetir)
    r=volta(a) if rep else (0,0); c=sangrar(a); c=np.pad(c,((PAD,PAD),(0,0),(0,0)),'wrap' if r[0] else 'edge'); return np.pad(c,((0,0),(PAD,PAD),(0,0)),'wrap' if r[1] else 'edge')
def fecha(a,base,o,forca=.85,rep=True):   # devolve a cor original (baixa frequencia) e junta a transparencia
    H,W=a.shape[:2]; h,w=base.shape[:2]; b=o.reshape(h,4,w,4,3).mean((1,3)); dif=base.astype(np.float32)-b
    dif=np.dstack([np.array(Image.fromarray(dif[...,i],'F').resize((w*4,h*4),2)) for i in range(3)]); o=(o+dif*forca).clip(0,255); p=PAD*4
    r=np.zeros((H*4,W*4,4),np.uint8); r[...,:3]=(o[p:p+H*4,p:p+W*4]+.5).astype(np.uint8); A_=a[...,3]; mx=int(A_.max())
    r[...,3]=mx if A_.min()==mx else alfa(A_,4,rep and all(volta(a))); return r
def amplia(n,L,lado=None,lote=8,rep=True):   # lista de RGBA (qualquer tamanho) -> 4x RGBA
    B=[borda(a,rep) for a in L]; lado=lado or min(256,max(max(b.shape[:2]) for b in B)); lado=(lado+15)//16*16; O=ladrilhos(n,B,lado,16,lote); return [fecha(a,b,o,rep=rep) for a,b,o in zip(L,B,O)]
import torch.nn.functional as F
from concurrent.futures import ThreadPoolExecutor
_ex=ThreadPoolExecutor(8)
@torch.inference_mode()
def amplia_rgb(n,L,B,lado=None,lote=8,forca=.85):   # mesma conta de ladrilhos()+fecha(), feita na GPU
    m,tp=modelo(n); m.to(memory_format=torch.channels_last); lado=lado or min(256,max(max(b.shape[:2]) for b in B)); lado=(lado+15)//16*16; bd=16; J=[]; P=[]; G=[]
    for k,b in enumerate(B):
        H,W=b.shape[:2]; hh,ww=max(H,lado),max(W,lado); g=torch.from_numpy(np.pad(b,((0,hh-H),(0,ww-W),(0,0)),'edge')).cuda().permute(2,0,1); G.append((g,H,W,hh,ww)); ps=lado-2*bd
        for y in sorted({min(y,hh-lado) for y in range(0,max(1,hh-2*bd),ps)}):
            for x in sorted({min(x,ww-lado) for x in range(0,max(1,ww-2*bd),ps)}): J.append(g[:,y:y+lado,x:x+lado]); P.append((k,y,x))
    O=[torch.zeros((3,g[3]*4,g[4]*4),device='cuda') for g in G]; Q=[torch.zeros((1,g[3]*4,g[4]*4),device='cuda') for g in G]; t=torch.arange(lado*4,device='cuda')+.5; w1=torch.minimum(t,t.flip(0)).clamp(0,bd*4)/(bd*4)
    for i in range(0,len(J),lote):
        y_=m((torch.stack(J[i:i+lote]).to(tp)/255).to(memory_format=torch.channels_last)).float().clamp(0,1)*255
        for (k,y,x),r in zip(P[i:i+lote],y_):
            _,_,_,hh,ww=G[k]; wy=w1.clone(); wx=w1.clone()
            if y==0: wy[:bd*4]=1
            if y==hh-lado: wy[-bd*4:]=1
            if x==0: wx[:bd*4]=1
            if x==ww-lado: wx[-bd*4:]=1
            w=wy[:,None]*wx[None]; O[k][:,y*4:(y+lado)*4,x*4:(x+lado)*4]+=r*w; Q[k][:,y*4:(y+lado)*4,x*4:(x+lado)*4]+=w
    R=[]
    for a,o,q,(g,H,W,_,_) in zip(L,O,Q,G):
        o=(o/q)[:,:H*4,:W*4]; d=g[:,:H,:W].float()-F.avg_pool2d(o[None],4)[0]; o=(o+F.interpolate(d[None],scale_factor=4,mode='bilinear',align_corners=False)[0]*forca).clamp(0,255); p=PAD*4; R.append((o[:,p:p+a.shape[0]*4,p:p+a.shape[1]*4]+.5).byte().permute(1,2,0).cpu().numpy())
    return R
def amplia(n,L,lado=None,lote=8,rep=True):
    def fim(z):
        a,o=z; A_=a[...,3]; mx=int(A_.max()); al=np.full(o.shape[:2],mx,np.uint8) if A_.min()==mx else alfa(A_,4,rep and all(volta(a))); return np.dstack([o,al])
    return list(_ex.map(fim,zip(L,amplia_rgb(n,L,[borda(a,rep) for a in L],lado,lote))))
