"""Monta o kit publico (so codigo) e confere que nada do jogo entrou. Uso: python release/empacotar.py"""
import glob, hashlib, io, os, subprocess, sys, zipfile

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
os.chdir(RAIZ)
SAIDA = "dist/MamodoBattlesRecompiled-v0.0.10-kit.zip"
itens = {  # nome no zip: arquivo
    "Mamodo Battles Recompiled.exe": "Mamodo Battles Recompiled.exe",
    "README.md": "README.md", "README.pt-BR.md": "README.pt-BR.md", "LICENÇAS.md": "LICENÇAS.md", "CHANGELOG.md": "CHANGELOG.md", "preparar.ps1": "release/preparar.ps1",
    "LICENSE-GPL-3.0.txt": "tools/ps2-native-recomp/LICENSE", "LICENSE": "LICENSE", "LICENSE-MIT-ps2-native-recomp.txt": "tools/ps2-native-recomp/LICENSE-MIT.txt",
    "localizacao/largo.patches": "localizacao/largo.patches",
}
for padrao in ("launcher/*.cs", "launcher/*.ps1", "launcher/app.manifest", "launcher/icone.ico", "instalador/*", "mods/*.pnach",
               "recursos/*.py", "recursos/bc7.c", "recursos/bc7.dll", "recursos/*.tsv", "docs/images/*.jpg"):
    for f in glob.glob(padrao):
        itens[f.replace("\\", "/")] = f
patch = subprocess.run(["git", "-C", "tools/ps2-native-recomp", "diff", "--binary"], capture_output=True, check=True).stdout
open("release/runtime.patch", "wb").write(patch)

PROIBIDO = (".iso", ".bin", ".elf", ".dds", ".png", ".jpg", ".pss", ".ps2", ".txd", ".pth", ".safetensors", ".state")
os.makedirs("dist", exist_ok=True)
with zipfile.ZipFile(SAIDA, "w", zipfile.ZIP_DEFLATED) as z:
    for nome, f in sorted(itens.items()):
        z.write(f, nome)
    z.writestr("runtime.patch", patch)

ruins = []
with zipfile.ZipFile(SAIDA) as z:
    for i in z.infolist():
        dados = z.read(i)
        if i.filename.lower().endswith(PROIBIDO) and not i.filename.startswith("docs/images/launcher-") and i.filename != "docs/images/banner.jpg" or "slps" in i.filename.lower() or "ps2run" in i.filename.lower():
            ruins.append((i.filename, "tipo proibido"))
        if i.file_size > 1 << 20:
            ruins.append((i.filename, "maior que 1 MB"))
        for marca in (os.environ.get("USERNAME", "\0"),):
            if marca.encode().lower() in dados.lower().replace(b"yarlleyzin/mamodo-battles-recompiled", b"").replace(b"2026 yarlleyzin", b""):   # o endereco do repositorio e publico
                ruins.append((i.filename, "nome de usuario"))
    n = len(z.infolist())
print(SAIDA, n, "arquivos", os.path.getsize(SAIDA), "bytes SHA-256", hashlib.sha256(open(SAIDA, "rb").read()).hexdigest()[:16])
print("problemas:", ruins or "nenhum")
if not ruins:   # o instalador leva o kit conferido dentro dele
    exe = "dist/MamodoBattlesRecompiled-v0.0.10-Setup.exe"
    subprocess.run(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "instalador/compilar.ps1", os.path.abspath(SAIDA), os.path.abspath(exe)], check=True)
    print(exe, os.path.getsize(exe), "bytes SHA-256", hashlib.sha256(open(exe, "rb").read()).hexdigest())
    if os.environ.get("USERNAME", "\0").encode().lower() in open(exe, "rb").read().replace(b"\0", b"").lower():
        ruins.append((exe, "nome de usuario")); print("problemas:", ruins)
sys.exit(1 if ruins else 0)
