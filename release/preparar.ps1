# Monta o jogo no seu computador, a partir da SUA copia original. Nada do jogo vem no kit.
# Uso: powershell -ExecutionPolicy Bypass -File preparar.ps1 -Iso "D:\meu\jogo.iso"
# Precisa de Git, de internet (so nesta etapa) e de espaco em disco para o compilador.
param([Parameter(Mandatory = $true)][string]$Iso)
$ErrorActionPreference = "Stop"
$raiz = $PSScriptRoot
if ((Split-Path $raiz -Leaf) -eq "release") { $raiz = Split-Path $raiz }   # clone do repositorio
$fonte = "$raiz\tools\ps2-native-recomp"
$base = "8e7b63b"
$sha1 = "4e67651da723fbfd0cd06f8933093f11025a4c12"   # SLPS-25479

if (-not (Test-Path -LiteralPath $Iso)) { throw "Arquivo nao encontrado: $Iso" }
$falta = @{ git = "Git.Git"; clang = "MartinStorsjo.LLVM-MinGW.UCRT"; cmake = "Kitware.CMake"; ninja = "Ninja-build.Ninja"; python = "Python.Python.3.12" }.GetEnumerator() |
    Where-Object { -not (Get-Command $_.Key -ErrorAction SilentlyContinue) } | ForEach-Object { "winget install -e --id $($_.Value)" }
if ($falta) { throw ("Instale as ferramentas abaixo, abra um PowerShell novo e rode de novo:`n" + ($falta -join "`n")) }
# o git.exe pode estar em cmd, bin ou ucrt64\bin: sobe ate achar o bash da mesma instalacao
$d = Split-Path (Get-Command git).Source
$bash = $null
while ($d -and -not $bash) { if (Test-Path "$d\bin\bash.exe") { $bash = "$d\bin\bash.exe" }; $d = Split-Path $d }
if (-not $bash) { throw "Git Bash nao encontrado (instale o Git para Windows)." }
"Conferindo a copia do jogo..."
if ((Get-FileHash -LiteralPath $Iso -Algorithm SHA1).Hash -ne $sha1) { throw "Esta imagem nao e a versao suportada (SLPS-25479, SHA-1 $sha1)." }

# numa instalacao pelo kit, a base acompanha o runtime.patch: um download interrompido recomeca e um patch novo substitui o antigo
$marca = "$fonte\.git\mamodo.sha"; $sha = (Get-FileHash "$PSScriptRoot\runtime.patch").Hash
if ($raiz -eq $PSScriptRoot -and (Test-Path "$fonte\.git") -and -not ((Test-Path $marca) -and (Get-Content $marca) -eq $sha)) {
    $tem = & { $ErrorActionPreference = "Continue"; git -C $fonte cat-file -t "$base" 2>$null }
    if ($tem -eq "commit") {
        git -C $fonte reset -q --hard $base
        if ($LASTEXITCODE) { throw "nao foi possivel atualizar a base" }
        git -C $fonte apply "$PSScriptRoot\runtime.patch"
        if ($LASTEXITCODE) { throw "as mudancas do projeto nao puderam ser aplicadas" }
        Set-Content $marca $sha
    } else { Remove-Item -Recurse -Force $fonte }
}
if (-not (Test-Path "$fonte\.git")) {
    git clone https://github.com/exoteric33/ps2-native-recomp.git $fonte
    if ($LASTEXITCODE) { throw "git clone falhou" }
    git -C $fonte checkout -q $base
    if ($LASTEXITCODE) { throw "versao $base nao encontrada" }
    git -C $fonte apply "$PSScriptRoot\runtime.patch"
    if ($LASTEXITCODE) { throw "as mudancas do projeto nao puderam ser aplicadas" }
    Set-Content $marca $sha
}
New-Item -ItemType Directory -Force "$fonte\games\gash2", "$raiz\builds\v0.0.4", "$raiz\saves" | Out-Null
if (-not (Test-Path "$fonte\games\gash2\disc.iso")) {
    Copy-Item -LiteralPath $Iso "$fonte\games\gash2\disc.iso.parte" -Force   # so vira disc.iso depois de completa
    Move-Item "$fonte\games\gash2\disc.iso.parte" "$fonte\games\gash2\disc.iso"
}
"Recompilando o jogo (demora)..."
$pnach = "botoes_ocidentais", "largura_letras", "tela_larga", "lista_rapida" | ForEach-Object { "--pnach", "../../mods/$_.pnach" }
# o projeto base descompacta com "unzip", que nem todo Git para Windows tem: entra um substituto sobre o tar do Windows
if (-not (Test-Path (Join-Path (Split-Path (Split-Path $bash)) "usr\bin\unzip.exe"))) {
    New-Item -ItemType Directory -Force "$raiz\ferramentas" | Out-Null
    $sh = '#!/bin/sh
d=.; z=
while [ $# -gt 0 ]; do case "$1" in -d) d="$2"; shift ;; -*) ;; *) [ -z "$z" ] && z="$1" ;; esac; shift; done
mkdir -p "$d" && "$(cygpath -u "$SYSTEMROOT")/System32/tar.exe" -xmf "$(cygpath -w "$z")" -C "$(cygpath -w "$d")"
'
    [IO.File]::WriteAllText("$raiz\ferramentas\unzip", $sh.Replace("`r", ""))
    $env:PATH = "$raiz\ferramentas;$env:PATH"
}
Push-Location $fonte
& $bash scripts/port.sh gash2 games/gash2/disc.iso --native-only --no-explore @pnach
Pop-Location
$exe = "$fonte\build\native-gash2\ps2run.exe"
if (-not (Test-Path $exe)) { throw "A compilacao falhou. Veja as mensagens acima." }
$out = "$raiz\builds\v0.0.4"
Copy-Item $exe, "$fonte\games\gash2\patches.txt" $out
Copy-Item (Join-Path (Split-Path $exe) "*.dll") $out
$elf = Get-ChildItem "$fonte\games\gash2" -Recurse -Filter SLPS_254.79 | Select-Object -First 1
if (-not $elf) { throw "Executavel do jogo nao encontrado apos a extracao." }
Copy-Item $elf.FullName $out
"Desenhando os botoes (X confirma, Circulo volta)..."
$deps = "$raiz\ferramentas\py"
if (-not (Test-Path "$deps\numpy")) {
    # mesma versao e SHA-256 do manifesto do remaster
    $n = (Get-Content "$raiz\recursos\manifesto.tsv" | Where-Object { $_ -like "pacotes/numpy-*" }) -split "`t"
    New-Item -ItemType Directory -Force "$raiz\ferramentas" | Out-Null
    [IO.File]::WriteAllText("$raiz\ferramentas\numpy.txt", "numpy @ $($n[3]) --hash=sha256:$($n[2])")
    python -m pip install --disable-pip-version-check --no-deps --require-hashes --target $deps -r "$raiz\ferramentas\numpy.txt"
    if ($LASTEXITCODE) { throw "nao foi possivel baixar o NumPy (precisa do Python 3.12 e de internet)" }
}
$env:PYTHONPATH = $deps
python "$raiz\recursos\botoes.py" --iso "$fonte\games\gash2\disc.iso" --saida "$raiz\localizacao\jp.bin"
if ($LASTEXITCODE) { throw "nao foi possivel desenhar os botoes" }
$env:PYTHONPATH = $null
if (-not (Test-Path "$raiz\recursos\bc7.dll")) { clang -shared -O2 -o "$raiz\recursos\bc7.dll" "$raiz\recursos\bc7.c" }
if (-not (Test-Path "$raiz\Mamodo Battles Recompiled.exe")) { & powershell -NoProfile -ExecutionPolicy Bypass -File "$raiz\launcher\compilar.ps1" }
"Pronto. Abra 'Mamodo Battles Recompiled.exe' (sem pacote de traducao o jogo roda em japones)."
