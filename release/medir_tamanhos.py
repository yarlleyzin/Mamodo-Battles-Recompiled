"""Mede o que ocupa o projeto e acha duplicados por SHA-256. Uso: python release/medir_tamanhos.py [--ligar]
--ligar: arquivos identicos DENTRO dos pacotes de texturas viram um so no disco (hard link NTFS; o conteudo nao muda)."""
import collections, ctypes, hashlib, json, os, pickle, sys
from concurrent.futures import ThreadPoolExecutor

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
os.chdir(RAIZ)
k32 = ctypes.windll.kernel32
k32.GetCompressedFileSizeW.restype = ctypes.c_uint32


def no_disco(p):
    alto = ctypes.c_uint32(0)
    baixo = k32.GetCompressedFileSizeW("\\\\?\\" + os.path.abspath(p), ctypes.byref(alto))
    return (alto.value << 32) + baixo


def sha(p):
    h = hashlib.sha256()
    with open(p, "rb") as f:
        while b := f.read(1 << 20):
            h.update(b)
    return h.hexdigest()


arq, vistos = [], set()
for d, _, fs in os.walk("."):
    for f in fs:
        p = os.path.join(d, f)[2:].replace("\\", "/")
        s = os.stat(p)
        ident = (s.st_dev, s.st_ino)
        arq.append((p, s.st_size, 0 if ident in vistos else no_disco(p), ident))
        vistos.add(ident)


def grupo(p):
    for pre in ("remaster/pacote", "remaster/venv", "remaster/up", "remaster/orig", "remaster/txt", "remaster/modelos", "remaster", "tools/ps2-native-recomp/build",
                "tools/ps2-native-recomp/games", "tools/ps2-native-recomp/tools/portable", "tools", "analise/runs", "analise", "localizacao/cache", "localizacao", "builds", "backup", "saves", "dist"):
        if p.startswith(pre):
            return pre
    return "raiz"


T = collections.defaultdict(int)
for p, _, d, _ in arq:
    T[grupo(p)] += d

# duplicados: mesmo tamanho (>= 64 KiB) e mesmo SHA-256, contando cada arquivo fisico uma vez
por_tam = collections.defaultdict(dict)
for p, t, _, ident in arq:
    if t >= 1 << 16:
        por_tam[t].setdefault(ident, p)
cand = [p for g in por_tam.values() if len(g) > 1 for p in g.values()]
with ThreadPoolExecutor(8) as ex:
    H = dict(zip(cand, ex.map(sha, cand)))
dup = collections.defaultdict(list)
for p, h in H.items():
    dup[h].append(p)
dup = [v for v in dup.values() if len(v) > 1]
onde = collections.defaultdict(int)
for v in dup:
    for p in v[1:]:
        onde[grupo(p)] += no_disco(p)

economia = ligados = 0
if "--ligar" in sys.argv:
    for v in dup:
        iguais = [p for p in sorted(v) if p.startswith("remaster/pacote/")]
        for p in iguais[1:]:
            antes = no_disco(p)
            os.link(iguais[0], p + ".lnk")
            os.replace(p + ".lnk", p)
            economia += antes
            ligados += 1

# pacote so das texturas originais (o que um computador novo consegue gerar)
orig = {}
if os.path.exists("remaster/inventario.pkl"):
    inv = pickle.load(open("remaster/inventario.pkl", "rb"))
    nomes = {n for n, e in inv.items() if "orig" in e["idi"]}
    imgs = {inv[n]["img"] for n in nomes}
    hd = [(p, t, d) for p, t, d, _ in arq if p.startswith("remaster/pacote/hd/") and os.path.basename(p)[:-4] in nomes]
    tmp = sum(t for p, t, _, _ in arq if p.startswith(("remaster/up/", "remaster/orig/")) and os.path.basename(p)[:-4] in imgs)
    orig = dict(nomes=len(nomes), imagens=len(imgs), arquivos=len(hd), bytes=sum(t for _, t, _ in hd), no_disco=sum(d for *_, d in hd), temporarios=tmp)

R = dict(total_no_disco=sum(T.values()), total_logico=sum(t for _, t, _, _ in arq), grupos=dict(sorted(T.items(), key=lambda x: -x[1])),
         duplicados_no_disco=dict(onde), ligados=ligados, economizado=economia, pacote_original=orig)
json.dump(R, open("analise/tamanhos.json", "w"), indent=1)
G = 1 << 30
print("disco %.1f GB (logico %.1f)" % (R["total_no_disco"] / G, R["total_logico"] / G))
print(" | ".join("%s %.2f" % (k, v / G) for k, v in R["grupos"].items()))
print("duplicados MB:", {k: round(v / 1e6) for k, v in onde.items()})
print("ligados", ligados, "economizado MB", round(economia / 1e6))
print("pacote original:", orig)
