# Revisao: interruptor, rodada 2

Revisor: sessao Codex separada, somente leitura. Arquivos: rascunhos/interruptor.html
Capturas: interruptor-1024.png interruptor-1280.png interruptor-1440.png interruptor-1024-longo.png interruptor-1280-mov0.png interruptor-1280-rm.png 

| criterio | PASSA/REPROVA | evidencia |
|---|---|---|
| A1 — Chave física em todo liga/desliga | PASSA | `interruptor-1440.png`, “Detalhe”, folha de estados e “Em uso”: tecla basculante com vinco, relevo e marcas O/I. Não aparece pílula, checkbox ou botão de texto substituindo a chave. |
| A2 — Pelo menos três recursos funcionais no componente, conforme F3 | PASSA | `interruptor-1440.png`, amostras em tamanho real: carcaça chanfrada, marca técnica O/I e indicador luminoso de ligado. F3 permite expressamente contar a marca O/I; não é necessário depender da legibilidade da hachura para atingir três recursos. |
| A3 — Não reutilizar a interface antiga | PASSA | Nas seis capturas não aparecem os elementos enumerados em A3: títulos com `//`, linguetas laranja, cartões arredondados repetidos, checkbox laranja ou aviso com barra lateral. |
| A4 — Perfis de ventoinha | PASSA | Não se aplica: revisão da folha do interruptor. |
| A5 — Ícone e entrada | PASSA | Não se aplica: revisão da folha do interruptor. |
| B1 — Paleta aprovada | PASSA | `rascunhos/interruptor.html:5–13`: cores referenciadas por tokens; Brasa no ligado, `--warn` na espera e `--danger` na recusa. Não há cor hexadecimal, RGB ou cor nomeada inventada no HTML. |
| B2 — Chakra Petch local em tudo | PASSA | `tokens.css`: quatro `@font-face` locais. Os quatro arquivos TTF existem em `fonts/`. HTML, linhas 4, 12 e 13: tipografia por tokens. Nenhuma fonte externa ou CDN encontrada. |
| B3 — Marca aprovada | PASSA | Não se aplica: não há logotipo nesta folha. O octógono representa a marca técnica O do interruptor, não a marca PredatorForge. |
| B4 — Chanfros de assinatura e raios pequenos | PASSA | `interruptor-1280.png`, “Detalhe”: cortes superior esquerdo e inferior direito. HTML, linha 30, caminho `.shell`: chanfros e curvas pequenas nos outros dois cantos. |
| B5 — Todos os valores visuais provenientes de tokens | **REPROVA** | HTML, linha 6, `.live`: `left:51.5625%`, `top:15.625%`, `width:42.1875%` e `height:68.75%` são medidas literais fora de `tokens.css`. São propriedades de um `span` HTML, não coordenadas SVG. Linha 14 também fixa `700px` no breakpoint; linha 13 fixa `24%` na coluna da tabela. F1 não concede exceção para esses valores. |
| C1 — Sem emoji ou dingbat | PASSA | HTML, linhas 29–33: marcas, cadeado e recusa desenhados com caminhos SVG. Busca não encontrou caracteres não ASCII literais no arquivo. |
| C2 — Sem cartões idênticos em grade uniforme | PASSA | `interruptor-1440.png`, folha de estados: amostras documentais sem cartões; “Em uso” apresenta linhas de ajustes. |
| C3 — Sem pílula deslizante | PASSA | Nas seis capturas, os controles são teclas basculantes. |
| C4 — Sem degradê decorativo | PASSA | HTML, linhas 4–14 e 30: não há gradiente CSS ou SVG. A hachura bloqueada usa `pattern` com duas cores sólidas. |
| C5 — Sem vidro fosco ou transparência decorativa | PASSA | HTML, linhas 4–14: nenhum `backdrop-filter`. A opacidade de `.live` liga e desliga o indicador de estado. |
| C6 — Sem ícone genérico de biblioteca | PASSA | HTML, linhas 29–33: SVG embutido; nenhuma importação de Lucide, Feather, Heroicons ou Material, nem ícone alojado em quadradinho tingido. |
| C7 — Sombra difusa apenas no indicador ligado | PASSA | HTML, linha 6: um `.live` por controle usa `--glow-live`; excluído em espera, desabilitado, bloqueado e movimento. `interruptor-1280.png`, “Detalhe”: brilho concentrado na metade ligada. |
| C8 — Sem preenchimento ou confirmação apresentada como leitura real | PASSA | `interruptor-1024-longo.png`, “Em uso”: seis ajustes com nomes e descrições distintos e plausíveis. HTML, linhas 15, 34 e 69: demonstração e confirmação identificadas como simuladas. Não há telemetria numérica apresentada como medição real. |
| C9 — Alinhamento à esquerda e hierarquia | PASSA | `interruptor-1440.png`: títulos, descrições e tabelas alinhados à esquerda; estados e controles ocupam colunas próprias. |
| C10 — Sem aparência nativa visível | PASSA | HTML, linha 5: botão sem borda, fundo ou preenchimento nativos; linha 7: foco próprio. Não há atributo `title`, `select`, checkbox, radio, range, `alert()` ou `confirm()`. O `<title>` da linha 2 é título do documento. `tokens.css` estiliza a barra de rolagem. |
| C11 — Sem rótulo minúsculo em caixa alta sobre todo bloco | PASSA | `interruptor-1280.png`: caixa alta no título principal; seções, ajustes e legendas não repetem o tratamento proibido. |
| C12 — Sem barra colorida grossa à esquerda | PASSA | `interruptor-1440.png`, estados 9–11: texto e controle, sem faixa lateral colorida. |
| C13 — Caracteres, acentos e pontuação | PASSA | Busca no HTML: nenhum caractere não ASCII literal. Entidades produzem acentuação correta nas capturas. Não há travessão longo nem `?` substituindo letra; `?mov=0` é sintaxe de URL. |
| C14 — Sem enfeite repetido em todo painel | PASSA | Nas seis capturas, seções separadas por divisórias simples; não há lingueta ou outro adorno repetido por painel. |
| C15 — Sem neon generalizado, varredura ou glitch | PASSA | `interruptor-1280.png`: brilho apenas nos indicadores ligados. HTML sem varredura ou glitch. |
| D — Desligado e ligado | PASSA | `interruptor-1440.png`, “Detalhe” e amostras 1/2: rebaixo e parede lateral invertem de lado; O/I permanecem visíveis. |
| D — Sob o cursor, nas duas posições | PASSA | `interruptor-1440.png`, amostras 3/4 nas duas escalas. HTML, linha 7: contorno claro; no desligado, face elevada e parede também mudam. |
| D — Foco, nas duas posições | PASSA | `interruptor-1440.png`, amostras 5a/5b: anel externo visível nas duas escalas. HTML, linha 7: `box-shadow:var(--focus)`. |
| D — Pressionado, nas duas origens | PASSA | `interruptor-1440.png`, amostras 6/6b: faces niveladas sem parede elevada. HTML, linhas 27, 29 e 70: geometria plana e tratamento de pressionamento. |
| D — Desabilitado, nas duas posições | PASSA | `interruptor-1440.png`, amostras 7/8: versões apagadas. HTML, linhas 7 e 31: cores de desabilitado, ausência de brilho e atributo `disabled`. Aplica-se a isenção de contraste do controle em F9. |
| D — Aguardando confirmação | PASSA | `interruptor-1280-mov0.png` e `interruptor-1280-rm.png`, estado 9 padrão/compacto e Battery Boost: face amarela fixa e “Simulado: conferindo...”. HTML, linhas 9–10: seletor de espera prevalece sobre o ligado. |
| D — Recusado com motivo | PASSA | `interruptor-1280.png`, estado 10: “o serviço da Acer não respondeu a tempo”, seguido do resultado “Continua desligado”. HTML, linha 34, fornece a causa; linhas 48–54 têm causas específicas para os ajustes. |
| D — Bloqueado com motivo | PASSA | `interruptor-1280.png`, estado 11: cadeado e “Só leitura neste modelo”. Em “Em uso”, GPU também informa exigência de confirmação e reinício. HTML, linhas 30, 34 e 38. |
| D — Distinção em tons de cinza | PASSA | `interruptor-1440.png`, “Em tons de cinza”: face escura/preenchida, parede lateral e relevo diferem entre as posições; marcas O/I preservadas. |
| D — Tamanho real em seis linhas | PASSA | `interruptor-1280.png`, “Em uso”: seis ajustes com interruptores na coluna direita. HTML, linhas 5 e 38: controle padrão de 64 × 32 px e seis itens. |
| D — Texto longo | PASSA | `interruptor-1024-longo.png`, “Em uso”: títulos e descrições quebram na primeira coluna, sem invadir os textos de estado ou os controles. HTML, linhas 40–46: conteúdos longos distintos. |
| D — Movimento reduzido | PASSA | `interruptor-1280-mov0.png` e `interruptor-1280-rm.png`: estados preservados, incluindo espera amarela. HTML, linhas 14, 26 e 69–70: transições desativadas e interpolação imediata quando a redução está ativa. |
| D — Tabela de medidas da folha, conforme F6 | PASSA | `interruptor-1440.png`, “Medidas”: dimensões e geometria padrão/compacta, tokens por estado e movimento. HTML, linhas 20 e 61–64. |
| D — Demais componentes, telas, ventoinhas e FrameForge | PASSA | Não se aplica ao escopo desta folha. F6 exige aqui a prova do interruptor, não os demais componentes. |
| E1 — Contraste AA, com F9 | PASSA | Cores efetivas dos tokens: `--muted` sobre `--ink` ≈ 6,35:1; marca `--accent-ink` sobre Brasa ≈ 5,46:1; carcaça `--control-stroke` sobre `--ink` ≈ 3,53:1. Textos de bloqueio mantêm cor legível. Controles desabilitados são isentos conforme F9. |
| E2 — Foco visível em todo controle | PASSA | HTML, linha 7: `.switch:focus-visible` aplica `--focus`. `interruptor-1440.png`, amostras 5a/5b: anel duplo sem recorte aparente. |
| E3 — Alvo mínimo de 24 × 24 px | PASSA | HTML, linha 5: padrão 64 × 32 px; compacto 52 × 26 px. Ambos atendem nos dois eixos. |
| E4 — Redução de movimento sem perda de leitura | PASSA | HTML, linhas 14 e 26: cobertura de `?mov=0` e `prefers-reduced-motion`. Nas duas capturas correspondentes, a espera continua identificada por texto e preenchimento fixo. |
| E5 — Sem corte, sobreposição ou estouro nas larguras exigidas | PASSA | `interruptor-1024.png`, `interruptor-1280.png` e `interruptor-1440.png`: amostras redistribuídas sem corte aparente. `interruptor-1024-longo.png`: linhas crescem verticalmente; estados, controles e tabelas permanecem contidos. |
| E6 — Português do Brasil e frases compreensíveis | PASSA | `interruptor-1024-longo.png`, “Em uso”: descrições plausíveis, com acentuação e frases separadas. “Detalhe” substituiu “Close”. Nomes de recursos como Battery Boost identificam o ajuste. |
| E7 — Estado nunca comunicado apenas por cor | PASSA | `interruptor-1440.png`: liga/desliga por relevo; foco por anel; pressionado por plano nivelado; espera e recusa por texto; bloqueio por cadeado e motivo. HTML, linhas 31 e 35: semântica de switch e associação aos textos. |
| Rodada 1 — Correção 1: traços e tempo literal | PASSA | As ocorrências anteriores foram corrigidas: `.mark` usa `--w-mark` na linha 5; hachura usa `--w-hatch` na linha 30; espera lê `--d-wait` nas linhas 68–69, sem contingência literal `900`. Isso não elimina as outras violações atuais de B5. |
| Rodada 1 — Correção 2: precedência da espera | PASSA | HTML, linhas 9–10; `interruptor-1280-mov0.png` e `interruptor-1280-rm.png`, estado 9: amarelo fixo preservado nas duas escalas. |
| Rodada 1 — Correção 3: causa da recusa | PASSA | HTML, linha 34; `interruptor-1280.png`, estado 10: causa concreta de tempo esgotado no serviço da Acer. |
| Rodada 1 — Correção 4: identificar simulação | PASSA | HTML, linhas 15, 34 e 69; capturas, coluna de estado: “Simulado” aparece durante e depois da confirmação. |
| Rodada 1 — Correção 5: conteúdo longo e “Detalhe” | PASSA | HTML, linhas 16 e 40–46; `interruptor-1024-longo.png`: seis conteúdos distintos, sem “perfil 12345” ou instrução de teste. |
| Rodada 1 — Correção 6: terceiro recurso funcional | PASSA | Aplicando F3: marca técnica O/I conta, além de chanfro e indicador luminoso. `interruptor-1440.png`, amostras em tamanho real. A exigência de três recursos está atendida sem depender da hachura. |
| F1 — Novos tokens e restrição dos fundos de prova | PASSA | HTML usa `--w-mark`, `--w-hatch` e `--d-wait`; não usa `--stage`, `--proof-mid` ou `--proof-light` como superfície do componente. A violação restante de valores soltos está registrada em B5. |
| F2 — Eventos reais na entrada | PASSA | Não se aplica: não é uma tela de entrada nem demonstra progresso de inicialização. |
| F4 — Demonstração plausível e confirmação simulada | PASSA | HTML, linhas 34 e 40–46; `interruptor-1024-longo.png`: nomes plausíveis e estados explicitamente simulados. |
| F5 — Geometria da marca em todos os tamanhos | PASSA | Não se aplica: marca PredatorForge ausente nesta peça. |
| F7 — Leituras de exemplo em objeto único | PASSA | Não se aplica à exceção de telemetria: a folha não apresenta leituras numéricas ou oscilação de sensores. A confirmação local está identificada como simulação, conforme F4. |
| F8 — Lâminas dos perfis | PASSA | Não se aplica: não há perfis de ventoinha nesta peça. |

VEREDITO: REPROVADO

1. Em `rascunhos/interruptor.html:6`, retirar as quatro medidas literais de `.live`: `51.5625%`, `15.625%`, `42.1875%` e `68.75%`. Definir os valores em `tokens.css` ou derivá-los de tokens existentes. A exceção para coordenadas SVG não cobre esse `span`.
2. Em `rascunhos/interruptor.html:13–14`, substituir a largura literal `24%` da coluna e o breakpoint literal `700px` por definições provenientes de `tokens.css`. Para o breakpoint, usar uma solução que efetivamente funcione em media queries; `var()` diretamente na condição não resolve.
3. Depois da correção de B5, conferir novamente as seis condições de captura, especialmente a posição do brilho no padrão e no compacto e a quebra do texto longo em 1024 px.