# Classifica cada imagem unica pela origem no disco e pelo conteudo. classe(h,e,a) -> categoria
import numpy as np
MODELO=dict(personagem='anime6b',ilustracao='anime6b',interface='anime6b',carta='anime6b',miniatura='anime6b',cenario='pbrify',efeito='animesharp',letra='animesharp')
REPETE={'personagem','cenario','efeito'}
def origem(m):
    q=m.split('/'); g=q[1] if len(q)>1 else ''
    if m.startswith('game/card'): return 'carta'
    if g.startswith('s_samnail'): return 'miniatura'
    if q[0]=='chr': return 'efeito' if g=='cmn' else 'personagem'
    if q[0]=='stg' or m.startswith('story/stg'): return 'efeito' if g=='cmn' else 'cenario'
    if m.startswith('story/chr') or q[0]=='e' or 'photo' in m or g.startswith(('chrgrp','title','secret_chr','propaganda')): return 'ilustracao'
    if g=='skill' and not m.startswith('game/skill/cmn'): return 'letra'
    return 'interface'
ORD=['carta','miniatura','personagem','cenario','ilustracao','letra','interface','efeito']
def classe(onde,a):
    k=min((origem(m) for m,_,_ in onde),key=ORD.index)
    if k in('personagem','cenario'):   # brilhos e fumacas: muito preto puro sem recorte, ou transparencia gradual
        A=a[...,3]; l=a[...,:3].max(2)
        if ((A>8)&(A<112)).mean()>.3 or ((l<10).mean()>.3 and A.min()>=112 and np.abs(np.diff(l.astype(int),axis=1)).mean()<14): k='efeito'
    return k
