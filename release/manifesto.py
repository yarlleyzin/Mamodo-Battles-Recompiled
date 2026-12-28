"""Gera recursos/manifesto.tsv (nome, bytes, sha256, url) com os tamanhos reais. Uso: python release/manifesto.py relatorio-pip.json"""
import json, os, sys, urllib.request, hashlib

def tamanho(u):
    with urllib.request.urlopen(urllib.request.Request(u, method="HEAD", headers={"User-Agent": "Mozilla/5.0"}), timeout=60) as r:
        return int(r.headers["Content-Length"])

linhas = []
for i in json.load(open(sys.argv[1], encoding="utf-8"))["install"]:
    d = i["download_info"]
    u = d["url"].split("#")[0]
    nome = urllib.request.unquote(u.rsplit("/", 1)[1])
    linhas.append(("pacotes/" + nome, tamanho(u), d["archive_info"]["hashes"]["sha256"], u))
baixa = open("remaster/baixa.py", encoding="utf-8").read()
import re
for n in ("4x-PBRify_UpscalerV4.pth", "4x-AnimeSharp.pth", "RealESRGAN_x4plus_anime_6B.pth"):
    h, u = re.search(r"\('%s','([0-9a-f]{64})',\['([^']+)'\]" % re.escape(n), baixa).groups()
    t = tamanho(u)
    assert t == os.path.getsize("remaster/modelos/" + n), n
    linhas.append(("modelos/" + n, t, h, u))
os.makedirs("recursos", exist_ok=True)
with open("recursos/manifesto.tsv", "w", newline="\n") as f:
    f.writelines("%s\t%d\t%s\t%s\n" % l for l in linhas)
print(len(linhas), "arquivos, %.0f MB" % (sum(l[1] for l in linhas) / 1e6))
for l in sorted(linhas, key=lambda x: -x[1])[:5]:
    print(l[0], l[1], l[3].split("/")[2])
