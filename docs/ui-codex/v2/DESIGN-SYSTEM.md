# Forge UI v2 — sistema de design

Vale para o PredatorForge (WPF) e o FrameForge (página local). Fonte dos valores: `tokens.css`.
Este documento explica o porquê e o que é proibido. Medidas por componente: `componentes/*.html`
e os dois `HANDOFF-*.md`.

## 1. Brief (impeccable `shape`, respondido com o que o dono já disse)

- **Para quem e quando.** O dono do notebook, de madrugada, quarto escuro, ventoinhas audíveis, no
  meio de uma partida ou de uma exportação de vídeo. Abre o programa para segurar a temperatura ou
  mudar a luz do teclado e fecha. Isso força tema escuro e leitura em dois segundos.
- **Ação principal.** Ver o estado da máquina (temperatura, rpm, perfil) e mudar um controle com
  certeza de que o firmware aceitou.
- **Estratégia de cor.** Contida: carvão, papel, cinza quente e uma cor forte por produto, abaixo
  de 10 % da área. Cor forte só no que está ativo, ligado, selecionado ou é o valor vivo.
- **Âncoras.** Painel de instrumentos de cabine (chave física, mostrador segmentado, zona de
  perigo hachurada); utilitários gamer de fabricante (modos na borda, curva por temperatura);
  a própria marca (porca hexagonal, três pás, canto cortado).
- **Anti-objetivos.** Painel administrativo com cartões; neon e glitch de "cyberpunk"; tela de
  celular ampliada; interface antiga com enfeite novo.
- **Fidelidade.** Alta, interativa o suficiente para medir e capturar; não é código de produção.

## 2. Tokens

| Grupo | Tokens | Regra de uso |
|---|---|---|
| Cor base | `--ink --paper --muted` | Aprovadas. Texto principal em papel, secundário em cinza quente (6,4:1). |
| Cor forte | `--brasa` (PredatorForge), `--latao` (FrameForge), via `--accent` | Uma por produto. Texto sobre ela em `--accent-ink`. |
| Superfície | `--pit --panel --control --raised` | Quatro degraus do carvão. Rebaixo (`--pit`) para trilho, poço da chave e área de gráfico. |
| Contorno | `--line --stroke --control-stroke` | 1 px. Controle interativo usa `--control-stroke` (3,6:1). |
| Estado | `--ok --warn --danger --info` | Só para estado, sempre com palavra ou forma junto. |
| Bloqueio | `--hazard-a --hazard-b` | Hachura diagonal de 45°, passo de 8 px, sempre com o motivo escrito. |
| Tipo | `--t-display --t-title --t-head --t-body --t-small --t-label --t-num` | Chakra Petch 400/500/600/700, local. Números com `.num` (tabulares). |
| Espaço | `--s-1`…`--s-8` (4 a 64) | Ritmo variado: 8 dentro de controle, 16 dentro de painel, 24–32 entre zonas. |
| Forma | `--r-control 4`, `--r-panel 10`, `--r-window 14`, `--cut-s 6`, `--cut-m 12`, `--cut-l 22` | Chanfro a 45° no canto superior esquerdo e inferior direito; os outros dois com raio pequeno. |
| Traço | `--w-hair 1`, `--w-line 1.5`, `--w-bold 3`, `--w-gauge 10` | Ícone e contorno de controle 1,5; curva e foco 3. |
| Relevo | `--bevel-up --bevel-down` | Filete duro de 1–2 px. É assim que a chave "sobe" e "afunda". |
| Sombra | `--shadow-float` | Só menu, tooltip e diálogo. Degrau duro, sem difusão. |
| Brilho | `--glow-live` | Único brilho: indicador de coisa viva e ligada. No máximo um por controle. |
| Foco | `--focus` | Anel duplo carvão + papel, visível sobre qualquer fundo. |
| Movimento | `--e-out --e-in --e-snap --e-std`, `--d-press 70`, `--d-fast 90`, `--d-snap 160`, `--d-base 200`, `--d-data 400`, `--d-slow 700` | Ver seção 5. |

No WPF: `--ink`→`A.Bg`, `--paper`→`A.Fg`, `--muted`→`A.Muted`, `--panel`→`A.Card` (muda de
`#1C1A17` para `#171513`), `--stroke`→`A.Track`, `--control-stroke`→`A.Stroke`, `--accent`→
`A.Accent`. Chaves novas a criar: `A.Pit`, `A.Control`, `A.Raised`, `A.Line`, `A.AccentPress`,
`A.AccentDim`, `A.Ok`, `A.Warn`, `A.Danger`, `A.Info`, `A.HazardA`, `A.HazardB`.

## 3. Forma

- **Chanfro é a assinatura**, herdada da porca da marca. Dois cantos cortados, nunca os quatro.
  No WPF é a classe `Chamfer` já existente, com `Cut` 6, 12 ou 22.
- **Peça ativa muda de forma, não só de cor**: o perfil ativo é maior e tem `--cut-l`.
- **Cantoneira em L** (1 px, perna de 8 px) marca o instrumento dominante da tela, e só ele.
- **Mostrador** é arco segmentado (blocos com folga de 2°), com marca de limite e número ao lado.
- **Zona bloqueada** é desenhada (hachura + linha de limite + motivo), nunca só escrita.

## 4. Tipografia

Uma família. Título de tela em caixa alta 28/700 sem prefixo. Título de painel 18/600 em caixa
normal. Rótulo técnico em caixa alta 12/600 só para rotular valor ou eixo: no máximo um por
painel. Número-herói 40/700 tabular com a unidade em 13/500 ao lado. Texto corrido até 70
caracteres por linha.

## 5. Movimento (motion-design: perfil enérgico, material rígido)

| O quê | Tempo | Curva | Propriedade |
|---|---|---|---|
| Cursor entra/sai, foco | 90 ms | `--e-out` | cor de fundo, contorno |
| Pressionar (afundar) | 70 ms | `--e-out` | `translateY(1px)` + troca de filete |
| Chave liga/desliga | 160 ms | `--e-snap` (passa 4 % e assenta) | inclinação da tecla, depois o indicador acende em 90 ms |
| Troca de aba, painel, perfil ativo | 200 ms entra / 140 ms sai | `--e-out` / `--e-in` | opacidade + 8 px de deslocamento |
| Arco, barra e marcador indo ao valor novo | 400 ms | `--e-std` | ângulo / posição |
| Ventoinha da marca | período = 1 800 000 / rpm ms, limites 250–2000 | linear | rotação das três pás; a porca não gira |
| "Conferindo…" (aguardando leitura) | 900 ms por ciclo | `steps(2)` | indicador alterna cheio/vazio |
| Entrada do splash | 700 ms | `--e-out` | pás giram 240° até a posição da marca |

Nada quica. Nada anima largura ou altura. Com `prefers-reduced-motion` todos os tempos viram 0,
a ventoinha para e o rpm continua escrito.

## 6. Proibido (vícios achados nas telas de 21/11 e nos mocks antigos)

1. Título com "//" e migalha "PRODUTO / SEÇÃO" em caixa alta acima de todo título.
2. Todo painel com o mesmo raio 16 e a mesma lingueta inclinada na cor forte.
3. Aviso como faixa com barra colorida grossa à esquerda.
4. Fileira de botões-texto para escolher perfil; tela de ventoinha sem número, curva ou ventoinha.
5. Caixa de marcar para ligar/desligar. Pílula deslizante também não: é chave física.
6. Anel de temperatura liso com tracejado em volta.
7. Quatro cartões "ZONA n" idênticos; o teclado tem de ser desenhado como teclado.
8. Splash com bolinha, nome, barrinha e mancha desfocada. Ícone com letra sobre quadrado.
9. Rótulo minúsculo em caixa alta em todo bloco.
10. `<select>`, caixa de marcar, `range`, barra de rolagem, tooltip e foco nativos.
11. Sombra difusa em repouso, vidro fosco, degradê, neon, linhas de varredura, glitch.
12. Emoji, ícone de biblioteca, ícone em quadradinho tingido.
13. Número inventado. Sem medição, escreve-se "sem medição".
14. Travessão longo no texto; "?" no lugar de acento.
15. Cartões iguais em grade; tudo centralizado.

## 7. Conflitos entre skills e o pedido (resolvidos a favor do pedido)

- `impeccable` proíbe barra de rolagem e controles próprios em interface de produto. O dono pede
  identidade própria em tudo (regra "nunca cara de Windows"). Vale o dono.
- `ui-ux-pro-max` recomenda neon, Fira Code, scanlines e glitch para "gaming". Contradiz paleta e
  fonte aprovadas. Aproveitado só o vocabulário de forma.
- `redesign-existing-projects` sugere textura de ruído, glassmorphism "de verdade" e fontes
  Geist/Satoshi. Não aplicado.
- `impeccable shape` pede entrevista e confirmação. O dono está ausente e delegou a aprovação a um
  revisor Codex com `RUBRICA-APROVACAO.md`.
