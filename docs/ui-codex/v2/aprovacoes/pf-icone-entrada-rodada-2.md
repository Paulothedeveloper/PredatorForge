# Revisao: pf-icone-entrada, rodada 2

Revisor: sessao Codex separada, somente leitura. Arquivos: rascunhos/pf-icone.html rascunhos/pf-entrada.html assets/pf-icone-mestre.svg assets/pf-icone-pequeno.svg assets/pf-icone-mono-claro.svg assets/pf-icone-mono-escuro.svg
Capturas: pf-icone-1024.png pf-icone-1280.png pf-icone-1440.png pf-entrada-1024.png pf-entrada-1280.png pf-entrada-1440.png pf-entrada-1280-inicio.png pf-entrada-1280-meio.png pf-entrada-1280-pronto.png pf-entrada-1280-monitor.png pf-entrada-1280-falha.png pf-entrada-1024-falha-longo.png pf-entrada-1280-longo.png pf-entrada-1280-inicio-mov0.png pf-entrada-1280-inicio-rm.png 

| criterio | PASSA/REPROVA | evidencia |
|---|---|---|
| A1 — Interruptor | PASSA | Não se aplica: não há liga/desliga. Os quadrados `.dot` de `pf-entrada.html:2` são indicadores sem interação. |
| A2 — Gamer marcante | PASSA | `pf-entrada-1280-meio.png`, janela e rodapé: chanfros, mostrador de cinco segmentos correspondente às etapas e indicadores de estado junto aos itens. |
| A3 — Não reutilizar os padrões antigos proibidos | PASSA | Capturas da entrada: não reaparecem splash com bolinha + nome + barra, lingueta laranja, títulos com `//`, checkbox laranja ou aviso com faixa lateral. |
| A4 — Perfis de ventoinha | PASSA | Não se aplica: não há seleção de perfil nem editor de curva nesta peça. |
| A5 — Ícone e entrada sobre a marca aprovada | PASSA | `pf-icone-pequeno.svg:1` preserva o caminho aprovado com transformação uniforme; a entrada usa os mesmos pontos e arcos em `pf-entrada.html:23`. |
| B1 — Paleta aprovada | PASSA | As cores dos SVG pertencem à paleta. `pf-icone.html:2` usa `--stage`, `--proof-mid` e `--proof-light` nos fundos de prova; `.palco` usa `--stage` na entrada, conforme F1. A origem dos valores permanece reprovada em B5. |
| B2 — Chakra Petch local | PASSA | `tokens.css` declara quatro fontes locais; os quatro TTF existem em `fonts/`. Os HTML usam os tokens tipográficos, sem CDN ou fonte de rede. As capturas mostram a família aplicada. |
| B3 — Geometria aprovada | PASSA | O caminho composto nos quatro SVG corresponde ao de `marca-predatorforge-aprovada.svg:3`. Mestre e pequeno têm o mesmo conteúdo; a transformação `translate(...) scale(.8846153846)` é uniforme. |
| B4 — Chanfros e raios pequenos | PASSA | `pf-entrada.html:4–6` aplica `--clip-l` e `--r-panel` nas camadas visuais; linhas 11–13 aplicam `--clip-s` e `--r-control` ao botão. Visível em `pf-entrada-1280-falha.png`, janela e botão. |
| B5 — Todos os valores visuais vêm de tokens.css | **REPROVA** | `pf-icone.html:2` cria medidas locais `--show-16:16px` até `--show-256:256px`; elas não vêm de `tokens.css`. Os quatro SVG, linha 1, contêm `fill="#121110"`, `fill="#F2542D"` ou `fill="#ECE6DA"`. A exceção de coordenadas SVG não autoriza cores literais. |
| C1 — Emoji ou dingbat | PASSA | Marca desenhada em caminhos SVG; indicadores e cantoneiras em CSS. Nenhum emoji ou dingbat nos seis arquivos da peça. |
| C2 — Cartões idênticos em grade uniforme | PASSA | As figuras de `pf-icone-1280.png` são provas comparativas de fundo e tamanho. A entrada não apresenta grade de cartões funcionais repetidos. |
| C3 — Pílula deslizante | PASSA | Ausente no código e nas capturas. |
| C4 — Degradê decorativo | PASSA | Não há gradientes nos arquivos examinados; os fundos das capturas são sólidos. |
| C5 — Vidro ou transparência decorativa | PASSA | Não há `backdrop-filter` nem superfícies translúcidas decorativas nos HTML. |
| C6 — Ícone genérico de biblioteca | PASSA | O símbolo usa a marca aprovada, sem biblioteca de ícones. O ladrilho do ícone é carvão chanfrado, não um quadradinho tingido de biblioteca. |
| C7 — Sombra difusa em repouso | PASSA | `pf-entrada.html:11–16`: botão usa relevo interno e foco sem difusão; não há sombra difusa de repouso nas capturas. |
| C8 — Dados inventados ou preenchimento | PASSA | `pf-entrada.html:24–32` concentra modelo, versão, etapas, mensagens e estados de captura em `DADOS_EXEMPLO`. A nota externa identifica os dados como exemplo. Aplicado o esclarecimento F2. |
| C9 — Tudo centralizado | PASSA | `pf-entrada-1280.png`: centralização da janela no palco, mas composição interna assimétrica, marca à esquerda e texto alinhado à esquerda. |
| C10 — Controle ou tooltip nativo visível | PASSA | Botão e links têm aparência própria em `pf-entrada.html:11–18`. Ausentes `select`, checkbox, radio, range, `alert`, `confirm` e atributo `title`. O elemento `<title>` da página não é tooltip. A barra de rolagem tem regras próprias em `tokens.css`. |
| C11 — Rótulos minúsculos em caixa alta sobre todo bloco | PASSA | Capturas da entrada mostram um nome principal e etapas em escrita corrente, sem repetição do padrão proibido. |
| C12 — Barra grossa lateral em aviso | PASSA | `pf-entrada-1280-monitor.png` e `pf-entrada-1280-falha.png`, mensagens: texto e marcador pequeno, sem faixa lateral grossa. |
| C13 — Travessão, caracteres e acentos quebrados | PASSA | A busca nos seis arquivos não encontrou caracteres não ASCII literais. Acentos usam entidades HTML ou escapes JavaScript. Capturas mostram “Serviço”, “Inicialização”, “Ícone” e “Início” corretamente. Os `?` encontrados são sintaxe de URL, operador ou documentação. |
| C14 — Mesmo enfeite em todo painel | PASSA | Há uma janela com cantoneiras. As figuras de prova do ícone não repetem esse tratamento como coleção de painéis funcionais. |
| C15 — Neon, varredura ou glitch | PASSA | Ausentes nos arquivos e nas capturas anexadas. |
| D — Ícone: mestre e 16/32/48/256 px | PASSA | `pf-icone-1024.png`, `pf-icone-1280.png` e `pf-icone-1440.png`: os quatro tamanhos estão apresentados. Nas amostras reais de 16 px, a silhueta hexagonal continua distinguível. |
| D — Entrada: marca e nome | PASSA | `pf-entrada-1280-pronto.png`, região superior da janela: marca e nome visíveis, sem corte ou sobreposição. |
| D — Entrada: modelo detectado, conforme F2 | PASSA | `.model` recebe o modelo de `DADOS_EXEMPLO` em `pf-entrada.html:38`; a especificação identifica o caráter demonstrativo fora da janela. F2 dispensa leitura de hardware nesta peça estática. |
| D — Entrada: progresso real, conforme F2 | PASSA | `pf-entrada.html:40–48` documenta e expõe `aoEvento(etapa, resultado)`. As URLs reproduzem eventos por essa função nas linhas 66–67. Não há temporizador concluindo etapas. |
| D — Aplicação do botão, navegação e erro | PASSA | `pf-entrada-1280-falha.png`: erro com motivo e ação. Na região de especificação, há provas de repouso, cursor, foco, pressionado e desabilitado. `pf-entrada.html:69–72` emite o pedido ao hospedeiro e demonstra a passagem para monitor. Aplicado F6. |
| D — Outros componentes e telas | PASSA | Não se aplica: interruptor, slider, seletor, campo, tooltip, barra de título de aplicativo, perfis, painel, iluminação, sistema e FrameForge não integram esta peça. |
| E1 — Contraste AA | PASSA | Pares usados: papel/carvão ≈ **15,18:1**; Brasa/carvão ≈ **5,46:1**; cinza quente/fundo de tarefa ≈ **4,77:1**; contorno do botão/face ≈ **3,25:1**. `pf-entrada-1280-meio.png` e `pf-entrada-1280-falha.png` mostram textos e controles sobre os fundos correspondentes. A isenção de desabilitado segue F9. |
| E2 — Foco visível | PASSA | `pf-entrada-1280.png`, provas de ação e navegação: anéis duplos visíveis e sem corte nos itens “Foco”. `pf-entrada.html:16,18` aplica `--focus`; as camadas recortadas ficam nos pseudo-elementos do botão. |
| E3 — Alvo mínimo 24 × 24 px | PASSA | `pf-entrada.html:11` define botão com mínimo de `--s-7` = 48 px; linha 17 define links com mínimos de `--s-5` = 24 px e padding adicional. |
| E4 — Movimento reduzido | PASSA | `pf-entrada-1280-inicio-mov0.png` e `pf-entrada-1280-inicio-rm.png`: marca completa e estado legível. `pf-entrada.html:20–22` desativa animações e transições, incluindo pseudo-elementos, e mantém rotor/pás na posição estática. |
| E5 — Layout nas três larguras, inclusive texto longo | **REPROVA** | As capturas normais cobrem 1024/1280/1440 para ambas as folhas, sem corte ou sobreposição aparente. `pf-entrada-1024-falha-longo.png` prova falha longa somente em 1024. `pf-entrada-1280-longo.png` mostra texto longo no início, sem mensagem de falha nem botão. Falta falha longa em **1280 e 1440**, e falta qualquer prova de texto longo em 1440. |
| E6 — Português brasileiro | PASSA | Capturas de falha, monitor e texto longo apresentam frases em português com acentuação correta. Nomes de produto e termos técnicos não configuram erro de idioma. |
| E7 — Estado não depende só de cor | PASSA | Capturas `inicio`, `meio`, `pronto`, `monitor` e `falha`: “pendente”, “lendo”, “feito”, “ausente” e “falhou” acompanham os marcadores. Falha e monitor têm explicação textual. |
| F1 — Tokens e fundos de prova | **REPROVA** | Os novos tokens de fundo foram usados nos contextos permitidos. Entretanto, F1 mantém B5 integralmente: medidas locais em `pf-icone.html:2` e cores literais nos quatro SVG continuam fora de `tokens.css`. |
| F2 — Contrato da demonstração estática | PASSA | Objeto único no topo do script, dados identificados como exemplo, `aoEvento` documentado e ausência de conclusão por timer: `pf-entrada.html:24–48,66–67`. |
| F3 — A2 avaliado no componente | PASSA | Na entrada em tamanho real, os três recursos funcionais estão visíveis: chanfro, segmentos e indicadores. Não depende da grade de construção da folha de ícone. |
| F4 — Exemplos plausíveis e confirmação simulada | PASSA | Modelo, etapas e mensagens em `DADOS_EXEMPLO` são plausíveis; não há “lorem”, “teste” ou repetição artificial. Não se aplica a exigência de “simulado” em confirmação: não há diálogo de confirmação nesta peça. |
| F5 — Mesma geometria em todos os tamanhos | PASSA | Mestre e pequeno são idênticos; monocromáticos preservam o caminho e a mesma transformação uniforme. `pf-icone-1280.png`, linhas de 16 e 32 px, corresponde aos arquivos corrigidos. |
| F6 — Componentes aplicados em tela | PASSA | Avaliada a aplicação do botão, links e erro. Não se exige nesta entrada a folha completa dos componentes ausentes. As provas adicionais estão fora da janela do programa. |
| F7 — Identificação externa de dados de exemplo | PASSA | `pf-entrada.html:23`, início de `.spec`, e capturas abaixo do palco: “Peça de especificação: dados de exemplo; o aplicativo injeta os eventos reais.” Para modelo e etapas desta entrada, atende ao esclarecimento específico F2. Não há telemetria oscilante. |
| F8 — Lâminas de perfil | PASSA | Não se aplica: não há lâminas de perfil. |
| F9 — Contraste de desabilitado | PASSA | `pf-entrada-1280.png`, última prova de botão e navegação: texto em `--muted` permanece legível. Não foi exigido contraste de contorno de controle desabilitado. |
| Rodada 1 — Correção 1: geometria pequena | PASSA | `pf-icone-pequeno.svg:1` agora coincide com o mestre; removida a reconstrução independente dos arcos. |
| Rodada 1 — Correção 2: fundos fora da paleta | PASSA | Fundos agora referenciam os tokens autorizados por F1, em `pf-icone.html:2` e `.palco` de `pf-entrada.html:2`. |
| Rodada 1 — Correção 3: centralizar valores visuais | **REPROVA** | Persistem cores literais nos quatro SVG e medidas locais `--show-*` em `pf-icone.html:2`. Correção incompleta. |
| Rodada 1 — Correção 4: assinatura de forma | PASSA | Camadas visuais da janela e botão usam os chanfros e raios dos tokens; visível em `pf-entrada-1280-falha.png`. |
| Rodada 1 — Correção 5: modelo e eventos | PASSA | Atendida segundo a regra nova F2: `DADOS_EXEMPLO`, identificação externa e `aoEvento`, sem timer. |
| Rodada 1 — Correção 6: estados e foco | PASSA | Capturas de entrada incluem provas dos cinco estados para botão e links, com foco duplo renderizado e medidas na especificação. |
| Rodada 1 — Correção 7: alvos dos links | PASSA | `nav a`, `pf-entrada.html:17`: mínimo de 24 × 24 px e padding em tokens. |
| Rodada 1 — Correção 8: movimento reduzido | PASSA | Regras de especificidade corrigidas em `pf-entrada.html:20–22`; anexadas as capturas `inicio-mov0` e `inicio-rm`, com marca completa. |
| Rodada 1 — Correção 9: capturas de layout | **REPROVA** | Ícone em 1440 foi anexado. A cobertura de texto longo continua incompleta: faltam falha longa em 1280 e 1440. |

VEREDITO: REPROVADO

1. **Remover as cores literais dos quatro SVG de ícone.** Em `assets/pf-icone-mestre.svg`, `assets/pf-icone-pequeno.svg`, `assets/pf-icone-mono-claro.svg` e `assets/pf-icone-mono-escuro.svg`, fazer as cores derivarem de `tokens.css` por um mecanismo que funcione no uso efetivo dos arquivos. Variáveis do documento HTML não atravessam automaticamente um SVG carregado por `<img>`. Preservar os caminhos e a escala uniforme.

2. **Remover as medidas locais da folha do ícone.** Em `rascunhos/pf-icone.html:2`, substituir `--show-16` a `--show-256` por referências ou cálculos sobre tokens existentes, ou obter a inclusão desses tamanhos em `tokens.css` pela direção. Declarar um valor em `:root` no HTML não atende B5.

3. **Completar a prova de layout com falha longa.** Anexar capturas de `pf-entrada.html?estado=falha&texto=longo&mov=0` em **1280 e 1440 px**, mostrando a janela inteira, mensagem, botão e rodapé. A captura `pf-entrada-1280-longo.png` não substitui essa prova porque está no estado inicial.