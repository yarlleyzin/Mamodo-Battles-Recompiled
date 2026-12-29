<p align="center"><img src="docs/images/banner.jpg" alt="Mamodo Battles Recompiled" width="100%"></p>

<p align="center">
  <a href="https://github.com/yarlleyzin/Mamodo-Battles-Recompiled/releases"><img src="https://img.shields.io/badge/vers%C3%A3o-0.0.10_pr%C3%A9--lan%C3%A7amento-ffd628?style=for-the-badge&labelColor=150c2e" alt="Versão 0.0.10 pré-lançamento"></a>
  <a href="https://github.com/yarlleyzin/Mamodo-Battles-Recompiled/releases"><img src="https://img.shields.io/github/downloads/yarlleyzin/Mamodo-Battles-Recompiled/total?style=for-the-badge&labelColor=150c2e&color=3fbf7f&label=downloads" alt="Total de downloads"></a>
  <img src="https://img.shields.io/badge/plataforma-Windows_x64-4a7dff?style=for-the-badge&labelColor=150c2e" alt="Plataforma: Windows x64">
  <a href="LICEN%C3%87AS.md"><img src="https://img.shields.io/badge/licen%C3%A7a-MIT_%2B_GPL--3.0-e8233f?style=for-the-badge&labelColor=150c2e" alt="Licenças"></a>
</p>

<p align="center"><a href="README.md">English</a> · <b>Português (Brasil)</b> · <a href="https://github.com/yarlleyzin/Mamodo-Battles-Recompiled/releases">Releases</a> · <a href="CHANGELOG.md">Mudanças</a></p>

Uma versão para Windows, não oficial e feita por fãs, do jogo de luta de PlayStation 2 *Konjiki no Gash Bell!! Yuujou Tag Battle 2*. O código do jogo é traduzido antes de jogar para um programa nativo do Windows, no seu próprio computador, a partir da **sua cópia original**.

> [!IMPORTANT]
> **Este projeto não contém arquivos do jogo.** Nem imagem do disco, BIOS, executável do jogo, texturas, músicas ou traduções. Sem a sua cópia da versão suportada, não há o que jogar.

## O que é uma recompilação estática?

Um programa de PS2 é escrito para um processador que o seu PC não tem. Um emulador traduz enquanto você joga. A recompilação estática traduz **uma vez só, antes**, e gera um programa comum do Windows.

Este projeto é **híbrido**, e é justo dizer: o código do processador principal é recompilado, mas os chips de vídeo, som e entrada/saída ainda são emulados (a parte de vídeo é o renderizador do PCSX2).

## Funcionalidades

| | |
|---|---|
| **Launcher** | português, inglês e japonês; teclado, mouse ou controle |
| **Widescreen** | 16:9 nas lutas e nos menus, ou o 4:3 original |
| **Resolução** | imagem interna de 1280×896 até 3840×2688 |
| **Remaster opcional** | texturas em alta geradas no seu PC, da sua cópia |
| **Botões** | × / A confirma e ○ / B volta, e as telas mostram assim |
| **Dois jogadores** | luta local com dois controles |
| **Leve** | o instalador tem cerca de 0,8 MB; tudo que pesa é opcional |

<p align="center">
  <img src="docs/images/launcher-home.jpg" alt="Tela inicial do launcher" width="49%">
  <img src="docs/images/launcher-settings.jpg" alt="Configurações do launcher" width="49%">
</p>

## Requisitos

| | |
|---|---|
| **Jogo** | sua cópia original **SLPS-25479** (Japão, NTSC-J), como imagem de disco |
| **SHA-1 da imagem** | `4e67651da723fbfd0cd06f8933093f11025a4c12` |
| **Sistema** | Windows 11 64 bits (o único testado) |
| **Vídeo** | placa com DirectX 12 |
| **Só para o remaster** | placa NVIDIA. A geração foi testada numa RTX 4050 Laptop de 6 GB, com 16 GB de RAM |

Outras regiões, inclusive o *Zatch Bell! Mamodo Battles* ocidental, são programas diferentes e não funcionam.

## Guia rápido

1. Baixe o **[instalador](https://github.com/yarlleyzin/Mamodo-Battles-Recompiled/releases/download/v0.0.10/MamodoBattlesRecompiled-v0.0.10-Setup.exe)** (0,8 MB).
2. Escolha a imagem de disco da sua cópia do jogo e a pasta de instalação.
3. Se faltarem ferramentas (Git, Python, CMake, Ninja, LLVM-MinGW), marque a opção que deixa ele baixá-las pelo winget. O Windows pode pedir permissão.
4. Aperte **Instalar**. No fim, abra o jogo pelo atalho e aperte **JOGAR**.

O instalador não tem arquivos do jogo. Ele confere a sua cópia, baixa a base de código aberto e monta o jogo no seu PC. Se parar no meio, rode de novo: o que já foi feito é aproveitado. Para remover, use Configurações do Windows → Aplicativos; os saves ficam.

> [!NOTE]
> O instalador **não tem assinatura digital**, então o Windows pode avisar que o fornecedor é desconhecido. Baixe só por esta página. O SHA-256 está nas notas da release, e o código está em [`instalador/`](instalador).

<details>
<summary>Instalação manual, sem o instalador</summary>

1. Baixe o kit em [Releases](https://github.com/yarlleyzin/Mamodo-Battles-Recompiled/releases) e extraia numa pasta só dele.
2. Instale as ferramentas de compilação, uma única vez. Abra o PowerShell e rode:

   ```powershell
   winget install -e --id Git.Git
   winget install -e --id Python.Python.3.12
   winget install -e --id Kitware.CMake
   winget install -e --id Ninja-build.Ninja
   winget install -e --id MartinStorsjo.LLVM-MinGW.UCRT
   ```

3. Abra uma janela **nova** do PowerShell na pasta do kit e indique a sua cópia:

   ```powershell
   powershell -ExecutionPolicy Bypass -File preparar.ps1 -Iso "D:\caminho\do\jogo.iso"
   ```

   O script confere a cópia, baixa a base de código aberto e monta o jogo. No PC de teste levou 4 minutos.
4. Abra **`Mamodo Battles Recompiled.exe`** e aperte **JOGAR**.

</details>

Os saves ficam na pasta `saves`. Remover ou atualizar pacotes de textura nunca mexe nela.

## Perfis gráficos

A qualidade das texturas e a resolução interna são **ajustes separados**. Dá, por exemplo, para jogar em 4K com as texturas originais do PS2 sem baixar nada.

| Perfil | Texturas | Cartas | Imagem interna padrão |
|---|---|---|---|
| **Original** | PS2 | PS2 | 1920×1344 |
| **Remastered HD** | alta resolução | 1536×1536 | 1920×1344 |
| **Ultimate 4K** | alta resolução | 3072×3072 | 3840×2688 |

Ao escolher um perfil remasterizado, o launcher mostra o download, o espaço necessário e o espaço livre. **Nada é baixado até você apertar "Baixar e preparar"**, e dá para pausar, retomar, atualizar ou remover um pacote.

<p align="center"><img src="docs/images/launcher-remaster.jpg" alt="Janela do remaster no launcher" width="70%"></p>

O download traz só ferramentas de código aberto e modelos de IA, nunca texturas do jogo. As imagens remasterizadas são feitas no seu PC e ficam nele.

### Tamanhos reais

Medidos, na unidade que o Windows mostra.

| | Download | Em disco |
|---|---|---|
| Instalador | 0,8 MB | |
| Instalação básica (Original) | ferramentas de compilação e base de código aberto | cerca de 1,7 GB, com 1,2 GB da sua imagem de disco |
| Remastered HD | 2,7 GB de ferramentas e modelos | 1,0 GB |
| Ultimate 4K, somado ao Remastered HD | nada a mais, se as ferramentas ainda estiverem guardadas | + 0,9 GB |

A preparação usa temporariamente cerca de 14 GB para o Remastered HD, ou 17 GB para os dois. O launcher pode apagar isso depois. O Ultimate guarda só a camada extra das cartas e lê o resto do pacote HD, então nada é gravado em dobro.

## Configurações

| Ajuste | Opções |
|---|---|
| Gráficos | Original, Remastered HD, Ultimate 4K |
| Resolução interna | Automática, 1280×896, 1920×1344, 2560×1792, 3840×2688 |
| Tela | Tela cheia, Janela |
| Proporção | 16:9, 4:3 |
| VSync | Padrão, Ligado, Desligado |

**Idiomas.** O launcher fala português do Brasil, inglês e japonês. O jogo roda **em japonês**: as traduções derivam do roteiro original e não são distribuídas aqui.

**Controles.** Controles suportados pelo SDL2 são reconhecidos sozinhos, e o segundo vira o jogador 2. No jogo, <kbd>F1</kbd> mostra e muda os comandos. Os desenhos dos botões do DualSense e do Xbox não vêm no kit público.

## Desempenho

Medido na v0.0.8, no treino, por cerca de 30 segundos, em tela cheia a 1920×1080, 16:9, numa RTX 4050 Laptop. Uma medição por perfil:

| Perfil | Média | 1% mais lento | Quadro mais lento | Uso da placa de vídeo |
|---|---|---|---|---|
| Original | 60,0 FPS | 59,6 | 17,0 ms | 31% |
| Remastered HD | 60,0 FPS | 59,7 | 16,9 ms | 30% |
| Ultimate 4K | 59,8 FPS | 59,3 | 16,9 ms | 31% |

60 FPS é a velocidade do próprio jogo. Em versões anteriores, 2 de 10 medições tiveram quadros lentos isolados. Outros modos de jogo e outros computadores não foram medidos.

## Perguntas frequentes

**Você me manda o jogo?** Não. Por favor, não peça nem compartilhe arquivos do jogo aqui.

**É um emulador?** Em parte. Veja [O que é uma recompilação estática?](#o-que-é-uma-recompilação-estática)

**Preciso do remaster?** Não. O perfil Original é completo e funciona sozinho.

**Por que eu preciso montar o jogo?** O programa pronto contém o código do jogo e não pode ser distribuído. O seu PC monta a partir da sua cópia.

**O remaster funciona em placas AMD ou Intel?** Gerar as texturas exige uma NVIDIA. O perfil Original não exige, mas só foi testado em NVIDIA.

**O launcher diz que a minha cópia não é suportada.** Compare o SHA-1 da sua imagem com o que está em [Requisitos](#requisitos).

## Problemas conhecidos

- Os filmes do jogo continuam na resolução original.
- A primeira execução pode engasgar enquanto a placa de vídeo se prepara.
- Nos perfis remasterizados do kit, as poucas imagens com botões trocados ficam na resolução original.
- Ainda não verificados: controles físicos, som conferido de ouvido, modo história completo e instalação num PC que nunca teve o projeto.

## Rumo à 1.0

- [ ] Teste de instalação num PC limpo
- [ ] Remaster completo gerado do zero e cronometrado
- [ ] Controles físicos, som e história completa testados por pessoas
- [ ] Desempenho medido em todos os modos
- [x] Licença escolhida para o código próprio

## Créditos

- [ps2-native-recomp](https://github.com/exoteric33/ps2-native-recomp): o recompilador e o runtime que são a base deste projeto
- [PCSX2](https://pcsx2.net): renderizador de vídeo
- [SDL](https://www.libsdl.org): janela, som e controles
- [PyTorch](https://pytorch.org) e [spandrel](https://github.com/chaiNNer-org/spandrel): execução dos modelos de IA
- [Real-ESRGAN](https://github.com/xinntao/Real-ESRGAN), PBRify Upscaler V4 e AnimeSharp: modelos de ampliação

O logo, o banner e a arte do launcher são originais deste projeto.

## Licenças e aviso legal

Cada componente mantém a própria licença, listada em [LICENÇAS.md](LICEN%C3%87AS.md). A base e o renderizador são GPL-3.0. O modelo AnimeSharp é só para uso não comercial (CC BY-NC-SA 4.0). O código próprio do projeto (launcher, scripts e gerador de texturas) usa a [licença MIT](LICENSE). A MIT não vale para `release/runtime.patch` e `recursos/disc.py`, que vêm da base GPL-3.0, para o logo e as imagens, nem para nada do jogo.

*Konjiki no Gash Bell!!*, *Zatch Bell!*, seus personagens, nomes, músicas e imagens pertencem aos respectivos donos. Este é um projeto de fãs, sem fins comerciais, sem vínculo com eles nem com a Sony, e sem aprovação deles. "PlayStation" é marca da Sony Interactive Entertainment.
