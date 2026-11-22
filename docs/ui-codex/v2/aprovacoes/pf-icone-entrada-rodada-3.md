# Revisao: pf-icone-entrada, rodada 3

Revisor: sessao Codex separada, somente leitura. Arquivos: rascunhos/pf-icone.html rascunhos/pf-entrada.html assets/pf-icone-mestre.svg assets/pf-icone-pequeno.svg assets/pf-icone-mono-claro.svg assets/pf-icone-mono-escuro.svg gerar-icones.mjs
Capturas: pf-icone-1024.png pf-icone-1280.png pf-icone-1440.png pf-entrada-1024.png pf-entrada-1280.png pf-entrada-1440.png pf-entrada-1024-falha-longo.png pf-entrada-1280-falha-longo.png pf-entrada-1440-falha-longo.png pf-entrada-1280-longo.png pf-entrada-1440-longo.png pf-entrada-1280-inicio.png pf-entrada-1280-meio.png pf-entrada-1280-pronto.png pf-entrada-1280-monitor.png pf-entrada-1280-falha.png pf-entrada-1280-inicio-mov0.png pf-entrada-1280-inicio-rm.png 

| criterio | PASSA/REPROVA | evidencia |
|---|---|---|
| A1 — Interruptor físico | PASSA | Não se aplica: não há liga/desliga. Os quadrados `.dot` em `rascunhos/pf-entrada.html:2,55` são indicadores de etapas, sem interação. |
| A2 — Gamer marcante | PASSA | `pf-entrada-1280-meio.png`, janela: chanfros de assinatura, mostrador de cinco segmentos ligado às etapas e indicadores de estado junto aos nomes. Os três recursos têm função identificável. |
| A3 — Não reutilizar padrões antigos proibidos | PASSA | `pf-entrada-1280.png`, janela inteira: composição com marca hexagonal, lista de etapas e régua segmentada; não reaparecem bolinha com barra contínua, lingueta laranja, título com `//`, checkbox interativo ou aviso com faixa lateral. |
| A4 — Perfis de ventoinha | PASSA | Não se aplica: esta peça não contém perfis ou editor de curva. |
| A5 — Ícone e entrada construídos sobre a marca aprovada | PASSA | `assets/pf-icone-mestre.svg:1` conserva o caminho aprovado com escala uniforme. `rascunhos/pf-entrada.html:23` conserva os pontos e arcos da porca e das três pás. |
| B1 — Paleta aprovada | PASSA | SVG usam carvão, Brasa e papel. Entrada usa `--danger` e `--warn` somente em estados. `--stage`, `--proof-mid` e `--proof-light` aparecem nos contextos de captura autorizados por F1. |
| B2 — Chakra Petch local | PASSA | `tokens.css:6–9` declara quatro TTF locais, presentes em `fonts/`. Tipografia aplicada nas capturas de ícone e entrada; nenhum carregamento de fonte de rede nos arquivos examinados. |
| B3 — Geometria da marca | PASSA | Os caminhos dos quatro SVG correspondem a `assets/marca-predatorforge-aprovada.svg:3`. Mestre e pequeno são idênticos; monocromáticos preservam caminho e transformação. |
| B4 — Chanfros e raios pequenos | PASSA | `pf-entrada-1280-falha.png`, contorno da janela e botão: cortes superior esquerdo e inferior direito, com raios pequenos nos outros cantos. Implementação em `.window-skin`, `.face-skin` e `button::before/::after`, linhas 4–6 e 12–13. |
| B5 — Valores visuais derivados de tokens | PASSA | `pf-icone.html:2` usa `--ico-16/24/32/48/128/256`, definidos em `tokens.css:115`. `gerar-icones.mjs:8–23` lê as cores dos tokens. Comparação em memória, interceptando a escrita, confirmou os quatro SVG **idênticos** à saída do gerador. Os `128px` de `transform-origin` em `pf-entrada.html:2` são coordenadas do centro do SVG de 256 unidades, abrangidas pela exceção de coordenadas SVG. |
| C1 — Emoji ou dingbat | PASSA | Marca em caminhos SVG; indicadores e cantoneiras em CSS. Busca nos arquivos da peça não encontrou caracteres não ASCII literais, emoji ou dingbat. |
| C2 — Cartões idênticos em grade uniforme | PASSA | `pf-icone-1280.png`: figuras repetidas são provas comparativas de tamanho e fundo. A janela de entrada não contém grade de cartões funcionais repetidos. |
| C3 — Pílula deslizante | PASSA | Ausente nos dois HTML e nas capturas. |
| C4 — Degradê decorativo | PASSA | Estilos dos dois HTML usam fundos sólidos; não há declaração de gradiente. |
| C5 — Vidro ou transparência decorativa | PASSA | Ausentes `backdrop-filter` e superfícies com transparência decorativa nos estilos examinados. |
| C6 — Ícone genérico de biblioteca ou quadradinho tingido | PASSA | Os quatro SVG usam a marca aprovada, sem biblioteca. `pf-icone-1280.png`, provas de 256 px: base carvão chanfrada, sem recipiente colorido de ícone genérico. |
| C7 — Sombra difusa em repouso | PASSA | `pf-entrada.html:13–18`: relevo interno e foco duplo sem desfoque. Capturas de repouso não mostram sombra difusa. |
| C8 — Preenchimento ou números sem origem declarada | PASSA | `pf-entrada.html:24–32` concentra modelo, versão, etapas e mensagens em `DADOS_EXEMPLO`. Nota fora da janela identifica os dados como exemplo. Aplicados F2 e F7. |
| C9 — Tudo centralizado | PASSA | `pf-entrada-1280.png`: palco centraliza a janela; conteúdo interno tem marca à esquerda e coluna textual alinhada à esquerda. Folha do ícone também começa à esquerda. |
| C10 — Controles e tooltip nativos visíveis | PASSA | Botão e links têm aparência própria em `pf-entrada.html:11–18`. Não há `select`, checkbox, radio, range, atributo `title`, `alert` ou `confirm`. `<title>` é título do documento. Rolagem recebe estilos em `tokens.css:138–143`. |
| C11 — Rótulo minúsculo em caixa alta sobre todo bloco | PASSA | Capturas da entrada: apenas nome principal em caixa alta; modelo e etapas em escrita corrente. Não há repetição do padrão proibido. |
| C12 — Barra colorida grossa lateral | PASSA | `pf-entrada-1280-monitor.png` e `pf-entrada-1280-falha.png`, mensagens: marcador pequeno e texto, sem faixa grossa lateral. |
| C13 — Travessão e caracteres quebrados | PASSA | Busca nos dois HTML, gerador e SVG não encontrou caracteres não ASCII literais. Entidades HTML e escapes JavaScript produzem “Serviço”, “Inicialização”, “Ícone” e “Início” corretamente nas capturas. Os `?` do código pertencem a URLs, operadores e documentação. |
| C14 — Mesmo enfeite em todo painel | PASSA | Há uma janela com cantoneiras. As figuras de prova do ícone não repetem esse tratamento como coleção de painéis funcionais. |
| C15 — Neon generalizado, varredura ou glitch | PASSA | Ausentes nos estilos e nas 18 capturas anexadas. |
| D — Ícone: SVG mestre e 16/32/48/256 px | PASSA | `pf-icone-1024.png`, `pf-icone-1280.png` e `pf-icone-1440.png`: os quatro tamanhos aparecem. Nas amostras reais de 16 px, a silhueta hexagonal e os recortes da ventoinha permanecem distinguíveis. |
| D — Entrada: marca e nome | PASSA | `pf-entrada-1280-pronto.png`, parte superior: marca e nome completos, sem corte ou colisão. |
| D — Entrada: modelo detectado, conforme F2 | PASSA | `.model` recebe o modelo do objeto de exemplo em `pf-entrada.html:38`. A identificação externa deixa explícito o caráter demonstrativo, conforme F2. |
| D — Entrada: progresso por `aoEvento` | PASSA | `pf-entrada.html:40–48` documenta e expõe `aoEvento(etapa, resultado)`; `render()` atualiza lista e segmentos nas linhas 49–63. URLs reproduzem eventos nas linhas 66–67. Não há temporizador concluindo etapas. Capturas `inicio`, `meio` e `pronto` mostram resultados distintos. |
| D — Aplicação de botão, navegação e erro | PASSA | `pf-entrada-1280-falha.png`: motivo e ação visíveis. Região inferior apresenta repouso, cursor, foco, pressionado e desabilitado. Linhas 69–72 emitem o pedido ao hospedeiro e demonstram a abertura em modo monitor. Aplicado F6. |
| D — Demais componentes e telas | PASSA | Não se aplica: interruptor, slider, seletor, campo, tooltip, barra de título de aplicativo, perfis, painel, iluminação, sistema e FrameForge não integram esta peça. |
| E1 — Contraste AA | PASSA | Cálculo sobre os valores efetivos: papel/carvão **15,18:1**; cinza/carvão **6,35:1**; Brasa/carvão **5,46:1**; perigo/carvão **6,74:1**; aviso/carvão **10,25:1**; contorno/face do botão **3,25:1**; cinza/fundo de tarefa **4,77:1**. Correspondem aos textos e controles nas capturas. Aplicada a isenção F9 ao contorno desabilitado. |
| E2 — Foco visível | PASSA | `pf-entrada-1280.png`, provas de ação e navegação: anéis duplos completos nos itens “Foco”. `pf-entrada.html:16,18` usa `--focus`; o recorte do botão está nas camadas visuais, sem cortar o anel. |
| E3 — Alvo mínimo 24 × 24 px | PASSA | `pf-entrada.html:11` define mínimo de 48 px para botão; linha 17 define mínimos de 24 px e padding adicional nos links. |
| E4 — Movimento reduzido | PASSA | `pf-entrada-1280-inicio-mov0.png` e `pf-entrada-1280-inicio-rm.png`: marca completa e estado legível. Regras das linhas 20–22 desativam animações e transições, incluindo pseudo-elementos, e removem a transformação do rotor. |
| E5 — Layout nas três larguras, inclusive texto longo | PASSA | Capturas normais de ícone e entrada cobrem 1024/1280/1440. `pf-entrada-1024-falha-longo.png`, `pf-entrada-1280-falha-longo.png` e `pf-entrada-1440-falha-longo.png` mostram mensagem, botão e rodapé completos. Não há corte, sobreposição ou estouro horizontal visível. A quebra da prova de 32 px do ícone em 1024 mantém os elementos íntegros. |
| E6 — Português brasileiro | PASSA | Capturas de falha e monitor apresentam frases em português com acentuação correta. Mensagem longa identifica o serviço e explica a alternativa de abertura em modo monitor. |
| E7 — Estado não comunicado só por cor | PASSA | Capturas `inicio`, `meio`, `pronto`, `monitor` e `falha`: estados acompanham palavras “pendente”, “lendo”, “feito”, “ausente” e “falhou”. Falha e monitor também têm explicação textual. |
| Rodada 2 — Correção 1: derivação das cores dos SVG | PASSA | `gerar-icones.mjs:8–23` deriva os preenchimentos de `tokens.css`. Os quatro arquivos entregues coincidem com a saída calculada. Os hexadecimais gerados atendem ao registro explícito da direção para `--makeicon`. |
| Rodada 2 — Correção 2: remover medidas locais | PASSA | `pf-icone.html:2` não declara mais `--show-*`; dimensões referenciam os tokens `--ico-*` de `tokens.css:115`. |
| Rodada 2 — Correção 3: falha longa em 1280 e 1440 | PASSA | `pf-entrada-1280-falha-longo.png` e `pf-entrada-1440-falha-longo.png`, janela inteira: mensagem longa, ação e rodapé visíveis, sem colisão. |

VEREDITO: APROVADO

1. Nenhuma correção obrigatória identificada nesta rodada.