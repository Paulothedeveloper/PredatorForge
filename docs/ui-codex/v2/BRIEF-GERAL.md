# Brief geral - Forge UI v2 (leia inteiro antes de qualquer peca)

Voce e o DESENHISTA de interface de dois programas de desktop irmaos:

- **PredatorForge**: controle termico, de ventoinha e de teclado RGB de um notebook gamer Acer
  Predator Helios Neo 16 (PHN16-72, i9-14900HX, RTX 4070). O programa real e C#/WPF. Cor forte:
  Brasa.
- **FrameForge**: otimizador de Windows para quem edita video e transmite. O programa real e uma
  pagina web local. Cor forte: Latao.

Voce entrega HTML/CSS/SVG estatico e autocontido. Outra pessoa implementa depois, entao o HTML e
especificacao: tem de ser medivel e reproduzivel em WPF (geometria vetorial) e em CSS comum.

## Regras de arquivo (quebrar qualquer uma invalida a entrega)

1. Escreva SO os arquivos nomeados no pedido da peca. Nunca edite `tokens.css`,
   `RUBRICA-APROVACAO.md`, `BRIEF-GERAL.md`, nada em `fonts/`, `assets/`, `aprovacoes/`,
   `capturas/`, nem arquivos de outras pecas. Nao saia desta pasta. Sem rede, sem instalar, sem
   servidor.
2. Arquivos em ASCII puro. No HTML use entidades (`&ccedil; &atilde; &aacute; &eacute; &iacute;
   &oacute; &uacute; &acirc; &ecirc; &ocirc; &agrave; &deg; &middot; &times;`); em JavaScript use
   `\uXXXX`. Um `?` no lugar de letra reprova a peca. Texto visivel em portugues do Brasil com
   acentuacao correta.
3. Todo HTML comeca com `<!doctype html>`, `<meta charset="utf-8">`, e carrega
   `<link rel="stylesheet" href="../tokens.css">` (ajuste o caminho relativo). Todo valor de cor,
   espaco, raio, chanfro, traco, sombra e tempo vem das variaveis de `tokens.css`. Valor solto so
   em coordenada de SVG e em amostra de cor RGB do teclado. Se faltar um token, NAO invente:
   liste o pedido no fim do seu relatorio.
4. Nada de fonte de rede, CDN, biblioteca ou imagem externa. Icones sao SVG desenhados por voce,
   traco `var(--w-line)`, cantos vivos, na linguagem chanfrada. Proibido copiar icone de
   biblioteca (Lucide, Feather, Heroicons, Material).
5. Estados alcancaveis por parametro de URL, para captura automatica:
   `?estado=<nome>` aplica o estado pedido na peca; `?texto=longo` troca os textos por versoes
   longas (nomes de 60+ caracteres, numeros de 5 digitos); `?mov=0` desliga todo movimento.
   Leia os parametros com um script pequeno no fim do arquivo que poe `data-estado`, `data-texto`
   e `data-mov` no elemento `<html>`.
6. Folha de componente: todos os estados lado a lado, cada um com legenda, e ao lado uma tabela
   de medidas em px (largura, altura, chanfro, traco, tokens usados, tempos e curvas).
7. Tela: desenhe dentro de um quadro `.janela` de largura 100 % do viewport e altura minima
   800 px. A captura sera feita em 1024, 1280 e 1440 de largura. Nenhuma sobreposicao, corte ou
   rolagem horizontal em nenhuma das tres, inclusive com `?texto=longo`. Texto longo quebra linha
   ou trunca com reticencias de proposito (`title` nativo proibido; use o tooltip proprio).
8. Reproduzivel em WPF: so preenchimento solido, poligonos, arcos e caminhos, contornos, e
   `box-shadow` dos tokens. PROIBIDO: `backdrop-filter`, `filter: blur`, `mix-blend-mode`,
   `mask` com imagem, degrade decorativo. Hachura de zona bloqueada: `<pattern>` de SVG ou
   `repeating-linear-gradient` de duas cores solidas (`--hazard-a`, `--hazard-b`) a 45 graus.
9. Acessibilidade: controles sao `<button>` ou tem `role` e `aria-*` corretos
   (`role="switch" aria-checked`), foco visivel com `box-shadow: var(--focus)`, alvo minimo
   24x24 px, contraste AA, estado nunca so por cor. `@media (prefers-reduced-motion: reduce)` e
   `html[data-mov="0"]` param toda animacao sem esconder informacao.
10. Numeros: classe `.num` (algarismos tabulares). Numero que muda ao vivo fica em caixa de
    largura fixa (`min-width` em `ch`) para nao tremer. Dado sem medicao real aparece como
    "sem medi&ccedil;&atilde;o" ou "--", nunca inventado.

## Linguagem visual (decidida pela direcao de design; siga)

Cena: madrugada, quarto escuro, notebook gamer com as ventoinhas audiveis, o dono abre o programa
para segurar a temperatura no meio de uma partida ou de uma exportacao de video. O programa e o
painel de instrumentos da maquina, nao um site.

- **Painel de instrumentos, nao painel administrativo.** A tela tem um instrumento dominante
  (grande, com o numero vivo) e o resto e secundario e mais denso. Nunca uma grade de caixas
  iguais.
- **Superficies**: carvao `--ink` no fundo; paineis em `--panel` com contorno `--stroke` de 1 px;
  areas de leitura e trilhos rebaixados em `--pit`. Profundidade vem de degrau de tom e de filete
  (`--bevel-up`, `--bevel-down`), nunca de sombra difusa.
- **Chanfro**: canto superior esquerdo e inferior direito cortados a 45 graus (`--clip-s`,
  `--clip-m`, `--clip-l`). E a assinatura. Nao arredonde tudo e nao chanfre os quatro cantos.
- **Cor forte com parcimonia**: so no que esta ativo, ligado, selecionado ou e o valor vivo.
  Em repouso a tela e carvao, papel e cinza quente. Menos de 10 % da area.
- **Telemetria**: numeros grandes (`--t-display`), unidade pequena ao lado, escala e marcas de
  eixo desenhadas (tracos de 1 px, numeros `--t-small` em `--muted`). Mostrador = arco SEGMENTADO
  (blocos separados por folga de 2 graus), com marca de limite. Sempre o numero ao lado do arco.
- **Marcas de montagem**: cantoneiras em "L" de 1 px (8 px de perna) podem marcar os quatro
  cantos do instrumento dominante de uma tela, e so dele. Nao enfeitar todo painel.
- **Zona bloqueada / perigo**: hachura diagonal de duas cores do carvao + rotulo com o motivo.
- **Tipografia**: Chakra Petch. Titulo de tela em caixa alta `--t-title` SEM prefixo e SEM linha
  de migalha em cima. Titulo de painel em `--t-head`, caixa normal. Rotulo tecnico em caixa alta
  (`--t-label`) so para rotular valor ou eixo, no maximo um por painel.
- **Movimento** (rigido e rapido, como metal): hover 90 ms; pressionar afunda em 70 ms; chave
  troca em 160 ms com `--e-snap`; troca de painel 200 ms `--e-out`; arco e marcador vao ao valor
  novo em 400 ms `--e-std`. Nada quica, nada pisca sem motivo. So gira o que gira de verdade
  (a ventoinha).

## De onde vem cada padrao (referencia, nao copia)

- Modos de operacao na borda da tela e curva de ventoinha com pontos arrastaveis por
  temperatura, abas CPU/GPU, perfis manuais salvos com nome: guia oficial do modo Manual do ASUS
  Armoury Crate.
- Ponto da curva limitado pelos vizinhos (nao cruza): documentacao do NZXT CAM.
- Curva partindo de um modelo pronto e predefinicoes com nome: guia de curva do Corsair iCUE.
- Ventoinha Automatico / Maximo / Personalizado: pagina oficial do Acer PredatorSense.
- Marcas I e O de ligado/desligado em tecla basculante: simbolos IEC 60417-5007 e 5008.
- Poligonos recortados, aneis segmentados, cantoneiras e tracos tecnicos de 1 px: vocabulario de
  interface de cabine e de jogo (FUI/HUD), usado aqui sem neon, sem linhas de varredura e sem
  efeito de falha.

Nao copie tela, marca, logotipo nem recurso grafico de nenhum desses produtos.

## Proibido

Leia a secao C de `RUBRICA-APROVACAO.md`: e a lista que o revisor usa para reprovar. Releia a
secao A3: a interface antiga nao pode reaparecer.

## Relatorio

Ao terminar, responda em ate 15 linhas: arquivos escritos, decisoes que tomou, tokens que faltaram,
e o que voce sabe que ainda esta fraco.
