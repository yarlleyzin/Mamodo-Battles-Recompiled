# Auditoria v0.0.6: GitHub e preparação para lançamento (28/12/2026)

## Publicação
| Item | Valor |
|---|---|
| Repositório | https://github.com/yarlleyzin/Mamodo-Battles-Recompiled (**privado**) |
| Tag e release | `v0.0.6`, marcada como pré-lançamento, com o kit anexado |
| Commit | o apontado pela tag `v0.0.6` |
| Lançamento público | **Não pronto** |

Verificado antes do envio: sem ISO, BIOS, saves, credenciais, executável do jogo, texturas, traduções, caminhos pessoais ou endereço de e-mail. Os commits usam o endereço `noreply` do GitHub.

## Tamanhos (medidos)
| Item | Tamanho |
|---|---|
| Kit (download) | cerca de 0,25 MB, 30 arquivos |
| Instalação básica, com a cópia do `disc.iso` (1,29 GB) | cerca de 1,8 GB, fora as ferramentas de compilação |
| Download do remaster (só se pedido) | 2,90 GB, 22 arquivos (PyTorch: 2,60 GB; 3 modelos: 0,23 GB) |
| Ambiente Python instalado | 4,59 GB |
| Temporários da geração completa (imagens) | 4,7 GB |
| Perfil Original | nada além da instalação básica |
| Remastered HD e Ultimate 4K | o mesmo pacote: 6,4 GB gravado, 2,1 GB compactado pelo Windows |
| Espaço recuperável em "Limpar temporários" | cache 2,7 + ambiente 4,6 + imagens 4,7 = cerca de 12 GB |

Os valores de 6,4, 2,1 e 4,7 GB vêm do pacote das texturas originais já existente nesta máquina; a geração completa do zero não foi repetida. O pacote local com traduções e letras ocupa 4,5 GB.

## Duplicados e espaço economizado
Medição por SHA-256 (`release/medir_tamanhos.py`): projeto com 25,1 GB em disco (36,5 GB lógicos).
- **Economia obtida: praticamente zero.** Só 14 texturas eram idênticas; quase nada se repete entre idiomas.
- Duplicados fora dos pacotes, não apagados: textos intermediários 236 MB, builds antigas 206 MB, compilação 98 MB, saves 78 MB, análise 100 MB.
- Recuperável neste computador sem afetar o jogo (não apagado): `remaster/up`, `orig`, `txt` (9,5 GB) e `remaster/venv` (4,1 GB), necessários só para refazer o remaster.
- Nenhum backup ou arquivo pessoal foi apagado; nenhuma compressão com perda.

## Gerenciador de recursos (testado na instalação limpa)
| Teste | Resultado |
|---|---|
| Download real das fontes oficiais, pausado aos 40 s | parou em 1,24 GB, guardando o progresso |
| Retomada | continuou de onde parou; tamanho e SHA-256 conferidos |
| Instalação do ambiente sem internet, a partir do cache | correto |
| Geração local (amostra de 150 imagens) | 159 texturas, 6 min com download restante, ambiente e leitura do disco |
| Jogo com o pacote gerado | o renderizador informa 159 substituições |
| Fidelidade ao pacote atual | 159 de 159 com o mesmo nome; diferença máxima de 0,28 em 255 |
| Janela com tamanhos, espaço livre e tempo | exibida |

O tempo mostrado (cerca de 35 min) é estimativa a partir das execuções medidas numa RTX 4050, não uma geração completa cronometrada.

**Não exercitados pela interface:** botões Pausar, Cancelar, Remover e Limpar (a pausa e a retomada foram testadas pelo modo sem janela, que usa o mesmo código).

## Instalação limpa
Kit extraído numa pasta vazia, com a cópia original: `preparar.ps1` baixou o código base, aplicou as mudanças e compilou em 4 min. O jogo abriu pelo launcher, as preferências foram gravadas e nada faltou.
As ferramentas de compilação vieram da pasta portátil desta máquina, no lugar da instalação pelo `winget`. **Não é um computador limpo.**

Defeitos que o teste do zero achou, todos corrigidos:
1. O preparo não achava o Git Bash neste tipo de instalação do Git.
2. Faltava `unzip`; o preparo agora fornece um substituto.
3. Sem as traduções, um Windows em português não conseguiria abrir o jogo; agora roda em japonês e avisa.
4. A geração falhava quando dois processos gravavam a mesma imagem.

## Limitações do kit público
- Jogo só em japonês. As traduções não são distribuídas.
- Os desenhos dos botões foram corrigidos na v0.0.7 (abaixo).
- Miniaturas e texturas em alta apenas das originais; botões DualSense e Xbox não vêm.

## Licenças
Proposta para o código próprio (launcher e scripts): **MIT**, ainda não aplicada. A base é GPL-3.0/MIT. AnimeSharp é CC BY-NC-SA 4.0 (não comercial).

## Pendências para a v1.0.0
1. Instalar num computador que nunca teve o projeto, usando `winget`.
2. Gerar o pacote completo do zero e cronometrar.
3. Escolher a licença e decidir sobre autorização da obra antes de tornar público.
4. Testar controle físico, mouse, som, campanha completa e desempenho em todas as batalhas.

## Complemento v0.0.7: botões no kit público
- `recursos/botoes.py` gera `localizacao/jp.bin` durante o preparo, da cópia do usuário: 17 imagens com × para confirmar e ○ para voltar, mais os fundos em 16:9. O kit não leva arte do jogo.
- Conteúdo comparado com o patch local: os 24 itens são idênticos.
- Instalação do zero com o kit 0.0.7: a tela do cartão de memória mostra × confirmar e ○ cancelar. As outras telas não foram abertas uma a uma.
- O preparo passou a baixar o NumPy (12 MB, PyPI, SHA-256 conferido).
- Nos perfis HD e 4K do kit público, as imagens alteradas ficam na resolução original, porque o pacote é gerado das imagens sem alteração.
