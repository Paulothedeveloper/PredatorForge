# Revisao: interruptor, rodada 1

Revisor: sessao Codex separada, somente leitura. Arquivos: rascunhos/interruptor.html
Capturas: interruptor-1024.png interruptor-1280.png interruptor-1440.png interruptor-1024-longo.png interruptor-1280-mov0.png 

| criterio | PASSA/REPROVA | evidencia |
|---|---|---|
| A1 — Chave física em todo liga/desliga | PASSA | `interruptor-1440.png`, “Close” e “Em uso”: tecla com duas metades, vinco, parede lateral e marcas O/I. Não há pílula deslizante nem caixa de marcar. |
| A2 — Gamer marcante: pelo menos três recursos com função | REPROVA | `interruptor-1440.png`, “Em uso”: o controle tem chanfro e indicador luminoso. Falta o terceiro recurso funcional. As linhas de cota no “Close” são documentação, não escala ou eixo de operação do componente. A hachura do bloqueio existe no código, mas não fica identificável no tamanho real nas capturas. |
| A3 — Não reutilizar os elementos proibidos da interface antiga | PASSA | Nas cinco capturas não aparecem títulos com `//`, linguetas laranja sobre painéis arredondados, avisos com barra lateral, caixas de marcar ou outros elementos enumerados em A3. |
| A4 — Perfis de ventoinha | PASSA | Não se aplica: a peça revisada é o interruptor. |
| A5 — Ícone e entrada | PASSA | Não se aplica: a peça revisada é o interruptor. |
| B1 — Paleta aprovada | PASSA | HTML, linhas 5–12 e 29: preenchimentos, contornos, texto e estados usam variáveis de `tokens.css`. Não encontrei cor literal inventada no HTML. |
| B2 — Chakra Petch local | PASSA | `tokens.css`: quatro declarações `@font-face` com caminhos locais em `fonts/`; os quatro TTF existem. HTML, linhas 4, 11 e 12: tipografia usa os tokens. Não há fonte externa ou CDN. |
| B3 — Geometria da marca aprovada | PASSA | Não se aplica: não há aplicação da marca nesta peça. O octógono do interruptor representa O; não é apresentado como logotipo. |
| B4 — Chanfros e raios pequenos | PASSA | `interruptor-1280.png`, “Close”: cortes no superior esquerdo e inferior direito. HTML, linha 29: caminho `.shell` contém os chanfros e curvas pequenas nos outros cantos. |
| B5 — Valores visuais e tempos provenientes dos tokens | REPROVA | HTML, linha 5: `.mark{stroke-width:2}`; linha 29: `stroke-width="4"` na hachura. Espessura de traço não é coordenada SVG e não está coberta pela exceção. Linha 48 também contém tempo literal de contingência `||900`. A própria nota da linha 19 admite a falta do token de traço. |
| C1 — Sem emoji ou dingbat como ícone | PASSA | HTML, linhas 28–32: marcas, cadeado e recusa são caminhos SVG. Nenhum emoji ou dingbat foi encontrado. |
| C2 — Sem cartões idênticos em grade uniforme | PASSA | `interruptor-1440.png`, “Folha de estados”: amostras sem cartões; “Em uso” usa linhas de ajustes. |
| C3 — Sem pílula deslizante | PASSA | Nas cinco capturas, os controles são teclas basculantes. |
| C4 — Sem degradê decorativo | PASSA | HTML, linhas 4–13 e 29: não há gradiente CSS nem SVG. |
| C5 — Sem vidro fosco ou transparência decorativa | PASSA | HTML, linhas 4–13: não há `backdrop-filter`; a opacidade de `.live` controla a presença do indicador ligado. |
| C6 — Sem ícone genérico de biblioteca ou quadradinho tingido | PASSA | HTML, linhas 28–32: desenho SVG embutido; não há importação de biblioteca de ícones ou caixa tingida para abrigar ícone. |
| C7 — Sombra difusa restrita ao indicador ligado | PASSA | HTML, linha 6: um único `.live` por controle usa `--glow-live`, oculto em espera, desabilitado e bloqueado. `interruptor-1280.png`, “Close”: brilho restrito à metade ligada. |
| C8 — Sem preenchimento ou informação inventada | REPROVA | `interruptor-1024-longo.png`, “Em uso”: todas as descrições repetem texto de teste e “perfil 12345”. HTML, linha 39, injeta esse conteúdo de preenchimento. Além disso, linhas 33 e 48 apresentam “lido do serviço” após confirmação por temporizador, embora a linha 14 declare que não existe comunicação com o equipamento. |
| C9 — Alinhamento à esquerda e hierarquia | PASSA | `interruptor-1440.png`: títulos, legendas, ajustes e tabelas alinhados à esquerda; controles ocupam uma coluna própria à direita. |
| C10 — Sem aparência nativa visível | PASSA | HTML, linha 5: botão com fundo, borda e preenchimento nativos removidos; linha 7: foco próprio. Não há atributo `title`, `select`, `input`, `alert` ou `confirm`. O elemento `<title>` da linha 2 é o título do documento, não tooltip. `tokens.css` define a barra de rolagem própria. |
| C11 — Sem rótulo minúsculo em caixa alta acima de todo bloco | PASSA | `interruptor-1280.png`: caixa alta concentrada no título; seções e nomes dos ajustes não repetem esse tratamento. |
| C12 — Sem barra colorida grossa à esquerda | PASSA | `interruptor-1440.png`, linhas de recusa e bloqueio: mensagem e controle, sem faixa lateral. |
| C13 — Caracteres, acentos e pontuação | PASSA | Busca no HTML não encontrou caracteres não ASCII literais. Acentos são expressos por entidades HTML e aparecem corretamente nas capturas. O `?mov=0` da linha 19 é sintaxe de URL, não substituição de acento. |
| C14 — Sem enfeite repetido em todo painel | PASSA | Nas cinco capturas, as seções são separadas por linhas simples; não há adorno repetido em cada painel. |
| C15 — Sem neon generalizado, varredura ou glitch | PASSA | `interruptor-1280.png`: brilho localizado nas teclas ligadas; HTML não contém varredura ou glitch. |
| D — Desligado e ligado | PASSA | `interruptor-1440.png`, “Close” e amostras 1/2: relevo invertido, parede em lados opostos e marcas O/I. |
| D — Sob o cursor | PASSA | HTML, linha 7: alteração de contorno e, no desligado, face e parede. `interruptor-1440.png`, amostras 3/4 das duas escalas. |
| D — Foco | PASSA | `interruptor-1440.png`, amostras 5a/5b: anel externo visível; HTML, linha 7, usa `--focus`. |
| D — Pressionado | PASSA | `interruptor-1440.png`, amostras 6/6b: plano nivelado sem parede lateral. HTML, linhas 28–29 e 49, define a geometria pressionada. |
| D — Desabilitado | PASSA | `interruptor-1440.png`, amostras 7/8: versões apagadas dos dois estados; HTML, linhas 7 e 30, remove brilho e aplica `disabled`. |
| D — Aguardando confirmação | REPROVA | `interruptor-1280-mov0.png`, estado 9 das duas escalas e “Battery Boost”: face laranja acompanhada de “Conferindo...”. A documentação promete face de espera fixa em amarelo. HTML, linhas 5 e 8: `.on .right.down .face` tem maior especificidade que `.pending .down .face`; ao remover a animação, prevalece a cor de ligado. |
| D — Recusado com motivo | REPROVA | `interruptor-1280.png`, estado 10: “O firmware recusou. Continua desligado.” informa a recusa e o resultado, mas não informa o motivo. HTML, linha 33: mensagem genérica fixa, sem causa. |
| D — Bloqueado com motivo | PASSA | `interruptor-1280.png`, estado 11: cadeado e “Só leitura neste modelo”. Na linha de GPU há também a explicação sobre confirmação e reinício. HTML, linhas 33 e 37. |
| D — Distinção em tons de cinza | PASSA | `interruptor-1440.png`, “Em tons de cinza”: rebaixo, face preenchida e parede lateral mudam entre desligado e ligado; O/I permanecem. |
| D — Tamanho real em seis linhas | PASSA | `interruptor-1280.png`, “Em uso”: seis ajustes com controles na coluna direita. HTML, linhas 5 e 37: controle padrão de 64 × 32 px e seis itens. |
| D — Texto longo | PASSA | `interruptor-1024-longo.png`, “Em uso”: títulos e descrições quebram dentro da primeira coluna; estados e interruptores permanecem nas respectivas colunas, sem sobreposição visível. |
| D — Movimento reduzido | REPROVA | A captura obrigatória existe, mas `interruptor-1280-mov0.png` revela a divergência do estado de espera descrita acima. A remoção do movimento não preserva a aparência de espera especificada pela própria peça. |
| D — Demais componentes, telas e FrameForge | PASSA | Não se aplica: conforme o escopo solicitado, não são exigidos nesta revisão. |
| E1 — Contraste AA | PASSA | Cores do código: texto secundário `--muted` sobre `--ink` ≈ 6,35:1; marca escura sobre Brasa ≈ 5,46:1; contorno ativo `--control-stroke` sobre `--ink` ≈ 3,53:1. As versões desabilitadas estão visualmente apagadas, como indicado em HTML, linha 7. |
| E2 — Foco visível em todo controle | PASSA | HTML, linha 7: `.switch:focus-visible{box-shadow:var(--focus)}`; amostras 5a/5b visíveis em `interruptor-1440.png`. |
| E3 — Alvo mínimo de 24 × 24 px | PASSA | HTML, linha 5: padrão 64 × 32 px; compacto 52 × 26 px. Ambos superam o mínimo nos dois eixos. |
| E4 — Redução de movimento sem perda de leitura | PASSA | HTML, linhas 13, 25 e 48–49: animações e transições desligadas; interpolação recebe duração zero. `interruptor-1280-mov0.png`: o texto “Conferindo...” continua legível. A cor incorreta da espera foi reprovada em D. |
| E5 — Sem corte, sobreposição ou rolagem horizontal | PASSA | `interruptor-1024.png`, `interruptor-1280.png` e `interruptor-1440.png`: amostras reorganizadas sem corte visível. `interruptor-1024-longo.png`: conteúdo longo contido nas colunas; tabelas quebram o texto dentro da largura disponível. |
| E6 — Português do Brasil e frases curtas | REPROVA | `interruptor-1024-longo.png`, “Em uso”: os seis títulos recebem a mesma oração extensa; as descrições incluem instrução de teste. HTML, linhas 15 e 39: “Close” e texto artificial exposto na interface. |
| E7 — Estado nunca comunicado só por cor | PASSA | `interruptor-1440.png`: liga/desliga têm relevo; espera e recusa têm texto; bloqueio tem texto e cadeado; foco tem anel. HTML, linhas 30 e 34: semântica de switch e associação dos ajustes aos respectivos textos. |

VEREDITO: REPROVADO

1. Em `rascunhos/interruptor.html`, linhas 5 e 29, substituir as espessuras literais de traço por tokens de `tokens.css`. Remover também o tempo literal `900` da linha 48, definindo a duração por token.
2. Corrigir a precedência do preenchimento de espera nas linhas 5 e 8. O estado `pending` deve prevalecer sobre o preenchimento de ligado, inclusive com `?mov=0` e `prefers-reduced-motion: reduce`. Refazer a captura de movimento reduzido mostrando a face amarela fixa.
3. Na função `status()`, linha 33, apresentar uma causa concreta para a recusa, vinculada ao cenário demonstrado. “O firmware recusou” não explica por que recusou.
4. Nas linhas 33 e 48, identificar o resultado como simulado. Exibir “lido do serviço” somente após leitura real; o temporizador atual não produz essa evidência.
5. Na linha 39, substituir o texto repetido e “perfil 12345” por nomes e descrições longos plausíveis de ajustes, mantendo o teste de quebra de linha. Trocar “Close”, na linha 15, por “Detalhe”.
6. Atender A2 com um terceiro recurso funcional identificável no componente em tamanho real. Se a hachura da guarda for esse recurso, torná-la distinguível no estado bloqueado padrão e compacto e apresentar capturas que comprovem isso.