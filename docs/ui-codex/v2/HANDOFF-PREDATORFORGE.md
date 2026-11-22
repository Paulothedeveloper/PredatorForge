# Handoff PredatorForge (WPF) - Forge UI v2

Para o agente que implementa. Fonte dos valores: `tokens.css`. Regras e proibidos: `DESIGN-SYSTEM.md`.
Rubrica de aprovacao: `RUBRICA-APROVACAO.md`. Vereditos: `aprovacoes/`. Capturas: `capturas/`.
Nada aqui foi commitado: quem implementa commita.

## Status das pecas

Legenda: APROVADA = passou pelo revisor Codex separado e pelo segundo filtro do diretor.
APROVADA COM RESSALVAS = 5 rodadas esgotadas, ressalvas listadas. Em revisao / Em desenho = nao usar ainda.

| Ordem | Peca | Arquivo | Status | Rodadas |
|---|---|---|---|---|
| 1 | Tokens | `tokens.css` | pronto (acrescentados --d-wait, --d-sim, --spin-min/max, --w-mark, --w-hatch, --stage, --proof-mid, --proof-light) | - |
| 1 | Interruptor (tecla basculante) | `rascunhos/interruptor.html` | **APROVADA** (22/11, revisor Codex separado + segundo filtro). Pode implementar. | 3 (2 reprovadas, 3a aprovada) |
| 2 | Perfis de ventoinha | `rascunhos/pf-ventoinhas.html` | em revisao (rodada 2 em desenho) | 1 reprovada |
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
