# Revisao: pf-icone-entrada, rodada 1

Revisor: sessao Codex separada, somente leitura. Arquivos: rascunhos/pf-icone.html rascunhos/pf-entrada.html assets/pf-icone-mestre.svg assets/pf-icone-pequeno.svg
Capturas: pf-icone-1280.png pf-icone-1024.png pf-entrada-1024.png pf-entrada-1280.png pf-entrada-1440.png pf-entrada-1280-inicio.png pf-entrada-1280-meio.png pf-entrada-1280-pronto.png pf-entrada-1280-monitor.png pf-entrada-1280-falha.png 

| criterio | PASSA/REPROVA | evidencia |
|---|---|---|
| A1 — Interruptor | Não se aplica | Não há controle liga/desliga. Os quadrados de `.dot` são indicadores de etapas, sem interação. |
| A2 — Gamer marcante: três recursos funcionais | PASSA | `pf-entrada-1280-meio.png`: janela chanfrada, mostrador segmentado no rodapé e indicadores de estado junto às etapas. Os segmentos correspondem aos cinco itens. |
| A3 — Não reutilizar os padrões antigos proibidos | PASSA | Nas capturas de entrada, não aparecem bolinha + nome + barra, lingueta laranja, títulos com `//`, faixa lateral de aviso ou os demais padrões antigos enumerados. |
| A4 — Perfis de ventoinha | Não se aplica | A peça não contém perfis nem editor de curva. |
| A5 — Ícone e entrada novos, sem redesenhar a marca | **REPROVA** | `assets/pf-icone-pequeno.svg`, linha 1: os caminhos da porca e das pás foram reconstruídos. Exemplo: a pá usa `A8`, `A8.5`, `A6` e `A3`; a geometria aprovada usa `A60`, `A66`, `A44` e `A22`, sem uma escala uniforme correspondente. Isso altera a marca, não apenas seu enquadramento. |
| B1 — Paleta aprovada | **REPROVA** | `rascunhos/pf-icone.html`, linha 2: `.task` e `.taskbar` usam `#2B2B2B`; `.light` usa `#F3F3F3`. `rascunhos/pf-entrada.html`, linha 2: `.palco` usa `#000`. A rubrica não concede exceção para fundos de prova; escrever “Tokens ausentes” na peça não autoriza essas cores. |
| B2 — Chakra Petch local em tudo | PASSA | `tokens.css`: quatro declarações `@font-face` locais; os quatro arquivos TTF existem em `fonts/`. Textos, tabelas e botão usam a família pelos tokens. Sem importação de fonte externa nos HTML examinados. |
| B3 — Geometria da marca aprovada | **REPROVA** | O caminho do mestre corresponde ao aprovado com transformação uniforme, mas `assets/pf-icone-pequeno.svg`, linha 1, muda os pontos e arcos. `pf-icone-1280.png`, ampliações de 32 e 16 px: essa versão alterada é a usada nos tamanhos pequenos. |
| B4 — Chanfros e raios pequenos | **REPROVA** | `rascunhos/pf-entrada.html`, `.janela` e `.face`: `clip-path:var(--clip-l)` produz os dois chanfros, mas não há arredondamento dos outros cantos. O botão de falha também é retangular, sem chanfro nem raio. Visível em `pf-entrada-1280-falha.png`, botão “Abrir mesmo assim”. |
| B5 — Valores vindos de tokens.css | **REPROVA** | Cores literais nas regras citadas em B1; cores literais nos dois SVG. `pf-icone.html`, linha 2: dimensões de apresentação em atributos `width`/`height` e `stroke-width="1"` fora dos tokens. Coordenadas geométricas dos SVG são exceção; cores e espessuras não são. |
| C1 — Emoji ou dingbat como ícone | PASSA | Os símbolos da peça são caminhos SVG e elementos CSS `.dot`, `.segment` e `.corner`; não há emoji ou dingbat nos arquivos examinados. |
| C2 — Cartões idênticos em grade uniforme | PASSA | As figuras repetidas de `pf-icone-1280.png` e `pf-icone-1024.png` são amostras comparativas de tamanho e fundo, não cartões funcionais de uma tela de trabalho. A entrada não usa grade de cartões. |
| C3 — Pílula deslizante iOS | PASSA | Ausente nos dois HTML e nas capturas. |
| C4 — Degradê decorativo | PASSA | Não há declaração de gradiente nos arquivos examinados; os fundos renderizados são sólidos. |
| C5 — Vidro fosco ou transparência decorativa | PASSA | Não há `backdrop-filter`. A opacidade de `.blades` é usada na animação de entrada, não como superfície de vidro. |
| C6 — Ícone genérico de biblioteca ou quadradinho tingido | PASSA | O símbolo vem da marca própria, sem dependência de biblioteca. O fundo do ícone é carvão e tem geometria chanfrada, sem quadradinho colorido de biblioteca. A alteração da marca pequena está reprovada em A5/B3. |
| C7 — Sombra difusa em repouso | PASSA | Não há sombra difusa de repouso. `button:active` usa `--bevel-down`; o foco global usa `--focus`. |
| C8 — Texto de preenchimento ou dado inventado | **REPROVA** | `pf-entrada.html`, linha 2: modelo e versão são literais. Linhas 4–7: `layouts` determina “feito”, “lendo” e “ausente” exclusivamente por parâmetro de URL. A nota admite ausência de conexão ao hardware; portanto, essas capturas não provam modelo detectado nem estados lidos. |
| C9 — Tudo centralizado | PASSA | `pf-entrada-1280.png`: a janela está centralizada no palco, mas seu conteúdo tem composição assimétrica, marca à esquerda e textos alinhados à esquerda. Não é uma tela de trabalho toda centralizada. |
| C10 — Controle ou tooltip nativo visível | PASSA | O botão tem fonte, fundo, borda e estados CSS próprios; não há `select`, checkbox, radio, range, `alert`, `confirm` ou atributo `title`. O elemento HTML `<title>` nomeia a página e não é tooltip. `tokens.css` estiliza a barra de rolagem. |
| C11 — Rótulo minúsculo em caixa alta sobre todo bloco | PASSA | Capturas de entrada: um título principal, modelo e etapas; não há sucessão de rótulos técnicos em caixa alta sobre cada bloco. |
| C12 — Barra grossa colorida à esquerda de aviso | PASSA | `pf-entrada-1280-monitor.png` e `pf-entrada-1280-falha.png`: os avisos usam texto e marcador, sem faixa lateral grossa. |
| C13 — Travessão, acentos quebrados ou “?” substituindo letras | PASSA | Os quatro arquivos da peça examinados não contêm caracteres não ASCII literais; os HTML usam entidades como `&ccedil;` e `&atilde;`. As capturas mostram “Serviço”, “não respondeu”, “Ícone” e “Início” corretamente. Os `?` dos links são delimitadores de consulta. |
| C14 — Mesmo enfeite em todo painel | PASSA | A entrada contém uma janela com cantoneiras; as figuras de inspeção do ícone não repetem essas cantoneiras. Não há coleção de painéis funcionais com o mesmo enfeite. |
| C15 — Neon generalizado, varredura ou glitch | PASSA | Ausentes no CSS e nas dez capturas. |
| D — Ícone: SVG mestre e provas em 16/32/48/256 px | PASSA | `pf-icone-1280.png` e `pf-icone-1024.png`: quatro tamanhos apresentados, com amostras pequenas e ampliações separadas. Em 16 px, a silhueta hexagonal permanece distinguível. A fidelidade geométrica continua reprovada em B3. |
| D — Entrada: marca e nome | PASSA | `pf-entrada-1280-pronto.png`: marca à esquerda e nome “PREDATORFORGE” à direita, sem corte ou sobreposição nessa captura. |
| D — Entrada: modelo detectado | **REPROVA** | `pf-entrada.html`, `.model`: “Helios Neo 16 · PHN16-72” está escrito diretamente no HTML. Não existe leitura de dispositivo no código entregue. |
| D — Entrada: progresso real das etapas | **REPROVA** | `pf-entrada.html`, `layouts`, `render(state)` e chamada inicial de `render`: os estados vêm de tabelas fixas selecionadas pela URL. O clique de “Abrir mesmo assim” apenas executa `render('monitor')`. Nenhum evento real de inicialização alimenta as etapas. |
| D — Demais componentes presentes: estados e medidas | **REPROVA** | O botão de `pf-entrada-1280-falha.png` tem somente captura em repouso. Faltam provas de cursor, foco, pressionado e desabilitado; não há regra de desabilitado. A tabela de medidas não especifica o botão. Os links de navegação também não têm provas dos estados interativos. |
| D — Interruptores, perfis, painel, iluminação, sistema e FrameForge | Não se aplica | Esses componentes e telas não integram `pf-icone-entrada`. |
| E1 — Contraste AA | PASSA | Nos pares usados: papel/carvão ≈ **15,18:1**; Brasa/carvão ≈ **5,46:1**; cinza quente/fundo de tarefa ≈ **4,77:1**; contorno do botão/fundo do botão ≈ **3,25:1**. Os textos e o contorno do controle atendem aos limites indicados. |
| E2 — Foco visível em todo controle | **REPROVA** | `tokens.css` declara `:focus-visible { box-shadow:var(--focus) }`, mas nenhuma captura mostra foco nos links ou no botão. Falta prova visual obrigatória; a declaração CSS não comprova o resultado renderizado. |
| E3 — Alvo mínimo de 24 × 24 px | **REPROVA** | `pf-entrada.html`, `a`: sem `padding`, altura ou `min-height`. Os links herdam linha de **22,5 px** de `--t-body`, abaixo de 24 px. Visível na navegação de `pf-entrada-1280.png`. O botão tem `min-height:32px`. |
| E4 — Movimento reduzido | **REPROVA** | Há bloqueio de animações no `@media(prefers-reduced-motion:reduce)`, mas não foi anexada captura desse modo. Além disso, em `data-estado="inicio"` a regra que oculta `.blades` tem maior especificidade que a tentativa de mostrá-las em `html[data-mov="0"] .blades`; o link “Sem movimento” não equivale integralmente à preferência do sistema. |
| E5 — Layout em três larguras e com texto longo | **REPROVA** | A entrada tem capturas normais em 1024/1280/1440 sem corte aparente. Faltam **ícone em 1440** e **capturas com texto longo**. O código possui `texto=longo`, mas isso não prova o resultado; a janela mantém altura fixa e recorte por `clip-path`. |
| E6 — Português brasileiro | PASSA | Nas capturas, os rótulos e mensagens estão em português com acentos corretos. “Firmware” é termo técnico; “PredatorForge” e o nome do modelo são nomes próprios. |
| E7 — Estado nunca comunicado só por cor | PASSA | Nas capturas `inicio`, `meio`, `pronto`, `monitor` e `falha`, as etapas têm palavras explícitas: “pendente”, “lendo”, “feito”, “ausente” e “falhou”. Monitor e falha incluem explicação textual. |

VEREDITO: REPROVADO

1. **Restaurar a geometria aprovada em `assets/pf-icone-pequeno.svg`.** Usar os caminhos originais com transformação uniforme; remover a reconstrução independente das pás e do hexágono. Reapresentar as provas em 16 e 32 px.

2. **Eliminar as cores fora da paleta em ambos os HTML.** Substituir os fundos `#2B2B2B`, `#F3F3F3` e `#000` por tokens aprovados. Qualquer ampliação da paleta precisa constar da regra aprovada, não de uma observação escrita na própria peça.

3. **Centralizar os valores visuais em `tokens.css`.** Remover cores literais dos SVG e dimensões de apresentação soltas no HTML; separar coordenadas geométricas permitidas de cores, medidas de exibição e espessuras sujeitas a B5.

4. **Aplicar a assinatura de forma na entrada.** Corrigir os cantos não chanfrados de `.janela`/`.face` e desenhar o botão “Abrir mesmo assim” com chanfros e raios dos tokens.

5. **Entregar prova de modelo detectado e progresso real.** Substituir `.model` e os estados fixos de `layouts` por dados e eventos da inicialização, ou apresentar a implementação integrada correspondente com evidência. As URLs de demonstração podem permanecer como ferramentas de inspeção, mas não comprovam esses requisitos.

6. **Completar a especificação do botão e da navegação.** Incluir estados de cursor, foco, pressionado e desabilitado, com capturas e medidas do botão. Mostrar o anel duplo de foco renderizado em cada tipo de controle.

7. **Aumentar os alvos dos links de prova.** Definir em `nav a` área clicável mínima de 24 × 24 px usando tokens, preservando a separação entre os links.

8. **Corrigir e comprovar movimento reduzido.** Resolver a especificidade de `.blades` no estado inicial com `mov=0`; anexar captura com `prefers-reduced-motion: reduce` e evidência de que a animação permanece parada.

9. **Completar as capturas obrigatórias de layout.** Anexar o ícone em 1440 px e provas com texto longo, incluindo o estado de falha com mensagem e botão, nas larguras exigidas.