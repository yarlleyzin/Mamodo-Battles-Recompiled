# Auditoria v0.0.8: Ultimate Release (29/12/2026)

## Publicação
| Item | Valor |
|---|---|
| Repositório | https://github.com/yarlleyzin/Mamodo-Battles-Recompiled (privado na v0.0.8; aberto ao público em 29/12/2026, por decisão do autor) |
| Release | https://github.com/yarlleyzin/Mamodo-Battles-Recompiled/releases/tag/v0.0.8 (pré-lançamento) |
| Commit e tag | o commit apontado pela tag `v0.0.8` |
| Lançamento público | **não pronto** (veja Pendências) |

O kit é montado dos mesmos arquivos do `main`. A divergência da v0.0.7 acaba nesta versão.

## Qualidade das texturas
A otimização anterior tinha descartado as cartas em 3072×3072, e não havia backup. Foram refeitas **somente as cartas** (337 originais e 2.571 trechos das versões traduzidas), a partir da ISO. As demais texturas não foram tocadas.

- **Prova de que voltaram iguais:** cada carta refeita foi comparada com a anterior nos níveis de 1536 para baixo, que tinham sido guardados. Das 1.011, 646 são idênticas byte a byte. Nas outras, a maior diferença é de 0,07% dos bytes. O nível de 3072 em si não tinha com o que comparar.
- **No jogo:** a mesma carta foi aberta na galeria, em 4K, nos dois perfis. O Ultimate tem linhas mais nítidas.

| Perfil | Texturas | Cartas | Imagem interna padrão |
|---|---|---|---|
| Original | PS2 | PS2 | 1920×1344 |
| Remastered HD | alta | 1536×1536 | 1920×1344 |
| Ultimate 4K | alta | 3072×3072 | 3840×2688 |

Resolução interna e qualidade das texturas são ajustes separados.

## Tamanhos (na unidade que o Windows mostra)
| Item | Tamanho |
|---|---|
| Kit | 0,65 MB, 37 arquivos |
| Instalação básica (Original) | 1,7 GB, com 1,2 GB da ISO; fora as ferramentas de compilação |
| Download opcional (ferramentas e modelos) | 2,7 GB; o Ultimate não baixa de novo se o cache existir |
| Remastered HD, em disco | 1,0 GB |
| Ultimate 4K, somado ao HD | + 0,9 GB |
| Espaço durante a preparação | cerca de 14 GB (HD) ou 17 GB (os dois) |

Os tamanhos dos pacotes valem para as texturas originais japonesas e foram medidos no pacote desta máquina. O pacote local, com três idiomas, ocupa 1,9 GB (HD) + 2,6 GB (Ultimate).

## Economia sem perda
- **Entre perfis:** o Ultimate guarda só o nível de 3072 das cartas, e o jogo lê os menores do HD. Dois pacotes completos ocupariam cerca de 6,3 GB; assim são 4,4 GB (**30% a menos**).
- **Entre idiomas:** as texturas são nomeadas pelo conteúdo, então uma imagem igual existe uma vez só.
- **Instalação incremental:** o gerador processa só o que falta.

| Compressão | Cartas | Demais | Leitura (cartas / demais) |
|---|---|---|---|
| NTFS LZX | 31,2% | 33,2% | 281 / 546 MB/s |
| Zstandard 19 | 29,7% | 29,9% | 87 / 191 MB/s |
| LZMA2 9 | 27,4% | 27,5% | 26 / 34 MB/s |

Amostra de 416 arquivos (percentual do tamanho original). **Escolhido: LZX**. Ocupa um pouco mais, mas o Windows descompacta sozinho e a leitura é rápida. Nenhuma textura foi recodificada.

## Launcher
Cada perfil tem seu pacote, com nome, descrição, download, espaço necessário, espaço livre, tempo, progresso, velocidade e tempo restante. Botões: Baixar e preparar, Pausar, Retomar, Cancelar, Atualizar, Remover e Limpar temporários. O visual não mudou.

O pacote local com traduções não mostra Remover, porque o launcher não conseguiria refazê-lo.

## Testes
| Teste | Resultado |
|---|---|
| Kit extraído em pasta vazia e montado da ISO | correto, 6 min com outras tarefas rodando |
| Três idiomas × três perfis, pelo launcher | 9 de 9 abriram, sem conexão de rede |
| Download pela tela: progresso, velocidade, tempo restante, Pausar | correto |
| Retomada, SHA-256 e ambiente | correto |
| Geração HD (amostra: 77 texturas) | 6 min, com download |
| Ultimate somado ao HD (amostra: 40 cartas) | 3 min, sem baixar de novo |
| Jogo da instalação nova nos três perfis | abriu e carregou os pacotes |
| Remover o Ultimate pela tela | removido; HD, saves e preferências intactos |
| Save do usuário | intacto |
| VSync, resolução e 4:3 | conferidos nos parâmetros enviados ao jogo |
| Links externos dos README | respondem (o do Real-ESRGAN falhou em algumas tentativas) |

**Desempenho** (treino, cerca de 30 s, 1080p em tela cheia, RTX 4050, uma medição por perfil): Original 60,0 FPS, HD 60,0, Ultimate 59,8. Nenhum quadro passou de 20 ms.

**Não testado:** geração completa do zero; computador que nunca teve o projeto (as ferramentas de compilação vieram da pasta portátil desta máquina).

## Pendências para o lançamento público
1. Decidir sobre a autorização da obra original. Hoje não há.
2. Escolher a licença do código próprio (proposta: MIT, ainda não aplicada).
3. Instalar num computador limpo, usando `winget`.
4. Gerar o remaster completo do zero e cronometrar. Os 35 e 15 min mostrados são estimativas.
5. Testar com pessoas: controle físico, som e história completa.

## Complemento: botões Atualizar e Cancelar (v0.0.9)
Testados pela janela, com um pacote no formato antigo (12 cartas) e uma amostra de 40 imagens.

| Teste | Resultado |
|---|---|
| Cancelar no download de uma instalação nova | nenhum arquivo parcial, nenhum processo sobrando |
| Atualizar e cancelar no download | o mesmo; pacote intacto |
| Atualizar e cancelar durante a geração | o mesmo; pacote intacto |
| Atualizar até o fim | 2 min 28 s, com as ferramentas já baixadas; cartas idênticas às do pacote atual |
| Atualizar sem rede | **falhava sem avisar**; corrigido, o motivo aparece na tela |
| Tamanho antes de atualizar | **não aparecia**; corrigido |

Os saves ficaram intactos em todos os casos.
