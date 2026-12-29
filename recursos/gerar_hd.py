"""Gera o pacote de texturas em alta NO SEU COMPUTADOR, a partir da SUA copia (texturas originais; sem traducoes).
Retomavel: o que ja existe nao e refeito.  Uso: python gerar_hd.py [--iso jogo.iso] [--saida pasta] [--limite N]
Precisa de: recursos/modelos (baixados pelo launcher), GPU NVIDIA e as dependencias do manifesto."""
import argparse, collections, ctypes, hashlib, json, os, pickle, struct, subprocess, sys
from concurrent.futures import ProcessPoolExecutor

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.dirname(AQUI)
sys.path[:0] = [AQUI]
import numpy as np
from PIL import Image
import xxhash, fpk, disc, txdps2

ORD8, ORD4 = np.argsort(txdps2.C8.reshape(-1)), np.argsort(txdps2.C4.reshape(-1))


def progresso(etapa, feito, total):
    print("@@ %s %d %d" % (etapa, feito, total), flush=True)


def nome(ind, clut, bpp):   # o nome que o renderizador da a textura: XXH3 dos blocos do GS + XXH3 da paleta
    h, w = ind.shape
    bw, bh = (16, 16) if bpp == 8 else (32, 16)
    ind = ind.astype(np.uint8)
    if w < bw or h < bh:
        d = ind.tobytes()
    else:
        b = ind.reshape(h // bh, bh, w // bw, bw).transpose(0, 2, 1, 3).reshape(-1, bw * bh)[:, ORD8 if bpp == 8 else ORD4]
        d = (b if bpp == 8 else b[:, ::2] | b[:, 1::2] << 4).tobytes()
    lg = lambda v: v.bit_length() - 1
    return "%x-%x-%08x" % (xxhash.xxh3_64_intdigest(d), xxhash.xxh3_64_intdigest(clut), (0x13 if bpp == 8 else 0x14) | lg(w) << 6 | lg(h) << 10)


def paleta(t):
    n = 16 if t.bpp == 4 else 256
    c = np.frombuffer(bytes(t.x[t.pal:t.pal + n * 4]), np.uint8).reshape(n, 4)
    return c[txdps2._p] if n == 256 else c


def arquivos(iso):
    im = disc.Image(iso)
    pvd = im.pvd(16)
    fila, L = [(struct.unpack("<I", pvd[158:162])[0], struct.unpack("<I", pvd[166:170])[0], "")], []
    while fila:
        ini, tam, pasta = fila.pop()
        d, p = im.read(ini, (tam + 2047) // 2048 * 2048), 0
        while p < tam:
            if d[p] == 0:
                p = (p // 2048 + 1) * 2048
                continue
            n = d[p + 33:p + 33 + d[p + 32]].split(b";")[0]
            a, z = struct.unpack_from("<I", d, p + 2)[0], struct.unpack_from("<I", d, p + 10)[0]
            if n not in (b"\0", b"\1"):
                if d[p + 25] & 2:
                    fila.append((a, z, pasta + n.decode() + "/"))
                elif n.upper().endswith(b".FPK") and z < 40000000:
                    L.append((a, z))
            p += d[p]
    return L


_iso = None


VERSAO = 8
N0 = 3072 * 3072   # bytes do nivel 3072 de uma carta em BC7


def separa(d, hd, ultimate):   # carta em 3072 -> niveis de 1536 em diante no HD; so o nivel 3072 no Ultimate. Nada e recodificado
    def escreve(destino, h, dados):
        os.makedirs(os.path.dirname(destino), exist_ok=True)
        open(destino + ".tmp", "wb").write(bytes(h) + dados)
        os.replace(destino + ".tmp", destino)
    if ultimate:
        h = bytearray(d[:148])
        struct.pack_into("<I", h, 28, 1)
        escreve(ultimate, h, d[148:148 + N0])
    if hd:
        h = bytearray(d[:148])
        struct.pack_into("<II", h, 12, 1536, 1536)
        struct.pack_into("<I", h, 20, 1536 * 1536)
        struct.pack_into("<I", h, 28, struct.unpack_from("<I", d, 28)[0] - 1)
        escreve(hd, h, d[148 + N0:])


def um(a):   # um pacote do disco -> texturas (grava a imagem original uma vez)
    global _iso
    iso, ini, tam = a
    _iso = _iso or disc.Image(iso)
    r, dados = [], _iso.read(ini, tam)
    try:
        itens = list(fpk.itens(dados))
    except Exception:   # o arquivo nao e um pacote
        return r
    for m, o, c, u in itens:
        if not m.endswith(".txd"):
            continue
        for k, t in enumerate(txdps2.texturas(bytearray(fpk.ler(dados, o, c, u)[:u]))):
            carta = m.startswith("game/card")
            ind = np.frombuffer(bytes(t.x[t.pix:t.pix + t.np]), np.uint8)[txdps2.mapa(t.w, t.h, 8)].astype(int) if carta else t.indices()
            cl = paleta(t)
            px = cl[ind]
            h = hashlib.sha256(px.tobytes() + struct.pack("<2H", t.w, t.h)).hexdigest()[:20]
            png = os.path.join(AQUI, "orig", h + ".png")
            if not os.path.exists(png):
                Image.fromarray(px).save(png + ".%d" % os.getpid(), "PNG", compress_level=1)
                try:
                    os.replace(png + ".%d" % os.getpid(), png)
                except PermissionError:   # outro processo gravou a mesma imagem neste instante
                    if not os.path.exists(png):
                        raise
                    os.remove(png + ".%d" % os.getpid())
            r.append((nome(ind, cl.tobytes(), t.bpp), h, m, k, t.nome))
    return r


def le(pasta, h):
    return np.array(Image.open(os.path.join(AQUI, pasta, h + ".png")).convert("RGBA"))


def miniatura(h, carta):   # o conteudo vem da carta em alta, a moldura da miniatura ampliada
    v = le("up", h)
    r = np.array(Image.fromarray(le("up", carta)[90:2634, 90:1836, :3]).resize((240, 348), 1)).astype(np.float32)
    orig = le("orig", h)
    pequena = orig[20:107, 2:62, :3].astype(float)
    f = lambda q: np.array([q[i:i + 8, j:j + 8].mean((0, 1)) for i in range(0, 80, 8) for j in range(0, 56, 8)]).ravel()
    if np.corrcoef(f(r.reshape(87, 4, 60, 4, 3).mean((1, 3))), f(pequena))[0, 1] < .7:   # nao e a mesma arte
        return v
    b = v[80:428, 8:248]
    b[..., :3] = np.where(b[..., 3:] >= 120, r + .5, b[..., :3]).clip(0, 255)
    return v


def grava(a):   # uma textura em alta -> DDS BC7 com mipmaps
    n, h, pasta, carta, destino, mini, extra = a
    v = miniatura(h, mini) if mini else le("up", h)
    if carta:   # a carta ocupa 1920x2688 de uma textura de 3072x3072
        t = np.zeros((3072, 3072, 4), np.uint8)
        t[:2688, :1920] = v
        v = t
    v = np.ascontiguousarray(v)
    alto, largo = v.shape[:2]
    os.makedirs(os.path.dirname(destino), exist_ok=True)
    dll = ctypes.CDLL(os.path.join(AQUI, "bc7.dll"))
    dll.dds.argtypes = [ctypes.c_void_p] + [ctypes.c_int] * 3 + [ctypes.c_wchar_p]
    dll.dds(v.ctypes.data, largo, alto, max(1, min(largo, alto).bit_length() - 2), destino + ".tmp")
    if carta:
        d = open(destino + ".tmp", "rb").read()
        os.remove(destino + ".tmp")
        separa(d, None if os.path.exists(destino) else destino, extra)
        return
    os.replace(destino + ".tmp", destino)


def atualiza(d):   # so remarca pacotes gerados por aqui; um pacote feito a parte continua com a marca dele
    return "gerado localmente" in open(os.path.join(d, "instalado.json")).read()


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--iso", default=os.path.join(RAIZ, "tools", "ps2-native-recomp", "games", "gash2", "disc.iso"))
    ap.add_argument("--saida", default=os.path.join(RAIZ, "remaster", "pacote", "hd"))
    ap.add_argument("--limite", type=int, default=int(os.environ.get("MAMODO_LIMITE", 0)), help="so as N primeiras imagens (teste)")
    ap.add_argument("--pacote", choices=("hd", "ultimate"), default="hd")
    o = ap.parse_args()
    alta = os.path.join(os.path.dirname(os.path.abspath(o.saida)), "ultimate")
    extra = lambda n: os.path.join(alta, "cartas", n + ".dds") if o.pacote == "ultimate" else None
    pronto = os.path.exists(os.path.join(o.saida, "instalado.json"))
    velhas = os.path.join(o.saida, "cartas")   # pacotes ate a v0.0.7: cartas inteiras em 3072 -> separa sem gerar de novo
    for f in os.listdir(velhas) if os.path.isdir(velhas) else ():
        c = os.path.join(velhas, f)
        if f.endswith(".dds") and os.path.getsize(c) > N0:
            separa(open(c, "rb").read(), c, extra(f[:-4]))
    for d in ("orig", "up"):
        os.makedirs(os.path.join(AQUI, d), exist_ok=True)

    J = [(o.iso, a, z) for a, z in arquivos(o.iso)]
    T = []
    with ProcessPoolExecutor(4) as ex:
        for i, r in enumerate(ex.map(um, J, chunksize=4)):
            T += r
            if i % 20 == 0 or i + 1 == len(J):
                progresso("extrair", i + 1, len(J))
    inv = {}
    for n, h, m, k, t in T:
        inv.setdefault(n, {"img": h, "onde": set()})["onde"].add((m, k, t))
    imagens = {}
    for e in inv.values():
        imagens.setdefault(e["img"], set()).update(e["onde"])

    from classes import classe
    so_cartas = o.pacote == "ultimate" and pronto   # com o HD pronto, o Ultimate so precisa das cartas
    ecarta = lambda e: any(m.startswith("game/card") for m, _, _ in e["onde"])

    def destino_de(n, e):
        m = min(x[0] for x in e["onde"])
        pasta = "cartas" if ecarta(e) else m.split("/")[0] + "_" + m.split("/")[1].replace("_ps2.txd", "")
        return pasta, os.path.join(o.saida, pasta, n + ".dds")
    # instalacao incremental: so entra na placa de video o que ainda nao esta no pacote
    faltam = {n: e for n, e in inv.items() if (extra(n) and ecarta(e) and not os.path.exists(extra(n))) or not (so_cartas or os.path.exists(destino_de(n, e)[1]))}
    precisa = {e["img"] for e in faltam.values()}
    minis = {t[:4].lower() for e in faltam.values() for m, _, t in e["onde"] if "s_samnail" in m}
    precisa |= {e["img"] for e in inv.values() for m, _, t in e["onde"] if m.startswith("game/card") and t[:4].lower() in minis}
    imagens = {h: v for h, v in imagens.items() if h in precisa}
    escolhidas = sorted(imagens)[: o.limite or None]
    if o.limite:   # no teste, leva junto as cartas das miniaturas escolhidas
        porcarta = {t[:4].lower(): e["img"] for e in inv.values() for m, _, t in e["onde"] if m.startswith("game/card")}
        escolhidas = sorted(set(escolhidas) | {porcarta[t[:4].lower()] for h in escolhidas for m, _, t in imagens[h] if "s_samnail" in m and t[:4].lower() in porcarta})
    lista = [(h, "orig/%s.png" % h, classe(imagens[h], np.array(Image.open(os.path.join(AQUI, "orig", h + ".png"))))) for h in escolhidas]
    pickle.dump(lista, open(os.path.join(AQUI, "lista.pkl"), "wb"))

    falta = sum(not os.path.exists(os.path.join(AQUI, "up", h + ".png")) for h in escolhidas)
    progresso("ampliar", len(lista) - falta, len(lista))
    if falta:
        p = subprocess.Popen([sys.executable, os.path.join(AQUI, "lote.py"), os.path.join(AQUI, "lista.pkl")], stdout=subprocess.PIPE, text=True)
        for linha in p.stdout:
            print(linha, end="", flush=True)
            c = linha.split()
            if c and c[0].isdigit():
                progresso("ampliar", len(lista) - falta + int(c[0]), len(lista))
        if p.wait():
            raise SystemExit("a ampliacao falhou (codigo %d)" % p.returncode)

    cartas = {t[:4].lower(): e["img"] for e in inv.values() for m, _, t in e["onde"] if m.startswith("game/card")}
    feitas, G = set(escolhidas), []
    for n, e in inv.items():
        if e["img"] not in feitas:
            continue
        carta = ecarta(e)
        pasta, destino = destino_de(n, e)
        if not os.path.exists(destino) or carta and extra(n) and not os.path.exists(extra(n)):
            mini = next((cartas.get(t[:4].lower()) for mm, _, t in e["onde"] if "s_samnail" in mm), None)
            if mini and not os.path.exists(os.path.join(AQUI, "up", mini + ".png")):
                mini = None
            G.append((n, e["img"], pasta, carta, destino, mini, extra(n) if carta else None))
    total = sum(e["img"] in feitas for e in inv.values())
    with ProcessPoolExecutor(2) as ex:
        for i, _ in enumerate(ex.map(grava, G, chunksize=4)):
            if i % 25 == 0 or i + 1 == len(G):
                progresso("gravar", total - len(G) + i + 1, total)

    progresso("compactar", 0, 1)
    for d in {o.saida} | ({alta} if o.pacote == "ultimate" else set()):
        os.makedirs(d, exist_ok=True)
        subprocess.run(["compact", "/c", "/s", "/exe:lzx", "/i", "/q"], cwd=d, stdout=subprocess.DEVNULL, check=False)
    if not o.limite or os.environ.get("MAMODO_TESTE"):
        for d in ([] if so_cartas and not atualiza(o.saida) else [o.saida]) + ([alta] if o.pacote == "ultimate" else []):
            json.dump({"nomes": len(inv), "origem": "gerado localmente", "versao": VERSAO}, open(os.path.join(d, "instalado.json"), "w"))
    progresso("pronto", total, total)


if __name__ == "__main__":
    main()
