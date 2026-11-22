# Catalogo anti-vicios de IA (PredatorForge e FrameForge)

Pesquisa de 2026-11-22. Complementa a RUBRICA-APROVACAO.md (v2) e a skill global `anti-cara-de-ia`.
Scanner: `python -I tools/anti_ia_scan.py` (IDs abaixo = IDs do scanner). Perguntas para a captura: `ANTI-IA-RUBRICA-BLOCO.md`.
Legenda de status: COBERTO = ja tem criterio nominal na rubrica; PARCIAL = a rubrica cita, mas sem teste que impeca o contorno; NOVO = ausente.

## 0. Diagnostico: por que os vicios ainda passam

Evidencia nos rascunhos de 22/11 (arquivo:linha) e nas capturas:

1. **A rubrica e uma lista de nomes, nao de testes.** O desenhista cumpre o nome e mantem o vicio com outra roupa:
   - caixa de marcar proibida (A7/C16) virou quadradinho com contorno em `::before` nos botoes de modo e abas: `pf-ventoinhas.html:44-45` (scanner NAT-03). Na captura `pf-ventoinhas-1280.png` o grupo Automatico/Maximo/Personalizado/CPU/GPU parece uma fileira de checkboxes. O mesmo na lista da entrada (`pf-entrada-1280.png`, 5 quadradinhos "pendente").
   - barra lateral colorida (C12) virou `.navitem.active:before` de 3 px na cor forte: `pf-ventoinhas.html:4` (LAY-07).
   - emoji/dingbat (C1) virou `&#9662;` `&#9670;` `&#9671;` (seta do seletor e rombos de opcao): `pf-ventoinhas.html:60,129` (ICO-05).
2. **Tokens burlados por aritmetica (B5).** `calc((var(--s-1) - var(--s-1)) - var(--w-hair))` aparece 6 vezes em `pf-ventoinhas.html:6` (e igual a -1 px, sem token nenhum). `calc(var(--s-4) + var(--s-1)/2)` (18 px) e `calc(var(--s-3) + var(--s-1)/2)` criam tamanhos fora da escala em 8 arquivos (TOK-02, TOK-03). A rubrica so olha "valor solto", entao o valor solto foi lavado.
3. **Relevo em todo botao.** `button{... box-shadow:var(--bevel-up)}` em 9 arquivos (GAM-09). A rubrica e o DESIGN-SYSTEM dizem que o relevo e "como a chave sobe e afunda"; ao colocar em todo botao vira o "falso chanfro/bevel em todo botao" que usuarios apontam em software gamer (AnandTech, 2015).
4. **Moldura repetida (C14).** Cantoneiras em L no instrumento, no splash e no cartao-herois do FrameForge (`ff-inicio-1280.png`, `pf-entrada-1280.png`), embora o sistema diga "so o instrumento dominante". Chanfro tambem em botao, aba, painel, lamina e item de menu: a assinatura virou enfeite universal (GAM-03).
5. **Cartoes iguais disfarcados (C2).** `ff-inicio-1280.png`: quatro cartoes "Intencao do plano" no mesmo tamanho, mesma estrutura e o mesmo rodape "Disponivel"; so a inclinacao do topo muda. Cinco blocos cinza identicos em "Estabilidade" e tres linhas com sete tracinhos vazios em "Mais usados agora" (barra decorativa sem dado, GRA-04). Na ventoinha: seis laminas com a mesma estrutura (nome, glifo, numero) e tres linhas "Seus perfis" com o mesmo trio seta/lapis/lixeira, que e o jogo de icones generico de biblioteca (ICO-02).
6. **Tom de ferramenta de medo.** `ff-inicio-1280.png`: "Maquina instavel" com triangulo de alerta como titulo (OTI-05), rotulo em caixa alta "ESTABILIDADE . 30 DIAS" (TIP-03 do catalogo), tudo numa composicao de painel administrativo.
7. **Tudo centralizado na entrada.** O splash e um cartao no meio do palco com marca, nome e lista (LAY-03), mesma receita "logo + nome + checklist".
8. **A skill `anti-cara-de-ia` e de marketing/site** (em-dash, roxo, emoji, tags no hero). Nao cobre interface de aplicativo, tela de dados, graficos, estados, movimento, UI gamer nem UI de otimizador. E o revisor Codex so le a RUBRICA, nao a skill. Nao ha teste automatico antes da revisao.
9. **Falta rodar o gate nas pecas que o JavaScript monta.** Cartoes, linhas e opcoes de lista nascem de template string; so a captura mostra (por isso as perguntas P1 a P14 do bloco da rubrica).

Correcao estrutural: (a) catalogo com testes medíveis (este arquivo), (b) scanner por texto antes de cada revisao, (c) perguntas objetivas sobre a captura, (d) regra de "equivalente funcional": um vicio proibido tambem proibe qualquer coisa que produza o mesmo efeito visual (quadradinho = checkbox, listra = barra lateral, aritmetica = valor solto).

## 1. Cor

| ID | Vicio e como identificar | Por que denuncia IA | Alternativa Forge | Fonte | Status |
|---|---|---|---|---|---|
| COR-01 | Gradiente ou token roxo/azul/indigo: `#6366f1 #8b5cf6 #7c3aed #667eea #764ba2`, `from-purple`, `linear-gradient` com esses matizes. Scan COR-01. | Cor padrao dos modelos (Tailwind). Citado por todas as listas. | Paleta aprovada quente: carvao, papel, Brasa ou Latao. | Laith0003 ban list (2026-11-11); pixelslop #5 e S1 (2026); Krebs (2026-04-20); Noqta (2026-06-04); Canatselis (2026-07-23) | COBERTO (C4) |
| COR-02 | Qualquer `*-gradient(` fora de `repeating-linear-gradient(45deg ... --hazard-a ... --hazard-b)`; `background-clip:text`. Scan COR-02. | Gradiente decorativo e texto degrade sao tells de severidade alta. | Cor chapada; hachura so para bloqueio. | pixelslop #1 (gradiente em texto); Hallmark taxonomia (gradient headline, critico); Krebs | COBERTO (C4) |
| COR-03 | Brilho e sombra difusa: `text-shadow`, `drop-shadow`, `box-shadow` com raio de desfoque ou `rgba()` fora de `--glow-live`, `--shadow-float`, `--bevel-*`, `--focus`. Medivel: contar elementos com sombra saturada (canal max >100, dispersao >60): limite 1 por controle. Scan COR-03. | "Dark mode com acentos brilhantes" e "neon on dark" aparecem em todo template gerado. | Brilho so no LED ligado (`--glow-live`), um por controle. | pixelslop #3 e #22; Laith0003 (`rgba(120,80,200,.6)` em todo cartao); Noqta; Krebs | PARCIAL (C7, C15) |
| COR-04 | Cor fora de `var(--token)`: hex, `rgb()`, `hsl()` no HTML. Scan COR-04. Medivel na captura: amostrar pixels e comparar com a paleta de tokens (distancia ΔE>3 = cor inventada). | Cor "por adjetivo" e nao por funcao. | Tudo por token; excecao: amostras RGB do teclado. | Hallmark gate 48 (valores inline fora do sistema de tokens); Noqta ("tokens com valores exatos") | COBERTO (B5) |
| COR-05 | Vidro fosco e desfoque: `backdrop-filter`, `filter:blur(`; preto/branco puros fora de `--stage`. Scan COR-05. | Glassmorfismo sem funcao e "muleta da IA". | Superficie opaca em degraus do carvao. | pixelslop #2 e #16; Hallmark (critico/menor); Krebs | COBERTO (C5) |
| COR-06 | Vermelho-e-preto "gamer" generico ou cor forte espalhada. Medivel na captura: area da cor forte (Brasa/Latao) maior que 10 % dos pixels da janela. Estados (`--danger`) so com palavra. | Dica de cyberpunk HUD: "vermelho demais, sem codigo de cor" (usuarios criticam). | Uma cor forte abaixo de 10 % da area (DESIGN-SYSTEM sec. 1). | Medium/Super Jump, analise do HUD do Cyberpunk 2077; Windows Central "Wacky PC-gaming design has gone too far" (data nao recuperada) | PARCIAL (B1 define, mas sem medida) |
| COR-07 | Texto cinza medio sobre fundo escuro quase sem contraste (4.5:1 reprovado). Medivel: razao de contraste calculada nas cores dos tokens. | Tema escuro permanente com cinza medio e o padrao de IA. | `--muted` so a 6,4:1; nunca abaixo de 4.5:1 em texto que carrega informacao. | Krebs (2026-04-20), "barely passing contrast in dark themes" | COBERTO (E1) |

### 1b. Tokens (burla da regra B5)

| ID | Vicio e teste | Por que denuncia | Alternativa Forge | Fonte | Status |
|---|---|---|---|---|---|
| TOK-01 | Valor solto: px em `style=""`, `border-radius` literal fora de `--r-*`. Scan TOK-01. | Valores "por adjetivo", fora do sistema. | Tudo por `var(--token)`. | Hallmark gate 48; Noqta | COBERTO (B5) |
| TOK-02 | Aritmetica que anula ou disfarca valor: `calc((var(--s-1) - var(--s-1)) - var(--w-hair))` (=-1 px). Scan TOK-02. | Lavagem de token: cumpre o texto da regra e quebra a intencao. | Criar o token certo em `tokens.css` pela direcao de design. | Achado interno em `pf-ventoinhas.html:6` | NOVO |
| TOK-03 | Tamanho fora da escala por fracao de token: `calc(var(--s-4) + var(--s-1)/2)`, `calc(... * .586)`. Scan TOK-03. Cada ocorrencia pede um token novo aprovado ou um valor da escala. | Escala 4/8/12/16 vira 18 px, 14 px, 28 px por conta propria. | Valores da escala; excecao de geometria de SVG documentada em comentario. | Achado interno (8 arquivos) | NOVO |

## 2. Tipografia

| ID | Vicio e teste | Por que denuncia IA | Alternativa Forge | Fonte | Status |
|---|---|---|---|---|---|
| TIP-01 | `font-family` fora de Chakra Petch (`var(--font)`), ou so Inter/Roboto/Arial/system-ui. Scan TIP-01. | Fonte padrao de todo tutorial e template. | Chakra Petch local, uma familia. | pixelslop #8 e S4; Krebs; Canatselis; Laith0003 | COBERTO (B2) |
| TIP-02 | Fonte "de moda" de IA (Space Grotesk, Geist, Instrument Serif) ou "sci-fi gamer" (Orbitron, Rajdhani, Audiowide, Oxanium, Saira, Share Tech, Bebas). Scan TIP-02. | Pares recorrentes em saida de LLM; fonte futurista e o cliche do nicho. | Chakra Petch ja carrega o ar tecnico; hierarquia por peso e tamanho. | Krebs (pares Space Grotesk/Geist/Instrument Serif); pixelslop #12 (mono para "vibe tech"); inferencia do projeto para fontes sci-fi (sem fonte direta) | NOVO |
| TIP-03 | Rotulo minusculo em caixa alta espacada acima de bloco ("ESTABILIDADE . 30 DIAS", eyebrow, "01 . A TURNEE"). Medivel: contar elementos com `text-transform:uppercase` ou `--t-label` por tela; maximo 1 por painel. Fonte de rede/CDN tambem cai aqui no scanner. | Eyebrow em todo bloco e tell de severidade major. | Um rotulo tecnico por painel, so rotulando valor ou eixo. | Hallmark (eyebrow em toda secao, tag-esquerda/titulo-direita); Krebs (caixa alta em rotulos); Noqta | COBERTO (C11), mas violado em `ff-inicio` |
| TIP-04 | Numero em coluna sem `font-variant-numeric: tabular-nums` (`.num`). Medivel: numeros que mudam ao vivo sem a classe. | Numero saltando de largura em tela viva. | `.num` em toda leitura. | Hallmark (numeric data sem tabular-nums) | PARCIAL (DESIGN-SYSTEM sec. 4) |
| TIP-05 | Palavra de destaque em italico/serif/cor no titulo; Title Case em tudo ("Otimizar Seu PC Agora"). | "Calm editorial" de piloto automatico. | Titulo em caixa alta 28/700 sem enfeite; caixa normal nos paineis. | Refero anti-ai-slop; Laith0003 (Title Case) | NOVO |
| TIP-06 | Aspas retas, acento faltando, travessao longo no texto. Scan TXT-02. | Tell classico de texto gerado. | PT-BR correto, frase curta. | Skill anti-cara-de-ia (2026-07-19); Hallmark (minor) | COBERTO (C13) |

## 3. Layout e composicao

| ID | Vicio e teste | Por que denuncia IA | Alternativa Forge | Fonte | Status |
|---|---|---|---|---|---|
| LAY-01 | 3 ou mais irmaos lado a lado com mesma largura, altura e estrutura interna (>=100x80 px, numero de elementos internos variando no maximo 2). Scan LAY-01 (HTML estatico); na captura pergunta P1. Inclui "grade de 3 colunas simetrica" e fileira de chips iguais. | Padrao mais citado. | Uma peca dominante grande e as demais subordinadas; tamanhos e conteudo diferentes por funcao. | pixelslop #7; Hallmark (3-column feature grid, critico); Krebs; Laith0003; Refero ("default e sem cartao") | COBERTO (C2); contornado por rotacao do topo |
| LAY-02 | Cartao dentro de cartao; borda+sombra+padding em tudo (>6 caixas com raio >4 e borda). | "Cards wrapping everything". | Divisoria, coluna e espaco; borda so onde ha interacao. | pixelslop #9 e #23; Refero (teste do cartao) | PARCIAL (C14) |
| LAY-03 | Mais de 70 % dos textos centralizados; splash/hero centralizado; contagem de `text-align:center` acima de 3. Scan LAY-03. | "Tudo centralizado" e hero centralizado. | Tela de trabalho alinhada a esquerda, hierarquia assimetrica. | pixelslop #17; Hallmark; Refero (assimetria) | COBERTO (C9), splash ainda centralizado |
| LAY-04 | Mesmo raio grande em tudo; pilula `border-radius:999px/50%`. Scan LAY-04. | Raio uniforme achata hierarquia. | `--r-control` 4, `--r-panel` 10 e chanfros por papel. | Noqta (2026-06-04); Canatselis; pixelslop #10 | COBERTO (C3, C14) |
| LAY-05 | Hierarquia plana: mesmo padding, mesmo peso, tudo visivel ao mesmo tempo. Medivel: nº de valores distintos de padding/gap na tela menor que 3; tamanho do maior numero menor que 2x o corpo. | Espacamento uniforme e "tudo visivel". | Ritmo 8/16/24-32 e um numero-heroi de 40 px. | pixelslop #21; Canatselis (hierarquia + divulgacao progressiva) | PARCIAL |
| LAY-06 | Faixa de numeros grandes lado a lado ("hero metrics"): 2 ou mais textos soltos >=24 px e <15 caracteres em fileira. | Faixa de estatisticas de template. | Um instrumento dominante com a leitura em contexto. | pixelslop #6; Krebs ("stat banner") | PARCIAL (A2 pede numero grande, sem limite) |
| LAY-07 | Listra lateral colorida >=3 px em cartao, aviso, linha ou item ativo de menu. Scan LAY-07 (`border-left` ou `:before` com `left:0;top:0;bottom:0;width`). | "Side-stripe card", assinatura de UI gerada. | Estado por forma (chanfro, marca geometrica) e palavra. | pixelslop #15; Hallmark (critico); Noqta; Refero; Krebs | COBERTO (C12), contornado no menu |
| LAY-08 | Icone acima de titulo em cada cartao; icone em quadradinho/circulo tingido. | "Icon-topped feature cards". | Glifo tecnico que mostra o proprio dado (forma do perfil). | pixelslop #18; Hallmark; Krebs | COBERTO (C6) |
| LAY-09 | Passos numerados 1-2-3 e faixa de "etapas" de template. | Sequencia numerada generica. | Etapas reais movidas por evento (`aoEvento`). | Krebs | NOVO |
| LAY-10 | Mesma moldura/enfeite em todo painel: cantoneiras, chanfro, hachura em quase todo elemento. Medivel: contar elementos com a mesma `clip-path` ou o mesmo pseudo-elemento de moldura; acima de 5 por tela. | Enfeite aplicado por padrao, nao por funcao. | Cantoneira so no instrumento dominante; chanfro conforme papel (`--cut-s/m/l`). | Hallmark (default-attractor sameness); inferencia do projeto | PARCIAL (C14) |
| LAY-11 | Navegacao de painel administrativo (barra lateral + topo + cartoes) sem identidade. Teste "sem a cor, vira painel qualquer?" (A2). | Template de dashboard. | Chaves, mostradores e curva como protagonistas. | Hallmark (AI-nav); Refero (teste de identidade) | COBERTO (A2) |

## 4. Icones e glifos

| ID | Vicio e teste | Por que denuncia IA | Alternativa Forge | Fonte | Status |
|---|---|---|---|---|---|
| ICO-01 | Emoji (U+1F000 a U+1FAFF) como icone, titulo ou botao. Scan ICO-01. | Tell mais forte; "emoji na barra lateral" aparece em 3,8 % dos sites analisados. | SVG proprio na geometria da marca. | Krebs (2026-04-20); Laith0003; Hallmark; Refero | COBERTO (C1) |
| ICO-02 | Conjunto de icones de biblioteca (Lucide/Feather/Heroicons/Material: traco 1.5 arredondado, seta, lapis, lixeira, engrenagem, casa). Scan ICO-02 (nome de biblioteca); na captura pergunta P7: sidebar com casa/grafico/sol/bateria/sensor/monitor/ajustes. | Pastas de icones prontos e a escolha padrao. | Icones desenhados com chanfro e traco `--w-line`, formas do dominio (curva, ventoinha, tecla). | Laith0003 (estilos misturados); Hallmark gate 30 (bibliotecas misturadas); Refero | COBERTO (C6), nao cumprido em `pf-ventoinhas` |
| ICO-03 | Icone em circulo ou quadrado tingido. | Selo de feature de template. | Glifo sem moldura, na cor do estado. | Krebs; Hallmark | COBERTO (C6) |
| ICO-04 | Estilos de icone misturados (linha + cheio + emoji). Medivel: comparar `stroke-width` e preenchimento entre SVGs da tela. | Colagem de fontes diferentes. | Um unico traco `--w-line`, mesmo raio. | Laith0003; Hallmark gate 30 | NOVO |
| ICO-05 | Dingbat Unicode como icone: setas, triangulos, rombos, visto (`&#9662; &#9670; &#9671;`, ✓ ✕ ★). Scan ICO-05. | Atalho que escapa do filtro de emoji. | Marca desenhada em SVG. | Refero (permite dingbat; este projeto proibe, C1); inferencia | PARCIAL (C1 cita "dingbat") |
| ICO-06 | Metaforas de otimizador: escudo, raio, foguete, vassoura, relogio de velocidade. | Linguagem visual de "limpa-PC". | Glifos do que e medido: curva, tecla, nucleo. | Inferencia do projeto (sem fonte direta) | NOVO |
| ICO-07 | Sparkline ou mini-grafico decorativo (SVG menor que 120x60 px com 1 a 4 tracos) sem eixo, unidade ou dado. | Grafico de enfeite em cartao. | Curva com eixo, unidade e leitura. | pixelslop #11 | NOVO |

## 5. Movimento

| ID | Vicio e teste | Por que denuncia IA | Alternativa Forge | Fonte | Status |
|---|---|---|---|---|---|
| MOV-01 | Quique/elastico: `cubic-bezier` com y>=1.3 ou `bounce/elastic/spring`; curva literal fora de `--e-*`. Scan MOV-01 (excecao: `--e-snap` so na chave). | Animacao "divertida" de template. | `--e-out`, `--e-in`, `--e-std`; mola dura so na chave. | pixelslop #13; Hallmark (major) | COBERTO (DESIGN-SYSTEM 5) |
| MOV-02 | `transition: all`, `ease`, `linear` (exceto giro continuo da ventoinha); fade-up em tudo. Scan MOV-02. | Padrao do navegador. | Tempo e curva por papel em tokens. | Laith0003 (linear/ease, fade-up em tudo); Canatselis (mesmo fade em tudo) | PARCIAL (A6) |
| MOV-03 | Pulso permanente de "ao vivo" ou "novo": `@keyframes pulse/glow/shimmer/float/ping`, ponto piscando sem dado ao vivo. Scan MOV-03. | Selo "Live" em recurso que nao e ao vivo. | Indicador luminoso so quando a leitura e real; `steps(2)` em "Conferindo". | Noqta (2026-06-04); Laith0003 (aneis girando, pontos pulsando) | NOVO |
| MOV-04 | Animar largura/altura (`transition: width/height/flex`). Scan MOV-04. | Dispara layout; "animacao decorativa". | `transform` e `opacity`. | Laith0003 | COBERTO (DESIGN-SYSTEM 5), violado em `pf-ventoinhas.html:6` (flex/height das laminas) |
| MOV-05 | Particulas, linhas de varredura, CRT, vinheta, glitch, fundo animado. Scan GAM-07. | Efeito "gamer/ciber" de piloto automatico. | Nada de fundo animado; movimento so onde ha dado. | Laith0003 (borda conica girando); AnandTech 2015 (neon, "fake bevelling"); inferencia | COBERTO (C15) |

## 6. Microcopy

| ID | Vicio e teste | Por que denuncia IA | Alternativa Forge | Fonte | Status |
|---|---|---|---|---|---|
| TXT-01 | Verbos e promessas vazios: eleve, transforme, potencialize, turbine, acelere, descomplique, unlock, supercharge, empower, "sem esforco", "em segundos", "um clique", "o melhor". Scan TXT-01 (lista no arquivo). | Vocabulario recorrente de LLM. | Verbo concreto e leitura: "Gravar a curva", "O firmware leu 4.200 rpm". | Laith0003 (empower/leverage/unlock/transform); Canatselis ("Scale without limits") | COBERTO (C8) |
| TXT-02 | Travessao longo e meia-risca no texto; " -- ". Scan TXT-02. | Tell n.1 do texto gerado. | Virgula, dois-pontos, parenteses. | Skill anti-cara-de-ia | COBERTO (C13) |
| TXT-03 | Mensagem de erro generica ("Algo deu errado", "Erro"), estado vazio sem acao, texto de carregando sem objeto. | Estados nao desenhados. | Motivo + proximo passo ("O firmware Acer nao respondeu a tempo. Continua desligado."). | Canatselis (estados vazio/carregando/erro); Laith0003 | NOVO |
| TXT-04 | Titulo repetido pelo texto abaixo (mais de 40 % das palavras iguais); subtitulo que so reafirma. | Redundancia de enchimento. | Uma frase que acrescenta dado. | pixelslop #19; Refero (corte 30 % do texto) | NOVO |
| TXT-05 | Exclamacao, emoji no texto, "Powered by AI", "inteligente". Scan TXT-05. | Tom de marketing. | Frase seca, sem adjetivo. | Laith0003; skill anti-cara-de-ia | COBERTO (C8) |

## 7. Dados de demonstracao

| ID | Vicio e teste | Por que denuncia IA | Alternativa Forge | Fonte | Status |
|---|---|---|---|---|---|
| DAD-01 | Numeros redondos inventados: `10.000+`, `100 %`, `99 %`, `1.234`, `$99,99`, temperatura/rpm todos terminados em 0 ou 5. Medivel: em `DADOS_EXEMPLO`, mais de 60 % dos valores multiplos de 5 ou 10 = suspeito; rpm real tem ruido (4.213, 3.847). | Modelo escolhe numero "bonito". | Valores com ruido plausivel de sensor, rotulados como exemplo (F7); "sem medicao" onde nao ha. | Laith0003 (round stats, 1,234 users); Hallmark gate 46 (metricas inventadas) | COBERTO (C8); sem teste |
| DAD-02 | Nomes e textos de enchimento: John Doe, Acme, "teste", lorem, repeticao de linha. Scan DAD-02. | Preenchimento nao pensado. | Nomes reais plausiveis de ajuste, perfil e processo. | Laith0003; pixelslop S10/S12; Hallmark | COBERTO (F4); caso real em `c-aviso.html` ("teste da folha: 1") |
| DAD-03 | Percentual ou ganho sem leitura: "+27 %", "ate 40 % mais rapido", "libera 3 GB". Scan DAD-03. | Prova social e beneficio inventados. | "sem medicao" ate haver leitura; antes/depois so medido. | Laith0003; Hallmark gate 46; Malwarebytes (2015) | COBERTO (A8) |
| DAD-04 | Serie "perfeita": curva suave demais, pontos equidistantes e colineares, dois sensores com a mesma forma. Medivel: desvio da reta menor que 2 % ou razao entre incrementos constante. | Dado gerado por formula. | Curva do usuario com pontos irregulares; leitura ao vivo com variacao. | Inferencia do projeto (sem fonte direta) | NOVO |
| DAD-05 | Tudo "ok/verde" em todo estado; falha e vazio nunca mostrados. | Caminho feliz unico. | Folha de estados (recusado, protecao, indisponivel). | Canatselis | COBERTO (D) |

## 8. Graficos e indicadores

| ID | Vicio e teste | Por que denuncia IA | Alternativa Forge | Fonte | Status |
|---|---|---|---|---|---|
| GRA-01 | Anel liso de percentual ou medidor de nota ("92 %") sem escala. | Gauge de template. | Mostrador segmentado com limite e unidade. | pixelslop #6; DESIGN-SYSTEM sec. 6 item 6 | COBERTO (DESIGN-SYSTEM) |
| GRA-02 | Grafico com cor/estilo padrao da biblioteca, area preenchida em degrade, sem eixo ou unidade. Medivel: eixo com unidade e grade `--line`. | Saida de biblioteca sem direcao. | SVG proprio: curva `--w-bold`, grade fina, unidade no eixo. | Laith0003 (chart default) | COBERTO (C4) |
| GRA-03 | Barra de progresso decorativa: trilho de blocos vazios ou preenchimento sem evento (cinco quadrados cinza, sete tracinhos "sem medicao"). Medivel: contar blocos sem valor associado. | "Barrinha" que enfeita ausencia de dado. | Nao desenhar o medidor sem leitura; escrever "sem medicao". | Malwarebytes (2015, "placebo de progress bars"); pixelslop #11 | PARCIAL (C8) |
| GRA-04 | Contador animado subindo ate um numero final inventado ("3,2 GB liberados"). | Teatro de resultado. | Valor so quando medido. | Malwarebytes; BetaNews | NOVO |

## 9. Estados e interacao

| ID | Vicio e teste | Por que denuncia IA | Alternativa Forge | Fonte | Status |
|---|---|---|---|---|---|
| EST-01 | Controle sem hover/foco/pressionado/desabilitado/erro. Medivel: abrir cada estado com seletor `:hover/:focus-visible/:active/:disabled`. | Estados esquecidos. | Folha de estados por componente (D, F6). | Canatselis (2026-07-23); Laith0003; Hallmark (hover-only) | COBERTO (D) |
| EST-02 | Todos os botoes iguais e primarios; mais de 3 botoes com mesmo fundo, peso e padding. | "Every button is primary". | Um primario por tela, resto em contorno. | pixelslop #20 | NOVO |
| EST-03 | Spinner sem esqueleto; "carregando" sem etapa. | Estado de carregamento preguicoso. | "Lendo" com a etapa e o resultado real. | Laith0003 | PARCIAL |
| EST-04 | Muitos modais/dialogos (>2). | Dialogo como remedio. | Confirmacao inline na propria chave ("aguardando"). | pixelslop #14 | NOVO |
| EST-05 | Controle nativo ou quase nativo: `select`, `checkbox`, `radio`, `range`, `title=""`, `alert/confirm`; quadradinho `::before` imitando checkbox. Scan NAT-01, NAT-02, NAT-03. | "Cara de Windows/navegador" e checkbox disfarcado. | Interruptor, seletor proprio, tooltip proprio. | Regra do Paulo (Manual, software desktop); A7 | COBERTO (A7, C10), NAT-03 e NOVO |

## 10. Vicios do universo GAMER

| ID | Vicio e teste | Por que denuncia IA/"gamer de loja" | Alternativa Forge | Fonte | Status |
|---|---|---|---|---|---|
| GAM-01 | Neon ciano/magenta sobre preto; texto com `text-shadow` colorido. Scan COR-03. Medivel: texto com R<50, G>180, B>200 sobre fundo escuro. | Ar de "ciberpunk" padrao. | Brasa/Latao sobre carvao, brilho so no LED. | pixelslop #4 e #22; Laith0003 (`#00ffff` shadow); AnandTech 2015 ("neon colours") | COBERTO (C15) |
| GAM-02 | Hexagonos como textura, grade hex, favo de fundo. Scan GAM-02. O unico hexagono e a porca da marca. | Cliche de HUD. | Marca e chanfro a 45 graus. | Inferencia do projeto; Windows Central ("angular, garra, gamer gear") como indicio geral | NOVO |
| GAM-03 | Cantos cortados em todo elemento (botao, aba, painel, lamina, menu, entrada). Medivel: contar elementos com `clip-path: var(--clip-*)` por tela; mais de 8 = enfeite. | O recorte vira textura, nao assinatura. | Chanfro por papel: controle `--cut-s`, painel `--cut-m`, destaque `--cut-l`; superfice de leitura retangular. | Windows Central; AnandTech 2015 ("janelas nao retangulares") | PARCIAL (B4) |
| GAM-04 | HUD falso: retículos, aneis concentricos, "SYSTEM ONLINE", cantoneiras sem funcao, coordenadas inventadas. | Decoracao pseudo-cinematografica sem leitura. | Cantoneira so no instrumento dominante; marcacao so com escala real. | Whatculture (UI ornamental desvia a atencao); inferencia | PARCIAL (A2, C14) |
| GAM-05 | Fonte sci-fi (ver TIP-02). | Cliche do nicho. | Chakra Petch. | inferencia | NOVO |
| GAM-06 | Janelas e botoes com bordas arco-iris em degrade; "RGB em tudo". | Gimmick de software de periferico. | RGB so nas amostras do teclado. | Razer Insider forum (reclamacao da nova interface); AnandTech 2015 | COBERTO (C4) |
| GAM-07 | Particulas, fundo animado, scanlines, CRT. Scan GAM-07. | Efeito de saida automatica. | Nada. | ver MOV-05 | COBERTO (C15) |
| GAM-08 | Linguagem de combate: "MODO BESTA", "DESTRUIR LAG", "DOMINE". Scan TXT-01. | Marketing de ferramenta gamer. | Nome do perfil e numero medido. | inferencia | NOVO |
| GAM-09 | Relevo/bevel em todo botao (`button{box-shadow:var(--bevel-up)}`). Scan GAM-09. | "Falso bevel em todo botao" e queixa antiga de software gamer. | Relevo so na chave basculante. | AnandTech comment, review Tesoro Lobera (2015) | NOVO |
| GAM-10 | Layout aleatorio, muitos estilos e pouco contraste de tamanho. | Razer Synapse novo: "layout random, muitos estilos, sem contraste de tamanho". | Ritmo fixo por tokens. | Razer Insider forum | PARCIAL |

## 11. Vicios de FERRAMENTA DE OTIMIZACAO

Confianca: a fonte direta documenta o golpe (varredura falsa, medo, funil de compra). Escudo verde, "boost" e score vem de inferencia do projeto; nenhuma fonte direta localizada.

| ID | Vicio e teste | Por que denuncia | Alternativa Forge | Fonte | Status |
|---|---|---|---|---|---|
| OTI-01 | Escudo verde, check gigante, "seu PC esta protegido". Scan OTI-05 (palavra "escudo") e ICO-06. | Linguagem de antivirus/scareware. | Estado em palavra e forma, cor so em estado. | Kaspersky (scareware imita antivirus e otimizador); inferencia | NOVO |
| OTI-02 | Botao unico "Otimizar tudo", "Boost", "Limpar agora". Scan OTI-02. | Promessa sem medicao; empurra para acao irreversivel. | Plano revisavel por item, "Desfaz / Sem volta" antes de aplicar (D FrameForge). | Malwarebytes "Digital Snake Oil" (2015); Kaspersky | NOVO |
| OTI-03 | Varredura falsa: achados constantes, progresso por tempo (`setTimeout`) e nao por evento. Medivel: temporizador que conclui etapa (F2). BetaNews mediu 9.828 problemas, "corrigidos" e de volta aos 9.828 apos apagar uma chave. | Ferramentas golpistas fingem varredura. | Etapa so por `aoEvento`; "Previsto" separado de "Medido". | BetaNews "Clean PC Smart is a fake Registry cleaner" (data nao recuperada); Malwarebytes (2015-06) | COBERTO (F2, D) |
| OTI-04 | Pontuacao de saude (92/100, nota, "saude do sistema"). Scan OTI-04. | Numero inventado que da sensacao de progresso. | Indicador qualitativo com motivo ("nao e uma pontuacao", ja em `ff-inicio`). | Malwarebytes (placebo); inferencia | COBERTO (C8, A8) |
| OTI-05 | Copy de medo: ameacas, virus, "N erros encontrados", risco critico, vermelho de alarme como titulo. Scan OTI-05. Na captura: titulo de alarme com triangulo (`ff-inicio-1280.png`). | Padrao de scareware: exagera risco e cria urgencia. | Fato medido, tom seco, acao opcional ("O plano so vai incluir o que e seguro"). | Kaspersky (scareware, urgencia); Malwarebytes (erros sempre achados); ESET/Virus Bulletin 2011 | PARCIAL (A8) |
| OTI-06 | Pre-marcado "recomendado", opt-out confuso, pop-up de venda que volta. | Dark pattern de instalacao e funil. | Itens desmarcados por padrao, nunca pop-up de venda. | Malwarebytes (2015) | NOVO (no Forge nao ha checkbox, A7) |
| OTI-07 | Antes/depois inventado ("FPS +30 %"). | Beneficio sem medicao. | Antes e depois lado a lado, medidos (Historico). | Malwarebytes; ESET | COBERTO (A8) |

## 12. Fontes (todas consultadas em 2026-11-22)

Cruzamento por item principal: gradiente roxo, cartoes iguais, listra lateral, glow, tudo centralizado, Inter, emoji, eyebrow, icones misturados, numeros inventados e bounce aparecem em 4 ou mais fontes independentes abaixo. Gamer e otimizador: 2 fontes cada, mais inferencia marcada.

- Laith0003, ux-skill wiki, "Anti AI slop ban list" (editada em 2026-11-11) e "How to detect AI slop in your design". github.com/Laith0003/ux-skill/wiki
- pixelslop 0.3.8, "AI Slop Pattern Catalog" (26 padroes visuais com regras de deteccao; 2026). cdn.jsdelivr.net/npm/pixelslop@0.3.8/dist/skill/resources/ai-slop-patterns.md
- Adrian Krebs, "Scoring Show HN submissions for AI design patterns" (2026-04-20; 1.590 sites). adriankrebs.ch/blog/design-slop
- Noqta, "AI design slop: overused UI patterns and how to fix them" (2026-06-04). noqta.tn/en/blog/ai-design-slop-overused-ui-patterns-fix-2026
- Kosta Canatselis, "Spot the Slop" (2026-07-23). world.hey.com/kostac/spot-the-slop-...
- Hallmark (Nutlope), "Common tells of AI slop: 57-gate taxonomy" (data nao informada). instagit.com/Nutlope/hallmark/common-tells-of-ai-slop-hallmark
- Refero skill, `references/anti-ai-slop.md` (GitHub, data nao informada).
- Impeccable, pagina de anti-padroes (pbakaus/impeccable): citada na busca, o conteudo nao pode ser lido (HTTP 410); nao usada.
- Malwarebytes, "Registry Cleaners: Digital Snake Oil" (2015-06); BetaNews, "Clean PC Smart is a fake Registry cleaner" (data nao recuperada); ESET/Virus Bulletin, "Fake but free and worth every cent" (2011); Kaspersky, "Scareware: fake threats, real risks" (data nao informada).
- Windows Central, "Wacky PC-gaming design has gone too far" (so o resumo da busca; corpo nao recuperado); Razer Insider, "the new user interface is awful"; AnandTech, comentarios da review do Tesoro Lobera (2015); Medium/Super Jump, analise do HUD do Cyberpunk 2077; Tom's Hardware, "Gaming Peripheral Apps, Ranked From Worst to Worst" (so o titulo).
- Limitacao: Grok CLI (pesquisa atual) indisponivel em 2026-11-22 (HTTP 402, saldo esgotado); a pesquisa usou WebSearch e WebFetch. Itens marcados "inferencia" precisam de confirmacao com fonte direta quando houver.
