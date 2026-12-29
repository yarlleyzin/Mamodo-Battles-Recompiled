# Mudanças

## 0.0.10 (29/12/2026)
- **Instalador** para Windows: confere a cópia, baixa o que falta com autorização, monta o jogo, cria atalhos e desinstala sem apagar saves.
- Preparo: um download ou uma cópia interrompida não estraga mais a instalação, e uma versão nova atualiza a base.
- Licença MIT aplicada ao código próprio do projeto.

## 0.0.9 (29/12/2026)
- Launcher: antes de atualizar um pacote, mostra quanto vai baixar.
- Launcher: se a atualização falhar, o motivo aparece na tela (antes voltava sem avisar).
- README: contador de downloads.

## 0.0.8 (29/12/2026)
- Ultimate 4K volta à qualidade máxima: cartas em 3072×3072. O Remastered HD usa 1536×1536.
- Pacotes sem repetição: o Ultimate guarda só a camada extra das cartas e lê o resto do HD.
- Launcher: um pacote por perfil, com atualizar e remover separados, velocidade e tempo restante.
- Gerador incremental: refaz só o que falta no pacote.
- README em inglês e português.

## 0.0.7 (28/12/2026)
- Kit público: a tela passa a desenhar × para confirmar e ○ para voltar, gerado da cópia do usuário (`recursos/botoes.py`); fundos em 16:9 incluídos.

## 0.0.6 (28/12/2026)
- Distribuição modular: kit básico, jogo montado localmente, remaster opcional.
- Gerenciador de recursos no launcher: download com pausa, retomada e SHA-256; geração local das texturas; remoção e limpeza.
- Gerador `recursos/gerar_hd.py` (texturas originais, sem traduções).

## 0.0.5
- Launcher em português, inglês e japonês; ícone próprio; só abre com a cópia original.

## 0.0.4
- Texturas em alta, perfis Original, Remastered HD e Ultimate 4K, botões DualSense e Xbox.

## 0.0.3
- 16:9 em todas as telas, laterais dos filmes e lista rápida de feitiços na pausa.

## 0.0.2
- Tradução ampliada e nomes ocidentais.

## 0.0.1
- Primeira versão jogável no Windows: recompilação estática da CPU principal; GS, IOP e som emulados.
