# Handoff PredatorForge (WPF) - Forge UI v2

Para o agente que implementa. Fonte dos valores: `tokens.css`. Regras e proibidos: `DESIGN-SYSTEM.md`.
Rubrica de aprovacao: `RUBRICA-APROVACAO.md`. Vereditos: `aprovacoes/`. Capturas: `capturas/`.
Nada aqui foi commitado: quem implementa commita.

## Status das pecas

Legenda: APROVADA = passou pelo revisor separado (Codex ate a rodada 4; a partir de 22/11 sessoes Claude separadas, somente leitura: design-motion-critico + ui-ux-designer) e pelo segundo filtro do diretor.
APROVADA COM RESSALVAS = 5 rodadas esgotadas, ressalvas listadas. Em revisao / Em desenho = nao usar ainda.

| Ordem | Peca | Arquivo | Status | Rodadas |
|---|---|---|---|---|
| 1 | Tokens | `tokens.css` | pronto (acrescentados --d-wait, --d-sim, --spin-min/max, --w-mark, --w-hatch, --stage, --proof-mid, --proof-light) | - |
| 1 | Interruptor (tecla basculante) | `rascunhos/interruptor.html` | **APROVADA** (22/11, revisor Codex separado + segundo filtro). Pode implementar. | 3 (2 reprovadas, 3a aprovada) |
| 2 | Perfis de ventoinha | `rascunhos/pf-ventoinhas.html`, `assets/icones-forge.svg` | **APROVADA COM RESSALVAS** (22/11; 5 rodadas esgotadas: 3 Codex, 1 Claude reprovada, 1 correcao final conferida pelo diretor). Pode implementar. Ressalvas: (1) LED de estado quadrado, um revisor pode ler como caixa; (2) dialogos sem scrim; (3) mini curvas dos perfis salvos pequenas; (4) laminas como compartimentos de um trilho: P1 a critério do dono; (5) falta a regua de calor --heat-1..4, voz da marca, ?lang= em 6 idiomas (A11), previa rotulada (A6b) e motor de movimento completo (A10), pedidos depois da rodada; entram como pendencia de implementacao conforme este handoff | 5 |
| 3 | Icone (SVG mestre, 16/32/48/256) | `assets/pf-icone-*.svg`, `rascunhos/pf-icone.html` | **APROVADA** (22/11). Gerar .ico com `--makeicon assets/pf-icone-mestre.svg assets/pf-icone-pequeno.svg saida.ico`; SVGs gerados por `gerar-icones.mjs` a partir de tokens.css | 3 |
| 3 | Entrada (splash) | `rascunhos/pf-entrada.html` | **APROVADA** (22/11). Eventos reais entram por `aoEvento(etapa, resultado)`; DADOS_EXEMPLO e so exemplo | 3 |
| 4 | Componentes (botao, slider, seletor, abas, campo, tooltip, janela, rolagem, mostrador, aviso, vazio) | `rascunhos/c-*.html` | em desenho (rodada 1) | 0 |
| 4 | Painel | `rascunhos/pf-painel.html` | a desenhar | 0 |
| 4 | Iluminacao | `rascunhos/pf-iluminacao.html` | a desenhar | 0 |
| 4 | Sistema | `rascunhos/pf-sistema.html` | a desenhar | 0 |

(Esta tabela e atualizada a cada veredito. Telas Bateria, Sensores e Ajustes do trilho nao foram desenhadas nesta entrega.)

## Contrato: Interruptor (APROVADO)

Fonte de verdade das medidas: tabela "Medidas" no fim de `rascunhos/interruptor.html` (viewBox 64 x 32;
compacto = x 0,8125 = 52 x 26). Em WPF: Path/Geometry nos mesmos vertices, `Viewbox` ou `Stretch=Uniform`.
- Duas metades de tecla (esquerda "O" octogono, direita "I" barra), vinco central de 2 px. Desligado: metade
  esquerda afundada, direita elevada com parede de 4 px. Ligado: espelhado; metade direita afundada em Brasa
  (--accent) com marca --accent-ink e luz `--glow-live` (UNICO brilho; nunca em espera, bloqueado, desabilitado).
- Estados (todos obrigatorios): desligado, ligado, cursor (contorno --paper), foco (anel duplo --focus, em volta
  da carcaca, sem recorte), pressionado (plano nivelado, sem parede), desabilitado (contorno --stroke, sem brilho),
  AGUARDANDO (face --warn fixa, texto "conferindo", nunca pisca; prevalece sobre ligado/desligado/hover), RECUSADO
  (contorno --danger + motivo em texto + "continua desligado"), BLOQUEADO (hachura --hazard-a/b nos dois trilhos,
  cadeado, motivo em texto: "So leitura neste modelo").
- Movimento: afundar --d-press/--e-out (70 ms); troca --d-snap/--e-snap (160 ms) passando por plano nivelado;
  luz acende --d-fast apos --d-snap. Reduzir movimento = troca imediata, espera continua preenchida e fixa.
- Comportamento: clicar NAO muda o estado final sozinho: vai a AGUARDANDO (--d-wait na demo; na app, ate a leitura
  de volta do firmware) e so entao assenta em ligado/desligado lido OU em RECUSADO. Acessibilidade: role=switch,
  aria-checked, rotulo = nome do ajuste, descricao = texto de estado (AutomationProperties.HelpText no WPF).
- Diferenca vs implementado: substitui qualquer ToggleButton/CheckBox em estilo pilula ou caixa de marcar
  (MainWindow.xaml hoje so tem ToggleButtons de navegacao/segmento, que nao sao o interruptor).

## Ordem e avisos do coordenador (22/11)
- Prioridade apos as pecas em revisao: `rascunhos/pf-iluminacao.html` (teclado de 4 zonas ao vivo + todos os efeitos), pedido pelo implementador.
- Branding vai enviar `docs/branding/ADEQUACAO-DESIGN.md`; quando chegar, adequar tokens/tipografia/icone/entrada/tom e registrar aqui o que mudou. Pecas ja APROVADAS nao sao refeitas sem essa adequacao.
- Skill dona por fase: `docs/branding/MATRIZ-SKILLS-DESIGN.md` (telas = impeccable craft; movimento = motion-design; critica = revisor Codex).
- Regras novas do Paulo (22/11), na RUBRICA como A6 e A7: previa animada obrigatoria onde algo muda (Iluminacao: efeito ao vivo no teclado de 4 zonas respondendo a velocidade/direcao/cor/brilho; Ventoinhas: marcador temp/rpm + marca girando + previa da curva; respeita ?mov=0 e reduced-motion) e proibido checkbox/marcar-desmarcar (so interruptor ou seletor proprio). Pecas ja APROVADAS (interruptor, icone, entrada) nao tem checkbox. Ventoinhas: previa ao mover pontos e giro ja existem; a verificacao A6/A7 entra na rodada 4.
- Adequacao de marca recebida (docs/branding/ADEQUACAO-DESIGN.md): forma nao muda; tokens --heat-1..4 (regua de calor em degraus no mostrador) e --d-previa acrescentados; previa rotulada "Previa" antes do clique (A6b); textos na voz da marca (slogan PF "Calor sob comando."). Pecas aprovadas nao reabrem. Ventoinhas ganha regua de calor e textos de voz depois da rodada 5.

## Ordem do Paulo (22/11): revisor Claude no lugar do Codex; validacao final por entrevista (ENTREVISTA-PAULO.md).

## Animacao fluida (especificacao para o implementador)
Previa do teclado (Iluminacao): alvo 60 fps (rAF; o envio ao teclado fisico continua ~10 fps, a previa na tela nao). Cor interpolada entre quadros do motor (lerp linear em RGB linear a cada quadro de tela, nunca saltar de quadro a quadro); troca de efeito = crossfade de 200 ms (--e-std) entre o ultimo quadro do efeito antigo e o primeiro do novo; mudanca de brilho, velocidade, cor e direcao entra por suavizacao exponencial (tau ~120 ms), sem degrau. Sem movimento (?mov=0 / reduced-motion): quadro estatico representativo, sem lerp.
Telemetria (temperatura, rpm, %, carga): numero rola (tween de 250 ms, --e-std, tabular, so digitos que mudam) em vez de pular; barra e mostrador deslizam ao valor novo em --d-data (400 ms, --e-std); cor passa por faixas de calor (--heat-1..4) com transicao de 250 ms, nunca degrade; grafico de linha com suavizacao (curva monotona), rastro dos ultimos 60 s que esmaece por degraus, ponto atual com pulso leve (escala 1 a 1,15, periodo 1200 ms = --d-sim, ease in-out) so quando a leitura esta viva; sem leitura = ponto parado e vazio. ?mov=0: valores saltam, sem rastro animado, sem pulso, sem tween.

## Motor de movimento unico (todas as pecas; implementador)
Tokens: --e-out (entra/expande), --e-in (sai/recolhe), --e-std (valor muda), --e-snap (so a chave), --d-press 70, --d-fast 90, --d-snap 160, --d-base 200, --d-exit 140, --d-data 400, --d-slow 700, --d-wait 900, --d-sim/--d-previa 1200. Reduzir movimento: todas as duracoes viram 0 (ja em tokens.css) e a peca mostra o quadro final equivalente.
- Interruptor: afundar 70 ms, troca 160 ms com mola dura (--e-snap) passando por plano nivelado; retorno ao recusar = mesma curva invertida; luz acende 90 ms depois.
- Dropdown: abre --d-base/--e-out (opacidade + 8 px de deslocamento, seta gira 0 a 180), fecha --d-exit/--e-in; item ativo desliza 90 ms.
- Abas e troca de tela: saida --d-exit/--e-in (opacidade, 8 px), entrada --d-base/--e-out; o indicador da aba desliza em --d-base.
- Slider: polegar segue o ponteiro sem atraso; ao teclado/valor novo, 160 ms --e-std; numero rola 250 ms.
- Curva de ventoinha: morfa entre perfis interpolando ponto a ponto em --d-data/--e-std; marcador ao vivo desliza em --d-data; marca gira com aceleracao/desaceleracao ate o novo rpm (periodo 1,8e6/rpm ms entre 250 e 2000 ms; mudanca de periodo suavizada em --d-data, nunca reinicia a animacao).
- Numeros/barras/mostradores: tween 250 ms (--e-std), cor por faixa de calor transiciona em 250 ms.
- Listas: item entra --d-base/--e-out escalonado 30 ms (maximo 6 itens), sai --d-exit/--e-in; remover = altura colapsa --d-base.
- Toast/aviso: entra --d-base/--e-out, fica, sai --d-exit/--e-in. Dialogo: idem com 8 px; fundo --ink opaco, sem desfoque.
- Entrada/splash: --d-slow na marca; etapas por evento; saida --d-exit.
- Estados lendo/aplicando/ok/erro: lendo = indicador steps(2) por --d-wait; aplicando = AGUARDANDO (aprovado); ok/erro = o resultado entra em --d-base, sem piscar.
Nada de salto seco. Rubrica A10.

## Modelo de teclado (Iluminacao)
Dropdown desenhado "Modelo do teclado" mostra "Detectado: <modelo>" e permite trocar a mao (PHN16-72, PH16-71, outros), mais dropdown "Layout" (ABNT2 padrao, ANSI, ISO). O teclado desenhado muda de forma, quantidade de teclas, numpad e zonas por modelo; troca com crossfade --d-base. Entra em pf-iluminacao.html.

## Idiomas (6)
pt-BR, en, es, fr, de, zh-Hans. Seletor de idioma = dropdown desenhado nos Ajustes e na Entrada. Folga de 40 % em todo texto (alemao/frances); chines usa --font-cjk (Noto Sans SC, empacotada, so para zh); nenhum texto em caixa fixa; ?lang= e ?texto=longo em toda peca. Rubrica A11.

## Icones proprios
`assets/icones-forge.svg` (grade 24, retas e 45 graus, chanfros): painel, perfis, iluminacao, bateria, sensores, sistema, ajustes, carregar, renomear, apagar, alerta, recusa, caret. Substitui qualquer icone de biblioteca no trilho e nas acoes (C6). Cores por currentColor; no WPF, Path/Geometry com os mesmos tracados.
