# Mamodo Battles Recompiled v0.0.6

Port não oficial feito por fãs de *Konjiki no Gash Bell!! Yuujou Tag Battle 2* (PS2, SLPS-25479). Sem vínculo com os donos da obra. **Nada do jogo vem neste projeto**: você precisa da sua cópia original.

## Instalação básica
1. Instale o [Git para Windows](https://git-scm.com) e rode, dentro desta pasta:

```powershell
powershell -ExecutionPolicy Bypass -File preparar.ps1 -Iso "D:\caminho\do\jogo.iso"
```

Se faltar alguma ferramenta, o script mostra o comando `winget` para instalar.

2. Abra `Mamodo Battles Recompiled.exe`. Ele só abre o jogo com a cópia original suportada.

Isto monta o jogo **em japonês com as texturas originais**. Traduções não são distribuídas. O preparo também gera, da sua cópia, os desenhos com × para confirmar e ○ para voltar (baixa o NumPy, 12 MB, do PyPI).

## Remaster opcional (Remastered HD e Ultimate 4K)
Escolha um dos dois no launcher. Uma janela mostra o download, o espaço e o tempo, e só baixa se você mandar. As texturas são geradas no seu computador, da sua cópia. Exige placa NVIDIA e Python 3.12. HD e 4K usam o mesmo pacote.

4K com texturas originais não precisa de download: Gráficos = Original e Resolução = 3840×2688.

## Controles no launcher
Setas, Enter e Esc; mouse; ou controle (× / A confirma, ○ / B volta).
