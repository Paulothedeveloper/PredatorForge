# Matriz de skills e agentes de design: PredatorForge e FrameForge

Lista bruta e completa do que está instalado, ordenada por FASE. Regra: em cada fase há UM dono (skill ou agente principal);
as demais só complementam o que o dono não cobre. Nunca rodar duas skills do mesmo papel na mesma peça (instruções
conflitantes pioram o resultado). O diretor de marca e design escolhe, por peça, o dono da fase e registra a escolha em
`docs/branding/LOG-DE-ESCOLHAS.md` (peça, fase, dono, complementos, motivo).

Origem: (O) oficial Anthropic ou fornecedor, (T) terceiro, (P) do dono.

## Fase 0. Pesquisa de mercado e referência (antes de desenhar qualquer coisa)
| Dono | Complemento | Não sobrepõe porque |
|---|---|---|
| Grok CLI `grok -p` (T, tempo real: tendência, concorrente, preço, o que está em alta) | `ecc:market-research` (T), `ecc:deep-research` (T), `anthropic-skills:deep-research` (O) | Grok traz o que é atual; deep-research consolida e cita fonte |
| `reference-teardown` (T) | `competitor-teardown` (T), `adapt-and-surpass` (T), `clone-e-supera` (T), `ecc:competitive-platform-analysis` (T) | teardown desmonta UM produto; adapt-and-surpass transforma em vantagem |

## Fase 1. Estratégia de marca (posicionamento, arquétipo, voz) : QUEM o produto é
| Dono | Complemento |
|---|---|
| `ecc:brand-discovery` (T) | `product-marketing` (T), `marketing-skills:marketing-strategy-pmm` (T), `marketing-skills:marketing-psychology` (T), `ecc:brand-voice` (T), `copywriting` (T), `marketing-skills:marketing-context` (T) |
Saída: posicionamento, arquétipo, promessa, tom de voz, anti-referências, nome/slogan, frases-modelo.

## Fase 2. Identidade visual (logo, paleta, tipografia, ícone, entrada)
| Dono | Complemento |
|---|---|
| `brand-system` (T) | `logo-design` (T; marca e ícone em todos os tamanhos), `identidade-visual` (P; estrutura de pastas e cascata da marca), `brandkit` (T; kit final), `ui-ux-pro-max` (T; busca offline de paleta e par de fontes), `huashu-design` (T), Google Stitch MCP (O; variantes visuais), Magnific MCP (O; ícones, texturas, banco de assets), `imagegen-frontend-web` / `imagegen-frontend-mobile` (T; imagem de referência, não código), `marketing-skills:brand-guidelines` (T) |
Ícone vetorial é o entregável (SVG), nunca PNG borrado.

## Fase 3. Sistema de design (tokens, componentes, regras)
| Dono | Complemento |
|---|---|
| `impeccable` modos `shape` e `document` (T) | `extract-design-system` (T), `ecc:design-system` (T), `product-skills:ui-design-system` (T), `anti-cara-de-ia` (T; lista de proibidos), `ecc:frontend-design-direction` (T) |

## Fase 4. Telas e componentes
| Dono | Complemento |
|---|---|
| `impeccable` modo `craft` (T) | `design-taste-frontend` (T), `high-end-visual-design` (T; premium), `industrial-brutalist-ui` (T; só se a marca pedir brutalismo), `minimalist-ui` (T; só se a marca pedir minimalismo), `stitch-design-taste` (T), `redesign-existing-projects` (T; só em tela já existente), `frontend-design` (O), `ecc:taste` / `ecc:taste-application` / `ecc:taste-distillation` (T), `image-to-code` (T), `full-output-enforcement` (T; evita entrega truncada) |
Escolher UMA linha estética (`industrial-brutalist-ui` OU `minimalist-ui` OU `high-end-visual-design`) por produto, decidida na fase 1.

## Fase 5. Movimento
| Dono | Complemento |
|---|---|
| `motion-design` (T) | `motion-graphics` (T), `ecc:motion-foundations` / `ecc:motion-patterns` / `ecc:motion-advanced` (T), `ecc:make-interfaces-feel-better` (T), GSAP (`gsap-*`, T; só na página do FrameForge) |
Curvas de Motion, nunca linear; entrada E saída; respeitar `prefers-reduced-motion` (`?mov=0` nos rascunhos).

## Fase 6. UX, fluxo e acessibilidade
| Dono | Complemento |
|---|---|
| `ux-research` (T) | `product-skills:ux-researcher-designer` (T), `flow-audit` (P; árvore de decisão), `accessibility` (T), `wcag-audit-patterns` (T), `ecc:frontend-a11y` (T), agente `ecc:a11y-architect` (T), `responsive-design` (T) |

## Fase 7. Validação e crítica (SEMPRE medir, nunca no olho)
| Dono | Complemento |
|---|---|
| Revisor separado e adversarial (somente leitura, sem Codex; gate de aprovação) | agente `design-motion-critico` (P), agente `ui-ux-designer` (T), `playwright-skill` (T; capturas), `~/.claude/tools/measure-ui/measure-ui.mjs` (P; medição de layout), `adversarial-fire-test` (P), `exhaustive-qa` (P), agente `webview-native-enforcer` (P; cara de navegador na janela), Antigravity `agy` (T; crítico visual com screenshot real contra o mock), agentes GAN `ecc:gan-planner` / `ecc:gan-generator` / `ecc:gan-evaluator` (T; ciclo gerador e avaliador quando um componente não converge) |

## Fase 8. Apresentação e venda (depois do produto pronto)
| Dono | Complemento |
|---|---|
| `product-launch-video` (T) | `hyperframes*` (T), `remotion` (T), `ecc:ui-demo` (T), `social-content` (T), `social-media-excellence` (T), `marketing-skills:page-cro` (T), `cro` (T), `pricing-and-profit` (T), `launch-readiness` (P) |

## Mídia gerada (gasta dinheiro; seguir a regra de economia)
Higgsfield MCP, Magnific, Google Flow: só com custo estimado mostrado e referência anexada.

## Agentes que executam
- `forge-design-director` (novo, ver `~/.claude/agents/forge-design-director.md`): escolhe o dono de cada fase, evita sobreposição, registra o log, aciona os agentes abaixo.
- `design-motion-architect` (P): implementa visual e movimento no stack do projeto.
- `design-motion-critico` (P): audita medindo.
- Revisor separado (somente leitura, sem Codex): portão de aprovação, separado de quem desenha.
- `ui-ux-designer` e `ecc:a11y-architect`: segunda opinião de UX e acessibilidade.
