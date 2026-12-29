"""Gera localizacao/jp.bin a partir da copia do usuario: desenhos com X para confirmar e Circulo para voltar,
e a continuacao dos fundos em 16:9. So move pedacos das proprias imagens do jogo; a ISO so e lida.
Uso: python recursos/botoes.py --iso jogo.iso [--saida localizacao/jp.bin]"""
import argparse, os, struct, sys

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
import numpy as np
import disc, fpk, fundos, txdps2

SEC = 2048
# telas que so trocam Circulo e X de lugar dentro da propria textura
LADOS = [("game/submenu", 78), ("game/submenu", 79), ("game/movegallery", 25), ("game/cshop", 11),
         ("game/cshop", 12), ("game/cgallery", 26), ("game/cgallery", 27)]
ITENS = sorted({it for it, _ in LADOS} | set(fundos.ITENS) | {"game/name_entry", "game/password", "game/timerank",
               "game/cgallery", "game/skill/cmn", "story/etc/0000", "cmn/mcard/cmn/1000", "game/ikusei", "game/stmenu"})


def comprime(d):
    o, fl, k, v, p, n = bytearray(), 0, 0, {}, 0, len(d)

    def bit(b):
        nonlocal fl, k
        if k == 0:
            fl = len(o)
            o.append(0)
            k = 8
        k -= 1
        o[fl] |= b << k
    while p < n:
        q = v.get(d[p:p + 3], -1) if p + 3 <= n else -1
        t = 0
        if q >= 0 and p - q <= 0x1fff:
            m = min(256, n - p)
            while t < m and d[q + t] == d[p + t]:
                t += 1
        if t >= 3:
            bit(0)
            bit(1)
            x = ((q - p + 0x2000) & 0x1fff) << 3
            if t <= 9:
                x |= t - 2
                o += bytes((x >> 8, x & 255))
            else:
                o += bytes((x >> 8, x & 255, t - 1))
        else:
            t = 1
            bit(1)
            o.append(d[p])
        for i in range(p, p + t):
            v[d[i:i + 3]] = i
        p += t
    bit(0)
    bit(1)
    o += b"\0\0\0"
    return bytes(o)


def pm(g):   # RGBA 0..255 -> pre-multiplicado 0..1
    g = g.astype(float) / 255
    g[..., :3] *= g[..., 3:]
    return g


def caixa(m):
    y, x = np.where(m)
    return x.min(), y.min(), x.max() + 1, y.max() + 1


def poe(t, c):   # grava o desenho c na textura, usando a paleta dela
    m = np.abs(c - pm(t.rgba())).max(2) > 1.5 / 255
    if not m.any():
        return
    ind = t.indices().copy()
    p = pm(t.paleta()[None])[0]
    u, inv = np.unique((c[m] * 255).round().astype(int), axis=0, return_inverse=True)
    peso = np.array([1, 1, 1, 1.5])
    k = np.concatenate([((u[j:j + 4000, None] / 255 - p[None]) ** 2 * peso).sum(2).argmin(1) for j in range(0, len(u), 4000)])
    ind[m] = k[inv.reshape(-1)]
    t.grava(ind, t.paleta())


def troca_icones(dados):   # item -> bytes do .txd; devolve so os itens mudados
    abertos = {}

    def ab(it):
        if it not in abertos:
            abertos[it] = txdps2.texturas(bytearray(dados[it]))
        return abertos[it]

    def original(it):
        return txdps2.texturas(bytearray(dados[it]))

    def copia(it, i, de, j):   # textura inteira (indices e paleta), com o icone alinhado
        a, b = original(it)[i].rgba(), original(de)[j]
        p, q = caixa(a[..., 3] > 100), caixa(b.rgba()[..., 3] > 100)
        ab(it)[i].grava(np.roll(b.indices(), (p[1] - q[1], p[0] - q[0]), (0, 1)), b.paleta())

    for it, i in LADOS:
        o = pm(original(it)[i].rgba())
        c, y, x, n = o.copy(), 43 if i == 26 else 36, (12, 128) if i == 26 else (22, 114), 16 if i == 26 else 20
        c[y:y + n, x[0]:x[0] + 20] = o[y:y + n, x[1]:x[1] + 20]
        c[y:y + n, x[1]:x[1] + 20] = o[y:y + n, x[0]:x[0] + 20]
        poe(ab(it)[i], c)
    cruz, bola = ("game/name_entry", 79), ("game/name_entry", 80)
    copia(*cruz, *bola)
    copia(*bola, *cruz)
    copia("game/password", 18, *bola)
    copia("game/password", 19, *cruz)
    for it, i in (("game/timerank", 15), ("game/cgallery", 5), ("game/skill/cmn", 4)):
        copia(it, i, *bola)
    copia("story/etc/0000", 47, "game/skill/cmn", 22)
    t = ab("cmn/mcard/cmn/1000")[2]
    k = t.indices().copy()
    a = k[144:160, 32:48].copy()
    k[144:160, 32:48] = k[144:160, 48:64]
    k[144:160, 48:64] = a
    t.grava(k, t.paleta())
    t = ab("game/ikusei")[11]
    o = pm(t.rgba())
    c = o.copy()
    c[8:30, 11:33], c[8:30, 101:123] = o[8:30, 101:123], o[8:30, 11:33]
    poe(t, c)
    t = ab("game/stmenu")[9]
    o = pm(t.rgba())
    c = o.copy()
    c[13:35, 16:39], c[13:35, 96:119] = o[13:35, 96:119], o[13:35, 16:39]
    poe(t, c)
    for it in fundos.ITENS:
        fundos.aplica(it, ab(it))
    return {it: bytes(t[0].x) for it, t in abertos.items()}


def refaz(d, novo):   # pacote com os itens novos (nome -> (comprimido, tamanho))
    it = list(fpk.itens(d))
    base = min(o for _, o, _, _ in it)
    h, corpo = bytearray(d[:16 + 48 * len(it)]), bytearray()
    h += bytes(base - len(h))
    for i, (nome, off, c, u) in enumerate(it):
        b, t = novo.get(nome, (d[off:off + c], u))
        struct.pack_into("<3I", h, 16 + 48 * i + 36, base + len(corpo), len(b), t)
        corpo += b + bytes(-len(b) % 16)
    r = bytes(h + corpo)
    return r[:12] + struct.pack("<I", len(r)) + r[16:]


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--iso", required=True)
    ap.add_argument("--saida", default=os.path.join(os.path.dirname(AQUI), "localizacao", "jp.bin"))
    o = ap.parse_args()
    im = disc.Image(o.iso)
    pvd = im.pvd(16)
    dirs, pacotes, dados = {}, {}, {}   # pacotes: caminho -> (conteudo, setor da pasta, posicao da entrada, itens a trocar)
    fila = [(struct.unpack("<I", pvd[158:162])[0], struct.unpack("<I", pvd[166:170])[0], "")]
    querem = {it + "_ps2.txd": it for it in ITENS}
    while fila:
        ini, tam, pasta = fila.pop()
        d = dirs[ini] = bytearray(im.read(ini, (tam + SEC - 1) // SEC))
        p = 0
        while p < tam:
            if d[p] == 0:
                p = (p // SEC + 1) * SEC
                continue
            n = d[p + 33:p + 33 + d[p + 32]].split(b";")[0]
            a, z = struct.unpack_from("<I", d, p + 2)[0], struct.unpack_from("<I", d, p + 10)[0]
            if n not in (b"\0", b"\1"):
                if d[p + 25] & 2:
                    fila.append((a, z, pasta + n.decode() + "/"))
                elif n.upper().endswith(b".FPK") and z < 40000000:
                    conteudo = im.read(a, (z + SEC - 1) // SEC)[:z]
                    meus = []
                    for nome, off, c, u in fpk.itens(conteudo):
                        if nome in querem:
                            dados.setdefault(querem[nome], fpk.ler(conteudo, off, c, u)[:u])
                            meus.append(nome)
                    if meus:
                        pacotes[pasta + n.decode()] = (conteudo, ini, p, meus)
            p += d[p]
    falta = [it for it in ITENS if it not in dados]
    if falta:
        sys.exit("imagens nao encontradas no disco: %s" % falta)
    novos = {it + "_ps2.txd": (comprime(b), len(b)) for it, b in troca_icones(dados).items()}
    for nome, (b, t) in novos.items():
        assert fpk.prs(b, t) is not None and len(fpk.prs(b, t)) == t, nome
    alvo, partes = (im.size + SEC - 1) // SEC, []
    for caminho in sorted(pacotes):
        conteudo, pasta, p, meus = pacotes[caminho]
        r = refaz(conteudo, {n: novos[n] for n in meus if n in novos})
        d = dirs[pasta]
        for f, off, v in (("<I", 2, alvo), (">I", 6, alvo), ("<I", 10, len(r)), (">I", 14, len(r))):
            struct.pack_into(f, d, p + off, v)
        r += bytes(-len(r) % SEC)
        partes.append((alvo, r))
        alvo += len(r) // SEC
    mudadas = {pasta for _, pasta, _, _ in pacotes.values()}
    os.makedirs(os.path.dirname(o.saida), exist_ok=True)
    with open(o.saida + ".part", "wb") as f:
        for s, b in partes + [(k, bytes(dirs[k])) for k in sorted(mudadas)]:
            f.write(struct.pack("<2I", s, len(b) // SEC) + b)
    os.replace(o.saida + ".part", o.saida)
    print("botoes: %d imagens em %d pacotes -> %s" % (len(novos), len(pacotes), o.saida))


if __name__ == "__main__":
    main()
