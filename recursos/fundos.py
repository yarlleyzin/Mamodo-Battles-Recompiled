# Fundos das telas 2D em 16:9: a imagem original ocupa so o 4:3 (colunas 192 em diante nas pecas da esquerda, ate 319 nas da direita)
# e o resto da peca e uma margem lisa que nunca aparecia. Aqui a margem recebe a continuacao do desenho. So copia indices da propria
# imagem, entao a paleta e a parte 4:3 nao mudam.
import numpy as np
P=lambda i,j,k,l:((i,k),(j,l))   # (pecas da esquerda), (pecas da direita)
CEU={'game/submenu':[P(39,40,41,42)],'game/keyconfig':[P(4,3,2,1)],'game/name_entry':[P(5,4,3,2)],'game/secret':[P(6,5,4,3)],'game/password':[P(9,8,7,6)],
 'game/timerank':[P(3,2,1,0)],'game/point':[P(26,25,24,23)],'game/cshop':[P(10,9,8,7)],'game/movegallery':[P(11,10,9,8)],'game/cgallery':[P(22,21,20,19)],'game/ikusei':[P(3,2,1,0),P(97,96,95,94)]}
ESPELHO={'game/stmenu':[P(24,23,22,21)],'game/vs/vs_etc':[((14,),())]}
RAIOS={'game/chrsel':69}
ITENS=sorted({*CEU,*ESPELHO,*RAIOS})
CLARAO={'game/chrsel':59}; PLACA={'game/chrsel':55}
def aplica(it,T):
    for (es,di) in CEU.get(it,[])+ESPELHO.get(it,[]):
        for L,esq in((es,1),(di,0)):
            for i in L:
                k=T[i].indices().copy(); c=np.arange(512)
                if it in CEU: f=np.where(c<194,194,c) if esq else np.where(c>317,317,c)
                else: f=np.where(c<=192,np.minimum(386-c,511),c) if esq else np.where(c>=319,np.maximum(637-c,0),c)
                T[i].grava(k[:,f],T[i].paleta())
    if it in CLARAO: t=T[CLARAO[it]]; k=t.indices().copy(); k[:,:133]=k[:,133:134]; t.grava(k,t.paleta())
    if it in PLACA:   # placa dourada atras do 1P/2P: terminava num corte reto na coluna 0 (fora do 4:3, que comeca na 32); ganha contorno curvo
        t=T[PLACA[it]]; k=t.indices().copy(); c=t.rgba().astype(int); vazio=k[300,0]; perto=lambda *q:k.flat[np.abs(c-np.array(q)).sum(2).argmin()]; traco=[perto(0,0,0,255)]*2+[perto(155,121,50,255)]*2+[perto(251,242,215,255)]*2
        for y in range(8,128):
            x=int(round(8*((y-68)/60)**2)); q=k[y].copy(); k[y,:x]=vazio
            for n,v in enumerate(traco):
                if c[y,x+n,3]>200: k[y,x+n]=v
            if y>125: k[y,:x+8]=np.where(c[y,:x+8,3]>200,traco[0],q[:x+8]); k[y,:x]=vazio
        t.grava(k,t.paleta())
    if it in RAIOS:   # raios que saem do canto (512,256): segue cada raio ate a coluna onde a pintura termina
        t=T[RAIOS[it]]; k=t.indices().copy(); y,x=np.mgrid[0:256,0:512]; b=133; m=x<b; yy=(256-(256-y)*(512-b)/(512-x)).round().astype(int).clip(0,255); k[m]=k[yy[m],b]; t.grava(k,t.paleta())
